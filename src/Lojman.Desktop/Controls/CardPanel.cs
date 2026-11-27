using Lojman.Desktop.Theme;
using System.Drawing.Drawing2D;

namespace Lojman.Desktop.Controls;

/// <summary>Beyaz kart: ince kenarlık, hafif köşe yuvarlaklığı.</summary>
public sealed class CardPanel : Panel
{
    public CardPanel()
    {
        BackColor = AppTheme.Content;
        Padding = new Padding(0);
        DoubleBuffered = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = AppTheme.RoundRect(rect, AppTheme.CardRadius);
        using var pen = new Pen(AppTheme.Border);
        e.Graphics.DrawPath(pen, path);
    }
}
