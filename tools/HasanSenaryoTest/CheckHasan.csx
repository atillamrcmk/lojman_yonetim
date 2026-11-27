using Lojman.Application.Services;
using Lojman.Domain;
using Lojman.Infrastructure.Excel;

var yol = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "LojmanYonetimi", "data", ExcelSchema.DosyaAdi);
using var store = new ExcelDataStore(yol);
var app = new UygulamaServisi(store);
app.Ac();
foreach (var b in app.Store.Depo.Basvurular.Where(x => x.DegerlendirmeYili == 2025 || (x.M01_AdSoyad ?? "").Contains("Hasan", StringComparison.OrdinalIgnoreCase) || x.M02_SicilNo == "445812"))
{
    var h = app.Basvurular.SonHesaplama(b.BasvuruId);
    Console.WriteLine($"{b.BasvuruId} {b.M02_SicilNo} {b.M01_AdSoyad} yil={b.DegerlendirmeYili} durum={b.Durum} puan={h?.ToplamPuan} hesapDurum={h?.Durum}");
}
Console.WriteLine("--- sira 2025 ---");
try {
  var cetvel = app.Siralama.CetvelOlustur(2025);
  Console.WriteLine($"cetvel satir={cetvel.Satirlar?.Count ?? -1}");
} catch (Exception ex) { Console.WriteLine("CetvelOlustur: " + ex.Message); }
