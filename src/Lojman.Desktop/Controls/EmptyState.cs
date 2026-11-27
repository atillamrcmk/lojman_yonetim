using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Controls;

public sealed class EmptyState : Panel
{
    private readonly Label _title;
    private readonly Label _body;
    private readonly FlowLayoutPanel _actions;

    public EmptyState()
    {
        BackColor = AppTheme.Content;
        Dock = DockStyle.Fill;

        var inner = new Panel
        {
            Width = 420,
            Height = 180,
            BackColor = Color.Transparent,
        };

        _title = new Label
        {
            AutoSize = false,
            Width = 420,
            Height = 32,
            Font = AppTheme.FontSection,
            ForeColor = AppTheme.Text,
            TextAlign = ContentAlignment.MiddleCenter,
            Text = "Kayıt yok",
        };
        _body = new Label
        {
            AutoSize = false,
            Width = 420,
            Height = 48,
            Top = 40,
            Font = AppTheme.FontBody,
            ForeColor = AppTheme.Text,
            TextAlign = ContentAlignment.TopCenter,
            Text = "Henüz kayıt bulunmuyor.",
        };
        _actions = new FlowLayoutPanel
        {
            Top = 100,
            Width = 420,
            Height = 50,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Anchor = AnchorStyles.Top,
        };

        inner.Controls.Add(_title);
        inner.Controls.Add(_body);
        inner.Controls.Add(_actions);
        Controls.Add(inner);

        Resize += (_, _) =>
        {
            inner.Left = (Width - inner.Width) / 2;
            inner.Top = Math.Max(40, (Height - inner.Height) / 2 - 20);
            _actions.Left = Math.Max(0, (420 - _actions.PreferredSize.Width) / 2);
        };
    }

    public string TitleText
    {
        get => _title.Text;
        set => _title.Text = value;
    }

    public string BodyText
    {
        get => _body.Text;
        set => _body.Text = value;
    }

    public void SetAction(Control button)
    {
        _actions.Controls.Clear();
        button.Margin = new Padding(0);
        _actions.Controls.Add(button);
    }
}
