using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Configuration;
using Rexi.Application.Common.Interfaces;

namespace Rexi.Infrastructure.Services;

/// <summary>
/// Almacenamiento en Supabase Storage (API REST), en un bucket **privado**: la API es la única que lee y escribe,
/// con la llave de servicio (`Supabase:ServiceKey`, secreta, solo en el servidor). Los archivos nunca se sirven por URL pública.
/// Configuración: `Storage:Provider=supabase`, `Supabase:Url`, `Supabase:ServiceKey` y `Supabase:Bucket` (por defecto `rexi-files`).
/// </summary>
public sealed class SupabaseStorageService : IStorageService
{
    public const string HttpClientName = "supabase-storage";

    private readonly IHttpClientFactory _http;
    private readonly string _bucket;

    public SupabaseStorageService(IHttpClientFactory http, IConfiguration config)
    {
        _http = http;
        _bucket = config["Supabase:Bucket"] ?? "rexi-files";
    }

    /// <summary>Cliente con la dirección del proyecto y la llave de servicio ya puestas.</summary>
    public static void Configure(HttpClient client, IConfiguration config)
    {
        var url = config["Supabase:Url"];
        var key = config["Supabase:ServiceKey"];
        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("Storage:Provider=supabase exige Supabase:Url y Supabase:ServiceKey.");
        client.BaseAddress = new Uri(url.TrimEnd('/') + "/storage/v1/object/");
        client.DefaultRequestHeaders.Add("apikey", key);
        // La llave nueva (`sb_secret_…`) viaja solo en `apikey`; la antigua `service_role` es un JWT y va también como Bearer.
        if (key.StartsWith("eyJ", StringComparison.Ordinal))
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
        client.Timeout = TimeSpan.FromSeconds(60);
    }

    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken ct)
    {
        var key = $"{folder}/{Guid.CreateVersion7()}{extension}";
        using var body = new StreamContent(content);
        body.Headers.ContentType = new MediaTypeHeaderValue(ContentTypeOf(extension));
        using var request = new HttpRequestMessage(HttpMethod.Post, ObjectPath(key)) { Content = body };
        request.Headers.Add("x-upsert", "false");
        using var response = await _http.CreateClient(HttpClientName).SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Supabase Storage no guardó el archivo ({(int)response.StatusCode}): {await response.Content.ReadAsStringAsync(ct)}");
        return key;
    }

    public async Task<Stream?> OpenAsync(string key, CancellationToken ct)
    {
        // authenticated/ lee con la llave de servicio, aunque el bucket sea privado.
        var response = await _http.CreateClient(HttpClientName)
            .GetAsync("authenticated/" + ObjectPath(key), HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            response.Dispose();
            return null; // Supabase responde 400 o 404 según la versión cuando el objeto no existe.
        }
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStreamAsync(ct);
    }

    public async Task DeleteAsync(string key, CancellationToken ct)
    {
        using var response = await _http.CreateClient(HttpClientName).DeleteAsync(ObjectPath(key), ct);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest) return;
        response.EnsureSuccessStatusCode();
    }

    private string ObjectPath(string key) =>
        $"{Uri.EscapeDataString(_bucket)}/{string.Join('/', key.Split('/').Select(Uri.EscapeDataString))}";

    private static string ContentTypeOf(string extension) => extension.ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".heic" => "image/heic",
        ".webp" => "image/webp",
        _ => "application/octet-stream",
    };
}
