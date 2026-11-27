using System.Drawing.Drawing2D;

namespace Lojman.Desktop.Theme;

public static class AppTheme
{
    public static readonly Color PrimaryDark = ColorTranslator.FromHtml("#183D32");
    public static readonly Color ActionGreen = ColorTranslator.FromHtml("#245443");
    public static readonly Color PageBg = ColorTranslator.FromHtml("#EEF1EE");
    public static readonly Color Content = ColorTranslator.FromHtml("#FFFFFF");
    /// <summary>Ana metin — beyaz zeminde yüksek kontrast.</summary>
    public static readonly Color Text = ColorTranslator.FromHtml("#1A2420");
    /// <summary>İkincil metin — gri değil, okunaklı koyu yeşil-gri.</summary>
    public static readonly Color SecondaryText = ColorTranslator.FromHtml("#3F4E47");
    public static readonly Color Border = ColorTranslator.FromHtml("#A7B5A9");
    /// <summary>Giriş alanı çerçevesi — net görünür.</summary>
    public static readonly Color InputBorder = ColorTranslator.FromHtml("#3F5246");
    public static readonly Color SelectedRow = ColorTranslator.FromHtml("#E3EEE6");
    public static readonly Color Gold = ColorTranslator.FromHtml("#8A6528");
    public static readonly Color NavHover = ColorTranslator.FromHtml("#214E40");
    public static readonly Color NavSelectedBg = ColorTranslator.FromHtml("#E3EEE6");
    public static readonly Color NavSelectedFg = ColorTranslator.FromHtml("#183D32");
    /// <summary>Koyu yeşil yan menüde açık, okunaklı metin.</summary>
    public static readonly Color NavMuted = ColorTranslator.FromHtml("#E4EDE7");
    public static readonly Color ScoreCardBg = ColorTranslator.FromHtml("#E6F2EA");
    public static readonly Color AlertBg = ColorTranslator.FromHtml("#FBF3E6");
    public static readonly Color AlertBorder = ColorTranslator.FromHtml("#C9A66A");
    public static readonly Color AlertFg = ColorTranslator.FromHtml("#6B450E");
    public static readonly Color StatusBarBg = ColorTranslator.FromHtml("#E8ECE8");
    public static readonly Color LinkBrown = ColorTranslator.FromHtml("#7A5418");

    public static readonly Color SuccessFg = ColorTranslator.FromHtml("#145C38");
    public static readonly Color SuccessBg = ColorTranslator.FromHtml("#DCEFE4");
    public static readonly Color ReviewFg = ColorTranslator.FromHtml("#6B450E");
    public static readonly Color ReviewBg = ColorTranslator.FromHtml("#F5E8D4");
    public static readonly Color ErrorFg = ColorTranslator.FromHtml("#7A2424");
    public static readonly Color ErrorBg = ColorTranslator.FromHtml("#F4E0E0");
    public static readonly Color InfoFg = ColorTranslator.FromHtml("#184066");
    public static readonly Color InfoBg = ColorTranslator.FromHtml("#DCE8F4");
    public static readonly Color NeutralFg = ColorTranslator.FromHtml("#3A4640");
    public static readonly Color NeutralBg = ColorTranslator.FromHtml("#E4E8E4");

    public static readonly Font FontBody = new("Segoe UI", 11f);
    public static readonly Font FontGrid = new("Segoe UI", 11f);
    public static readonly Font FontSection = new("Segoe UI Semibold", 14f, FontStyle.Bold);
    public static readonly Font FontTitle = new("Segoe UI Semibold", 22f, FontStyle.Bold);
    public static readonly Font FontSmall = new("Segoe UI", 10f);
    public static readonly Font FontNav = new("Segoe UI Semibold", 11f, FontStyle.Regular);
    public static readonly Font FontButton = new("Segoe UI Semibold", 10.5f, FontStyle.Bold);
    public static readonly Font FontLabel = new("Segoe UI", 11f);
    public static readonly Font FontScore = new("Segoe UI Semibold", 28f, FontStyle.Bold);
    public static readonly Font FontBrand = new("Segoe UI Semibold", 15f, FontStyle.Bold);
    public static readonly Font FontHelp = new("Segoe UI Semibold", 10f, FontStyle.Regular);

    public const int NavWidth = 236;
    public const int NavItemHeight = 48;
    public const int ButtonHeight = 40;
    public const int GridRowHeight = 42;
    public const int PagePadding = 24;
    public const int SectionGap = 16;
    public const int CardRadius = 8;
    public const int DetailWidth = 300;

    public static void ApplyFormDefaults(Form form)
    {
        form.Font = FontBody;
        form.BackColor = PageBg;
        form.ForeColor = Text;
    }

    public static void StyleTextBox(TextBox tb)
    {
        tb.BorderStyle = BorderStyle.FixedSingle;
        tb.Font = FontBody;
        tb.ForeColor = Text;
        tb.BackColor = Content;
        tb.Height = 32;
        tb.Margin = new Padding(0);
    }

    public static void StyleCombo(ComboBox cb)
    {
        cb.FlatStyle = FlatStyle.Standard;
        cb.Font = FontBody;
        cb.ForeColor = Text;
        cb.BackColor = Content;
        cb.IntegralHeight = false;
        cb.ItemHeight = Math.Max(18, FontBody.Height);
        cb.Height = 32;
        cb.Margin = new Padding(0);
    }

    public static void StyleDate(DateTimePicker dp)
    {
        dp.Font = FontBody;
        dp.CalendarForeColor = Text;
        dp.Format = DateTimePickerFormat.Short;
        dp.Height = 32;
        dp.Margin = new Padding(0);
    }

    public static GraphicsPath RoundRect(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        int d = radius * 2;
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
