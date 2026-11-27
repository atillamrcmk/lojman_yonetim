using System.Drawing.Drawing2D;
using Lojman.Desktop.Theme;

namespace Lojman.Desktop.Controls;

public enum BadgeKind
{
    Success,
    Review,
    Error,
    Info,
    Neutral
}

public sealed class StatusBadge : Control
{
    private BadgeKind _kind = BadgeKind.Neutral;
    private string _text = "—";

    public StatusBadge()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        Height = 26;
        Width = 110;
        Cursor = Cursors.Default;
        BackColor = Color.Transparent;
    }

    public void SetKind(BadgeKind kind, string text)
    {
        _kind = kind;
        _text = text;
        var size = TextRenderer.MeasureText(_text, Font);
        Width = Math.Max(72, size.Width + 22);
        Height = 26;
        Invalidate();
    }

    public static BadgeKind FromDurumMetni(string durum) => durum switch
    {
        "Onaylandı" => BadgeKind.Success,
        "Kontrol Bekliyor" => BadgeKind.Review,
        "Eksik Bilgi" => BadgeKind.Error,
        "Hesaplandı" => BadgeKind.Info,
        "Taslak" => BadgeKind.Neutral,
        "İptal" => BadgeKind.Error,
        "Güncel değil" => BadgeKind.Review,
        _ => BadgeKind.Neutral
    };

    public static BadgeKind FromBasvuruDurum(string durum) => FromDurumMetni(
        durum switch
        {
            "Onaylandi" => "Onaylandı",
            "Iptal" => "İptal",
            _ => durum
        });

    public static (Color Fg, Color Bg) Colors(BadgeKind kind) => kind switch
    {
        BadgeKind.Success => (AppTheme.SuccessFg, AppTheme.SuccessBg),
        BadgeKind.Review => (AppTheme.ReviewFg, AppTheme.ReviewBg),
        BadgeKind.Error => (AppTheme.ErrorFg, AppTheme.ErrorBg),
        BadgeKind.Info => (AppTheme.InfoFg, AppTheme.InfoBg),
        _ => (AppTheme.NeutralFg, AppTheme.NeutralBg),
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var (fg, bg) = Colors(_kind);
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = AppTheme.RoundRect(rect, Height / 2);
        using var brush = new SolidBrush(bg);
        e.Graphics.FillPath(brush, path);
        TextRenderer.DrawText(e.Graphics, _text, Font, ClientRectangle, fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
