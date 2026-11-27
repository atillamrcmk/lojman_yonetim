using System.Security.Cryptography;
using System.Text;
using Lojman.Application.Abstractions;

namespace Lojman.Infrastructure.Excel;

/// <summary>
/// Tek yazıcı kilidi — named Mutex (+ isteğe bağlı .lock dosyası).
/// İkinci örnek yazmayı alamaz.
/// </summary>
public sealed class FileLockService : IFileLock
{
    private Mutex? _mutex;
    private string? _lockFilePath;
    private FileStream? _lockStream;
    private bool _disposed;

    public bool IsHeld { get; private set; }

    public bool TryAcquire(string dosyaYolu)
    {
        if (IsHeld) return true;
        if (string.IsNullOrWhiteSpace(dosyaYolu))
            return false;

        var full = Path.GetFullPath(dosyaYolu);
        var dir = Path.GetDirectoryName(full);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var mutexName = BuildMutexName(full);
        try
        {
            _mutex = new Mutex(false, mutexName, out _);
            if (!_mutex.WaitOne(0))
            {
                _mutex.Dispose();
                _mutex = null;
                return false;
            }
        }
        catch (AbandonedMutexException)
        {
            // Önceki süreç çökmüş — kilidi devral
        }
        catch
        {
            _mutex?.Dispose();
            _mutex = null;
            return false;
        }

        // Ek güvence: kilit dosyası
        try
        {
            _lockFilePath = full + ".lock";
            _lockStream = new FileStream(
                _lockFilePath,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None);
            var payload = Encoding.UTF8.GetBytes($"{Environment.ProcessId}|{DateTime.UtcNow:O}");
            _lockStream.SetLength(0);
            _lockStream.Write(payload);
            _lockStream.Flush();
        }
        catch
        {
            ReleaseMutexOnly();
            return false;
        }

        IsHeld = true;
        return true;
    }

    public void Release()
    {
        if (!IsHeld) return;
        try { _lockStream?.Dispose(); } catch { /* ignore */ }
        _lockStream = null;
        try
        {
            if (_lockFilePath is not null && File.Exists(_lockFilePath))
                File.Delete(_lockFilePath);
        }
        catch { /* ignore */ }
        _lockFilePath = null;
        ReleaseMutexOnly();
        IsHeld = false;
    }

    private void ReleaseMutexOnly()
    {
        try
        {
            _mutex?.ReleaseMutex();
        }
        catch { /* ignore */ }
        try { _mutex?.Dispose(); } catch { /* ignore */ }
        _mutex = null;
    }

    private static string BuildMutexName(string fullPath)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(fullPath.ToUpperInvariant()));
        var hex = Convert.ToHexString(hash.AsSpan(0, 16));
        return @"Local\LojmanFile_" + hex;
    }

    public void Dispose()
    {
        if (_disposed) return;
        Release();
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
