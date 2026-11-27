using Lojman.Application.Abstractions;
using Lojman.Application.Scoring;
using Lojman.Domain;
using Lojman.Domain.Models;
using Lojman.Domain.Scoring;

namespace Lojman.Application.Services;

public sealed class BasvuruServisi
{
    private readonly IDataStore _store;
    private readonly PolitikaServisi _politikalar;

    public BasvuruServisi(IDataStore store, PolitikaServisi politikalar)
    {
        _store = store;
        _politikalar = politikalar;
    }

    public Personel PersonelEkle(string sicilNo, string adSoyad)
    {
        var norm = sicilNo.Trim().ToUpperInvariant();
        if (_store.Depo.Personeller.Any(p => p.SicilNo.Trim().ToUpperInvariant() == norm))
            throw new IslemHatasi($"Sicil numarası zaten kayıtlı: {sicilNo}");

        var p = new Personel
        {
            PersonelId = YeniId(IdOnEkleri.Personel, _store.Depo.Personeller.Select(x => x.PersonelId)),
            SicilNo = sicilNo.Trim(),
            AdSoyad = adSoyad.Trim(),
            Durum = PersonelDurumu.Aktif,
            KayitZamani = DateTime.Now,
        };
        _store.Depo.Personeller.Add(p);
        _store.Kaydet();
        return p;
    }

    public (BeklemeSureci Surec, Basvuru Basvuru) IlkBasvuru(
        string personelId, DateOnly ilkBasvuruTarihi, int degerlendirmeYili, DateOnly? beyannameTarihi = null)
    {
        var personel = PersonelGetir(personelId);
        if (_store.Depo.BeklemeSurecleri.Any(s => s.PersonelId == personelId && s.Durum == SurecDurumu.Aktif))
            throw new IslemHatasi("Aktif bekleme süreci varken ilk başvuru açılamaz; yenileme kullanın");

        var surec = new BeklemeSureci
        {
            BeklemeSureciId = YeniId(IdOnEkleri.BeklemeSureci, _store.Depo.BeklemeSurecleri.Select(x => x.BeklemeSureciId)),
            PersonelId = personelId,
            IlkBasvuruTarihi = ilkBasvuruTarihi,
            // Puan (h): bekleme ilk başvuru tarihinden hesaba esasa kadar
            BeklemeBaslangicTarihi = ilkBasvuruTarihi,
            BaslangicDayanagi = "İlk başvuru tarihi",
            BaslangicDogrulamaDurumu = DogrulamaDurumu.Dogrulandi,
            BaslangicDogrulamaZamani = DateTime.Now,
            Durum = SurecDurumu.Aktif,
            KayitTuru = KayitTuru.Canli,
            KayitZamani = DateTime.Now,
        };
        var basvuru = YeniBasvuru(personel, surec, degerlendirmeYili, BasvuruTuru.Ilk, null, beyannameTarihi);
        _store.Depo.BeklemeSurecleri.Add(surec);
        _store.Depo.Basvurular.Add(basvuru);
        KontrolleriOlustur(basvuru);
        _store.Kaydet();
        return (surec, basvuru);
    }

