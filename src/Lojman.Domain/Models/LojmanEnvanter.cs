namespace Lojman.Domain.Models;

public sealed class LojmanBolge
{
    public string BolgeId { get; set; } = "";
    public string Ad { get; set; } = "";
    public string? Il { get; set; }
    public string? Ilce { get; set; }
    public string? Aciklama { get; set; }
}

public sealed class Blok
{
    public string BlokId { get; set; } = "";
    public string BolgeId { get; set; } = "";
    public string Ad { get; set; } = "";
    public int? KatSayisi { get; set; }
    public string? Adres { get; set; }
}

public sealed class Daire
{
    public string DaireId { get; set; } = "";
    public string BlokId { get; set; } = "";
    public string KapiNo { get; set; } = "";
    public int? Kat { get; set; }
    public string? OdaSayisi { get; set; }
    public decimal? BrutAlanM2 { get; set; }
    public KonutTuru KonutTuru { get; set; } = KonutTuru.SiraTahsisli;
    public DaireDurumu Durum { get; set; } = DaireDurumu.Bos;
    public bool Bodrum { get; set; }
}

public sealed class Tahsis
{
    public string TahsisId { get; set; } = "";
    public string DaireId { get; set; } = "";
    public string PersonelId { get; set; } = "";
    public string? BasvuruId { get; set; }
    public DateOnly TahsisTarihi { get; set; }
    public DateOnly? TebligTarihi { get; set; }
    /// <summary>Azami oturma bitişi (giriş + 5 yıl; Yön. Madde 9/4).</summary>
    public DateOnly? PlanlananCikisTarihi { get; set; }
    public TahsisDurumu Durum { get; set; } = TahsisDurumu.Aktif;
    public string? KararNo { get; set; }
    public string? Aciklama { get; set; }
}

public sealed class Oturum
{
    public string OturumId { get; set; } = "";
    public string TahsisId { get; set; } = "";
    public string DaireId { get; set; } = "";
    public string PersonelId { get; set; } = "";
    public DateOnly GirisTarihi { get; set; }
    public DateOnly? CikisTarihi { get; set; }
    public OturumDurumu Durum { get; set; } = OturumDurumu.Aktif;
}
