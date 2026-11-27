using Lojman.Application.Abstractions;
using Lojman.Domain;
using Lojman.Domain.Models;
using Lojman.Domain.Scoring;

namespace Lojman.Application.Services;

/// <summary>
/// Madde 9: eşit puanda hizmet süresi fazla olan önde;
/// ikisi de eşitse AdCekmeGerekli — kura sonucu üretilmez.
/// </summary>
public sealed class SiralamaServisi
{
    private readonly IDataStore _store;
    private readonly BasvuruServisi _basvurular;

    public SiralamaServisi(IDataStore store, BasvuruServisi basvurular)
    {
        _store = store;
        _basvurular = basvurular;
    }

    public (List<SiraCetveliSatiri> Cetvel, List<SiraCetveliSatiri> ListeDisi) YilCetveli(int yil)
    {
        var uygun = new List<(SiraCetveliSatiri Satir, decimal Puan, Sure Hizmet)>();
        var disi = new List<SiraCetveliSatiri>();

        foreach (var b in _store.Depo.Basvurular.Where(x => x.DegerlendirmeYili == yil && x.Durum != BasvuruDurumu.Iptal))
        {
            var p = _store.Depo.Personeller.First(x => x.PersonelId == b.PersonelId);
            var satir = Olustur(b, p);
            var hesap = _basvurular.SonHesaplama(b.BasvuruId);
            // Toplam puan varsa cetvele alınır (onay / kesin bayrağı sıralamayı bloke etmez)
            if (hesap?.ToplamPuan is null)
            {
                satir.Durum = "LISTE_DISI";
                satir.Not = hesap is null ? "Hesaplama yok" : "Toplam puan yok";
                disi.Add(satir);
                continue;
            }

            var puan = hesap.ToplamPuan.Value;
            var hizmet = new Sure(b.M05_Yil ?? 0, b.M05_Ay ?? 0, b.M05_Gun ?? 0).Normal();
            satir.ToplamPuan = puan;
            satir.DegerlendirmeYili = b.DegerlendirmeYili;
            var surec = _store.Depo.BeklemeSurecleri.FirstOrDefault(s => s.BeklemeSureciId == b.BeklemeSureciId);
            if (surec is not null)
                satir.IlkBasvuruTarihi = surec.IlkBasvuruTarihi.ToString("dd.MM.yyyy");
            var beklemeKalem = hesap.Kalemler.FirstOrDefault(k => k.Bent == "h")
                ?? _store.Depo.PuanKalemleri.FirstOrDefault(k => k.HesaplamaId == hesap.HesaplamaId && k.Bent == "h");
            if (beklemeKalem?.Girdi is { Length: > 0 } girdi && string.IsNullOrWhiteSpace(satir.BeklemeSuresi))
                satir.BeklemeSuresi = girdi;
            satir.Durum = hesap.Durum == HesaplamaDurumu.Kesin ? "RESMI" : "HESAPLANDI";
            if (b.Durum != BasvuruDurumu.Onaylandi)
                satir.Not = "Başvuru henüz onaylanmadı (puan sıralamada)";
            else if (hesap.Durum != HesaplamaDurumu.Kesin)
                satir.Not = "Puan kesin değil (politika/uyarı var)";
            uygun.Add((satir, puan, hizmet));
        }

        var sirali = uygun
            .OrderByDescending(x => x.Puan)
            .ThenByDescending(x => x.Hizmet.Yil)
            .ThenByDescending(x => x.Hizmet.Ay)
            .ThenByDescending(x => x.Hizmet.Gun)
            .ToList();

        var cetvel = new List<SiraCetveliSatiri>();
        var sira = 1;
        for (var i = 0; i < sirali.Count; i++)
        {
            var (satir, puan, hizmet) = sirali[i];
            var adCekme = false;
            if (i > 0)
            {
                var onceki = sirali[i - 1];
                if (onceki.Puan == puan && onceki.Hizmet.CompareTo(hizmet) == 0)
                    adCekme = true;
            }
            if (i + 1 < sirali.Count)
            {
                var sonraki = sirali[i + 1];
                if (sonraki.Puan == puan && sonraki.Hizmet.CompareTo(hizmet) == 0)
                    adCekme = true;
            }

            satir.Sira = sira;
            satir.AdCekmeGerekli = adCekme;
            if (adCekme)
                satir.Not = "Eşit puan ve hizmet süresi – Madde 9 gereği ad çekme gerekir; kura sonucu üretilmez.";
            cetvel.Add(satir);
            sira++;
        }
        return (cetvel, disi);
    }

    public SiraCetveli Kaydet(int yil, string? aciklama = null)
    {
        var (satirlar, _) = YilCetveli(yil);
        var cetvel = new SiraCetveli
        {
            CetvelId = IdUretici.Yeni(IdOnEkleri.SiraCetveli,
                IdUretici.SonrakiSira(_store.Depo.SiraCetvelleri.Select(x => x.CetvelId), IdOnEkleri.SiraCetveli)),
            DegerlendirmeYili = yil,
            OlusturmaZamani = DateTime.Now,
            Durum = SiraCetveliDurumu.Taslak,
            Aciklama = aciklama,
            Satirlar = satirlar,
        };
        foreach (var s in satirlar)
        {
            s.CetvelId = cetvel.CetvelId;
            _store.Depo.SiraCetveliSatirlari.Add(s);
        }
        _store.Depo.SiraCetvelleri.Add(cetvel);
        _store.Kaydet();
        return cetvel;
    }

    private static SiraCetveliSatiri Olustur(Basvuru b, Personel p) => new()
    {
        DegerlendirmeYili = b.DegerlendirmeYili,
        PersonelId = p.PersonelId,
        BasvuruId = b.BasvuruId,
        AdSoyad = p.AdSoyad ?? b.M01_AdSoyad ?? "",
        Unvan = b.M03_GorevUnvani,
        GorevYeri = b.M04_GorevYeri,
        MedeniHal = b.M08_MedeniHal,
        CocukSayisi = b.M14_CocukSayisi,
        HizmetSuresi = SureYazi(b.M05_Yil, b.M05_Ay, b.M05_Gun, b.M05_SureMetni),
        BeklemeSuresi = SureYazi(b.M07_Yil, b.M07_Ay, b.M07_Gun, b.M07_SureMetni),
    };

    /// <summary>Tüm değerlendirme yıllarının sıralamasını tek listede (özet görünüm).</summary>
    public (List<SiraCetveliSatiri> Cetvel, List<SiraCetveliSatiri> ListeDisi) TumYillarOzeti()
    {
        var yillar = _store.Depo.Basvurular
            .Where(b => b.Durum != BasvuruDurumu.Iptal)
            .Select(b => b.DegerlendirmeYili)
            .Distinct()
            .OrderByDescending(y => y)
            .ToList();
        var cetvel = new List<SiraCetveliSatiri>();
        var disi = new List<SiraCetveliSatiri>();
        foreach (var yil in yillar)
        {
            var (c, d) = YilCetveli(yil);
            cetvel.AddRange(c);
            disi.AddRange(d);
        }
        return (cetvel, disi);
    }

    private static string? SureYazi(int? y, int? a, int? g, string? ham)
    {
        if (!string.IsNullOrWhiteSpace(ham)) return ham;
        if (y is null && a is null && g is null) return null;
        return $"{y ?? 0} yıl {a ?? 0} ay {g ?? 0} gün";
    }
}
