using System.Drawing.Drawing2D;
using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Ui;

/// <summary>Alt durum çubuğu — yeşil nokta + kısa bildirim.</summary>
public sealed class ToastHost : Panel
{
    private readonly Label _label;
    private readonly Label _right;
    private readonly System.Windows.Forms.Timer _timer;
    private string _defaultLeft = "Veriler kaydedildi";
    private Color _dot = AppTheme.SuccessFg;

    public ToastHost()
    {
        Height = 32;
        Dock = DockStyle.Bottom;
        BackColor = AppTheme.StatusBarBg;
        Padding = new Padding(16, 0, 16, 0);
        DoubleBuffered = true;

        _label = new Label
        {
            Dock = DockStyle.Left,
            AutoSize = false,
            Width = 420,
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.Text,
            TextAlign = ContentAlignment.MiddleLeft,
            Text = "    " + _defaultLeft,
            Padding = new Padding(14, 0, 0, 0),
        };
        _right = new Label
        {
            Dock = DockStyle.Right,
            AutoSize = false,
            Width = 220,
            Font = AppTheme.FontSmall,
            ForeColor = AppTheme.Text,
            TextAlign = ContentAlignment.MiddleRight,
            Text = "Çevrimdışı · Yerel veri",
        };
        Controls.Add(_label);
        Controls.Add(_right);
        Paint += DrawDot;

        _timer = new System.Windows.Forms.Timer { Interval = 4000 };
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            _dot = AppTheme.SuccessFg;
            _label.Text = "    " + _defaultLeft;
            _label.ForeColor = AppTheme.Text;
            Invalidate();
        };
    }

    public void ShowSuccess(string message) => Show(message, AppTheme.SuccessFg);
    public void ShowInfo(string message) => Show(message, AppTheme.InfoFg);
    public void ShowError(string message) => Show(message, AppTheme.ErrorFg);

    private void Show(string message, Color dot)
    {
        _dot = dot;
        _label.Text = "    " + message;
        _label.ForeColor = AppTheme.Text;
        Invalidate();
        _timer.Stop();
        _timer.Start();
    }

    private void DrawDot(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(_dot);
        e.Graphics.FillEllipse(brush, 16, (Height / 2) - 4, 8, 8);
        using var pen = new Pen(AppTheme.Border);
        e.Graphics.DrawLine(pen, 0, 0, Width, 0);
    }
}
