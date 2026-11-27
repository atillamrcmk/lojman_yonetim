using Lojman.Application.Abstractions;
using Lojman.Domain;
using Lojman.Domain.Models;

namespace Lojman.Application.Services;

public sealed class LojmanServisi
{
    private readonly IDataStore _store;

    public LojmanServisi(IDataStore store) => _store = store;

    public LojmanBolge BolgeEkle(string ad, string? il = null, string? ilce = null)
    {
        var b = new LojmanBolge
        {
            BolgeId = Yeni(IdOnEkleri.Bolge, _store.Depo.Bolgeler.Select(x => x.BolgeId)),
            Ad = ad,
            Il = il,
            Ilce = ilce,
        };
        _store.Depo.Bolgeler.Add(b);
        _store.Kaydet();
        return b;
    }

    public Blok BlokEkle(string bolgeId, string ad, int? katSayisi = null, string? adres = null)
    {
        if (_store.Depo.Bolgeler.All(x => x.BolgeId != bolgeId))
            throw new IslemHatasi($"Bölge bulunamadı: {bolgeId}");
        var b = new Blok
        {
            BlokId = Yeni(IdOnEkleri.Blok, _store.Depo.Bloklar.Select(x => x.BlokId)),
            BolgeId = bolgeId,
            Ad = ad,
            KatSayisi = katSayisi,
            Adres = adres,
        };
        _store.Depo.Bloklar.Add(b);
        _store.Kaydet();
        return b;
    }

    public Daire DaireEkle(string blokId, string kapiNo, KonutTuru tur = KonutTuru.SiraTahsisli,
        string? odaSayisi = null, decimal? alan = null, int? kat = null, bool bodrum = false)
    {
        if (_store.Depo.Bloklar.All(x => x.BlokId != blokId))
            throw new IslemHatasi($"Blok bulunamadı: {blokId}");
        var d = new Daire
        {
            DaireId = Yeni(IdOnEkleri.Daire, _store.Depo.Daireler.Select(x => x.DaireId)),
            BlokId = blokId,
            KapiNo = kapiNo,
            KonutTuru = tur,
            OdaSayisi = odaSayisi,
            BrutAlanM2 = alan,
            Kat = kat,
            Bodrum = bodrum,
            Durum = DaireDurumu.Bos,
        };
        _store.Depo.Daireler.Add(d);
        _store.Kaydet();
        return d;
    }

    public Daire DaireGuncelle(string daireId, string kapiNo, KonutTuru tur,
        string? odaSayisi = null, decimal? alan = null, int? kat = null, bool bodrum = false)
    {
        var d = _store.Depo.Daireler.FirstOrDefault(x => x.DaireId == daireId)
            ?? throw new IslemHatasi($"Daire bulunamadı: {daireId}");
        d.KapiNo = kapiNo;
        d.KonutTuru = tur;
        d.OdaSayisi = odaSayisi;
        d.BrutAlanM2 = alan;
        d.Kat = kat;
        d.Bodrum = bodrum;
        _store.Kaydet();
        return d;
    }

    public void DaireSil(string daireId)
    {
        var d = _store.Depo.Daireler.FirstOrDefault(x => x.DaireId == daireId)
            ?? throw new IslemHatasi($"Daire bulunamadı: {daireId}");
        if (d.Durum == DaireDurumu.Tahsisli
            || _store.Depo.Tahsisler.Any(t => t.DaireId == daireId && t.Durum == TahsisDurumu.Aktif)
            || _store.Depo.Oturumlar.Any(o => o.DaireId == daireId && o.Durum == OturumDurumu.Aktif))
            throw new IslemHatasi("Tahsisli veya oturumlu daire silinemez. Önce çıkış kaydı alın.");

        _store.Depo.Daireler.Remove(d);
        _store.Kaydet();
    }

    public void BlokSil(string blokId)
    {
        if (_store.Depo.Bloklar.All(x => x.BlokId != blokId))
            throw new IslemHatasi($"Blok bulunamadı: {blokId}");
        if (_store.Depo.Daireler.Any(d => d.BlokId == blokId))
            throw new IslemHatasi("Blokta daire varken silinemez. Önce daireleri silin.");

        _store.Depo.Bloklar.RemoveAll(x => x.BlokId == blokId);
        _store.Kaydet();
    }

    public void BolgeSil(string bolgeId)
    {
        if (_store.Depo.Bolgeler.All(x => x.BolgeId != bolgeId))
            throw new IslemHatasi($"Bölge bulunamadı: {bolgeId}");
        if (_store.Depo.Bloklar.Any(b => b.BolgeId == bolgeId))
            throw new IslemHatasi("Bölgede blok varken silinemez. Önce blokları silin.");

        _store.Depo.Bolgeler.RemoveAll(x => x.BolgeId == bolgeId);
        _store.Kaydet();
    }

    /// <summary>Azami oturma: giriş (veya tahsis) tarihinden tam 5 yıl sonra.</summary>
    public static DateOnly PlanlananCikisHesapla(DateOnly girisVeyaTahsis) =>
        girisVeyaTahsis.AddYears(Constants.Madde9OncekiOturmaYilSiniri);