    /// <summary>
    /// Önceki yıl başvurusunu yeni yıla yeniler.
    /// Hedef yılda kayıt varsa hata vermez; beyanı önceki yıldan günceller.
    /// </summary>
    public Basvuru Yenile(string oncekiBasvuruId, int yeniYil)
    {
        var onceki = BasvuruGetir(oncekiBasvuruId);
        if (onceki.Durum == BasvuruDurumu.Iptal)
            throw new IslemHatasi("İptal edilmiş başvuru yenilenemez");
        if (yeniYil <= onceki.DegerlendirmeYili)
            throw new IslemHatasi("Yenileme yılı önceki yıldan büyük olmalı");

        var surec = SurecGetir(onceki.BeklemeSureciId);
        if (surec.Durum != SurecDurumu.Aktif)
            throw new IslemHatasi("Bekleme süreci aktif değil; yenileme yapılamaz");

        var mevcut = _store.Depo.Basvurular.FirstOrDefault(b =>
            b.BeklemeSureciId == onceki.BeklemeSureciId
            && b.DegerlendirmeYili == yeniYil
            && b.Durum != BasvuruDurumu.Iptal);

        // Bekleme kökü: ilk başvuru tarihi (yenilemede değişmez)
        if (surec.BeklemeBaslangicTarihi is null && surec.IlkBasvuruTarihi.Year >= 1990)
        {
            surec.BeklemeBaslangicTarihi = surec.IlkBasvuruTarihi;
            surec.BaslangicDayanagi ??= "İlk başvuru tarihi";
            if (surec.BaslangicDogrulamaDurumu != DogrulamaDurumu.Dogrulandi)
            {
                surec.BaslangicDogrulamaDurumu = DogrulamaDurumu.Dogrulandi;
                surec.BaslangicDogrulamaZamani = DateTime.Now;
            }
        }

        if (mevcut is not null)
        {
            // Zaten var → önceki beyandan güncelle (değişmeyenler korunur / taşınır)
            KopyalaBeyan(onceki, mevcut, yeniYil);
            mevcut.OncekiBasvuruId = onceki.BasvuruId;
            mevcut.BasvuruTuru = BasvuruTuru.Yenileme;
            if (mevcut.Durum == BasvuruDurumu.Iptal)
                mevcut.Durum = BasvuruDurumu.Taslak;
            BeklemeSuresiniIlkBasvurudanYaz(surec, mevcut);
            IliskiliKayitlariSenkronizeEt(onceki.BasvuruId, mevcut.BasvuruId);
            _store.Kaydet();
            return mevcut;
        }

        var personel = PersonelGetir(onceki.PersonelId);
        var yeni = YeniBasvuru(personel, surec, yeniYil, BasvuruTuru.Yenileme, onceki.BasvuruId, null);
        KopyalaBeyan(onceki, yeni, yeniYil);
        BeklemeSuresiniIlkBasvurudanYaz(surec, yeni);
        _store.Depo.Basvurular.Add(yeni);
        KontrolleriOlustur(yeni);
        // Önceki yıl kontrol edilmişse yenilemede tekrar bekletme
        foreach (var k in yeni.Kontroller)
            k.Durum = KontrolDurumu.KontrolEdildi;

        IliskiliKayitlariKopyala(onceki.BasvuruId, yeni.BasvuruId);
        _store.Kaydet();
        return yeni;
    }

    /// <summary>
    /// M07 = ilk başvuru / bekleme başlangıcı → hesaba esas (yenilemede kopyalanan eski M07 ezilir).
    /// </summary>
    private static void BeklemeSuresiniIlkBasvurudanYaz(BeklemeSureci surec, Basvuru basvuru)
    {
        var bas = surec.BeklemeBaslangicTarihi
                  ?? (surec.IlkBasvuruTarihi.Year >= 1990 ? surec.IlkBasvuruTarihi : (DateOnly?)null);
        var bit = basvuru.HesabaEsasTarih;
        if (bas is null || bit is null || bas > bit)
            return;

        var sure = SureHesap.TakvimFarki(bas.Value, bit.Value, bitisDahil: false);
        basvuru.M07_Yil = sure.Yil;
        basvuru.M07_Ay = sure.Ay;
        basvuru.M07_Gun = sure.Gun;
    }

    private void IliskiliKayitlariKopyala(string kaynakBasvuruId, string hedefBasvuruId)
    {
        foreach (var f in _store.Depo.AileFertleri.Where(x => x.BasvuruId == kaynakBasvuruId))
            _store.Depo.AileFertleri.Add(CloneFert(f, hedefBasvuruId));

        foreach (var t in _store.Depo.Tercihler.Where(x => x.BasvuruId == kaynakBasvuruId))
        {
            _store.Depo.Tercihler.Add(new Tercih
            {
                TercihId = YeniId(IdOnEkleri.Tercih, _store.Depo.Tercihler.Select(x => x.TercihId)),
                BasvuruId = hedefBasvuruId,
                SiraNo = t.SiraNo,
                Semt = t.Semt,
                BrutAlanM2 = t.BrutAlanM2,
                OdaSayisi = t.OdaSayisi,
            });
        }

        foreach (var g in _store.Depo.GelirKalemleri.Where(x => x.BasvuruId == kaynakBasvuruId))
        {
            _store.Depo.GelirKalemleri.Add(new GelirKalemi
            {
                GelirId = YeniId(IdOnEkleri.Gelir, _store.Depo.GelirKalemleri.Select(x => x.GelirId)),
                BasvuruId = hedefBasvuruId,
                KimeAit = g.KimeAit,
                GelirTuru = g.GelirTuru,
                KonutKiraGeliri = g.KonutKiraGeliri,
                Surekli = g.Surekli,
                AylikNet = g.AylikNet,
                YillikTutar = g.YillikTutar,
                TespitYontemi = g.TespitYontemi,
                Aciklama = g.Aciklama,
            });
        }

        foreach (var b in _store.Depo.Belgeler.Where(x => x.BasvuruId == kaynakBasvuruId))
        {
            _store.Depo.Belgeler.Add(new Belge
            {
                BelgeId = YeniId(IdOnEkleri.Belge, _store.Depo.Belgeler.Select(x => x.BelgeId)),
                BasvuruId = hedefBasvuruId,
                OncekiBelgeId = b.BelgeId,
                BelgeTuru = b.BelgeTuru,
                TarihSayi = b.TarihSayi,
                Veren = b.Veren,
                EngelOrani = b.EngelOrani,
                IbrazTarihi = b.IbrazTarihi,
                Aciklama = b.Aciklama,
                DogrulamaDurumu = DogrulamaDurumu.Dogrulanmadi,
            });
        }
    }

