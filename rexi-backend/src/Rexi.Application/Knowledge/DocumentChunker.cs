using System.Text;
using System.Text.RegularExpressions;

namespace Rexi.Application.Knowledge;

public sealed record TextChunk(int Page, string? Section, string Text);

/// <summary>
/// Parte el texto de un documento en trozos para el bot. Un artículo o capítulo abre un trozo nuevo, así la cita dice de dónde sale;
/// lo que pasa de <see cref="MaxChars"/> (unos 500 tokens) se divide repitiendo el final del trozo anterior.
/// </summary>
public static partial class DocumentChunker
{
    public const int MaxChars = 2000;
    public const int Overlap = 200;
    /// <summary>Con menos texto que esto el PDF se toma como escaneado.</summary>
    public const int MinReadable = 40;

    // Solo títulos: empieza la línea en mayúscula y tras el número hay puntuación o nada. «artículo 29 de la Ley 675» no abre sección.
    [GeneratedRegex(@"^(?<kind>ART[ÍI]CULO|Art[íi]culo|ART\.?|Art\.|CAP[ÍI]TULO|Cap[íi]tulo|T[ÍI]TULO|T[íi]tulo)\s+(?<num>\d{1,4}|[IVXLC]{1,7})\s*[°ºª]?\s*(?:[.:\-–—]|$)")]
    private static partial Regex Heading();

    [GeneratedRegex(@"[ \t\u00A0]+")]
    private static partial Regex Spaces();

    public static IReadOnlyList<TextChunk> Split(IReadOnlyList<string> pages)
    {
        var chunks = new List<TextChunk>();
        var text = new StringBuilder();
        string? section = null;
        var page = 1;
        var fresh = true; // El trozo aún no tiene texto propio: su página será la de la próxima línea.
        var onlyHeading = false; // Lo acumulado es apenas el título de un capítulo: se queda con su primer artículo.

        void Flush()
        {
            var t = text.ToString().Trim();
            if (t.Length > 0) chunks.Add(new TextChunk(page, section, t));
            text.Clear();
            fresh = true;
        }

        for (var i = 0; i < pages.Count; i++)
        {
            foreach (var raw in pages[i].Split('\n'))
            {
                // PostgreSQL no guarda el carácter nulo, que algunos PDF traen.
                var line = Spaces().Replace(raw.Replace("\0", ""), " ").Trim();
                if (line.Length == 0) continue;
                if (Heading().Match(line) is { Success: true } m)
                {
                    var isArticle = m.Groups["kind"].Value[0] == 'A';
                    if (!(onlyHeading && isArticle && text.Length < Overlap)) Flush();
                    section = $"{(isArticle ? "art." : m.Groups["kind"].Value[0] == 'C' ? "cap." : "tít.")} {m.Groups["num"].Value}";
                    onlyHeading = !isArticle;
                }
                foreach (var piece in Pieces(line))
                {
                    if (text.Length > 0 && text.Length + piece.Length + 1 > MaxChars)
                    {
                        var tail = Tail(text.ToString());
                        Flush();
                        text.Append(tail);
                    }
                    if (fresh) page = i + 1;
                    fresh = false;
                    if (text.Length > 0) text.Append('\n');
                    text.Append(piece);
                }
            }
        }
        Flush();
        return chunks;
    }

    public static bool IsReadable(IReadOnlyList<string> pages) => pages.Sum(p => p.Count(char.IsLetterOrDigit)) >= MinReadable;

    private static string Tail(string text)
    {
        if (text.Length <= Overlap) return text;
        var tail = text[^Overlap..];
        var space = tail.IndexOfAny([' ', '\n']);
        return space < 0 ? tail : tail[(space + 1)..];
    }

    /// <summary>Una línea más larga que un trozo (PDF sin saltos) se corta por palabras.</summary>
    private static IEnumerable<string> Pieces(string line)
    {
        const int max = MaxChars - Overlap - 1;
        while (line.Length > max)
        {
            var cut = line.LastIndexOf(' ', max - 1);
            if (cut <= 0) cut = max;
            yield return line[..cut];
            line = line[cut..].TrimStart();
        }
        if (line.Length > 0) yield return line;
    }
}
