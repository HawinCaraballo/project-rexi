using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class AccountEndpointsTests(RexiApiFactory factory)
{
    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    [Fact]
    public async Task El_residente_ve_solo_las_cuotas_enviadas_de_su_unidad()
    {
        // CU-1.02.06: el propietario de ejemplo vive en A-103 del conjunto de ejemplo.
        var admin = await As("admin@ejemplo.test");
        var complexes = await admin.GetFromJsonAsync<JsonElement>("/api/v1/complexes");
        var id = complexes.EnumerateArray().First(c => c.GetProperty("name").GetString()!.Contains("Mirador")).GetProperty("id").GetString();

        // Junio de 2026, enviada (ya vencida); julio de 2026, solo en borrador.
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period = "2026-06" })).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/complexes/{id}/fees/2026-06/send", null)).EnsureSuccessStatusCode();
        for (var i = 0; i < 50; i++)
        {
            var p = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/2026-06/dispatch");
            if (p.GetProperty("status").GetString() == "completed") break;
            await Task.Delay(100);
        }
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period = "2026-07" })).EnsureSuccessStatusCode();

        var owner = await As("propietario@ejemplo.test");
        var account = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account");
        Assert.Equal("103", account.GetProperty("number").GetString());
        Assert.Equal("owner", account.GetProperty("relation").GetString());
        var periods = account.GetProperty("fees").EnumerateArray().Select(f => f.GetProperty("period").GetString()).ToList();
        Assert.Contains("2026-06", periods);
        Assert.DoesNotContain("2026-07", periods);
        var june = account.GetProperty("fees").EnumerateArray().First(f => f.GetProperty("period").GetString() == "2026-06");
        Assert.True(june.GetProperty("overdue").GetBoolean());
        // Otra prueba puede haber dejado un comprobante en validación, que manda sobre la mora.
        Assert.Contains(account.GetProperty("status").GetString(), new[] { "overdue", "inValidation" });
        Assert.True(account.GetProperty("overdueCount").GetInt32() >= 1);

        var tenant = await As("arrendatario@ejemplo.test");
        Assert.Equal("tenant", (await tenant.GetFromJsonAsync<JsonElement>("/api/v1/me/account")).GetProperty("relation").GetString());
    }

    [Fact]
    public async Task La_administradora_no_tiene_mi_cuenta()
    {
        var admin = await As("admin@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/v1/me/account")).StatusCode);
    }

    private static MultipartFormDataContent Receipt(string? fileName, string amount, string? paidOn, string? feeId = null)
    {
        var form = new MultipartFormDataContent();
        if (fileName is not null)
        {
            var file = new ByteArrayContent([0x25, 0x50, 0x44, 0x46]);
            file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            form.Add(file, "file", fileName);
        }
        form.Add(new StringContent(amount), "amount");
        if (paidOn is not null) form.Add(new StringContent(paidOn), "paidOn");
        if (feeId is not null) form.Add(new StringContent(feeId), "feeId");
        return form;
    }

    [Fact]
    public async Task El_arrendatario_sube_el_comprobante_y_queda_en_validacion()
    {
        // CU-1.02.07-01 y -06: queda en la cuenta de A-103, a nombre de quien lo reporta, y no cambia el saldo.
        var admin = await As("admin@ejemplo.test");
        var complexes = await admin.GetFromJsonAsync<JsonElement>("/api/v1/complexes");
        var id = complexes.EnumerateArray().First(c => c.GetProperty("name").GetString()!.Contains("Mirador")).GetProperty("id").GetString();
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period = "2026-04" })).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/complexes/{id}/fees/2026-04/send", null)).EnsureSuccessStatusCode();
        for (var i = 0; i < 50; i++)
        {
            var p = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/2026-04/dispatch");
            if (p.GetProperty("status").GetString() == "completed") break;
            await Task.Delay(100);
        }

        var tenant = await As("arrendatario@ejemplo.test");
        var before = await tenant.GetFromJsonAsync<JsonElement>("/api/v1/me/account");
        var april = before.GetProperty("fees").EnumerateArray().First(f => f.GetProperty("period").GetString() == "2026-04");
        var amount = april.GetProperty("pending").GetDecimal();

        var res = await tenant.PostAsync("/api/v1/me/account/receipts",
            Receipt("comprobante.pdf", amount.ToString(System.Globalization.CultureInfo.InvariantCulture), "2026-04-10", april.GetProperty("id").GetString()));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var after = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("inValidation", after.GetProperty("status").GetString());
        Assert.True(after.GetProperty("validatingAmount").GetDecimal() >= amount);
        Assert.Equal(before.GetProperty("balanceDue").GetDecimal(), after.GetProperty("balanceDue").GetDecimal());
    }

    [Fact]
    public async Task El_comprobante_sin_archivo_o_sin_fecha_no_se_acepta()
    {
        // CU-1.02.07-02.
        var owner = await As("propietario@ejemplo.test");
        var noFile = await owner.PostAsync("/api/v1/me/account/receipts", Receipt(null, "1000", "2026-04-10"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noFile.StatusCode);
        Assert.Contains("Elige la foto o el PDF del comprobante", await noFile.Content.ReadAsStringAsync());

        var noDate = await owner.PostAsync("/api/v1/me/account/receipts", Receipt("c.pdf", "1000", null));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noDate.StatusCode);
        Assert.Contains("Elige la fecha del pago", await noDate.Content.ReadAsStringAsync());

        var wrongType = await owner.PostAsync("/api/v1/me/account/receipts", Receipt("c.exe", "1000", "2026-04-10"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, wrongType.StatusCode);
    }

    /// <summary>Genera y envía las cuotas del mes en el conjunto de ejemplo; devuelve su id.</summary>
    private static async Task<string> SendPeriod(HttpClient admin, string period)
    {
        var complexes = await admin.GetFromJsonAsync<JsonElement>("/api/v1/complexes");
        var id = complexes.EnumerateArray().First(c => c.GetProperty("name").GetString()!.Contains("Mirador")).GetProperty("id").GetString()!;
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period })).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/complexes/{id}/fees/{period}/send", null)).EnsureSuccessStatusCode();
        for (var i = 0; i < 50; i++)
        {
            var p = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees/{period}/dispatch");
            if (p.GetProperty("status").GetString() == "completed") break;
            await Task.Delay(100);
        }
        return id;
    }

    [Fact]
    public async Task La_administradora_revisa_valida_deshace_y_rechaza_el_comprobante()
    {
        // CU-1.02.08-01 a -05.
        var admin = await As("admin@ejemplo.test");
        var id = await SendPeriod(admin, "2026-03");
        var owner = await As("propietario@ejemplo.test");
        var account = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account");
        var march = account.GetProperty("fees").EnumerateArray().First(f => f.GetProperty("period").GetString() == "2026-03");
        var amount = march.GetProperty("pending").GetDecimal();
        (await owner.PostAsync("/api/v1/me/account/receipts",
            Receipt("marzo.pdf", amount.ToString(System.Globalization.CultureInfo.InvariantCulture), "2026-03-05", march.GetProperty("id").GetString()))).EnsureSuccessStatusCode();

        var list = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/receipts");
        var row = list.EnumerateArray().Last(r => r.GetProperty("periods").EnumerateArray().Any(p => p.GetString() == "2026-03"));
        var pid = row.GetProperty("id").GetString();
        Assert.Equal("103", row.GetProperty("number").GetString());
        Assert.Equal(0, row.GetProperty("daysWaiting").GetInt32());
        Assert.True(row.GetProperty("hasFile").GetBoolean());
        Assert.Equal(new byte[] { 0x25, 0x50, 0x44, 0x46 }, await admin.GetByteArrayAsync($"/api/v1/complexes/{id}/receipts/{pid}/file"));

        // En espera: sigue en la lista con su marca.
        var held = await (await admin.PostAsync($"/api/v1/complexes/{id}/receipts/{pid}/hold", null)).Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(held.GetProperty("onHoldForBank").GetBoolean());

        // Validar: sale de la lista y la cuota queda pagada.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"/api/v1/complexes/{id}/receipts/{pid}/validate", null)).StatusCode);
        var paid = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account");
        Assert.True(paid.GetProperty("balanceDue").GetDecimal() <= account.GetProperty("balanceDue").GetDecimal() - amount);

        // Deshacer: vuelve a la lista.
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"/api/v1/complexes/{id}/receipts/{pid}/undo", null)).StatusCode);
        Assert.Contains((await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/receipts")).EnumerateArray(), r => r.GetProperty("id").GetString() == pid);

        // Rechazar sin motivo no se acepta; con motivo, el residente lo ve.
        var noReason = await admin.PostAsJsonAsync($"/api/v1/complexes/{id}/receipts/{pid}/reject", new { reason = " " });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noReason.StatusCode);
        Assert.Contains("Escribe el motivo; el residente lo verá", await noReason.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NoContent,
            (await admin.PostAsJsonAsync($"/api/v1/complexes/{id}/receipts/{pid}/reject", new { reason = "El monto no coincide con lo recibido en la cuenta" })).StatusCode);
        var rejected = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account");
        Assert.Equal("El monto no coincide con lo recibido en la cuenta", rejected.GetProperty("lastRejected").GetProperty("reason").GetString());
    }

    [Fact]
    public async Task El_residente_no_ve_los_comprobantes_del_conjunto()
    {
        var admin = await As("admin@ejemplo.test");
        var complexes = await admin.GetFromJsonAsync<JsonElement>("/api/v1/complexes");
        var id = complexes.EnumerateArray().First().GetProperty("id").GetString();
        var owner = await As("propietario@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync($"/api/v1/complexes/{id}/receipts")).StatusCode);
    }

    [Fact]
    public async Task La_administradora_registra_pagos_exactos_y_de_mas_pero_no_abonos()
    {
        // CU-1.02.09-01, -02, -05 y -08 (A-104 no tiene residente vinculado). El abono parcial (-03) sigue bloqueado.
        var admin = await As("admin@ejemplo.test");
        var id = await SendPeriod(admin, "2026-02");
        var units = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/accounts");
        var unit = units.EnumerateArray().First(u => u.GetProperty("towerName").GetString() == "Torre A" && u.GetProperty("number").GetString() == "104").GetProperty("unitId").GetString();
        var url = $"/api/v1/complexes/{id}/accounts/{unit}";
        var due = (await admin.GetFromJsonAsync<JsonElement>(url)).GetProperty("account").GetProperty("balanceDue").GetDecimal();
        Assert.True(due > 0);

        var partial = await admin.PostAsJsonAsync($"{url}/payments", new { amount = due - 1, paidOn = "2026-12-11", method = "consignment" });
        Assert.Equal(HttpStatusCode.Conflict, partial.StatusCode);
        var noMethod = await admin.PostAsJsonAsync($"{url}/payments", new { amount = due, paidOn = "2026-12-11" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noMethod.StatusCode);
        Assert.Contains("Elige el medio", await noMethod.Content.ReadAsStringAsync());

        var exact = await (await admin.PostAsJsonAsync($"{url}/payments", new { amount = due, paidOn = "2026-12-11", method = "consignment", reference = "CON-4471" }))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("exact", exact.GetProperty("outcome").GetString());
        Assert.Equal(0, exact.GetProperty("account").GetProperty("account").GetProperty("balanceDue").GetDecimal());
        var row = exact.GetProperty("account").GetProperty("payments").EnumerateArray().First();
        Assert.Equal("CON-4471", row.GetProperty("reference").GetString());
        Assert.Equal("direct", row.GetProperty("origin").GetString());
        Assert.Equal("applied", row.GetProperty("status").GetString());

        var over = await (await admin.PostAsJsonAsync($"{url}/payments", new { amount = 70000, paidOn = "2026-12-12", method = "cash" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("over", over.GetProperty("outcome").GetString());
        Assert.Equal(70000, over.GetProperty("creditBalance").GetDecimal());
    }

    [Fact]
    public async Task Anular_un_pago_lo_deja_en_el_historial_y_devuelve_la_mora()
    {
        // CU-1.02.10-01 y -02 en A-204: la cuota de enero de 2026 ya venció.
        var admin = await As("admin@ejemplo.test");
        var id = await SendPeriod(admin, "2026-01");
        var units = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/accounts");
        var unit = units.EnumerateArray().First(u => u.GetProperty("towerName").GetString() == "Torre A" && u.GetProperty("number").GetString() == "204").GetProperty("unitId").GetString();
        var url = $"/api/v1/complexes/{id}/accounts/{unit}";
        var due = (await admin.GetFromJsonAsync<JsonElement>(url)).GetProperty("account").GetProperty("balanceDue").GetDecimal();
        var paid = await (await admin.PostAsJsonAsync($"{url}/payments", new { amount = due, paidOn = "2026-12-09", method = "transfer" })).Content.ReadFromJsonAsync<JsonElement>();
        var row = paid.GetProperty("account").GetProperty("payments").EnumerateArray().First(p => p.GetProperty("status").GetString() == "applied");
        Assert.True(row.GetProperty("voidReturnsArrears").GetBoolean());
        var pid = row.GetProperty("id").GetString();

        var noReason = await admin.PostAsJsonAsync($"{url}/payments/{pid}/void", new { reason = "" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, noReason.StatusCode);
        Assert.Contains("Escribe el motivo de la anulación", await noReason.Content.ReadAsStringAsync());

        var voided = await (await admin.PostAsJsonAsync($"{url}/payments/{pid}/void", new { reason = "Registrado dos veces por error" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(voided.GetProperty("returnedToArrears").GetBoolean());
        var account = voided.GetProperty("account");
        Assert.Equal(due, account.GetProperty("account").GetProperty("balanceDue").GetDecimal());
        Assert.Equal("Registrado dos veces por error", account.GetProperty("account").GetProperty("lastVoided").GetProperty("reason").GetString());
        var after = account.GetProperty("payments").EnumerateArray().First(p => p.GetProperty("id").GetString() == pid);
        Assert.Equal("voided", after.GetProperty("status").GetString());
        Assert.Equal("Registrado dos veces por error", after.GetProperty("voidReason").GetString());

        // Un pago anulado no se vuelve a anular.
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsJsonAsync($"{url}/payments/{pid}/void", new { reason = "Otra vez" })).StatusCode);
    }

    [Fact]
    public async Task El_pago_aplicado_tiene_recibo_y_el_paz_y_salvo_solo_sale_al_dia()
    {
        // CU-1.02.11 en A-302.
        var admin = await As("admin@ejemplo.test");
        var id = await SendPeriod(admin, "2026-02");
        var units = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/accounts");
        var unit = units.EnumerateArray().First(u => u.GetProperty("towerName").GetString() == "Torre A" && u.GetProperty("number").GetString() == "302").GetProperty("unitId").GetString();
        var url = $"/api/v1/complexes/{id}/accounts/{unit}";
        Assert.Equal(HttpStatusCode.Conflict, (await admin.GetAsync($"{url}/clearance")).StatusCode);

        var due = (await admin.GetFromJsonAsync<JsonElement>(url)).GetProperty("account").GetProperty("balanceDue").GetDecimal();
        var paid = await (await admin.PostAsJsonAsync($"{url}/payments", new { amount = due, paidOn = "2026-12-09", method = "cash", reference = "REF-000022" })).Content.ReadFromJsonAsync<JsonElement>();
        var row = paid.GetProperty("account").GetProperty("payments").EnumerateArray().First(p => p.GetProperty("status").GetString() == "applied");
        Assert.Matches("^RC-\\d{4}$", row.GetProperty("receiptCode").GetString());
        var pid = row.GetProperty("id").GetString();

        var pdf = await admin.GetAsync($"{url}/payments/{pid}/receipt");
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith("%PDF-", System.Text.Encoding.ASCII.GetString(await pdf.Content.ReadAsByteArrayAsync())[..5]);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{url}/payments/{pid}/receipt/resend", null)).StatusCode);

        var clearance = await admin.GetAsync($"{url}/clearance");
        Assert.Equal(HttpStatusCode.OK, clearance.StatusCode);
        Assert.Equal("application/pdf", clearance.Content.Headers.ContentType?.MediaType);

        // F6: el paz y salvo lo pide el propietario.
        var tenant = await As("arrendatario@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await tenant.GetAsync("/api/v1/me/account/clearance")).StatusCode);
    }

    [Fact]
    public async Task El_residente_descarga_el_recibo_de_su_cuota_con_y_sin_pago()
    {
        // CU-1.02.06-08: «Descargar recibo» sirve con la cuota pendiente; con un pago aplicado, además lo muestra.
        const string period = "2032-04";
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var complexes = await admin.GetFromJsonAsync<JsonElement>("/api/v1/complexes");
        var id = complexes.EnumerateArray().First(c => c.GetProperty("name").GetString()!.Contains("Mirador")).GetProperty("id").GetString()!;
        var unit = (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/account")).GetProperty("unitId").GetString();

        // En borrador el residente todavía no la ve: tampoco su recibo.
        (await admin.PostAsJsonAsync($"/api/v1/complexes/{id}/fees/generate", new { period })).EnsureSuccessStatusCode();
        var fees = (await admin.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/fees?period={period}")).EnumerateArray().ToList();
        var mine = fees.Single(f => f.GetProperty("unitId").GetString() == unit && f.GetProperty("status").GetString() == "draft").GetProperty("id").GetString();
        var other = fees.First(f => f.GetProperty("unitId").GetString() != unit).GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/api/v1/me/account/fees/{mine}/receipt")).StatusCode);

        await SendPeriod(admin, period);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/api/v1/me/account/fees/{other}/receipt")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync($"/api/v1/me/account/fees/{mine}/receipt")).StatusCode);

        // El PDF provisional es texto sin comprimir en Latin-1.
        async Task<string> Pdf(HttpClient who)
        {
            var res = await who.GetAsync($"/api/v1/me/account/fees/{mine}/receipt");
            Assert.Equal(HttpStatusCode.OK, res.StatusCode);
            Assert.Equal("application/pdf", res.Content.Headers.ContentType?.MediaType);
            return System.Text.Encoding.Latin1.GetString(await res.Content.ReadAsByteArrayAsync());
        }
        var pending = await Pdf(owner);
        Assert.Contains("(Cuota de abril de 2032)", pending);
        Assert.Contains("(A-103)", pending);
        Assert.Contains("(Administración)", pending);
        Assert.Contains("(Total)", pending);
        Assert.Contains("(Pendiente)", pending);
        // Solo las partidas distintas de cero.
        Assert.DoesNotContain("(Extraordinaria", pending);
        Assert.DoesNotContain("(Pago RC-", pending);
        // F6: el arrendatario ve la cuota igual que el propietario; solo el paz y salvo es del propietario.
        Assert.Equal(pending, await Pdf(await As("arrendatario@ejemplo.test")));

        var url = $"/api/v1/complexes/{id}/accounts/{unit}";
        var due = (await admin.GetFromJsonAsync<JsonElement>(url)).GetProperty("account").GetProperty("balanceDue").GetDecimal();
        var paid = await (await admin.PostAsJsonAsync($"{url}/payments", new { amount = due, paidOn = "2026-12-09", method = "cash", reference = "RECIBO-1" })).Content.ReadFromJsonAsync<JsonElement>();
        var row = paid.GetProperty("account").GetProperty("payments").EnumerateArray().Single(p => p.GetProperty("reference").GetString() == "RECIBO-1");
        var withPayment = await Pdf(owner);
        Assert.Contains($"(Pago {row.GetProperty("receiptCode").GetString()})", withPayment);
        Assert.Contains("9 de Dic de 2026 | Efectivo | RECIBO-1", withPayment);

        // Anulado, el pago deja de respaldar la cuota.
        (await admin.PostAsJsonAsync($"{url}/payments/{row.GetProperty("id").GetString()}/void", new { reason = "Prueba del recibo" })).EnsureSuccessStatusCode();
        Assert.DoesNotContain("(Pago RC-", await Pdf(owner));
    }
}
