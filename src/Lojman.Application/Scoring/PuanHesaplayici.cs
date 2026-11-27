using Lojman.Domain;
using Lojman.Domain.Models;
using Lojman.Domain.Scoring;

namespace Lojman.Application.Scoring;

public sealed class HesapHatasi : Exception
{
    public HesapHatasi(string mesaj) : base(mesaj) { }
}

/// <summary>
/// (4) Sayılı Cetvel (b)–(l). (a) mülgadır; sayı üretilmez.
/// Eksik alan sıfır/hayır sayılmaz. Toplam yalnız tüm kalemler Hesaplandi
/// ve YUVARLAMA doğrulanmışsa.
/// </summary>
public sealed class PuanHesaplayici
{
    public static readonly IReadOnlyDictionary<string, (string Aciklama, string[] Bolumler)> Bentler =
        new Dictionary<string, (string, string[])>
        {
            ["b"] = ("Hizmet süresinin her yılı için +5", new[] { "M05" }),
            ["c"] = ("Daha önce konuttan yararlanılan her yıl için −3", new[] { "M06" }),
            ["d"] = ("Eş için +6", new[] { "M08" }),
            ["e"] = ("Bakmakla yükümlü her çocuk için +3 (en çok iki)", new[] { "M14" }),
            ["f"] = ("Eş ve çocuk dışında bakmakla yükümlü ve birlikte oturacak her aile ferdi için +1", new[] { "M15", "M21" }),
            ["g"] = ("Sürekli gelirler eşiği aşarsa −1", new[] { "M20" }),
            ["h"] = ("Konut tahsisi için beklenen her yıl için +1", new[] { "M07" }),
            ["i"] = ("Belediye ve mücavir alan içindeki her elverişli konut için −15", new[] { "M09" }),
            ["j"] = ("Diğer yerlerdeki her elverişli konut için −10", new[] { "M10" }),
            ["k"] = ("%40 ve üzeri engelli personel ve her engelli aile ferdi için +40", new[] { "M16", "M17" }),
            ["l"] = ("Gazi ve şehit yakınları için +40", new[] { "M18", "M19" }),
        };

    private readonly BasvuruHesapGirdi _g;
    private readonly DateOnly _ref;
    private readonly List<string> _uyarilar = new();
    private readonly List<string> _bilgiler = new();
    private readonly HashSet<string> _geciciPolitikalar = new();

    public PuanHesaplayici(BasvuruHesapGirdi girdi)
    {
        _g = girdi;
        _ref = girdi.Basvuru.HesabaEsasTarih
            ?? throw new HesapHatasi("Hesaba esas tarih girilmeden hesap yapılamaz");
    }

    private string? Pol(string kod) =>
        _g.Politikalar.TryGetValue(kod, out var v) ? v : null;

    /// <summary>
    /// Doğrulanmış yöntem; yoksa önerilen (liste uyumu). Uyarı bir kez yazılır.
    /// </summary>
    private string? PolVeyaOnerilen(string kod)
    {
        var y = Pol(kod);
        if (y is not null) return y;
        if (!Constants.OnerilenPolitikalar.TryGetValue(kod, out var onerilen))
            return null;
        if (_geciciPolitikalar.Add(kod))
            _uyarilar.Add($"{kod} doğrulanmadı; önerilen yöntem kullanıldı: {onerilen}");
        return onerilen;
    }

    private PuanKalemSonucu YeniKalem(string bent)
    {
        var k = new PuanKalemSonucu { Bent = bent, Aciklama = Bentler[bent].Aciklama };
        foreach (var bolum in Bentler[bent].Bolumler)
        {
            if (!_g.Kontroller.TryGetValue(bolum, out var durum) || durum != KontrolDurumu.KontrolEdildi)
                k.Bekle(PuanKalemDurumu.KontrolBekliyor, $"Beyanname bölümü {bolum} kontrol edilmedi");
        }
        return k;
    }

    private string? Politika(PuanKalemSonucu kalem, string kod)
    {
        var y = PolVeyaOnerilen(kod);
        if (y is null)
        {
            var ak = Constants.Politikalar.FirstOrDefault(p => p.Kod == kod).AcikKonu ?? kod;
            kalem.Bekle(PuanKalemDurumu.YontemBekliyor, $"{kod} politikası doğrulanmadı ({ak})");
        }
        return y;
    }

    private static Sure BeyanSuresi(int? yil, int? ay, int? gun) =>
        new Sure(yil ?? 0, ay ?? 0, gun ?? 0).Normal();

    private static bool BeyanSuresiGirildi(int? yil, int? ay, int? gun) =>
        yil is not null || ay is not null || gun is not null;

    private static PuanKalemSonucu SonucVer(PuanKalemSonucu kalem, decimal puan)
    {
        if (kalem.Durum == PuanKalemDurumu.Hesaplandi)
            kalem.Puan = puan;
        return kalem;
    }

