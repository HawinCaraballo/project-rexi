using System.Globalization;
using System.Text;
using Rexi.Application.Common.Interfaces;

namespace Rexi.Infrastructure.Documents;

/// <summary>
/// PDF 1.4 en A4 (una o más páginas), solo texto en Helvetica con WinAnsiEncoding (cubre tildes y eñes del español).
/// Provisional mientras Ingeniería elige la librería de documentos (*Dato pendiente*).
/// </summary>
public sealed class SimplePdfService : IPdfService
{
    private static readonly Encoding Latin1 = Encoding.Latin1;

    /// <summary>Caracteres por línea del valor (Helvetica 12 en el ancho útil de A4) antes de partirlo.</summary>
    private const int LineChars = 72;
    private const int Bottom = 60;

    public byte[] Render(PdfDocumentSpec document)
    {
        // Una página por cada bloque que cabe; los valores largos (notas) se parten por palabras.
        var pages = new List<StringBuilder> { new() };
        var y = 780;
        void Text(string font, int size, int x, string text) =>
            pages[^1].Append(CultureInfo.InvariantCulture, $"BT /{font} {size} Tf {x} {y} Td ({Escape(text)}) Tj ET\n");

        Text("F2", 20, 56, document.Title);
        y -= 26;
        Text("F1", 11, 56, document.Subtitle);
        y -= 40;
        foreach (var (label, value) in document.Rows)
        {
            var lines = Wrap(value);
            if (y - 14 - (lines.Count * 16) < Bottom)
            {
                pages.Add(new StringBuilder());
                y = 780;
            }
            Text("F1", 9, 56, label);
            y -= 14;
            for (var i = 0; i < lines.Count; i++)
            {
                Text("F2", 12, 56, lines[i]);
                y -= i == lines.Count - 1 ? 28 : 16;
            }
        }

        // 1 catálogo, 2 páginas, 3 y 4 fuentes; luego, por página, su objeto y su contenido.
        var kids = string.Join(" ", pages.Select((_, i) => $"{5 + (i * 2)} 0 R"));
        var objects = new List<byte[]>
        {
            Latin1.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"),
            Latin1.GetBytes($"<< /Type /Pages /Kids [{kids}] /Count {pages.Count} >>"),
            Latin1.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"),
            Latin1.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"),
        };
        for (var i = 0; i < pages.Count; i++)
        {
            var stream = Latin1.GetBytes(pages[i].ToString());
            objects.Add(Latin1.GetBytes($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {6 + (i * 2)} 0 R >>"));
            objects.Add(Latin1.GetBytes($"<< /Length {stream.Length} >>\nstream\n").Concat(stream).Concat(Latin1.GetBytes("\nendstream")).ToArray());
        }

        using var pdf = new MemoryStream();
        void Write(string s) => pdf.Write(Latin1.GetBytes(s));
        Write("%PDF-1.4\n");
        var offsets = new List<long>();
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(pdf.Position);
            Write($"{i + 1} 0 obj\n");
            pdf.Write(objects[i]);
            Write("\nendobj\n");
        }
        var xref = pdf.Position;
        Write($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) Write($"{o:0000000000} 00000 n \n");
        Write($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return pdf.ToArray();
    }

    private static List<string> Wrap(string text)
    {
        var lines = new List<string>();
        foreach (var paragraph in text.Replace("\r", "").Split('\n'))
        {
            var line = "";
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.Length > 0 && line.Length + 1 + word.Length > LineChars)
                {
                    lines.Add(line);
                    line = "";
                }
                line = line.Length == 0 ? word : $"{line} {word}";
            }
            lines.Add(line);
        }
        return lines;
    }

    private static string Escape(string s) => s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
}
