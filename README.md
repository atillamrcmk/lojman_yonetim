# Lojman Yönetimi

Aziziye Açık Ceza İnfaz Kurumu için **sıra tahsisli kamu konutu** başvuru, (4) sayılı cetvel puanlama, sıralama ve lojman envanteri uygulaması.

- **Platform:** Windows · .NET 8 WinForms  
- **Veri:** Çevrimdışı Excel depo (`LojmanVerileri.xlsx`)  
- **Dağıtım:** Self-contained `win-x64` paket / USB kopyası  

> **Önemli:** Puanlama, Ayarlar’daki politikalar kaynakla doğrulanmadan ve açık konular (özellikle AK-00) kapanmadan **nihai kabul edilmemelidir**. Cetvel **(a)** mülgadır. Eşit puanda **otomatik kura yoktur** (Madde 9 → hizmet, sonra ad çekme).

---

## Ekran görüntüleri

### Lojman envanteri (blok / daire / yerleşim)

Bölge–blok–daire kartları, personel yerleştirme, çıkış ve transfer. Tahsiste **planlanan çıkış = giriş + 5 yıl** (Yön. Madde 9/4).

![Lojman Yönetimi — daire kartları ve yerleşim](docs/screenshots/01-lojman-yonetimi.png)

### Beyanname — hizmet ve sıra bekleme

Hizmet süresi, önceki lojman kullanımı ve bekleme. Bekleme puanı **sıraya ilk girdiği gün → puanın kesildiği gün** aralığından hesaplanır.

![Beyanname — Hizmet / sıra bekleme](docs/screenshots/02-beyanname-hizmet.png)

### Puan dökümü (4 sayılı cetvel)

Kalem bazında (b)–(l) puanlar, kullanılan girdi ve durum. Oranlama varsayılanı: **ay/12 + gün/360** (`AY12_GUN360`).

![Puan dökümü](docs/screenshots/03-puan-dokumu.png)

### Aile / engel / gazi

Medeni hâl, çocuk, engellilik, gazi–şehit yakınlığı. **Madde 13 (eş çalışıyor) puana etki etmez**; gelir eşiği aşılırsa cetvel **(g) −1**.

![Aile ve özel durumlar](docs/screenshots/05-aile-ozel-durum.png)

### Ayarlar, yedekleme ve politikalar

Veri yolu, yedek al / geri yükle, memur maaş katsayısı, hesaplama politikaları ve açık konular.

![Ayarlar ve yedekleme](docs/screenshots/04-ayarlar-yedekleme.png)

---

## Özellikler

| Modül | Ne yapar |
|-------|----------|
| **Başvurular** | İlk başvuru / yıllık yenileme, beyanname adımları, kaydet & hesapla |
| **Puan sıralaması** | Yıl bazlı cetvel; tüm yıllar özeti |
| **Lojman yönetimi** | Bölge–blok–daire, tahsis, giriş, **5 yıl planlanan çıkış**, transfer |
| **Ayarlar** | Yedek, katsayı, politika doğrulama, verileri sıfırlama |

### Puan özeti (cetvel)

| Bent | Konu | Puan |
|------|------|------|
| (b) | Hizmet yılı | +5 / yıl |
| (c) | Önceki lojman | −3 / yıl |
| (d) | Eş | +6 |
| (e) | Çocuk (en çok 2) | +3 / çocuk |
| (f) | Diğer aile ferdi | +1 |
| (g) | Gelir eşiği üstü | −1 |
| (h) | Bekleme yılı | +1 / yıl |
| (i)/(j) | Elverişli konut | −15 / −10 |
| (k)/(l) | Engel / gazi–şehit | +40 |

Gün–ay bakiyeleri oranlanır (`yıl + ay/12 + gün/360` veya ayarlardan 365).

---

## Kurulum (son kullanıcı)

1. `dist/FLASH_KOPYALA` klasörünü USB’ye kopyalayın **veya** masaüstündeki `LojmanYonetimi` paketini kullanın.  
2. Diğer PC’de `KURULUM_MASAUSTU.bat` çalıştırın (veya klasörü Masaüstü’ne kopyalayın).  
3. `LojmanYonetimi.exe` ile açın. Veri `data/` altında kalır (taşınabilir).

Geliştirici yayını:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-win-x64.ps1
```

Ayrıntı: [docs/DAGITIM.md](docs/DAGITIM.md) · kullanıcı özeti: [docs/NASIL_KULLANILIR.txt](docs/NASIL_KULLANILIR.txt)

---

## Geliştirme

```powershell
dotnet build LojmanYonetimi.sln
dotnet test
dotnet run --project src\Lojman.Desktop\Lojman.Desktop.csproj
```

Geliştirmede veri: `./data/LojmanVerileri.xlsx` (gitignore’da; yerelde oluşur).

### Çözüm yapısı

```
src/Lojman.Domain          # modeller, cetvel sabitleri
src/Lojman.Application     # puan motoru, başvuru / lojman servisleri
src/Lojman.Infrastructure  # Excel I/O, raporlar
src/Lojman.Desktop         # WinForms arayüz
docs/                      # mevzuat eşlemesi, kurallar, ekran görüntüleri
resources/kaynaklar/       # mevzuat metin kopyaları
scripts/                   # publish-win-x64.ps1
```

---

## Dokümantasyon

| Dosya | İçerik |
|-------|--------|
| [docs/KAPSAM.md](docs/KAPSAM.md) | Ürün kapsamı |
| [docs/MEVZUAT_KAYNAKLARI.md](docs/MEVZUAT_KAYNAKLARI.md) | Mevzuat URL / yerel kopyalar |
| [docs/BEYANNAME_ALAN_ESLESTIRMESI.md](docs/BEYANNAME_ALAN_ESLESTIRMESI.md) | Madde 1–22 |
| [docs/HESAPLAMA_KURALLARI.md](docs/HESAPLAMA_KURALLARI.md) | Puan kuralları |
| [docs/ACIK_KONULAR.md](docs/ACIK_KONULAR.md) | AK-00…AK-17 |
| [docs/VERI_MODELI.md](docs/VERI_MODELI.md) | Varlıklar |
| [docs/EXCEL_SEMASI.md](docs/EXCEL_SEMASI.md) | Excel sayfaları |
| [docs/KULLANIM.md](docs/KULLANIM.md) | Günlük kullanım |
| [docs/DAGITIM.md](docs/DAGITIM.md) | Yayın |

---

## Lisans / kullanım

Kurum içi lojman sıra tahsisi işlemleri içindir. Puan sonuçlarını mevzuat ve kurum onaylı politikalarla doğrulamadan kesin işlem yapmayın.