    private static string T(DateOnly t) => t.ToString("dd.MM.yyyy");

    private (List<(DateOnly Bas, DateOnly Bit)> Donemler, bool KayitVar) HizmetDonemleri(
        DateOnly kesim, PuanKalemSonucu kalem)
    {
        var donemler = new List<(DateOnly, DateOnly)>();
        foreach (var r in _g.HizmetDonemleri)
        {
            if (r.BaslangicTarihi is null)
            {
                kalem.Bekle(PuanKalemDurumu.KontrolBekliyor, $"{r.DonemId}: başlangıç tarihi yok");
                continue;
            }
            if (r.KapsamDurumu is null)
            {
                kalem.Bekle(PuanKalemDurumu.KontrolBekliyor, $"{r.DonemId}: kapsam durumu belirsiz (dipnot 1)");
                continue;
            }
            if (r.KapsamDurumu != KapsamDurumu.Kapsamda || r.BaslangicTarihi >= kesim)
                continue;
            if (r.DogrulamaDurumu != DogrulamaDurumu.Dogrulandi)
                kalem.Bekle(PuanKalemDurumu.KontrolBekliyor, $"{r.DonemId}: dönem doğrulanmadı");
            var bit = r.BitisTarihi ?? kesim;
            if (bit > kesim) bit = kesim;
            donemler.Add((r.BaslangicTarihi.Value, bit));
        }
        foreach (var (a, b) in SureHesap.Cakisanlar(donemler))
            kalem.Bekle(PuanKalemDurumu.Inceleme, $"Çakışan dönemler: {T(a.Bas)}–{T(a.Bit)} ve {T(b.Bas)}–{T(b.Bit)}");
        return (donemler, _g.HizmetDonemleri.Count > 0);
    }

    private (List<(DateOnly Bas, DateOnly Bit)> Donemler, bool KayitVar) LojmanDonemleri(
        DateOnly kesim, PuanKalemSonucu kalem, bool acikBitisInceleme)
    {
        var donemler = new List<(DateOnly, DateOnly)>();
        foreach (var r in _g.OncekiLojmanKullanimlari)
        {
            if (r.GirisTarihi is null)
            {
                kalem.Bekle(PuanKalemDurumu.KontrolBekliyor, $"{r.KullanimId}: başlangıç tarihi yok");
                continue;
            }
            if (r.KapsamDurumu is null)
            {
                kalem.Bekle(PuanKalemDurumu.KontrolBekliyor, $"{r.KullanimId}: kapsam durumu belirsiz (dipnot 1)");
                continue;
            }
            if (r.KapsamDurumu != KapsamDurumu.Kapsamda || r.GirisTarihi >= kesim)
                continue;
            if (r.DogrulamaDurumu != DogrulamaDurumu.Dogrulandi)
                kalem.Bekle(PuanKalemDurumu.KontrolBekliyor, $"{r.KullanimId}: dönem doğrulanmadı");
            if (r.CikisTarihi is null)
            {
                if (acikBitisInceleme)
                {
                    kalem.Bekle(PuanKalemDurumu.Inceleme, $"{r.KullanimId}: çıkış tarihi yok");
                    continue;
                }
            }
            var bit = r.CikisTarihi ?? kesim;
            if (bit > kesim) bit = kesim;
            donemler.Add((r.GirisTarihi.Value, bit));
        }
        foreach (var (a, b) in SureHesap.Cakisanlar(donemler))
            kalem.Bekle(PuanKalemDurumu.Inceleme, $"Çakışan dönemler: {T(a.Bas)}–{T(a.Bit)} ve {T(b.Bas)}–{T(b.Bit)}");
        return (donemler, _g.OncekiLojmanKullanimlari.Count > 0);
    }

    private (Sure Sure, bool Gecici) SureBul(List<(DateOnly, DateOnly)> donemler)
    {
        var y = PolVeyaOnerilen(Constants.PolitikaSureHesap);
        return (SureHesap.DonemlerToplami(donemler, y ?? SureHesap.GeciciSureYontemi),
            y is null || _geciciPolitikalar.Contains(Constants.PolitikaSureHesap));
    }

    private PuanKalemSonucu YilaPuan(PuanKalemSonucu kalem, Sure sure, decimal carpan)
    {
        var sy = Politika(kalem, Constants.PolitikaSureHesap);
        var oy = Politika(kalem, Constants.PolitikaOranlama);
        if (sy is not null && oy is not null)
            return SonucVer(kalem, carpan * SureHesap.YilaOranla(sure, oy));
        return kalem;
    }

