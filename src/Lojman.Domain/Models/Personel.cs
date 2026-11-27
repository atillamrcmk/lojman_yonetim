namespace Lojman.Domain.Models;

public sealed class Personel
{
    public string PersonelId { get; set; } = "";
    public string SicilNo { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public PersonelDurumu Durum { get; set; } = PersonelDurumu.Aktif;
    public DateTime KayitZamani { get; set; }
    public string? Notlar { get; set; }
}
