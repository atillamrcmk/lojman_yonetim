using Lojman.Application.Abstractions;
using Lojman.Domain;
using Lojman.Domain.Models;

namespace Lojman.Application.Services;

public sealed class PolitikaServisi
{
    private readonly IDataStore _store;

    public PolitikaServisi(IDataStore store) => _store = store;

    public IReadOnlyList<Politika> Listele() => _store.Depo.Politikalar.ToList();

    public Politika? Getir(string kod) =>
        _store.Depo.Politikalar.FirstOrDefault(p => p.PolitikaKodu == kod);

    public void Dogrula(string kod, string yontem, string dayanak, string? dogrulayan = null)
    {
        if (string.IsNullOrWhiteSpace(dayanak))
            throw new IslemHatasi("Politika dayanak olmadan doğrulanamaz");

        var p = Getir(kod) ?? throw new IslemHatasi($"Politika bulunamadı: {kod}");
        var tanim = Constants.Politikalar.FirstOrDefault(x => x.Kod == kod);
        if (tanim.Kod is null)
            throw new IslemHatasi($"Bilinmeyen politika: {kod}");
        if (!tanim.Secenekler.Contains(yontem))
            throw new IslemHatasi($"Geçersiz yöntem '{yontem}' for {kod}");

        p.SecilenYontem = yontem;
        p.Dayanak = dayanak;
        p.Durum = PolitikaDurumu.Dogrulandi;
        p.Dogrulayan = dogrulayan;
        p.DogrulamaZamani = DateTime.Now;
        _store.Kaydet();
    }

    public void GeriAl(string kod, string gerekce)
    {
        var p = Getir(kod) ?? throw new IslemHatasi($"Politika bulunamadı: {kod}");
        p.Durum = PolitikaDurumu.Dogrulanmadi;
        p.SecilenYontem = null;
        p.Dayanak = null;
        p.Dogrulayan = null;
        p.DogrulamaZamani = null;
        _store.Depo.IslemGecmisi.Add(new IslemGecmisi
        {
            GunlukId = IdUretici.Yeni(IdOnEkleri.Islem, IdUretici.SonrakiSira(_store.Depo.IslemGecmisi.Select(x => x.GunlukId), IdOnEkleri.Islem)),
            Zaman = DateTime.Now,
            Sayfa = "Politikalar",
            KayitId = kod,
            Alan = "Durum",
            EskiDeger = PolitikaDurumu.Dogrulandi.ToString(),
            YeniDeger = PolitikaDurumu.Dogrulanmadi.ToString(),
            Gerekce = gerekce,
        });
        _store.Kaydet();
    }

    public Dictionary<string, string?> DogrulanmisYontemler()
    {
        var map = new Dictionary<string, string?>();
        foreach (var p in _store.Depo.Politikalar)
            map[p.PolitikaKodu] = p.Durum == PolitikaDurumu.Dogrulandi ? p.SecilenYontem : null;
        return map;
    }

    /// <summary>
    /// Tüm politikaları önerilen yöntemlerle doğrular (liste/Cetvel karşılaştırma için).
    /// </summary>
    public int OnerilenleriDogrula(string dayanak, string? dogrulayan = null)
    {
        if (string.IsNullOrWhiteSpace(dayanak))
            throw new IslemHatasi("Politika dayanak olmadan doğrulanamaz");

        var n = 0;
        foreach (var (kod, _, _, _) in Constants.Politikalar)
        {
            if (!Constants.OnerilenPolitikalar.TryGetValue(kod, out var yontem))
                continue;
            var p = Getir(kod);
            if (p is null) continue;
            if (p.Durum == PolitikaDurumu.Dogrulandi && p.SecilenYontem == yontem)
                continue;
            p.SecilenYontem = yontem;
            p.Dayanak = dayanak.Trim();
            p.Durum = PolitikaDurumu.Dogrulandi;
            p.Dogrulayan = dogrulayan;
            p.DogrulamaZamani = DateTime.Now;
            n++;
        }
        if (n > 0)
            _store.Kaydet();
        return n;
    }
}
