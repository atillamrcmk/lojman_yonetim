# Lojman Yönetimi

Aziziye Açık Ceza İnfaz Kurumu için **sıra tahsisli kamu konutu** başvuru, (4) sayılı cetvel puanlama, sıralama ve lojman envanteri uygulaması.

- **Platform:** Windows · .NET 8 WinForms  
- **Veri:** Çevrimdışı Excel depo (`LojmanVerileri.xlsx`)  
- **Dağıtım:** Self-contained `win-x64` paket / USB kopyası  

> **Önemli:** Puanlama, Ayarlar’daki politikalar kaynakla doğrulanmadan ve açık konular (özellikle AK-00) kapanmadan **nihai kabul edilmemelidir**. Cetvel **(a)** mülgadır. Eşit puanda **otomatik kura yoktur** (Madde 9 → hizmet, sonra ad çekme).

---

## Ekran görüntüleri

### Başvurular

Yıl listesi, durum ve puan özeti. Onaylı bir başvuru açılıp düzeltilebilir; **Güncelle ve Yeniden Hesapla** yeni puanı yazar.

![Başvurular](docs/screenshots/01-basvurular.png)

### Beyanname (tek sayfa)

Kimlik, hizmet, aile, gelir, tercih, belge ve puan aynı formda. Sol menü ilgili bölüme kaydırır.

![Beyanname](docs/screenshots/02-beyanname.png)

### Gelir — eşik üstü −1

Yıllık gelir eşiğin üstündeyse **Eşik üstü (−1 puan işle)** cetvel **(g)** puanına −1 yazar ve hesabı yeniler. Tekrar basınca işaret kalkar.

![Gelir ve eşik üstü](docs/screenshots/03-gelir-esik.png)

### Puan dökümü (4 sayılı cetvel)

Kalem bazında (b)–(l) puanlar, kullanılan girdi ve durum. Oranlama varsayılanı: **ay/12 + gün/360** (`AY12_GUN360`).

![Puan dökümü](docs/screenshots/03-puan-dokumu.png)

### Puan sıralaması

Yıl cetveli. Eşit puanda hizmet süresi öne geçer; ikisi de eşitse ad çekme gerekir, otomatik kura yoktur.

![Puan sıralaması](docs/screenshots/04-siralama.png)

### Lojman envanteri

Daire kartları tahsis türüne göre renklenir: **Sıra**, **Görev**, **Hizmet**, **Özel**. Sıra tahsisinde planlanan çıkış girişten 5 yıl sonradır. Daire detayında oturanın iletişim bilgisi de görünür.

![Lojman envanteri](docs/screenshots/05-lojman.png)

### Ayarlar ve yedekleme

Yedek al / geri yükle, memur maaş katsayısı, hesaplama politikaları.

![Ayarlar ve yedekleme](docs/screenshots/06-ayarlar.png)

---

## Özellikler

| Modül | Ne yapar |
|-------|----------|
| **Başvurular** | İlk başvuru / yıllık yenileme, tek sayfa beyanname, kaydet ve yeniden hesapla |
| **Puan sıralaması** | Yıl bazlı cetvel; tüm yıllar özeti |
| **Lojman yönetimi** | Bölge–blok–daire, sıra / görev / hizmet / özel tahsis, giriş, **5 yıl planlanan çıkış** (yalnız sıra), transfer |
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
