using Lojman.Domain;
using Lojman.Domain.Models;

namespace Lojman.Application.Scoring;

/// <summary>Dipnot 3, 4, 5, 6 kişi uygunluğu. Eksik bilgi ≠ uygun değil.</summary>
public static class Uygunluk
{
    private static bool DogrulanmisBelge(IEnumerable<Belge> belgeler, string? fertId, BelgeTuru tur) =>
        belgeler.Any(b => b.FertId == fertId && b.BelgeTuru == tur && b.DogrulamaDurumu == DogrulamaDurumu.Dogrulandi);

    public static (UygunlukSonucu Sonuc, string Neden) Cocuk(
        AileFerdi fert, DateOnly? referansTarih, IReadOnlyList<Belge> belgeler)
    {
        if (fert.DogumTarihi is not { } dogum)
            return (UygunlukSonucu.Inceleme, "Doğum tarihi yok");
        if (referansTarih is not { } refT)
            return (UygunlukSonucu.Inceleme, "Yaş referans tarihi yok");

        var y = SureHesap.Yas(dogum, refT);
        var ogrenim = fert.OgrenimDurumu;
        var sgk = fert.SosyalGuvenlikKaydi;
        var medeni = fert.MedeniHal;
        var cins = fert.Cinsiyet;
        var malul = fert.Malul;

        if (ogrenim == OgrenimDurumu.Orta && y < 19)
            return (UygunlukSonucu.Uygun, $"Dipnot 3/a: orta öğrenimde, {y} yaşında");
        if (ogrenim == OgrenimDurumu.Yuksek && y < 25)
            return (UygunlukSonucu.Uygun, $"Dipnot 3/a: yüksek öğrenimde, {y} yaşında");
        if (cins == Cinsiyet.Kadin && sgk == EvetHayir.Hayir && medeni == MedeniHal.Bekar && y < 25)
            return (UygunlukSonucu.Uygun, $"Dipnot 3/b: SGK kaydı yok, evlenmemiş kız çocuğu, {y} yaşında");
        if (malul == EvetHayir.Evet)
        {
            if (DogrulanmisBelge(belgeler, fert.FertId, BelgeTuru.MalullukBelgesi))
                return (UygunlukSonucu.Uygun, "Dipnot 3/c: malullüğü nedeniyle çalışamıyor (belge doğrulandı)");
            return (UygunlukSonucu.Inceleme, "Malul beyan edildi, malullük belgesi doğrulanmadı");
        }

        var eksik = new List<string>();
        if (y < 25 && ogrenim is null)
            eksik.Add("öğrenim durumu");
        if (y < 25 && cins != Cinsiyet.Erkek && sgk != EvetHayir.Evet && medeni != MedeniHal.Evli)
        {
            if (cins is null) eksik.Add("cinsiyet");
            if (sgk is null) eksik.Add("sosyal güvenlik kaydı");
            if (medeni is null) eksik.Add("medeni hal");
        }
        if (malul is null)
            eksik.Add("malullük durumu");
        if (eksik.Count > 0)
            return (UygunlukSonucu.Inceleme, "Eksik bilgi: " + string.Join(", ", eksik));
        if (y < 19 && ogrenim is OgrenimDurumu.Yok or OgrenimDurumu.Ilk)
            return (UygunlukSonucu.Inceleme, $"{y} yaşında, orta/yüksek öğrenimde değil; dipnot 3'te açıkça sayılmamış (AK-05)");
        return (UygunlukSonucu.UygunDegil, $"Dipnot 3 koşullarından hiçbiri sağlanmıyor ({y} yaşında)");
    }

