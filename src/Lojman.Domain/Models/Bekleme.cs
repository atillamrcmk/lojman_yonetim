namespace Lojman.Domain.Models;

public sealed class BeklemeSureci
{
    public string BeklemeSureciId { get; set; } = "";
    public string PersonelId { get; set; } = "";
    public DateOnly IlkBasvuruTarihi { get; set; }
    public DateOnly? BeklemeBaslangicTarihi { get; set; }
    public string? BaslangicDayanagi { get; set; }
    public string? DayanakBelgeTarihSayisi { get; set; }
    public DogrulamaDurumu BaslangicDogrulamaDurumu { get; set; } = DogrulamaDurumu.Dogrulanmadi;
    public string? BaslangicDogrulayan { get; set; }
    public DateTime? BaslangicDogrulamaZamani { get; set; }
    public DateOnly? OncekiLojmandanCikisTarihi { get; set; }
    public IncelemeDurumu? IncelemeDurumu { get; set; }
    public string? IncelemeNedeni { get; set; }
    public string? IncelemeSonucu { get; set; }
    public SurecDurumu Durum { get; set; } = SurecDurumu.Aktif;
    public DateOnly? KapanisTarihi { get; set; }
    public string? KapanisGerekcesi { get; set; }
    public string? KapanisDayanagi { get; set; }
    public KayitTuru KayitTuru { get; set; } = KayitTuru.Canli;
    public DateTime KayitZamani { get; set; }
}

public sealed class BeklemeOlayi
{
    public string OlayId { get; set; } = "";
    public string BeklemeSureciId { get; set; } = "";
    public BeklemeOlayTuru OlayTuru { get; set; }
    public DateOnly? OlayTarihi { get; set; }
    public string? Aciklama { get; set; }
    public string? Dayanak { get; set; }
    public string? BelgeTarihSayisi { get; set; }
    public string KuralDurumu { get; set; } = "KURAL_DOGRULANMADI";
    public DateTime KayitZamani { get; set; }
}
