using ClosedXML.Excel;
using Lojman.Application.Abstractions;
using Lojman.Domain;
using Lojman.Domain.Models;
using Lojman.Domain.Scoring;
using Lojman.Infrastructure.Excel;

namespace Lojman.Infrastructure.Reports;

public sealed class RaporServisi : IReportService
{
    private readonly BeyannameYazici _beyanname;
    private readonly IDataStore? _store;

    public RaporServisi(BeyannameYazici? beyanname = null, IDataStore? store = null)
    {
        _beyanname = beyanname ?? new BeyannameYazici();
        _store = store;
    }

    public string BeyannameYaz(Basvuru basvuru, string hedefDosya)
    {
        IEnumerable<AileFerdi>? aile = _store?.Depo.AileFertleri;
        IEnumerable<Tercih>? tercihler = _store?.Depo.Tercihler;
        return _beyanname.Yaz(basvuru, hedefDosya, aile, tercihler);
    }

    public string PuanDokumuYaz(PuanSonucu sonuc, string hedefDosya)
    {
        EnsureDir(hedefDosya);
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("PuanDokumu");
        ws.Cell(1, 1).Value = "Puan Dökümü";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(2, 1).Value = "BaşvuruId";
        ws.Cell(2, 2).Value = sonuc.BasvuruId;
        ws.Cell(2, 2).Style.NumberFormat.Format = "@";
        ws.Cell(3, 1).Value = "Hesaba Esas Tarih";
        ws.Cell(3, 2).Value = sonuc.HesabaEsasTarih.ToString("dd.MM.yyyy", ExcelValueCodec.Tr);
        ws.Cell(4, 1).Value = "Durum";
        ws.Cell(4, 2).Value = sonuc.Durum.ToString();
        ws.Cell(5, 1).Value = "Toplam";
        if (sonuc.Toplam is not null)
            ExcelValueCodec.WriteDecimal(ws.Cell(5, 2), sonuc.Toplam);
        else
            ws.Cell(5, 2).Clear(); // eksik ≠ 0

        var headers = new[] { "Bent", "Açıklama", "Durum", "Girdi", "Puan", "Notlar" };
        for (var i = 0; i < headers.Length; i++)
        {
            ws.Cell(7, i + 1).Value = headers[i];
            ws.Cell(7, i + 1).Style.Font.Bold = true;
        }

        var row = 8;
        foreach (var k in sonuc.Kalemler)
        {
            ws.Cell(row, 1).Value = k.Bent;
            ws.Cell(row, 2).Value = k.Aciklama;
            ws.Cell(row, 3).Value = k.Durum.ToString();
            ws.Cell(row, 4).Value = k.Girdi;
            if (k.Puan is not null)
                ExcelValueCodec.WriteDecimal(ws.Cell(row, 5), k.Puan);
            else
                ws.Cell(row, 5).Clear();
            ws.Cell(row, 6).Value = string.Join("; ", k.Notlar);
            row++;
        }

        row += 1;
        ws.Cell(row, 1).Value = "Uyarılar";
        ws.Cell(row, 1).Style.Font.Bold = true;
        row++;
        foreach (var u in sonuc.Uyarilar.Concat(sonuc.Bilgiler))
        {
            ws.Cell(row, 1).Value = u;
            row++;
        }

        ws.Columns().AdjustToContents();
        wb.SaveAs(hedefDosya);
        return hedefDosya;
    }

    public string SiraCetveliYaz(SiraCetveli cetvel, string hedefDosya)
    {
        EnsureDir(hedefDosya);
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("SiraCetveli");
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);
        ws.SheetView.FreezeRows(4);

        ws.Cell(1, 1).Value = $"Sıra Cetveli — {cetvel.DegerlendirmeYili}";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Cell(2, 1).Value = "Oluşturma";
        ws.Cell(2, 2).Value = cetvel.OlusturmaZamani.ToString("dd.MM.yyyy HH:mm", ExcelValueCodec.Tr);
        ws.Cell(2, 3).Value = "Durum";
        ws.Cell(2, 4).Value = cetvel.Durum.ToString();
        ws.Cell(2, 5).Value = "Şema";
        ws.Cell(2, 6).Value = ExcelSchema.SemaSurumu;
        if (!string.IsNullOrWhiteSpace(cetvel.Aciklama))
            ws.Cell(3, 1).Value = cetvel.Aciklama;

