using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Controls;

public sealed class ValidationSummary : Panel
{
    private readonly Label _title;
    private readonly ListBox _list;

    public ValidationSummary()
    {
        Height = 120;
        Dock = DockStyle.Top;
        BackColor = AppTheme.ErrorBg;
        Padding = new Padding(12);
        Visible = false;

        _title = new Label
        {
            Dock = DockStyle.Top,
            Height = 24,
            Font = AppTheme.FontLabel,
            ForeColor = AppTheme.ErrorFg,
            Text = "Eksik veya hatalı alanlar",
        };
        _list = new ListBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            BackColor = AppTheme.ErrorBg,
            ForeColor = AppTheme.ErrorFg,
            Font = AppTheme.FontSmall,
        };
        _list.DoubleClick += (_, _) =>
        {
            if (_list.SelectedItem is string s)
                ItemActivated?.Invoke(this, s);
        };

        Controls.Add(_list);
        Controls.Add(_title);
    }

    public event EventHandler<string>? ItemActivated;

    public void SetItems(IEnumerable<string> items)
    {
        _list.Items.Clear();
        foreach (var i in items)
            _list.Items.Add(i);
        Visible = _list.Items.Count > 0;
    }

    public void Clear()
    {
        _list.Items.Clear();
        Visible = false;
    }
}
