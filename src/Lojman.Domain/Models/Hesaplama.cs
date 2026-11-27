namespace Lojman.Domain.Models;

public sealed class Hesaplama
{
    public string HesaplamaId { get; set; } = "";
    public string BasvuruId { get; set; } = "";
    public string PersonelId { get; set; } = "";
    public string BeklemeSureciId { get; set; } = "";
    public int DegerlendirmeYili { get; set; }
    public DateOnly? IlkBasvuruTarihi { get; set; }
    public DateOnly? BeklemeBaslangicTarihi { get; set; }
    public DateOnly? BeyannameTarihi { get; set; }
    public DateOnly? HesabaEsasTarih { get; set; }
    public DateTime HesaplamaZamani { get; set; }
    public string? Hesaplayan { get; set; }
    public string? Gerekce { get; set; }
    public HesaplamaDurumu Durum { get; set; } = HesaplamaDurumu.KesinDegil;
    public decimal? ToplamPuan { get; set; }
    public string? PolitikaOzeti { get; set; }
    public string? Uyarilar { get; set; }
    public List<PuanKalemi> Kalemler { get; set; } = new();
}

public sealed class PuanKalemi
{
    public string KalemId { get; set; } = "";
    public string HesaplamaId { get; set; } = "";
    public string Bent { get; set; } = "";
    public string? Aciklama { get; set; }
    public PuanKalemDurumu Durum { get; set; } = PuanKalemDurumu.KontrolBekliyor;
    public string? Girdi { get; set; }
    public decimal? Puan { get; set; }
    public string? Not { get; set; }
}