    public static (UygunlukSonucu Sonuc, string Neden) Ebeveyn(AileFerdi fert)
    {
        if (fert.Yakinlik is not (Yakinlik.Anne or Yakinlik.Baba))
            return (UygunlukSonucu.Inceleme, "Anne/baba dışındaki aile ferdi formda sayılmıyor (AK-14)");
        if (fert.KanunenBakmaklaYukumlu == EvetHayir.Hayir)
            return (UygunlukSonucu.UygunDegil, "Kanunen bakmakla yükümlü değil");
        if (fert.SosyalGuvenlikKaydi == EvetHayir.Evet)
            return (UygunlukSonucu.UygunDegil, "Sosyal güvenlik kuruluşuna tabi");
        if (fert.BirlikteOturacak == EvetHayir.Hayir)
            return (UygunlukSonucu.UygunDegil, "Konutta birlikte kalmayacak");
        var eksik = new List<string>();
        if (fert.SosyalGuvenlikKaydi is null) eksik.Add("sosyal güvenlik kaydı");
        if (fert.BirlikteOturacak is null) eksik.Add("birlikte oturma");
        if (eksik.Count > 0)
            return (UygunlukSonucu.Inceleme, "Eksik bilgi: " + string.Join(", ", eksik));
        return (UygunlukSonucu.Uygun, "Dipnot 4: SGK kaydı yok ve birlikte kalacak");
    }

    public static (UygunlukSonucu Sonuc, string Neden) EngelRaporu(IReadOnlyList<Belge> belgeler, string? fertId)
    {
        var raporlar = belgeler.Where(b => b.FertId == fertId && b.BelgeTuru == BelgeTuru.EngelliRaporu).ToList();
        if (raporlar.Count == 0)
            return (UygunlukSonucu.Inceleme, "Engelli raporu kaydı yok");
        var dogrulanan = raporlar.Where(b => b.DogrulamaDurumu == DogrulamaDurumu.Dogrulandi).ToList();
        if (dogrulanan.Count == 0)
            return (UygunlukSonucu.Inceleme, "Engelli raporu doğrulanmadı");
        var oranlar = dogrulanan.Where(b => b.EngelOrani is not null).Select(b => b.EngelOrani!.Value).ToList();
        if (oranlar.Count == 0)
            return (UygunlukSonucu.Inceleme, "Raporda engel oranı girilmedi");
        if (oranlar.Max() >= Constants.EngellilikAsgariOran)
            return (UygunlukSonucu.Uygun, $"Doğrulanmış rapor, %{oranlar.Max()}");
        return (UygunlukSonucu.UygunDegil, $"Rapordaki oran %{oranlar.Max()}, %40'ın altında");
    }

    public static (UygunlukSonucu Sonuc, string Neden)? EngelliFert(
        AileFerdi fert, IReadOnlyList<Belge> belgeler, (UygunlukSonucu Sonuc, string Neden)? cocukSonucu = null)
    {
        if (fert.Engelli != EvetHayir.Evet)
            return null;
        if (fert.BirlikteOturacak == EvetHayir.Hayir)
            return (UygunlukSonucu.UygunDegil, "Konutta birlikte oturmayacak");
        if (fert.BirlikteOturacak is null)
            return (UygunlukSonucu.Inceleme, "Birlikte oturma bilgisi yok");
        if (fert.Yakinlik == Yakinlik.Cocuk)
        {
            if (cocukSonucu is null || cocukSonucu.Value.Sonuc != UygunlukSonucu.Uygun)
                return (UygunlukSonucu.Inceleme, "Çocuğun bakmakla yükümlülük (dipnot 3) sonucu uygun değil veya belirsiz");
        }
        else if (fert.Yakinlik != Yakinlik.Es)
        {
            if (fert.KanunenBakmaklaYukumlu is null)
                return (UygunlukSonucu.Inceleme, "Kanunen bakmakla yükümlülük bilgisi yok");
            if (fert.KanunenBakmaklaYukumlu == EvetHayir.Hayir)
                return (UygunlukSonucu.UygunDegil, "Kanunen bakmakla yükümlü değil");
        }
        return EngelRaporu(belgeler, fert.FertId);
    }
}
