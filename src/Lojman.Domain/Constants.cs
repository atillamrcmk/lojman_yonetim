namespace Lojman.Domain;

public static class Constants
{
    public const int GelirEsikGosterge = 15_000;
    public const int CocukPuanUstSiniri = 2;
    public const int EngellilikAsgariOran = 40;
    public const int Madde9OncekiOturmaYilSiniri = 5;

    public const decimal BentB_YilPuan = 5m;
    public const decimal BentC_YilPuan = -3m;
    public const decimal BentD_EsPuan = 6m;
    public const decimal BentE_CocukPuan = 3m;
    public const decimal BentF_AileFerdiPuan = 1m;
    public const decimal BentG_GelirPuan = -1m;
    public const decimal BentH_BeklemeYilPuan = 1m;
    public const decimal BentI_YerelKonutPuan = -15m;
    public const decimal BentJ_DigerKonutPuan = -10m;
    public const decimal BentK_EngelliPuan = 40m;
    public const decimal BentL_GaziSehitPuan = 40m;

    public static readonly string[] CetvelBentleri = { "b", "c", "d", "e", "f", "g", "h", "i", "j", "k", "l" };

    public const string PolitikaOranlama = "ORANLAMA";
    public const string PolitikaYuvarlama = "YUVARLAMA";
    public const string PolitikaSureHesap = "SURE_HESAP";
    public const string PolitikaGelirKapsami = "GELIR_KAPSAMI";
    public const string PolitikaGelirKatsayiTarihi = "GELIR_KATSAYI_TARIHI";
    public const string PolitikaCocukYasReferans = "COCUK_YAS_REFERANS";
    public const string PolitikaSehitGaziSayimi = "SEHIT_GAZI_SAYIMI";

    public const string OranlamaAy12Gun360 = "AY12_GUN360";
    public const string OranlamaAy12Gun365 = "AY12_GUN365";
    public const string YuvarlamaYok = "YOK";
    public const string YuvarlamaIkiHane = "IKI_HANE";
    public const string YuvarlamaUcHane = "UC_HANE";
    public const string SureTakvimBitisHaric = "TAKVIM_BITIS_HARIC";
    public const string SureTakvimBitisDahil = "TAKVIM_BITIS_DAHIL";
    public const string GelirKapsamiCetvel4G = "CETVEL4_G";
    public const string GelirKapsamiDipnot8 = "BEYANNAME_DIPNOT8";
    public const string KatsayiTarihiBeyanname = "BEYANNAME_TARIHI";
    public const string KatsayiTarihiHesabaEsas = "HESABA_ESAS_TARIH";
    public const string CocukYasHesabaEsas = "HESABA_ESAS_TARIH";
    public const string CocukYasBeyanname = "BEYANNAME_TARIHI";
    public const string SehitGaziHerStatu = "HER_STATU_ICIN";
    public const string SehitGaziKisiBasi = "KISI_BASI_BIR_KEZ";

    public const string BolumKimlikIletisim = "KIMLIK_ILETISIM";
    public const string BolumMalBildirimi = "MAL_BILDIRIMI";
    public const string BolumImzaTasdik = "IMZA_TASDIK";

    public static readonly string[] KontrolBolumleri =
    {
        BolumKimlikIletisim,
        "M05", "M06", "M07", "M08", "M09", "M10", "M11", "M12", "M13",
        "M14", "M15", "M16", "M17", "M18", "M19", "M20", "M21", "M22",
        BolumMalBildirimi, BolumImzaTasdik
    };

    public static readonly IReadOnlyList<(string Kod, string Aciklama, string[] Secenekler, string AcikKonu)> Politikalar =
    [
        (PolitikaSureHesap, "Dönemlerden yıl/ay/gün hesabı ve dönemlerin toplanması",
            [SureTakvimBitisHaric, SureTakvimBitisDahil], "AK-10"),
        (PolitikaOranlama, "(b), (c), (h) bentlerinde ay ve gün bakiyelerinin oranlanması (Cetvel NOT 1)",
            [OranlamaAy12Gun360, OranlamaAy12Gun365], "AK-01"),
        (PolitikaYuvarlama, "Kalem ve toplam puanın yuvarlanması",
            [YuvarlamaYok, YuvarlamaIkiHane, YuvarlamaUcHane], "AK-02"),
        (PolitikaCocukYasReferans, "Dipnot 3 yaş sınırlarının hangi tarihe göre uygulanacağı",
            [CocukYasHesabaEsas, CocukYasBeyanname], "AK-05"),
        (PolitikaGelirKapsami, "Cetvel (g) için hangi gelirlerin toplanacağı",
            [GelirKapsamiCetvel4G, GelirKapsamiDipnot8], "AK-04"),
        (PolitikaGelirKatsayiTarihi, "Gelir eşiğinde kullanılacak memur maaş katsayısının tarihi",
            [KatsayiTarihiBeyanname, KatsayiTarihiHesabaEsas], "AK-04"),
        (PolitikaSehitGaziSayimi, "Cetvel (l): birden çok statüde 40 puanın sayımı",
            [SehitGaziHerStatu, SehitGaziKisiBasi], "AK-06"),
    ];

    /// <summary>
    /// Doğrulanmamış politikalarda hesaplamayı sürdürmek için önerilen yöntemler
    /// (liste karşılaştırması / AY12_GUN360 ile uyumlu). Cetvel kuralı değildir.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> OnerilenPolitikalar =
        new Dictionary<string, string>
        {
            [PolitikaSureHesap] = SureTakvimBitisHaric,
            [PolitikaOranlama] = OranlamaAy12Gun360,
            [PolitikaYuvarlama] = YuvarlamaIkiHane,
            [PolitikaCocukYasReferans] = CocukYasHesabaEsas,
            [PolitikaGelirKapsami] = GelirKapsamiCetvel4G,
            [PolitikaGelirKatsayiTarihi] = KatsayiTarihiHesabaEsas,
            [PolitikaSehitGaziSayimi] = SehitGaziKisiBasi,
        };

    public static readonly IReadOnlyList<(string Kod, string Baslik)> AcikKonular =
    [
        ("AK-00", "Kaynak metninin güncelliği"),
        ("AK-01", "Ay ve gün bakiyelerinin oranlanması"),
        ("AK-02", "Yuvarlama"),
        ("AK-03", "Önceki lojman kullanımı ve bekleme başlangıcı"),
        ("AK-04", "Gelir kapsamı ve eşik"),
        ("AK-05", "Çocukların uygunluğu ve yaş referans tarihi"),
        ("AK-06", "Gazilik ve şehit yakınlığının sayımı"),
        ("AK-07", "11 ve 12 numaralı beyanların sonucu"),
        ("AK-08", "13 numaralı beyan (eşin kapsamdaki kurumda çalışması)"),
        ("AK-09", "Hesaba esas tarih"),
        ("AK-10", "Dönemden süre hesabı"),
        ("AK-11", "Bekleme sürecini etkileyebilecek olaylar"),
        ("AK-12", "Mal bildirimi karşılaştırması"),
        ("AK-13", "Durum değişikliği beyannamesi"),
        ("AK-14", "Form madde 15 ile Cetvel (f) kapsamı"),
        ("AK-15", "Eşit puanda sıralama"),
    ];
}
