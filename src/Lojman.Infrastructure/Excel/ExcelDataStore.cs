using System.Security.Cryptography;
using ClosedXML.Excel;
using Lojman.Application.Abstractions;
using Lojman.Domain.Models;
using Lojman.Infrastructure.Logging;

namespace Lojman.Infrastructure.Excel;

public sealed class ExcelDataStore : IDataStore, IDisposable
{
    private readonly string _dosyaYolu;
    private readonly IFileLock _fileLock;
    private readonly BackupService _backup;
    private readonly object _sync = new();

    private string? _loadedHash;
    private DateTime _loadedWriteTimeUtc;
    private bool _loaded;
    private DateTime _sonOtomatikYedekUtc = DateTime.MinValue;
    private static readonly TimeSpan OtomatikYedekAraligi = TimeSpan.FromMinutes(5);
    private int _updateDepth;
    private bool _pendingKaydet;

    public VeriDepo Depo { get; private set; } = VeriDepo.BosOlustur();

    public string DosyaYolu => _dosyaYolu;

    public ExcelDataStore(string? dosyaYolu = null, IFileLock? fileLock = null, BackupService? backup = null)
    {
        _dosyaYolu = dosyaYolu ?? ExcelSchema.VarsayilanVeriYolu;
        _fileLock = fileLock ?? new FileLockService();
        _backup = backup ?? new BackupService(_dosyaYolu);
    }

