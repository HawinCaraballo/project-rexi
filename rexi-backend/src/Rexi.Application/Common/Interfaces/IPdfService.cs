namespace Rexi.Application.Common.Interfaces;

/// <summary>Un documento sencillo: título, subtítulo y pares etiqueta–valor.</summary>
public sealed record PdfDocumentSpec(string Title, string Subtitle, IReadOnlyList<(string Label, string Value)> Rows);

/// <summary>
/// Genera PDF (recibos, paz y salvo). La librería definitiva la decide Ingeniería (*Dato pendiente*);
/// mientras tanto hay una implementación mínima de solo texto, sin dependencias.
/// </summary>
public interface IPdfService
{
    byte[] Render(PdfDocumentSpec document);
}