        var headers = new[]
        {
            "Sıra", "Ad Soyad", "Unvan", "Görev Yeri", "Medeni Hal", "Çocuk",
            "Hizmet Süresi", "Bekleme Süresi", "Toplam Puan", "Durum", "Not", "Ad Çekme"
        };
        for (var i = 0; i < headers.Length; i++)
        {
            var c = ws.Cell(4, i + 1);
            c.Value = headers[i];
            c.Style.Font.Bold = true;
            c.Style.Fill.BackgroundColor = XLColor.LightGray;
        }
        ws.PageSetup.SetRowsToRepeatAtTop(4, 4);

        var satirlar = cetvel.Satirlar.Count > 0
            ? cetvel.Satirlar
            : (_store?.Depo.SiraCetveliSatirlari.Where(s => s.CetvelId == cetvel.CetvelId).OrderBy(s => s.Sira).ToList()
               ?? new List<SiraCetveliSatiri>());

        var row = 5;
        foreach (var s in satirlar.OrderBy(x => x.Sira))
        {
            ws.Cell(row, 1).Value = s.Sira;
            ws.Cell(row, 2).Value = s.AdSoyad;
            ws.Cell(row, 3).Value = s.Unvan;
            ws.Cell(row, 4).Value = s.GorevYeri;
            ws.Cell(row, 5).Value = s.MedeniHal?.ToString();
            if (s.CocukSayisi is not null) ws.Cell(row, 6).Value = s.CocukSayisi.Value;
            ws.Cell(row, 7).Value = s.HizmetSuresi;
            ws.Cell(row, 8).Value = s.BeklemeSuresi;
            if (s.ToplamPuan is not null)
                ExcelValueCodec.WriteDecimal(ws.Cell(row, 9), s.ToplamPuan);
            ws.Cell(row, 10).Value = s.Durum;
            ws.Cell(row, 11).Value = s.Not;
            ws.Cell(row, 12).Value = s.AdCekmeGerekli ? "Evet" : "";
            row++;
        }

