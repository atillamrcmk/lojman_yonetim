namespace Lojman.Domain.Models;

/// <summary>
/// Madde 9/10 konut beyanının yapılandırılmış özeti (yerel / diğer).
/// </summary>
public sealed class KonutBeyani
{
    public string BasvuruId { get; set; } = "";
    public EvetHayir? YerelKonutVar { get; set; }
    public int? YerelKonutAdet { get; set; }
    public EvetHayir? DigerKonutVar { get; set; }
    public int? DigerKonutAdet { get; set; }
}
