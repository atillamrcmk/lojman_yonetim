namespace Lojman.Domain.Scoring;

public sealed class PuanKalemSonucu
{
    public string Bent { get; init; } = "";
    public string Aciklama { get; init; } = "";
    public PuanKalemDurumu Durum { get; set; } = PuanKalemDurumu.Hesaplandi;
    public string Girdi { get; set; } = "";
    public decimal? Puan { get; set; }
    public List<string> Notlar { get; } = new();

    private static readonly Dictionary<PuanKalemDurumu, int> Agirlik = new()
    {
        [PuanKalemDurumu.Hesaplandi] = 0,
        [PuanKalemDurumu.KontrolBekliyor] = 1,
        [PuanKalemDurumu.YontemBekliyor] = 2,
        [PuanKalemDurumu.Inceleme] = 3,
    };

    /// <summary>Daha ağır durum korunur; puan silinir.</summary>
    public PuanKalemSonucu Bekle(PuanKalemDurumu durum, string not)
    {
        if (Agirlik[durum] > Agirlik[Durum])
            Durum = durum;
        Notlar.Add(not);
        Puan = null;
        return this;
    }
}

public sealed class PuanSonucu
{
    public string BasvuruId { get; init; } = "";
    public DateOnly HesabaEsasTarih { get; init; }
    public List<PuanKalemSonucu> Kalemler { get; init; } = new();
    public List<string> Uyarilar { get; init; } = new();
    public List<string> Bilgiler { get; init; } = new();
    public decimal? Toplam { get; init; }
    public HesaplamaDurumu Durum { get; init; } = HesaplamaDurumu.KesinDegil;
    public IReadOnlyDictionary<string, string?> Politikalar { get; init; } =
        new Dictionary<string, string?>();

    public PuanKalemSonucu Kalem(string bent) =>
        Kalemler.First(k => k.Bent == bent);
}
