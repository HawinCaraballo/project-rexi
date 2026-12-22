using Microsoft.Extensions.Logging;
using Rexi.Application.Knowledge;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Rexi.Infrastructure.Knowledge;

/// <summary>Texto de los PDF con PdfPig (Apache 2.0). No hace OCR: un documento escaneado sale sin texto.</summary>
public sealed class PdfTextReader(ILogger<PdfTextReader> logger) : IPdfTextReader
{
    public IReadOnlyList<string>? ReadPages(Stream pdf)
    {
        try
        {
            using var doc = PdfDocument.Open(pdf);
            return doc.GetPages().Select(p => ContentOrderTextExtractor.GetText(p)).ToList();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Dañado, con contraseña o mal formado: para el bot es lo mismo que no tener texto.
            logger.LogWarning(ex, "No se pudo leer el texto de un PDF");
            return null;
        }
    }
}
