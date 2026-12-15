using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ImportsEndpointsTests(RexiApiFactory factory)
{
    private async Task<HttpClient> Admin()
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email = "admin@ejemplo.test", password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static async Task<string> NewComplex(HttpClient c, string name)
    {
        var res = await c.PostAsJsonAsync("/api/v1/complexes", new
        {
            name, nit = "900.000.077-1", address = "Calle 1 # 2-3", city = "Montería", feeMethod = "coefficient", annualBudget = 100_000_000,
        });
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
    }

    private static Task<HttpResponseMessage> Upload(HttpClient c, string complexId, byte[] bytes, string fileName)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);
        return c.PostAsync($"/api/v1/complexes/{complexId}/imports", form);
    }

    /// <summary>Plantilla llena con ClosedXML: 4 unidades, la 101 repetida y la Torre B en decimal.</summary>
    private static byte[] Xlsx(bool withBudget = true)
    {
        using var book = new XLWorkbook();
        var s = book.AddWorksheet("Unidades");
        string[] headers = ["Torre", "Número de unidad", "Piso", "Área (m²)", "Coeficiente", "Parqueaderos asignados", "Identificación del parqueadero"];
        for (var i = 0; i < headers.Length; i++) s.Cell(1, i + 1).Value = headers[i];
        object[][] rows =
        [
            ["Torre A", "101", 1, 72, "28,125 %", 1, "P-A-101"],
            ["Torre A", "102", 1, 56, "21,875 %", 1, "P-A-102"],
            ["Torre B", "101", 1, 72, 0.28125, 1, "P-B-101"],
            ["Torre B", "102", 1, 56, 0.21875, 0, ""],
            ["Torre A", "101", 1, 72, "28,125 %", 1, "P-A-101"],
        ];
        for (var r = 0; r < rows.Length; r++)
            for (var col = 0; col < rows[r].Length; col++)
                s.Cell(r + 2, col + 1).Value = rows[r][col] switch { int n => n, double d => d, var o => o.ToString() };
        if (withBudget)
        {
            var c = book.AddWorksheet("Conjunto");
            c.Cell(1, 1).Value = "Presupuesto anual aprobado";
            c.Cell(1, 2).Value = 250_000_000;
        }
        using var ms = new MemoryStream();
        book.SaveAs(ms);
        return ms.ToArray();
    }

    [Fact]
    public async Task La_plantilla_se_descarga_con_sus_columnas()
    {
        var c = await Admin();
        var id = await NewComplex(c, "Conjunto Plantilla");
        var res = await c.GetAsync($"/api/v1/complexes/{id}/structure-template");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        using var book = new XLWorkbook(await res.Content.ReadAsStreamAsync());
        Assert.Equal("Torre", book.Worksheet("Unidades").Cell(1, 1).GetString());
        Assert.Equal(100_000_000, book.Worksheet("Conjunto").Cell(1, 2).GetDouble());
    }

    [Fact]
    public async Task Subir_ver_la_vista_previa_confirmar_y_reimportar()
    {
        var c = await Admin();
        var id = await NewComplex(c, "Conjunto Importado");

        var up = await Upload(c, id, Xlsx(), "estructura.xlsx");
        Assert.Equal(HttpStatusCode.Created, up.StatusCode);
        var preview = await up.Content.ReadFromJsonAsync<JsonElement>();
        var importId = preview.GetProperty("id").GetString();
        Assert.Equal(2, preview.GetProperty("newTowers").GetArrayLength());
        Assert.Equal(3, preview.GetProperty("newUnits").GetArrayLength());
        Assert.Equal(2, preview.GetProperty("errors").GetArrayLength());
        Assert.Equal("Unidad 101 repetida en la Torre A", preview.GetProperty("errors")[0].GetProperty("reason").GetString());
        var b101 = preview.GetProperty("newUnits").EnumerateArray().Single(u => u.GetProperty("towerName").GetString() == "Torre B" && u.GetProperty("number").GetString() == "101");
        Assert.Equal(28.125m, b101.GetProperty("coefficient").GetDecimal());
        Assert.Equal("0.28125", b101.GetProperty("coefficientReadFrom").GetString());
        Assert.Equal(250_000_000m, preview.GetProperty("annualBudget").GetDecimal());

        // Nada se importó todavía, y la vista previa se puede retomar.
        var before = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/structure");
        Assert.Equal(0, before.GetProperty("unitCount").GetInt32());
        var draft = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/imports/draft");
        Assert.Equal(importId, draft.GetProperty("id").GetString());

        var errorRows = await c.GetAsync($"/api/v1/imports/{importId}/error-rows");
        var csv = Encoding.UTF8.GetString(await errorRows.Content.ReadAsByteArrayAsync());
        Assert.Contains("Unidad 101 repetida en la Torre A", csv);

        var confirm = await c.PostAsync($"/api/v1/imports/{importId}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        var summary = (await confirm.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("summary");
        Assert.Equal(2, summary.GetProperty("towersCreated").GetInt32());
        Assert.Equal(3, summary.GetProperty("unitsCreated").GetInt32());
        Assert.Equal(2, summary.GetProperty("pendingErrors").GetInt32());

        // Confirmar otra vez no duplica.
        var again = await c.PostAsync($"/api/v1/imports/{importId}/confirm", null);
        Assert.Equal(3, (await again.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("summary").GetProperty("unitsCreated").GetInt32());
        var after = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/structure");
        Assert.Equal(3, after.GetProperty("unitCount").GetInt32());
        // CU-1.01.06-05: la estructura avisa de las filas que quedaron sin cargar.
        Assert.Equal(2, after.GetProperty("pendingImport").GetProperty("rows").GetInt32());
        Assert.Equal(importId, after.GetProperty("pendingImport").GetProperty("importId").GetString());
        Assert.Equal(250_000_000m, after.GetProperty("complex").GetProperty("annualBudget").GetDecimal());

        // Re-importar con un CSV: corrige la Torre A 101 y cambia parqueaderos de la B-102.
        var csvFile = "Torre;Número de unidad;Coeficiente;Parqueaderos asignados;Identificación del parqueadero\n" +
                      "Torre A;101;28,125 %;1;P-A-101\nTorre B;102;21,875 %;1;P-B-102\n";
        var re = await Upload(c, id, Encoding.UTF8.GetBytes(csvFile), "correccion.csv");
        Assert.Equal(HttpStatusCode.Created, re.StatusCode);
        var rp = await re.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, rp.GetProperty("newUnits").GetArrayLength());
        Assert.Equal(1, rp.GetProperty("updates").GetArrayLength());
        Assert.Contains("Parqueaderos: 0 a 1", rp.GetProperty("updates")[0].GetProperty("changes").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(2, rp.GetProperty("missingInFile").GetArrayLength());
        Assert.Equal(100m, rp.GetProperty("coefficientSum").GetDecimal());
        Assert.True(rp.GetProperty("balanced").GetBoolean());

        var done = await c.PostAsync($"/api/v1/imports/{rp.GetProperty("id").GetString()}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, done.StatusCode);
        var final = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/structure");
        Assert.Equal(4, final.GetProperty("unitCount").GetInt32());
        Assert.Equal("ready", final.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, final.GetProperty("pendingImport").ValueKind);
    }

    [Fact]
    public async Task Un_archivo_sin_la_columna_Coeficiente_no_se_lee()
    {
        var c = await Admin();
        var id = await NewComplex(c, "Conjunto Ilegible");
        var res = await Upload(c, id, Encoding.UTF8.GetBytes("Torre;Número de unidad\nTorre A;101\n"), "malo.csv");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("archivo-ilegible", body.GetProperty("code").GetString());
        Assert.Equal("Coeficiente", body.GetProperty("missingColumn").GetString());
    }

    [Fact]
    public async Task Solo_acepta_Excel_o_CSV()
    {
        var c = await Admin();
        var id = await NewComplex(c, "Conjunto PDF");
        var res = await Upload(c, id, [1, 2, 3], "estructura.pdf");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
    }
}