    /// <summary>
    /// Hedef başvuruda aile/tercih/gelir yoksa önceki yıldan doldurur; varsa dokunmaz.
    /// </summary>
    private void IliskiliKayitlariSenkronizeEt(string kaynakBasvuruId, string hedefBasvuruId)
    {
        if (!_store.Depo.AileFertleri.Any(x => x.BasvuruId == hedefBasvuruId))
        {
            foreach (var f in _store.Depo.AileFertleri.Where(x => x.BasvuruId == kaynakBasvuruId))
                _store.Depo.AileFertleri.Add(CloneFert(f, hedefBasvuruId));
        }
        if (!_store.Depo.Tercihler.Any(x => x.BasvuruId == hedefBasvuruId))
        {
            foreach (var t in _store.Depo.Tercihler.Where(x => x.BasvuruId == kaynakBasvuruId))
            {
                _store.Depo.Tercihler.Add(new Tercih
                {
                    TercihId = YeniId(IdOnEkleri.Tercih, _store.Depo.Tercihler.Select(x => x.TercihId)),
                    BasvuruId = hedefBasvuruId,
                    SiraNo = t.SiraNo,
                    Semt = t.Semt,
                    BrutAlanM2 = t.BrutAlanM2,
                    OdaSayisi = t.OdaSayisi,
                });
            }
        }
        if (!_store.Depo.GelirKalemleri.Any(x => x.BasvuruId == hedefBasvuruId))
        {
            foreach (var g in _store.Depo.GelirKalemleri.Where(x => x.BasvuruId == kaynakBasvuruId))
            {
                _store.Depo.GelirKalemleri.Add(new GelirKalemi
                {
                    GelirId = YeniId(IdOnEkleri.Gelir, _store.Depo.GelirKalemleri.Select(x => x.GelirId)),
                    BasvuruId = hedefBasvuruId,
                    KimeAit = g.KimeAit,
                    GelirTuru = g.GelirTuru,
                    KonutKiraGeliri = g.KonutKiraGeliri,
                    Surekli = g.Surekli,
                    AylikNet = g.AylikNet,
                    YillikTutar = g.YillikTutar,
                    TespitYontemi = g.TespitYontemi,
                    Aciklama = g.Aciklama,
                });
            }
        }
    }

    public void BeklemeBaslangiciniBelirle(string surecId, DateOnly tarih, string dayanak, string belgeTarihSayisi)
    {
        var s = SurecGetir(surecId);
        if (s.IncelemeDurumu == IncelemeDurumu.Gerekli)
            throw new IslemHatasi("İnceleme tamamlanmadan bekleme başlangıcı onaylanamaz");
        s.BeklemeBaslangicTarihi = tarih;
        s.BaslangicDayanagi = dayanak;
        s.DayanakBelgeTarihSayisi = belgeTarihSayisi;
        s.BaslangicDogrulamaDurumu = DogrulamaDurumu.Dogrulandi;
        s.BaslangicDogrulamaZamani = DateTime.Now;
        _store.Kaydet();
    }

    public HizmetDonemi HizmetDonemiEkle(string personelId, string? kurum, DateOnly baslangic, DateOnly? bitis,
        KapsamDurumu? kapsam, string? dayanak)
    {
        PersonelGetir(personelId);
        var d = new HizmetDonemi
        {
            DonemId = YeniId(IdOnEkleri.HizmetDonemi, _store.Depo.HizmetDonemleri.Select(x => x.DonemId)),
            PersonelId = personelId,
            Kurum = kurum,
            BaslangicTarihi = baslangic,
            BitisTarihi = bitis,
            KapsamDurumu = kapsam,
            Dayanak = dayanak,
            DogrulamaDurumu = DogrulamaDurumu.Dogrulanmadi,
            KayitZamani = DateTime.Now,
        };
        _store.Depo.HizmetDonemleri.Add(d);
        _store.Kaydet();
        return d;
    }