    private PuanKalemSonucu Hizmet()
    {
        var k = YeniKalem("b");
        if (k.Durum != PuanKalemDurumu.Hesaplandi)
            return k;

        var probe = new PuanKalemSonucu { Bent = "b", Aciklama = k.Aciklama };
        var (donemler, kayitVar) = HizmetDonemleri(_ref, probe);
        if (kayitVar && donemler.Count > 0 && probe.Durum == PuanKalemDurumu.Hesaplandi)
        {
            foreach (var n in probe.Notlar) k.Notlar.Add(n);
            var (sure, gecici) = SureBul(donemler);
            k.Girdi = $"Hizmet {sure}{(gecici ? " (geçici yöntem)" : "")}";
            _bilgiler.Add($"Eşitlikte sıralama için hizmet süresi (Yön. Madde 9/1): {k.Girdi}");
            return YilaPuan(k, sure, Constants.BentB_YilPuan);
        }

        // Dönem yok / kullanılamadı: beyanname M05 Y/A/G
        if (!BeyanSuresiGirildi(_g.Basvuru.M05_Yil, _g.Basvuru.M05_Ay, _g.Basvuru.M05_Gun))
        {
            foreach (var n in probe.Notlar) k.Notlar.Add(n);
            return k.Bekle(PuanKalemDurumu.KontrolBekliyor, "Hizmet süresi beyan edilmemiş (M05) ve dönem kaydı yok");
        }
        var beyanSure = BeyanSuresi(_g.Basvuru.M05_Yil, _g.Basvuru.M05_Ay, _g.Basvuru.M05_Gun);
        k.Girdi = $"Hizmet (beyan) {beyanSure}";
        if (kayitVar)
            _uyarilar.Add("Hizmet dönemi kullanılamadı; M05 beyan süresi ile hesaplandı");
        else
            _bilgiler.Add($"Hizmet süresi beyandan: {beyanSure}");
        _bilgiler.Add($"Eşitlikte sıralama için hizmet süresi (Yön. Madde 9/1): {k.Girdi}");
        return YilaPuan(k, beyanSure, Constants.BentB_YilPuan);
    }

    private PuanKalemSonucu Lojman()
    {
        var k = YeniKalem("c");
        if (k.Durum != PuanKalemDurumu.Hesaplandi)
            return k;

        var probe = new PuanKalemSonucu { Bent = "c", Aciklama = k.Aciklama };
        var (donemler, kayitVar) = LojmanDonemleri(_ref, probe, acikBitisInceleme: true);
        if (kayitVar && donemler.Count > 0 && probe.Durum == PuanKalemDurumu.Hesaplandi)
        {
            foreach (var n in probe.Notlar) k.Notlar.Add(n);
            var (sure, gecici) = SureBul(donemler);
            k.Girdi = $"Konut kullanımı {sure}{(gecici ? " (geçici yöntem)" : "")}";
            if (sure.Yil >= Constants.Madde9OncekiOturmaYilSiniri)
                _uyarilar.Add("Yön. Madde 9/4: önceki oturma süresi 5 yılı buluyor; tahsis sırası açısından inceleme gerekli (puanı değiştirmez)");
            return YilaPuan(k, sure, Constants.BentC_YilPuan);
        }

        var by = _g.Basvuru.M06_Yil;
        var ba = _g.Basvuru.M06_Ay;
        var bg = _g.Basvuru.M06_Gun;
        if (!BeyanSuresiGirildi(by, ba, bg))
        {
            k.Girdi = "Önceki konut kullanımı yok (beyan boş)";
            _bilgiler.Add("M06 boş bırakıldı; önceki konut kullanımı 0 kabul edildi");
            return SonucVer(k, 0m);
        }
        var beyanSure = BeyanSuresi(by, ba, bg);
        if (beyanSure.Yil == 0 && beyanSure.Ay == 0 && beyanSure.Gun == 0)
        {
            k.Girdi = "Önceki konut kullanımı yok";
            return SonucVer(k, 0m);
        }
        k.Girdi = $"Konut kullanımı (beyan) {beyanSure}";
        if (kayitVar)
            _uyarilar.Add("Önceki lojman dönemi kullanılamadı; M06 beyan süresi ile hesaplandı");
        else
            _uyarilar.Add("Önceki konut için dönem kaydı yok; M06 beyan süresi ile hesaplandı");
        if (beyanSure.Yil >= Constants.Madde9OncekiOturmaYilSiniri)
            _uyarilar.Add("Yön. Madde 9/4: önceki oturma süresi 5 yılı buluyor; tahsis sırası açısından inceleme gerekli (puanı değiştirmez)");
        return YilaPuan(k, beyanSure, Constants.BentC_YilPuan);
    }

