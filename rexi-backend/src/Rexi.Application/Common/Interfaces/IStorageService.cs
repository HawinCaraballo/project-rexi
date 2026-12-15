namespace Rexi.Application.Common.Interfaces;

/// <summary>
/// Archivos subidos (comprobantes, tarjetas, fotos). Hoy: Supabase Storage (`Storage:Provider=supabase`)
/// o disco local para desarrollo. Azure Blob Storage queda como *Dato pendiente* (docs/architecture).
/// </summary>
public interface IStorageService
{
    /// <summary>Guarda el archivo y devuelve su llave.</summary>
    Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken ct);
    /// <summary>Abre el archivo; null si ya no existe.</summary>
    Task<Stream?> OpenAsync(string key, CancellationToken ct);
    /// <summary>Borra el archivo si existe.</summary>
    Task DeleteAsync(string key, CancellationToken ct);
}
