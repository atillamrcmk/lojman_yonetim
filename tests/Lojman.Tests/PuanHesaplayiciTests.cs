using Lojman.Application.Scoring;
using Lojman.Application.Services;
using Lojman.Domain;
using Lojman.Domain.Models;
using Lojman.Domain.Scoring;

namespace Lojman.Tests;

/// <summary>
/// Puan motoru: eş, çocuk üst sınırı, eksik veri, engellilik,
/// Madde 9 ad çekme bayrağı, mülga bent (a).
/// </summary>
public sealed class PuanHesaplayiciTests
{
    private static DateOnly T(string ggAaYyyy)
    {
        var p = ggAaYyyy.Split('.');
        return new DateOnly(int.Parse(p[2]), int.Parse(p[1]), int.Parse(p[0]));
    }

    private static Dictionary<string, KontrolDurumu> TumKontroller()
    {
        var m = new Dictionary<string, KontrolDurumu>();
        foreach (var b in Constants.KontrolBolumleri)
            m[b] = KontrolDurumu.KontrolEdildi;
        return m;
    }

    private static Dictionary<string, string?> TumPolitikalar() => new()
    {
        [Constants.PolitikaSureHesap] = Constants.SureTakvimBitisHaric,
        [Constants.PolitikaOranlama] = Constants.OranlamaAy12Gun360,
        [Constants.PolitikaYuvarlama] = Constants.YuvarlamaIkiHane,
        [Constants.PolitikaCocukYasReferans] = Constants.CocukYasHesabaEsas,
        [Constants.PolitikaGelirKapsami] = Constants.GelirKapsamiCetvel4G,
        [Constants.PolitikaGelirKatsayiTarihi] = Constants.KatsayiTarihiBeyanname,
        [Constants.PolitikaSehitGaziSayimi] = Constants.SehitGaziKisiBasi,
    };

    private static BasvuruHesapGirdi TemelGirdi(
        Action<Basvuru>? basvuru = null,
        Action<BasvuruHesapGirdi>? ekstra = null)
    {
        var b = new Basvuru
        {
            BasvuruId = "BSV-000001",
            PersonelId = "PRS-000001",
            BeklemeSureciId = "BKS-000001",
            DegerlendirmeYili = 2023,
            BeyannameTarihi = T("01.01.2023"),
            HesabaEsasTarih = T("01.01.2023"),
            M08_MedeniHal = MedeniHal.Bekar,
            M09_Var = EvetHayir.Hayir,
            M10_Var = EvetHayir.Hayir,
            M14_CocukSayisi = 0,
            M15_AileFerdiSayisi = 0,
            M16_Engelli = EvetHayir.Hayir,
            M17_Var = EvetHayir.Hayir,
            M18_Gazi = EvetHayir.Hayir,
            M18_SehitYakini = EvetHayir.Hayir,
            M20_YillikGelir = 0m,
            M06_Yil = 0, M06_Ay = 0, M06_Gun = 0,
            M05_Yil = 8, M05_Ay = 0, M05_Gun = 0,
            M07_Yil = 3, M07_Ay = 0, M07_Gun = 0,
        };
        basvuru?.Invoke(b);

        var surec = new BeklemeSureci
        {
            BeklemeSureciId = "BKS-000001",
            PersonelId = "PRS-000001",
            IlkBasvuruTarihi = T("01.01.2020"),
            BeklemeBaslangicTarihi = T("01.01.2020"),
            BaslangicDogrulamaDurumu = DogrulamaDurumu.Dogrulandi,
            Durum = SurecDurumu.Aktif,
        };

        var girdi = new BasvuruHesapGirdi
        {
            Basvuru = b,
            BeklemeSureci = surec,
            HizmetDonemleri =
            [
                new HizmetDonemi
                {
                    DonemId = "HZM-000001",
                    PersonelId = "PRS-000001",
                    BaslangicTarihi = T("01.01.2015"),
                    BitisTarihi = null,
                    KapsamDurumu = KapsamDurumu.Kapsamda,
                    DogrulamaDurumu = DogrulamaDurumu.Dogrulandi,
                }
            ],
            Katsayilar =
            [
                new Katsayi
                {
                    KatsayiId = "KTS-000001",
                    GecerlilikBaslangic = T("01.01.2022"),
                    Deger = 1.0m,
                    Dayanak = "Test",
                }
            ],
            Politikalar = TumPolitikalar(),
            Kontroller = TumKontroller(),
        };
        ekstra?.Invoke(girdi);
        return girdi;
    }

