namespace Lojman.Domain.Models;

public sealed class Aktarim
{
    public string AktarimId { get; set; } = "";
    public DateTime Zaman { get; set; }
    public string? Kaynak { get; set; }
    public string? Hedef { get; set; }
    public AktarimDurumu Durum { get; set; } = AktarimDurumu.Hazirlandi;
    public int BasariliSayisi { get; set; }
    public int HataliSayisi { get; set; }
    public string? Ozet { get; set; }
}

/// <summary>Eski Excel listelerinden gelen kaynak puan kaydı (karşılaştırma için).</summary>
public sealed class GecmisPuanKaydi
{
    public string KayitId { get; set; } = "";
    public string AktarimId { get; set; } = "";
    public int KaynakYil { get; set; }
    public string? PersonelId { get; set; }
    public string SicilNo { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public decimal? KaynakPuan { get; set; }
    public string? KaynakHizmetMetni { get; set; }
    public string? KaynakSatir { get; set; }
    public string? Aciklama { get; set; }
}

public sealed class IslemGecmisi
{
    public string GunlukId { get; set; } = "";
    public DateTime Zaman { get; set; }
    public string? Kullanici { get; set; }
    public string? Sayfa { get; set; }
    public string? KayitId { get; set; }
    public string? Alan { get; set; }
    public string? EskiDeger { get; set; }
    public string? YeniDeger { get; set; }
    public string? Gerekce { get; set; }
    public string? Dayanak { get; set; }
}

public sealed class SistemBilgisi
{
    public string Anahtar { get; set; } = "";
    public string Deger { get; set; } = "";
}
