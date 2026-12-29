using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Application.Incidents;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

/// <summary>Reporte de novedades (openspec/changes/reportes-novedades-ia): reportar, bandeja por prioridad, atender y avisar.</summary>
[Collection(ApiCollection.Name)]
public class IncidentEndpointsTests(RexiApiFactory factory)
{
    private static readonly string Base = $"/api/v1/complexes/{DevSeeder.DemoComplexId}/incidents";

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static MultipartFormDataContent Form(string location, string description) =>
        new() { { new StringContent(location), "location" }, { new StringContent(description), "description" } };

    private static async Task<JsonElement> Created(HttpResponseMessage res)
    {
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return await res.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<int> Unread(HttpClient c) => await c.GetFromJsonAsync<int>("/api/v1/me/notifications/unread-count");

    private async Task Clean(params string[] ids)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        foreach (var id in ids) await db.Incidents.Where(i => i.Id == Guid.Parse(id)).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Reportar_clasificar_ordenar_corregir_y_atender()
    {
        var admin = await As("admin@ejemplo.test");
        var owner = await As("propietario@ejemplo.test");
        var tenant = await As("arrendatario@ejemplo.test");
        var guard = await As("porteria@ejemplo.test");
        var adminBefore = await Unread(admin);
        var ownerBefore = await Unread(owner);
        var ids = new List<string>();
        try
        {
            // Descripción corta, y sin sesión de residente no se reporta.
            var shortOne = await owner.PostAsync("/api/v1/me/incidents", Form("Sótano", "Fuga"));
            Assert.Equal(HttpStatusCode.UnprocessableEntity, shortOne.StatusCode);
            Assert.Contains("al menos 10 caracteres", await shortOne.Content.ReadAsStringAsync());
            Assert.Equal(HttpStatusCode.Forbidden, (await guard.PostAsync("/api/v1/me/incidents", Form("Sótano", "Hay una fuga de agua"))).StatusCode);

            // Menor: baja y de mantenimiento; sin clasificar si no hay palabras conocidas.
            var low = await Created(await owner.PostAsync("/api/v1/me/incidents", Form("Pasillo piso 2", "El bombillo del pasillo está dañado")));
            ids.Add(low.GetProperty("id").GetString()!);
            var none = await Created(await tenant.PostAsync("/api/v1/me/incidents", Form("Salón social", "Quisiera comentar algo sobre el salón")));
            ids.Add(none.GetProperty("id").GetString()!);

            // Portería reporta con quién lo reportó; la fuga de agua queda alta.
            var leak = await Created(await guard.PostAsync("/api/v1/gate/incidents", Form("Parqueadero del sótano 1", "Hay una fuga de agua en el parqueadero")));
            ids.Add(leak.GetProperty("id").GetString()!);
            Assert.Equal(adminBefore, await Unread(admin));

            // Urgente: avisa de inmediato a la administración.
            var gas = await Created(await owner.PostAsync("/api/v1/me/incidents", Form("Pasillo del piso 4", "Huele a gas en el pasillo del piso 4")));
            ids.Add(gas.GetProperty("id").GetString()!);
            Assert.Equal(adminBefore + 1, await Unread(admin));
            Assert.Contains((await admin.GetFromJsonAsync<JsonElement>("/api/v1/me/notifications?pageSize=100")).GetProperty("items").EnumerateArray(),
                n => n.GetProperty("title").GetString() == "Novedad urgente" && n.GetProperty("link").GetString() == "/administradora/novedades");

            // Orden: urgente, alta, sin clasificar, baja (de las que creé).
            var page = await admin.GetFromJsonAsync<JsonElement>($"{Base}?pageSize=100");
            var mine = page.GetProperty("items").EnumerateArray().Where(i => ids.Contains(i.GetProperty("id").GetString()!)).Select(i => i.GetProperty("priority").GetString()).ToList();
            Assert.Equal(["urgent", "high", "unclassified", "low"], mine);
            var gate = page.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("id").GetString() == leak.GetProperty("id").GetString());
            Assert.Equal("Gate", gate.GetProperty("reportedFrom").GetString(), ignoreCase: true);
            Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync(Base)).StatusCode);

            // Corregir la prioridad: se guarda la sugerencia original y quién.
            var lowId = ids[0];
            var fix = await admin.PutAsJsonAsync($"{Base}/{lowId}/priority", new { priority = "high" });
            Assert.Equal(HttpStatusCode.OK, fix.StatusCode);
            var detail = await fix.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("high", detail.GetProperty("incident").GetProperty("priority").GetString());
            Assert.Equal("low", detail.GetProperty("suggestedPriority").GetString());
            Assert.False(string.IsNullOrEmpty(detail.GetProperty("priorityChangedBy").GetString()));
            Assert.Equal((HttpStatusCode)422, (await admin.PutAsJsonAsync($"{Base}/{lowId}/priority", new { priority = "unclassified" })).StatusCode);

