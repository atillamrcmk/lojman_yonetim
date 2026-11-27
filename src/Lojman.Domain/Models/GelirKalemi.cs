namespace Lojman.Domain.Models;

public sealed class GelirKalemi
{
    public string GelirId { get; set; } = "";
    public string BasvuruId { get; set; } = "";
    public GelirSahibi? KimeAit { get; set; }
    public string? FertId { get; set; }
    public string? GelirTuru { get; set; }
    public EvetHayir? KonutKiraGeliri { get; set; }
    public EvetHayir? Surekli { get; set; }
    public decimal? AylikNet { get; set; }
    public decimal? YillikTutar { get; set; }
    public GelirTespitYontemi? TespitYontemi { get; set; }
    public string? Aciklama { get; set; }
}
