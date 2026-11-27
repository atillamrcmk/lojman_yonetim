namespace Lojman.Domain;

public enum EvetHayir
{
    Evet = 1,
    Hayir = 2
}

public enum MedeniHal
{
    Bekar = 1,
    Evli = 2
}

public enum Yakinlik
{
    Es = 1,
    Cocuk = 2,
    Anne = 3,
    Baba = 4,
    Diger = 5
}

public enum OgrenimDurumu
{
    Yok = 1,
    Ilk = 2,
    Orta = 3,
    Yuksek = 4
}

public enum Cinsiyet
{
    Kadin = 1,
    Erkek = 2
}

public enum DogrulamaDurumu
{
    Dogrulanmadi = 1,
    Dogrulandi = 2,
    Yetersiz = 3
}

public enum KapsamDurumu
{
    Kapsamda = 1,
    KapsamDisi = 2
}

public enum PersonelDurumu
{
    Aktif = 1
}

public enum SurecDurumu
{
    Aktif = 1,
    Kapandi = 2
}

public enum IncelemeDurumu
{
    Gerekli = 1,
    Tamamlandi = 2
}

public enum KayitTuru
{
    Canli = 1,
    GecmisKayit = 2
}

public enum BasvuruTuru
{
    Ilk = 1,
    Yenileme = 2
}

public enum BasvuruDurumu
{
    Taslak = 1,
    Onaylandi = 2,
    Iptal = 3
}

public enum BeklemeOlayTuru
{
    GeriCekme = 1,
    YenilenmeyenYil = 2,
    KurumDegisikligi = 3,
    TahsisTeklifiRed = 4,
    YenidenBasvuru = 5,
    TahsisYapildi = 6,
    Diger = 7
}

public enum BelgeTuru
{
    EngelliRaporu = 1,
    GazilikBelgesi = 2,
    SehitYakiniBelgesi = 3,
    MalullukBelgesi = 4,
    OgrenimBelgesi = 5,
    SgkBelgesi = 6,
    Diger = 7
}

public enum GelirSahibi
{
    Personel = 1,
    Es = 2,
    Cocuk = 3,
    Anne = 4,
    Baba = 5,
    Diger = 6
}

public enum GelirTespitYontemi
{
    BeyanTarihiAylikX12 = 1,
    OncekiYilToplami = 2,
    Diger = 3
}

public enum KontrolDurumu
{
    KontrolBekliyor = 1,
    KontrolEdildi = 2,
    Eksik = 3,
    Hatali = 4
}

public enum HesaplamaDurumu
{
    Kesin = 1,
    KesinDegil = 2
}

public enum PuanKalemDurumu
{
    Hesaplandi = 1,
    KontrolBekliyor = 2,
    YontemBekliyor = 3,
    Inceleme = 4
}

public enum PolitikaDurumu
{
    Dogrulanmadi = 1,
    Dogrulandi = 2
}

public enum AcikKonuDurumu
{
    Acik = 1,
    Kapandi = 2
}

public enum UygunlukSonucu
{
    Uygun = 1,
    UygunDegil = 2,
    Inceleme = 3
}

public enum KonutTuru
{
    OzelTahsisli = 1,
    GorevTahsisli = 2,
    SiraTahsisli = 3,
    HizmetTahsisli = 4
}

public enum DaireDurumu
{
    Bos = 1,
    Tahsisli = 2,
    Bakimda = 3,
    Kapali = 4
}

public enum TahsisDurumu
{
    Aktif = 1,
    Iptal = 2,
    SonaErdi = 3
}

public enum OturumDurumu
{
    Aktif = 1,
    CikisYapildi = 2
}

public enum AktarimDurumu
{
    Hazirlandi = 1,
    Basarili = 2,
    Kismi = 3,
    Basarisiz = 4
}

public enum SiraCetveliDurumu
{
    Taslak = 1,
    Yayinlandi = 2
}
