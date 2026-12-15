using Microsoft.Extensions.Configuration;
using Rexi.Application.Common.Interfaces;

namespace Rexi.Infrastructure.Services;

/// <summary>
/// Almacenamiento de desarrollo en disco (`Storage:Path`, por defecto la carpeta temporal del sistema: el contenedor no puede escribir en /app).
/// *Dato pendiente:* Azure Blob Storage en producción, como dice docs/architecture.
/// </summary>
public sealed class LocalStorageService(IConfiguration config) : IStorageService
{
    private string Root => config["Storage:Path"] ?? Path.Combine(Path.GetTempPath(), "rexi-uploads");

    public Task<Stream?> OpenAsync(string key, CancellationToken ct)
    {
        var root = Path.GetFullPath(Root);
        var path = Path.GetFullPath(Path.Combine(root, key));
        // La llave la genera el servidor; aun así, nunca se lee fuera de la carpeta.
        return Task.FromResult<Stream?>(path.StartsWith(root, StringComparison.Ordinal) && File.Exists(path) ? File.OpenRead(path) : null);
    }

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        var root = Path.GetFullPath(Root);
        var path = Path.GetFullPath(Path.Combine(root, key));
        if (path.StartsWith(root, StringComparison.Ordinal) && File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken ct)
    {
        var root = Root;
        var key = $"{folder}/{Guid.CreateVersion7()}{extension}";
        var path = Path.Combine(root, key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = File.Create(path);
        await content.CopyToAsync(file, ct);
        return key;
    }
}
