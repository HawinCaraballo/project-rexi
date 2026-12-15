using System.Net;
using Microsoft.Extensions.Configuration;
using Rexi.Infrastructure.Services;

namespace Rexi.UnitTests.Services;

/// <summary>Almacenamiento en Supabase Storage: rutas, llave de servicio y objetos que ya no existen.</summary>
public sealed class SupabaseStorageServiceTests
{
    private sealed class Handler(HttpStatusCode status, string body = "") : HttpMessageHandler
    {
        public HttpRequestMessage? Last { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Last = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }

    private sealed class Factory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private static IConfiguration Config() => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Supabase:Url"] = "https://abc.supabase.co/",
        ["Supabase:ServiceKey"] = "eyJllave.de.prueba",
        ["Supabase:Bucket"] = "rexi-files",
    }).Build();

    private static (SupabaseStorageService Service, Handler Handler) Build(HttpStatusCode status, string body = "")
    {
        var handler = new Handler(status, body);
        var client = new HttpClient(handler);
        SupabaseStorageService.Configure(client, Config());
        return (new SupabaseStorageService(new Factory(client), Config()), handler);
    }

    [Fact]
    public async Task Guarda_en_el_bucket_con_la_llave_de_servicio()
    {
        var (service, handler) = Build(HttpStatusCode.OK, "{}");

        var key = await service.SaveAsync(new MemoryStream([1, 2, 3]), "comprobantes/abc", ".pdf", default);

        Assert.StartsWith("comprobantes/abc/", key);
        Assert.EndsWith(".pdf", key);
        Assert.Equal(HttpMethod.Post, handler.Last!.Method);
        Assert.Equal($"https://abc.supabase.co/storage/v1/object/rexi-files/{key}", handler.Last.RequestUri!.ToString());
        Assert.Equal("Bearer", handler.Last.Headers.Authorization!.Scheme);
        Assert.Equal("eyJllave.de.prueba", handler.Last.Headers.Authorization.Parameter);
        Assert.Equal("application/pdf", handler.Last.Content!.Headers.ContentType!.MediaType);
    }

    [Fact]
    public void La_llave_nueva_viaja_solo_en_apikey_y_la_jwt_tambien_como_Bearer()
    {
        var nueva = new HttpClient();
        SupabaseStorageService.Configure(nueva, new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Supabase:Url"] = "https://abc.supabase.co", ["Supabase:ServiceKey"] = "sb_secret_x" }).Build());
        Assert.Null(nueva.DefaultRequestHeaders.Authorization);
        Assert.Equal("sb_secret_x", nueva.DefaultRequestHeaders.GetValues("apikey").Single());

        var jwt = new HttpClient();
        SupabaseStorageService.Configure(jwt, new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Supabase:Url"] = "https://abc.supabase.co", ["Supabase:ServiceKey"] = "eyJabc.def.ghi" }).Build());
        Assert.Equal("eyJabc.def.ghi", jwt.DefaultRequestHeaders.Authorization!.Parameter);
    }

    [Fact]
    public async Task Si_Supabase_rechaza_la_subida_falla_con_el_motivo()
    {
        var (service, _) = Build(HttpStatusCode.Forbidden, "{\"message\":\"nope\"}");

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SaveAsync(new MemoryStream([1]), "encomiendas", ".jpg", default));

        Assert.Contains("403", error.Message);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task Un_objeto_que_no_existe_se_abre_como_nulo(HttpStatusCode status)
    {
        var (service, handler) = Build(status);

        Assert.Null(await service.OpenAsync("tarjetas/x/y.png", default));
        Assert.Equal("https://abc.supabase.co/storage/v1/object/authenticated/rexi-files/tarjetas/x/y.png", handler.Last!.RequestUri!.ToString());
    }

    [Fact]
    public async Task Abre_el_contenido_si_existe()
    {
        var (service, _) = Build(HttpStatusCode.OK, "contenido");

        await using var stream = (await service.OpenAsync("tarjetas/x/y.png", default))!;
        Assert.Equal("contenido", await new StreamReader(stream).ReadToEndAsync());
    }

    [Fact]
    public async Task Borrar_algo_que_ya_no_existe_no_falla()
    {
        var (service, handler) = Build(HttpStatusCode.NotFound);

        await service.DeleteAsync("tarjetas/x/y.png", default);

        Assert.Equal(HttpMethod.Delete, handler.Last!.Method);
    }

    [Fact]
    public void Sin_url_o_llave_no_arranca()
    {
        var empty = new ConfigurationBuilder().Build();
        Assert.Throws<InvalidOperationException>(() => SupabaseStorageService.Configure(new HttpClient(), empty));
    }
}
