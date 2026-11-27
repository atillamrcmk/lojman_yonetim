namespace Lojman.Desktop;

public static class HataGunlugu
{
    private static readonly object Lock = new();
    private static string? _dir;
    private static string? _path;

    /// <summary>Portable paketlerde data\logs altına yazar.</summary>
    public static void Ayarla(string logKlasoru)
    {
        Directory.CreateDirectory(logKlasoru);
        _dir = logKlasoru;
        _path = null;
    }

    public static string DosyaYolu
    {
        get
        {
            if (_path is not null) return _path;
            var dir = _dir ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "LojmanYonetimi", "logs");
            Directory.CreateDirectory(dir);
            _path = Path.Combine(dir, $"hata_{DateTime.Now:yyyyMM}.log");
            return _path;
        }
    }

    public static void Yaz(Exception ex, string? baglam = null)
    {
        try
        {
            lock (Lock)
            {
                var lines = new[]
                {
                    $"---- {DateTime.Now:yyyy-MM-dd HH:mm:ss} ----",
                    baglam is null ? "" : $"Bağlam: {baglam}",
                    $"Tür: {ex.GetType().FullName}",
                    $"Mesaj: {ex.Message}",
                    ex.StackTrace ?? "",
                    "",
                };
                File.AppendAllLines(DosyaYolu, lines);
            }
        }
        catch
        {
            // Günlük yazılamazsa sessiz
        }
    }

    public static void Yaz(string mesaj)
    {
        try
        {
            lock (Lock)
            {
                File.AppendAllText(DosyaYolu, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {mesaj}{Environment.NewLine}");
            }
        }
        catch { }
    }
}
