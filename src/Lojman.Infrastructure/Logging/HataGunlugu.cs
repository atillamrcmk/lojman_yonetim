using System.Text;

namespace Lojman.Infrastructure.Logging;

/// <summary>
/// Yerel hata günlüğü. Gereksiz kişisel veri (ad, sicil, adres, telefon) yazılmaz.
/// </summary>
public static class HataGunlugu
{
    private static readonly object Sync = new();
    private static string? _dosyaYolu;

    public static string DosyaYolu
    {
        get
        {
            if (_dosyaYolu is not null) return _dosyaYolu;
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                Excel.ExcelSchema.UygulamaKlasoru,
                "Loglar");
            Directory.CreateDirectory(dir);
            _dosyaYolu = Path.Combine(dir, $"hata_{DateTime.Now:yyyyMM}.log");
            return _dosyaYolu;
        }
        set => _dosyaYolu = value;
    }

    public static void Yaz(string mesaj, Exception? ex = null)
    {
        try
        {
            var sb = new StringBuilder();
            sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.Append(" | ");
            sb.Append(Sanitize(mesaj));
            if (ex is not null)
            {
                sb.Append(" | ");
                sb.Append(ex.GetType().Name);
                sb.Append(": ");
                sb.Append(Sanitize(ex.Message));
                if (ex.StackTrace is not null)
                {
                    sb.AppendLine();
                    sb.Append(ex.StackTrace);
                }
            }
            sb.AppendLine();

            lock (Sync)
            {
                File.AppendAllText(DosyaYolu, sb.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // Günlük yazılamazsa uygulamayı düşürme
        }
    }

    /// <summary>Muhtemel kişisel veri kalıplarını maskeler.</summary>
    internal static string Sanitize(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var s = text;
        // Telefon benzeri
        s = System.Text.RegularExpressions.Regex.Replace(s, @"\b0?\d{3}[\s\-]?\d{3}[\s\-]?\d{2}[\s\-]?\d{2}\b", "[tel]");
        // TC / uzun rakam dizileri
        s = System.Text.RegularExpressions.Regex.Replace(s, @"\b\d{11}\b", "[kimlik]");
        return s.Length > 2000 ? s[..2000] + "…" : s;
    }
}
