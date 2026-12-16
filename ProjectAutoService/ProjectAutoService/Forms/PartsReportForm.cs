using ProjectAutoService.Reports;

namespace ProjectAutoService.Forms;

internal sealed class PartsReportForm : ReportForm
{
    private readonly PartsPdfReport _report;
    private readonly DateTimePicker _day = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today };

    public PartsReportForm(PartsPdfReport report) : base("Расход запчастей — PDF", "pdf")
    {
        _report = report;
        AddField("Дата расхода:", _day);
        AddSaveButton();
    }

    protected override string DefaultName => $"Расход запчастей {_day.Value:yyyy-MM-dd}";
    protected override void Generate(string path) => _report.Generate(path, _day.Value.Date);
}
