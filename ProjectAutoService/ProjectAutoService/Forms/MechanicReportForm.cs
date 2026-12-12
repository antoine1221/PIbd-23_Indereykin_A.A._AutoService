using ProjectAutoService.Entities;
using ProjectAutoService.Reports;
using ProjectAutoService.Repositories;

namespace ProjectAutoService.Forms;

internal sealed class MechanicReportForm : ReportForm
{
    private readonly MechanicExcelReport _report;
    private readonly ComboBox _mechanic = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 285 };
    private readonly DateTimePicker _from = new() { Format = DateTimePickerFormat.Short, Value = new(DateTime.Today.Year, DateTime.Today.Month, 1) };
    private readonly DateTimePicker _to = new() { Format = DateTimePickerFormat.Short, Value = DateTime.Today };

    public MechanicReportForm(MechanicExcelReport report, IMechanicRepository mechanics) : base("Операции механика — Excel", "xlsx")
    {
        _report = report;
        _mechanic.DisplayMember = nameof(Mechanic.FullName);
        _mechanic.DataSource = mechanics.ReadMechanics().OrderBy(x => x.FullName).ToList();
        AddField("Механик:", _mechanic);
        AddField("С даты:", _from);
        AddField("По дату включительно:", _to);
        AddSaveButton();
    }

    protected override string DefaultName => $"Операции механика {_from.Value:yyyy-MM-dd} — {_to.Value:yyyy-MM-dd}";
    protected override string? ValidateParameters() => _mechanic.SelectedItem is not Mechanic ? "Выберите механика."
        : _from.Value.Date > _to.Value.Date ? "Начало периода не может быть позже окончания." : null;
    protected override void Generate(string path) => _report.Generate(path, ((Mechanic)_mechanic.SelectedItem!).Id, _from.Value.Date, _to.Value.Date);
}
