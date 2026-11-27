# Beyanname alan eşleştirmesi

Kaynak: (5) sayılı cetvel (EK-5). Model: `Basvuru` + ilişkili tablolar. Şablon hücreleri: `BeyannameYazici`.

## Madde 1–22 özeti

| Madde | Alan | Model / depo | Cetvel bent |
|------:|------|--------------|-------------|
| 1 | Ad soyad | `M01_AdSoyad` | — |
| 2 | Sicil no | `M02_SicilNo` | — |
| 3 | Görev unvanı | `M03_GorevUnvani` | — |
| 4 | Görev yeri | `M04_GorevYeri` | — |
| 5 | Kamu hizmet süresi (y/a/g) | `M05_*` + `HizmetDonemleri` | **(b)** |
| 6 | Önceki kamu konutu kullanımı | `M06_*` + `OncekiLojman` | **(c)** |
| 7 | Bekleme süresi | `M07_*` + `BeklemeSurecleri` | **(h)** |
| 8 | Medeni hal | `M08_MedeniHal` | **(d)** |
| 9 | Yerel/mücavir alanda konut | `M09_Var`, `M09_Adet` | **(i)** |
| 10 | Diğer yerlerde konut | `M10_Var`, `M10_Adet` | **(j)** |
| 11 | Disiplin cezası | `M11_DisiplinCezasi` | puana yok (AK-07) |
| 12 | Mahkûmiyet | `M12_Mahkumiyet` | puana yok (AK-07) |
| 13 | Eş kapsamdaki kurumda | `M13_EsKapsamdaCalisiyor` | puana yok (AK-08) |
| 14 | Çocuk sayısı | `M14_CocukSayisi` + `AileFertleri` | **(e)** |
| 15 | Diğer aile ferdi sayısı | `M15_AileFerdiSayisi` + `AileFertleri` | **(f)** |
| 16 | Engelli personel | `M16_*` + belge | **(k)** |
| 17 | Ailede engelli | `M17_*` + `AileFertleri` | **(k)** |
| 18 | Gazi / şehit yakını | `M18_*` | **(l)** |
| 19 | Şehit yakınlığı türü | `M19_*` | **(l)** |
| 20 | Yıllık gelir | `M20_YillikGelir` + `Gelirler` | **(g)** |
| 21 | Aile fertleri tablosu | `AileFertleri` | **(e)(f)(k)** |
| 22 | Bodrum / tercih | `M22_BodrumIster` + `Tercihler` | puan yok |

İletişim (cep/iş telefonu, adres) kimlik bölümünde; imza/tasdik alanları ayrı.

## Dipnot 1–8 (uygulama eşlemesi)

| Dipnot | Uygulamadaki kullanım |
|-------:|------------------------|
| 1 | Hizmet / önceki lojman dönemlerinde `KapsamDurumu` (Kanun kapsamı) |
| 2 | Bekleme başlangıcı; önceki lojman çıkışı sonrası doğrulama (AK-03) |
| 3 | Çocuk uygunluğu: yaş, öğrenim, SGK, medeni hal, malullük (`Uygunluk.Cocuk`) |
| 4 | Anne/baba: bakmakla yükümlü, SGK yok, birlikte oturacak (`Uygunluk.Ebeveyn`) |
| 5–6 | Formda kişi uygunluğuyla ilişkili; ayrı politika sınıfı yok — engel/bakım belgelerine bağlı kontroller |
| 7 | Gazilik / şehit yakını belgesi doğrulaması |
| 8 | Madde 20 gelir toplamı (aylık×12 vb.); `GELIR_KAPSAMI` politikasıyla (g) kapsamı ayrılır |

Boş alan **sıfır / hayır sayılmaz**.
