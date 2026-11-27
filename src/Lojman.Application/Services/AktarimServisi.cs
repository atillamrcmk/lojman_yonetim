using Lojman.Application.Abstractions;
using Lojman.Domain;
using Lojman.Domain.Models;

namespace Lojman.Application.Services;

public sealed class AktarimServisi
{
    private readonly IDataStore _store;

    public AktarimServisi(IDataStore store) => _store = store;

    public Aktarim Kaydet(string? kaynak, string? hedef, AktarimDurumu durum,
        int basarili, int hatali, string? ozet)
    {
        var a = new Aktarim
        {
            AktarimId = IdUretici.Yeni(IdOnEkleri.Aktarim,
                IdUretici.SonrakiSira(_store.Depo.Aktarimlar.Select(x => x.AktarimId), IdOnEkleri.Aktarim)),
            Zaman = DateTime.Now,
            Kaynak = kaynak,
            Hedef = hedef,
            Durum = durum,
            BasariliSayisi = basarili,
            HataliSayisi = hatali,
            Ozet = ozet,
        };
        _store.Depo.Aktarimlar.Add(a);
        _store.Kaydet();
        return a;
    }

    public IReadOnlyList<Aktarim> Listele() =>
        _store.Depo.Aktarimlar.OrderByDescending(a => a.Zaman).ToList();

    /// <summary>
    /// Personel listesini basit satırlardan içeri alır.
    /// Satır: SicilNo;AdSoyad
    /// </summary>
    public Aktarim PersonelListesiIceriAl(IEnumerable<string> satirlar, string kaynak)
    {
        var basarili = 0;
        var hatali = 0;
        var hatalar = new List<string>();
        foreach (var satir in satirlar)
        {
            if (string.IsNullOrWhiteSpace(satir)) continue;
            var parca = satir.Split(';', 2);
            if (parca.Length < 2)
            {
                hatali++;
                hatalar.Add($"Geçersiz satır: {satir}");
                continue;
            }
            var sicil = parca[0].Trim();
            var ad = parca[1].Trim();
            var norm = sicil.ToUpperInvariant();
            if (_store.Depo.Personeller.Any(p => p.SicilNo.Trim().ToUpperInvariant() == norm))
            {
                hatali++;
                hatalar.Add($"Sicil zaten var: {sicil}");
                continue;
            }
            _store.Depo.Personeller.Add(new Personel
            {
                PersonelId = IdUretici.Yeni(IdOnEkleri.Personel,
                    IdUretici.SonrakiSira(_store.Depo.Personeller.Select(x => x.PersonelId), IdOnEkleri.Personel)),
                SicilNo = sicil,
                AdSoyad = ad,
                Durum = PersonelDurumu.Aktif,
                KayitZamani = DateTime.Now,
            });
            basarili++;
        }
        _store.Kaydet();
        var durum = hatali == 0 ? AktarimDurumu.Basarili
            : basarili == 0 ? AktarimDurumu.Basarisiz
            : AktarimDurumu.Kismi;
        return Kaydet(kaynak, "Personeller", durum, basarili, hatali,
            hatalar.Count == 0 ? null : string.Join("; ", hatalar.Take(20)));
    }

    /// <summary>
    /// Personel + isteğe bağlı kaynak puan aktarımı.
    /// Aynı sicili otomatik birleştirmez; mevcut sicilde yalnız geçmiş puan ekler.
    /// Ad benzerliğiyle otomatik birleştirme yapılmaz.
    /// </summary>
    public Aktarim PersonelVePuanAktar(
        IEnumerable<(string Sicil, string AdSoyad, decimal? Puan, string? Hizmet, int? Yil, int SatirNo)> satirlar,
        string kaynak,
        string? dosyaHash)
    {
        var basarili = 0;
        var hatali = 0;
        var hatalar = new List<string>();
        var aktarimId = IdUretici.Yeni(IdOnEkleri.Aktarim,
            IdUretici.SonrakiSira(_store.Depo.Aktarimlar.Select(x => x.AktarimId), IdOnEkleri.Aktarim));

        foreach (var s in satirlar)
        {
            if (string.IsNullOrWhiteSpace(s.Sicil) || string.IsNullOrWhiteSpace(s.AdSoyad))
            {
                hatali++;
                hatalar.Add($"Satır {s.SatirNo}: sicil veya ad eksik");
                continue;
            }

            var norm = s.Sicil.Trim();
            var personel = _store.Depo.Personeller
                .FirstOrDefault(p => p.SicilNo.Trim().Equals(norm, StringComparison.OrdinalIgnoreCase));
            if (personel is null)
            {
                personel = new Personel
                {
                    PersonelId = IdUretici.Yeni(IdOnEkleri.Personel,
                        IdUretici.SonrakiSira(_store.Depo.Personeller.Select(x => x.PersonelId), IdOnEkleri.Personel)),
                    SicilNo = s.Sicil.Trim(),
                    AdSoyad = s.AdSoyad.Trim(),
                    Durum = PersonelDurumu.Aktif,
                    KayitZamani = DateTime.Now,
                };
                _store.Depo.Personeller.Add(personel);
            }

            if (s.Yil is not null || s.Puan is not null)
            {
                _store.Depo.GecmisPuanlar.Add(new GecmisPuanKaydi
                {
                    KayitId = IdUretici.Yeni(IdOnEkleri.GecmisPuan,
                        IdUretici.SonrakiSira(_store.Depo.GecmisPuanlar.Select(x => x.KayitId), IdOnEkleri.GecmisPuan)),
                    AktarimId = aktarimId,
                    KaynakYil = s.Yil ?? DateTime.Now.Year,
                    PersonelId = personel.PersonelId,
                    SicilNo = personel.SicilNo,
                    AdSoyad = personel.AdSoyad,
                    KaynakPuan = s.Puan,
                    KaynakHizmetMetni = s.Hizmet,
                    KaynakSatir = s.SatirNo.ToString(),
                });
            }

            basarili++;
        }

        _store.Kaydet();
        var durum = hatali == 0 ? AktarimDurumu.Basarili
            : basarili == 0 ? AktarimDurumu.Basarisiz
            : AktarimDurumu.Kismi;
        var kaynakMetin = string.IsNullOrEmpty(dosyaHash)
            ? kaynak
            : $"{kaynak}|SHA256:{dosyaHash}";
        var a = new Aktarim
        {
            AktarimId = aktarimId,
            Zaman = DateTime.Now,
            Kaynak = kaynakMetin,
            Hedef = "Personeller+GecmisPuanlar",
            Durum = durum,
            BasariliSayisi = basarili,
            HataliSayisi = hatali,
            Ozet = hatalar.Count == 0 ? null : string.Join("; ", hatalar.Take(20)),
        };
        _store.Depo.Aktarimlar.Add(a);
        _store.Kaydet();
        return a;
    }
}