    private PuanKalemSonucu Bekleme()
    {
        var k = YeniKalem("h");
        var s = _g.BeklemeSureci;

        if (s.IncelemeDurumu == IncelemeDurumu.Gerekli)
            _uyarilar.Add($"Bekleme süreci incelemede: {s.IncelemeNedeni ?? ""}".Trim());

        foreach (var o in _g.BeklemeOlaylari.Where(o => o.OlayTarihi is null || o.OlayTarihi <= _ref))
        {
            var tarih = o.OlayTarihi is { } ot ? T(ot) : "tarihsiz";
            _uyarilar.Add(
                $"Bekleme olayı {o.OlayId} ({o.OlayTuru}, {tarih}): beklemeye etkisi kaynakla doğrulanmadı (AK-11)");
        }
        if (s.KapanisTarihi is { } kt && kt <= _ref)
            _uyarilar.Add("Bekleme süreci hesaba esas tarihten önce kapanmış");

        // Öncelik: bekleme başlangıcı → yoksa ilk başvuru tarihi (yenilemede de aynı kök tarih)
        DateOnly? bas = s.BeklemeBaslangicTarihi;
        var ilkBasvurudan = false;
        if (bas is null && s.IlkBasvuruTarihi.Year >= 1990)
        {
            bas = s.IlkBasvuruTarihi;
            ilkBasvurudan = true;
        }

        if (bas is not null)
        {
            if (!ilkBasvurudan && s.BaslangicDogrulamaDurumu != DogrulamaDurumu.Dogrulandi)
                _uyarilar.Add("Bekleme başlangıcı henüz doğrulanmadı; tarih ile hesaplandı");
            if (ilkBasvurudan)
                _bilgiler.Add($"Bekleme: ilk başvuru tarihi esas alındı ({T(bas.Value)})");
            if (bas > _ref)
                return k.Bekle(PuanKalemDurumu.Inceleme, "Bekleme başlangıcı / ilk başvuru hesaba esas tarihten sonra");
            if (k.Durum != PuanKalemDurumu.Hesaplandi)
                return k;
            var (sure, gecici) = SureBul([(bas.Value, _ref)]);
            var etiket = ilkBasvurudan ? "ilk başvuru" : "bekleme başlangıcı";
            k.Girdi = $"{etiket} {T(bas.Value)} – {T(_ref)}: {sure}{(gecici ? " (geçici yöntem)" : "")}";
            if (bas == _ref)
                _uyarilar.Add(
                    "Bekleme 0 gün: puanın kesildiği gün sıraya giriş günüyle aynı. " +
                    "Kimlik → “Puanın kesildiği gün”i bu yılın cetvel tarihine (ör. nisan) alın.");
            return YilaPuan(k, sure, Constants.BentH_BeklemeYilPuan);
        }

        // Tarih yok: M07 beyan süresi (geçici)
        if (!BeyanSuresiGirildi(_g.Basvuru.M07_Yil, _g.Basvuru.M07_Ay, _g.Basvuru.M07_Gun))
            return k.Bekle(PuanKalemDurumu.KontrolBekliyor, "İlk başvuru / bekleme başlangıcı ve M07 süresi boş");
        if (k.Durum != PuanKalemDurumu.Hesaplandi)
            return k;
        var beyanSure = BeyanSuresi(_g.Basvuru.M07_Yil, _g.Basvuru.M07_Ay, _g.Basvuru.M07_Gun);
        k.Girdi = $"Bekleme (beyan) {beyanSure}";
        _bilgiler.Add("İlk başvuru / bekleme başlangıç tarihi yok; M07 beyan süresi ile hesaplandı");
        return YilaPuan(k, beyanSure, Constants.BentH_BeklemeYilPuan);
    }

    private PuanKalemSonucu Es()
    {
        var k = YeniKalem("d");
        var mh = _g.Basvuru.M08_MedeniHal;
        if (mh is null)
            return k.Bekle(PuanKalemDurumu.KontrolBekliyor, "Medeni hal boş");
        k.Girdi = mh.ToString()!;
        return SonucVer(k, mh == MedeniHal.Evli ? Constants.BentD_EsPuan : 0m);
    }

    private static string BosVeya(int? v) => v is null ? "boş" : v.Value.ToString();

    private DateOnly? CocukRef(PuanKalemSonucu k)
    {
        var y = Politika(k, Constants.PolitikaCocukYasReferans);
        if (y == Constants.CocukYasHesabaEsas)
            return _ref;
        if (y == Constants.CocukYasBeyanname)
        {
            if (_g.Basvuru.BeyannameTarihi is null)
                k.Bekle(PuanKalemDurumu.KontrolBekliyor, "Beyanname tarihi yok");
            return _g.Basvuru.BeyannameTarihi;
        }
        return null;
    }