    public void DonemDogrula(string donemId)
    {
        var d = _store.Depo.HizmetDonemleri.FirstOrDefault(x => x.DonemId == donemId)
            ?? throw new IslemHatasi($"Hizmet dönemi bulunamadı: {donemId}");
        d.DogrulamaDurumu = DogrulamaDurumu.Dogrulandi;
        _store.Kaydet();
    }

    public void BasvuruGuncelle(string basvuruId, Action<Basvuru> guncelle, string? gerekce = null, string? dayanak = null)
    {
        var b = BasvuruGetir(basvuruId);
        if (b.Durum == BasvuruDurumu.Iptal)
            throw new IslemHatasi("İptal edilmiş başvuru değiştirilemez");
        guncelle(b);
        if (gerekce is not null)
        {
            _store.Depo.IslemGecmisi.Add(new IslemGecmisi
            {
                GunlukId = YeniId(IdOnEkleri.Islem, _store.Depo.IslemGecmisi.Select(x => x.GunlukId)),
                Zaman = DateTime.Now,
                Sayfa = "Basvurular",
                KayitId = basvuruId,
                Gerekce = gerekce,
                Dayanak = dayanak,
            });
        }
        _store.Kaydet();
    }

    public void KontrolIsaretle(string basvuruId, string bolum, KontrolDurumu durum)
    {
        var b = BasvuruGetir(basvuruId);
        var k = b.Kontroller.FirstOrDefault(x => x.Bolum == bolum)
            ?? throw new IslemHatasi($"Kontrol bölümü yok: {bolum}");
        k.Durum = durum;
        k.KontrolZamani = DateTime.Now;
        _store.Kaydet();
    }

    public void TumKontrolleriIsaretle(string basvuruId, KontrolDurumu durum = KontrolDurumu.KontrolEdildi)
    {
        var b = BasvuruGetir(basvuruId);
        foreach (var k in b.Kontroller)
        {
            k.Durum = durum;
            k.KontrolZamani = DateTime.Now;
        }
        _store.Kaydet();
    }

    public AileFerdi FertEkle(string basvuruId, AileFerdi fert)
    {
        BasvuruGetir(basvuruId);
        fert.BasvuruId = basvuruId;
        if (string.IsNullOrEmpty(fert.FertId))
            fert.FertId = YeniId(IdOnEkleri.AileFerdi, _store.Depo.AileFertleri.Select(x => x.FertId));
        _store.Depo.AileFertleri.Add(fert);
        _store.Kaydet();
        return fert;
    }

    public Belge BelgeEkle(string basvuruId, Belge belge)
    {
        BasvuruGetir(basvuruId);
        belge.BasvuruId = basvuruId;
        if (string.IsNullOrEmpty(belge.BelgeId))
            belge.BelgeId = YeniId(IdOnEkleri.Belge, _store.Depo.Belgeler.Select(x => x.BelgeId));
        _store.Depo.Belgeler.Add(belge);
        _store.Kaydet();
        return belge;
    }

    public void BelgeDogrula(string belgeId, DogrulamaDurumu durum)
    {
        var b = _store.Depo.Belgeler.FirstOrDefault(x => x.BelgeId == belgeId)
            ?? throw new IslemHatasi($"Belge bulunamadı: {belgeId}");
        b.DogrulamaDurumu = durum;
        b.DogrulamaZamani = DateTime.Now;
        _store.Kaydet();
    }

    public GelirKalemi GelirEkle(string basvuruId, GelirKalemi gelir)
    {
        BasvuruGetir(basvuruId);
        gelir.BasvuruId = basvuruId;
        if (string.IsNullOrEmpty(gelir.GelirId))
            gelir.GelirId = YeniId(IdOnEkleri.Gelir, _store.Depo.GelirKalemleri.Select(x => x.GelirId));
        _store.Depo.GelirKalemleri.Add(gelir);
        _store.Kaydet();
        return gelir;
    }

    public Katsayi KatsayiEkle(DateOnly baslangic, DateOnly? bitis, decimal deger, string dayanak)
    {
        if (string.IsNullOrWhiteSpace(dayanak))
            throw new IslemHatasi("Katsayı dayanak gerektirir");
        var k = new Katsayi
        {
            KatsayiId = YeniId(IdOnEkleri.Katsayi, _store.Depo.Katsayilar.Select(x => x.KatsayiId)),
            GecerlilikBaslangic = baslangic,
            GecerlilikBitis = bitis,
            Deger = deger,
            Dayanak = dayanak,
            KayitZamani = DateTime.Now,
        };
        _store.Depo.Katsayilar.Add(k);
        _store.Kaydet();
        return k;
    }