    [Fact]
    public void Es_icin_alti_puan()
    {
        var bekar = PuanHesaplayici.Hesapla(TemelGirdi());
        Assert.Equal(0m, bekar.Kalem("d").Puan);

        var evli = PuanHesaplayici.Hesapla(TemelGirdi(b => b.M08_MedeniHal = MedeniHal.Evli));
        Assert.Equal(Constants.BentD_EsPuan, evli.Kalem("d").Puan);
        Assert.Equal(PuanKalemDurumu.Hesaplandi, evli.Kalem("d").Durum);
    }

    [Fact]
    public void Cocuk_puani_en_fazla_iki()
    {
        var fertler = new List<AileFerdi>();
        for (var i = 0; i < 3; i++)
        {
            fertler.Add(new AileFerdi
            {
                FertId = $"FRT-{i + 1:D6}",
                BasvuruId = "BSV-000001",
                Yakinlik = Yakinlik.Cocuk,
                AdSoyad = $"Cocuk{i}",
                DogumTarihi = T("01.01.2008"),
                OgrenimDurumu = OgrenimDurumu.Orta,
                Cinsiyet = Cinsiyet.Erkek,
                Malul = EvetHayir.Hayir,
                SosyalGuvenlikKaydi = EvetHayir.Hayir,
                MedeniHal = MedeniHal.Bekar,
            });
        }

        var temel = TemelGirdi(b => b.M14_CocukSayisi = 3);
        var girdi = new BasvuruHesapGirdi
        {
            Basvuru = temel.Basvuru,
            BeklemeSureci = temel.BeklemeSureci,
            HizmetDonemleri = temel.HizmetDonemleri,
            AileFertleri = fertler,
            Katsayilar = temel.Katsayilar,
            Politikalar = temel.Politikalar,
            Kontroller = temel.Kontroller,
        };
        var sonuc = PuanHesaplayici.Hesapla(girdi);
        Assert.Equal(Constants.BentE_CocukPuan * 2, sonuc.Kalem("e").Puan);
        Assert.Contains("Uygun çocuk 3", sonuc.Kalem("e").Girdi);
    }

    [Fact]
    public void Eksik_veri_sifir_sayilmaz()
    {
        var girdi = TemelGirdi(b =>
        {
            b.M08_MedeniHal = null;
            b.M09_Var = null;
            b.M14_CocukSayisi = null;
            b.M16_Engelli = null;
            b.M18_Gazi = null;
            b.M20_YillikGelir = null;
        });
        // Gelir kalemi yok + beyan null → g kontrol bekliyor
        girdi = new BasvuruHesapGirdi
        {
            Basvuru = girdi.Basvuru,
            BeklemeSureci = girdi.BeklemeSureci,
            HizmetDonemleri = girdi.HizmetDonemleri,
            Katsayilar = girdi.Katsayilar,
            Politikalar = girdi.Politikalar,
            Kontroller = girdi.Kontroller,
        };

        var s = PuanHesaplayici.Hesapla(girdi);
        // Medeni / konut boş → hâlâ bekler
        foreach (var bent in new[] { "d", "i" })
        {
            Assert.NotEqual(PuanKalemDurumu.Hesaplandi, s.Kalem(bent).Durum);
            Assert.Null(s.Kalem(bent).Puan);
        }
        // Engelli / gazi boş → Hayır kabul (0 puan)
        Assert.Equal(PuanKalemDurumu.Hesaplandi, s.Kalem("k").Durum);
        Assert.Equal(0m, s.Kalem("k").Puan);
        Assert.Equal(PuanKalemDurumu.Hesaplandi, s.Kalem("l").Durum);
        Assert.Equal(0m, s.Kalem("l").Puan);
        Assert.Equal(PuanKalemDurumu.KontrolBekliyor, s.Kalem("e").Durum);
        Assert.Equal(PuanKalemDurumu.Hesaplandi, s.Kalem("g").Durum);
        Assert.Equal(0m, s.Kalem("g").Puan);
        Assert.Null(s.Toplam);
    }

