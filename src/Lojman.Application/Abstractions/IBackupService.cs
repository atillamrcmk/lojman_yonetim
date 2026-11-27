namespace Lojman.Application.Abstractions;

public interface IBackupService
{
    string YedekAl(string? hedefKlasor = null);
    IReadOnlyList<string> YedekleriListele();
    void GeriYukle(string yedekDosyaYolu);
}
