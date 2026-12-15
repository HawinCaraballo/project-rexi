namespace Rexi.Application.Common.Interfaces;

/// <summary>Archivos subidos (comprobantes). En producción, Azure Blob Storage (docs/architecture); *Dato pendiente*.</summary>
public interface IStorageService
{
    /// <summary>Guarda el archivo y devuelve su llave.</summary>
    Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken ct);
    /// <summary>Abre el archivo; null si ya no existe.</summary>
    Stream? Open(string key);
    /// <summary>Borra el archivo si existe.</summary>
    void Delete(string key);
}
