using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Knowledge;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Biblioteca de documentos (openspec/changes/chatbot-reglamento): subir, versionar, retirar y ver solo lo vigente del propio conjunto.</summary>
[Collection(ApiCollection.Name)]
public class DocumentEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Base = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/documents";

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static byte[] Pdf(string text) => Encoding.ASCII.GetBytes($"%PDF-1.4\n% {text}\n");

    private static MultipartFormDataContent Form(string? title, string? kind, string version, string? date, byte[]? file, string fileName = "reglamento.pdf")
    {
        var f = new MultipartFormDataContent { { new StringContent(version), "version" } };
        if (title is not null) f.Add(new StringContent(title), "title");
        if (kind is not null) f.Add(new StringContent(kind), "kind");
        if (date is not null) f.Add(new StringContent(date), "effectiveFrom");
        if (file is not null) f.Add(new ByteArrayContent(file) { Headers = { ContentType = new MediaTypeHeaderValue("application/pdf") } }, "file", fileName);
        return f;
    }

    private async Task Clean(params string[] ids)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        foreach (var id in ids) await db.KnowledgeDocuments.Where(d => d.Id == Guid.Parse(id)).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Subir_versionar_retirar_y_ver_solo_lo_vigente()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        var ids = new List<string>();
        try
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync(Base)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await guard.GetAsync(Base)).StatusCode);

            // Archivo inválido: ni .exe ni un «PDF» que no lo es ni más de 20 MB; el error sale en el campo.
            var exe = await admin.PostAsync(Base, Form("Reglamento", "regulation", "v3", "2027-01-01", Pdf("x"), "virus.exe"));
            Assert.Equal(HttpStatusCode.UnprocessableEntity, exe.StatusCode);
            Assert.Contains("file", await exe.Content.ReadAsStringAsync());
            var fake = await admin.PostAsync(Base, Form("Reglamento", "regulation", "v3", "2027-01-01", Encoding.ASCII.GetBytes("no soy un pdf"), "falso.pdf"));
            Assert.Equal(HttpStatusCode.UnprocessableEntity, fake.StatusCode);
            Assert.Contains("PDF válido", await fake.Content.ReadAsStringAsync());
            var big = await admin.PostAsync(Base, Form("Reglamento", "regulation", "v3", "2027-01-01", [.. Pdf("x"), .. new byte[DocumentErrors.MaxBytes - 4 + 1024]]));
            Assert.Equal(HttpStatusCode.UnprocessableEntity, big.StatusCode);
            var missing = await admin.PostAsync(Base, Form("", null, "", null, null));
            var errors = await missing.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.UnprocessableEntity, missing.StatusCode);
            Assert.Contains("Escribe el título", errors);
            Assert.Contains("Sube el documento en PDF", errors);

            // Subir el reglamento: queda vigente y el residente lo ve y lo descarga.
            var up = await admin.PostAsync(Base, Form("Reglamento de propiedad horizontal", "regulation", "v3", "2027-01-01", Pdf("v3")));
            Assert.Equal(HttpStatusCode.Created, up.StatusCode);
            var doc = await up.Content.ReadFromJsonAsync<JsonElement>();
            var id = doc.GetProperty("document").GetProperty("id").GetString()!;
            ids.Add(id);
            Assert.Equal("v3", doc.GetProperty("document").GetProperty("version").GetString());
            var mine = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/documents");
            var seen = mine.EnumerateArray().Single(d => d.GetProperty("id").GetString() == id);
            Assert.Equal("v3", seen.GetProperty("version").GetString());
            Assert.Equal(Pdf("v3"), await owner.GetByteArrayAsync($"/api/v1/me/documents/{id}/file"));

            // Nueva versión: la v4 es la vigente, la v3 queda en el historial y se baja con su id.
            var v4 = await admin.PostAsync($"{Base}/{id}/versions", Form(null, null, "v4", "2027-06-01", Pdf("v4")));
            Assert.Equal(HttpStatusCode.Created, v4.StatusCode);
            var detail = await v4.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("v4", detail.GetProperty("document").GetProperty("version").GetString());
            var versions = detail.GetProperty("versions").EnumerateArray().ToList();
            Assert.Equal(["v4", "v3"], versions.Select(v => v.GetProperty("version").GetString()));
            Assert.Equal([true, false], versions.Select(v => v.GetProperty("current").GetBoolean()));
            Assert.Equal(Pdf("v4"), await owner.GetByteArrayAsync($"/api/v1/me/documents/{id}/file"));
            var old = versions[1].GetProperty("id").GetString();
            Assert.Equal(Pdf("v3"), await admin.GetByteArrayAsync($"{Base}/{id}/file?versionId={old}"));
            // Una versión con archivo inválido no cambia la vigente.
            var bad = await admin.PostAsync($"{Base}/{id}/versions", Form(null, null, "v5", "2027-07-01", Encoding.ASCII.GetBytes("nada")));
            Assert.Equal(HttpStatusCode.UnprocessableEntity, bad.StatusCode);
            Assert.Equal("v4", (await admin.GetFromJsonAsync<JsonElement>($"{Base}/{id}")).GetProperty("document").GetProperty("version").GetString());

            // Retirar: el residente ya no lo ve (404) y no admite versiones; el admin lo sigue viendo retirado.
            Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Base}/{id}/retire", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Base}/{id}/retire", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Base}/{id}/versions", Form(null, null, "v6", "2027-08-01", Pdf("v6")))).StatusCode);
            Assert.DoesNotContain((await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/documents")).EnumerateArray(), d => d.GetProperty("id").GetString() == id);
            Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/api/v1/me/documents/{id}/file")).StatusCode);
            Assert.True((await admin.GetFromJsonAsync<JsonElement>(Base)).EnumerateArray().Single(d => d.GetProperty("id").GetString() == id).GetProperty("retired").GetBoolean());
            // Deshacer el retiro: el residente lo vuelve a ver.
            Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Base}/{id}/undo", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Base}/{id}/undo", null)).StatusCode);
            Assert.Contains((await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/documents")).EnumerateArray(), d => d.GetProperty("id").GetString() == id);
            Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Base}/{Guid.NewGuid()}")).StatusCode);
        }
        finally { await Clean(ids.ToArray()); }
    }

    [Fact]
    public async Task Un_documento_de_otro_conjunto_no_se_ve_ni_se_baja()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var nit = $"901.{Random.Shared.Next(0, 999):D3}.{Random.Shared.Next(0, 999):D3}-1";
        var created = await admin.PostAsJsonAsync("/api/v1/complexes", new { name = "Otro conjunto", nit, address = "Calle 9 # 8-7", city = "Montería", feeMethod = "coefficient", annualBudget = 120_000_000 });
        var other = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        var up = await admin.PostAsync($"/api/v1/complexes/{other}/documents", Form("Manual del otro conjunto", "manual", "v1", "2027-01-01", Pdf("otro")));
        Assert.Equal(HttpStatusCode.Created, up.StatusCode);
        var id = (await up.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("document").GetProperty("id").GetString()!;
        try
        {
            Assert.DoesNotContain((await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/documents")).EnumerateArray(), d => d.GetProperty("id").GetString() == id);
            Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/api/v1/me/documents/{id}/file")).StatusCode);
            // Tampoco por la ruta del conjunto equivocado.
            Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Base}/{id}")).StatusCode);
        }
        finally { await Clean(id); }
    }
}
