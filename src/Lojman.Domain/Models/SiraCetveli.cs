namespace Lojman.Domain.Models;

public sealed class SiraCetveli
{
    public string CetvelId { get; set; } = "";
    public int DegerlendirmeYili { get; set; }
    public DateTime OlusturmaZamani { get; set; }
    public SiraCetveliDurumu Durum { get; set; } = SiraCetveliDurumu.Taslak;
    public string? Aciklama { get; set; }
    public List<SiraCetveliSatiri> Satirlar { get; set; } = new();
}

public sealed class SiraCetveliSatiri
{
    public string CetvelId { get; set; } = "";
    public int Sira { get; set; }
    /// <summary>Görüntü / çok yıllı özet için (Excel satırında zorunlu değil).</summary>
    public int DegerlendirmeYili { get; set; }
    public string PersonelId { get; set; } = "";
    public string BasvuruId { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public string? Unvan { get; set; }
    public string? GorevYeri { get; set; }
    public MedeniHal? MedeniHal { get; set; }
    public int? CocukSayisi { get; set; }
    public string? HizmetSuresi { get; set; }
    public string? BeklemeSuresi { get; set; }
    public string? IlkBasvuruTarihi { get; set; }
    public decimal? ToplamPuan { get; set; }
    public string Durum { get; set; } = "";
    public string? Not { get; set; }

    /// <summary>Madde 9: eşit puan ve hizmette ad çekme gerekir; kura sonucu üretilmez.</summary>
    public bool AdCekmeGerekli { get; set; }
}
