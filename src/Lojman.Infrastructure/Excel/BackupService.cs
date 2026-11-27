using System.IO.Compression;
using System.Text;
using Lojman.Application.Abstractions;
using Lojman.Infrastructure.Logging;

namespace Lojman.Infrastructure.Excel;

public sealed class BackupRetentionSettings
{
    /// <summary>En fazla tutulacak yedek sayısı (0 = sınır yok).</summary>
    public int MaxBackupCount { get; set; } = 30;

    /// <summary>Bu günden eski yedekler politikaya göre silinebilir (0 = yaş sınırı yok).</summary>
    public int MaxAgeDays { get; set; } = 90;

    /// <summary>true ise YedekAl sonrası politika uygulanır.</summary>
    public bool ApplyOnBackup { get; set; } = true;
}

public sealed class BackupService : IBackupService
{
    private readonly string _dataFilePath;
    private readonly string _backupFolder;
    private readonly BackupRetentionSettings _retention;

    public BackupService(
        string? dataFilePath = null,
        string? backupFolder = null,
        BackupRetentionSettings? retention = null)
    {
        _dataFilePath = dataFilePath ?? ExcelSchema.VarsayilanVeriYolu;
        _backupFolder = backupFolder
            ?? Path.Combine(Path.GetDirectoryName(_dataFilePath)!, "Yedekler");
        _retention = retention ?? new BackupRetentionSettings();
    }

    public string YedekAl(string? hedefKlasor = null)
    {
        var klasor = hedefKlasor ?? _backupFolder;
        Directory.CreateDirectory(klasor);

        if (!File.Exists(_dataFilePath))
            throw new InvalidOperationException("Yedeklenecek veri dosyası bulunamadı: " + _dataFilePath);

        var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var zipPath = Path.Combine(klasor, $"LojmanYedek_{stamp}.zip");

        using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
        {
            zip.CreateEntryFromFile(_dataFilePath, ExcelSchema.DosyaAdi, CompressionLevel.Optimal);
            var meta = zip.CreateEntry("sema_surumu.txt");
            using var w = new StreamWriter(meta.Open(), Encoding.UTF8);
            w.WriteLine($"SemaSurumu={ExcelSchema.SemaSurumu}");
            w.WriteLine($"Kaynak={_dataFilePath}");
            w.WriteLine($"Zaman={DateTime.Now:O}");
        }

        if (_retention.ApplyOnBackup)
            UygulaRetention(klasor);

        return zipPath;
    }

    public IReadOnlyList<string> YedekleriListele()
    {
        if (!Directory.Exists(_backupFolder))
            return Array.Empty<string>();
        return Directory.GetFiles(_backupFolder, "LojmanYedek_*.zip")
            .OrderByDescending(f => f)
            .ToList();
    }

    public void GeriYukle(string yedekDosyaYolu)
    {
        if (!File.Exists(yedekDosyaYolu))
            throw new FileNotFoundException("Yedek dosyası bulunamadı", yedekDosyaYolu);

        // Geri yükleme öncesi mevcut durumun yedeği
        if (File.Exists(_dataFilePath))
        {
            try { YedekAl(); }
            catch (Exception ex)
            {
                HataGunlugu.Yaz("Geri yükleme öncesi yedek alınamadı", ex);
                throw new InvalidOperationException(
                    "Geri yükleme öncesi mevcut verinin yedeği alınamadı. İşlem iptal edildi.", ex);
            }
        }

        var dir = Path.GetDirectoryName(_dataFilePath)!;
        Directory.CreateDirectory(dir);
        var tempExtract = Path.Combine(dir, "restore_tmp_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempExtract);
        try
        {
            ZipFile.ExtractToDirectory(yedekDosyaYolu, tempExtract);
            var extracted = Path.Combine(tempExtract, ExcelSchema.DosyaAdi);
            if (!File.Exists(extracted))
            {
                extracted = Directory.GetFiles(tempExtract, "*.xlsx").FirstOrDefault()
                    ?? throw new InvalidOperationException("Yedek içinde xlsx bulunamadı.");
            }

            // Bütünlük: açılabilir mi?
            using (var wb = new ClosedXML.Excel.XLWorkbook(extracted))
            {
                if (wb.Worksheets.Count == 0)
                    throw new InvalidOperationException("Yedek dosyası boş veya bozuk.");
            }

            var tempTarget = Path.Combine(
                Path.GetDirectoryName(_dataFilePath)!,
                Path.GetFileNameWithoutExtension(_dataFilePath) + ".restore.xlsx");
            File.Copy(extracted, tempTarget, overwrite: true);
            AtomicReplace(tempTarget, _dataFilePath);
        }
        finally
        {
            try { Directory.Delete(tempExtract, recursive: true); } catch { /* ignore */ }
        }
    }

    public void UygulaRetention(string? klasor = null)
    {
        var k = klasor ?? _backupFolder;
        if (!Directory.Exists(k)) return;
        var files = Directory.GetFiles(k, "LojmanYedek_*.zip")
            .Select(f => new FileInfo(f))
            .OrderByDescending(f => f.CreationTimeUtc)
            .ToList();

        var silinecek = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (_retention.MaxAgeDays > 0)
        {
            var limit = DateTime.UtcNow.AddDays(-_retention.MaxAgeDays);
            foreach (var f in files.Where(x => x.CreationTimeUtc < limit))
                silinecek.Add(f.FullName);
        }

        if (_retention.MaxBackupCount > 0)
        {
            foreach (var f in files.Skip(_retention.MaxBackupCount))
                silinecek.Add(f.FullName);
        }

        foreach (var path in silinecek)
        {
            try { File.Delete(path); }
            catch (Exception ex) { HataGunlugu.Yaz("Yedek silinemedi: " + Path.GetFileName(path), ex); }
        }
    }

    private static void AtomicReplace(string source, string destination)
    {
        if (File.Exists(destination))
            File.Replace(source, destination, destination + ".bak", ignoreMetadataErrors: true);
        else
            File.Move(source, destination);
        try { if (File.Exists(destination + ".bak")) File.Delete(destination + ".bak"); } catch { /* ignore */ }
    }
}