    private PuanKalemSonucu Cocuklar()
    {
        var k = YeniKalem("e");
        var beyan = _g.Basvuru.M14_CocukSayisi;
        var cocuklar = _g.AileFertleri.Where(f => f.Yakinlik == Yakinlik.Cocuk).ToList();
        if (beyan is null)
            k.Bekle(PuanKalemDurumu.KontrolBekliyor, "Çocuk sayısı boş");
        if (cocuklar.Count == 0)
        {
            if (beyan is null)
                return k; // yukarıda KontrolBekliyor
            if (beyan == 0)
            {
                k.Girdi = "Çocuk kaydı yok";
                return SonucVer(k, 0m);
            }
            // Tolerans: aile kaydı yoksa beyan sayısı ile (en çok 2)
            _uyarilar.Add($"Madde 14: {beyan} çocuk beyan edildi, fert kaydı yok; beyan ile hesaplandı");
            k.Girdi = $"Beyan çocuk {beyan} (kayıt yok)";
            return SonucVer(k, Constants.BentE_CocukPuan * Math.Min(beyan.Value, Constants.CocukPuanUstSiniri));
        }
        var refT = CocukRef(k);
        var uygun = 0;
        foreach (var c in cocuklar)
        {
            if (refT is null) break;
            var (sonuc, neden) = Uygunluk.Cocuk(c, refT, _g.Belgeler);
            var ad = c.AdSoyad ?? c.FertId;
            k.Notlar.Add($"{ad}: {sonuc} – {neden}");
            if (sonuc == UygunlukSonucu.Inceleme)
                k.Bekle(PuanKalemDurumu.Inceleme, $"{ad}: incelenmeli");
            if (sonuc == UygunlukSonucu.Uygun)
                uygun++;
        }
        if (refT is not null)
        {
            k.Girdi = $"Uygun çocuk {uygun} / kayıtlı {cocuklar.Count} / beyan {BosVeya(beyan)}";
            if (beyan is not null && beyan != uygun)
                _uyarilar.Add($"KONTROL GEREKLİ – Madde 14: beyan {beyan}, dipnot 3'e göre uygun {uygun}");
        }
        return SonucVer(k, Constants.BentE_CocukPuan * Math.Min(uygun, Constants.CocukPuanUstSiniri));
    }

    private PuanKalemSonucu Aile()
    {
        var k = YeniKalem("f");
        var beyan = _g.Basvuru.M15_AileFerdiSayisi;
        var fertler = _g.AileFertleri
            .Where(f => f.Yakinlik is Yakinlik.Anne or Yakinlik.Baba or Yakinlik.Diger).ToList();
        if (beyan is null)
            k.Bekle(PuanKalemDurumu.KontrolBekliyor, "Aile ferdi sayısı boş");
        if (fertler.Count == 0)
        {
            if (beyan is null)
                return k;
            if (beyan == 0)
            {
                k.Girdi = "Aile ferdi kaydı yok";
                return SonucVer(k, 0m);
            }
            _uyarilar.Add($"Madde 15: {beyan} kişi beyan edildi, madde 21 kaydı yok; beyan ile hesaplandı");
            k.Girdi = $"Beyan aile ferdi {beyan} (kayıt yok)";
            return SonucVer(k, Constants.BentF_AileFerdiPuan * beyan.Value);
        }
        var uygun = 0;
        foreach (var f in fertler)
        {
            var (sonuc, neden) = Uygunluk.Ebeveyn(f);
            var ad = f.AdSoyad ?? f.FertId;
            k.Notlar.Add($"{ad}: {sonuc} – {neden}");
            if (sonuc == UygunlukSonucu.Inceleme)
                k.Bekle(PuanKalemDurumu.Inceleme, $"{ad}: incelenmeli");
            if (sonuc == UygunlukSonucu.Uygun)
                uygun++;
        }
        k.Girdi = $"Uygun {uygun} / kayıtlı {fertler.Count} / beyan {BosVeya(beyan)}";
        if (beyan is not null && beyan != uygun)
            _uyarilar.Add($"KONTROL GEREKLİ – Madde 15: beyan {beyan}, dipnot 4'e göre uygun {uygun}");
        return SonucVer(k, Constants.BentF_AileFerdiPuan * uygun);
    }