    public Tahsis TahsisEt(string daireId, string personelId, DateOnly tahsisTarihi,
        string? basvuruId = null, string? kararNo = null, DateOnly? planlananCikis = null,
        KonutTuru? konutTuru = null, bool besYilVarsayilan = true)
    {
        var daire = _store.Depo.Daireler.FirstOrDefault(d => d.DaireId == daireId)
            ?? throw new IslemHatasi($"Daire bulunamadı: {daireId}");
        if (daire.Durum != DaireDurumu.Bos)
            throw new IslemHatasi("Daire boş değil");
        if (_store.Depo.Personeller.All(p => p.PersonelId != personelId))
            throw new IslemHatasi($"Personel bulunamadı: {personelId}");

        if (konutTuru is { } tur)
            daire.KonutTuru = tur;

        var t = new Tahsis
        {
            TahsisId = Yeni(IdOnEkleri.Tahsis, _store.Depo.Tahsisler.Select(x => x.TahsisId)),
            DaireId = daireId,
            PersonelId = personelId,
            BasvuruId = basvuruId,
            TahsisTarihi = tahsisTarihi,
            PlanlananCikisTarihi = planlananCikis
                ?? (besYilVarsayilan ? PlanlananCikisHesapla(tahsisTarihi) : null),
            Durum = TahsisDurumu.Aktif,
            KararNo = kararNo,
        };
        daire.Durum = DaireDurumu.Tahsisli;
        _store.Depo.Tahsisler.Add(t);
        _store.Kaydet();
        return t;
    }

    public Oturum GirisKaydet(string tahsisId, DateOnly girisTarihi, DateOnly? planlananCikis = null)
    {
        var t = _store.Depo.Tahsisler.FirstOrDefault(x => x.TahsisId == tahsisId)
            ?? throw new IslemHatasi($"Tahsis bulunamadı: {tahsisId}");
        if (t.Durum != TahsisDurumu.Aktif)
            throw new IslemHatasi("Aktif tahsis yok");

        // Azami çıkış girişten 5 yıl (Yön. Madde 9/4)
        t.PlanlananCikisTarihi = planlananCikis ?? PlanlananCikisHesapla(girisTarihi);

        var o = new Oturum
        {
            OturumId = Yeni(IdOnEkleri.Oturum, _store.Depo.Oturumlar.Select(x => x.OturumId)),
            TahsisId = tahsisId,
            DaireId = t.DaireId,
            PersonelId = t.PersonelId,
            GirisTarihi = girisTarihi,
            Durum = OturumDurumu.Aktif,
        };
        _store.Depo.Oturumlar.Add(o);
        _store.Kaydet();
        return o;
    }

    /// <summary>Eski kayıtlarda planlanan çıkış boşsa giriş/tahsis + 5 yıl yazar.</summary>
    public DateOnly PlanlananCikisGetirVeyaDoldur(Tahsis tahsis, Oturum? oturum)
    {
        if (tahsis.PlanlananCikisTarihi is { } p) return p;
        var kok = oturum?.GirisTarihi ?? tahsis.TahsisTarihi;
        tahsis.PlanlananCikisTarihi = PlanlananCikisHesapla(kok);
        _store.Kaydet();
        return tahsis.PlanlananCikisTarihi.Value;
    }

    public void CikisKaydet(string oturumId, DateOnly cikisTarihi)
    {
        var o = _store.Depo.Oturumlar.FirstOrDefault(x => x.OturumId == oturumId)
            ?? throw new IslemHatasi($"Oturum bulunamadı: {oturumId}");
        o.CikisTarihi = cikisTarihi;
        o.Durum = OturumDurumu.CikisYapildi;

        var tahsis = _store.Depo.Tahsisler.First(x => x.TahsisId == o.TahsisId);
        tahsis.Durum = TahsisDurumu.SonaErdi;
        var daire = _store.Depo.Daireler.First(x => x.DaireId == o.DaireId);
        daire.Durum = DaireDurumu.Bos;

        // Önceki lojman kullanımına yansıt
        _store.Depo.OncekiLojmanKullanimlari.Add(new OncekiLojmanKullanimi
        {
            KullanimId = Yeni(IdOnEkleri.LojmanKullanim, _store.Depo.OncekiLojmanKullanimlari.Select(x => x.KullanimId)),
            PersonelId = o.PersonelId,
            GirisTarihi = o.GirisTarihi,
            CikisTarihi = cikisTarihi,
            KapsamDurumu = KapsamDurumu.Kapsamda,
            DogrulamaDurumu = DogrulamaDurumu.Dogrulanmadi,
            KayitZamani = DateTime.Now,
        });

        var aktifSurec = _store.Depo.BeklemeSurecleri
            .FirstOrDefault(s => s.PersonelId == o.PersonelId && s.Durum == SurecDurumu.Aktif);
        if (aktifSurec is not null)
        {
            aktifSurec.IncelemeDurumu = IncelemeDurumu.Gerekli;
            aktifSurec.IncelemeNedeni = "Önceki lojman kullanımı (dipnot 2)";
            aktifSurec.OncekiLojmandanCikisTarihi = cikisTarihi;
        }
        _store.Kaydet();
    }

    public IReadOnlyList<Daire> BosDaireler(KonutTuru? tur = null) =>
        _store.Depo.Daireler
            .Where(d => d.Durum == DaireDurumu.Bos && (tur is null || d.KonutTuru == tur))
            .ToList();

    private static string Yeni(string onek, IEnumerable<string> mevcut) =>
        IdUretici.Yeni(onek, IdUretici.SonrakiSira(mevcut, onek));
}
