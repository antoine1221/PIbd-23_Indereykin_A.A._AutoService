using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using S = DocumentFormat.OpenXml.Spreadsheet;

namespace ProjectAutoService.Reports;

internal sealed class ExcelBuilder
{
    private readonly double[] widths;
    private readonly S.SheetData data = new();
    private readonly S.MergeCells merges = new();
    private uint rowNumber, headerRow;

    public ExcelBuilder(params double[] columnWidths)
    {
        if (columnWidths.Length is < 1 or > 16384 || columnWidths.Any(w => !double.IsFinite(w) || w < 1 || w > 255))
            throw new ArgumentException("Некорректная ширина или количество столбцов.");
        widths = columnWidths.ToArray();
    }

    public void AddTitle(string text) => AddBand(text, 1, 32);
    public void AddText(string text) => AddBand(text, 2, 22);

    private void AddBand(string text, uint style, double height)
    {
        var row = Row();
        row.Append(Cell(0, text, style));
        row.Height = Math.Min(409, Math.Max(height, Lines(text, widths.Sum()) * 18 + 6));
        row.CustomHeight = true;
        if (widths.Length > 1)
            merges.Append(new S.MergeCell { Reference = $"A{rowNumber}:{ColumnName(widths.Length - 1)}{rowNumber}" });
    }

