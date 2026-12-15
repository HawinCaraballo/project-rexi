using Microsoft.Extensions.Configuration;
using Rexi.Application.Common.Interfaces;

namespace Rexi.Infrastructure.Services;

/// <summary>
/// Almacenamiento de desarrollo en disco (`Storage:Path`, por defecto la carpeta temporal del sistema: el contenedor no puede escribir en /app).
/// *Dato pendiente:* Azure Blob Storage en producción, como dice docs/architecture.
/// </summary>
public sealed class LocalStorageService(IConfiguration config) : IStorageService
{
    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken ct)
    {
        var root = config["Storage:Path"] ?? Path.Combine(Path.GetTempPath(), "rexi-uploads");
        var key = $"{folder}/{Guid.CreateVersion7()}{extension}";
        var path = Path.Combine(root, key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = File.Create(path);
        await content.CopyToAsync(file, ct);
        return key;
    }
}
