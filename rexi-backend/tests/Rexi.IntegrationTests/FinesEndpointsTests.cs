using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using Rexi.Application.Fines;
using Rexi.Domain.Fines;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Multas (openspec/specs/fines): proponer, decidir, apelar, quedar firmes y cobrarse en la cuota.</summary>
[Collection(ApiCollection.Name)]
public class FinesEndpointsTests(RexiApiFactory factory)
{
    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private async Task<string> ComplexId(HttpClient admin) =>
        (await admin.GetFromJsonAsync<JsonElement>("/api/v1/complexes")).EnumerateArray()
            .First(c => c.GetProperty("name").GetString()!.Contains("Mirador")).GetProperty("id").GetString()!;

    private static async Task<string> UnitA103(HttpClient guard) =>
        (await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/units")).EnumerateArray()
            .First(u => u.GetProperty("label").GetString() == "A-103").GetProperty("id").GetString()!;

    private static MultipartFormDataContent Form(string unitId, string offense, string description, bool photo = false)
    {
        var form = new MultipartFormDataContent { { new StringContent(unitId), "unitId" }, { new StringContent(offense), "offense" }, { new StringContent(description), "description" } };
        if (photo) form.Add(new ByteArrayContent([0xFF, 0xD8, 0xFF, 0xE0]) { Headers = { ContentType = new MediaTypeHeaderValue("image/jpeg") } }, "photo", "evidencia.jpg");
        return form;
    }

    private static async Task<JsonElement> Propose(HttpClient guard, string unitId, string offense = "Música a alto volumen", bool photo = false)
    {
        var res = await guard.PostAsync("/api/v1/gate/fines", Form(unitId, offense, "Pasadas las 11 p. m. en el apartamento", photo));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        Assert.NotNull(res.Headers.Location);
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task Approve(HttpClient admin, string complexId, string id, decimal amount = 100_000) =>
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"/api/v1/complexes/{complexId}/fines/{id}/approve", new { amount })).StatusCode);

    private async Task Backdate(string id, int days)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        var fid = Guid.Parse(id);
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE fines.fines SET approved_at = now() - make_interval(days => {days}) WHERE id = {fid}");
    }

    private async Task Firm()
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new FirmFinesCommand());
    }

    [Fact]
    public async Task El_vigilante_propone_y_la_multa_queda_por_aprobar_sin_valor()
    {
        var guard = await As("porteria@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var complexId = await ComplexId(admin);
        var unit = await UnitA103(guard);

        var fine = await Propose(guard, unit, photo: true);
        Assert.Equal("pendingApproval", fine.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, fine.GetProperty("amount").ValueKind);
        Assert.True(fine.GetProperty("hasEvidence").GetBoolean());

        // El residente no la ve ni puede proponer; la administración sí la ve, con el contador y la evidencia.
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsync("/api/v1/gate/fines", Form(unit, "x", "y"))).StatusCode);
        Assert.DoesNotContain((await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/fines")).EnumerateArray(), f => f.GetProperty("id").GetString() == fine.GetProperty("id").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/api/v1/me/fines/{fine.GetProperty("id").GetString()}")).StatusCode);
        var list = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{complexId}/fines?status=pendingApproval");
        Assert.True(list.GetProperty("pendingApproval").GetInt32() >= 1);
        Assert.Contains(list.GetProperty("page").GetProperty("items").EnumerateArray(), f => f.GetProperty("id").GetString() == fine.GetProperty("id").GetString());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/v1/complexes/{complexId}/fines/{fine.GetProperty("id").GetString()}/evidence")).StatusCode);

        // El detalle trae su primer paso del historial.
        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{complexId}/fines/{fine.GetProperty("id").GetString()}");
        Assert.Equal("proposed", detail.GetProperty("events")[0].GetProperty("kind").GetString());
        Assert.Equal("Jorge Pertuz", detail.GetProperty("events")[0].GetProperty("by").GetString());
    }

    [Fact]
    public async Task Propuesta_sin_datos_o_con_unidad_ajena_no_crea_nada()
    {
        var guard = await As("porteria@ejemplo.test");
        var unit = await UnitA103(guard);

        var empty = await guard.PostAsync("/api/v1/gate/fines", new MultipartFormDataContent { { new StringContent(unit), "unitId" } });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, empty.StatusCode);
        var errors = (await empty.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("offense", out _));
        Assert.True(errors.TryGetProperty("description", out _));

        Assert.Equal(HttpStatusCode.NotFound, (await guard.PostAsync("/api/v1/gate/fines", Form(Guid.NewGuid().ToString(), "Ruido", "Algo"))).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await guard.PostAsync("/api/v1/gate/fines", Form(unit, new string('x', 161), "Algo"))).StatusCode);
    }

    [Fact]
    public async Task La_administracion_aprueba_con_valor_rechaza_con_motivo_y_no_decide_dos_veces()
    {
        var guard = await As("porteria@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var complexId = await ComplexId(admin);
        var unit = await UnitA103(guard);
        var url = $"/api/v1/complexes/{complexId}/fines";

        var a = (await Propose(guard, unit)).GetProperty("id").GetString()!;
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await admin.PostAsJsonAsync($"{url}/{a}/approve", new { amount = 0 })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await admin.PostAsJsonAsync($"{url}/{a}/approve", new { })).StatusCode);
        await Approve(admin, complexId, a, 120_000);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{url}/{a}/approve", new { amount = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{url}/{a}/reject", new { reason = "Tarde" })).StatusCode);
        var approved = await admin.GetFromJsonAsync<JsonElement>($"{url}/{a}");
        Assert.Equal("approved", approved.GetProperty("status").GetString());
        Assert.Equal(120_000, approved.GetProperty("amount").GetDecimal());

        var b = (await Propose(guard, unit)).GetProperty("id").GetString()!;
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await admin.PostAsJsonAsync($"{url}/{b}/reject", new { reason = " " })).StatusCode);
        Assert.Equal("pendingApproval", (await admin.GetFromJsonAsync<JsonElement>($"{url}/{b}")).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{url}/{b}/reject", new { reason = "No hay evidencia suficiente" })).StatusCode);
        // El vigilante ve el motivo y nunca un valor.
        var seen = await guard.GetFromJsonAsync<JsonElement>($"/api/v1/gate/fines/{b}");
        Assert.Equal("rejected", seen.GetProperty("status").GetString());
        Assert.Equal("No hay evidencia suficiente", seen.GetProperty("decisionReason").GetString());
        var seenApproved = await guard.GetFromJsonAsync<JsonElement>($"/api/v1/gate/fines/{a}");
        Assert.Equal(JsonValueKind.Null, seenApproved.GetProperty("amount").ValueKind);
    }

    [Fact]
    public async Task Deshacer_devuelve_la_multa_a_su_estado_anterior_solo_en_el_primer_minuto()
    {
        var guard = await As("porteria@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var complexId = await ComplexId(admin);
        var url = $"/api/v1/complexes/{complexId}/fines";
        var id = (await Propose(guard, await UnitA103(guard))).GetProperty("id").GetString()!;

        // Sin decisión no hay nada que deshacer, y un residente no puede.
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{url}/{id}/undo", null)).StatusCode);
        await Approve(admin, complexId, id, 90_000);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.PostAsync($"{url}/{id}/undo", null)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{url}/{id}/undo", null)).StatusCode);
        var back = await admin.GetFromJsonAsync<JsonElement>($"{url}/{id}");
        Assert.Equal("pendingApproval", back.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, back.GetProperty("amount").ValueKind);
        Assert.Equal("undone", back.GetProperty("events").EnumerateArray().Last().GetProperty("kind").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{url}/{id}/undo", null)).StatusCode);

        // Se puede decidir otra vez; pasado el minuto ya no se deshace.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{url}/{id}/reject", new { reason = "Sin evidencia" })).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE fines.fine_events SET at = at - interval '2 minutes' WHERE fine_id = {Guid.Parse(id)}");
        }
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{url}/{id}/undo", null)).StatusCode);
        Assert.Equal("rejected", (await admin.GetFromJsonAsync<JsonElement>($"{url}/{id}")).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Dos_decisiones_a_la_vez_dejan_una_sola()
    {
        var guard = await As("porteria@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var complexId = await ComplexId(admin);
        var id = (await Propose(guard, await UnitA103(guard))).GetProperty("id").GetString()!;

        var results = await Task.WhenAll(
            admin.PostAsJsonAsync($"/api/v1/complexes/{complexId}/fines/{id}/approve", new { amount = 50_000 }),
            admin.PostAsJsonAsync($"/api/v1/complexes/{complexId}/fines/{id}/reject", new { reason = "Duplicada" }));
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.NoContent));
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task El_residente_ve_la_multa_aprobada_apela_una_vez_y_la_administracion_resuelve()
    {
        var guard = await As("porteria@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var tenant = await As("arrendatario@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var complexId = await ComplexId(admin);
        var url = $"/api/v1/complexes/{complexId}/fines";
        var id = (await Propose(guard, await UnitA103(guard))).GetProperty("id").GetString()!;
        await Approve(admin, complexId, id, 80_000);

        // Ve la multa con su valor y el plazo; no ve quién la propuso.
        var mine = await owner.GetFromJsonAsync<JsonElement>($"/api/v1/me/fines/{id}");
        Assert.Equal(80_000, mine.GetProperty("amount").GetDecimal());
        Assert.True(mine.GetProperty("canAppeal").GetBoolean());
        Assert.NotEqual(JsonValueKind.Null, mine.GetProperty("appealDeadline").ValueKind);
        Assert.Equal("", mine.GetProperty("proposedBy").GetString());
        Assert.Equal(HttpStatusCode.OK, (await tenant.GetAsync($"/api/v1/me/fines/{id}")).StatusCode);

        // Apelar: sin motivo no; con motivo y soporte sí; una sola vez.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await owner.PostAsync($"/api/v1/me/fines/{id}/appeal", new MultipartFormDataContent { { new StringContent(" "), "reason" } })).StatusCode);
        var appeal = new MultipartFormDataContent
        {
            { new StringContent("Estaba de viaje esa noche"), "reason" },
            { new ByteArrayContent([0x25, 0x50, 0x44, 0x46]) { Headers = { ContentType = new MediaTypeHeaderValue("application/pdf") } }, "file", "pasajes.pdf" },
        };
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsync($"/api/v1/me/fines/{id}/appeal", appeal)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PostAsync($"/api/v1/me/fines/{id}/appeal", new MultipartFormDataContent { { new StringContent("Otra vez"), "reason" } })).StatusCode);
        Assert.Equal("inAppeal", (await owner.GetFromJsonAsync<JsonElement>($"/api/v1/me/fines/{id}")).GetProperty("status").GetString());

        // Bandeja: aparece con el motivo; el vencimiento del plazo no la hace firme.
        await Backdate(id, 30);
        await Firm();
        var inbox = await admin.GetFromJsonAsync<JsonElement>($"{url}/appeals");
        var row = inbox.EnumerateArray().Single(f => f.GetProperty("id").GetString() == id);
        Assert.Equal("Estaba de viaje esa noche", row.GetProperty("appealReason").GetString());
        Assert.True(row.GetProperty("hasAppealFile").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"{url}/{id}/appeal-file")).StatusCode);

        // Resolver: sin motivo no; aceptar deja «sin efecto»; resolver otra vez es 409.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await admin.PostAsJsonAsync($"{url}/{id}/appeal/accept", new { reason = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{url}/{id}/appeal/accept", new { reason = "Presentó los pasajes" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{url}/{id}/appeal/reject", new { reason = "Tarde" })).StatusCode);
        var done = await admin.GetFromJsonAsync<JsonElement>($"{url}/{id}");
        Assert.Equal("dismissed", done.GetProperty("status").GetString());
        Assert.Equal(["proposed", "approved", "appealed", "appealAccepted"], done.GetProperty("events").EnumerateArray().Select(e => e.GetProperty("kind").GetString()!).ToArray());
    }

    [Fact]
    public async Task Apelar_con_el_plazo_vencido_responde_que_termino_y_la_multa_pasa_a_firme()
    {
        var guard = await As("porteria@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var complexId = await ComplexId(admin);
        var id = (await Propose(guard, await UnitA103(guard))).GetProperty("id").GetString()!;
        await Approve(admin, complexId, id);
        await Backdate(id, 30);

        var late = await owner.PostAsync($"/api/v1/me/fines/{id}/appeal", new MultipartFormDataContent { { new StringContent("Tarde"), "reason" } });
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        Assert.Equal("El plazo para apelar esta multa terminó.", (await late.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());

        await Firm();
        await Firm();
        var detail = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{complexId}/fines/{id}");
        Assert.Equal("final", detail.GetProperty("status").GetString());
        // Dos ejecuciones seguidas dejan un solo paso a «Firme».
        Assert.Equal(1, detail.GetProperty("events").EnumerateArray().Count(e => e.GetProperty("kind").GetString() == "becameFinal"));
    }

    [Fact]
    public async Task Las_multas_firmes_se_cobran_en_la_cuota_una_sola_vez_y_se_ven_en_la_cuenta()
    {
        var guard = await As("porteria@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var complexId = await ComplexId(admin);
        var unit = await UnitA103(guard);
        var period = "2032-02";

        var firm = (await Propose(guard, unit, "Mascota suelta")).GetProperty("id").GetString()!;
        var firm2 = (await Propose(guard, unit, "Basura en pasillo")).GetProperty("id").GetString()!;
        var notYet = (await Propose(guard, unit, "Parqueo indebido")).GetProperty("id").GetString()!;
        await Approve(admin, complexId, firm, 100_000);
        await Approve(admin, complexId, firm2, 40_000);
        await Approve(admin, complexId, notYet, 999_000);
        await Backdate(firm, 30);
        await Backdate(firm2, 30);

        // La vista previa cuenta las firmes (y no la que sigue en plazo).
        var preview = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{complexId}/fees/preview?period={period}");
        var rowA103 = preview.GetProperty("rows").EnumerateArray().Single(r => r.GetProperty("number").GetString() == "103" && r.GetProperty("towerName").GetString()!.EndsWith('A'));
        Assert.Equal(140_000, rowA103.GetProperty("fine").GetDecimal());
        Assert.All(preview.GetProperty("rows").EnumerateArray().Where(r => r.GetProperty("unitId").GetString() != rowA103.GetProperty("unitId").GetString()),
            r => Assert.Equal(0, r.GetProperty("fine").GetDecimal()));

        (await admin.PostAsJsonAsync($"/api/v1/complexes/{complexId}/fees/generate", new { period })).EnsureSuccessStatusCode();
        var fees = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{complexId}/fees?period={period}");
        var fee = fees.EnumerateArray().Single(f => f.GetProperty("unitId").GetString() == rowA103.GetProperty("unitId").GetString());
        Assert.Equal(140_000, fee.GetProperty("fine").GetDecimal());
        Assert.Equal(["Basura en pasillo", "Mascota suelta"], fee.GetProperty("fineItems").EnumerateArray().Select(i => i.GetProperty("offense").GetString()!).Order().ToArray());
        Assert.Equal(fee.GetProperty("base").GetDecimal() + 140_000, fee.GetProperty("total").GetDecimal());
        Assert.All(fees.EnumerateArray().Where(f => f.GetProperty("id").GetString() != fee.GetProperty("id").GetString()), f => Assert.Equal(0, f.GetProperty("fine").GetDecimal()));

        // Anular el borrador las suelta; al regenerar aparecen una sola vez.
        (await admin.PostAsync($"/api/v1/complexes/{complexId}/fees/{period}/void-draft", null)).EnsureSuccessStatusCode();
        Assert.Equal("final", (await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{complexId}/fines/{firm}")).GetProperty("status").GetString());
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{complexId}/fees/generate", new { period })).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{complexId}/fees/generate", new { period })).EnsureSuccessStatusCode();
        var again = (await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{complexId}/fees?period={period}")).EnumerateArray()
            .Single(f => f.GetProperty("unitId").GetString() == rowA103.GetProperty("unitId").GetString() && f.GetProperty("status").GetString() == "draft");
        Assert.Equal(140_000, again.GetProperty("fine").GetDecimal());

        // Enviar: pasan a «cobrada» y ya no se anulan; Mi cuenta muestra la línea con su detalle.
        (await admin.PostAsync($"/api/v1/complexes/{complexId}/fees/{period}/send", null)).EnsureSuccessStatusCode();
        for (var i = 0; i < 50; i++)
        {
            var p = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{complexId}/fees/{period}/dispatch");
            if (p.GetProperty("status").GetString() == "completed") break;
            await Task.Delay(100);
        }
        var charged = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{complexId}/fines/{firm}");
        Assert.Equal("charged", charged.GetProperty("status").GetString());
        var annul = await admin.PostAsJsonAsync($"/api/v1/complexes/{complexId}/fines/{firm}/annul", new { reason = "Tarde" });
        Assert.Equal(HttpStatusCode.Conflict, annul.StatusCode);
        Assert.Contains("cobrada", (await annul.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());

        var account = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account");
        var line = account.GetProperty("fees").EnumerateArray().Single(f => f.GetProperty("period").GetString() == period);
        Assert.Equal(140_000, line.GetProperty("fine").GetDecimal());
        Assert.Equal(2, line.GetProperty("fineItems").GetArrayLength());
        // La multa no suma interés por sí sola: el total es base + multas.
        Assert.Equal(line.GetProperty("base").GetDecimal() + 140_000, line.GetProperty("total").GetDecimal());

        // La que seguía en plazo no se cobró.
        Assert.Equal("approved", (await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{complexId}/fines/{notYet}")).GetProperty("status").GetString());
    }

    [Fact]
    public async Task El_estado_de_cuenta_y_el_recibo_muestran_las_multas_del_pago()
    {
        var guard = await As("porteria@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var complexId = await ComplexId(admin);
        // Una unidad que no usan las demás pruebas: el pago cubre todo su saldo.
        var unit = (await guard.GetFromJsonAsync<JsonElement>("/api/v1/gate/units")).EnumerateArray()
            .First(u => u.GetProperty("label").GetString() == "B-201").GetProperty("id").GetString()!;
        const string period = "2032-03";
        var noise = (await Propose(guard, unit, "Ruido (madrugada)")).GetProperty("id").GetString()!;
        var trash = (await Propose(guard, unit, "Basura en pasillo")).GetProperty("id").GetString()!;
        await Approve(admin, complexId, noise, 100_000);
        await Approve(admin, complexId, trash, 40_000);
        await Backdate(noise, 30);
        await Backdate(trash, 30);
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{complexId}/fees/generate", new { period })).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/complexes/{complexId}/fees/{period}/send", null)).EnsureSuccessStatusCode();
        for (var i = 0; i < 50; i++)
        {
            var p = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{complexId}/fees/{period}/dispatch");
            if (p.GetProperty("status").GetString() == "completed") break;
            await Task.Delay(100);
        }

        // Estado de cuenta de la administradora: la cuota trae la línea con su detalle.
        var url = $"/api/v1/complexes/{complexId}/accounts/{unit}";
        var account = (await admin.GetFromJsonAsync<JsonElement>(url)).GetProperty("account");
        var fee = account.GetProperty("fees").EnumerateArray().Single(f => f.GetProperty("period").GetString() == period);
        Assert.Equal(140_000, fee.GetProperty("fine").GetDecimal());
        Assert.Equal(2, fee.GetProperty("fineItems").GetArrayLength());

        // El pago que cubre esa cuota dice qué parte son multas, en la fila y en el PDF.
        async Task<JsonElement> Pay(decimal amount, string reference)
        {
            var res = await admin.PostAsJsonAsync($"{url}/payments", new { amount, paidOn = "2026-12-09", method = "cash", reference });
            res.EnsureSuccessStatusCode();
            return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("account").GetProperty("payments").EnumerateArray()
                .Single(p => p.GetProperty("reference").GetString() == reference);
        }
        // El PDF provisional es texto sin comprimir en Latin-1.
        async Task<string> Pdf(JsonElement payment) =>
            System.Text.Encoding.Latin1.GetString(await admin.GetByteArrayAsync($"{url}/payments/{payment.GetProperty("id").GetString()}/receipt"));

        var paid = await Pay(account.GetProperty("balanceDue").GetDecimal(), "MULTAS-1");
        Assert.Equal(140_000, paid.GetProperty("fine").GetDecimal());
        Assert.Equal(["Basura en pasillo", "Ruido (madrugada)"], paid.GetProperty("fineItems").EnumerateArray().Select(i => i.GetProperty("offense").GetString()!).Order().ToArray());
        var receipt = await Pdf(paid);
        Assert.Contains("(Multas)", receipt);
        Assert.Contains("($ 140.000)", receipt);
        Assert.Contains("(Ruido \\(madrugada\\): $ 100.000)", receipt);
        Assert.Contains("(Basura en pasillo: $ 40.000)", receipt);

        // Un pago que no cubre cuotas con multas no lleva la línea.
        var extra = await Pay(10_000, "MULTAS-2");
        Assert.Equal(0, extra.GetProperty("fine").GetDecimal());
        Assert.DoesNotContain("(Multas)", await Pdf(extra));
    }

    [Fact]
    public async Task Anular_antes_del_cobro_la_deja_fuera_de_la_cuota()
    {
        var guard = await As("porteria@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var complexId = await ComplexId(admin);
        var id = (await Propose(guard, await UnitA103(guard))).GetProperty("id").GetString()!;
        await Approve(admin, complexId, id);
        var url = $"/api/v1/complexes/{complexId}/fines/{id}";
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await admin.PostAsJsonAsync($"{url}/annul", new { reason = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync($"{url}/annul", new { reason = "El vigilante se equivocó de unidad" })).StatusCode);
        Assert.Equal("annulled", (await admin.GetFromJsonAsync<JsonElement>(url)).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync($"{url}/annul", new { reason = "Otra vez" })).StatusCode);
    }

    /// <summary>Cuenta cada aviso para comprobar que cada transición avisa una sola vez.</summary>
    private sealed class CountingNotifier : IFineNotifier
    {
        public readonly List<string> Calls = [];
        public Task ProposedAsync(Fine fine, CancellationToken ct) => Add("proposed");
        public Task ApprovedAsync(Fine fine, CancellationToken ct) => Add("approved");
        public Task AppealedAsync(Fine fine, CancellationToken ct) => Add("appealed");
        public Task AppealResolvedAsync(Fine fine, bool accepted, CancellationToken ct) => Add(accepted ? "appealAccepted" : "appealRejected");
        public Task AnnulledAsync(Fine fine, CancellationToken ct) => Add("annulled");
        private Task Add(string call)
        {
            lock (Calls) Calls.Add(call);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Cada_transicion_avisa_una_sola_vez()
    {
        var notifier = new CountingNotifier();
        var host = factory.WithWebHostBuilder(b => b.ConfigureServices(s => s.AddSingleton<IFineNotifier>(notifier)));
        async Task<HttpClient> Login(string email)
        {
            var c = host.CreateClient();
            var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
            c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString());
            return c;
        }
        var guard = await Login("porteria@ejemplo.test");
        var owner = await Login("propietario@ejemplo.test");
        var admin = await Login("admin@ejemplo.test");
        var complexId = await ComplexId(admin);
        var unit = await UnitA103(guard);

        var id = (await Propose(guard, unit)).GetProperty("id").GetString()!;
        await Approve(admin, complexId, id);
        (await owner.PostAsync($"/api/v1/me/fines/{id}/appeal", new MultipartFormDataContent { { new StringContent("No fui yo"), "reason" } })).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{complexId}/fines/{id}/appeal/reject", new { reason = "Hay evidencia" })).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{complexId}/fines/{id}/annul", new { reason = "Error" })).EnsureSuccessStatusCode();
        // Decisiones que fallan no avisan.
        await admin.PostAsJsonAsync($"/api/v1/complexes/{complexId}/fines/{id}/approve", new { amount = 5 });

        Assert.Equal(["proposed", "approved", "appealed", "appealRejected", "annulled"], notifier.Calls);
    }

    [Fact]
    public async Task Un_conjunto_ajeno_no_se_ve_y_el_listado_se_pagina_y_filtra()
    {
        var admin = await As("admin@ejemplo.test");
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/v1/complexes/{Guid.NewGuid()}/fines")).StatusCode);

        var complexId = await ComplexId(admin);
        var page = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{complexId}/fines?pageSize=1");
        Assert.Equal(1, page.GetProperty("page").GetProperty("pageSize").GetInt32());
        Assert.True(page.GetProperty("page").GetProperty("items").GetArrayLength() <= 1);
        var structure = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{complexId}/structure");
        var towerId = structure.GetProperty("towers")[0].GetProperty("id").GetString();
        (await admin.GetAsync($"/api/v1/complexes/{complexId}/fines?status=approved&towerId={towerId}")).EnsureSuccessStatusCode();
    }
}