    private PuanKalemSonucu Gelir()
    {
        var k = YeniKalem("g");
        if (_g.Basvuru.M20_EsikUstu)
        {
            var beyanIsaret = _g.Basvuru.M20_YillikGelir;
            k.Girdi = beyanIsaret is null
                ? "Eşik üstü işaretlendi (−1)"
                : $"Eşik üstü işaretlendi (−1); beyan {beyanIsaret:N2} TL";
            return SonucVer(k, Constants.BentG_GelirPuan);
        }

        var fertler = _g.AileFertleri.ToDictionary(f => f.FertId);
        decimal toplamC4 = 0, toplamD8 = 0;
        var sorun = false;
        foreach (var g in _g.GelirKalemleri)
        {
            decimal? tutar = g.YillikTutar;
            if (tutar is null && g.AylikNet is { } an && g.TespitYontemi == GelirTespitYontemi.BeyanTarihiAylikX12)
                tutar = an * 12m;
            if (tutar is null)
            {
                k.Bekle(PuanKalemDurumu.KontrolBekliyor, $"{g.GelirId}: yıllık tutar belirlenemedi");
                sorun = true;
                continue;
            }
            if (g.FertId is { } fid && fertler.TryGetValue(fid, out var fert))
            {
                if (fert.BirlikteOturacak != EvetHayir.Evet)
                {
                    if (fert.BirlikteOturacak is null)
                    {
                        k.Bekle(PuanKalemDurumu.Inceleme, $"{g.GelirId}: gelir sahibinin birlikte oturma bilgisi yok");
                        sorun = true;
                    }
                    continue;
                }
            }
            if (g.KimeAit is null)
            {
                k.Bekle(PuanKalemDurumu.KontrolBekliyor, $"{g.GelirId}: gelir sahibi boş");
                sorun = true;
                continue;
            }
            if (g.KimeAit != GelirSahibi.Personel)
                toplamD8 += tutar.Value;
            if (g.KonutKiraGeliri is null || g.Surekli is null)
            {
                k.Bekle(PuanKalemDurumu.Inceleme, $"{g.GelirId}: kira geliri/süreklilik bilgisi yok (Cetvel g)");
                sorun = true;
            }
            else if (g.KonutKiraGeliri == EvetHayir.Hayir && g.Surekli == EvetHayir.Evet)
                toplamC4 += tutar.Value;
        }

        var beyan = _g.Basvuru.M20_YillikGelir;
        if (_g.GelirKalemleri.Count == 0)
        {
            if (beyan is null || beyan == 0)
            {
                k.Girdi = beyan is null
                    ? "Yıllık gelir beyanı boş; 0 kabul edildi"
                    : "Yıllık gelir 0 TL (kalem yok)";
                return SonucVer(k, 0m);
            }
            // Kalem yok: M20 beyanını eşik karşılaştırmasında kullan (puanı bloke etme)
            _uyarilar.Add($"Madde 20: beyan {beyan:N2} TL, gelir kalemi yok; beyan ile (g) hesaplandı");
            toplamC4 = beyan.Value;
            toplamD8 = beyan.Value;
            k.Girdi = $"Beyan {beyan:N2} TL (kalem yok)";
        }
        else if (!sorun)
        {
            k.Girdi = $"Cetvel (g) kapsamı {toplamC4:N2} TL; dipnot 8 kapsamı {toplamD8:N2} TL; " +
                      $"beyan {(beyan is null ? "boş" : $"{beyan:N2} TL")}";
            if (beyan is not null && beyan != toplamD8)
                _uyarilar.Add($"KONTROL GEREKLİ – Madde 20: beyan {beyan:N2} TL, dipnot 8 toplamı {toplamD8:N2} TL");
        }

        if (sorun)
            return k;

        var kapsam = Politika(k, Constants.PolitikaGelirKapsami);
        var tarihY = Politika(k, Constants.PolitikaGelirKatsayiTarihi);
        if (kapsam is null || tarihY is null)
            return k;

        var tarih = tarihY == Constants.KatsayiTarihiHesabaEsas ? _ref : _g.Basvuru.BeyannameTarihi;
        if (tarih is null)
        {
            _uyarilar.Add("Katsayı tarihi için beyanname tarihi yok; Cetvel (g) 0 kabul edildi");
            return SonucVer(k, 0m);
        }

        var uyan = _g.Katsayilar
            .Where(r => r.GecerlilikBaslangic <= tarih
                        && (r.GecerlilikBitis is null || tarih <= r.GecerlilikBitis))
            .ToList();
        if (uyan.Count == 0)
        {
            _uyarilar.Add($"{T(tarih.Value)} için maaş katsayısı yok; Cetvel (g) 0 kabul edildi (Ayarlar'dan ekleyin)");
            return SonucVer(k, 0m);
        }
        if (uyan.Count > 1)
            return k.Bekle(PuanKalemDurumu.Inceleme, $"{T(tarih.Value)} için birden fazla katsayı kaydı var");

        var katsayi = uyan[0].Deger;
        var esik = Constants.GelirEsikGosterge * katsayi;
        var toplam = kapsam == Constants.GelirKapsamiCetvel4G ? toplamC4 : toplamD8;
        k.Girdi += $"; eşik 15.000 × {katsayi} = {esik:N2}";
        return SonucVer(k, toplam > esik ? Constants.BentG_GelirPuan : 0m);
    }

    private PuanKalemSonucu Konut(string bent, Func<Basvuru, EvetHayir?> varFn, Func<Basvuru, int?> adetFn, int maddeNo, decimal carpan)
    {
        var k = YeniKalem(bent);
        var var_ = varFn(_g.Basvuru);
        var adet = adetFn(_g.Basvuru);
        if (var_ is null)
            return k.Bekle(PuanKalemDurumu.KontrolBekliyor, $"Madde {maddeNo} boş");
        if (var_ == EvetHayir.Hayir)
        {
            if (adet is not null && adet != 0)
                return k.Bekle(PuanKalemDurumu.KontrolBekliyor, $"Madde {maddeNo}: 'Hayır' ile birlikte adet {adet} girilmiş");
            k.Girdi = "Yok";
            return SonucVer(k, 0m);
        }
        if (adet is null)
            return k.Bekle(PuanKalemDurumu.KontrolBekliyor, $"Madde {maddeNo}: 'Evet' ama adet boş");
        k.Girdi = $"{adet} konut";
        return SonucVer(k, carpan * adet.Value);
    }

