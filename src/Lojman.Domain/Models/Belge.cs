namespace Lojman.Domain.Models;

public sealed class Belge
{
    public string BelgeId { get; set; } = "";
    public string BasvuruId { get; set; } = "";
    public string? FertId { get; set; }
    public string? OncekiBelgeId { get; set; }
    public BelgeTuru BelgeTuru { get; set; }
    public string? TarihSayi { get; set; }
    public string? Veren { get; set; }
    public int? EngelOrani { get; set; }
    public DateOnly? IbrazTarihi { get; set; }
    public DogrulamaDurumu DogrulamaDurumu { get; set; } = DogrulamaDurumu.Dogrulanmadi;
    public string? Dogrulayan { get; set; }
    public DateTime? DogrulamaZamani { get; set; }
    public string? Aciklama { get; set; }
}
