using ClosedXML.Excel;
using Lojman.Domain;
using Lojman.Domain.Models;

namespace Lojman.Infrastructure.Excel;

/// <summary>VeriDepo ↔ Excel sayfa satır dönüşümleri.</summary>
internal static class ExcelEntityIo
{
    private static readonly string[] PersonelHeaders =
        ["PersonelId", "SicilNo", "AdSoyad", "Durum", "KayitZamani", "Notlar"];

    private static readonly string[] BasvuruHeaders =
    [
        "BasvuruId", "PersonelId", "BeklemeSureciId", "DegerlendirmeYili", "BasvuruTuru", "KayitTuru",
        "OncekiBasvuruId", "BeyannameTarihi", "HesabaEsasTarih", "Durum", "Onaylayan", "OnayZamani", "KayitZamani",
        "M01_AdSoyad", "M02_SicilNo", "M03_GorevUnvani", "M04_GorevYeri",
        "CepTelefonu", "IsTelefonu", "EvAdresi", "Telefon",
        "M05_Yil", "M05_Ay", "M05_Gun", "M05_SureMetni",
        "M06_Yil", "M06_Ay", "M06_Gun", "M06_SureMetni",
        "M07_Yil", "M07_Ay", "M07_Gun", "M07_SureMetni",
        "M08_MedeniHal", "M09_Var", "M09_Adet", "M10_Var", "M10_Adet",
        "M11_DisiplinCezasi", "M12_Mahkumiyet", "M13_EsKapsamdaCalisiyor",
        "M14_CocukSayisi", "M15_AileFerdiSayisi",
        "M16_Engelli", "M16_EngelOrani", "M17_Var", "M17_Sayi",
        "M18_Gazi", "M18_SehitYakini",
        "M19_Es", "M19_Cocuk", "M19_Anne", "M19_Baba", "M19_Kardes",
        "M20_YillikGelir", "M20_EsikUstu", "M22_BodrumIster", "BeyanSahibi", "TasdikEdenAmir"
    ];

    public static void WriteAll(XLWorkbook wb, VeriDepo depo)
    {
        WritePersoneller(SheetTable.Create(wb, ExcelSchema.Personeller, PersonelHeaders), depo.Personeller);
        WriteBasvurular(SheetTable.Create(wb, ExcelSchema.Basvurular, BasvuruHeaders), depo.Basvurular);
        WriteAile(SheetTable.Create(wb, ExcelSchema.AileFertleri,
            "FertId", "BasvuruId", "OncekiFertId", "Yakinlik", "AdSoyad", "DogumYeri", "DogumTarihi",
            "Cinsiyet", "BirlikteOturacak", "KanunenBakmaklaYukumlu", "OgrenimDurumu", "SosyalGuvenlikKaydi",
            "MedeniHal", "Malul", "Engelli", "EngelOrani", "DogrulamaDurumu"), depo.AileFertleri);
        WriteHizmet(SheetTable.Create(wb, ExcelSchema.HizmetDonemleri,
            "DonemId", "PersonelId", "Kurum", "KapsamDurumu", "BaslangicTarihi", "BitisTarihi", "Dayanak",
            "DogrulamaDurumu", "KayitZamani"), depo.HizmetDonemleri);
        WriteOnceki(SheetTable.Create(wb, ExcelSchema.OncekiLojman,
            "KullanimId", "PersonelId", "Kurum", "KapsamDurumu", "GirisTarihi", "CikisTarihi", "Dayanak",
            "DogrulamaDurumu", "KayitZamani"), depo.OncekiLojmanKullanimlari);
        WriteBeklemeSurec(SheetTable.Create(wb, ExcelSchema.BeklemeSurecleri,
            "BeklemeSureciId", "PersonelId", "IlkBasvuruTarihi", "BeklemeBaslangicTarihi", "BaslangicDayanagi",
            "DayanakBelgeTarihSayisi", "BaslangicDogrulamaDurumu", "BaslangicDogrulayan", "BaslangicDogrulamaZamani",
            "OncekiLojmandanCikisTarihi", "IncelemeDurumu", "IncelemeNedeni", "IncelemeSonucu", "Durum",
            "KapanisTarihi", "KapanisGerekcesi", "KapanisDayanagi", "KayitTuru", "KayitZamani"), depo.BeklemeSurecleri);
        WriteBeklemeOlay(SheetTable.Create(wb, ExcelSchema.BeklemeOlaylari,
            "OlayId", "BeklemeSureciId", "OlayTuru", "OlayTarihi", "Aciklama", "Dayanak", "BelgeTarihSayisi",
            "KuralDurumu", "KayitZamani"), depo.BeklemeOlaylari);
        WriteBelge(SheetTable.Create(wb, ExcelSchema.Belgeler,
            "BelgeId", "BasvuruId", "FertId", "OncekiBelgeId", "BelgeTuru", "TarihSayi", "Veren", "EngelOrani",
            "IbrazTarihi", "DogrulamaDurumu", "Dogrulayan", "DogrulamaZamani", "Aciklama"), depo.Belgeler);
        WriteGelir(SheetTable.Create(wb, ExcelSchema.Gelirler,
            "GelirId", "BasvuruId", "KimeAit", "FertId", "GelirTuru", "KonutKiraGeliri", "Surekli",
            "AylikNet", "YillikTutar", "TespitYontemi", "Aciklama"), depo.GelirKalemleri);
        WriteKonut(SheetTable.Create(wb, ExcelSchema.KonutBeyanlari,
            "BasvuruId", "YerelKonutVar", "YerelKonutAdet", "DigerKonutVar", "DigerKonutAdet"), depo.KonutBeyanlari);
        WriteTercih(SheetTable.Create(wb, ExcelSchema.Tercihler,
            "TercihId", "BasvuruId", "SiraNo", "Semt", "BrutAlanM2", "OdaSayisi"), depo.Tercihler);
        WriteKontrol(SheetTable.Create(wb, ExcelSchema.Kontroller,
            "KontrolId", "BasvuruId", "Bolum", "Durum", "KontrolEden", "KontrolZamani", "Not"),
            depo.Basvurular.SelectMany(b => b.Kontroller).ToList());
        WriteHesaplama(SheetTable.Create(wb, ExcelSchema.Hesaplamalar,
            "HesaplamaId", "BasvuruId", "PersonelId", "BeklemeSureciId", "DegerlendirmeYili",
            "IlkBasvuruTarihi", "BeklemeBaslangicTarihi", "BeyannameTarihi", "HesabaEsasTarih",
            "HesaplamaZamani", "Hesaplayan", "Gerekce", "Durum", "ToplamPuan", "PolitikaOzeti", "Uyarilar"),
            depo.Hesaplamalar);
        WritePuanKalemi(SheetTable.Create(wb, ExcelSchema.PuanKalemleri,
            "KalemId", "HesaplamaId", "Bent", "Aciklama", "Durum", "Girdi", "Puan", "Not"), depo.PuanKalemleri);
        WriteKatsayi(SheetTable.Create(wb, ExcelSchema.Katsayilar,
            "KatsayiId", "GecerlilikBaslangic", "GecerlilikBitis", "Deger", "Dayanak", "KayitZamani"), depo.Katsayilar);
        WritePolitika(SheetTable.Create(wb, ExcelSchema.Politikalar,
            "PolitikaKodu", "Aciklama", "Secenekler", "AcikKonu", "Durum", "SecilenYontem", "Dayanak",
            "Dogrulayan", "DogrulamaZamani"), depo.Politikalar);
        WriteAcikKonu(SheetTable.Create(wb, ExcelSchema.AcikKonular,
            "KonuKodu", "Baslik", "Durum", "Karar", "KararDayanagi"), depo.AcikKonular);
        WriteBolge(SheetTable.Create(wb, ExcelSchema.Bolgeler,
            "BolgeId", "Ad", "Il", "Ilce", "Aciklama"), depo.Bolgeler);
        WriteBlok(SheetTable.Create(wb, ExcelSchema.Bloklar,
            "BlokId", "BolgeId", "Ad", "KatSayisi", "Adres"), depo.Bloklar);
        WriteDaire(SheetTable.Create(wb, ExcelSchema.Daireler,
            "DaireId", "BlokId", "KapiNo", "Kat", "OdaSayisi", "BrutAlanM2", "KonutTuru", "Durum", "Bodrum"), depo.Daireler);
        WriteTahsis(SheetTable.Create(wb, ExcelSchema.Tahsisler,
            "TahsisId", "DaireId", "PersonelId", "BasvuruId", "TahsisTarihi", "TebligTarihi", "PlanlananCikisTarihi",
            "Durum", "KararNo", "Aciklama"),
            depo.Tahsisler);
        WriteOturum(SheetTable.Create(wb, ExcelSchema.Oturumlar,
            "OturumId", "TahsisId", "DaireId", "PersonelId", "GirisTarihi", "CikisTarihi", "Durum"), depo.Oturumlar);
        WriteCetvel(SheetTable.Create(wb, ExcelSchema.SiraCetvelleri,
            "CetvelId", "DegerlendirmeYili", "OlusturmaZamani", "Durum", "Aciklama"), depo.SiraCetvelleri);
        WriteCetvelSatir(SheetTable.Create(wb, ExcelSchema.SiraCetveliSatirlari,
            "CetvelId", "Sira", "PersonelId", "BasvuruId", "AdSoyad", "Unvan", "GorevYeri", "MedeniHal",
            "CocukSayisi", "HizmetSuresi", "BeklemeSuresi", "ToplamPuan", "Durum", "Not", "AdCekmeGerekli"),
            depo.SiraCetveliSatirlari.Count > 0
                ? depo.SiraCetveliSatirlari
                : depo.SiraCetvelleri.SelectMany(c => c.Satirlar).ToList());
        WriteAktarim(SheetTable.Create(wb, ExcelSchema.Aktarimlar,
            "AktarimId", "Zaman", "Kaynak", "Hedef", "Durum", "BasariliSayisi", "HataliSayisi", "Ozet"), depo.Aktarimlar);
        WriteGecmisPuan(SheetTable.Create(wb, ExcelSchema.GecmisPuanlar,
            "KayitId", "AktarimId", "KaynakYil", "PersonelId", "SicilNo", "AdSoyad", "KaynakPuan",
            "KaynakHizmetMetni", "KaynakSatir", "Aciklama"), depo.GecmisPuanlar);
        WriteIslem(SheetTable.Create(wb, ExcelSchema.IslemGecmisi,
            "GunlukId", "Zaman", "Kullanici", "Sayfa", "KayitId", "Alan", "EskiDeger", "YeniDeger", "Gerekce", "Dayanak"),
            depo.IslemGecmisi);
        WriteSistem(SheetTable.Create(wb, ExcelSchema.SistemBilgileri, "Anahtar", "Deger"), depo.SistemBilgileri);
    }