    private PuanKalemSonucu Engelli()
    {
        var k = YeniKalem("k");
        var sayi = 0;
        var m16 = _g.Basvuru.M16_Engelli;
        if (m16 is null)
        {
            m16 = EvetHayir.Hayir;
            _bilgiler.Add("Madde 16 boş; Hayır kabul edildi");
        }
        if (m16 == EvetHayir.Evet)
        {
            var (sonuc, neden) = Uygunluk.EngelRaporu(_g.Belgeler, null);
            k.Notlar.Add($"Personel: {sonuc} – {neden}");
            if (sonuc == UygunlukSonucu.Inceleme)
                k.Bekle(PuanKalemDurumu.KontrolBekliyor, $"Personel: {neden}");
            if (sonuc == UygunlukSonucu.Uygun)
                sayi++;
        }

        var m17 = _g.Basvuru.M17_Var;
        var engelliFertler = _g.AileFertleri.Where(f => f.Engelli == EvetHayir.Evet).ToList();
        if (m17 is null)
        {
            m17 = EvetHayir.Hayir;
            _bilgiler.Add("Madde 17 boş; Hayır kabul edildi");
        }
        if (m17 == EvetHayir.Hayir && engelliFertler.Count > 0)
            k.Bekle(PuanKalemDurumu.KontrolBekliyor, "Madde 17 'Hayır' ama engelli aile ferdi kaydı var");
        else if (m17 == EvetHayir.Evet)
        {
            var refT = engelliFertler.Any(f => f.Yakinlik == Yakinlik.Cocuk) ? CocukRef(k) : null;
            var uygunFert = 0;
            foreach (var f in engelliFertler)
            {
                (UygunlukSonucu, string)? cs = f.Yakinlik == Yakinlik.Cocuk && refT is not null
                    ? Uygunluk.Cocuk(f, refT, _g.Belgeler)
                    : null;
                var sonuc = Uygunluk.EngelliFert(f, _g.Belgeler, cs);
                if (sonuc is null) continue;
                var ad = f.AdSoyad ?? f.FertId;
                k.Notlar.Add($"{ad}: {sonuc.Value.Sonuc} – {sonuc.Value.Neden}");
                if (sonuc.Value.Sonuc == UygunlukSonucu.Inceleme)
                    k.Bekle(PuanKalemDurumu.Inceleme, $"{ad}: {sonuc.Value.Neden}");
                if (sonuc.Value.Sonuc == UygunlukSonucu.Uygun)
                    uygunFert++;
            }
            sayi += uygunFert;
            var beyan = _g.Basvuru.M17_Sayi;
            if (beyan is null)
                k.Bekle(PuanKalemDurumu.KontrolBekliyor, "Madde 17 kişi sayısı boş");
            else if (beyan != engelliFertler.Count)
                _uyarilar.Add($"KONTROL GEREKLİ – Madde 17: beyan {beyan} kişi, engelli kayıtlı {engelliFertler.Count}");
        }
        k.Girdi = $"Uygun engelli kişi {sayi}";
        return SonucVer(k, Constants.BentK_EngelliPuan * sayi);
    }

    private PuanKalemSonucu GaziSehit()
    {
        var k = YeniKalem("l");
        var gazi = _g.Basvuru.M18_Gazi;
        var sehit = _g.Basvuru.M18_SehitYakini;
        if (gazi is null || sehit is null)
        {
            gazi ??= EvetHayir.Hayir;
            sehit ??= EvetHayir.Hayir;
            _bilgiler.Add("Madde 18 boş alanlar Hayır kabul edildi");
        }

        var statuler = new List<string>();
        if (gazi == EvetHayir.Evet)
            statuler.Add("Gazi");

        var yakinliklar = new List<(EvetHayir? Beyan, string Ad)>
        {
            (_g.Basvuru.M19_Es, "Şehit eşi"),
            (_g.Basvuru.M19_Cocuk, "Şehit çocuğu"),
            (_g.Basvuru.M19_Anne, "Şehit annesi"),
            (_g.Basvuru.M19_Baba, "Şehit babası"),
            (_g.Basvuru.M19_Kardes, "Şehit kardeşi"),
        }.Where(x => x.Beyan == EvetHayir.Evet).Select(x => x.Ad).ToList();

        if (sehit == EvetHayir.Evet)
        {
            if (yakinliklar.Count == 0)
                return k.Bekle(PuanKalemDurumu.KontrolBekliyor, "Şehit yakını beyan edildi, madde 19'da yakınlık seçilmedi");
            statuler.AddRange(yakinliklar);
        }
        else if (yakinliklar.Count > 0)
            return k.Bekle(PuanKalemDurumu.KontrolBekliyor, "Madde 18 'şehit yakını değil' ama madde 19'da yakınlık seçili");

        k.Girdi = statuler.Count > 0 ? string.Join(", ", statuler) : "Yok";
        if (statuler.Count == 0)
            return SonucVer(k, 0m);

        bool Dogrulanmis(BelgeTuru tur) =>
            _g.Belgeler.Any(b => b.BelgeTuru == tur && b.DogrulamaDurumu == DogrulamaDurumu.Dogrulandi);

        if (gazi == EvetHayir.Evet && !Dogrulanmis(BelgeTuru.GazilikBelgesi))
            k.Bekle(PuanKalemDurumu.KontrolBekliyor, "Gazilik belgesi doğrulanmadı (dipnot 7)");
        if (sehit == EvetHayir.Evet && !Dogrulanmis(BelgeTuru.SehitYakiniBelgesi))
            k.Bekle(PuanKalemDurumu.KontrolBekliyor, "Şehit yakını belgesi doğrulanmadı (dipnot 7)");

        if (statuler.Count == 1)
            return SonucVer(k, Constants.BentL_GaziSehitPuan);

        var y = Politika(k, Constants.PolitikaSehitGaziSayimi);
        if (y == Constants.SehitGaziHerStatu)
            return SonucVer(k, Constants.BentL_GaziSehitPuan * statuler.Count);
        if (y == Constants.SehitGaziKisiBasi)
            return SonucVer(k, Constants.BentL_GaziSehitPuan);
        return k;
    }

