using Lojman.Domain;
using Lojman.Domain.Scoring;

namespace Lojman.Application.Scoring;

public sealed class SureHatasi : Exception
{
    public SureHatasi(string mesaj) : base(mesaj) { }
}

public static class SureHesap
{
    public const string GeciciSureYontemi = Constants.SureTakvimBitisHaric;

    public static Sure TakvimFarki(DateOnly bas, DateOnly bit, bool bitisDahil)
    {
        if (bitisDahil)
            bit = bit.AddDays(1);
        if (bit < bas)
            throw new SureHatasi($"Bitiş ({bit:yyyy-MM-dd}) başlangıçtan ({bas:yyyy-MM-dd}) önce");

        var yil = bit.Year - bas.Year;
        var ay = bit.Month - bas.Month;
        var gun = bit.Day - bas.Day;
        if (gun < 0)
        {
            ay -= 1;
            var oncekiAy = bit.Month - 1 == 0 ? 12 : bit.Month - 1;
            var oncekiYil = bit.Month > 1 ? bit.Year : bit.Year - 1;
            gun += DateTime.DaysInMonth(oncekiYil, oncekiAy);
        }
        if (ay < 0)
        {
            yil -= 1;
            ay += 12;
        }
        return new Sure(yil, ay, gun);
    }

    public static Sure DonemlerToplami(IEnumerable<(DateOnly Bas, DateOnly Bit)> donemler, string yontem)
    {
        if (yontem is not (Constants.SureTakvimBitisHaric or Constants.SureTakvimBitisDahil))
            throw new SureHatasi($"Bilinmeyen süre yöntemi: {yontem}");

        var toplam = new Sure();
        var bitisDahil = yontem == Constants.SureTakvimBitisDahil;
        foreach (var (bas, bit) in donemler)
            toplam += TakvimFarki(bas, bit, bitisDahil);
        return toplam;
    }

    public static List<((DateOnly Bas, DateOnly Bit) A, (DateOnly Bas, DateOnly Bit) B)> Cakisanlar(
        IEnumerable<(DateOnly Bas, DateOnly Bit)> donemler)
    {
        var sirali = donemler.OrderBy(d => d.Bas).ThenBy(d => d.Bit).ToList();
        var sonuc = new List<((DateOnly, DateOnly), (DateOnly, DateOnly))>();
        for (var i = 1; i < sirali.Count; i++)
        {
            var onceki = sirali[0];
            for (var j = 1; j < i; j++)
                if (sirali[j].Bit > onceki.Bit)
                    onceki = sirali[j];
            if (sirali[i].Bas < onceki.Bit)
                sonuc.Add((onceki, sirali[i]));
        }
        return sonuc;
    }

    public static decimal YilaOranla(Sure sure, string yontem) => yontem switch
    {
        Constants.OranlamaAy12Gun360 => sure.Yil + sure.Ay / 12m + sure.Gun / 360m,
        Constants.OranlamaAy12Gun365 => sure.Yil + sure.Ay / 12m + sure.Gun / 365m,
        _ => throw new SureHatasi($"Bilinmeyen oranlama yöntemi: {yontem}"),
    };

    public static decimal Yuvarla(decimal deger, string yontem) => yontem switch
    {
        Constants.YuvarlamaYok => deger,
        Constants.YuvarlamaIkiHane => Math.Round(deger, 2, MidpointRounding.AwayFromZero),
        Constants.YuvarlamaUcHane => Math.Round(deger, 3, MidpointRounding.AwayFromZero),
        _ => throw new SureHatasi($"Bilinmeyen yuvarlama yöntemi: {yontem}"),
    };

    public static int Yas(DateOnly dogum, DateOnly tarih)
    {
        var y = tarih.Year - dogum.Year;
        if ((tarih.Month, tarih.Day).CompareTo((dogum.Month, dogum.Day)) < 0)
            y -= 1;
        return y;
    }
}