    public (Hesaplama Kayit, PuanSonucu Sonuc) Hesapla(string basvuruId, string? hesaplayan = null, string? gerekce = null)
    {
        var b = BasvuruGetir(basvuruId);
        var surec = SurecGetir(b.BeklemeSureciId);
        // M07 beyanı tarih aralığıyla hizala; puan (h) zaten bu aralıktan hesaplanır
        BeklemeSuresiniIlkBasvurudanYaz(surec, b);
        var girdi = HesapGirdiOlustur(b);
        var sonuc = PuanHesaplayici.Hesapla(girdi);

        var h = new Hesaplama
        {
            HesaplamaId = YeniId(IdOnEkleri.Hesaplama, _store.Depo.Hesaplamalar.Select(x => x.HesaplamaId)),
            BasvuruId = b.BasvuruId,
            PersonelId = b.PersonelId,
            BeklemeSureciId = b.BeklemeSureciId,
            DegerlendirmeYili = b.DegerlendirmeYili,
            IlkBasvuruTarihi = surec.IlkBasvuruTarihi,
            BeklemeBaslangicTarihi = surec.BeklemeBaslangicTarihi,
            BeyannameTarihi = b.BeyannameTarihi,
            HesabaEsasTarih = b.HesabaEsasTarih,
            HesaplamaZamani = DateTime.Now,
            Hesaplayan = hesaplayan,
            Gerekce = gerekce,
            Durum = sonuc.Durum,
            ToplamPuan = sonuc.Toplam,
            PolitikaOzeti = string.Join(";", sonuc.Politikalar.Select(kv => $"{kv.Key}={kv.Value ?? "-"}")),
            Uyarilar = string.Join(" | ", sonuc.Uyarilar.Concat(sonuc.Bilgiler)),
        };
        foreach (var k in sonuc.Kalemler)
        {
            var pk = new PuanKalemi
            {
                KalemId = YeniId(IdOnEkleri.PuanKalemi, _store.Depo.PuanKalemleri.Select(x => x.KalemId)),
                HesaplamaId = h.HesaplamaId,
                Bent = k.Bent,
                Aciklama = k.Aciklama,
                Durum = k.Durum,
                Girdi = k.Girdi,
                Puan = k.Puan,
                Not = string.Join("; ", k.Notlar),
            };
            h.Kalemler.Add(pk);
            _store.Depo.PuanKalemleri.Add(pk);
        }
        _store.Depo.Hesaplamalar.Add(h);
        // Toplam üretildiyse onayla; daha önce onaylıysa puanı yenileyip onayı güncelle
        if (sonuc.Toplam is not null &&
            b.Durum != BasvuruDurumu.Iptal &&
            b.BeyannameTarihi is not null &&
            b.HesabaEsasTarih is not null)
        {
            b.Durum = BasvuruDurumu.Onaylandi;
            b.Onaylayan = hesaplayan ?? b.Onaylayan ?? "hesaplama";
            b.OnayZamani = DateTime.Now;
        }
        _store.Kaydet();
        return (h, sonuc);
    }

    public Hesaplama? SonHesaplama(string basvuruId) =>
        _store.Depo.Hesaplamalar
            .Where(h => h.BasvuruId == basvuruId)
            .OrderByDescending(h => h.HesaplamaZamani)
            .FirstOrDefault();

    public void Onayla(string basvuruId, string onaylayan)
    {
        var b = BasvuruGetir(basvuruId);
        if (b.BeyannameTarihi is null || b.HesabaEsasTarih is null)
            throw new IslemHatasi("Beyanname tarihi ve hesaba esas tarih zorunlu");
        var hesap = SonHesaplama(basvuruId);
        // Toplam puan üretildiyse kontrol listesi onayın önünü kesmesin
        if (hesap?.ToplamPuan is null &&
            b.Kontroller.Any(k => k.Durum != KontrolDurumu.KontrolEdildi))
            throw new IslemHatasi("Önce Kaydet ve Hesapla ile toplam puan üretin veya tüm kontrolleri işaretleyin");
        b.Durum = BasvuruDurumu.Onaylandi;
        b.Onaylayan = onaylayan;
        b.OnayZamani = DateTime.Now;
        _store.Kaydet();
    }

