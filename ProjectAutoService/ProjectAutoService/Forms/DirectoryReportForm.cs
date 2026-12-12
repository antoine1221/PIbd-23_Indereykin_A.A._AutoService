using ProjectAutoService.Reports;

namespace ProjectAutoService.Forms;

internal sealed class DirectoryReportForm : ReportForm
{
    private readonly DirectoryWordReport _report;
    private readonly CheckBox _mechanics = new() { Text = "Механики", AutoSize = true };
    private readonly CheckBox _works = new() { Text = "Виды работ", AutoSize = true };
    private readonly CheckBox _parts = new() { Text = "Запчасти", AutoSize = true };

    public DirectoryReportForm(DirectoryWordReport report) : base("Справочники — Word", "docx")
    {
        _report = report;
        AddField("Включить в отчёт:", _mechanics);
        AddField("", _works);
        AddField("", _parts);
        AddSaveButton();
    }

    protected override string DefaultName => "Справочники автосервиса";
    protected override string? ValidateParameters() => _mechanics.Checked || _works.Checked || _parts.Checked
        ? null : "Выберите хотя бы один справочник.";
    protected override void Generate(string path) => _report.Generate(path, _mechanics.Checked, _works.Checked, _parts.Checked);
}
