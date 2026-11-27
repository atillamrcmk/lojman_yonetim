namespace Lojman.Domain.Models;

public sealed class HizmetDonemi
{
    public string DonemId { get; set; } = "";
    public string PersonelId { get; set; } = "";
    public string? Kurum { get; set; }
    public KapsamDurumu? KapsamDurumu { get; set; }
    public DateOnly? BaslangicTarihi { get; set; }
    public DateOnly? BitisTarihi { get; set; }
    public string? Dayanak { get; set; }
    public DogrulamaDurumu DogrulamaDurumu { get; set; } = DogrulamaDurumu.Dogrulanmadi;
    public DateTime KayitZamani { get; set; }
}