    public void BasvuruSil(string basvuruId)
    {
        var b = BasvuruGetir(basvuruId);
        var personelId = b.PersonelId;
        var surecId = b.BeklemeSureciId;

        _store.Depo.AileFertleri.RemoveAll(x => x.BasvuruId == basvuruId);
        _store.Depo.Belgeler.RemoveAll(x => x.BasvuruId == basvuruId);
        _store.Depo.GelirKalemleri.RemoveAll(x => x.BasvuruId == basvuruId);
        _store.Depo.KonutBeyanlari.RemoveAll(x => x.BasvuruId == basvuruId);
        _store.Depo.Tercihler.RemoveAll(x => x.BasvuruId == basvuruId);
        _store.Depo.SiraCetveliSatirlari.RemoveAll(x => x.BasvuruId == basvuruId);

        var hesapIds = _store.Depo.Hesaplamalar
            .Where(h => h.BasvuruId == basvuruId)
            .Select(h => h.HesaplamaId)
            .ToHashSet(StringComparer.Ordinal);
        if (hesapIds.Count > 0)
        {
            _store.Depo.PuanKalemleri.RemoveAll(k => hesapIds.Contains(k.HesaplamaId));
            _store.Depo.Hesaplamalar.RemoveAll(h => hesapIds.Contains(h.HesaplamaId));
        }

        foreach (var diger in _store.Depo.Basvurular.Where(x => x.OncekiBasvuruId == basvuruId))
            diger.OncekiBasvuruId = null;

        foreach (var t in _store.Depo.Tahsisler.Where(x => x.BasvuruId == basvuruId))
            t.BasvuruId = null;

        _store.Depo.IslemGecmisi.RemoveAll(x => x.KayitId == basvuruId);
        _store.Depo.Basvurular.Remove(b);

        // Bu süreçte başka başvuru kalmadıysa süreci de kaldır
        if (!_store.Depo.Basvurular.Any(x => x.BeklemeSureciId == surecId))
        {
            _store.Depo.BeklemeOlaylari.RemoveAll(x => x.BeklemeSureciId == surecId);
            _store.Depo.BeklemeSurecleri.RemoveAll(x => x.BeklemeSureciId == surecId);
        }

        // Personelin hiç başvurusu kalmadıysa listeden de sil (Yeni Başvuru’da görünmesin)
        if (!_store.Depo.Basvurular.Any(x => x.PersonelId == personelId))
            PersonelVeBaglariniSil(personelId);

        _store.Kaydet();
    }

    /// <summary>Başvurusu kalmamış personeli ve bağlı kayıtlarını kaldırır.</summary>
    public void PersonelVeBaglariniSil(string personelId)
    {
        var surecIds = _store.Depo.BeklemeSurecleri
            .Where(s => s.PersonelId == personelId)
            .Select(s => s.BeklemeSureciId)
            .ToHashSet(StringComparer.Ordinal);

        _store.Depo.BeklemeOlaylari.RemoveAll(x => surecIds.Contains(x.BeklemeSureciId));
        _store.Depo.BeklemeSurecleri.RemoveAll(x => x.PersonelId == personelId);
        _store.Depo.HizmetDonemleri.RemoveAll(x => x.PersonelId == personelId);
        _store.Depo.OncekiLojmanKullanimlari.RemoveAll(x => x.PersonelId == personelId);
        _store.Depo.Personeller.RemoveAll(x => x.PersonelId == personelId);
    }

    /// <summary>Hiç başvurusu kalmamış personelleri temizler (eski silme artıkları).</summary>
    public int YetimPersonelleriTemizle()
    {
        var aktif = _store.Depo.Basvurular
            .Select(b => b.PersonelId)
            .ToHashSet(StringComparer.Ordinal);
        var yetimler = _store.Depo.Personeller
            .Where(p => !aktif.Contains(p.PersonelId))
            .Select(p => p.PersonelId)
            .ToList();
        foreach (var id in yetimler)
            PersonelVeBaglariniSil(id);
        if (yetimler.Count > 0)
            _store.Kaydet();
        return yetimler.Count;
    }