    public static VeriDepo ReadAll(XLWorkbook wb)
    {
        var depo = new VeriDepo();
        depo.Personeller = ReadPersoneller(SheetTable.OpenOrEmpty(wb, ExcelSchema.Personeller));
        depo.Basvurular = ReadBasvurular(SheetTable.OpenOrEmpty(wb, ExcelSchema.Basvurular));
        depo.AileFertleri = ReadAile(SheetTable.OpenOrEmpty(wb, ExcelSchema.AileFertleri));
        depo.HizmetDonemleri = ReadHizmet(SheetTable.OpenOrEmpty(wb, ExcelSchema.HizmetDonemleri));
        depo.OncekiLojmanKullanimlari = ReadOnceki(SheetTable.OpenOrEmpty(wb, ExcelSchema.OncekiLojman));
        depo.BeklemeSurecleri = ReadBeklemeSurec(SheetTable.OpenOrEmpty(wb, ExcelSchema.BeklemeSurecleri));
        depo.BeklemeOlaylari = ReadBeklemeOlay(SheetTable.OpenOrEmpty(wb, ExcelSchema.BeklemeOlaylari));
        depo.Belgeler = ReadBelge(SheetTable.OpenOrEmpty(wb, ExcelSchema.Belgeler));
        depo.GelirKalemleri = ReadGelir(SheetTable.OpenOrEmpty(wb, ExcelSchema.Gelirler));
        depo.KonutBeyanlari = ReadKonut(SheetTable.OpenOrEmpty(wb, ExcelSchema.KonutBeyanlari));
        depo.Tercihler = ReadTercih(SheetTable.OpenOrEmpty(wb, ExcelSchema.Tercihler));
        var kontroller = ReadKontrol(SheetTable.OpenOrEmpty(wb, ExcelSchema.Kontroller));
        foreach (var g in kontroller.GroupBy(k => k.BasvuruId))
        {
            var b = depo.Basvurular.FirstOrDefault(x => x.BasvuruId == g.Key);
            if (b is not null) b.Kontroller = g.ToList();
        }
        depo.Hesaplamalar = ReadHesaplama(SheetTable.OpenOrEmpty(wb, ExcelSchema.Hesaplamalar));
        depo.PuanKalemleri = ReadPuanKalemi(SheetTable.OpenOrEmpty(wb, ExcelSchema.PuanKalemleri));
        foreach (var g in depo.PuanKalemleri.GroupBy(k => k.HesaplamaId))
        {
            var h = depo.Hesaplamalar.FirstOrDefault(x => x.HesaplamaId == g.Key);
            if (h is not null) h.Kalemler = g.ToList();
        }
        depo.Katsayilar = ReadKatsayi(SheetTable.OpenOrEmpty(wb, ExcelSchema.Katsayilar));
        depo.Politikalar = ReadPolitika(SheetTable.OpenOrEmpty(wb, ExcelSchema.Politikalar));
        depo.AcikKonular = ReadAcikKonu(SheetTable.OpenOrEmpty(wb, ExcelSchema.AcikKonular));
        depo.Bolgeler = ReadBolge(SheetTable.OpenOrEmpty(wb, ExcelSchema.Bolgeler));
        depo.Bloklar = ReadBlok(SheetTable.OpenOrEmpty(wb, ExcelSchema.Bloklar));
        depo.Daireler = ReadDaire(SheetTable.OpenOrEmpty(wb, ExcelSchema.Daireler));
        depo.Tahsisler = ReadTahsis(SheetTable.OpenOrEmpty(wb, ExcelSchema.Tahsisler));
        depo.Oturumlar = ReadOturum(SheetTable.OpenOrEmpty(wb, ExcelSchema.Oturumlar));
        depo.SiraCetvelleri = ReadCetvel(SheetTable.OpenOrEmpty(wb, ExcelSchema.SiraCetvelleri));
        depo.SiraCetveliSatirlari = ReadCetvelSatir(SheetTable.OpenOrEmpty(wb, ExcelSchema.SiraCetveliSatirlari));
        foreach (var g in depo.SiraCetveliSatirlari.GroupBy(s => s.CetvelId))
        {
            var c = depo.SiraCetvelleri.FirstOrDefault(x => x.CetvelId == g.Key);
            if (c is not null) c.Satirlar = g.OrderBy(x => x.Sira).ToList();
        }
        depo.Aktarimlar = ReadAktarim(SheetTable.OpenOrEmpty(wb, ExcelSchema.Aktarimlar));
        depo.GecmisPuanlar = ReadGecmisPuan(SheetTable.OpenOrEmpty(wb, ExcelSchema.GecmisPuanlar));
        depo.IslemGecmisi = ReadIslem(SheetTable.OpenOrEmpty(wb, ExcelSchema.IslemGecmisi));
        depo.SistemBilgileri = ReadSistem(SheetTable.OpenOrEmpty(wb, ExcelSchema.SistemBilgileri));
        return depo;
    }

    // ---- writers / readers (compact) ----

