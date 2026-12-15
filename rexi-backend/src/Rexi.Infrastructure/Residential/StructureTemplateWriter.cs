using ClosedXML.Excel;
using Rexi.Application.Residential.Imports;

namespace Rexi.Infrastructure.Residential;

/// <summary>Plantilla de F1: hoja «Unidades» con una fila por unidad y hoja «Conjunto» con el presupuesto anual.</summary>
public sealed class StructureTemplateWriter : IStructureTemplateWriter
{
    public byte[] Write(decimal? annualBudget)
    {
        using var book = new XLWorkbook();
        var units = book.AddWorksheet("Unidades");
        for (var i = 0; i < ImportParsing.Columns.Length; i++)
        {
            var cell = units.Cell(1, i + 1);
            cell.Value = ImportParsing.Columns[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#EEF1F6");
        }
        // Texto en las columnas que no son cifras, para que Excel no cambie «0101» ni «1-2».
        foreach (var col in new[] { 1, 2, 9, 10 }) units.Column(col).Style.NumberFormat.Format = "@";
        units.SheetView.FreezeRows(1);
        units.Columns(1, ImportParsing.Columns.Length).Width = 22;

        var complex = book.AddWorksheet(ImportParsing.BudgetSheet);
        complex.Cell(1, 1).Value = ImportParsing.BudgetLabel;
        complex.Cell(1, 1).Style.Font.Bold = true;
        if (annualBudget is { } b) complex.Cell(1, 2).Value = b;
        complex.Cell(1, 2).Style.NumberFormat.Format = "$ #,##0";
        complex.Column(1).Width = 30;
        complex.Column(2).Width = 20;

        using var ms = new MemoryStream();
        book.SaveAs(ms);
        return ms.ToArray();
    }
}
