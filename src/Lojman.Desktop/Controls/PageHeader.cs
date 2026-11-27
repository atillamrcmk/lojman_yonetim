using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Controls;

public sealed class PageHeader : Panel
{
    private readonly Label _title;
    private readonly Label _subtitle;
    private readonly FlowLayoutPanel _actions;

    public PageHeader()
    {
        Dock = DockStyle.Top;
        Height = 92;
        BackColor = Color.Transparent;
        Padding = new Padding(AppTheme.PagePadding, 18, AppTheme.PagePadding, 8);

        _title = new Label
        {
            AutoSize = true,
            Font = AppTheme.FontTitle,
            ForeColor = AppTheme.Text,
            Text = "Başlık",
            Location = new Point(AppTheme.PagePadding, 16),
        };
        _subtitle = new Label
        {
            AutoSize = true,
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.Text,
            Text = "",
            Location = new Point(AppTheme.PagePadding, 54),
        };
        _actions = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            BackColor = Color.Transparent,
        };

        Controls.Add(_title);
        Controls.Add(_subtitle);
        Controls.Add(_actions);
        Resize += (_, _) => LayoutActions();
    }

    public string Title
    {
        get => _title.Text;
        set => _title.Text = value;
    }

    public string Subtitle
    {
        get => _subtitle.Text;
        set
        {
            _subtitle.Text = value;
            _subtitle.Visible = !string.IsNullOrWhiteSpace(value);
        }
    }

    public void SetActions(params Control[] controls)
    {
        _actions.Controls.Clear();
        foreach (var c in controls.Reverse())
        {
            c.Margin = new Padding(8, 0, 0, 0);
            _actions.Controls.Add(c);
        }
        LayoutActions();
    }

    private void LayoutActions()
    {
        _actions.Location = new Point(Width - _actions.Width - AppTheme.PagePadding, 24);
    }
}