    public void Yukle()
    {
        lock (_sync)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_dosyaYolu)!);

            if (!_fileLock.IsHeld && !_fileLock.TryAcquire(_dosyaYolu))
                throw new InvalidOperationException(
                    "Veri dosyası başka bir uygulama örneği tarafından kilitli. İkinci yazıcı açılamaz.");

            if (!File.Exists(_dosyaYolu))
            {
                Depo = VeriDepo.BosOlustur();
                EnsureSema();
                KaydetDahili(disDegisiklikKontrol: false, yedekAl: false);
                _loaded = true;
                return;
            }

            try
            {
                using var wb = new XLWorkbook(_dosyaYolu);
                Depo = ExcelEntityIo.ReadAll(wb);
                if (Depo.Politikalar.Count == 0 && Depo.AcikKonular.Count == 0)
                {
                    var bos = VeriDepo.BosOlustur();
                    Depo.Politikalar = bos.Politikalar;
                    Depo.AcikKonular = bos.AcikKonular;
                    if (Depo.SistemBilgileri.Count == 0)
                        Depo.SistemBilgileri = bos.SistemBilgileri;
                }
                EnsureSema();
                CaptureFingerprint();
                _loaded = true;
            }
            catch (Exception ex)
            {
                HataGunlugu.Yaz("Veri dosyası yüklenemedi", ex);
                throw new InvalidOperationException(
                    "Veri dosyası açılamadı veya bozuk. Bozuk dosya otomatik boş dosyayla değiştirilmez. Yedekten geri yükleyin.",
                    ex);
            }
        }
    }

    public void BeginUpdate()
    {
        lock (_sync)
        {
            _updateDepth++;
        }
    }

    public void EndUpdate()
    {
        lock (_sync)
        {
            if (_updateDepth <= 0)
                return;
            _updateDepth--;
            if (_updateDepth == 0 && _pendingKaydet)
            {
                _pendingKaydet = false;
                if (!_loaded)
                    throw new InvalidOperationException("Önce Yukle() çağrılmalı.");
                KaydetDahili(disDegisiklikKontrol: true, yedekAl: true);
            }
        }
    }

    public void Kaydet()
    {
        lock (_sync)
        {
            if (!_loaded)
                throw new InvalidOperationException("Önce Yukle() çağrılmalı.");
            if (_updateDepth > 0)
            {
                _pendingKaydet = true;
                return;
            }
            KaydetDahili(disDegisiklikKontrol: true, yedekAl: true);
        }
    }

    public void Sifirla(bool onceYedekAl = true)
    {
        lock (_sync)
        {
            if (!_fileLock.IsHeld && !_fileLock.TryAcquire(_dosyaYolu))
                throw new InvalidOperationException(
                    "Veri dosyası kilitli; sıfırlama yapılamadı.");

            if (onceYedekAl && File.Exists(_dosyaYolu))
            {
                try
                {
                    _backup.YedekAl();
                    _sonOtomatikYedekUtc = DateTime.UtcNow;
                }
                catch (Exception ex)
                {
                    HataGunlugu.Yaz("Sıfırlama öncesi yedek alınamadı", ex);
                    throw new InvalidOperationException(
                        "Sıfırlama iptal: önce yedek alınamadı. " + ex.Message, ex);
                }
            }

            Depo = VeriDepo.BosOlustur();
            EnsureSema();
            KaydetDahili(disDegisiklikKontrol: false, yedekAl: false);
            _loaded = true;
        }
    }

    private void KaydetDahili(bool disDegisiklikKontrol, bool yedekAl)
    {
        if (!_fileLock.IsHeld && !_fileLock.TryAcquire(_dosyaYolu))
            throw new InvalidOperationException(
                "Veri dosyası kilitli; kayıt yapılamadı.");

        Directory.CreateDirectory(Path.GetDirectoryName(_dosyaYolu)!);

        if (disDegisiklikKontrol && File.Exists(_dosyaYolu))
        {
            var (hash, writeUtc) = ComputeFingerprint(_dosyaYolu);
            if (_loadedHash is not null &&
                (!string.Equals(hash, _loadedHash, StringComparison.OrdinalIgnoreCase) ||
                 writeUtc != _loadedWriteTimeUtc))
            {
                throw new InvalidOperationException(
                    "Veri dosyası dışarıdan değiştirilmiş. Sessiz üzerine yazma yapılmaz. Yeniden yükleyin veya yedekten geri dönün.");
            }
        }

        // Her kayıtta zip yedek almak UI'yi kilitler; en fazla 5 dakikada bir
        if (yedekAl && File.Exists(_dosyaYolu) &&
            DateTime.UtcNow - _sonOtomatikYedekUtc >= OtomatikYedekAraligi)
        {
            try
            {
                _backup.YedekAl();
                _sonOtomatikYedekUtc = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                HataGunlugu.Yaz("Kayıt öncesi yedek alınamadı", ex);
            }
        }

        EnsureSema();
        // ClosedXML yalnızca .xlsx/.xlsm uzantısını kabul eder
        var temp = Path.Combine(
            Path.GetDirectoryName(_dosyaYolu)!,
            Path.GetFileNameWithoutExtension(_dosyaYolu) + ".tmp.xlsx");
        var bakDuring = Path.Combine(
            Path.GetDirectoryName(_dosyaYolu)!,
            Path.GetFileNameWithoutExtension(_dosyaYolu) + ".replace.bak.xlsx");

        try
        {
            if (File.Exists(temp)) File.Delete(temp);

            using (var wb = new XLWorkbook())
            {
                // Varsayılan Sheet1'i kaldıracağız
                ExcelEntityIo.WriteAll(wb, Depo);
                var defaultSheet = wb.Worksheets.FirstOrDefault(w => w.Name == "Sheet1");
                if (defaultSheet is not null && wb.Worksheets.Count > 1)
                    defaultSheet.Delete();
                wb.SaveAs(temp);
            }

            // Hafif bütünlük: sayfa var mı (tam ReadAll her kayıtta UI'yi yavaşlatır)
            using (var check = new XLWorkbook(temp))
            {
                if (check.Worksheets.Count == 0)
                    throw new InvalidOperationException("Geçici dosya bütünlük kontrolünden geçemedi.");
            }

            AtomicReplace(temp, _dosyaYolu, bakDuring);
            CaptureFingerprint();
        }
        catch (IOException ex) when (IsFileLocked(ex))
        {
            HataGunlugu.Yaz("Dosya Excel veya başka süreç tarafından açık", ex);
            throw new InvalidOperationException(
                "Veri dosyası başka bir programda (ör. Excel) açık olduğu için kaydedilemedi. Dosyayı kapatıp yeniden deneyin.",
                ex);
        }
        catch (Exception ex)
        {
            HataGunlugu.Yaz("Kayıt başarısız — önceki dosya korundu", ex);
            try { if (File.Exists(temp)) File.Delete(temp); } catch { /* ignore */ }
            throw;
        }
        finally
        {
            try { if (File.Exists(bakDuring)) File.Delete(bakDuring); } catch { /* ignore */ }
        }
    }

    private void EnsureSema()
    {
        var mevcut = Depo.SistemBilgileri.FirstOrDefault(s =>
            s.Anahtar.Equals(ExcelSchema.SemaSurumuAnahtari, StringComparison.OrdinalIgnoreCase));
        if (mevcut is null)
        {
            Depo.SistemBilgileri.Add(new SistemBilgisi
            {
                Anahtar = ExcelSchema.SemaSurumuAnahtari,
                Deger = ExcelSchema.SemaSurumu.ToString()
            });
        }
        else
        {
            mevcut.Deger = ExcelSchema.SemaSurumu.ToString();
        }
    }

    private void CaptureFingerprint()
    {
        if (!File.Exists(_dosyaYolu))
        {
            _loadedHash = null;
            _loadedWriteTimeUtc = default;
            return;
        }
        (_loadedHash, _loadedWriteTimeUtc) = ComputeFingerprint(_dosyaYolu);
    }

    private static (string Hash, DateTime WriteUtc) ComputeFingerprint(string path)
    {
        var writeUtc = File.GetLastWriteTimeUtc(path);
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var hash = Convert.ToHexString(SHA256.HashData(fs));
        return (hash, writeUtc);
    }

    private static void AtomicReplace(string source, string destination, string backup)
    {
        if (File.Exists(destination))
            File.Replace(source, destination, backup, ignoreMetadataErrors: true);
        else
            File.Move(source, destination);
    }

    private static bool IsFileLocked(IOException ex)
    {
        const int ERROR_SHARING_VIOLATION = 32;
        const int ERROR_LOCK_VIOLATION = 33;
        var hr = ex.HResult & 0xFFFF;
        return hr is ERROR_SHARING_VIOLATION or ERROR_LOCK_VIOLATION;
    }

    public void Dispose()
    {
        _fileLock.Dispose();
    }
}
