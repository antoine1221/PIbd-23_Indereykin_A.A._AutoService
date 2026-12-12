namespace ProjectAutoService.Forms;

internal abstract class ReportForm : Form
{
    private readonly TableLayoutPanel _fields = new() { Dock = DockStyle.Fill, ColumnCount = 2, AutoSize = true };
    private readonly string _format;

    protected ReportForm(string title, string format)
    {
        Text = title;
        _format = format;
        AutoScaleMode = AutoScaleMode.Font;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        _fields.Padding = new Padding(16);
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        Controls.Add(_fields);
    }

    protected void AddField(string caption, Control input)
    {
        int row = _fields.RowCount++;
        _fields.Controls.Add(new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        input.Margin = new Padding(8, 4, 4, 4);
        _fields.Controls.Add(input, 1, row);
    }

    protected void AddSaveButton()
    {
        var save = new Button { Text = "Сформировать…", AutoSize = true };
        save.Click += (_, _) => Save();
        var cancel = new Button { Text = "Закрыть", AutoSize = true, DialogResult = DialogResult.Cancel };
        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(0, 14, 0, 0) };
        buttons.Controls.AddRange([save, cancel]);
        _fields.Controls.Add(buttons, 0, _fields.RowCount++);
        _fields.SetColumnSpan(buttons, 2);
        AcceptButton = save;
        CancelButton = cancel;
    }

    protected virtual string? ValidateParameters() => null;
    protected abstract string DefaultName { get; }
    protected abstract void Generate(string path);

    private void Save()
    {
        if (ValidateParameters() is string warning)
        {
            MessageBox.Show(this, warning, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        using var dialog = new SaveFileDialog { Title = "Сохранить отчёт", DefaultExt = _format,
            AddExtension = true, OverwritePrompt = true, RestoreDirectory = true,
            Filter = $"Документ {_format.ToUpperInvariant()} (*.{_format})|*.{_format}", FileName = DefaultName };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            UseWaitCursor = true;
            Generate(dialog.FileName);
            MessageBox.Show(this, $"Отчёт сохранён:\n{dialog.FileName}", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Не удалось сформировать отчёт.\n{ex.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { UseWaitCursor = false; }
    }
}
