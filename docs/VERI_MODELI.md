# Veri modeli

Aggregate kök: `VeriDepo`. Kalıcı depo: Excel sayfaları (`EXCEL_SEMASI.md`).

## Ana ilişkiler

```
Personel 1──* Basvuru
Personel 1──* BeklemeSureci 1──* BeklemeOlayi
Basvuru 1──* AileFerdi
Basvuru 1──* Belge (FertId opsiyonel)
Basvuru 1──* GelirKalemi
Basvuru 1──* KonutBeyani
Basvuru 1──* Tercih
Basvuru 1──* BasvuruKontrol
Basvuru 1──* Hesaplama 1──* PuanKalemi
Personel 1──* HizmetDonemi
Personel 1──* OncekiLojmanKullanimi

LojmanBolge 1──* Blok 1──* Daire
Daire 1──* Tahsis 1──* Oturum
Tahsis → Personel, Basvuru?

SiraCetveli 1──* SiraCetveliSatiri → Basvuru/Personel
```

## Diğer koleksiyonlar

| Varlık | Rol |
|--------|-----|
| Katsayi | Memur maaş katsayısı (gelir eşiği) |
| Politika | Hesap yöntem seçenekleri + doğrulama durumu |
| AcikKonu | AK-00…AK-15 |
| Aktarim | Excel listeden içe aktarım kaydı |
| IslemGecmisi | Denetim izi |
| SistemBilgisi | Örn. `SemaSurumu=2` |

Kimlikler metin önekli (`PRS-`, `BSV-`, …). Sicil no metin (ön sıfır korunur).