            // Subir a urgente desde la bandeja también avisa.
            var noneId = ids[1];
            Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync($"{Base}/{noneId}/priority", new { priority = "urgent" })).StatusCode);
            Assert.Equal(adminBefore + 2, await Unread(admin));

            // Atender: transiciones, nota que ve quien reportó y su aviso.
            var attend = await admin.PostAsJsonAsync($"{Base}/{lowId}/status", new { status = "attended", note = "Cambiamos el bombillo" });
            Assert.Equal(HttpStatusCode.OK, attend.StatusCode);
            Assert.Equal(ownerBefore + 1, await Unread(owner));
            var inbox = (await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/notifications?pageSize=100")).GetProperty("items").EnumerateArray();
            Assert.Contains(inbox, n => n.GetProperty("title").GetString() == "Atendimos tu novedad" && n.GetProperty("body").GetString()!.Contains("Cambiamos el bombillo"));
            var mineList = await owner.GetFromJsonAsync<JsonElement>("/api/v1/me/incidents");
            var seen = mineList.EnumerateArray().Single(i => i.GetProperty("id").GetString() == lowId);
            Assert.Equal("attended", seen.GetProperty("status").GetString());
            Assert.Equal("Cambiamos el bombillo", seen.GetProperty("lastNote").GetString());
            Assert.DoesNotContain(mineList.EnumerateArray(), i => i.GetProperty("id").GetString() == noneId);

            // Una cerrada no vuelve atrás: 409 con el siguiente paso.
            var again = await admin.PostAsJsonAsync($"{Base}/{lowId}/status", new { status = "inReview" });
            Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
            Assert.Contains("ya está cerrada", await again.Content.ReadAsStringAsync());
            var review = await admin.PostAsJsonAsync($"{Base}/{ids[2]}/status", new { status = "inReview", note = "Voy en camino" });
            Assert.Equal("inReview", (await review.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("incident").GetProperty("status").GetString());
            // Descartar por error se deshace: vuelve a «en revisión», no a «nueva».
            Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync($"{Base}/{ids[2]}/status", new { status = "discarded" })).StatusCode);
            var undone = await admin.PostAsync($"{Base}/{ids[2]}/undo", null);
            Assert.Equal("inReview", (await undone.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("incident").GetProperty("status").GetString());
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"{Base}/{ids[2]}/undo", null)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync($"{Base}/{ids[2]}/notes", new { note = "Llamé al plomero" })).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"{Base}/{Guid.NewGuid()}")).StatusCode);
        }
        finally { await Clean(ids.ToArray()); }
    }

    [Fact]
    public async Task Sin_servicio_de_clasificacion_la_novedad_se_crea_sin_clasificar()
    {
        var owner = await As("propietario@ejemplo.test");
        var admin = await As("admin@ejemplo.test");
        var failing = factory.WithWebHostBuilder(b => b.ConfigureServices(s =>
        {
            var old = s.Single(d => d.ServiceType == typeof(ITriageService));
            s.Remove(old);
            s.AddSingleton<ITriageService, FailingTriage>();
        }));
        var c = failing.CreateClient();
        var login = await c.PostAsJsonAsync("/api/v1/auth/login", new { email = "propietario@ejemplo.test", password = RexiApiFactory.Password });
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString());
        var made = await Created(await c.PostAsync("/api/v1/me/incidents", Form("Pasillo", "Huele a gas en el pasillo del piso 4")));
        var id = made.GetProperty("id").GetString()!;
        try
        {
            var detail = await admin.GetFromJsonAsync<JsonElement>($"{Base}/{id}");
            Assert.Equal("unclassified", detail.GetProperty("incident").GetProperty("priority").GetString());
            Assert.Equal("new", detail.GetProperty("incident").GetProperty("status").GetString());
        }
        finally { await Clean(id); }
    }

    /// <summary>La IA de mentira: falla o responde según la prueba, y guarda lo que recibió.</summary>
    private sealed class FakeAi : IAiTriageService
    {
        public Func<TriageResult> Answer = () => throw new InvalidOperationException("La IA no responde");
        public List<string> Received { get; } = [];
        public bool Available => true;

        public Task<TriageResult> ClassifyAsync(string text, string location, CancellationToken ct)
        {
            Received.Add($"{location} | {text}");
            return Task.FromResult(Answer());
        }
    }

    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> With(FakeAi ai) => factory.WithWebHostBuilder(b => b.ConfigureServices(s =>
    {
        s.Remove(s.Single(d => d.ServiceType == typeof(IAiTriageService)));
        s.AddSingleton<IAiTriageService>(ai);
    }));

    private static async Task<HttpClient> Owner(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> app)
    {
        var c = app.CreateClient();
        var login = await c.PostAsJsonAsync("/api/v1/auth/login", new { email = "propietario@ejemplo.test", password = RexiApiFactory.Password });
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString());
        return c;
    }

    /// <summary>Adelanta el reintento pendiente y lo ejecuta como lo haría el proceso en segundo plano.</summary>
    private static async Task<bool> RetryNow(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> app, Guid id)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RexiDbContext>();
        await db.Incidents.Where(i => i.Id == id && i.TriageRetryAt != null).ExecuteUpdateAsync(u => u.SetProperty(i => i.TriageRetryAt, DateTimeOffset.UtcNow.AddMinutes(-1)));
        return await scope.ServiceProvider.GetRequiredService<MediatR.ISender>().Send(new RetryIncidentTriageCommand());
    }

    private async Task<Rexi.Domain.Incidents.Incident> Stored(Guid id)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<RexiDbContext>().Incidents.AsNoTracking().SingleAsync(i => i.Id == id);
    }

    [Fact]
    public async Task Si_la_ia_falla_queda_el_respaldo_y_el_reintento_la_clasifica_y_avisa()
    {
        var ai = new FakeAi();
        using var app = With(ai);
        var owner = await Owner(app);
        var admin = await As("admin@ejemplo.test");
        var before = await Unread(admin);
        var id = (await Created(await owner.PostAsync("/api/v1/me/incidents", Form("Apto 502", "La puerta del ascensor está dañada, llámenme al 300 123 4567")))).GetProperty("id").GetGuid();
        try
        {
            // Se crea con lo que dicen las reglas y queda pendiente. A la IA no le llegó ni el teléfono ni el apartamento.
            var saved = await Stored(id);
            Assert.Equal((Rexi.Domain.Incidents.PrioritySource.Rules, 1), (saved.PrioritySource, saved.TriageAttempts));
            Assert.NotNull(saved.TriageRetryAt);
            Assert.DoesNotContain("4567", ai.Received.Single());
            Assert.DoesNotContain("502", ai.Received.Single());
            Assert.Equal(before, await Unread(admin));

            // Sigue caída: cuenta el intento y lo deja para después.
            Assert.False(await RetryNow(app, id));
            saved = await Stored(id);
            Assert.Equal(2, saved.TriageAttempts);
            Assert.True(saved.TriageRetryAt > DateTimeOffset.UtcNow);

            // Vuelve: la clasifica y, como quedó urgente, avisa una sola vez.
            ai.Answer = () => new TriageResult(Rexi.Domain.Incidents.IncidentCategory.Security, Rexi.Domain.Incidents.IncidentPriority.Urgent, "Alguien puede caer al foso.", Rexi.Domain.Incidents.PrioritySource.Ai);
            Assert.True(await RetryNow(app, id));
            Assert.Equal(before + 1, await Unread(admin));
            Assert.False(await RetryNow(app, id));
            var detail = (await admin.GetFromJsonAsync<JsonElement>($"{Base}/{id}")).GetProperty("incident");
            Assert.Equal(("urgent", "ai", "Alguien puede caer al foso."), (detail.GetProperty("priority").GetString(), detail.GetProperty("prioritySource").GetString(), detail.GetProperty("explanation").GetString()));
            Assert.Null((await Stored(id)).TriageRetryAt);
        }
        finally { await Clean(id.ToString()); }
    }

    [Fact]
    public async Task Lo_que_corrige_la_administracion_mientras_la_ia_responde_no_se_pisa()
    {
        var ai = new FakeAi();
        using var app = With(ai);
        var owner = await Owner(app);
        var admin = await As("admin@ejemplo.test");
        var id = (await Created(await owner.PostAsync("/api/v1/me/incidents", Form("Salón social", "Quisiera comentar algo sobre el salón")))).GetProperty("id").GetGuid();
        try
        {
            Assert.Equal(Rexi.Domain.Incidents.IncidentPriority.Unclassified, (await Stored(id)).Priority);
            ai.Answer = () =>
            {
                var fix = admin.PutAsJsonAsync($"{Base}/{id}/priority", new { priority = "medium" }).GetAwaiter().GetResult();
                Assert.Equal(HttpStatusCode.OK, fix.StatusCode);
                return new TriageResult(Rexi.Domain.Incidents.IncidentCategory.Other, Rexi.Domain.Incidents.IncidentPriority.Low, "Es un comentario.", Rexi.Domain.Incidents.PrioritySource.Ai);
            };
            Assert.True(await RetryNow(app, id));
            var saved = await Stored(id);
            Assert.Equal((Rexi.Domain.Incidents.IncidentPriority.Medium, Rexi.Domain.Incidents.PrioritySource.Person), (saved.Priority, saved.PrioritySource));
            Assert.Null(saved.TriageRetryAt);
        }
        finally { await Clean(id.ToString()); }
    }

    private sealed class FailingTriage : ITriageService
    {
        public Task<TriageResult?> ClassifyAsync(string text, string location, CancellationToken ct) => throw new InvalidOperationException("El servicio no responde");
    }
}
