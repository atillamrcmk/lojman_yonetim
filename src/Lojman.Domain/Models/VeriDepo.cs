namespace Lojman.Domain.Models;

/// <summary>Uygulama veri deposunun aggregate kökü.</summary>
public sealed class VeriDepo
{
    public List<Personel> Personeller { get; set; } = new();
    public List<Basvuru> Basvurular { get; set; } = new();
    public List<AileFerdi> AileFertleri { get; set; } = new();
    public List<HizmetDonemi> HizmetDonemleri { get; set; } = new();
    public List<OncekiLojmanKullanimi> OncekiLojmanKullanimlari { get; set; } = new();
    public List<BeklemeSureci> BeklemeSurecleri { get; set; } = new();
    public List<BeklemeOlayi> BeklemeOlaylari { get; set; } = new();
    public List<Belge> Belgeler { get; set; } = new();
    public List<GelirKalemi> GelirKalemleri { get; set; } = new();
    public List<KonutBeyani> KonutBeyanlari { get; set; } = new();
    public List<Tercih> Tercihler { get; set; } = new();
    public List<Hesaplama> Hesaplamalar { get; set; } = new();
    public List<PuanKalemi> PuanKalemleri { get; set; } = new();
    public List<Katsayi> Katsayilar { get; set; } = new();
    public List<Politika> Politikalar { get; set; } = new();
    public List<AcikKonu> AcikKonular { get; set; } = new();
    public List<LojmanBolge> Bolgeler { get; set; } = new();
    public List<Blok> Bloklar { get; set; } = new();
    public List<Daire> Daireler { get; set; } = new();
    public List<Tahsis> Tahsisler { get; set; } = new();
    public List<Oturum> Oturumlar { get; set; } = new();
    public List<SiraCetveli> SiraCetvelleri { get; set; } = new();
    public List<SiraCetveliSatiri> SiraCetveliSatirlari { get; set; } = new();
    public List<Aktarim> Aktarimlar { get; set; } = new();
    public List<GecmisPuanKaydi> GecmisPuanlar { get; set; } = new();
    public List<IslemGecmisi> IslemGecmisi { get; set; } = new();
    public List<SistemBilgisi> SistemBilgileri { get; set; } = new();

    public static VeriDepo BosOlustur()
    {
        var depo = new VeriDepo();
        foreach (var (kod, aciklama, secenekler, ak) in Constants.Politikalar)
        {
            depo.Politikalar.Add(new Politika
            {
                PolitikaKodu = kod,
                Aciklama = aciklama,
                Secenekler = string.Join("|", secenekler),
                AcikKonu = ak,
                Durum = PolitikaDurumu.Dogrulanmadi,
            });
        }
        foreach (var (kod, baslik) in Constants.AcikKonular)
        {
            depo.AcikKonular.Add(new AcikKonu
            {
                KonuKodu = kod,
                Baslik = baslik,
                Durum = AcikKonuDurumu.Acik,
            });
        }
        depo.SistemBilgileri.Add(new SistemBilgisi { Anahtar = "SemaSurumu", Deger = "2" });
        return depo;
    }
}
