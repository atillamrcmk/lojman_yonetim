using Lojman.Application.Services;
using Lojman.Domain;
using Lojman.Domain.Models;
using Lojman.Infrastructure.Excel;

static DateOnly D(string s)
{
    var p = s.Split('.');
    return new DateOnly(int.Parse(p[2]), int.Parse(p[1]), int.Parse(p[0]));
}

var dataDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data"));
if (!Directory.Exists(dataDir))
    dataDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "data"));
var yol = Path.Combine(dataDir, ExcelSchema.DosyaAdi);
Console.WriteLine($"Veri: {yol}");

using var store = new ExcelDataStore(yol);
var app = new UygulamaServisi(store);
app.Ac();

var yil = 2026;
var hesabaEsas = D("01.11.2026");
var beyan = D("15.10.2026");

if (!app.Store.Depo.Katsayilar.Any())
    app.Basvurular.KatsayiEkle(D("01.01.2024"), null, 1.0m, "Örnek katsayı");

app.Politikalar.OnerilenleriDogrula("Örnek seed", "Sistem");

// --- Bölge / blok / daire ---
var bolge = app.Store.Depo.Bolgeler.FirstOrDefault(b => b.Ad.Contains("Aziziye", StringComparison.OrdinalIgnoreCase))
    ?? app.Lojman.BolgeEkle("Aziziye Kampüsü", "Erzurum", "Aziziye");

var blokA = app.Store.Depo.Bloklar.FirstOrDefault(b => b.BolgeId == bolge.BolgeId && b.Ad == "A Blok")
    ?? app.Lojman.BlokEkle(bolge.BolgeId, "A Blok", 4);
var blokB = app.Store.Depo.Bloklar.FirstOrDefault(b => b.BolgeId == bolge.BolgeId && b.Ad == "B Blok")
    ?? app.Lojman.BlokEkle(bolge.BolgeId, "B Blok", 3);

void DaireGuncelleVeyaEkle(string blokId, string kapi, int kat, string oda, decimal alan, KonutTuru tur)
{
    var d = app.Store.Depo.Daireler.FirstOrDefault(x => x.BlokId == blokId && x.KapiNo == kapi);
    if (d is null)
        app.Lojman.DaireEkle(blokId, kapi, tur, oda, alan, kat);
    else
        app.Lojman.DaireGuncelle(d.DaireId, kapi, tur, oda, alan, kat);
}

for (var i = 1; i <= 8; i++)
    DaireGuncelleVeyaEkle(blokA.BlokId, i.ToString(), (i - 1) / 2, i % 2 == 0 ? "3+1" : "2+1", 95 + i * 3, KonutTuru.SiraTahsisli);
for (var i = 1; i <= 4; i++)
    DaireGuncelleVeyaEkle(blokB.BlokId, i.ToString(), i - 1, "3+1", 110, KonutTuru.SiraTahsisli);

// --- Örnek personel + başvuru ---
var ornekler = new[]
{
    new
    {
        Sicil = "318628", Ad = "Atilla Mercimek", Unvan = "İnfaz ve Koruma Memuru", Yer = "Aziziye Açık CİK",
        Ilk = D("12.03.2021"), Evli = true, Cocuk = 2, HizmetYil = 11, OncekiLojmanYil = 0,
        Gelir = 185000m, Engelli = false, Gazi = false, Not = "Standart evli + 2 çocuk"
    },
    new
    {
        Sicil = "421105", Ad = "Ayşe Yılmaz", Unvan = "Memur", Yer = "Aziziye Açık CİK",
        Ilk = D("05.06.2019"), Evli = true, Cocuk = 1, HizmetYil = 14, OncekiLojmanYil = 2,
        Gelir = 210000m, Engelli = false, Gazi = false, Not = "Önceki lojman kullanımı var"
    },
    new
    {
        Sicil = "509877", Ad = "Mehmet Kaya", Unvan = "İdare Memuru", Yer = "Aziziye Açık CİK",
        Ilk = D("20.01.2017"), Evli = false, Cocuk = 0, HizmetYil = 18, OncekiLojmanYil = 0,
        Gelir = 240000m, Engelli = false, Gazi = false, Not = "Bekâr, uzun hizmet"
    },
    new
    {
        Sicil = "612340", Ad = "Zeynep Demir", Unvan = "Psikolog", Yer = "Aziziye Açık CİK",
        Ilk = D("01.09.2022"), Evli = true, Cocuk = 0, HizmetYil = 7, OncekiLojmanYil = 0,
        Gelir = 320000m, Engelli = true, Gazi = false, Not = "Engelli personel (raporlu)"
    },
    new
    {
        Sicil = "733221", Ad = "Ali Çelik", Unvan = "Şef", Yer = "Aziziye Açık CİK",
        Ilk = D("15.11.2018"), Evli = true, Cocuk = 3, HizmetYil = 16, OncekiLojmanYil = 0,
        Gelir = 275000m, Engelli = false, Gazi = true, Not = "Gazi (üst puan)"
    },
};