    public BasvuruHesapGirdi HesapGirdiOlustur(Basvuru b)
    {
        var surec = SurecGetir(b.BeklemeSureciId);
        return new BasvuruHesapGirdi
        {
            Basvuru = b,
            BeklemeSureci = surec,
            HizmetDonemleri = _store.Depo.HizmetDonemleri.Where(x => x.PersonelId == b.PersonelId).ToList(),
            OncekiLojmanKullanimlari = _store.Depo.OncekiLojmanKullanimlari.Where(x => x.PersonelId == b.PersonelId).ToList(),
            BeklemeOlaylari = _store.Depo.BeklemeOlaylari.Where(x => x.BeklemeSureciId == surec.BeklemeSureciId).ToList(),
            AileFertleri = _store.Depo.AileFertleri.Where(x => x.BasvuruId == b.BasvuruId).ToList(),
            Belgeler = _store.Depo.Belgeler.Where(x => x.BasvuruId == b.BasvuruId).ToList(),
            GelirKalemleri = _store.Depo.GelirKalemleri.Where(x => x.BasvuruId == b.BasvuruId).ToList(),
            Katsayilar = _store.Depo.Katsayilar.ToList(),
            Politikalar = _politikalar.DogrulanmisYontemler(),
            Kontroller = b.Kontroller.ToDictionary(k => k.Bolum, k => k.Durum),
        };
    }

    public Basvuru BasvuruGetir(string id) =>
        _store.Depo.Basvurular.FirstOrDefault(b => b.BasvuruId == id)
        ?? throw new IslemHatasi($"Başvuru bulunamadı: {id}");

    public Personel PersonelGetir(string id) =>
        _store.Depo.Personeller.FirstOrDefault(p => p.PersonelId == id)
        ?? throw new IslemHatasi($"Personel bulunamadı: {id}");

    public BeklemeSureci SurecGetir(string id) =>
        _store.Depo.BeklemeSurecleri.FirstOrDefault(s => s.BeklemeSureciId == id)
        ?? throw new IslemHatasi($"Bekleme süreci bulunamadı: {id}");

    private Basvuru YeniBasvuru(Personel personel, BeklemeSureci surec, int yil, BasvuruTuru tur,
        string? oncekiId, DateOnly? beyannameTarihi)
    {
        // Puan kesim tarihi: sıraya giriş günüyle aynı kalırsa (h) bekleme 0 olur.
        // Değerlendirme yılı giriş yılından sonraysa varsayılanı o yılın cetvel gününe çek.
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var yilVarsayilan = bugun.Year == yil ? bugun : new DateOnly(yil, 4, 1);
        var esas = beyannameTarihi;
        if (esas is null)
            esas = yilVarsayilan;
        else if (yil > surec.IlkBasvuruTarihi.Year && esas == surec.IlkBasvuruTarihi)
            esas = yilVarsayilan;

        return new Basvuru
        {
            BasvuruId = YeniId(IdOnEkleri.Basvuru, _store.Depo.Basvurular.Select(x => x.BasvuruId)),
            PersonelId = personel.PersonelId,
            BeklemeSureciId = surec.BeklemeSureciId,
            DegerlendirmeYili = yil,
            BasvuruTuru = tur,
            OncekiBasvuruId = oncekiId,
            BeyannameTarihi = beyannameTarihi ?? esas,
            HesabaEsasTarih = esas,
            Durum = BasvuruDurumu.Taslak,
            KayitTuru = KayitTuru.Canli,
            KayitZamani = DateTime.Now,
            M01_AdSoyad = personel.AdSoyad,
            M02_SicilNo = personel.SicilNo,
            // Varsayılanlar: boş alanlar puanı bloke etmesin; kullanıcı doldurur/düzeltir
            M05_Yil = 0, M05_Ay = 0, M05_Gun = 0,
            M06_Yil = 0, M06_Ay = 0, M06_Gun = 0,
            M07_Yil = 0, M07_Ay = 0, M07_Gun = 0,
            M09_Var = EvetHayir.Hayir,
            M10_Var = EvetHayir.Hayir,
            M14_CocukSayisi = 0,
            M15_AileFerdiSayisi = 0,
            M16_Engelli = EvetHayir.Hayir,
            M17_Var = EvetHayir.Hayir,
            M18_Gazi = EvetHayir.Hayir,
            M18_SehitYakini = EvetHayir.Hayir,
            M20_YillikGelir = 0m,
        };
    }

    private void KontrolleriOlustur(Basvuru b)
    {
        foreach (var bolum in Constants.KontrolBolumleri)
        {
            b.Kontroller.Add(new BasvuruKontrol
            {
                KontrolId = YeniId(IdOnEkleri.Kontrol, b.Kontroller.Select(x => x.KontrolId)
                    .Concat(_store.Depo.Basvurular.SelectMany(x => x.Kontroller).Select(x => x.KontrolId))),
                BasvuruId = b.BasvuruId,
                Bolum = bolum,
                Durum = KontrolDurumu.KontrolBekliyor,
            });
        }
    }

