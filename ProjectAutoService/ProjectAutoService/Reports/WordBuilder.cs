using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace ProjectAutoService.Reports;

internal sealed class WordBuilder
{
    private const int PageContentWidth = 9600; // Ширина между полями страницы A4, в двадцатых долях пункта.
    private readonly W.Body _body = new();

    public void AddHeading(string text, bool title = false) =>
        _body.Append(Paragraph(text, title ? "ReportTitle" : "SectionHeading"));

    public void AddText(string text) => _body.Append(Paragraph(text, "BodyText"));

    public void AddTable(int[] widths, IEnumerable<string[]> rows)
    {
        if (widths.Length == 0 || widths.Any(w => w <= 0) || widths.Sum() != PageContentWidth)
            throw new ArgumentException("Ширины колонок не соответствуют ширине страницы.", nameof(widths));

        var lines = rows.ToList();
        if (lines.Count == 0 || lines.Any(row => row.Length != widths.Length))
            throw new ArgumentException("Укажите шапку и одинаковое количество ячеек в строках.", nameof(rows));

        var borders = new W.TableBorders();
        foreach (var border in new W.BorderType[] { new W.TopBorder(), new W.LeftBorder(), new W.BottomBorder(),
                     new W.RightBorder(), new W.InsideHorizontalBorder(), new W.InsideVerticalBorder() })
        {
            border.Val = W.BorderValues.Single;
            border.Size = 4U;
            border.Color = "A9BBC4";
            borders.Append(border);
        }
        var table = new W.Table(new W.TableProperties(
            new W.TableWidth { Type = W.TableWidthUnitValues.Dxa, Width = PageContentWidth.ToString(CultureInfo.InvariantCulture) },
            borders, new W.TableLayout { Type = W.TableLayoutValues.Fixed }));
        table.Append(new W.TableGrid(widths.Select(width => new W.GridColumn { Width = width.ToString(CultureInfo.InvariantCulture) })));

        var header = new W.TableRow(new W.TableRowProperties(new W.CantSplit(), new W.TableHeader()));
        header.Append(lines.First().Select((value, index) => Cell(value, widths[index], true)));
        table.Append(header);
        foreach (var row in lines.Skip(1))
            table.Append(new W.TableRow(row.Select((value, index) => Cell(value, widths[index], false))));
        if (lines.Count == 1)
        {
            var cell = Cell("В справочнике пока нет записей.", PageContentWidth, false);
            cell.TableCellProperties!.Append(new W.GridSpan { Val = widths.Length });
            table.Append(new W.TableRow(cell));
        }
        _body.Append(table);
    }

    private static W.TableCell Cell(string value, int width, bool header)
    {
        var properties = new W.TableCellProperties(new W.TableCellWidth
            { Type = W.TableWidthUnitValues.Dxa, Width = width.ToString(CultureInfo.InvariantCulture) });
        if (header) properties.Append(new W.Shading { Val = W.ShadingPatternValues.Clear, Fill = "25495A" });
        return new W.TableCell(properties, Paragraph(value, header ? "ColumnHeading" : "CellText"));
    }

    private static W.Paragraph Paragraph(string text, string style) => new(
        new W.ParagraphProperties(new W.ParagraphStyleId { Val = style }),
        new W.Run(new W.Text(text) { Space = SpaceProcessingModeValues.Preserve }));

    private static W.Style Style(string id, string size, string color, string before, string after,
        bool bold = false, bool keepNext = false)
    {
        var paragraph = new W.StyleParagraphProperties();
        if (keepNext) paragraph.Append(new W.KeepNext());
        paragraph.Append(new W.SpacingBetweenLines { Before = before, After = after });
        var run = new W.StyleRunProperties(new W.RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" });
        if (bold) run.Append(new W.Bold());
        run.Append(new W.Color { Val = color }, new W.FontSize { Val = size });
        return new W.Style(new W.StyleName { Val = id }, paragraph, run) { Type = W.StyleValues.Paragraph, StyleId = id };
    }

    public void Save(string path)
    {
        using var package = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var main = package.AddMainDocumentPart();
        var styles = main.AddNewPart<StyleDefinitionsPart>();
        styles.Styles = new W.Styles(
            Style("ReportTitle", "36", "193B4C", "0", "80", true, true),
            Style("SectionHeading", "28", "25495A", "240", "80", true, true),
            Style("BodyText", "22", "425967", "0", "120"),
            Style("ColumnHeading", "21", "FFFFFF", "60", "60", true),
            Style("CellText", "21", "18252D", "40", "40"));
        var body = (W.Body)_body.CloneNode(true);
        body.Append(new W.SectionProperties(new W.PageSize { Width = 11906U, Height = 16838U },
            new W.PageMargin { Top = 1134, Right = 1153U, Bottom = 1134, Left = 1153U, Header = 560U, Footer = 560U, Gutter = 0U }));
        main.Document = new W.Document(body);
    }
}
