namespace Lojman.Domain.Models;

/// <summary>
/// Yıllık beyanname. (5) Sayılı Cetvel madde 1–22 alanları + tarihler.
/// </summary>
public sealed class Basvuru
{
    public string BasvuruId { get; set; } = "";
    public string PersonelId { get; set; } = "";
    public string BeklemeSureciId { get; set; } = "";
    public int DegerlendirmeYili { get; set; }
    public BasvuruTuru BasvuruTuru { get; set; } = BasvuruTuru.Ilk;
    public KayitTuru KayitTuru { get; set; } = KayitTuru.Canli;
    public string? OncekiBasvuruId { get; set; }
    public DateOnly? BeyannameTarihi { get; set; }
    public DateOnly? HesabaEsasTarih { get; set; }
    public BasvuruDurumu Durum { get; set; } = BasvuruDurumu.Taslak;
    public string? Onaylayan { get; set; }
    public DateTime? OnayZamani { get; set; }
    public DateTime KayitZamani { get; set; }

    // Madde 1–4
    public string? M01_AdSoyad { get; set; }
    public string? M02_SicilNo { get; set; }
    public string? M03_GorevUnvani { get; set; }
    public string? M04_GorevYeri { get; set; }
    public string? CepTelefonu { get; set; }
    public string? IsTelefonu { get; set; }
    public string? EvAdresi { get; set; }
    public string? Telefon { get; set; }

    // Madde 5 – hizmet süresi beyanı
    public int? M05_Yil { get; set; }
    public int? M05_Ay { get; set; }
    public int? M05_Gun { get; set; }
    public string? M05_SureMetni { get; set; }

    // Madde 6 – önceki lojman
    public int? M06_Yil { get; set; }
    public int? M06_Ay { get; set; }
    public int? M06_Gun { get; set; }
    public string? M06_SureMetni { get; set; }

    // Madde 7 – bekleme
    public int? M07_Yil { get; set; }
    public int? M07_Ay { get; set; }
    public int? M07_Gun { get; set; }
    public string? M07_SureMetni { get; set; }

    // Madde 8
    public MedeniHal? M08_MedeniHal { get; set; }

    // Madde 9 – yerel konut
    public EvetHayir? M09_Var { get; set; }
    public int? M09_Adet { get; set; }

    // Madde 10 – diğer konut
    public EvetHayir? M10_Var { get; set; }
    public int? M10_Adet { get; set; }

    // Madde 11–13 – puan etkisi yok
    public EvetHayir? M11_DisiplinCezasi { get; set; }
    public EvetHayir? M12_Mahkumiyet { get; set; }
    public EvetHayir? M13_EsKapsamdaCalisiyor { get; set; }

    // Madde 14–15
    public int? M14_CocukSayisi { get; set; }
    public int? M15_AileFerdiSayisi { get; set; }

    // Madde 16–17 engel
    public EvetHayir? M16_Engelli { get; set; }
    public int? M16_EngelOrani { get; set; }
    public EvetHayir? M17_Var { get; set; }
    public int? M17_Sayi { get; set; }

    // Madde 18–19 gazi / şehit
    public EvetHayir? M18_Gazi { get; set; }
    public EvetHayir? M18_SehitYakini { get; set; }
    public EvetHayir? M19_Es { get; set; }
    public EvetHayir? M19_Cocuk { get; set; }
    public EvetHayir? M19_Anne { get; set; }
    public EvetHayir? M19_Baba { get; set; }
    public EvetHayir? M19_Kardes { get; set; }

    // Madde 20 gelir
    public decimal? M20_YillikGelir { get; set; }
    /// <summary>Personel eşiğin üstünde diye işaretlendi; cetvel (g) −1.</summary>
    public bool M20_EsikUstu { get; set; }

    // Madde 22 tercih
    public EvetHayir? M22_BodrumIster { get; set; }

    public string? BeyanSahibi { get; set; }
    public string? TasdikEdenAmir { get; set; }

    public List<BasvuruKontrol> Kontroller { get; set; } = new();
}

public sealed class BasvuruKontrol
{
    public string KontrolId { get; set; } = "";
    public string BasvuruId { get; set; } = "";
    public string Bolum { get; set; } = "";
    public KontrolDurumu Durum { get; set; } = KontrolDurumu.KontrolBekliyor;
    public string? KontrolEden { get; set; }
    public DateTime? KontrolZamani { get; set; }
    public string? Not { get; set; }
}
