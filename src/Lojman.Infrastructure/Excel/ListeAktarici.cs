using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Lojman.Domain;
using Lojman.Domain.Models;
using Lojman.Domain.Scoring;

namespace Lojman.Infrastructure.Excel;

public sealed class SutunOneri
{
    public int KaynakSutunIndex { get; init; }
    public string KaynakBaslik { get; init; } = "";
    public string? OnerilenAlan { get; init; }
    public double Guven { get; init; }
}

public sealed class AktarimSatiri
{
    public int SatirNo { get; init; }
    public Dictionary<string, string?> Degerler { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public bool BosMu { get; init; }
    public bool RaporSonuMu { get; init; }
}

public sealed class AktarimOnizleme
{
    public string DosyaYolu { get; init; } = "";
    public string DosyaHash { get; init; } = "";
    public string Sayfa { get; init; } = "";
    public int BaslikSatiri { get; init; }
    public IReadOnlyList<string> Basliklar { get; init; } = Array.Empty<string>();
    public IReadOnlyList<SutunOneri> Oneriler { get; init; } = Array.Empty<SutunOneri>();
    public IReadOnlyList<AktarimSatiri> Satirlar { get; init; } = Array.Empty<AktarimSatiri>();
    public bool MukerrerAktarim { get; init; }
}

/// <summary>
/// Dış Excel listelerinden okuma: sayfa/başlık seçimi, birleşik başlıklar,
/// Türkçe karakter, virgüllü ondalık, süre metinleri. Otomatik kişi birleştirme yok.
/// </summary>
public sealed class ListeAktarici
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly Dictionary<string, string[]> AlanAnahtarlar = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SicilNo"] = ["sicil", "sicil no", "sicilno", "kurum sicil", "memur sicil"],
        ["AdSoyad"] = ["ad soyad", "adsoyad", "adı soyadı", "adi soyadi", "personel", "isim"],
        ["Unvan"] = ["unvan", "ünvan", "görev unvan", "gorev unvan"],
        ["GorevYeri"] = ["görev yeri", "gorev yeri", "birim", "çalıştığı yer"],
        ["ToplamPuan"] = ["toplam puan", "puan", "genel puan", "sıra puan"],
        ["HizmetSuresi"] = ["hizmet süresi", "hizmet suresi", "hizmet"],
        ["BeklemeSuresi"] = ["bekleme süresi", "bekleme suresi", "bekleme"],
        ["DegerlendirmeYili"] = ["yıl", "yili", "değerlendirme yılı", "beyanname yılı"],
    };

    public IReadOnlyList<string> SayfalariListele(string dosyaYolu)
    {
        using var wb = new XLWorkbook(dosyaYolu);
        return wb.Worksheets.Select(w => w.Name).ToList();
    }

    public string DosyaHashHesapla(string dosyaYolu)
    {
        using var fs = File.OpenRead(dosyaYolu);
        return Convert.ToHexString(SHA256.HashData(fs));
    }

    public bool MukerrerAktarimMi(string dosyaYolu, IEnumerable<Aktarim> oncekiAktarimlar)
    {
        var hash = DosyaHashHesapla(dosyaYolu);
        var full = Path.GetFullPath(dosyaYolu);
        foreach (var a in oncekiAktarimlar)
        {
            if (string.IsNullOrEmpty(a.Kaynak)) continue;
            if (a.Kaynak.Contains(hash, StringComparison.OrdinalIgnoreCase))
                return true;
            if (a.Kaynak.Contains(full, StringComparison.OrdinalIgnoreCase) &&
                a.Durum is AktarimDurumu.Basarili or AktarimDurumu.Kismi)
                return true;
        }
        return false;
    }

    public AktarimOnizleme Onizle(
        string dosyaYolu,
        string? sayfaAdi = null,
        int baslikSatiri = 1,
        IReadOnlyDictionary<string, string>? sutunEsleme = null,
        IEnumerable<Aktarim>? oncekiAktarimlar = null)
    {
        // Kaynak Excel değiştirilmez — salt okuma
        using var wb = new XLWorkbook(dosyaYolu);
        var ws = sayfaAdi is null
            ? wb.Worksheet(1)
            : wb.Worksheet(sayfaAdi);

        var headers = BasliklariOku(ws, baslikSatiri);
        var oneriler = SutunOnerileriUret(headers);
        var esleme = sutunEsleme ?? oneriler
            .Where(o => o.OnerilenAlan is not null && o.Guven >= 0.6)
            .GroupBy(o => o.OnerilenAlan!)
            .ToDictionary(g => g.Key, g => headers[g.First().KaynakSutunIndex], StringComparer.OrdinalIgnoreCase);

        var satirlar = new List<AktarimSatiri>();
        var last = ws.LastRowUsed()?.RowNumber() ?? baslikSatiri;
        for (var r = baslikSatiri + 1; r <= last; r++)
        {
            var degerler = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            var any = false;
            foreach (var (alan, baslik) in esleme)
            {
                var col = headers.FindIndex(h => string.Equals(h, baslik, StringComparison.OrdinalIgnoreCase)) + 1;
                if (col <= 0) continue;
                var raw = HucreMetni(ws.Cell(r, col));
                if (!string.IsNullOrWhiteSpace(raw)) any = true;
                degerler[alan] = NormalizeDeger(alan, raw);
            }

            // Eşleme yoksa ham sütunları da ekle
            if (esleme.Count == 0)
            {
                for (var c = 0; c < headers.Count; c++)
                {
                    var raw = HucreMetni(ws.Cell(r, c + 1));
                    if (!string.IsNullOrWhiteSpace(raw)) any = true;
                    degerler[headers[c]] = raw;
                }
            }

            var birlesik = string.Join(" ", degerler.Values.Where(v => !string.IsNullOrWhiteSpace(v)));
            var raporSonu = Regex.IsMatch(birlesik, @"genel\s*toplam|rapor\s*sonu|sayfa\s*\d+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            satirlar.Add(new AktarimSatiri
            {
                SatirNo = r,
                Degerler = degerler,
                BosMu = !any,
                RaporSonuMu = raporSonu,
            });
        }

        var hash = DosyaHashHesapla(dosyaYolu);
        return new AktarimOnizleme
        {
            DosyaYolu = Path.GetFullPath(dosyaYolu),
            DosyaHash = hash,
            Sayfa = ws.Name,
            BaslikSatiri = baslikSatiri,
            Basliklar = headers,
            Oneriler = oneriler,
            Satirlar = satirlar.Where(s => !s.BosMu && !s.RaporSonuMu).ToList(),
            MukerrerAktarim = oncekiAktarimlar is not null && MukerrerAktarimMi(dosyaYolu, oncekiAktarimlar),
        };
    }

    public IReadOnlyList<SutunOneri> SutunOnerileriUret(IReadOnlyList<string> basliklar)
    {
        var list = new List<SutunOneri>();
        for (var i = 0; i < basliklar.Count; i++)
        {
            var h = NormalizeBaslik(basliklar[i]);
            string? best = null;
            double bestScore = 0;
            foreach (var (alan, keys) in AlanAnahtarlar)
            {
                foreach (var k in keys)
                {
                    var nk = NormalizeBaslik(k);
                    double score = h == nk ? 1.0
                        : h.Contains(nk, StringComparison.Ordinal) ? 0.8
                        : nk.Contains(h, StringComparison.Ordinal) && h.Length >= 3 ? 0.65
                        : 0;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = alan;
                    }
                }
            }
            // Bilinmeyen alanı tahminle eşleştirme — düşük güvende öneri yok
            list.Add(new SutunOneri
            {
                KaynakSutunIndex = i,
                KaynakBaslik = basliklar[i],
                OnerilenAlan = bestScore >= 0.65 ? best : null,
                Guven = bestScore,
            });
        }
        return list;
    }

    public static Sure? SureParse(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin)) return null;
        var t = metin.Trim();
        if (t.Equals("YOK", StringComparison.OrdinalIgnoreCase) ||
            t.Equals("YOKTUR", StringComparison.OrdinalIgnoreCase) ||
            t == "-" || t == "—")
            return new Sure(0, 0, 0);

        var yil = 0; var ay = 0; var gun = 0;
        var my = Regex.Match(t, @"(\d+)\s*YIL", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var ma = Regex.Match(t, @"(\d+)\s*AY", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var mg = Regex.Match(t, @"(\d+)\s*G[UÜ]N", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (my.Success) yil = int.Parse(my.Groups[1].Value, CultureInfo.InvariantCulture);
        if (ma.Success) ay = int.Parse(ma.Groups[1].Value, CultureInfo.InvariantCulture);
        if (mg.Success) gun = int.Parse(mg.Groups[1].Value, CultureInfo.InvariantCulture);
        if (!my.Success && !ma.Success && !mg.Success) return null;
        return new Sure(yil, ay, gun);
    }

    public static decimal? OndalikParse(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin)) return null;
        var t = metin.Trim().Replace(" ", "");
        if (decimal.TryParse(t, NumberStyles.Number, Tr, out var d)) return d;
        if (decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out d)) return d;
        return null;
    }

    private static List<string> BasliklariOku(IXLWorksheet ws, int baslikSatiri)
    {
        var lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 1;
        var headers = new List<string>();
        for (var c = 1; c <= lastCol; c++)
        {
            var cell = ws.Cell(baslikSatiri, c);
            var text = BirlesikBaslik(ws, baslikSatiri, c);
            if (string.IsNullOrWhiteSpace(text))
                text = $"Sutun{c}";
            headers.Add(text.Trim());
        }
        // Sondaki tamamen boş sütunları budama
        while (headers.Count > 0 && headers[^1].StartsWith("Sutun", StringComparison.Ordinal) &&
               string.IsNullOrWhiteSpace(HucreMetni(ws.Cell(baslikSatiri, headers.Count))))
            headers.RemoveAt(headers.Count - 1);
        return headers;
    }

    /// <summary>Birleştirilmiş üst başlıkları alt başlıkla birleştirir.</summary>
    private static string BirlesikBaslik(IXLWorksheet ws, int row, int col)
    {
        var parts = new List<string>();
        // Bir üst satır (birleşik başlık şeridi)
        if (row > 1)
        {
            var ust = HucreMetni(MergedMaster(ws, row - 1, col));
            if (!string.IsNullOrWhiteSpace(ust)) parts.Add(ust.Trim());
        }
        var kendi = HucreMetni(MergedMaster(ws, row, col));
        if (!string.IsNullOrWhiteSpace(kendi)) parts.Add(kendi.Trim());
        return string.Join(" ", parts.Distinct(StringComparer.OrdinalIgnoreCase));
    }

    private static IXLCell MergedMaster(IXLWorksheet ws, int row, int col)
    {
        var cell = ws.Cell(row, col);
        var merged = cell.MergedRange();
        return merged is null ? cell : merged.FirstCell();
    }

    private static string? HucreMetni(IXLCell cell)
    {
        if (cell.IsEmpty() || cell.Value.IsBlank) return null;
        if (cell.DataType == XLDataType.Number)
        {
            var n = cell.GetDouble();
            if (Math.Abs(n - Math.Truncate(n)) < double.Epsilon)
                return ((long)n).ToString(CultureInfo.InvariantCulture);
            return n.ToString(Tr);
        }
        if (cell.DataType == XLDataType.DateTime)
            return cell.GetDateTime().ToString("dd.MM.yyyy", Tr);
        var s = cell.GetFormattedString();
        return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
    }

    private static string? NormalizeDeger(string alan, string? raw)
    {
        if (raw is null) return null;
        if (alan is "ToplamPuan" or "BrutAlanM2")
        {
            var d = OndalikParse(raw);
            return d?.ToString(Tr) ?? raw;
        }
        if (alan is "HizmetSuresi" or "BeklemeSuresi")
        {
            var sure = SureParse(raw);
            return sure?.ToString() ?? raw;
        }
        if (alan == "SicilNo")
            return raw.Trim(); // baştaki sıfırlar korunur (metin)
        return raw.Trim();
    }

    private static string NormalizeBaslik(string s)
    {
        var t = s.Trim().ToLower(Tr);
        t = t.Replace("ı", "i").Replace("İ", "i").Replace("ş", "s").Replace("ğ", "g")
            .Replace("ü", "u").Replace("ö", "o").Replace("ç", "c");
        t = Regex.Replace(t, @"\s+", " ");
        return t;
    }
}