    public PuanSonucu Hesapla()
    {
        // (a) mülga – kalem üretilmez
        if (_g.Basvuru.BeyannameTarihi is null)
            _uyarilar.Add("Beyanname tarihi girilmedi");
        if (!_g.Kontroller.TryGetValue(Constants.BolumMalBildirimi, out var mal) || mal != KontrolDurumu.KontrolEdildi)
            _uyarilar.Add("Mal bildirimi karşılaştırması tamamlanmadı (Yön. Madde 14/1, AK-12)");

        _bilgiler.Add($"Madde 11: {_g.Basvuru.M11_DisiplinCezasi?.ToString() ?? "boş"} – puana etkisi yok");
        _bilgiler.Add($"Madde 12: {_g.Basvuru.M12_Mahkumiyet?.ToString() ?? "boş"} – puana etkisi yok");
        _bilgiler.Add($"Madde 13: {_g.Basvuru.M13_EsKapsamdaCalisiyor?.ToString() ?? "boş"} – puana etkisi yok");

        if (_g.OncekiLojmanKullanimlari.Count > 1)
            _uyarilar.Add($"{_g.OncekiLojmanKullanimlari.Count} ayrı lojman kullanım dönemi var; bekleme başlangıcı için inceleme gerekli (dipnot 2, AK-03)");

        var kalemler = new List<PuanKalemSonucu>
        {
            Hizmet(), Lojman(), Es(), Cocuklar(), Aile(), Gelir(), Bekleme(),
            Konut("i", b => b.M09_Var, b => b.M09_Adet, 9, Constants.BentI_YerelKonutPuan),
            Konut("j", b => b.M10_Var, b => b.M10_Adet, 10, Constants.BentJ_DigerKonutPuan),
            Engelli(), GaziSehit(),
        };
        kalemler = kalemler.OrderBy(k => k.Bent, StringComparer.Ordinal).ToList();

        var hepsi = kalemler.All(k => k.Durum == PuanKalemDurumu.Hesaplandi);
        var yuv = PolVeyaOnerilen(Constants.PolitikaYuvarlama);
        decimal? toplam;
        HesaplamaDurumu durum;
        if (hepsi && yuv is not null)
        {
            var sum = kalemler.Sum(k => k.Puan!.Value);
            toplam = SureHesap.Yuvarla(sum, yuv);
            // Önerilen (doğrulanmamış) politika kullanıldıysa kesin değil; toplam yine üretilir
            durum = _geciciPolitikalar.Count == 0
                ? HesaplamaDurumu.Kesin
                : HesaplamaDurumu.KesinDegil;
        }
        else
        {
            toplam = null;
            durum = HesaplamaDurumu.KesinDegil;
            if (hepsi && yuv is null)
                _uyarilar.Add("YUVARLAMA politikası doğrulanmadığı için toplam kesinleşmedi (AK-02)");
        }

        return new PuanSonucu
        {
            BasvuruId = _g.Basvuru.BasvuruId,
            HesabaEsasTarih = _ref,
            Kalemler = kalemler,
            Uyarilar = _uyarilar,
            Bilgiler = _bilgiler,
            Toplam = toplam,
            Durum = durum,
            Politikalar = _g.Politikalar,
        };
    }

    public static PuanSonucu Hesapla(BasvuruHesapGirdi girdi) => new PuanHesaplayici(girdi).Hesapla();
}
