namespace Lojman.Domain.Models;

public sealed class OncekiLojmanKullanimi
{
    public string KullanimId { get; set; } = "";
    public string PersonelId { get; set; } = "";
    public string? Kurum { get; set; }
    public KapsamDurumu? KapsamDurumu { get; set; }
    public DateOnly? GirisTarihi { get; set; }
    public DateOnly? CikisTarihi { get; set; }
    public string? Dayanak { get; set; }
    public DogrulamaDurumu DogrulamaDurumu { get; set; } = DogrulamaDurumu.Dogrulanmadi;
    public DateTime KayitZamani { get; set; }
}
