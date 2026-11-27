using System.Drawing.Drawing2D;
using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Controls;

public sealed class NavigationItem : Panel
{
    private readonly Label _label;
    private bool _selected;
    private readonly string _iconKind;

    public string Key { get; }
    public event EventHandler? Selected;

    public NavigationItem(string key, string text, string iconKind = "list")
    {
        Key = key;
        _iconKind = iconKind;
        Height = AppTheme.NavItemHeight;
        Width = AppTheme.NavWidth - 24;
        Dock = DockStyle.None;
        Cursor = Cursors.Hand;
        Margin = new Padding(4, 2, 4, 2);
        Padding = new Padding(14, 0, 12, 0);
        DoubleBuffered = true;

        _label = new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            Font = AppTheme.FontNav,
            ForeColor = AppTheme.NavMuted,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand,
            Padding = new Padding(36, 0, 0, 0),
            BackColor = Color.Transparent,
        };
        _label.Click += (_, _) => Selected?.Invoke(this, EventArgs.Empty);
        Click += (_, _) => Selected?.Invoke(this, EventArgs.Empty);
        Controls.Add(_label);
        Paint += DrawChrome;
        ApplyVisual();
    }

    public bool IsSelected
    {
        get => _selected;
        set
        {
            _selected = value;
            ApplyVisual();
        }
    }

    private void ApplyVisual()
    {
        if (_selected)
        {
            BackColor = AppTheme.NavSelectedBg;
            _label.ForeColor = AppTheme.NavSelectedFg;
            _label.Font = new Font("Segoe UI Semibold", 11f, FontStyle.Bold);
        }
        else
        {
            BackColor = Color.Transparent;
            _label.ForeColor = AppTheme.NavMuted;
            _label.Font = AppTheme.FontNav;
        }
        Invalidate();
    }

    private void DrawChrome(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        if (_selected)
        {
            using var accent = new SolidBrush(AppTheme.PrimaryDark);
            e.Graphics.FillRectangle(accent, 0, 8, 3, Height - 16);
        }

        var iconColor = _selected ? AppTheme.PrimaryDark : AppTheme.NavMuted;
        using var pen = new Pen(iconColor, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var brush = new SolidBrush(iconColor);
        var cx = 18;
        var cy = Height / 2;
        switch (_iconKind)
        {
            case "rank":
                e.Graphics.DrawLine(pen, cx - 6, cy + 6, cx - 6, cy - 2);
                e.Graphics.DrawLine(pen, cx, cy + 6, cx, cy - 6);
                e.Graphics.DrawLine(pen, cx + 6, cy + 6, cx + 6, cy);
                break;
            case "home":
                e.Graphics.DrawRectangle(pen, cx - 6, cy - 2, 12, 9);
                e.Graphics.DrawLine(pen, cx - 8, cy - 1, cx, cy - 8);
                e.Graphics.DrawLine(pen, cx, cy - 8, cx + 8, cy - 1);
                break;
            case "gear":
                e.Graphics.DrawEllipse(pen, cx - 5, cy - 5, 10, 10);
                e.Graphics.DrawEllipse(pen, cx - 2, cy - 2, 4, 4);
                break;
            default: // list / applications
                e.Graphics.DrawLine(pen, cx - 6, cy - 5, cx + 7, cy - 5);
                e.Graphics.DrawLine(pen, cx - 6, cy, cx + 7, cy);
                e.Graphics.DrawLine(pen, cx - 6, cy + 5, cx + 7, cy + 5);
                e.Graphics.FillEllipse(brush, cx - 9, cy - 6, 3, 3);
                e.Graphics.FillEllipse(brush, cx - 9, cy - 1, 3, 3);
                e.Graphics.FillEllipse(brush, cx - 9, cy + 4, 3, 3);
                break;
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (!_selected) BackColor = Color.FromArgb(40, 255, 255, 255);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        ApplyVisual();
    }
}
