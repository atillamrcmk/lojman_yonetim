namespace Lojman.Domain.Models;

public sealed class Politika
{
    public string PolitikaKodu { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public string Secenekler { get; set; } = "";
    public string AcikKonu { get; set; } = "";
    public PolitikaDurumu Durum { get; set; } = PolitikaDurumu.Dogrulanmadi;
    public string? SecilenYontem { get; set; }
    public string? Dayanak { get; set; }
    public string? Dogrulayan { get; set; }
    public DateTime? DogrulamaZamani { get; set; }
}

public sealed class Katsayi
{
    public string KatsayiId { get; set; } = "";
    public DateOnly GecerlilikBaslangic { get; set; }
    public DateOnly? GecerlilikBitis { get; set; }
    public decimal Deger { get; set; }
    public string? Dayanak { get; set; }
    public DateTime KayitZamani { get; set; }
}

public sealed class AcikKonu
{
    public string KonuKodu { get; set; } = "";
    public string Baslik { get; set; } = "";
    public AcikKonuDurumu Durum { get; set; } = AcikKonuDurumu.Acik;
    public string? Karar { get; set; }
    public string? KararDayanagi { get; set; }
}
