using Lojman.Application.Scoring;
using Lojman.Domain;
using Lojman.Domain.Models;
using Lojman.Domain.Scoring;

var T = (string s) => { var p = s.Split('.'); return new DateOnly(int.Parse(p[2]), int.Parse(p[1]), int.Parse(p[0])); };

var kontroller = new Dictionary<string, KontrolDurumu>();
foreach (var b in Constants.KontrolBolumleri) kontroller[b] = KontrolDurumu.KontrolEdildi;

var politikalar = new Dictionary<string, string?>
{
    [Constants.PolitikaSureHesap] = Constants.SureTakvimBitisHaric,
    [Constants.PolitikaOranlama] = Constants.OranlamaAy12Gun360,
    [Constants.PolitikaYuvarlama] = Constants.YuvarlamaIkiHane,
    [Constants.PolitikaCocukYasReferans] = Constants.CocukYasHesabaEsas,
    [Constants.PolitikaGelirKapsami] = Constants.GelirKapsamiCetvel4G,
    [Constants.PolitikaGelirKatsayiTarihi] = Constants.KatsayiTarihiHesabaEsas,
    [Constants.PolitikaSehitGaziSayimi] = Constants.SehitGaziKisiBasi,
};

var bsv = new Basvuru
{
    BasvuruId = "BSV-TEST",
    PersonelId = "PRS-TEST",
    BeklemeSureciId = "BKS-TEST",
    DegerlendirmeYili = 2025,
    BeyannameTarihi = T("20.03.2025"),
    HesabaEsasTarih = T("01.04.2025"),
    M08_MedeniHal = MedeniHal.Evli,
    M09_Var = EvetHayir.Hayir, M09_Adet = 0,
    M10_Var = EvetHayir.Hayir, M10_Adet = 0,
    M14_CocukSayisi = 2,
    M15_AileFerdiSayisi = 0,
    M16_Engelli = EvetHayir.Hayir,
    M17_Var = EvetHayir.Hayir, M17_Sayi = 0,
    M18_Gazi = EvetHayir.Hayir, M18_SehitYakini = EvetHayir.Hayir,
    M19_Es = EvetHayir.Hayir, M19_Cocuk = EvetHayir.Hayir,
    M19_Anne = EvetHayir.Hayir, M19_Baba = EvetHayir.Hayir, M19_Kardes = EvetHayir.Hayir,
    M20_YillikGelir = 195000m,
    M05_Yil = 10, M05_Ay = 0, M05_Gun = 0,
    M06_Yil = 0, M06_Ay = 0, M06_Gun = 0,
};

var surec = new BeklemeSureci
{
    BeklemeSureciId = "BKS-TEST",
    PersonelId = "PRS-TEST",
    IlkBasvuruTarihi = T("15.03.2025"),
    BeklemeBaslangicTarihi = T("15.03.2025"),
    BaslangicDogrulamaDurumu = DogrulamaDurumu.Dogrulandi,
    Durum = SurecDurumu.Aktif,
};

var girdi = new BasvuruHesapGirdi
{
    Basvuru = bsv,
    BeklemeSureci = surec,
    Katsayilar = new[]
    {
        new Katsayi { KatsayiId = "K1", GecerlilikBaslangic = T("01.01.2024"), Deger = 1.0m, Dayanak = "ornek" }
    },
    Politikalar = politikalar,
    Kontroller = kontroller,
};

var sonuc = PuanHesaplayici.Hesapla(girdi);
Console.WriteLine("TOPLAM=" + (sonuc.Toplam?.ToString("0.00") ?? "null") + " Durum=" + sonuc.Durum);
foreach (var k in sonuc.Kalemler.OrderBy(x => x.Bent))
    Console.WriteLine($"{k.Bent}: {k.Puan?.ToString("0.####") ?? "-"} [{k.Durum}] {k.Girdi}");
foreach (var u in sonuc.Uyarilar) Console.WriteLine("UYARI: " + u);

// katsayi yok
var girdi2 = new BasvuruHesapGirdi
{
    Basvuru = bsv,
    BeklemeSureci = surec,
    Politikalar = politikalar,
    Kontroller = kontroller,
};
var s2 = PuanHesaplayici.Hesapla(girdi2);
Console.WriteLine("--- katsayi yok ---");
Console.WriteLine("TOPLAM=" + (s2.Toplam?.ToString("0.00") ?? "null"));
Console.WriteLine("g=" + (s2.Kalem("g").Puan?.ToString() ?? "-") + " " + string.Join(";", s2.Uyarilar.Where(x => x.Contains("katsay") || x.Contains("Madde 20") || x.Contains("g)"))));
