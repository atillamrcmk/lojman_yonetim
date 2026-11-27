using Lojman.Application.Services;
using Lojman.Domain;
using Lojman.Domain.Models;
using Lojman.Infrastructure.Excel;

static DateOnly D(string s)
{
    var p = s.Split('.');
    return new DateOnly(int.Parse(p[2]), int.Parse(p[1]), int.Parse(p[0]));
}

var masa = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
    "LojmanYonetimi", "data", ExcelSchema.DosyaAdi);

Console.WriteLine("Veri: " + masa);
using var store = new ExcelDataStore(masa);
var app = new UygulamaServisi(store);
app.Ac();

if (!app.Store.Depo.Katsayilar.Any(k => k.GecerlilikBaslangic <= D("01.04.2025")))
    app.Basvurular.KatsayiEkle(D("01.01.2024"), null, 1.0m, "Hasan test katsayısı");
app.Politikalar.OnerilenleriDogrula("Hasan senaryo test", "Sistem");

const string sicil = "445812";
var p = app.Store.Depo.Personeller.FirstOrDefault(x => x.SicilNo == sicil)
        ?? app.Basvurular.PersonelEkle(sicil, "Hasan Öztürk");

var b = app.Store.Depo.Basvurular.FirstOrDefault(x =>
    x.PersonelId == p.PersonelId && x.DegerlendirmeYili == 2025 && x.Durum != BasvuruDurumu.Iptal);

if (b is null)
{
    if (app.Store.Depo.BeklemeSurecleri.Any(s => s.PersonelId == p.PersonelId && s.Durum == SurecDurumu.Aktif))
    {
        var onceki = app.Store.Depo.Basvurular.Where(x => x.PersonelId == p.PersonelId).OrderByDescending(x => x.DegerlendirmeYili).FirstOrDefault();
        if (onceki is null) { Console.WriteLine("HATA: surec var basvuru yok"); return 2; }
        b = app.Basvurular.Yenile(onceki.BasvuruId, 2025);
    }
    else
        (_, b) = app.Basvurular.IlkBasvuru(p.PersonelId, D("15.03.2025"), 2025, D("20.03.2025"));
}

if (b.Durum is BasvuruDurumu.Onaylandi or BasvuruDurumu.Iptal)
    b.Durum = BasvuruDurumu.Taslak;

app.Basvurular.BasvuruGuncelle(b.BasvuruId, x =>
{
    x.M01_AdSoyad = "Hasan Öztürk";
    x.M02_SicilNo = sicil;
    x.M03_GorevUnvani = "İnfaz ve Koruma Memuru";
    x.M04_GorevYeri = "Aziziye Açık CİK";
    x.BeyannameTarihi = D("20.03.2025");
    x.HesabaEsasTarih = D("01.04.2025");
    x.M05_Yil = 10; x.M05_Ay = 0; x.M05_Gun = 0;
    x.M06_Yil = 0; x.M06_Ay = 0; x.M06_Gun = 0;
    x.M08_MedeniHal = MedeniHal.Evli;
    x.M09_Var = EvetHayir.Hayir; x.M09_Adet = 0;
    x.M10_Var = EvetHayir.Hayir; x.M10_Adet = 0;
    x.M11_DisiplinCezasi = EvetHayir.Hayir;
    x.M12_Mahkumiyet = EvetHayir.Hayir;
    x.M13_EsKapsamdaCalisiyor = EvetHayir.Hayir;
    x.M14_CocukSayisi = 2;
    x.M15_AileFerdiSayisi = 0;
    x.M16_Engelli = EvetHayir.Hayir;
    x.M17_Var = EvetHayir.Hayir; x.M17_Sayi = 0;
    x.M18_Gazi = EvetHayir.Hayir; x.M18_SehitYakini = EvetHayir.Hayir;
    x.M19_Es = EvetHayir.Hayir; x.M19_Cocuk = EvetHayir.Hayir;
    x.M19_Anne = EvetHayir.Hayir; x.M19_Baba = EvetHayir.Hayir; x.M19_Kardes = EvetHayir.Hayir;
    x.M20_YillikGelir = 195000m;
    x.M22_BodrumIster = EvetHayir.Hayir;
}, "Hasan senaryo", "Elle deneme");

app.Basvurular.TumKontrolleriIsaretle(b.BasvuruId);
var (h, _) = app.Basvurular.Hesapla(b.BasvuruId, "Hasan test");
var (cetvel, _) = app.Siralama.YilCetveli(2025);
var satir = cetvel.FirstOrDefault(s => s.BasvuruId == b.BasvuruId);
Console.WriteLine($"Puan={h.ToplamPuan:0.00} durum={b.Durum}");
Console.WriteLine(satir is null
    ? "Siralama 2025: HASAN YOK"
    : $"Siralama 2025: sira={satir.Sira} puan={satir.ToplamPuan:0.00}");
return satir is not null && h.ToplamPuan is not null ? 0 : 3;
