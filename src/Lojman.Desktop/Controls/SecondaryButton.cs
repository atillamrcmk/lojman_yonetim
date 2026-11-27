using System.Drawing.Drawing2D;
using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Controls;

public sealed class SecondaryButton : Button
{
    public SecondaryButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        FlatAppearance.MouseOverBackColor = AppTheme.SelectedRow;
        FlatAppearance.MouseDownBackColor = AppTheme.Border;
        BackColor = AppTheme.Content;
        ForeColor = AppTheme.Text;
        Font = AppTheme.FontButton;
        Height = AppTheme.ButtonHeight;
        Cursor = Cursors.Hand;
        Padding = new Padding(14, 0, 14, 0);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(110, AppTheme.ButtonHeight);
        TextAlign = ContentAlignment.MiddleCenter;
        UseVisualStyleBackColor = false;
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = ClientRectangle;
        rect.Width -= 1;
        rect.Height -= 1;
        using var path = AppTheme.RoundRect(rect, 6);
        using var brush = new SolidBrush(BackColor);
        using var pen = new Pen(AppTheme.InputBorder);
        pevent.Graphics.FillPath(brush, path);
        pevent.Graphics.DrawPath(pen, path);
        TextRenderer.DrawText(
            pevent.Graphics,
            Text,
            Font,
            ClientRectangle,
            ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
