using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Announcements;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>E08 › CU-1.08.01 a .04: publicar, programar, editar, retirar, lecturas y lo que ve cada residente.</summary>
[Collection(ApiCollection.Name)]
public class AnnouncementEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Base = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/announcements";

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static MultipartFormDataContent Form(string title, string audience, string role, IEnumerable<string>? units = null,
        DateTimeOffset? publishAt = null, string? importantUntil = null, (byte[] Bytes, string Name)? file = null)
    {
        var f = new MultipartFormDataContent
        {
            { new StringContent(title), "title" },
            { new StringContent($"Texto de {title}"), "body" },
            { new StringContent(audience), "audience" },
            { new StringContent(role), "role" },
        };
        foreach (var u in units ?? []) f.Add(new StringContent(u), "unitIds");
        if (publishAt is { } p) f.Add(new StringContent(p.ToString("O")), "publishAt");
        if (importantUntil is not null) f.Add(new StringContent(importantUntil), "importantUntil");
        if (file is { } x) f.Add(new ByteArrayContent(x.Bytes) { Headers = { ContentType = new MediaTypeHeaderValue("application/pdf") } }, "attachment", x.Name);
        return f;
    }

    private static async Task<string> Created(HttpResponseMessage res)
    {
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetString()!;
    }

    private static async Task<JsonElement[]> Mine(HttpClient c) =>
        (await c.GetFromJsonAsync<JsonElement>("/api/v1/me/announcements")).EnumerateArray().ToArray();

    [Fact]
    public async Task Publicar_leer_editar_y_retirar()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var tenant = await As("arrendatario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        Assert.Equal(HttpStatusCode.Forbidden, (await guard.GetAsync(Base)).StatusCode);

        var unit = (await tenant.GetFromJsonAsync<JsonElement>("/api/v1/me/home")).GetProperty("unitId").GetString()!;
        var reach = await (await admin.PostAsJsonAsync($"{Base}/reach", new { kind = "units", towerIds = Array.Empty<Guid>(), unitIds = new[] { unit }, role = "tenant" }))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, reach.GetProperty("recipients").GetInt32());

        // Campos obligatorios con su llave del formulario.
        var empty = await admin.PostAsync(Base, Form("", "towers", "all"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, empty.StatusCode);
        var errors = (await empty.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Escribe el título", errors.GetProperty("title")[0].GetString());
        Assert.Equal("Elige al menos una torre", errors.GetProperty("audience")[0].GetString());

        var pdf = (Bytes: "%PDF-1.4 prueba"u8.ToArray(), Name: "aviso.pdf");
        var id = await Created(await admin.PostAsync(Base, Form("Aviso para arrendatarios", "units", "tenant", [unit], file: pdf)));

        // Solo lo ve quien está en la audiencia.
        Assert.Contains(await Mine(tenant), a => a.GetProperty("id").GetString() == id && !a.GetProperty("read").GetBoolean());
        Assert.DoesNotContain(await Mine(owner), a => a.GetProperty("id").GetString() == id);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/api/v1/me/announcements/{id}")).StatusCode);

        // Abrir el detalle cuenta como leído; el adjunto se descarga.
        var read = await tenant.GetFromJsonAsync<JsonElement>($"/api/v1/me/announcements/{id}");
        Assert.Equal("aviso.pdf", read.GetProperty("attachment").GetString());
        Assert.Equal(pdf.Bytes, await tenant.GetByteArrayAsync($"/api/v1/me/announcements/{id}/attachment"));
        var detail = await admin.GetFromJsonAsync<JsonElement>($"{Base}/{id}");
        Assert.Equal(1, detail.GetProperty("read").GetInt32());
        Assert.Equal(1, detail.GetProperty("recipients").GetInt32());

        // Editar un publicado deja la marca «Editado».
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsync($"{Base}/{id}", Form("Aviso corregido", "units", "tenant", [unit]))).StatusCode);
        var edited = await tenant.GetFromJsonAsync<JsonElement>($"/api/v1/me/announcements/{id}");
        Assert.True(edited.GetProperty("edited").GetBoolean());
        Assert.Equal("Aviso corregido", edited.GetProperty("title").GetString());

        // Retirar lo oculta; el enlace viejo explica que se retiró.
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Base}/{id}/withdraw", null)).StatusCode);
        Assert.DoesNotContain(await Mine(tenant), a => a.GetProperty("id").GetString() == id);
        var gone = await tenant.GetAsync($"/api/v1/me/announcements/{id}");
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
        Assert.Equal("comunicado-retirado", (await gone.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        var row = (await admin.GetFromJsonAsync<JsonElement>(Base)).EnumerateArray().Single(a => a.GetProperty("id").GetString() == id);
        Assert.Equal("withdrawn", row.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Programar_cancelar_y_publicar_a_su_hora()
    {
        var admin = await As("admin@ejemplo.test");
        var tenant = await As("arrendatario@ejemplo.test");
        var unit = (await tenant.GetFromJsonAsync<JsonElement>("/api/v1/me/home")).GetProperty("unitId").GetString()!;

        var past = await admin.PostAsync(Base, Form("Tarde", "complex", "all", publishAt: DateTimeOffset.UtcNow.AddHours(-1)));
        Assert.Equal("Elige una fecha y hora futuras",
            (await past.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("publishAt")[0].GetString());

        // Un programado no lo ve nadie y se cancela hasta su hora.
        var later = await Created(await admin.PostAsync(Base, Form("Para mañana", "units", "all", [unit], DateTimeOffset.UtcNow.AddDays(1))));
        Assert.Equal("scheduled", (await admin.GetFromJsonAsync<JsonElement>($"{Base}/{later}")).GetProperty("status").GetString());
        Assert.DoesNotContain(await Mine(tenant), a => a.GetProperty("id").GetString() == later);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync($"{Base}/{later}/cancel", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Base}/{later}")).StatusCode);

        // Al llegar la hora se publica (el worker corre el mismo comando).
        var soon = await Created(await admin.PostAsync(Base, Form("En un momento", "units", "all", [unit], DateTimeOffset.UtcNow.AddSeconds(2))));
        await Task.Delay(TimeSpan.FromSeconds(3));
        using (var scope = factory.Services.CreateScope())
            Assert.True(await scope.ServiceProvider.GetRequiredService<ISender>().Send(new PublishDueAnnouncementsCommand()) >= 1);
        Assert.Equal("published", (await admin.GetFromJsonAsync<JsonElement>($"{Base}/{soon}")).GetProperty("status").GetString());
        Assert.Contains(await Mine(tenant), a => a.GetProperty("id").GetString() == soon);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Base}/{soon}/cancel", null)).StatusCode);
    }
}