var eklenen = 0;
foreach (var o in ornekler)
{
    var p = app.Store.Depo.Personeller.FirstOrDefault(x => x.SicilNo == o.Sicil)
            ?? app.Basvurular.PersonelEkle(o.Sicil, o.Ad);

    var mevcut = app.Store.Depo.Basvurular.FirstOrDefault(b =>
        b.PersonelId == p.PersonelId && b.DegerlendirmeYili == yil && b.Durum != BasvuruDurumu.Iptal);

    Basvuru b;
    if (mevcut is null)
    {
        var aktifSurec = app.Store.Depo.BeklemeSurecleri.FirstOrDefault(s =>
            s.PersonelId == p.PersonelId && s.Durum == SurecDurumu.Aktif);
        if (aktifSurec is null)
        {
            (_, b) = app.Basvurular.IlkBasvuru(p.PersonelId, o.Ilk, yil, beyan);
        }
        else
        {
            var onceki = app.Store.Depo.Basvurular
                .Where(x => x.BeklemeSureciId == aktifSurec.BeklemeSureciId)
                .OrderByDescending(x => x.DegerlendirmeYili)
                .FirstOrDefault();
            if (onceki is null)
            {
                Console.WriteLine($"Atlandı (süreç var, başvuru yok): {o.Ad}");
                continue;
            }
            b = app.Basvurular.Yenile(onceki.BasvuruId, yil);
        }
        eklenen++;
    }
    else b = mevcut;

    if (!app.Store.Depo.HizmetDonemleri.Any(h => h.PersonelId == p.PersonelId))
    {
        var bas = hesabaEsas.AddYears(-o.HizmetYil);
        var donem = app.Basvurular.HizmetDonemiEkle(p.PersonelId, "CTE / Aziziye Açık CİK", bas, null,
            KapsamDurumu.Kapsamda, "Örnek seed");
        app.Basvurular.DonemDogrula(donem.DonemId);
    }

    if (o.OncekiLojmanYil > 0 && !app.Store.Depo.OncekiLojmanKullanimlari.Any(x => x.PersonelId == p.PersonelId))
    {
        app.Store.Depo.OncekiLojmanKullanimlari.Add(new OncekiLojmanKullanimi
        {
            KullanimId = IdUretici.Yeni(IdOnEkleri.LojmanKullanim,
                IdUretici.SonrakiSira(app.Store.Depo.OncekiLojmanKullanimlari.Select(x => x.KullanimId), IdOnEkleri.LojmanKullanim)),
            PersonelId = p.PersonelId,
            GirisTarihi = D("01.01.2016"),
            CikisTarihi = D("01.01.2016").AddYears(o.OncekiLojmanYil),
            KapsamDurumu = KapsamDurumu.Kapsamda,
            DogrulamaDurumu = DogrulamaDurumu.Dogrulandi,
            KayitZamani = DateTime.Now,
        });
    }

    if (b.Durum is BasvuruDurumu.Onaylandi or BasvuruDurumu.Iptal)
        b.Durum = BasvuruDurumu.Taslak;

    app.Basvurular.BasvuruGuncelle(b.BasvuruId, x =>
    {
        x.M01_AdSoyad = o.Ad;
        x.M02_SicilNo = o.Sicil;
        x.M03_GorevUnvani = o.Unvan;
        x.M04_GorevYeri = o.Yer;
        x.CepTelefonu = "0532" + o.Sicil.PadLeft(7, '0');
        x.BeyannameTarihi = beyan;
        x.HesabaEsasTarih = hesabaEsas;
        x.M05_Yil = o.HizmetYil; x.M05_Ay = 0; x.M05_Gun = 0;
        x.M06_Yil = o.OncekiLojmanYil; x.M06_Ay = 0; x.M06_Gun = 0;
        x.M08_MedeniHal = o.Evli ? MedeniHal.Evli : MedeniHal.Bekar;
        x.M09_Var = EvetHayir.Hayir; x.M09_Adet = 0;
        x.M10_Var = EvetHayir.Hayir; x.M10_Adet = 0;
        x.M11_DisiplinCezasi = EvetHayir.Hayir;
        x.M12_Mahkumiyet = EvetHayir.Hayir;
        x.M13_EsKapsamdaCalisiyor = EvetHayir.Hayir;
        x.M14_CocukSayisi = o.Cocuk;
        x.M15_AileFerdiSayisi = 0;
        x.M16_Engelli = o.Engelli ? EvetHayir.Evet : EvetHayir.Hayir;
        x.M16_EngelOrani = o.Engelli ? 40 : null;
        x.M17_Var = EvetHayir.Hayir; x.M17_Sayi = 0;
        x.M18_Gazi = o.Gazi ? EvetHayir.Evet : EvetHayir.Hayir;
        x.M18_SehitYakini = EvetHayir.Hayir;
        x.M19_Es = EvetHayir.Hayir; x.M19_Cocuk = EvetHayir.Hayir;
        x.M19_Anne = EvetHayir.Hayir; x.M19_Baba = EvetHayir.Hayir; x.M19_Kardes = EvetHayir.Hayir;
        x.M20_YillikGelir = o.Gelir;
        x.M22_BodrumIster = EvetHayir.Hayir;
        x.BeyanSahibi = o.Ad;
        x.TasdikEdenAmir = "Kurum Amiri";
    }, "Örnek seed", "Deneme verisi");

    if (!app.Store.Depo.AileFertleri.Any(f => f.BasvuruId == b.BasvuruId))
    {
        if (o.Evli)
            app.Basvurular.FertEkle(b.BasvuruId, new AileFerdi { Yakinlik = Yakinlik.Es, AdSoyad = "Eş " + o.Ad.Split(' ')[0] });
        for (var c = 1; c <= o.Cocuk; c++)
            app.Basvurular.FertEkle(b.BasvuruId, new AileFerdi
            {
                Yakinlik = Yakinlik.Cocuk,
                AdSoyad = $"Çocuk {c}",
                DogumTarihi = hesabaEsas.AddYears(-(5 + c * 3)),
            });
    }

    app.Basvurular.TumKontrolleriIsaretle(b.BasvuruId);
    try
    {
        var (h, _) = app.Basvurular.Hesapla(b.BasvuruId, "Örnek seed");
        Console.WriteLine($"{o.Sicil} {o.Ad}: {h.ToplamPuan:0.00} puan — {o.Not}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"{o.Sicil} {o.Ad}: hesap hatası — {ex.Message}");
    }
}

// Bir daireyi örnek yerleşimle doldur (Atilla)
var atilla = app.Store.Depo.Personeller.FirstOrDefault(p => p.SicilNo == "318628");
var bosDaire = app.Store.Depo.Daireler.FirstOrDefault(d => d.BlokId == blokA.BlokId && d.KapiNo == "1");
if (atilla is not null && bosDaire is not null && bosDaire.Durum == DaireDurumu.Bos)
{
    try
    {
        var t = app.Lojman.TahsisEt(bosDaire.DaireId, atilla.PersonelId, hesabaEsas);
        app.Lojman.GirisKaydet(t.TahsisId, hesabaEsas);
        Console.WriteLine("Yerleşim: Atilla Mercimek → A Blok Kapı 1");
    }
    catch (Exception ex)
    {
        Console.WriteLine("Yerleşim atlandı: " + ex.Message);
    }
}

app.Kaydet();
Console.WriteLine($"Tamam. Yeni/güncellenen başvuru: {eklenen}+ | Toplam başvuru {yil}: {app.Store.Depo.Basvurular.Count(b => b.DegerlendirmeYili == yil)}");
Console.WriteLine($"Daire: {app.Store.Depo.Daireler.Count} | Personel: {app.Store.Depo.Personeller.Count}");
