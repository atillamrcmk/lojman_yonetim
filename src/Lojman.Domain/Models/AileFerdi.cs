namespace Lojman.Domain.Models;

public sealed class AileFerdi
{
    public string FertId { get; set; } = "";
    public string BasvuruId { get; set; } = "";
    public string? OncekiFertId { get; set; }
    public Yakinlik Yakinlik { get; set; }
    public string? AdSoyad { get; set; }
    public string? DogumYeri { get; set; }
    public DateOnly? DogumTarihi { get; set; }
    public Cinsiyet? Cinsiyet { get; set; }
    public EvetHayir? BirlikteOturacak { get; set; }
    public EvetHayir? KanunenBakmaklaYukumlu { get; set; }
    public OgrenimDurumu? OgrenimDurumu { get; set; }
    public EvetHayir? SosyalGuvenlikKaydi { get; set; }
    public MedeniHal? MedeniHal { get; set; }
    public EvetHayir? Malul { get; set; }
    public EvetHayir? Engelli { get; set; }
    public int? EngelOrani { get; set; }
    public DogrulamaDurumu DogrulamaDurumu { get; set; } = DogrulamaDurumu.Dogrulanmadi;
}
