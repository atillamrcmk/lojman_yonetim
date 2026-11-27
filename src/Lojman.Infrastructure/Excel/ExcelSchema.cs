namespace Lojman.Infrastructure.Excel;

/// <summary>
/// LojmanVerileri.xlsx sayfa adları ve şema sürümü.
/// Excel sayfa adı en fazla 31 karakter; gerektiğinde kısaltılır.
/// </summary>
public static class ExcelSchema
{
    public const int SemaSurumu = 2;
    public const string SemaSurumuAnahtari = "SemaSurumu";
    public const string DosyaAdi = "LojmanVerileri.xlsx";
    public const string UygulamaKlasoru = "AziziyeLojman";

    public static string VarsayilanVeriYolu =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            UygulamaKlasoru,
            DosyaAdi);

    public static string VarsayilanVeriKlasoru =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            UygulamaKlasoru);

    // Sayfa adları — VeriDepo koleksiyonlarıyla eşleşir (Excel-güvenli kısa adlar)
    public const string SistemBilgileri = "SistemBilgileri";
    public const string Personeller = "Personeller";
    public const string Basvurular = "Basvurular";
    public const string AileFertleri = "AileFertleri";
    public const string HizmetDonemleri = "HizmetDonemleri";
    public const string OncekiLojman = "OncekiLojman"; // OncekiLojmanKullanimlari
    public const string BeklemeSurecleri = "BeklemeSurecleri";
    public const string BeklemeOlaylari = "BeklemeOlaylari";
    public const string Belgeler = "Belgeler";
    public const string Gelirler = "Gelirler"; // GelirKalemleri
    public const string KonutBeyanlari = "KonutBeyanlari";
    public const string Tercihler = "Tercihler";
    public const string Kontroller = "Kontroller";
    public const string Hesaplamalar = "Hesaplamalar";
    public const string PuanKalemleri = "PuanKalemleri";
    public const string Katsayilar = "Katsayilar";
    public const string Politikalar = "Politikalar";
    public const string AcikKonular = "AcikKonular";
    public const string Bolgeler = "Bolgeler"; // LojmanBolge
    public const string Bloklar = "Bloklar";
    public const string Daireler = "Daireler";
    public const string Tahsisler = "Tahsisler";
    public const string Oturumlar = "Oturumlar";
    public const string SiraCetvelleri = "SiraCetvelleri";
    public const string SiraCetveliSatirlari = "SiraCetveliSatirlari";
    public const string Aktarimlar = "Aktarimlar";
    public const string GecmisPuanlar = "GecmisPuanlar";
    public const string IslemGecmisi = "IslemGecmisi";

    public static readonly string[] TumSayfalar =
    [
        SistemBilgileri, Personeller, Basvurular, AileFertleri, HizmetDonemleri,
        OncekiLojman, BeklemeSurecleri, BeklemeOlaylari, Belgeler, Gelirler,
        KonutBeyanlari, Tercihler, Kontroller, Hesaplamalar, PuanKalemleri,
        Katsayilar, Politikalar, AcikKonular, Bolgeler, Bloklar, Daireler,
        Tahsisler, Oturumlar, SiraCetvelleri, SiraCetveliSatirlari, Aktarimlar,
        GecmisPuanlar, IslemGecmisi
    ];
}
