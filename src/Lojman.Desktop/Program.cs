using System.Threading;
using Lojman.Application.Services;
using Lojman.Desktop.Shell;
using Lojman.Desktop.Theme;
using Lojman.Infrastructure.Excel;
using Lojman.Infrastructure.Reports;
using WinFormsApp = System.Windows.Forms.Application;

namespace Lojman.Desktop;

internal static class Program
{
    private static Mutex? _mutex;

    [STAThread]
    private static void Main()
    {
        _mutex = new Mutex(true, @"Global\LojmanYonetimi_Aziziye", out var createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                "Lojman Yönetimi zaten çalışıyor.",
                "Lojman Yönetimi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        WinFormsApp.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        WinFormsApp.EnableVisualStyles();
        WinFormsApp.SetCompatibleTextRenderingDefault(false);
        WinFormsApp.SetDefaultFont(AppTheme.FontBody);

        WinFormsApp.ThreadException += (_, e) =>
        {
            HataGunlugu.Yaz(e.Exception, "UI");
            MessageBox.Show(
                "Beklenmeyen bir hata oluştu. Ayrıntılar yerel hata günlüğüne yazıldı.",
                "Hata",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                HataGunlugu.Yaz(ex, "Unhandled");
        };

        try
        {
            var veriKlasoru = CozumleVeriKlasoru();
            Directory.CreateDirectory(veriKlasoru);
            Directory.CreateDirectory(Path.Combine(veriKlasoru, "Yedekler"));
            HataGunlugu.Ayarla(Path.Combine(veriKlasoru, "logs"));

            var veriYolu = Path.Combine(veriKlasoru, ExcelSchema.DosyaAdi);
            using var store = new ExcelDataStore(veriYolu);
            var yedek = new BackupService(veriYolu);
            var rapor = new RaporServisi(store: store);
            var app = new UygulamaServisi(store, yedek, rapor);
            app.Ac();

            WinFormsApp.Run(new AppShell(app));
        }
        catch (Exception ex)
        {
            HataGunlugu.Yaz(ex, "Baslatma");
            MessageBox.Show(
                "Uygulama başlatılamadı. " + ex.Message,
                "Lojman Yönetimi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            _mutex?.ReleaseMutex();
            _mutex?.Dispose();
        }
    }

    /// <summary>
    /// 1) Geliştirme: depo kökündeki data\
    /// 2) Taşınabilir paket: exe yanındaki data\ (flaş / masaüstü klasörü)
    /// </summary>
    private static string CozumleVeriKlasoru()
    {
        if (IsDevelopmentLayout())
        {
            var gelistirmeData = Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data"));
            Directory.CreateDirectory(gelistirmeData);
            return gelistirmeData;
        }

        var portable = Path.Combine(AppContext.BaseDirectory, "data");
        Directory.CreateDirectory(portable);
        return portable;
    }

    private static bool IsDevelopmentLayout()
    {
        var sln = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "LojmanYonetimi.sln"));
        return File.Exists(sln);
    }
}