    private static void WritePersoneller(SheetTable t, List<Personel> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var p = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "PersonelId"), p.PersonelId);
            ExcelValueCodec.WriteText(t.Cell(i, "SicilNo"), p.SicilNo); // baştaki sıfırlar
            ExcelValueCodec.WriteText(t.Cell(i, "AdSoyad"), p.AdSoyad);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Durum"), p.Durum);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "KayitZamani"), p.KayitZamani);
            ExcelValueCodec.WriteText(t.Cell(i, "Notlar"), p.Notlar);
        }
    }

    private static List<Personel> ReadPersoneller(SheetTable t)
    {
        var list = new List<Personel>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "PersonelId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new Personel
            {
                PersonelId = id,
                SicilNo = t.HasColumn("SicilNo") ? ExcelValueCodec.ReadSicil(t.Cell(i, "SicilNo")) : "",
                AdSoyad = ExcelValueCodec.ReadText(t.Cell(i, "AdSoyad")) ?? "",
                Durum = ExcelValueCodec.ReadEnum<PersonelDurumu>(t.Cell(i, "Durum")) ?? PersonelDurumu.Aktif,
                KayitZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "KayitZamani")) ?? default,
                Notlar = ExcelValueCodec.ReadText(t.Cell(i, "Notlar")),
            });
        }
        return list;
    }

    private static void WriteBasvurular(SheetTable t, List<Basvuru> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var b = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "BasvuruId"), b.BasvuruId);
            ExcelValueCodec.WriteId(t.Cell(i, "PersonelId"), b.PersonelId);
            ExcelValueCodec.WriteId(t.Cell(i, "BeklemeSureciId"), b.BeklemeSureciId);
            ExcelValueCodec.WriteInt(t.Cell(i, "DegerlendirmeYili"), b.DegerlendirmeYili);
            ExcelValueCodec.WriteEnum(t.Cell(i, "BasvuruTuru"), b.BasvuruTuru);
            ExcelValueCodec.WriteEnum(t.Cell(i, "KayitTuru"), b.KayitTuru);
            ExcelValueCodec.WriteId(t.Cell(i, "OncekiBasvuruId"), b.OncekiBasvuruId);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "BeyannameTarihi"), b.BeyannameTarihi);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "HesabaEsasTarih"), b.HesabaEsasTarih);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Durum"), b.Durum);
            ExcelValueCodec.WriteText(t.Cell(i, "Onaylayan"), b.Onaylayan);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "OnayZamani"), b.OnayZamani);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "KayitZamani"), b.KayitZamani);
            ExcelValueCodec.WriteText(t.Cell(i, "M01_AdSoyad"), b.M01_AdSoyad);
            ExcelValueCodec.WriteText(t.Cell(i, "M02_SicilNo"), b.M02_SicilNo);
            ExcelValueCodec.WriteText(t.Cell(i, "M03_GorevUnvani"), b.M03_GorevUnvani);
            ExcelValueCodec.WriteText(t.Cell(i, "M04_GorevYeri"), b.M04_GorevYeri);
            ExcelValueCodec.WriteText(t.Cell(i, "CepTelefonu"), b.CepTelefonu);
            ExcelValueCodec.WriteText(t.Cell(i, "IsTelefonu"), b.IsTelefonu);
            ExcelValueCodec.WriteText(t.Cell(i, "EvAdresi"), b.EvAdresi);
            ExcelValueCodec.WriteText(t.Cell(i, "Telefon"), b.Telefon);
            ExcelValueCodec.WriteInt(t.Cell(i, "M05_Yil"), b.M05_Yil);
            ExcelValueCodec.WriteInt(t.Cell(i, "M05_Ay"), b.M05_Ay);
            ExcelValueCodec.WriteInt(t.Cell(i, "M05_Gun"), b.M05_Gun);
            ExcelValueCodec.WriteText(t.Cell(i, "M05_SureMetni"), b.M05_SureMetni);
            ExcelValueCodec.WriteInt(t.Cell(i, "M06_Yil"), b.M06_Yil);
            ExcelValueCodec.WriteInt(t.Cell(i, "M06_Ay"), b.M06_Ay);
            ExcelValueCodec.WriteInt(t.Cell(i, "M06_Gun"), b.M06_Gun);
            ExcelValueCodec.WriteText(t.Cell(i, "M06_SureMetni"), b.M06_SureMetni);
            ExcelValueCodec.WriteInt(t.Cell(i, "M07_Yil"), b.M07_Yil);
            ExcelValueCodec.WriteInt(t.Cell(i, "M07_Ay"), b.M07_Ay);
            ExcelValueCodec.WriteInt(t.Cell(i, "M07_Gun"), b.M07_Gun);
            ExcelValueCodec.WriteText(t.Cell(i, "M07_SureMetni"), b.M07_SureMetni);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M08_MedeniHal"), b.M08_MedeniHal);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M09_Var"), b.M09_Var);
            ExcelValueCodec.WriteInt(t.Cell(i, "M09_Adet"), b.M09_Adet);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M10_Var"), b.M10_Var);
            ExcelValueCodec.WriteInt(t.Cell(i, "M10_Adet"), b.M10_Adet);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M11_DisiplinCezasi"), b.M11_DisiplinCezasi);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M12_Mahkumiyet"), b.M12_Mahkumiyet);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M13_EsKapsamdaCalisiyor"), b.M13_EsKapsamdaCalisiyor);
            ExcelValueCodec.WriteInt(t.Cell(i, "M14_CocukSayisi"), b.M14_CocukSayisi);
            ExcelValueCodec.WriteInt(t.Cell(i, "M15_AileFerdiSayisi"), b.M15_AileFerdiSayisi);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M16_Engelli"), b.M16_Engelli);
            ExcelValueCodec.WriteInt(t.Cell(i, "M16_EngelOrani"), b.M16_EngelOrani);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M17_Var"), b.M17_Var);
            ExcelValueCodec.WriteInt(t.Cell(i, "M17_Sayi"), b.M17_Sayi);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M18_Gazi"), b.M18_Gazi);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M18_SehitYakini"), b.M18_SehitYakini);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M19_Es"), b.M19_Es);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M19_Cocuk"), b.M19_Cocuk);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M19_Anne"), b.M19_Anne);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M19_Baba"), b.M19_Baba);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M19_Kardes"), b.M19_Kardes);
            ExcelValueCodec.WriteDecimal(t.Cell(i, "M20_YillikGelir"), b.M20_YillikGelir);
            ExcelValueCodec.WriteBool(t.Cell(i, "M20_EsikUstu"), b.M20_EsikUstu);
            ExcelValueCodec.WriteEnum(t.Cell(i, "M22_BodrumIster"), b.M22_BodrumIster);
            ExcelValueCodec.WriteText(t.Cell(i, "BeyanSahibi"), b.BeyanSahibi);
            ExcelValueCodec.WriteText(t.Cell(i, "TasdikEdenAmir"), b.TasdikEdenAmir);
        }
    }

    private static List<Basvuru> ReadBasvurular(SheetTable t)
    {
        var list = new List<Basvuru>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "BasvuruId"));
            if (string.IsNullOrEmpty(id)) continue;
            string? R(string h) => t.HasColumn(h) ? ExcelValueCodec.ReadText(t.Cell(i, h)) : null;
            int? Ri(string h) => t.HasColumn(h) ? ExcelValueCodec.ReadInt(t.Cell(i, h)) : null;
            list.Add(new Basvuru
            {
                BasvuruId = id!,
                PersonelId = R("PersonelId") ?? "",
                BeklemeSureciId = R("BeklemeSureciId") ?? "",
                DegerlendirmeYili = Ri("DegerlendirmeYili") ?? 0,
                BasvuruTuru = ExcelValueCodec.ReadEnum<BasvuruTuru>(t.Cell(i, "BasvuruTuru")) ?? BasvuruTuru.Ilk,
                KayitTuru = ExcelValueCodec.ReadEnum<KayitTuru>(t.Cell(i, "KayitTuru")) ?? KayitTuru.Canli,
                OncekiBasvuruId = R("OncekiBasvuruId"),
                BeyannameTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "BeyannameTarihi")),
                HesabaEsasTarih = ExcelValueCodec.ReadDateOnly(t.Cell(i, "HesabaEsasTarih")),
                Durum = ExcelValueCodec.ReadEnum<BasvuruDurumu>(t.Cell(i, "Durum")) ?? BasvuruDurumu.Taslak,
                Onaylayan = R("Onaylayan"),
                OnayZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "OnayZamani")),
                KayitZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "KayitZamani")) ?? default,
                M01_AdSoyad = R("M01_AdSoyad"),
                M02_SicilNo = t.HasColumn("M02_SicilNo") ? ExcelValueCodec.ReadSicil(t.Cell(i, "M02_SicilNo")) : null,
                M03_GorevUnvani = R("M03_GorevUnvani"),
                M04_GorevYeri = R("M04_GorevYeri"),
                CepTelefonu = R("CepTelefonu"),
                IsTelefonu = R("IsTelefonu"),
                EvAdresi = R("EvAdresi"),
                Telefon = R("Telefon"),
                M05_Yil = Ri("M05_Yil"), M05_Ay = Ri("M05_Ay"), M05_Gun = Ri("M05_Gun"), M05_SureMetni = R("M05_SureMetni"),
                M06_Yil = Ri("M06_Yil"), M06_Ay = Ri("M06_Ay"), M06_Gun = Ri("M06_Gun"), M06_SureMetni = R("M06_SureMetni"),
                M07_Yil = Ri("M07_Yil"), M07_Ay = Ri("M07_Ay"), M07_Gun = Ri("M07_Gun"), M07_SureMetni = R("M07_SureMetni"),
                M08_MedeniHal = ExcelValueCodec.ReadEnum<MedeniHal>(t.Cell(i, "M08_MedeniHal")),
                M09_Var = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M09_Var")),
                M09_Adet = Ri("M09_Adet"),
                M10_Var = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M10_Var")),
                M10_Adet = Ri("M10_Adet"),
                M11_DisiplinCezasi = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M11_DisiplinCezasi")),
                M12_Mahkumiyet = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M12_Mahkumiyet")),
                M13_EsKapsamdaCalisiyor = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M13_EsKapsamdaCalisiyor")),
                M14_CocukSayisi = Ri("M14_CocukSayisi"),
                M15_AileFerdiSayisi = Ri("M15_AileFerdiSayisi"),
                M16_Engelli = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M16_Engelli")),
                M16_EngelOrani = Ri("M16_EngelOrani"),
                M17_Var = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M17_Var")),
                M17_Sayi = Ri("M17_Sayi"),
                M18_Gazi = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M18_Gazi")),
                M18_SehitYakini = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M18_SehitYakini")),
                M19_Es = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M19_Es")),
                M19_Cocuk = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M19_Cocuk")),
                M19_Anne = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M19_Anne")),
                M19_Baba = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M19_Baba")),
                M19_Kardes = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M19_Kardes")),
                M20_YillikGelir = ExcelValueCodec.ReadDecimal(t.Cell(i, "M20_YillikGelir")),
                M20_EsikUstu = t.HasColumn("M20_EsikUstu") && ExcelValueCodec.ReadBool(t.Cell(i, "M20_EsikUstu")) == true,
                M22_BodrumIster = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "M22_BodrumIster")),
                BeyanSahibi = R("BeyanSahibi"),
                TasdikEdenAmir = R("TasdikEdenAmir"),
            });
        }
        return list;
    }

    private static void WriteAile(SheetTable t, List<AileFerdi> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var a = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "FertId"), a.FertId);
            ExcelValueCodec.WriteId(t.Cell(i, "BasvuruId"), a.BasvuruId);
            ExcelValueCodec.WriteId(t.Cell(i, "OncekiFertId"), a.OncekiFertId);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Yakinlik"), a.Yakinlik);
            ExcelValueCodec.WriteText(t.Cell(i, "AdSoyad"), a.AdSoyad);
            ExcelValueCodec.WriteText(t.Cell(i, "DogumYeri"), a.DogumYeri);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "DogumTarihi"), a.DogumTarihi);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Cinsiyet"), a.Cinsiyet);
            ExcelValueCodec.WriteEnum(t.Cell(i, "BirlikteOturacak"), a.BirlikteOturacak);
            ExcelValueCodec.WriteEnum(t.Cell(i, "KanunenBakmaklaYukumlu"), a.KanunenBakmaklaYukumlu);
            ExcelValueCodec.WriteEnum(t.Cell(i, "OgrenimDurumu"), a.OgrenimDurumu);
            ExcelValueCodec.WriteEnum(t.Cell(i, "SosyalGuvenlikKaydi"), a.SosyalGuvenlikKaydi);
            ExcelValueCodec.WriteEnum(t.Cell(i, "MedeniHal"), a.MedeniHal);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Malul"), a.Malul);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Engelli"), a.Engelli);
            ExcelValueCodec.WriteInt(t.Cell(i, "EngelOrani"), a.EngelOrani);
            ExcelValueCodec.WriteEnum(t.Cell(i, "DogrulamaDurumu"), a.DogrulamaDurumu);
        }
    }

    private static List<AileFerdi> ReadAile(SheetTable t)
    {
        var list = new List<AileFerdi>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "FertId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new AileFerdi
            {
                FertId = id!,
                BasvuruId = ExcelValueCodec.ReadText(t.Cell(i, "BasvuruId")) ?? "",
                OncekiFertId = ExcelValueCodec.ReadText(t.Cell(i, "OncekiFertId")),
                Yakinlik = ExcelValueCodec.ReadEnum<Yakinlik>(t.Cell(i, "Yakinlik")) ?? Yakinlik.Diger,
                AdSoyad = ExcelValueCodec.ReadText(t.Cell(i, "AdSoyad")),
                DogumYeri = ExcelValueCodec.ReadText(t.Cell(i, "DogumYeri")),
                DogumTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "DogumTarihi")),
                Cinsiyet = ExcelValueCodec.ReadEnum<Cinsiyet>(t.Cell(i, "Cinsiyet")),
                BirlikteOturacak = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "BirlikteOturacak")),
                KanunenBakmaklaYukumlu = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "KanunenBakmaklaYukumlu")),
                OgrenimDurumu = ExcelValueCodec.ReadEnum<OgrenimDurumu>(t.Cell(i, "OgrenimDurumu")),
                SosyalGuvenlikKaydi = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "SosyalGuvenlikKaydi")),
                MedeniHal = ExcelValueCodec.ReadEnum<MedeniHal>(t.Cell(i, "MedeniHal")),
                Malul = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "Malul")),
                Engelli = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "Engelli")),
                EngelOrani = ExcelValueCodec.ReadInt(t.Cell(i, "EngelOrani")),
                DogrulamaDurumu = ExcelValueCodec.ReadEnum<DogrulamaDurumu>(t.Cell(i, "DogrulamaDurumu")) ?? DogrulamaDurumu.Dogrulanmadi,
            });
        }
        return list;
    }

    private static void WriteHizmet(SheetTable t, List<HizmetDonemi> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "DonemId"), x.DonemId);
            ExcelValueCodec.WriteId(t.Cell(i, "PersonelId"), x.PersonelId);
            ExcelValueCodec.WriteText(t.Cell(i, "Kurum"), x.Kurum);
            ExcelValueCodec.WriteEnum(t.Cell(i, "KapsamDurumu"), x.KapsamDurumu);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "BaslangicTarihi"), x.BaslangicTarihi);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "BitisTarihi"), x.BitisTarihi);
            ExcelValueCodec.WriteText(t.Cell(i, "Dayanak"), x.Dayanak);
            ExcelValueCodec.WriteEnum(t.Cell(i, "DogrulamaDurumu"), x.DogrulamaDurumu);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "KayitZamani"), x.KayitZamani);
        }
    }

    private static List<HizmetDonemi> ReadHizmet(SheetTable t)
    {
        var list = new List<HizmetDonemi>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "DonemId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new HizmetDonemi
            {
                DonemId = id!,
                PersonelId = ExcelValueCodec.ReadText(t.Cell(i, "PersonelId")) ?? "",
                Kurum = ExcelValueCodec.ReadText(t.Cell(i, "Kurum")),
                KapsamDurumu = ExcelValueCodec.ReadEnum<KapsamDurumu>(t.Cell(i, "KapsamDurumu")),
                BaslangicTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "BaslangicTarihi")),
                BitisTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "BitisTarihi")),
                Dayanak = ExcelValueCodec.ReadText(t.Cell(i, "Dayanak")),
                DogrulamaDurumu = ExcelValueCodec.ReadEnum<DogrulamaDurumu>(t.Cell(i, "DogrulamaDurumu")) ?? DogrulamaDurumu.Dogrulanmadi,
                KayitZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "KayitZamani")) ?? default,
            });
        }
        return list;
    }

    private static void WriteOnceki(SheetTable t, List<OncekiLojmanKullanimi> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "KullanimId"), x.KullanimId);
            ExcelValueCodec.WriteId(t.Cell(i, "PersonelId"), x.PersonelId);
            ExcelValueCodec.WriteText(t.Cell(i, "Kurum"), x.Kurum);
            ExcelValueCodec.WriteEnum(t.Cell(i, "KapsamDurumu"), x.KapsamDurumu);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "GirisTarihi"), x.GirisTarihi);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "CikisTarihi"), x.CikisTarihi);
            ExcelValueCodec.WriteText(t.Cell(i, "Dayanak"), x.Dayanak);
            ExcelValueCodec.WriteEnum(t.Cell(i, "DogrulamaDurumu"), x.DogrulamaDurumu);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "KayitZamani"), x.KayitZamani);
        }
    }

    private static List<OncekiLojmanKullanimi> ReadOnceki(SheetTable t)
    {
        var list = new List<OncekiLojmanKullanimi>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "KullanimId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new OncekiLojmanKullanimi
            {
                KullanimId = id!,
                PersonelId = ExcelValueCodec.ReadText(t.Cell(i, "PersonelId")) ?? "",
                Kurum = ExcelValueCodec.ReadText(t.Cell(i, "Kurum")),
                KapsamDurumu = ExcelValueCodec.ReadEnum<KapsamDurumu>(t.Cell(i, "KapsamDurumu")),
                GirisTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "GirisTarihi")),
                CikisTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "CikisTarihi")),
                Dayanak = ExcelValueCodec.ReadText(t.Cell(i, "Dayanak")),
                DogrulamaDurumu = ExcelValueCodec.ReadEnum<DogrulamaDurumu>(t.Cell(i, "DogrulamaDurumu")) ?? DogrulamaDurumu.Dogrulanmadi,
                KayitZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "KayitZamani")) ?? default,
            });
        }
        return list;
    }

    private static void WriteBeklemeSurec(SheetTable t, List<BeklemeSureci> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "BeklemeSureciId"), x.BeklemeSureciId);
            ExcelValueCodec.WriteId(t.Cell(i, "PersonelId"), x.PersonelId);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "IlkBasvuruTarihi"), x.IlkBasvuruTarihi);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "BeklemeBaslangicTarihi"), x.BeklemeBaslangicTarihi);
            ExcelValueCodec.WriteText(t.Cell(i, "BaslangicDayanagi"), x.BaslangicDayanagi);
            ExcelValueCodec.WriteText(t.Cell(i, "DayanakBelgeTarihSayisi"), x.DayanakBelgeTarihSayisi);
            ExcelValueCodec.WriteEnum(t.Cell(i, "BaslangicDogrulamaDurumu"), x.BaslangicDogrulamaDurumu);
            ExcelValueCodec.WriteText(t.Cell(i, "BaslangicDogrulayan"), x.BaslangicDogrulayan);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "BaslangicDogrulamaZamani"), x.BaslangicDogrulamaZamani);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "OncekiLojmandanCikisTarihi"), x.OncekiLojmandanCikisTarihi);
            ExcelValueCodec.WriteEnum(t.Cell(i, "IncelemeDurumu"), x.IncelemeDurumu);
            ExcelValueCodec.WriteText(t.Cell(i, "IncelemeNedeni"), x.IncelemeNedeni);
            ExcelValueCodec.WriteText(t.Cell(i, "IncelemeSonucu"), x.IncelemeSonucu);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Durum"), x.Durum);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "KapanisTarihi"), x.KapanisTarihi);
            ExcelValueCodec.WriteText(t.Cell(i, "KapanisGerekcesi"), x.KapanisGerekcesi);
            ExcelValueCodec.WriteText(t.Cell(i, "KapanisDayanagi"), x.KapanisDayanagi);
            ExcelValueCodec.WriteEnum(t.Cell(i, "KayitTuru"), x.KayitTuru);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "KayitZamani"), x.KayitZamani);
        }
    }

    private static List<BeklemeSureci> ReadBeklemeSurec(SheetTable t)
    {
        var list = new List<BeklemeSureci>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "BeklemeSureciId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new BeklemeSureci
            {
                BeklemeSureciId = id!,
                PersonelId = ExcelValueCodec.ReadText(t.Cell(i, "PersonelId")) ?? "",
                IlkBasvuruTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "IlkBasvuruTarihi")) ?? default,
                BeklemeBaslangicTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "BeklemeBaslangicTarihi")),
                BaslangicDayanagi = ExcelValueCodec.ReadText(t.Cell(i, "BaslangicDayanagi")),
                DayanakBelgeTarihSayisi = ExcelValueCodec.ReadText(t.Cell(i, "DayanakBelgeTarihSayisi")),
                BaslangicDogrulamaDurumu = ExcelValueCodec.ReadEnum<DogrulamaDurumu>(t.Cell(i, "BaslangicDogrulamaDurumu")) ?? DogrulamaDurumu.Dogrulanmadi,
                BaslangicDogrulayan = ExcelValueCodec.ReadText(t.Cell(i, "BaslangicDogrulayan")),
                BaslangicDogrulamaZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "BaslangicDogrulamaZamani")),
                OncekiLojmandanCikisTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "OncekiLojmandanCikisTarihi")),
                IncelemeDurumu = ExcelValueCodec.ReadEnum<IncelemeDurumu>(t.Cell(i, "IncelemeDurumu")),
                IncelemeNedeni = ExcelValueCodec.ReadText(t.Cell(i, "IncelemeNedeni")),
                IncelemeSonucu = ExcelValueCodec.ReadText(t.Cell(i, "IncelemeSonucu")),
                Durum = ExcelValueCodec.ReadEnum<SurecDurumu>(t.Cell(i, "Durum")) ?? SurecDurumu.Aktif,
                KapanisTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "KapanisTarihi")),
                KapanisGerekcesi = ExcelValueCodec.ReadText(t.Cell(i, "KapanisGerekcesi")),
                KapanisDayanagi = ExcelValueCodec.ReadText(t.Cell(i, "KapanisDayanagi")),
                KayitTuru = ExcelValueCodec.ReadEnum<KayitTuru>(t.Cell(i, "KayitTuru")) ?? KayitTuru.Canli,
                KayitZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "KayitZamani")) ?? default,
            });
        }
        return list;
    }

    private static void WriteBeklemeOlay(SheetTable t, List<BeklemeOlayi> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "OlayId"), x.OlayId);
            ExcelValueCodec.WriteId(t.Cell(i, "BeklemeSureciId"), x.BeklemeSureciId);
            ExcelValueCodec.WriteEnum(t.Cell(i, "OlayTuru"), x.OlayTuru);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "OlayTarihi"), x.OlayTarihi);
            ExcelValueCodec.WriteText(t.Cell(i, "Aciklama"), x.Aciklama);
            ExcelValueCodec.WriteText(t.Cell(i, "Dayanak"), x.Dayanak);
            ExcelValueCodec.WriteText(t.Cell(i, "BelgeTarihSayisi"), x.BelgeTarihSayisi);
            ExcelValueCodec.WriteText(t.Cell(i, "KuralDurumu"), x.KuralDurumu);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "KayitZamani"), x.KayitZamani);
        }
    }

    private static List<BeklemeOlayi> ReadBeklemeOlay(SheetTable t)
    {
        var list = new List<BeklemeOlayi>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "OlayId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new BeklemeOlayi
            {
                OlayId = id!,
                BeklemeSureciId = ExcelValueCodec.ReadText(t.Cell(i, "BeklemeSureciId")) ?? "",
                OlayTuru = ExcelValueCodec.ReadEnum<BeklemeOlayTuru>(t.Cell(i, "OlayTuru")) ?? BeklemeOlayTuru.Diger,
                OlayTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "OlayTarihi")),
                Aciklama = ExcelValueCodec.ReadText(t.Cell(i, "Aciklama")),
                Dayanak = ExcelValueCodec.ReadText(t.Cell(i, "Dayanak")),
                BelgeTarihSayisi = ExcelValueCodec.ReadText(t.Cell(i, "BelgeTarihSayisi")),
                KuralDurumu = ExcelValueCodec.ReadText(t.Cell(i, "KuralDurumu")) ?? "KURAL_DOGRULANMADI",
                KayitZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "KayitZamani")) ?? default,
            });
        }
        return list;
    }

    private static void WriteBelge(SheetTable t, List<Belge> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "BelgeId"), x.BelgeId);
            ExcelValueCodec.WriteId(t.Cell(i, "BasvuruId"), x.BasvuruId);
            ExcelValueCodec.WriteId(t.Cell(i, "FertId"), x.FertId);
            ExcelValueCodec.WriteId(t.Cell(i, "OncekiBelgeId"), x.OncekiBelgeId);
            ExcelValueCodec.WriteEnum(t.Cell(i, "BelgeTuru"), x.BelgeTuru);
            ExcelValueCodec.WriteText(t.Cell(i, "TarihSayi"), x.TarihSayi);
            ExcelValueCodec.WriteText(t.Cell(i, "Veren"), x.Veren);
            ExcelValueCodec.WriteInt(t.Cell(i, "EngelOrani"), x.EngelOrani);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "IbrazTarihi"), x.IbrazTarihi);
            ExcelValueCodec.WriteEnum(t.Cell(i, "DogrulamaDurumu"), x.DogrulamaDurumu);
            ExcelValueCodec.WriteText(t.Cell(i, "Dogrulayan"), x.Dogrulayan);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "DogrulamaZamani"), x.DogrulamaZamani);
            ExcelValueCodec.WriteText(t.Cell(i, "Aciklama"), x.Aciklama);
        }
    }

    private static List<Belge> ReadBelge(SheetTable t)
    {
        var list = new List<Belge>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "BelgeId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new Belge
            {
                BelgeId = id!,
                BasvuruId = ExcelValueCodec.ReadText(t.Cell(i, "BasvuruId")) ?? "",
                FertId = ExcelValueCodec.ReadText(t.Cell(i, "FertId")),
                OncekiBelgeId = ExcelValueCodec.ReadText(t.Cell(i, "OncekiBelgeId")),
                BelgeTuru = ExcelValueCodec.ReadEnum<BelgeTuru>(t.Cell(i, "BelgeTuru")) ?? BelgeTuru.Diger,
                TarihSayi = ExcelValueCodec.ReadText(t.Cell(i, "TarihSayi")),
                Veren = ExcelValueCodec.ReadText(t.Cell(i, "Veren")),
                EngelOrani = ExcelValueCodec.ReadInt(t.Cell(i, "EngelOrani")),
                IbrazTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "IbrazTarihi")),
                DogrulamaDurumu = ExcelValueCodec.ReadEnum<DogrulamaDurumu>(t.Cell(i, "DogrulamaDurumu")) ?? DogrulamaDurumu.Dogrulanmadi,
                Dogrulayan = ExcelValueCodec.ReadText(t.Cell(i, "Dogrulayan")),
                DogrulamaZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "DogrulamaZamani")),
                Aciklama = ExcelValueCodec.ReadText(t.Cell(i, "Aciklama")),
            });
        }
        return list;
    }

    private static void WriteGelir(SheetTable t, List<GelirKalemi> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "GelirId"), x.GelirId);
            ExcelValueCodec.WriteId(t.Cell(i, "BasvuruId"), x.BasvuruId);
            ExcelValueCodec.WriteEnum(t.Cell(i, "KimeAit"), x.KimeAit);
            ExcelValueCodec.WriteId(t.Cell(i, "FertId"), x.FertId);
            ExcelValueCodec.WriteText(t.Cell(i, "GelirTuru"), x.GelirTuru);
            ExcelValueCodec.WriteEnum(t.Cell(i, "KonutKiraGeliri"), x.KonutKiraGeliri);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Surekli"), x.Surekli);
            ExcelValueCodec.WriteDecimal(t.Cell(i, "AylikNet"), x.AylikNet);
            ExcelValueCodec.WriteDecimal(t.Cell(i, "YillikTutar"), x.YillikTutar);
            ExcelValueCodec.WriteEnum(t.Cell(i, "TespitYontemi"), x.TespitYontemi);
            ExcelValueCodec.WriteText(t.Cell(i, "Aciklama"), x.Aciklama);
        }
    }

    private static List<GelirKalemi> ReadGelir(SheetTable t)
    {
        var list = new List<GelirKalemi>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "GelirId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new GelirKalemi
            {
                GelirId = id!,
                BasvuruId = ExcelValueCodec.ReadText(t.Cell(i, "BasvuruId")) ?? "",
                KimeAit = ExcelValueCodec.ReadEnum<GelirSahibi>(t.Cell(i, "KimeAit")),
                FertId = ExcelValueCodec.ReadText(t.Cell(i, "FertId")),
                GelirTuru = ExcelValueCodec.ReadText(t.Cell(i, "GelirTuru")),
                KonutKiraGeliri = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "KonutKiraGeliri")),
                Surekli = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "Surekli")),
                AylikNet = ExcelValueCodec.ReadDecimal(t.Cell(i, "AylikNet")),
                YillikTutar = ExcelValueCodec.ReadDecimal(t.Cell(i, "YillikTutar")),
                TespitYontemi = ExcelValueCodec.ReadEnum<GelirTespitYontemi>(t.Cell(i, "TespitYontemi")),
                Aciklama = ExcelValueCodec.ReadText(t.Cell(i, "Aciklama")),
            });
        }
        return list;
    }

    private static void WriteKonut(SheetTable t, List<KonutBeyani> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "BasvuruId"), x.BasvuruId);
            ExcelValueCodec.WriteEnum(t.Cell(i, "YerelKonutVar"), x.YerelKonutVar);
            ExcelValueCodec.WriteInt(t.Cell(i, "YerelKonutAdet"), x.YerelKonutAdet);
            ExcelValueCodec.WriteEnum(t.Cell(i, "DigerKonutVar"), x.DigerKonutVar);
            ExcelValueCodec.WriteInt(t.Cell(i, "DigerKonutAdet"), x.DigerKonutAdet);
        }
    }

    private static List<KonutBeyani> ReadKonut(SheetTable t)
    {
        var list = new List<KonutBeyani>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "BasvuruId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new KonutBeyani
            {
                BasvuruId = id!,
                YerelKonutVar = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "YerelKonutVar")),
                YerelKonutAdet = ExcelValueCodec.ReadInt(t.Cell(i, "YerelKonutAdet")),
                DigerKonutVar = ExcelValueCodec.ReadEnum<EvetHayir>(t.Cell(i, "DigerKonutVar")),
                DigerKonutAdet = ExcelValueCodec.ReadInt(t.Cell(i, "DigerKonutAdet")),
            });
        }
        return list;
    }

    private static void WriteTercih(SheetTable t, List<Tercih> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "TercihId"), x.TercihId);
            ExcelValueCodec.WriteId(t.Cell(i, "BasvuruId"), x.BasvuruId);
            ExcelValueCodec.WriteInt(t.Cell(i, "SiraNo"), x.SiraNo);
            ExcelValueCodec.WriteText(t.Cell(i, "Semt"), x.Semt);
            ExcelValueCodec.WriteDecimal(t.Cell(i, "BrutAlanM2"), x.BrutAlanM2);
            ExcelValueCodec.WriteText(t.Cell(i, "OdaSayisi"), x.OdaSayisi);
        }
    }

    private static List<Tercih> ReadTercih(SheetTable t)
    {
        var list = new List<Tercih>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "TercihId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new Tercih
            {
                TercihId = id!,
                BasvuruId = ExcelValueCodec.ReadText(t.Cell(i, "BasvuruId")) ?? "",
                SiraNo = ExcelValueCodec.ReadInt(t.Cell(i, "SiraNo")) ?? 0,
                Semt = ExcelValueCodec.ReadText(t.Cell(i, "Semt")),
                BrutAlanM2 = ExcelValueCodec.ReadDecimal(t.Cell(i, "BrutAlanM2")),
                OdaSayisi = ExcelValueCodec.ReadText(t.Cell(i, "OdaSayisi")),
            });
        }
        return list;
    }

    private static void WriteKontrol(SheetTable t, List<BasvuruKontrol> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "KontrolId"), x.KontrolId);
            ExcelValueCodec.WriteId(t.Cell(i, "BasvuruId"), x.BasvuruId);
            ExcelValueCodec.WriteText(t.Cell(i, "Bolum"), x.Bolum);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Durum"), x.Durum);
            ExcelValueCodec.WriteText(t.Cell(i, "KontrolEden"), x.KontrolEden);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "KontrolZamani"), x.KontrolZamani);
            ExcelValueCodec.WriteText(t.Cell(i, "Not"), x.Not);
        }
    }

    private static List<BasvuruKontrol> ReadKontrol(SheetTable t)
    {
        var list = new List<BasvuruKontrol>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "KontrolId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new BasvuruKontrol
            {
                KontrolId = id!,
                BasvuruId = ExcelValueCodec.ReadText(t.Cell(i, "BasvuruId")) ?? "",
                Bolum = ExcelValueCodec.ReadText(t.Cell(i, "Bolum")) ?? "",
                Durum = ExcelValueCodec.ReadEnum<KontrolDurumu>(t.Cell(i, "Durum")) ?? KontrolDurumu.KontrolBekliyor,
                KontrolEden = ExcelValueCodec.ReadText(t.Cell(i, "KontrolEden")),
                KontrolZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "KontrolZamani")),
                Not = ExcelValueCodec.ReadText(t.Cell(i, "Not")),
            });
        }
        return list;
    }

    private static void WriteHesaplama(SheetTable t, List<Hesaplama> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "HesaplamaId"), x.HesaplamaId);
            ExcelValueCodec.WriteId(t.Cell(i, "BasvuruId"), x.BasvuruId);
            ExcelValueCodec.WriteId(t.Cell(i, "PersonelId"), x.PersonelId);
            ExcelValueCodec.WriteId(t.Cell(i, "BeklemeSureciId"), x.BeklemeSureciId);
            ExcelValueCodec.WriteInt(t.Cell(i, "DegerlendirmeYili"), x.DegerlendirmeYili);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "IlkBasvuruTarihi"), x.IlkBasvuruTarihi);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "BeklemeBaslangicTarihi"), x.BeklemeBaslangicTarihi);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "BeyannameTarihi"), x.BeyannameTarihi);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "HesabaEsasTarih"), x.HesabaEsasTarih);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "HesaplamaZamani"), x.HesaplamaZamani);
            ExcelValueCodec.WriteText(t.Cell(i, "Hesaplayan"), x.Hesaplayan);
            ExcelValueCodec.WriteText(t.Cell(i, "Gerekce"), x.Gerekce);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Durum"), x.Durum);
            ExcelValueCodec.WriteDecimal(t.Cell(i, "ToplamPuan"), x.ToplamPuan);
            ExcelValueCodec.WriteText(t.Cell(i, "PolitikaOzeti"), x.PolitikaOzeti);
            ExcelValueCodec.WriteText(t.Cell(i, "Uyarilar"), x.Uyarilar);
        }
    }

    private static List<Hesaplama> ReadHesaplama(SheetTable t)
    {
        var list = new List<Hesaplama>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "HesaplamaId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new Hesaplama
            {
                HesaplamaId = id!,
                BasvuruId = ExcelValueCodec.ReadText(t.Cell(i, "BasvuruId")) ?? "",
                PersonelId = ExcelValueCodec.ReadText(t.Cell(i, "PersonelId")) ?? "",
                BeklemeSureciId = ExcelValueCodec.ReadText(t.Cell(i, "BeklemeSureciId")) ?? "",
                DegerlendirmeYili = ExcelValueCodec.ReadInt(t.Cell(i, "DegerlendirmeYili")) ?? 0,
                IlkBasvuruTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "IlkBasvuruTarihi")),
                BeklemeBaslangicTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "BeklemeBaslangicTarihi")),
                BeyannameTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "BeyannameTarihi")),
                HesabaEsasTarih = ExcelValueCodec.ReadDateOnly(t.Cell(i, "HesabaEsasTarih")),
                HesaplamaZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "HesaplamaZamani")) ?? default,
                Hesaplayan = ExcelValueCodec.ReadText(t.Cell(i, "Hesaplayan")),
                Gerekce = ExcelValueCodec.ReadText(t.Cell(i, "Gerekce")),
                Durum = ExcelValueCodec.ReadEnum<HesaplamaDurumu>(t.Cell(i, "Durum")) ?? HesaplamaDurumu.KesinDegil,
                ToplamPuan = ExcelValueCodec.ReadDecimal(t.Cell(i, "ToplamPuan")),
                PolitikaOzeti = ExcelValueCodec.ReadText(t.Cell(i, "PolitikaOzeti")),
                Uyarilar = ExcelValueCodec.ReadText(t.Cell(i, "Uyarilar")),
            });
        }
        return list;
    }

    private static void WritePuanKalemi(SheetTable t, List<PuanKalemi> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "KalemId"), x.KalemId);
            ExcelValueCodec.WriteId(t.Cell(i, "HesaplamaId"), x.HesaplamaId);
            ExcelValueCodec.WriteText(t.Cell(i, "Bent"), x.Bent);
            ExcelValueCodec.WriteText(t.Cell(i, "Aciklama"), x.Aciklama);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Durum"), x.Durum);
            ExcelValueCodec.WriteText(t.Cell(i, "Girdi"), x.Girdi);
            ExcelValueCodec.WriteDecimal(t.Cell(i, "Puan"), x.Puan);
            ExcelValueCodec.WriteText(t.Cell(i, "Not"), x.Not);
        }
    }

    private static List<PuanKalemi> ReadPuanKalemi(SheetTable t)
    {
        var list = new List<PuanKalemi>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "KalemId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new PuanKalemi
            {
                KalemId = id!,
                HesaplamaId = ExcelValueCodec.ReadText(t.Cell(i, "HesaplamaId")) ?? "",
                Bent = ExcelValueCodec.ReadText(t.Cell(i, "Bent")) ?? "",
                Aciklama = ExcelValueCodec.ReadText(t.Cell(i, "Aciklama")),
                Durum = ExcelValueCodec.ReadEnum<PuanKalemDurumu>(t.Cell(i, "Durum")) ?? PuanKalemDurumu.KontrolBekliyor,
                Girdi = ExcelValueCodec.ReadText(t.Cell(i, "Girdi")),
                Puan = ExcelValueCodec.ReadDecimal(t.Cell(i, "Puan")),
                Not = ExcelValueCodec.ReadText(t.Cell(i, "Not")),
            });
        }
        return list;
    }

    private static void WriteKatsayi(SheetTable t, List<Katsayi> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "KatsayiId"), x.KatsayiId);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "GecerlilikBaslangic"), x.GecerlilikBaslangic);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "GecerlilikBitis"), x.GecerlilikBitis);
            ExcelValueCodec.WriteDecimal(t.Cell(i, "Deger"), x.Deger);
            ExcelValueCodec.WriteText(t.Cell(i, "Dayanak"), x.Dayanak);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "KayitZamani"), x.KayitZamani);
        }
    }

    private static List<Katsayi> ReadKatsayi(SheetTable t)
    {
        var list = new List<Katsayi>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "KatsayiId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new Katsayi
            {
                KatsayiId = id!,
                GecerlilikBaslangic = ExcelValueCodec.ReadDateOnly(t.Cell(i, "GecerlilikBaslangic")) ?? default,
                GecerlilikBitis = ExcelValueCodec.ReadDateOnly(t.Cell(i, "GecerlilikBitis")),
                Deger = ExcelValueCodec.ReadDecimal(t.Cell(i, "Deger")) ?? 0,
                Dayanak = ExcelValueCodec.ReadText(t.Cell(i, "Dayanak")),
                KayitZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "KayitZamani")) ?? default,
            });
        }
        return list;
    }

    private static void WritePolitika(SheetTable t, List<Politika> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteText(t.Cell(i, "PolitikaKodu"), x.PolitikaKodu);
            ExcelValueCodec.WriteText(t.Cell(i, "Aciklama"), x.Aciklama);
            ExcelValueCodec.WriteText(t.Cell(i, "Secenekler"), x.Secenekler);
            ExcelValueCodec.WriteText(t.Cell(i, "AcikKonu"), x.AcikKonu);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Durum"), x.Durum);
            ExcelValueCodec.WriteText(t.Cell(i, "SecilenYontem"), x.SecilenYontem);
            ExcelValueCodec.WriteText(t.Cell(i, "Dayanak"), x.Dayanak);
            ExcelValueCodec.WriteText(t.Cell(i, "Dogrulayan"), x.Dogrulayan);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "DogrulamaZamani"), x.DogrulamaZamani);
        }
    }

    private static List<Politika> ReadPolitika(SheetTable t)
    {
        var list = new List<Politika>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var kod = ExcelValueCodec.ReadText(t.Cell(i, "PolitikaKodu"));
            if (string.IsNullOrEmpty(kod)) continue;
            list.Add(new Politika
            {
                PolitikaKodu = kod!,
                Aciklama = ExcelValueCodec.ReadText(t.Cell(i, "Aciklama")) ?? "",
                Secenekler = ExcelValueCodec.ReadText(t.Cell(i, "Secenekler")) ?? "",
                AcikKonu = ExcelValueCodec.ReadText(t.Cell(i, "AcikKonu")) ?? "",
                Durum = ExcelValueCodec.ReadEnum<PolitikaDurumu>(t.Cell(i, "Durum")) ?? PolitikaDurumu.Dogrulanmadi,
                SecilenYontem = ExcelValueCodec.ReadText(t.Cell(i, "SecilenYontem")),
                Dayanak = ExcelValueCodec.ReadText(t.Cell(i, "Dayanak")),
                Dogrulayan = ExcelValueCodec.ReadText(t.Cell(i, "Dogrulayan")),
                DogrulamaZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "DogrulamaZamani")),
            });
        }
        return list;
    }

    private static void WriteAcikKonu(SheetTable t, List<AcikKonu> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteText(t.Cell(i, "KonuKodu"), x.KonuKodu);
            ExcelValueCodec.WriteText(t.Cell(i, "Baslik"), x.Baslik);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Durum"), x.Durum);
            ExcelValueCodec.WriteText(t.Cell(i, "Karar"), x.Karar);
            ExcelValueCodec.WriteText(t.Cell(i, "KararDayanagi"), x.KararDayanagi);
        }
    }

    private static List<AcikKonu> ReadAcikKonu(SheetTable t)
    {
        var list = new List<AcikKonu>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var kod = ExcelValueCodec.ReadText(t.Cell(i, "KonuKodu"));
            if (string.IsNullOrEmpty(kod)) continue;
            list.Add(new AcikKonu
            {
                KonuKodu = kod!,
                Baslik = ExcelValueCodec.ReadText(t.Cell(i, "Baslik")) ?? "",
                Durum = ExcelValueCodec.ReadEnum<AcikKonuDurumu>(t.Cell(i, "Durum")) ?? AcikKonuDurumu.Acik,
                Karar = ExcelValueCodec.ReadText(t.Cell(i, "Karar")),
                KararDayanagi = ExcelValueCodec.ReadText(t.Cell(i, "KararDayanagi")),
            });
        }
        return list;
    }

    private static void WriteBolge(SheetTable t, List<LojmanBolge> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "BolgeId"), x.BolgeId);
            ExcelValueCodec.WriteText(t.Cell(i, "Ad"), x.Ad);
            ExcelValueCodec.WriteText(t.Cell(i, "Il"), x.Il);
            ExcelValueCodec.WriteText(t.Cell(i, "Ilce"), x.Ilce);
            ExcelValueCodec.WriteText(t.Cell(i, "Aciklama"), x.Aciklama);
        }
    }

    private static List<LojmanBolge> ReadBolge(SheetTable t)
    {
        var list = new List<LojmanBolge>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "BolgeId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new LojmanBolge
            {
                BolgeId = id!,
                Ad = ExcelValueCodec.ReadText(t.Cell(i, "Ad")) ?? "",
                Il = ExcelValueCodec.ReadText(t.Cell(i, "Il")),
                Ilce = ExcelValueCodec.ReadText(t.Cell(i, "Ilce")),
                Aciklama = ExcelValueCodec.ReadText(t.Cell(i, "Aciklama")),
            });
        }
        return list;
    }

    private static void WriteBlok(SheetTable t, List<Blok> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "BlokId"), x.BlokId);
            ExcelValueCodec.WriteId(t.Cell(i, "BolgeId"), x.BolgeId);
            ExcelValueCodec.WriteText(t.Cell(i, "Ad"), x.Ad);
            ExcelValueCodec.WriteInt(t.Cell(i, "KatSayisi"), x.KatSayisi);
            ExcelValueCodec.WriteText(t.Cell(i, "Adres"), x.Adres);
        }
    }

    private static List<Blok> ReadBlok(SheetTable t)
    {
        var list = new List<Blok>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "BlokId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new Blok
            {
                BlokId = id!,
                BolgeId = ExcelValueCodec.ReadText(t.Cell(i, "BolgeId")) ?? "",
                Ad = ExcelValueCodec.ReadText(t.Cell(i, "Ad")) ?? "",
                KatSayisi = ExcelValueCodec.ReadInt(t.Cell(i, "KatSayisi")),
                Adres = ExcelValueCodec.ReadText(t.Cell(i, "Adres")),
            });
        }
        return list;
    }

    private static void WriteDaire(SheetTable t, List<Daire> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "DaireId"), x.DaireId);
            ExcelValueCodec.WriteId(t.Cell(i, "BlokId"), x.BlokId);
            ExcelValueCodec.WriteText(t.Cell(i, "KapiNo"), x.KapiNo);
            ExcelValueCodec.WriteInt(t.Cell(i, "Kat"), x.Kat);
            ExcelValueCodec.WriteText(t.Cell(i, "OdaSayisi"), x.OdaSayisi);
            ExcelValueCodec.WriteDecimal(t.Cell(i, "BrutAlanM2"), x.BrutAlanM2);
            ExcelValueCodec.WriteEnum(t.Cell(i, "KonutTuru"), x.KonutTuru);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Durum"), x.Durum);
            ExcelValueCodec.WriteBool(t.Cell(i, "Bodrum"), x.Bodrum);
        }
    }

    private static List<Daire> ReadDaire(SheetTable t)
    {
        var list = new List<Daire>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "DaireId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new Daire
            {
                DaireId = id!,
                BlokId = ExcelValueCodec.ReadText(t.Cell(i, "BlokId")) ?? "",
                KapiNo = ExcelValueCodec.ReadText(t.Cell(i, "KapiNo")) ?? "",
                Kat = ExcelValueCodec.ReadInt(t.Cell(i, "Kat")),
                OdaSayisi = ExcelValueCodec.ReadText(t.Cell(i, "OdaSayisi")),
                BrutAlanM2 = ExcelValueCodec.ReadDecimal(t.Cell(i, "BrutAlanM2")),
                KonutTuru = ExcelValueCodec.ReadEnum<KonutTuru>(t.Cell(i, "KonutTuru")) ?? KonutTuru.SiraTahsisli,
                Durum = ExcelValueCodec.ReadEnum<DaireDurumu>(t.Cell(i, "Durum")) ?? DaireDurumu.Bos,
                Bodrum = ExcelValueCodec.ReadBool(t.Cell(i, "Bodrum")) ?? false,
            });
        }
        return list;
    }

    private static void WriteTahsis(SheetTable t, List<Tahsis> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "TahsisId"), x.TahsisId);
            ExcelValueCodec.WriteId(t.Cell(i, "DaireId"), x.DaireId);
            ExcelValueCodec.WriteId(t.Cell(i, "PersonelId"), x.PersonelId);
            ExcelValueCodec.WriteId(t.Cell(i, "BasvuruId"), x.BasvuruId);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "TahsisTarihi"), x.TahsisTarihi);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "TebligTarihi"), x.TebligTarihi);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "PlanlananCikisTarihi"), x.PlanlananCikisTarihi);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Durum"), x.Durum);
            ExcelValueCodec.WriteText(t.Cell(i, "KararNo"), x.KararNo);
            ExcelValueCodec.WriteText(t.Cell(i, "Aciklama"), x.Aciklama);
        }
    }

    private static List<Tahsis> ReadTahsis(SheetTable t)
    {
        var list = new List<Tahsis>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "TahsisId"));
            if (string.IsNullOrEmpty(id)) continue;
            var tahsisTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "TahsisTarihi")) ?? default;
            var planlanan = ExcelValueCodec.ReadDateOnly(t.Cell(i, "PlanlananCikisTarihi"));
            list.Add(new Tahsis
            {
                TahsisId = id!,
                DaireId = ExcelValueCodec.ReadText(t.Cell(i, "DaireId")) ?? "",
                PersonelId = ExcelValueCodec.ReadText(t.Cell(i, "PersonelId")) ?? "",
                BasvuruId = ExcelValueCodec.ReadText(t.Cell(i, "BasvuruId")),
                TahsisTarihi = tahsisTarihi,
                TebligTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "TebligTarihi")),
                PlanlananCikisTarihi = planlanan
                    ?? (tahsisTarihi.Year >= 1990
                        ? tahsisTarihi.AddYears(Constants.Madde9OncekiOturmaYilSiniri)
                        : null),
                Durum = ExcelValueCodec.ReadEnum<TahsisDurumu>(t.Cell(i, "Durum")) ?? TahsisDurumu.Aktif,
                KararNo = ExcelValueCodec.ReadText(t.Cell(i, "KararNo")),
                Aciklama = ExcelValueCodec.ReadText(t.Cell(i, "Aciklama")),
            });
        }
        return list;
    }

    private static void WriteOturum(SheetTable t, List<Oturum> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "OturumId"), x.OturumId);
            ExcelValueCodec.WriteId(t.Cell(i, "TahsisId"), x.TahsisId);
            ExcelValueCodec.WriteId(t.Cell(i, "DaireId"), x.DaireId);
            ExcelValueCodec.WriteId(t.Cell(i, "PersonelId"), x.PersonelId);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "GirisTarihi"), x.GirisTarihi);
            ExcelValueCodec.WriteDateOnly(t.Cell(i, "CikisTarihi"), x.CikisTarihi);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Durum"), x.Durum);
        }
    }

    private static List<Oturum> ReadOturum(SheetTable t)
    {
        var list = new List<Oturum>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "OturumId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new Oturum
            {
                OturumId = id!,
                TahsisId = ExcelValueCodec.ReadText(t.Cell(i, "TahsisId")) ?? "",
                DaireId = ExcelValueCodec.ReadText(t.Cell(i, "DaireId")) ?? "",
                PersonelId = ExcelValueCodec.ReadText(t.Cell(i, "PersonelId")) ?? "",
                GirisTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "GirisTarihi")) ?? default,
                CikisTarihi = ExcelValueCodec.ReadDateOnly(t.Cell(i, "CikisTarihi")),
                Durum = ExcelValueCodec.ReadEnum<OturumDurumu>(t.Cell(i, "Durum")) ?? OturumDurumu.Aktif,
            });
        }
        return list;
    }

    private static void WriteCetvel(SheetTable t, List<SiraCetveli> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "CetvelId"), x.CetvelId);
            ExcelValueCodec.WriteInt(t.Cell(i, "DegerlendirmeYili"), x.DegerlendirmeYili);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "OlusturmaZamani"), x.OlusturmaZamani);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Durum"), x.Durum);
            ExcelValueCodec.WriteText(t.Cell(i, "Aciklama"), x.Aciklama);
        }
    }

    private static List<SiraCetveli> ReadCetvel(SheetTable t)
    {
        var list = new List<SiraCetveli>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "CetvelId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new SiraCetveli
            {
                CetvelId = id!,
                DegerlendirmeYili = ExcelValueCodec.ReadInt(t.Cell(i, "DegerlendirmeYili")) ?? 0,
                OlusturmaZamani = ExcelValueCodec.ReadDateTime(t.Cell(i, "OlusturmaZamani")) ?? default,
                Durum = ExcelValueCodec.ReadEnum<SiraCetveliDurumu>(t.Cell(i, "Durum")) ?? SiraCetveliDurumu.Taslak,
                Aciklama = ExcelValueCodec.ReadText(t.Cell(i, "Aciklama")),
            });
        }
        return list;
    }

    private static void WriteCetvelSatir(SheetTable t, List<SiraCetveliSatiri> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "CetvelId"), x.CetvelId);
            ExcelValueCodec.WriteInt(t.Cell(i, "Sira"), x.Sira);
            ExcelValueCodec.WriteId(t.Cell(i, "PersonelId"), x.PersonelId);
            ExcelValueCodec.WriteId(t.Cell(i, "BasvuruId"), x.BasvuruId);
            ExcelValueCodec.WriteText(t.Cell(i, "AdSoyad"), x.AdSoyad);
            ExcelValueCodec.WriteText(t.Cell(i, "Unvan"), x.Unvan);
            ExcelValueCodec.WriteText(t.Cell(i, "GorevYeri"), x.GorevYeri);
            ExcelValueCodec.WriteEnum(t.Cell(i, "MedeniHal"), x.MedeniHal);
            ExcelValueCodec.WriteInt(t.Cell(i, "CocukSayisi"), x.CocukSayisi);
            ExcelValueCodec.WriteText(t.Cell(i, "HizmetSuresi"), x.HizmetSuresi);
            ExcelValueCodec.WriteText(t.Cell(i, "BeklemeSuresi"), x.BeklemeSuresi);
            ExcelValueCodec.WriteDecimal(t.Cell(i, "ToplamPuan"), x.ToplamPuan);
            ExcelValueCodec.WriteText(t.Cell(i, "Durum"), x.Durum);
            ExcelValueCodec.WriteText(t.Cell(i, "Not"), x.Not);
            ExcelValueCodec.WriteBool(t.Cell(i, "AdCekmeGerekli"), x.AdCekmeGerekli);
        }
    }

    private static List<SiraCetveliSatiri> ReadCetvelSatir(SheetTable t)
    {
        var list = new List<SiraCetveliSatiri>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var cetvelId = ExcelValueCodec.ReadText(t.Cell(i, "CetvelId"));
            if (string.IsNullOrEmpty(cetvelId)) continue;
            list.Add(new SiraCetveliSatiri
            {
                CetvelId = cetvelId!,
                Sira = ExcelValueCodec.ReadInt(t.Cell(i, "Sira")) ?? 0,
                PersonelId = ExcelValueCodec.ReadText(t.Cell(i, "PersonelId")) ?? "",
                BasvuruId = ExcelValueCodec.ReadText(t.Cell(i, "BasvuruId")) ?? "",
                AdSoyad = ExcelValueCodec.ReadText(t.Cell(i, "AdSoyad")) ?? "",
                Unvan = ExcelValueCodec.ReadText(t.Cell(i, "Unvan")),
                GorevYeri = ExcelValueCodec.ReadText(t.Cell(i, "GorevYeri")),
                MedeniHal = ExcelValueCodec.ReadEnum<MedeniHal>(t.Cell(i, "MedeniHal")),
                CocukSayisi = ExcelValueCodec.ReadInt(t.Cell(i, "CocukSayisi")),
                HizmetSuresi = ExcelValueCodec.ReadText(t.Cell(i, "HizmetSuresi")),
                BeklemeSuresi = ExcelValueCodec.ReadText(t.Cell(i, "BeklemeSuresi")),
                ToplamPuan = ExcelValueCodec.ReadDecimal(t.Cell(i, "ToplamPuan")),
                Durum = ExcelValueCodec.ReadText(t.Cell(i, "Durum")) ?? "",
                Not = ExcelValueCodec.ReadText(t.Cell(i, "Not")),
                AdCekmeGerekli = ExcelValueCodec.ReadBool(t.Cell(i, "AdCekmeGerekli")) ?? false,
            });
        }
        return list;
    }

    private static void WriteAktarim(SheetTable t, List<Aktarim> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "AktarimId"), x.AktarimId);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "Zaman"), x.Zaman);
            ExcelValueCodec.WriteText(t.Cell(i, "Kaynak"), x.Kaynak);
            ExcelValueCodec.WriteText(t.Cell(i, "Hedef"), x.Hedef);
            ExcelValueCodec.WriteEnum(t.Cell(i, "Durum"), x.Durum);
            ExcelValueCodec.WriteInt(t.Cell(i, "BasariliSayisi"), x.BasariliSayisi);
            ExcelValueCodec.WriteInt(t.Cell(i, "HataliSayisi"), x.HataliSayisi);
            ExcelValueCodec.WriteText(t.Cell(i, "Ozet"), x.Ozet);
        }
    }

    private static List<Aktarim> ReadAktarim(SheetTable t)
    {
        var list = new List<Aktarim>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "AktarimId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new Aktarim
            {
                AktarimId = id!,
                Zaman = ExcelValueCodec.ReadDateTime(t.Cell(i, "Zaman")) ?? default,
                Kaynak = ExcelValueCodec.ReadText(t.Cell(i, "Kaynak")),
                Hedef = ExcelValueCodec.ReadText(t.Cell(i, "Hedef")),
                Durum = ExcelValueCodec.ReadEnum<AktarimDurumu>(t.Cell(i, "Durum")) ?? AktarimDurumu.Hazirlandi,
                BasariliSayisi = ExcelValueCodec.ReadInt(t.Cell(i, "BasariliSayisi")) ?? 0,
                HataliSayisi = ExcelValueCodec.ReadInt(t.Cell(i, "HataliSayisi")) ?? 0,
                Ozet = ExcelValueCodec.ReadText(t.Cell(i, "Ozet")),
            });
        }
        return list;
    }

    private static void WriteGecmisPuan(SheetTable t, List<GecmisPuanKaydi> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "KayitId"), x.KayitId);
            ExcelValueCodec.WriteId(t.Cell(i, "AktarimId"), x.AktarimId);
            ExcelValueCodec.WriteInt(t.Cell(i, "KaynakYil"), x.KaynakYil);
            ExcelValueCodec.WriteId(t.Cell(i, "PersonelId"), x.PersonelId);
            ExcelValueCodec.WriteText(t.Cell(i, "SicilNo"), x.SicilNo);
            ExcelValueCodec.WriteText(t.Cell(i, "AdSoyad"), x.AdSoyad);
            ExcelValueCodec.WriteDecimal(t.Cell(i, "KaynakPuan"), x.KaynakPuan);
            ExcelValueCodec.WriteText(t.Cell(i, "KaynakHizmetMetni"), x.KaynakHizmetMetni);
            ExcelValueCodec.WriteText(t.Cell(i, "KaynakSatir"), x.KaynakSatir);
            ExcelValueCodec.WriteText(t.Cell(i, "Aciklama"), x.Aciklama);
        }
    }

    private static List<GecmisPuanKaydi> ReadGecmisPuan(SheetTable t)
    {
        var list = new List<GecmisPuanKaydi>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "KayitId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new GecmisPuanKaydi
            {
                KayitId = id!,
                AktarimId = ExcelValueCodec.ReadText(t.Cell(i, "AktarimId")) ?? "",
                KaynakYil = ExcelValueCodec.ReadInt(t.Cell(i, "KaynakYil")) ?? 0,
                PersonelId = ExcelValueCodec.ReadText(t.Cell(i, "PersonelId")),
                SicilNo = ExcelValueCodec.ReadText(t.Cell(i, "SicilNo")) ?? "",
                AdSoyad = ExcelValueCodec.ReadText(t.Cell(i, "AdSoyad")) ?? "",
                KaynakPuan = ExcelValueCodec.ReadDecimal(t.Cell(i, "KaynakPuan")),
                KaynakHizmetMetni = ExcelValueCodec.ReadText(t.Cell(i, "KaynakHizmetMetni")),
                KaynakSatir = ExcelValueCodec.ReadText(t.Cell(i, "KaynakSatir")),
                Aciklama = ExcelValueCodec.ReadText(t.Cell(i, "Aciklama")),
            });
        }
        return list;
    }

    private static void WriteIslem(SheetTable t, List<IslemGecmisi> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            var x = list[i];
            ExcelValueCodec.WriteId(t.Cell(i, "GunlukId"), x.GunlukId);
            ExcelValueCodec.WriteDateTime(t.Cell(i, "Zaman"), x.Zaman);
            ExcelValueCodec.WriteText(t.Cell(i, "Kullanici"), x.Kullanici);
            ExcelValueCodec.WriteText(t.Cell(i, "Sayfa"), x.Sayfa);
            ExcelValueCodec.WriteText(t.Cell(i, "KayitId"), x.KayitId);
            ExcelValueCodec.WriteText(t.Cell(i, "Alan"), x.Alan);
            ExcelValueCodec.WriteText(t.Cell(i, "EskiDeger"), x.EskiDeger);
            ExcelValueCodec.WriteText(t.Cell(i, "YeniDeger"), x.YeniDeger);
            ExcelValueCodec.WriteText(t.Cell(i, "Gerekce"), x.Gerekce);
            ExcelValueCodec.WriteText(t.Cell(i, "Dayanak"), x.Dayanak);
        }
    }

    private static List<IslemGecmisi> ReadIslem(SheetTable t)
    {
        var list = new List<IslemGecmisi>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var id = ExcelValueCodec.ReadText(t.Cell(i, "GunlukId"));
            if (string.IsNullOrEmpty(id)) continue;
            list.Add(new IslemGecmisi
            {
                GunlukId = id!,
                Zaman = ExcelValueCodec.ReadDateTime(t.Cell(i, "Zaman")) ?? default,
                Kullanici = ExcelValueCodec.ReadText(t.Cell(i, "Kullanici")),
                Sayfa = ExcelValueCodec.ReadText(t.Cell(i, "Sayfa")),
                KayitId = ExcelValueCodec.ReadText(t.Cell(i, "KayitId")),
                Alan = ExcelValueCodec.ReadText(t.Cell(i, "Alan")),
                EskiDeger = ExcelValueCodec.ReadText(t.Cell(i, "EskiDeger")),
                YeniDeger = ExcelValueCodec.ReadText(t.Cell(i, "YeniDeger")),
                Gerekce = ExcelValueCodec.ReadText(t.Cell(i, "Gerekce")),
                Dayanak = ExcelValueCodec.ReadText(t.Cell(i, "Dayanak")),
            });
        }
        return list;
    }

    private static void WriteSistem(SheetTable t, List<SistemBilgisi> list)
    {
        for (var i = 0; i < list.Count; i++)
        {
            ExcelValueCodec.WriteText(t.Cell(i, "Anahtar"), list[i].Anahtar);
            ExcelValueCodec.WriteText(t.Cell(i, "Deger"), list[i].Deger);
        }
    }

    private static List<SistemBilgisi> ReadSistem(SheetTable t)
    {
        var list = new List<SistemBilgisi>();
        for (var i = 0; i < t.RowCount; i++)
        {
            var a = ExcelValueCodec.ReadText(t.Cell(i, "Anahtar"));
            if (string.IsNullOrEmpty(a)) continue;
            list.Add(new SistemBilgisi
            {
                Anahtar = a!,
                Deger = ExcelValueCodec.ReadText(t.Cell(i, "Deger")) ?? "",
            });
        }
        return list;
    }
}
