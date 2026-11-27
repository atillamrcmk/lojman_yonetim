using ClosedXML.Excel;
using Lojman.Domain;
using Lojman.Domain.Models;
using Lojman.Infrastructure.Excel;

namespace Lojman.Infrastructure.Reports;

/// <summary>
/// (5) Sayılı Cetvel şablonunu kopyalayıp doldurur. Kaynak şablonun üzerine yazılmaz.
/// </summary>
public sealed class BeyannameYazici
{
    private readonly string _sablonYolu;

    public BeyannameYazici(string? sablonYolu = null)
    {
        _sablonYolu = sablonYolu ?? VarsayilanSablonYolu();
    }

    public static string VarsayilanSablonYolu()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "kaynaklar", "21.5.848345-Ek.XLSX"),
            Path.Combine(AppContext.BaseDirectory, "resources", "kaynaklar", "21.5.848345-Ek.XLSX"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
                "resources", "kaynaklar", "21.5.848345-Ek.XLSX")),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads", "21.5.848345-Ek.XLSX"),
        };
        foreach (var c in candidates)
        {
            if (File.Exists(c)) return c;
        }
        return candidates[0];
    }

    public string Yaz(Basvuru basvuru, string hedefDosya, IEnumerable<AileFerdi>? aile = null, IEnumerable<Tercih>? tercihler = null)
    {
        if (!File.Exists(_sablonYolu))
            throw new FileNotFoundException("Beyanname şablonu bulunamadı: " + _sablonYolu, _sablonYolu);

        var dir = Path.GetDirectoryName(hedefDosya);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        // Şablonun üzerine asla yazma — kopya oluştur
        File.Copy(_sablonYolu, hedefDosya, overwrite: true);

        using var wb = new XLWorkbook(hedefDosya);
        var ws = wb.Worksheet(1);

        // Kimlik
        SetText(ws, "J4", basvuru.M01_AdSoyad);
        SetText(ws, "J5", basvuru.M02_SicilNo); // sicil metin
        SetText(ws, "J6", basvuru.M03_GorevUnvani);
        SetText(ws, "J7", basvuru.M04_GorevYeri);
        SetText(ws, "AG4", basvuru.CepTelefonu);
        SetText(ws, "AG6", basvuru.IsTelefonu);

        // Madde 5 hizmet
        SetInt(ws, "AC9", basvuru.M05_Yil);
        SetInt(ws, "AG9", basvuru.M05_Ay);
        SetInt(ws, "AK9", basvuru.M05_Gun);

        // Madde 6 önceki lojman
        SetInt(ws, "AC12", basvuru.M06_Yil);
        SetInt(ws, "AG12", basvuru.M06_Ay);
        SetInt(ws, "AK12", basvuru.M06_Gun);

        // Madde 7 bekleme
        SetInt(ws, "AC15", basvuru.M07_Yil);
        SetInt(ws, "AG15", basvuru.M07_Ay);
        SetInt(ws, "AK15", basvuru.M07_Gun);

        // Madde 8 medeni
        if (basvuru.M08_MedeniHal == MedeniHal.Bekar) SetX(ws, "AC17");
        if (basvuru.M08_MedeniHal == MedeniHal.Evli) SetX(ws, "AG17");

        // Madde 9
        SetEvetHayir(ws, "AC20", "AG20", basvuru.M09_Var);
        SetInt(ws, "AK20", basvuru.M09_Adet);

        // Madde 10
        SetEvetHayir(ws, "AC25", "AG25", basvuru.M10_Var);
        SetInt(ws, "AK25", basvuru.M10_Adet);

        // Madde 11–13
        SetEvetHayir(ws, "AC30", "AG30", basvuru.M11_DisiplinCezasi);
        SetEvetHayir(ws, "AC32", "AG32", basvuru.M12_Mahkumiyet);
        SetEvetHayir(ws, "AC34", "AG34", basvuru.M13_EsKapsamdaCalisiyor);

        // Madde 14–15
        SetInt(ws, "AC36", basvuru.M14_CocukSayisi);
        SetInt(ws, "AC39", basvuru.M15_AileFerdiSayisi);

        // Madde 16–17
        SetEvetHayir(ws, "AC41", "AG41", basvuru.M16_Engelli);
        SetEvetHayir(ws, "AC44", "AG44", basvuru.M17_Var);
        SetInt(ws, "AK44", basvuru.M17_Sayi);

        // Madde 18
        if (basvuru.M18_Gazi == EvetHayir.Evet) SetX(ws, "AC47");
        if (basvuru.M18_SehitYakini == EvetHayir.Evet) SetX(ws, "AH47");

        // Madde 19
        if (basvuru.M19_Es == EvetHayir.Evet) SetX(ws, "AA49");
        if (basvuru.M19_Cocuk == EvetHayir.Evet) SetX(ws, "AF49");
        if (basvuru.M19_Anne == EvetHayir.Evet) SetX(ws, "AK49");
        if (basvuru.M19_Baba == EvetHayir.Evet) SetX(ws, "AA51");
        if (basvuru.M19_Kardes == EvetHayir.Evet) SetX(ws, "AF51");

        // Madde 20 gelir
        if (basvuru.M20_YillikGelir is not null)
            SetText(ws, "AC53", basvuru.M20_YillikGelir.Value.ToString(ExcelValueCodec.Tr));

        // Madde 22 bodrum
        SetEvetHayir(ws, "AC66", "AH66", basvuru.M22_BodrumIster);

        // İmza / iletişim
        SetText(ws, "W73", basvuru.BeyanSahibi ?? basvuru.M01_AdSoyad);
        SetText(ws, "W74", basvuru.EvAdresi);
        SetText(ws, "W76", basvuru.Telefon ?? basvuru.CepTelefonu);
        if (basvuru.BeyannameTarihi is not null)
            SetText(ws, "W77", basvuru.BeyannameTarihi.Value.ToString("dd.MM.yyyy", ExcelValueCodec.Tr));
        SetText(ws, "D75", basvuru.TasdikEdenAmir);

        // Aile fertleri (madde 21) — satır 59–60 alanları
        if (aile is not null)
        {
            var fertler = aile.Where(a => a.BasvuruId == basvuru.BasvuruId).Take(2).ToList();
            var rows = new[] { 59, 60 };
            for (var i = 0; i < fertler.Count; i++)
            {
                var f = fertler[i];
                var r = rows[i];
                SetText(ws, $"B{r}", f.AdSoyad);
                var dogum = f.DogumYeri;
                if (f.DogumTarihi is not null)
                    dogum = $"{dogum} {f.DogumTarihi.Value:dd.MM.yyyy}".Trim();
                SetText(ws, $"O{r}", dogum);
                SetText(ws, $"AB{r}", f.Yakinlik.ToString());
            }
        }

        // Tercihler madde 22
        if (tercihler is not null)
        {
            var tr = tercihler.Where(x => x.BasvuruId == basvuru.BasvuruId).OrderBy(x => x.SiraNo).Take(4).ToList();
            var rows = new[] { 65, 66, 67, 68 };
            for (var i = 0; i < tr.Count; i++)
            {
                var t = tr[i];
                var r = rows[i];
                SetText(ws, $"B{r}", t.Semt);
                if (t.BrutAlanM2 is not null)
                    SetText(ws, $"O{r}", t.BrutAlanM2.Value.ToString(ExcelValueCodec.Tr));
                SetText(ws, $"V{r}", t.OdaSayisi);
            }
        }

        // Print area / merges şablonda kalır — ClosedXML kopyada korur
        wb.Save();
        return hedefDosya;
    }

    private static void SetText(IXLWorksheet ws, string addr, string? value)
    {
        if (string.IsNullOrEmpty(value)) return;
        var cell = ws.Cell(addr);
        cell.Value = value;
        cell.Style.NumberFormat.Format = "@";
    }

    private static void SetInt(IXLWorksheet ws, string addr, int? value)
    {
        if (value is null) return; // boş ≠ 0
        ws.Cell(addr).Value = value.Value;
    }

    private static void SetX(IXLWorksheet ws, string addr) => SetText(ws, addr, "X");

    private static void SetEvetHayir(IXLWorksheet ws, string evetAddr, string hayirAddr, EvetHayir? v)
    {
        if (v == EvetHayir.Evet) SetX(ws, evetAddr);
        else if (v == EvetHayir.Hayir) SetX(ws, hayirAddr);
    }
}