    [Fact]
    public void Beyan_suresi_ile_puan_donem_olmadan()
    {
        var temel = TemelGirdi(b =>
        {
            b.M05_Yil = 1; b.M05_Ay = 8; b.M05_Gun = 11;
            b.M07_Yil = 0; b.M07_Ay = 5; b.M07_Gun = 0;
            b.M08_MedeniHal = MedeniHal.Evli;
            b.M14_CocukSayisi = 1;
        });
        var girdi = new BasvuruHesapGirdi
        {
            Basvuru = temel.Basvuru,
            BeklemeSureci = new BeklemeSureci
            {
                BeklemeSureciId = "BKS-000001",
                PersonelId = "PRS-000001",
                Durum = SurecDurumu.Aktif,
            },
            HizmetDonemleri = Array.Empty<HizmetDonemi>(),
            Katsayilar = temel.Katsayilar,
            Politikalar = temel.Politikalar,
            Kontroller = temel.Kontroller,
        };

        var s = PuanHesaplayici.Hesapla(girdi);
        Assert.Equal(PuanKalemDurumu.Hesaplandi, s.Kalem("b").Durum);
        Assert.Equal(PuanKalemDurumu.Hesaplandi, s.Kalem("h").Durum);
        Assert.Equal(6m, s.Kalem("d").Puan);
        Assert.Equal(3m, s.Kalem("e").Puan); // beyan çocuk, kayıt yok
        // 5*(1+8/12+11/360) + 5/12 + 6 + 3 = 8.4861... + 0.4167 + 9 ≈ 17.90
        Assert.NotNull(s.Toplam);
        Assert.Equal(17.90m, s.Toplam);
    }

    [Fact]
    public void Engelli_personel_rapor_ile_kirk_puan()
    {
        var girdi = TemelGirdi(b =>
        {
            b.M16_Engelli = EvetHayir.Evet;
            b.M16_EngelOrani = 60;
        });
        var belgeler = new List<Belge>
        {
            new()
            {
                BelgeId = "BLG-000001",
                BasvuruId = "BSV-000001",
                BelgeTuru = BelgeTuru.EngelliRaporu,
                EngelOrani = 60,
                DogrulamaDurumu = DogrulamaDurumu.Dogrulandi,
            }
        };
        girdi = new BasvuruHesapGirdi
        {
            Basvuru = girdi.Basvuru,
            BeklemeSureci = girdi.BeklemeSureci,
            HizmetDonemleri = girdi.HizmetDonemleri,
            Belgeler = belgeler,
            Katsayilar = girdi.Katsayilar,
            Politikalar = girdi.Politikalar,
            Kontroller = girdi.Kontroller,
        };

        var dogrulanmamis = new BasvuruHesapGirdi
        {
            Basvuru = girdi.Basvuru,
            BeklemeSureci = girdi.BeklemeSureci,
            HizmetDonemleri = girdi.HizmetDonemleri,
            Belgeler =
            [
                new Belge
                {
                    BelgeId = "BLG-000002",
                    BasvuruId = "BSV-000001",
                    BelgeTuru = BelgeTuru.EngelliRaporu,
                    EngelOrani = 60,
                    DogrulamaDurumu = DogrulamaDurumu.Dogrulanmadi,
                }
            ],
            Katsayilar = girdi.Katsayilar,
            Politikalar = girdi.Politikalar,
            Kontroller = girdi.Kontroller,
        };

        var bekleyen = PuanHesaplayici.Hesapla(dogrulanmamis);
        Assert.Equal(PuanKalemDurumu.KontrolBekliyor, bekleyen.Kalem("k").Durum);
        Assert.Null(bekleyen.Kalem("k").Puan);

        var s = PuanHesaplayici.Hesapla(girdi);
        Assert.Equal(Constants.BentK_EngelliPuan, s.Kalem("k").Puan);
    }