    private static void KopyalaBeyan(Basvuru kaynak, Basvuru hedef, int? yeniYil = null)
    {
        hedef.M01_AdSoyad = kaynak.M01_AdSoyad;
        hedef.M02_SicilNo = kaynak.M02_SicilNo;
        hedef.M03_GorevUnvani = kaynak.M03_GorevUnvani;
        hedef.M04_GorevYeri = kaynak.M04_GorevYeri;
        hedef.CepTelefonu = kaynak.CepTelefonu;
        hedef.IsTelefonu = kaynak.IsTelefonu;
        hedef.EvAdresi = kaynak.EvAdresi;
        hedef.Telefon = kaynak.Telefon;
        hedef.M05_Yil = kaynak.M05_Yil; hedef.M05_Ay = kaynak.M05_Ay; hedef.M05_Gun = kaynak.M05_Gun;
        hedef.M06_Yil = kaynak.M06_Yil; hedef.M06_Ay = kaynak.M06_Ay; hedef.M06_Gun = kaynak.M06_Gun;
        hedef.M07_Yil = kaynak.M07_Yil; hedef.M07_Ay = kaynak.M07_Ay; hedef.M07_Gun = kaynak.M07_Gun;
        hedef.M08_MedeniHal = kaynak.M08_MedeniHal;
        hedef.M09_Var = kaynak.M09_Var; hedef.M09_Adet = kaynak.M09_Adet;
        hedef.M10_Var = kaynak.M10_Var; hedef.M10_Adet = kaynak.M10_Adet;
        hedef.M11_DisiplinCezasi = kaynak.M11_DisiplinCezasi;
        hedef.M12_Mahkumiyet = kaynak.M12_Mahkumiyet;
        hedef.M13_EsKapsamdaCalisiyor = kaynak.M13_EsKapsamdaCalisiyor;
        hedef.M14_CocukSayisi = kaynak.M14_CocukSayisi;
        hedef.M15_AileFerdiSayisi = kaynak.M15_AileFerdiSayisi;
        hedef.M16_Engelli = kaynak.M16_Engelli; hedef.M16_EngelOrani = kaynak.M16_EngelOrani;
        hedef.M17_Var = kaynak.M17_Var; hedef.M17_Sayi = kaynak.M17_Sayi;
        hedef.M18_Gazi = kaynak.M18_Gazi; hedef.M18_SehitYakini = kaynak.M18_SehitYakini;
        hedef.M19_Es = kaynak.M19_Es; hedef.M19_Cocuk = kaynak.M19_Cocuk;
        hedef.M19_Anne = kaynak.M19_Anne; hedef.M19_Baba = kaynak.M19_Baba; hedef.M19_Kardes = kaynak.M19_Kardes;
        hedef.M20_YillikGelir = kaynak.M20_YillikGelir;
        hedef.M20_EsikUstu = kaynak.M20_EsikUstu;
        hedef.M22_BodrumIster = kaynak.M22_BodrumIster;
        hedef.BeyanSahibi = kaynak.BeyanSahibi;
        hedef.TasdikEdenAmir = kaynak.TasdikEdenAmir;

        // Yenilemede tarihler boş kalmasın (puan hesabı için)
        var yil = yeniYil ?? hedef.DegerlendirmeYili;
        var esas = new DateOnly(yil, 1, 1);
        hedef.BeyannameTarihi = esas;
        hedef.HesabaEsasTarih = esas;
    }

    private AileFerdi CloneFert(AileFerdi f, string yeniBasvuruId) => new()
    {
        FertId = YeniId(IdOnEkleri.AileFerdi, _store.Depo.AileFertleri.Select(x => x.FertId)),
        BasvuruId = yeniBasvuruId,
        OncekiFertId = f.FertId,
        Yakinlik = f.Yakinlik,
        AdSoyad = f.AdSoyad,
        DogumYeri = f.DogumYeri,
        DogumTarihi = f.DogumTarihi,
        Cinsiyet = f.Cinsiyet,
        BirlikteOturacak = f.BirlikteOturacak,
        KanunenBakmaklaYukumlu = f.KanunenBakmaklaYukumlu,
        OgrenimDurumu = f.OgrenimDurumu,
        SosyalGuvenlikKaydi = f.SosyalGuvenlikKaydi,
        MedeniHal = f.MedeniHal,
        Malul = f.Malul,
        Engelli = f.Engelli,
        EngelOrani = f.EngelOrani,
        DogrulamaDurumu = DogrulamaDurumu.Dogrulanmadi,
    };

    private static string YeniId(string onek, IEnumerable<string> mevcut) =>
        IdUretici.Yeni(onek, IdUretici.SonrakiSira(mevcut, onek));
}
