using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using Rexi.Application.Residential.Imports;

namespace Rexi.Infrastructure.Residential;

/// <summary>Lee la plantilla en .xlsx (ClosedXML) o .csv (coma o punto y coma; UTF-8 o Windows-1252).</summary>
public sealed class StructureFileReader(ILogger<StructureFileReader> log) : IStructureFileReader
{
    public async Task<StructureFile?> ReadAsync(Stream content, string fileName, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        buffer.Position = 0;
        try
        {
            return Path.GetExtension(fileName).Equals(".csv", StringComparison.OrdinalIgnoreCase) ? ReadCsv(buffer.ToArray()) : ReadXlsx(buffer);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogInformation(ex, "No se pudo leer el archivo {File}", fileName);
            return null;
        }
    }

    private static StructureFile? ReadXlsx(Stream stream)
    {
        using var book = new XLWorkbook(stream);
        var budgetKey = ImportParsing.Key(ImportParsing.BudgetSheet);
        var sheet = book.Worksheets.FirstOrDefault(w => ImportParsing.Key(w.Name) != budgetKey);
        if (sheet is null) return null;

        var used = sheet.RangeUsed();
        if (used is null) return new StructureFile([], [], Budget(book));
        var headerRow = used.FirstRow();
        var headers = headerRow.Cells().Select(c => (Col: c.Address.ColumnNumber, Name: Text(c))).Where(h => h.Name.Length > 0).ToList();

        var rows = new List<StructureFileRow>();
        foreach (var row in used.Rows().Skip(1))
        {
            var cells = new Dictionary<string, string>();
            foreach (var (col, name) in headers) cells.TryAdd(name, Text(sheet.Cell(row.RowNumber(), col)));
            if (cells.Values.Any(v => v.Length > 0)) rows.Add(new StructureFileRow(row.RowNumber(), cells));
        }
        return new StructureFile(headers.Select(h => h.Name).ToList(), rows, Budget(book));
    }

    /// <summary>Hoja «Conjunto»: la fila cuya primera celda dice «Presupuesto anual…»; el valor, en la celda siguiente.</summary>
    private static string? Budget(XLWorkbook book)
    {
        var sheet = book.Worksheets.FirstOrDefault(w => ImportParsing.Key(w.Name) == ImportParsing.Key(ImportParsing.BudgetSheet));
        var label = sheet?.RangeUsed()?.Rows().FirstOrDefault(r => ImportParsing.Key(Text(r.Cell(1))).StartsWith("presupuesto anual"));
        if (label is null) return null;
        var value = Text(label.Cell(2));
        return value.Length > 0 ? value : null;
    }

    /// <summary>
    /// Texto de la celda sin perder decimales: un número se escribe completo (0.028125); si la celda tiene
    /// formato de porcentaje, se escribe como porcentaje (2.8125%).
    /// </summary>
    private static string Text(IXLCell cell)
    {
        var v = cell.Value;
        if (v.IsBlank) return "";
        if (v.IsNumber)
        {
            var n = v.GetNumber();
            var percent = cell.Style.NumberFormat.Format.Contains('%') || cell.Style.NumberFormat.NumberFormatId is 9 or 10;
            return percent
                ? ((decimal)n * 100).ToString("0.##########", CultureInfo.InvariantCulture) + "%"
                : ((decimal)n).ToString("0.##########", CultureInfo.InvariantCulture);
        }
        if (v.IsText) return v.GetText().Trim();
        return cell.GetFormattedString().Trim();
    }

    private static StructureFile ReadCsv(byte[] bytes)
    {
        string text;
        try { text = new UTF8Encoding(false, true).GetString(bytes); }
        catch (DecoderFallbackException) { text = Encoding.Latin1.GetString(bytes); }
        text = text.TrimStart('﻿');

        var lines = Records(text).ToList();
        if (lines.Count == 0) return new StructureFile([], [], null);
        var first = lines[0].Line;
        var sep = first.Count(c => c == ';') >= first.Count(c => c == ',') ? ';' : ',';

        var headers = Split(first, sep).Select(h => h.Trim()).ToList();
        var rows = new List<StructureFileRow>();
        foreach (var (line, number) in lines.Skip(1))
        {
            var values = Split(line, sep);
            var cells = new Dictionary<string, string>();
            for (var i = 0; i < headers.Count; i++)
                if (headers[i].Length > 0) cells.TryAdd(headers[i], i < values.Count ? values[i].Trim() : "");
            if (cells.Values.Any(v => v.Length > 0)) rows.Add(new StructureFileRow(number, cells));
        }
        return new StructureFile(headers.Where(h => h.Length > 0).ToList(), rows, null);
    }

    /// <summary>Renglones del CSV respetando saltos de línea dentro de comillas; con su número de fila en el archivo.</summary>
    private static IEnumerable<(string Line, int Number)> Records(string text)
    {
        var sb = new StringBuilder();
        var quoted = false;
        var number = 1;
        var start = 1;
        foreach (var ch in text)
        {
            if (ch == '"') quoted = !quoted;
            if (ch == '\n')
            {
                number++;
                if (!quoted)
                {
                    yield return (sb.ToString().TrimEnd('\r'), start);
                    sb.Clear();
                    start = number;
                    continue;
                }
            }
            sb.Append(ch);
        }
        if (sb.Length > 0) yield return (sb.ToString().TrimEnd('\r'), start);
    }

    private static List<string> Split(string line, char sep)
    {
        var result = new List<string>();
        var sb = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                else quoted = !quoted;
            }
            else if (ch == sep && !quoted) { result.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(ch);
        }
        result.Add(sb.ToString());
        return result;
    }
}
