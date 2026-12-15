using System.Globalization;
using System.Text;
using Rexi.Application.Common.Interfaces;

namespace Rexi.Infrastructure.Documents;

/// <summary>
/// PDF 1.4 de una página A4, solo texto en Helvetica con WinAnsiEncoding (cubre tildes y eñes del español).
/// Provisional mientras Ingeniería elige la librería de documentos (*Dato pendiente*).
/// </summary>
public sealed class SimplePdfService : IPdfService
{
    private static readonly Encoding Latin1 = Encoding.Latin1;

    public byte[] Render(PdfDocumentSpec document)
    {
        var content = new StringBuilder();
        var y = 780;
        void Text(string font, int size, int x, string text) =>
            content.Append(CultureInfo.InvariantCulture, $"BT /{font} {size} Tf {x} {y} Td ({Escape(text)}) Tj ET\n");

        Text("F2", 20, 56, document.Title);
        y -= 26;
        Text("F1", 11, 56, document.Subtitle);
        y -= 40;
        foreach (var (label, value) in document.Rows)
        {
            Text("F1", 9, 56, label);
            y -= 14;
            Text("F2", 12, 56, value);
            y -= 28;
        }

        var stream = Latin1.GetBytes(content.ToString());
        var objects = new List<byte[]>
        {
            Latin1.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"),
            Latin1.GetBytes("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"),
            Latin1.GetBytes("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>"),
            Latin1.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"),
            Latin1.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"),
            Latin1.GetBytes($"<< /Length {stream.Length} >>\nstream\n").Concat(stream).Concat(Latin1.GetBytes("\nendstream")).ToArray(),
        };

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

    private static string Escape(string s) => s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
}