        ws.Columns().AdjustToContents();
        wb.SaveAs(hedefDosya);
        return hedefDosya;
    }

    public string EksikListesiYaz(string hedefDosya, IEnumerable<Basvuru>? basvurular = null)
    {
        EnsureDir(hedefDosya);
        var liste = (basvurular ?? _store?.Depo.Basvurular ?? Enumerable.Empty<Basvuru>()).ToList();
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("EksikListesi");
        ws.Cell(1, 1).Value = "Eksik Bilgi Listesi";
        ws.Cell(1, 1).Style.Font.Bold = true;
        var headers = new[] { "BasvuruId", "Ad Soyad", "Sicil", "Bölüm", "Açıklama" };
        for (var i = 0; i < headers.Length; i++)
        {
            ws.Cell(2, i + 1).Value = headers[i];
            ws.Cell(2, i + 1).Style.Font.Bold = true;
        }

        var row = 3;
        foreach (var b in liste)
        {
            void Ekle(string bolum, string aciklama)
            {
                ExcelValueCodec.WriteId(ws.Cell(row, 1), b.BasvuruId);
                ws.Cell(row, 2).Value = b.M01_AdSoyad;
                ExcelValueCodec.WriteText(ws.Cell(row, 3), b.M02_SicilNo);
                ws.Cell(row, 4).Value = bolum;
                ws.Cell(row, 5).Value = aciklama;
                row++;
            }

            if (b.BeyannameTarihi is null) Ekle("Tarih", "Beyanname tarihi eksik");
            if (b.HesabaEsasTarih is null) Ekle("Tarih", "Hesaba esas tarih eksik");
            if (string.IsNullOrWhiteSpace(b.M01_AdSoyad)) Ekle("M01", "Ad soyad eksik");
            if (string.IsNullOrWhiteSpace(b.M02_SicilNo)) Ekle("M02", "Sicil eksik");
            if (string.IsNullOrWhiteSpace(b.M03_GorevUnvani)) Ekle("M03", "Unvan eksik");
            if (string.IsNullOrWhiteSpace(b.M04_GorevYeri)) Ekle("M04", "Görev yeri eksik");
            if (b.M05_Yil is null && b.M05_Ay is null && b.M05_Gun is null && string.IsNullOrWhiteSpace(b.M05_SureMetni))
                Ekle("M05", "Hizmet süresi eksik");
            if (b.M08_MedeniHal is null) Ekle("M08", "Medeni hal eksik");
            if (b.M09_Var is null) Ekle("M09", "Yerel konut beyanı eksik");
            if (b.M10_Var is null) Ekle("M10", "Diğer konut beyanı eksik");
            foreach (var k in b.Kontroller.Where(c => c.Durum != KontrolDurumu.KontrolEdildi))
                Ekle(k.Bolum, $"Kontrol: {k.Durum}");
        }

        ws.Columns().AdjustToContents();
        wb.SaveAs(hedefDosya);
        return hedefDosya;
    }

    public string DolulukYaz(string hedefDosya)
    {
        EnsureDir(hedefDosya);
        if (_store is null) throw new InvalidOperationException("Doluluk raporu için IDataStore gerekli.");
        var depo = _store.Depo;
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Doluluk");
        ws.Cell(1, 1).Value = "Blok / Daire Doluluk";
        ws.Cell(1, 1).Style.Font.Bold = true;
        var headers = new[] { "Bölge", "Blok", "Daire", "Durum", "Personel", "Giriş", "OturumDurumu" };
        for (var i = 0; i < headers.Length; i++)
        {
            ws.Cell(2, i + 1).Value = headers[i];
            ws.Cell(2, i + 1).Style.Font.Bold = true;
        }

        var row = 3;
        foreach (var d in depo.Daireler)
        {
            var blok = depo.Bloklar.FirstOrDefault(b => b.BlokId == d.BlokId);
            var bolge = blok is null ? null : depo.Bolgeler.FirstOrDefault(b => b.BolgeId == blok.BolgeId);
            var oturum = depo.Oturumlar.FirstOrDefault(o => o.DaireId == d.DaireId && o.Durum == OturumDurumu.Aktif);
            var personel = oturum is null ? null : depo.Personeller.FirstOrDefault(p => p.PersonelId == oturum.PersonelId);

            ws.Cell(row, 1).Value = bolge?.Ad;
            ws.Cell(row, 2).Value = blok?.Ad;
            ws.Cell(row, 3).Value = d.KapiNo;
            ws.Cell(row, 4).Value = d.Durum.ToString();
            ws.Cell(row, 5).Value = personel?.AdSoyad;
            if (oturum is not null)
                ExcelValueCodec.WriteDateOnly(ws.Cell(row, 6), oturum.GirisTarihi);
            ws.Cell(row, 7).Value = oturum?.Durum.ToString() ?? (d.Durum == DaireDurumu.Bos ? "Boş" : "");
            row++;
        }

        ws.Columns().AdjustToContents();
        wb.SaveAs(hedefDosya);
        return hedefDosya;
    }

    public string OturumGecmisiYaz(string hedefDosya, string? personelId = null, string? daireId = null)
    {
        EnsureDir(hedefDosya);
        if (_store is null) throw new InvalidOperationException("Oturum geçmişi için IDataStore gerekli.");
        var q = _store.Depo.Oturumlar.AsEnumerable();
        if (!string.IsNullOrEmpty(personelId)) q = q.Where(o => o.PersonelId == personelId);
        if (!string.IsNullOrEmpty(daireId)) q = q.Where(o => o.DaireId == daireId);

        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("OturumGecmisi");
        ws.Cell(1, 1).Value = "Oturum Geçmişi";
        ws.Cell(1, 1).Style.Font.Bold = true;
        var headers = new[] { "OturumId", "Personel", "Sicil", "Daire", "Blok", "Giriş", "Çıkış", "Durum", "TahsisId" };
        for (var i = 0; i < headers.Length; i++)
        {
            ws.Cell(2, i + 1).Value = headers[i];
            ws.Cell(2, i + 1).Style.Font.Bold = true;
        }

        var row = 3;
        foreach (var o in q.OrderByDescending(x => x.GirisTarihi))
        {
            var p = _store.Depo.Personeller.FirstOrDefault(x => x.PersonelId == o.PersonelId);
            var d = _store.Depo.Daireler.FirstOrDefault(x => x.DaireId == o.DaireId);
            var blok = d is null ? null : _store.Depo.Bloklar.FirstOrDefault(b => b.BlokId == d.BlokId);
            ExcelValueCodec.WriteId(ws.Cell(row, 1), o.OturumId);
            ws.Cell(row, 2).Value = p?.AdSoyad;
            ExcelValueCodec.WriteText(ws.Cell(row, 3), p?.SicilNo);
            ws.Cell(row, 4).Value = d?.KapiNo;
            ws.Cell(row, 5).Value = blok?.Ad;
            ExcelValueCodec.WriteDateOnly(ws.Cell(row, 6), o.GirisTarihi);
            ExcelValueCodec.WriteDateOnly(ws.Cell(row, 7), o.CikisTarihi);
            ws.Cell(row, 8).Value = o.Durum.ToString();
            ExcelValueCodec.WriteId(ws.Cell(row, 9), o.TahsisId);
            row++;
        }

        ws.Columns().AdjustToContents();
        wb.SaveAs(hedefDosya);
        return hedefDosya;
    }

    private static void EnsureDir(string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
    }
}
