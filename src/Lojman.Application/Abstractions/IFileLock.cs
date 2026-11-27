namespace Lojman.Application.Abstractions;

public interface IFileLock : IDisposable
{
    bool TryAcquire(string dosyaYolu);
    void Release();
    bool IsHeld { get; }
}
