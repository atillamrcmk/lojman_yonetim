using Lojman.Application.Abstractions;
using Lojman.Domain.Models;

namespace Lojman.Application.Services;

public enum KarsilastirmaDurumu
{
    Ayni,
    FarkVar,
    EksikBilgi,
    Hesaplanamadi,
    KosullarFarkli
}

public sealed record KarsilastirmaSatiri(
    string Personel,
    string SicilNo,
    int KaynakYil,
    decimal? KaynakPuan,
    decimal? UygulamaPuani,
    decimal? Fark,
    KarsilastirmaDurumu Durum,
    string Aciklama);

/// <summary>
/// Eski Excel puanı ile uygulama hesabını yan yana gösterir.
/// Fark tek başına hata değildir; eksik veriyle kesin karşılaştırma yapılmaz.
/// Motor, eski puanı eşitlemek için değiştirilmez.
/// </summary>
public sealed class KarsilastirmaServisi
{
    private readonly IDataStore _store;

    public KarsilastirmaServisi(IDataStore store) => _store = store;

    public IReadOnlyList<KarsilastirmaSatiri> AyniYilKarsilastir(int yil)
    {
        var sonuc = new List<KarsilastirmaSatiri>();
        var gecmis = _store.Depo.GecmisPuanlar.Where(g => g.KaynakYil == yil).ToList();
        foreach (var g in gecmis)
        {
            var personel = BulPersonel(g);
            var basvuru = personel is null
                ? null
                : _store.Depo.Basvurular
                    .Where(b => b.PersonelId == personel.PersonelId && b.DegerlendirmeYili == yil)
                    .OrderByDescending(b => b.BeyannameTarihi)
                    .FirstOrDefault();

            decimal? uygulama = null;
            var aciklama = "";
            KarsilastirmaDurumu durum;

            if (g.KaynakPuan is null)
            {
                durum = KarsilastirmaDurumu.EksikBilgi;
                aciklama = "Kaynak Excel'de puan yok.";
            }
            else if (basvuru is null)
            {
                durum = KarsilastirmaDurumu.EksikBilgi;
                aciklama = "Aynı yıl için uygulama başvurusu yok.";
            }
            else
            {
                var hesap = _store.Depo.Hesaplamalar
                    .Where(h => h.BasvuruId == basvuru.BasvuruId)
                    .OrderByDescending(h => h.HesaplamaZamani)
                    .FirstOrDefault();

                if (hesap is null || hesap.ToplamPuan is null)
                {
                    durum = KarsilastirmaDurumu.Hesaplanamadi;
                    aciklama = hesap is null
                        ? "Uygulama hesabı yok."
                        : $"Hesap durumu: {hesap.Durum} (kesin toplam yok).";
                }
                else
                {
                    uygulama = hesap.ToplamPuan;
                    var fark = uygulama.Value - g.KaynakPuan.Value;
                    if (fark == 0)
                    {
                        durum = KarsilastirmaDurumu.Ayni;
                        aciklama = "Puanlar aynı.";
                    }
                    else
                    {
                        durum = KarsilastirmaDurumu.FarkVar;
                        aciklama = "Fark var; tek başına hata değildir. Dayanak yoksa neden belirtilmez.";
                    }
                }
            }

            sonuc.Add(new KarsilastirmaSatiri(
                g.AdSoyad,
                g.SicilNo,
                g.KaynakYil,
                g.KaynakPuan,
                uygulama,
                uygulama is not null && g.KaynakPuan is not null ? uygulama - g.KaynakPuan : null,
                durum,
                aciklama));
        }

        return sonuc.OrderBy(s => s.Personel, StringComparer.Create(
            System.Globalization.CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true)).ToList();
    }

    public IReadOnlyList<KarsilastirmaSatiri> YillarArasi(int eskiYil, int yeniYil)
    {
        var sonuc = new List<KarsilastirmaSatiri>();
        var eski = _store.Depo.GecmisPuanlar.Where(g => g.KaynakYil == eskiYil).ToList();
        foreach (var g in eski)
        {
            var personel = BulPersonel(g);
            decimal? yeniPuan = null;
            var aciklama = "";
            KarsilastirmaDurumu durum;

            if (personel is not null)
            {
                var basvuru = _store.Depo.Basvurular
                    .Where(b => b.PersonelId == personel.PersonelId && b.DegerlendirmeYili == yeniYil)
                    .OrderByDescending(b => b.BeyannameTarihi)
                    .FirstOrDefault();
                var hesap = basvuru is null ? null : _store.Depo.Hesaplamalar
                    .Where(h => h.BasvuruId == basvuru.BasvuruId)
                    .OrderByDescending(h => h.HesaplamaZamani)
                    .FirstOrDefault();
                yeniPuan = hesap?.ToplamPuan;
            }

            if (g.KaynakPuan is null || yeniPuan is null)
            {
                durum = KarsilastirmaDurumu.EksikBilgi;
                aciklama = "Yıllar arası karşılaştırma için iki tarafta da kesin puan gerekir.";
            }
            else
            {
                var fark = yeniPuan.Value - g.KaynakPuan.Value;
                durum = fark == 0 ? KarsilastirmaDurumu.Ayni : KarsilastirmaDurumu.FarkVar;
                aciklama = "Yıllar arası değişim; koşullar farklı olabilir.";
                if (durum == KarsilastirmaDurumu.FarkVar)
                    durum = KarsilastirmaDurumu.KosullarFarkli;
            }

            sonuc.Add(new KarsilastirmaSatiri(
                g.AdSoyad,
                g.SicilNo,
                g.KaynakYil,
                g.KaynakPuan,
                yeniPuan,
                yeniPuan is not null && g.KaynakPuan is not null ? yeniPuan - g.KaynakPuan : null,
                durum,
                aciklama));
        }

        return sonuc;
    }

    private Personel? BulPersonel(GecmisPuanKaydi g)
    {
        if (!string.IsNullOrEmpty(g.PersonelId))
            return _store.Depo.Personeller.FirstOrDefault(p => p.PersonelId == g.PersonelId);
        if (!string.IsNullOrWhiteSpace(g.SicilNo))
        {
            var norm = g.SicilNo.Trim();
            return _store.Depo.Personeller
                .FirstOrDefault(p => p.SicilNo.Trim().Equals(norm, StringComparison.OrdinalIgnoreCase));
        }
        return null;
    }
}
