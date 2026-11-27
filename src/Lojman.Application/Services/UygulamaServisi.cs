using Lojman.Application.Abstractions;
using Lojman.Domain.Models;

namespace Lojman.Application.Services;

/// <summary>Uygulama kök servisi — alt servisleri bir araya getirir.</summary>
public sealed class UygulamaServisi
{
    public IDataStore Store { get; }
    public BasvuruServisi Basvurular { get; }
    public SiralamaServisi Siralama { get; }
    public LojmanServisi Lojman { get; }
    public AktarimServisi Aktarim { get; }
    public KarsilastirmaServisi Karsilastirma { get; }
    public PolitikaServisi Politikalar { get; }
    public IBackupService? Yedek { get; }
    public IReportService? Rapor { get; }

    public UygulamaServisi(
        IDataStore store,
        IBackupService? yedek = null,
        IReportService? rapor = null)
    {
        Store = store;
        Yedek = yedek;
        Rapor = rapor;
        Politikalar = new PolitikaServisi(store);
        Basvurular = new BasvuruServisi(store, Politikalar);
        Siralama = new SiralamaServisi(store, Basvurular);
        Lojman = new LojmanServisi(store);
        Aktarim = new AktarimServisi(store);
        Karsilastirma = new KarsilastirmaServisi(store);
    }

    public void Ac()
    {
        Store.Yukle();
        if (Store.Depo.Politikalar.Count == 0)
        {
            var bos = VeriDepo.BosOlustur();
            Store.Depo.Politikalar.AddRange(bos.Politikalar);
            Store.Depo.AcikKonular.AddRange(bos.AcikKonular);
            Store.Depo.SistemBilgileri.AddRange(bos.SistemBilgileri);
            Store.Kaydet();
        }
    }

    public void Kaydet() => Store.Kaydet();

    public void BeginUpdate() => Store.BeginUpdate();
    public void EndUpdate() => Store.EndUpdate();

    public string? YedekAl(string? klasor = null) => Yedek?.YedekAl(klasor);

    /// <summary>Tüm başvuruları, personeli, lojman envanterini siler. Önce yedek alır.</summary>
    public void VerileriSifirla(bool onceYedekAl = true) => Store.Sifirla(onceYedekAl);
}