    [Fact]
    public void Siralama_esit_puan_ve_hizmette_AdCekmeGerekli()
    {
        var store = new InMemoryDataStore();
        var app = new UygulamaServisi(store);
        app.Ac();

        foreach (var (kod, yontem) in new[]
                 {
                     (Constants.PolitikaSureHesap, Constants.SureTakvimBitisHaric),
                     (Constants.PolitikaOranlama, Constants.OranlamaAy12Gun360),
                     (Constants.PolitikaYuvarlama, Constants.YuvarlamaYok),
                     (Constants.PolitikaCocukYasReferans, Constants.CocukYasHesabaEsas),
                     (Constants.PolitikaGelirKapsami, Constants.GelirKapsamiCetvel4G),
                     (Constants.PolitikaGelirKatsayiTarihi, Constants.KatsayiTarihiBeyanname),
                 })
            app.Politikalar.Dogrula(kod, yontem, "Test dayanak");

        app.Basvurular.KatsayiEkle(T("01.01.2022"), null, 1.0m, "Test");

        void Hazirla(string sicil, string ad)
        {
            var p = app.Basvurular.PersonelEkle(sicil, ad);
            var (sid, bid) = app.Basvurular.IlkBasvuru(p.PersonelId, T("01.01.2020"), 2023, T("01.01.2023"));
            app.Basvurular.BeklemeBaslangiciniBelirle(sid.BeklemeSureciId, T("01.01.2020"), "Test", "Test");
            var h = app.Basvurular.HizmetDonemiEkle(p.PersonelId, "Kurum", T("01.01.2015"), null, KapsamDurumu.Kapsamda, "Test");
            app.Basvurular.DonemDogrula(h.DonemId);
            app.Basvurular.BasvuruGuncelle(bid.BasvuruId, b =>
            {
                b.M05_Yil = 5; b.M05_Ay = 0; b.M05_Gun = 0;
                b.M06_Yil = 0; b.M06_Ay = 0; b.M06_Gun = 0;
                b.M07_Yil = 3; b.M07_Ay = 0; b.M07_Gun = 0;
                b.M08_MedeniHal = MedeniHal.Bekar;
                b.M09_Var = EvetHayir.Hayir;
                b.M10_Var = EvetHayir.Hayir;
                b.M14_CocukSayisi = 0;
                b.M15_AileFerdiSayisi = 0;
                b.M16_Engelli = EvetHayir.Hayir;
                b.M17_Var = EvetHayir.Hayir;
                b.M18_Gazi = EvetHayir.Hayir;
                b.M18_SehitYakini = EvetHayir.Hayir;
                b.M20_YillikGelir = 0m;
                b.HesabaEsasTarih = T("01.01.2023");
            });
            app.Basvurular.TumKontrolleriIsaretle(bid.BasvuruId);
            app.Basvurular.Hesapla(bid.BasvuruId);
            app.Basvurular.Onayla(bid.BasvuruId, "Test");
        }

        Hazirla("100", "Ali Veli");
        Hazirla("200", "Ayse Fatma");

        var (cetvel, _) = app.Siralama.YilCetveli(2023);
        Assert.Equal(2, cetvel.Count);
        Assert.Equal(cetvel[0].ToplamPuan, cetvel[1].ToplamPuan);
        Assert.True(cetvel[0].AdCekmeGerekli);
        Assert.True(cetvel[1].AdCekmeGerekli);
        Assert.Contains("ad çekme", cetvel[0].Not!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Mulga_bent_a_kalem_uretmez()
    {
        var s = PuanHesaplayici.Hesapla(TemelGirdi());
        Assert.DoesNotContain(s.Kalemler, k => k.Bent == "a");
        Assert.Equal(Constants.CetvelBentleri, s.Kalemler.Select(k => k.Bent).ToArray());
    }

    [Fact]
    public void Hesaba_esas_tarih_zorunlu()
    {
        var girdi = TemelGirdi(b => b.HesabaEsasTarih = null);
        Assert.Throws<HesapHatasi>(() => PuanHesaplayici.Hesapla(girdi));
    }

    [Fact]
    public void Yuvarlama_yoksa_toplam_kesinlesmez()
    {
        var girdi = TemelGirdi();
        var pols = TumPolitikalar();
        pols[Constants.PolitikaYuvarlama] = null;
        girdi = new BasvuruHesapGirdi
        {
            Basvuru = girdi.Basvuru,
            BeklemeSureci = girdi.BeklemeSureci,
            HizmetDonemleri = girdi.HizmetDonemleri,
            Katsayilar = girdi.Katsayilar,
            Politikalar = pols,
            Kontroller = girdi.Kontroller,
        };
        var s = PuanHesaplayici.Hesapla(girdi);
        Assert.True(s.Kalemler.All(k => k.Durum == PuanKalemDurumu.Hesaplandi));
        // YUVARLAMA yoksa önerilen IKI_HANE ile toplam üretilir; durum kesin değil
        Assert.NotNull(s.Toplam);
        Assert.Equal(HesaplamaDurumu.KesinDegil, s.Durum);
        Assert.Contains(s.Uyarilar, u => u.Contains(Constants.PolitikaYuvarlama));
    }
}