    public void AddTable(string[] headers, IEnumerable<object?[]> rows, object?[] totals)
    {
        if (headerRow != 0 || headers.Length != widths.Length || totals.Length != widths.Length || headers.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Проверьте заголовки и число столбцов таблицы.");
        headerRow = rowNumber + 1;
        AddRow(headers, 3);
        foreach (var values in rows) AddRow(values, 4);
        AddRow(totals, 6);
    }

    private void AddRow(object?[] values, uint style)
    {
        if (values.Length != widths.Length) throw new ArgumentException("Число ячеек не совпадает с числом столбцов.");
        var row = Row();
        for (var i = 0; i < values.Length; i++)
            row.Append(Cell(i, values[i], values[i] is DateTime ? 5U : style));
        var lines = values.Select((v, i) => v is string text ? Lines(text, widths[i]) : 1).Max();
        row.Height = Math.Min(409, Math.Max(24, lines * 17 + 7));
        row.CustomHeight = true;
    }

    private S.Row Row()
    {
        if (rowNumber >= 1048576) throw new InvalidOperationException("Отчёт превышает лимит строк Excel. Сократите период.");
        var row = new S.Row { RowIndex = ++rowNumber };
        data.Append(row);
        return row;
    }

    private S.Cell Cell(int index, object? value, uint style)
    {
        var cell = new S.Cell { CellReference = ColumnName(index) + rowNumber, StyleIndex = style };
        switch (value)
        {
            case null: break;
            case DateTime date:
                cell.CellValue = new S.CellValue(date.ToOADate().ToString("R", CultureInfo.InvariantCulture));
                break;
            case int or long or decimal or double:
                cell.CellValue = new S.CellValue(Convert.ToString(value, CultureInfo.InvariantCulture)!);
                break;
            case string text:
                cell.DataType = S.CellValues.InlineString;
                cell.InlineString = new S.InlineString(new S.Text(text) { Space = SpaceProcessingModeValues.Preserve });
                break;
            default: throw new ArgumentException("Неподдерживаемый тип ячейки Excel.");
        }
        return cell;
    }

    private static int Lines(string text, double width)
    {
        var chars = Math.Max(1, (int)(width * 0.78) - 2);
        return text.Replace("\r", "").Split('\n').Sum(line => Math.Max(1, (int)Math.Ceiling((double)line.Length / chars)));
    }

    private static string ColumnName(int index)
    {
        var name = "";
        for (var n = index + 1; n > 0; n = (n - 1) / 26) name = (char)('A' + (n - 1) % 26) + name;
        return name;
    }

    public void Save(string path)
    {
        using var document = SpreadsheetDocument.Create(path, SpreadsheetDocumentType.Workbook);
        var book = document.AddWorkbookPart();
        var sheet = book.AddNewPart<WorksheetPart>();
        var styles = book.AddNewPart<WorkbookStylesPart>();
        styles.Stylesheet = Styles();
        var columns = new S.Columns(widths.Select((w, i) => new S.Column { Min = (uint)i + 1, Max = (uint)i + 1, Width = w, CustomWidth = true }));
        sheet.Worksheet = new S.Worksheet(new S.SheetProperties(new S.PageSetupProperties { FitToPage = true }), columns, data);
        if (merges.HasChildren) sheet.Worksheet.Append(merges);
        sheet.Worksheet.Append(new S.PageMargins { Left = 0.35, Right = 0.35, Top = 0.5, Bottom = 0.5, Header = 0.2, Footer = 0.2 },
            new S.PageSetup { PaperSize = 9U, Orientation = S.OrientationValues.Landscape, FitToWidth = 1, FitToHeight = 0 });
        const string name = "Операции";
        book.Workbook = new S.Workbook(new S.Sheets(new S.Sheet { Id = book.GetIdOfPart(sheet), SheetId = 1, Name = name }));
        if (headerRow > 0)
            book.Workbook.Append(new S.DefinedNames(new S.DefinedName { Name = "_xlnm.Print_Titles", LocalSheetId = 0, Text = $"'{name}'!${headerRow}:${headerRow}" }));
    }

    private static S.Stylesheet Styles()
    {
        static S.Font Font(double size, bool bold, string rgb)
        {
            var font = new S.Font();
            if (bold) font.Append(new S.Bold());
            font.Append(new S.FontSize { Val = size }, new S.Color { Rgb = rgb }, new S.FontName { Val = "Calibri" });
            return font;
        }
        static S.Fill Fill(string color) => new(new S.PatternFill(new S.ForegroundColor { Rgb = color }) { PatternType = S.PatternValues.Solid });
        static S.CellFormat Format(uint font, uint fill, uint border, uint num = 0) => new(new S.Alignment { Vertical = S.VerticalAlignmentValues.Center, WrapText = true })
            { FontId = font, FillId = fill, BorderId = border, NumberFormatId = num, FormatId = 0, ApplyAlignment = true, ApplyNumberFormat = num != 0, ApplyFont = true, ApplyFill = true, ApplyBorder = true };
        return new S.Stylesheet(
            new S.NumberingFormats(new S.NumberingFormat { NumberFormatId = 164, FormatCode = "dd.mm.yyyy hh:mm" }) { Count = 1 },
            new S.Fonts(Font(11, false, "FF1F2937"), Font(16, true, "FFFFFFFF"), Font(11, true, "FFFFFFFF"), Font(11, true, "FF17334A")) { Count = 4 },
            new S.Fills(new S.Fill(new S.PatternFill { PatternType = S.PatternValues.None }), new S.Fill(new S.PatternFill { PatternType = S.PatternValues.Gray125 }), Fill("FF204965"), Fill("FFE5EEF3")) { Count = 4 },
            new S.Borders(new S.Border(), new S.Border(new S.LeftBorder { Style = S.BorderStyleValues.Thin }, new S.RightBorder { Style = S.BorderStyleValues.Thin }, new S.TopBorder { Style = S.BorderStyleValues.Thin }, new S.BottomBorder { Style = S.BorderStyleValues.Thin }, new S.DiagonalBorder())) { Count = 2 },
            new S.CellStyleFormats(new S.CellFormat()) { Count = 1 },
            new S.CellFormats(Format(0, 0, 0), Format(1, 2, 0), Format(0, 0, 0), Format(2, 2, 1), Format(0, 0, 1), Format(0, 0, 1, 164), Format(3, 3, 1)) { Count = 7 },
            new S.CellStyles(new S.CellStyle { Name = "Normal", FormatId = 0, BuiltinId = 0 }) { Count = 1 });
    }
}
