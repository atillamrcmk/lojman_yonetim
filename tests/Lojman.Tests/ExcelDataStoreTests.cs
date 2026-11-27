using System.Globalization;
using ClosedXML.Excel;
using Lojman.Domain;
using Lojman.Domain.Models;
using Lojman.Infrastructure.Excel;

namespace Lojman.Tests;

public sealed class ExcelDataStoreTests : IDisposable
{
    private readonly string _dir;
    private readonly string _path;
    private readonly CultureInfo _tr = CultureInfo.GetCultureInfo("tr-TR");

    public ExcelDataStoreTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "LojmanTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _path = Path.Combine(_dir, "LojmanVerileri.xlsx");
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_dir))
                Directory.Delete(_dir, recursive: true);
        }
        catch { /* ignore */ }
    }

    [Fact]
    public void RoundTrip_TurkishChars_Decimals_Dates_Guid_SicilLeadingZeros()
    {
        var guidId = Guid.NewGuid();
        using (var store = new ExcelDataStore(_path))
        {
            store.Yukle();
            Assert.NotEmpty(store.Depo.Politikalar);
            Assert.NotEmpty(store.Depo.AcikKonular);

            store.Depo.Personeller.Add(new Personel
            {
                PersonelId = guidId.ToString("D"),
                SicilNo = "001234",
                AdSoyad = "Şğüöçı İĞÜÖÇ",
                Durum = PersonelDurumu.Aktif,
                KayitZamani = new DateTime(2024, 3, 15, 14, 30, 0),
                Notlar = "Çalışan özet",
            });

            store.Depo.Basvurular.Add(new Basvuru
            {
                BasvuruId = "BSV-000001",
                PersonelId = guidId.ToString("D"),
                BeklemeSureciId = "BKS-000001",
                DegerlendirmeYili = 2026,
                BeyannameTarihi = new DateOnly(2026, 1, 15),
                HesabaEsasTarih = new DateOnly(2025, 12, 31),
                M01_AdSoyad = "Şğüöçı İĞÜÖÇ",
                M02_SicilNo = "001234",
                M20_YillikGelir = 1234.56m,
                M05_Yil = null, // eksik ≠ 0
                M09_Adet = null,
                KayitZamani = DateTime.Now,
            });

            store.Depo.Katsayilar.Add(new Katsayi
            {
                KatsayiId = "KTS-000001",
                GecerlilikBaslangic = new DateOnly(2024, 1, 1),
                Deger = 0, // zero is explicit
                Dayanak = "Test",
                KayitZamani = DateTime.Now,
            });

            // Explicit decimal with Turkish formatting expectation
            store.Depo.GelirKalemleri.Add(new GelirKalemi
            {
                GelirId = "GLR-000001",
                BasvuruId = "BSV-000001",
                YillikTutar = 98765.43m,
                AylikNet = 12.5m,
            });

            store.Kaydet();
        }

        // Verify raw cell types: sicil and id as text
        using (var wb = new XLWorkbook(_path))
        {
            var ws = wb.Worksheet(ExcelSchema.Personeller);
            Assert.Equal(XLDataType.Text, ws.Cell(2, 1).DataType); // PersonelId
            Assert.Equal(guidId.ToString("D"), ws.Cell(2, 1).GetString());
            Assert.Equal(XLDataType.Text, ws.Cell(2, 2).DataType); // SicilNo
            Assert.Equal("001234", ws.Cell(2, 2).GetString());
            Assert.Contains("Şğüöçı", ws.Cell(2, 3).GetString());

            var basvuruWs = wb.Worksheet(ExcelSchema.Basvurular);
            // Find M20_YillikGelir column
            var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var last = basvuruWs.LastColumnUsed()!.ColumnNumber();
            for (var c = 1; c <= last; c++)
                headers[basvuruWs.Cell(1, c).GetString()] = c;
            var gelirCell = basvuruWs.Cell(2, headers["M20_YillikGelir"]);
            Assert.Equal(1234.56m.ToString(_tr), gelirCell.GetString());
            Assert.Contains(",", gelirCell.GetString()); // Türkçe ondalık
            var m05 = basvuruWs.Cell(2, headers["M05_Yil"]);
            Assert.True(m05.IsEmpty() || m05.Value.IsBlank);
        }

        using (var store2 = new ExcelDataStore(_path))
        {
            store2.Yukle();
            var p = Assert.Single(store2.Depo.Personeller);
            Assert.Equal(guidId.ToString("D"), p.PersonelId);
            Assert.Equal("001234", p.SicilNo);
            Assert.Equal("Şğüöçı İĞÜÖÇ", p.AdSoyad);
            Assert.Equal(new DateTime(2024, 3, 15, 14, 30, 0), p.KayitZamani);

            var b = Assert.Single(store2.Depo.Basvurular);
            Assert.Equal("001234", b.M02_SicilNo);
            Assert.Equal(1234.56m, b.M20_YillikGelir);
            Assert.Null(b.M05_Yil);
            Assert.Null(b.M09_Adet);
            Assert.Equal(new DateOnly(2026, 1, 15), b.BeyannameTarihi);
            Assert.Equal(new DateOnly(2025, 12, 31), b.HesabaEsasTarih);

            var g = Assert.Single(store2.Depo.GelirKalemleri);
            Assert.Equal(98765.43m, g.YillikTutar);
            Assert.Equal(12.5m, g.AylikNet);

            Assert.Contains(store2.Depo.Politikalar, x => x.PolitikaKodu == Constants.PolitikaOranlama);
            Assert.Contains(store2.Depo.AcikKonular, x => x.KonuKodu == "AK-01");
        }
    }

    [Fact]
    public void Kaydet_RefusesSilentOverwrite_WhenFileChangedExternally()
    {
        using var store = new ExcelDataStore(_path);
        store.Yukle();
        store.Depo.Personeller.Add(new Personel
        {
            PersonelId = "PRS-000001",
            SicilNo = "99",
            AdSoyad = "A",
            KayitZamani = DateTime.Now,
        });
        store.Kaydet();

        // Proper external change: rewrite file
        var extCopy = Path.Combine(_dir, "external.xlsx");
        File.Copy(_path, extCopy, overwrite: true);
        using (var wb = new XLWorkbook(extCopy))
        {
            wb.Worksheet(ExcelSchema.Personeller).Cell(2, 3).Value = "Disaridan";
            wb.SaveAs(_path);
        }

        store.Depo.Personeller[0].AdSoyad = "Uygulama";
        var ex = Assert.Throws<InvalidOperationException>(() => store.Kaydet());
        Assert.Contains("dışarıdan", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ListeAktarici_ParsesDurationAndDecimal()
    {
        Assert.Equal(new Domain.Scoring.Sure(1, 8, 1), ListeAktarici.SureParse("1 YIL 8 AY 1 GÜN"));
        Assert.Equal(new Domain.Scoring.Sure(0, 5, 0), ListeAktarici.SureParse("5 AY"));
        Assert.Equal(new Domain.Scoring.Sure(0, 0, 0), ListeAktarici.SureParse("YOK"));
        Assert.Equal(12.5m, ListeAktarici.OndalikParse("12,5"));
        Assert.Equal(1234.56m, ListeAktarici.OndalikParse("1.234,56"));
    }

    [Fact]
    public void EmptyWorkbook_SeedsHeadersAndDefaultRows()
    {
        using var store = new ExcelDataStore(_path);
        store.Yukle();
        Assert.True(File.Exists(_path));

        using var wb = new XLWorkbook(_path);
        foreach (var name in ExcelSchema.TumSayfalar)
            Assert.True(wb.Worksheets.Contains(name), "Missing sheet: " + name);

        var politikalar = wb.Worksheet(ExcelSchema.Politikalar);
        Assert.True(politikalar.LastRowUsed()!.RowNumber() > 1);
        var acik = wb.Worksheet(ExcelSchema.AcikKonular);
        Assert.True(acik.LastRowUsed()!.RowNumber() > 1);
    }
}
