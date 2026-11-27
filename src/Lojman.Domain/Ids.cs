namespace Lojman.Domain;

public static class IdOnEkleri
{
    public const string Personel = "PRS";
    public const string Basvuru = "BSV";
    public const string BeklemeSureci = "BKS";
    public const string HizmetDonemi = "HZM";
    public const string LojmanKullanim = "LJK";
    public const string BeklemeOlayi = "OLY";
    public const string AileFerdi = "FRT";
    public const string Tercih = "TRC";
    public const string Gelir = "GLR";
    public const string Belge = "BLG";
    public const string Kontrol = "KNT";
    public const string Hesaplama = "HSP";
    public const string PuanKalemi = "KLM";
    public const string Katsayi = "KTS";
    public const string Bolge = "BOL";
    public const string Blok = "BLK";
    public const string Daire = "DAI";
    public const string Tahsis = "THS";
    public const string Oturum = "OTR";
    public const string SiraCetveli = "SCT";
    public const string Aktarim = "AKT";
    public const string GecmisPuan = "GPN";
    public const string Islem = "LOG";
}

public static class IdUretici
{
    public static string Yeni(string onek, int sira) =>
        $"{onek}-{sira:D6}";

    public static int SonrakiSira(IEnumerable<string> mevcutlar, string onek)
    {
        var max = 0;
        var prefix = onek + "-";
        foreach (var id in mevcutlar)
        {
            if (id is null || !id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                continue;
            if (int.TryParse(id.AsSpan(prefix.Length), out var n) && n > max)
                max = n;
        }
        return max + 1;
    }
}
