using System.Globalization;
using System.Text.RegularExpressions;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Shapes.Charts;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using DocColor = MigraDoc.DocumentObjectModel.Color;

namespace ProjectAutoService.Reports;

internal sealed class PdfBuilder
{
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
    private static readonly DocColor[] Palette =
    [
        DocColor.FromRgb(38, 91, 136), DocColor.FromRgb(30, 142, 121),
        DocColor.FromRgb(224, 148, 49), DocColor.FromRgb(156, 90, 153),
        DocColor.FromRgb(202, 83, 78), DocColor.FromRgb(105, 142, 66),
        DocColor.FromRgb(75, 162, 190), DocColor.FromRgb(119, 126, 137)
    ];
    private readonly Document _document = new();
    private readonly Section _section;

    public PdfBuilder()
    {
        _document.Styles[StyleNames.Normal]!.Font.Name = "Arial";
        _document.Styles[StyleNames.Normal]!.Font.Size = 10;
        _section = _document.AddSection();
        _section.PageSetup.PageFormat = PageFormat.A4;
        _section.PageSetup.LeftMargin = _section.PageSetup.RightMargin = Unit.FromCentimeter(2);
        _section.PageSetup.TopMargin = _section.PageSetup.BottomMargin = Unit.FromCentimeter(2);
    }

    public PdfBuilder AddHeader(string text)
    {
        var title = _section.AddParagraph(text);
        title.Format.Font.Bold = true;
        title.Format.Font.Size = 18;
        title.Format.SpaceAfter = Unit.FromPoint(6);
        return this;
    }

    public PdfBuilder AddText(string text)
    {
        _section.AddParagraph(text).Format.SpaceAfter = Unit.FromPoint(6);
        return this;
    }

    public PdfBuilder AddPieChart(string title, IReadOnlyList<(string Name, long Count)> parts)
    {
        if (parts.Count == 0) return this;
        long total = parts.Sum(part => part.Count);
        var chart = new Chart(ChartType.Pie2D)
        {
            Width = Unit.FromCentimeter(17), Height = Unit.FromCentimeter(8)
        };
        chart.TopArea.AddParagraph(title).Format.Font.Bold = true;
        var series = chart.SeriesCollection.AddSeries();
        var labels = chart.XValues.AddXSeries();
        int separate = parts.Count > Palette.Length ? Palette.Length - 1 : parts.Count;
        for (int i = 0; i < separate; i++)
        {
            series.Add(parts[i].Count).FillFormat.Color = Palette[i];
            labels.Add(parts[i].Name);
        }
        if (separate < parts.Count)
        {
            series.Add(parts.Skip(separate).Sum(part => part.Count)).FillFormat.Color = Palette[^1];
            labels.Add("Прочие");
        }
        _section.Add(chart);
        if (separate < parts.Count)
            AddText("Серый сектор «Прочие» объединяет остальные запчасти. Ниже приведены все позиции.");

        var table = _section.AddTable();
        table.Borders.Color = DocColor.FromRgb(189, 200, 210);
        table.Borders.Width = Unit.FromPoint(0.5);
        table.TopPadding = table.BottomPadding = Unit.FromPoint(3);
        foreach (double width in new[] { 1.6, 9.4, 3.2, 2.8 })
            table.AddColumn(Unit.FromCentimeter(width));
        var head = table.AddRow();
        head.HeadingFormat = true;
        head.Format.Font.Bold = true;
        head.Shading.Color = DocColor.FromRgb(224, 235, 243);
        FillRow(head, "Сектор", "Запчасть", "Кол-во, шт.", "Доля, %");
        for (int i = 0; i < parts.Count; i++)
        {
            var row = table.AddRow();
            row.Cells[0].Shading.Color = Palette[Math.Min(i, Palette.Length - 1)];
            var name = Regex.Replace(parts[i].Name, @"(\S{18})(?=\S)", "$1\u00ad");
            FillRow(row, "", name, parts[i].Count.ToString("N0", Russian),
                (100m * parts[i].Count / total).ToString("0.##", Russian));
        }
        var footer = table.AddRow();
        footer.Format.Font.Bold = true;
        FillRow(footer, "", "Итого", total.ToString("N0", Russian), "100");
        return this;
    }

    private static void FillRow(Row row, params string[] values)
    {
        for (int i = 0; i < values.Length; i++)
        {
            var paragraph = row.Cells[i].AddParagraph(values[i]);
            if (i >= 2) paragraph.Format.Alignment = ParagraphAlignment.Right;
        }
    }

    public void Save(string path)
    {
        var renderer = new PdfDocumentRenderer { Document = _document };
        renderer.RenderDocument();
        renderer.PdfDocument.Save(path);
    }
}
