# Hesaplama kuralları

Motor: `PuanHesaplayici`. **(a) mülga** — kalem yok. Toplam yalnız tüm kalemler `Hesaplandi` **ve** `YUVARLAMA` doğrulanmışsa kesinleşir.

Genel: ilgili beyanname bölümü kontrol edilmeden kalem hesaplanmaz. Eksik veri → bekleme/inceleme; sessiz 0 yok.

| Kod | Bent | Girdiler | Formül (kod) | Tarih bağı | İstisna / not | Eksik veri | Doğrulama | Örnek test |
|-----|------|----------|--------------|------------|---------------|------------|-----------|------------|
| B | (b) +5/yıl | Hizmet dönemleri | yıl×5 (oranlı) | hesaba esas | kapsam + doğrulanmış dönem | dönem yok → bekle | **doğrulanmadı** (SURE/ORANLAMA) | hizmet süresi bilgisi |
| C | (c) −3/yıl | Önceki lojman | yıl×(−3) | hesaba esas | açık çıkış → inceleme; ≥5 yıl Madde 9 uyarısı | beyan var kayıt yok → bekle; 0 beyan → 0 | **doğrulanmadı** | — |
| D | (d) +6 | Medeni hal | Evli→6 else 0 | — | — | boş → bekle | bent metni açık | `Es_icin_alti_puan` |
| E | (e) +3≤2 | Çocuklar | min(uygun,2)×3 | çocuk yaş ref. pol. | dipnot 3 | kayıt/beyan uyumsuz → bekle | **COCUK_YAS** doğrulanmadı | `Cocuk_puani_en_fazla_iki` |
| F | (f) +1 | Anne/baba vb. | uygun×1 | — | yalnız anne/baba (AK-14) | boş sayı/kayıt → bekle | **doğrulanmadı** (AK-14) | — |
| G | (g) −1 | Gelir + katsayı | toplam > 15000×katsayı → −1 | katsayı tarihi pol. | kira dışı sürekli | tutar/kapsam belirsiz → bekle | **GELIR_*** doğrulanmadı | — |
| H | (h) +1/yıl | Bekleme süreci | yıl×1 | hesaba esas | olaylar AK-11 inceleme | başlangıç yok → bekle | **doğrulanmadı** | — |
| I | (i) −15 | M09 | adet×(−15) | — | Hayır+adet≠0 hata | boş → bekle | bent metni açık | — |
| J | (j) −10 | M10 | adet×(−10) | — | aynı | boş → bekle | bent metni açık | — |
| K | (k) +40 | M16/M17 + rapor | uygun kişi×40 | çocuk ref. (gerekirse) | %40+ rapor | rapor yok → bekle | rapor eşiği metinde | `Engelli_personel_rapor_ile_kirk_puan` |
| L | (l) +40 | M18/M19 + belge | 1 veya N×40 (pol.) | — | çoklu statü pol. | belge yok → bekle | **SEHIT_GAZI** doğrulanmadı | — |

## Politikalar (varsayılan: doğrulanmamış)

| Politika | Seçenekler | Etki | Durum |
|----------|------------|------|-------|
| `SURE_HESAP` | BITIS_HARIC / BITIS_DAHIL | dönem → y/a/g | **doğrulanmadı** |
| `ORANLAMA` | AY12_GUN360 / AY12_GUN365 | (b)(c)(h) ay-gün | **doğrulanmadı** |
| `YUVARLAMA` | YOK / IKI_HANE / UC_HANE | toplam | yoksa toplam kesin değil |
| `GELIR_KAPSAMI` | CETVEL4_G / BEYANNAME_DIPNOT8 | (g) toplam | **doğrulanmadı** |
| `GELIR_KATSAYI_TARIHI` | BEYANNAME / HESABA_ESAS | eşik tarihi | **doğrulanmadı** |
| `COCUK_YAS_REFERANS` | HESABA_ESAS / BEYANNAME | dipnot 3 yaş | **doğrulanmadı** |
| `SEHIT_GAZI_SAYIMI` | HER_STATU / KISI_BASI | (l) | **doğrulanmadı** |

Testlerde politikalar geçici seçilir; üretimde Ayarlar’dan dayanaklı doğrulama gerekir.
