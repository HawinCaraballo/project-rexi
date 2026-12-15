using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Rexi.Domain.Enums;
using Rexi.Infrastructure.Identity;
using Rexi.Infrastructure.Persistence;

namespace Rexi.IntegrationTests;

[Collection(ApiCollection.Name)]
public class ComplexesEndpointsTests(RexiApiFactory factory)
{
    private const string Admin = "admin@ejemplo.test";
    private static readonly string Demo = DevSeeder.DemoComplexId.ToString();

    private async Task<HttpClient> As(string email)
    {
        var c = factory.CreateClient();
        var res = await c.PostAsJsonAsync("/api/v1/auth/login", new { email, password = RexiApiFactory.Password });
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return c;
    }

    private static object NewComplex(string name = "Edificio de Prueba", string nit = "900.000.009-1") => new
    {
        name, nit, address = "Carrera 1 # 2-3", city = "Cereté", feeMethod = "coefficient", annualBudget = 120_000_000, paymentDeadlineDay = 10,
    };

    [Fact]
    public async Task Mis_conjuntos_muestra_el_de_ejemplo_listo_para_cobrar()
    {
        var list = await (await As(Admin)).GetFromJsonAsync<JsonElement>("/api/v1/complexes");
        var demo = list.EnumerateArray().Single(c => c.GetProperty("id").GetString() == Demo);
        Assert.Equal(40, demo.GetProperty("units").GetInt32());
        Assert.Equal("ready", demo.GetProperty("structureStatus").GetString());
    }

    [Fact]
    public async Task La_estructura_del_ejemplo_suma_100_y_pagina_de_20_en_20()
    {
        var s = await (await As(Admin)).GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{Demo}/structure");
        Assert.Equal(100m, s.GetProperty("coefficientSum").GetDecimal());
        Assert.Equal(2, s.GetProperty("towers").GetArrayLength());
        Assert.False(s.GetProperty("warnings").GetProperty("coefficientsUnbalanced").GetBoolean());
        var units = s.GetProperty("units");
        Assert.Equal(40, units.GetProperty("totalCount").GetInt32());
        Assert.Equal(20, units.GetProperty("items").GetArrayLength());
        Assert.Equal(2, units.GetProperty("totalPages").GetInt32());
        var first = units.GetProperty("items")[0];
        Assert.Equal("Torre A", first.GetProperty("towerName").GetString());
        Assert.Equal("101", first.GetProperty("number").GetString());

        var towerB = s.GetProperty("towers")[1].GetProperty("id").GetString();
        var onlyB = await (await As(Admin)).GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{Demo}/structure?towerId={towerB}");
        Assert.Equal(20, onlyB.GetProperty("units").GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Porteria_no_administra_conjuntos()
    {
        var res = await (await As("porteria@ejemplo.test")).GetAsync("/api/v1/complexes");
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Crear_conjunto_valida_el_NIT()
    {
        var res = await (await As(Admin)).PostAsJsonAsync("/api/v1/complexes", NewComplex(nit: "900000009"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Escríbelo con el dígito de verificación, como 900123456-7", body.GetProperty("errors").GetProperty("nit")[0].GetString());
    }

    [Fact]
    public async Task Crear_conjunto_y_cargar_unidades_a_mano()
    {
        var c = await As(Admin);
        var created = await c.PostAsJsonAsync("/api/v1/complexes", NewComplex());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        var empty = await c.GetFromJsonAsync<JsonElement>("/api/v1/complexes");
        Assert.Equal("empty", empty.EnumerateArray().Single(x => x.GetProperty("id").GetString() == id).GetProperty("structureStatus").GetString());

        // «Torre nueva» crea la torre; 100 % cuadra.
        var first = await c.PostAsJsonAsync($"/api/v1/complexes/{id}/units",
            new { newTowerName = "Torre Única", number = "101", floor = 1, coefficient = 100, assignedParking = 1, parkingSlots = new[] { "P-1" } });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var firstId = (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString();

        // Repetida en la misma torre: error del campo número.
        var towerId = (await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/structure")).GetProperty("towers")[0].GetProperty("id").GetString();
        var dup = await c.PostAsJsonAsync($"/api/v1/complexes/{id}/units", new { towerId, number = "101", coefficient = 1 });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, dup.StatusCode);
        Assert.Equal("La unidad 101 ya existe en la Torre Única",
            (await dup.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("number")[0].GetString());

        // La suma quedaría en 105 %: avisa con 409 y se puede guardar de todos modos.
        var unbalanced = await c.PostAsJsonAsync($"/api/v1/complexes/{id}/units", new { towerId, number = "102", coefficient = 5 });
        Assert.Equal(HttpStatusCode.Conflict, unbalanced.StatusCode);
        var problem = await unbalanced.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("coeficientes-descuadrados", problem.GetProperty("code").GetString());
        Assert.Equal(105m, problem.GetProperty("coefficientSum").GetDecimal());
        Assert.StartsWith("Con este cambio los coeficientes sumarían 105,00 %", problem.GetProperty("title").GetString());

        var forced = await c.PostAsJsonAsync($"/api/v1/complexes/{id}/units", new { towerId, number = "102", coefficient = 5, confirmUnbalanced = true });
        Assert.Equal(HttpStatusCode.Created, forced.StatusCode);
        var s = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/structure");
        Assert.Equal("unbalanced", s.GetProperty("status").GetString());
        Assert.True(s.GetProperty("warnings").GetProperty("coefficientsUnbalanced").GetBoolean());

        // Corregir la primera a 95 % vuelve a cuadrar.
        var fix = await c.PutAsJsonAsync($"/api/v1/units/{firstId}", new { floor = 1, coefficient = 95, assignedParking = 1, parkingSlots = new[] { "P-1" } });
        Assert.Equal(HttpStatusCode.OK, fix.StatusCode);
        Assert.Equal("101", (await fix.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("number").GetString());
        var after = await c.GetFromJsonAsync<JsonElement>($"/api/v1/complexes/{id}/structure");
        Assert.Equal("ready", after.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Una_administradora_no_ve_los_conjuntos_de_otra()
    {
        const string other = "otra-admin@ejemplo.test";
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            if (await users.FindByEmailAsync(other) is null)
            {
                var u = new AppUser { UserName = other, Email = other, EmailConfirmed = true, FullName = "Otra Administradora" };
                await users.CreateAsync(u, RexiApiFactory.Password);
                await users.AddToRoleAsync(u, Roles.Admin);
            }
        }

        var c = await As(other);
        var list = await c.GetFromJsonAsync<JsonElement>("/api/v1/complexes");
        Assert.DoesNotContain(list.EnumerateArray(), x => x.GetProperty("id").GetString() == Demo);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/complexes/{Demo}/structure")).StatusCode);
    }
}
