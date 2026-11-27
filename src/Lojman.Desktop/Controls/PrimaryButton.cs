using System.Drawing.Drawing2D;
using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Controls;

public sealed class PrimaryButton : Button
{
    public PrimaryButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        FlatAppearance.MouseOverBackColor = AppTheme.ActionGreen;
        FlatAppearance.MouseDownBackColor = AppTheme.PrimaryDark;
        BackColor = AppTheme.ActionGreen;
        ForeColor = Color.White;
        Font = AppTheme.FontButton;
        Height = AppTheme.ButtonHeight;
        Cursor = Cursors.Hand;
        Padding = new Padding(18, 0, 18, 0);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(120, AppTheme.ButtonHeight);
        TextAlign = ContentAlignment.MiddleCenter;
        UseVisualStyleBackColor = false;
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        BackColor = Enabled ? AppTheme.ActionGreen : Color.FromArgb(180, 190, 185);
        ForeColor = Enabled ? Color.White : AppTheme.SecondaryText;
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = ClientRectangle;
        rect.Width -= 1;
        rect.Height -= 1;
        using var path = AppTheme.RoundRect(rect, 6);
        using var brush = new SolidBrush(BackColor);
        pevent.Graphics.FillPath(brush, path);
        TextRenderer.DrawText(
            pevent.Graphics,
            Text,
            Font,
            ClientRectangle,
            ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
