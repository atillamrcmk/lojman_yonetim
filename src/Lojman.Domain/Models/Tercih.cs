namespace Lojman.Domain.Models;

public sealed class Tercih
{
    public string TercihId { get; set; } = "";
    public string BasvuruId { get; set; } = "";
    public int SiraNo { get; set; }
    public string? Semt { get; set; }
    public decimal? BrutAlanM2 { get; set; }
    public string? OdaSayisi { get; set; }
}
