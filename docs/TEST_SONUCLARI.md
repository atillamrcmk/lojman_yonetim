# Test sonuçları

Komut: `dotnet test` (çözüm kökü).

| Tarih | Başarılı | Başarısız | Atlanan | Toplam |
|-------|---------:|----------:|--------:|-------:|
| 2026-11-25 | 12 | 0 | 0 | 12 |

## Kapsanan testler

**ExcelDataStore (4):** round-trip (Türkçe karakter, ondalık, tarih, sicil ön sıfır); dış değişiklikte sessiz üzerine yazmama; süre/ondalık aktarım ayrıştırma; boş çalışma kitabı tohumlama.

**PuanHesaplayici (8):** eş +6; çocuk en fazla iki; eksik veri ≠ 0; engelli +40; eşit puan+hizmette `AdCekmeGerekli`; mülga (a) kalem yok; hesaba esas tarih zorunlu; yuvarlama yoksa toplam kesinleşmez.

## UI

| Kontrol | Sonuç |
|---------|--------|
| `LojmanYonetimi.exe` self-contained açılış (win-x64) | Süreç ayakta kaldı (pid doğrulandı, 2026-11-24) |
| Referans görsellerle ekran görüntüsü karşılaştırması | **Yapılmadı** |
| 1366×768 / %125 / %150 ölçek | Manuel doğrulama bekliyor |
