# Açık konular (AK-00 … AK-15)

Kaynak: `Constants.AcikKonular` / `Politikalar`. Depoda `AcikKonular` ve `Politikalar` sayfalarında tutulur; Ayarlar’dan izlenir.

| Kod | Başlık | Bağlı politika / davranış |
|-----|--------|---------------------------|
| AK-00 | Kaynak metninin güncelliği | RG karşılaştırması yok |
| AK-01 | Ay ve gün bakiyelerinin oranlanması | `ORANLAMA` |
| AK-02 | Yuvarlama | `YUVARLAMA` — yoksa toplam kesinleşmez |
| AK-03 | Önceki lojman kullanımı ve bekleme başlangıcı | dipnot 2; çoklu dönem inceleme |
| AK-04 | Gelir kapsamı ve eşik | `GELIR_KAPSAMI`, `GELIR_KATSAYI_TARIHI` |
| AK-05 | Çocukların uygunluğu ve yaş referans tarihi | `COCUK_YAS_REFERANS` |
| AK-06 | Gazilik ve şehit yakınlığının sayımı | `SEHIT_GAZI_SAYIMI` |
| AK-07 | 11 ve 12 numaralı beyanların sonucu | puana etki yok; sonuç kuralı açık |
| AK-08 | 13 numaralı beyan (eşin kapsamdaki kurumda çalışması) | puana etki yok |
| AK-09 | Hesaba esas tarih | hesap için zorunlu |
| AK-10 | Dönemden süre hesabı | `SURE_HESAP` |
| AK-11 | Bekleme sürecini etkileyebilecek olaylar | olay kaydı → inceleme; otomatik etki yok |
| AK-12 | Mal bildirimi karşılaştırması | kontrol uyarısı; otomatik karşılaştırma yok |
| AK-13 | Durum değişikliği beyannamesi | süreç modeli kısmi |
| AK-14 | Form madde 15 ile Cetvel (f) kapsamı | anne/baba dışı “diğer” inceleme |
| AK-15 | Eşit puanda sıralama | Madde 9: hizmet sonra **ad çekme**; kura üretilmez |
| AK-16 | Hedef Windows sürümü / mimari | Derleme: Windows 10.0.26300 x64. Diğer sürümler ve x86/ARM doğrulanmadı. |
| AK-17 | Beyanname checkbox hücreleri | Şablondaki bazı M18/M19/tasdik hücreleri görsel doğrulama bekliyor |

Tümü uygulama açılışında **Açık** olarak tohumlanır; kapanış Ayarlar’da dayanakla yapılır.

## Hesaplama doğrulama durumu

Politikalar (`ORANLAMA`, `YUVARLAMA`, `SURE_HESAP`, gelir/çocuk/şehit sayımı) dayanakla onaylanmadan **toplam puan kesinleşmez**. Bu bilinçli davranıştır; mevzuatta payda/yuvarlama yazılmadığı için uydurulmamıştır.
