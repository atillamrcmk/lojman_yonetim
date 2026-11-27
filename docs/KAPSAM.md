# Kapsam (v1)

**Lojman Yönetimi**, Aziziye Açık Ceza İnfaz Kurumu için sıra tahsisli kamu konutu başvurularını, (4) sayılı cetvel puanlamasını ve lojman envanterini **çevrimdışı** yöneten Windows masaüstü uygulamasıdır.

## Dört menü

| Menü | İş |
|------|-----|
| Başvurular | Yıllık beyanname, kontrol, puan dökümü, Excel aktarım |
| Puan Sıralaması | Onaylı + kesin hesaplı başvuruların sıra cetveli |
| Lojman Yönetimi | Bölge / blok / daire, tahsis ve oturum |
| Ayarlar ve Yedekleme | Veri yolu, yedek, katsayı, politikalar, açık konular |

## Veri

Tek depo: `LojmanVerileri.xlsx` (ClosedXML). Geliştirmede `./data`, dağıtımda `%LocalAppData%\AziziyeLojman`. Excel uygulaması gerekmez.

## v1’de olanlar

- (5) sayılı cetvel alanlarına dayalı beyanname kaydı ve bölüm kontrolleri
- (4) sayılı cetvel bentleri **(b)–(l)** puan motoru; **(a) mülga**, kalem üretilmez
- Politika doğrulaması olmadan **kesin toplam puan üretilmez**
- Sıra cetveli: eşit puanda hizmet süresi; ikisi de eşitse **ad çekme gerekli** bayrağı — **otomatik kura yok**
- Lojman envanteri, yedekleme, memur maaş katsayısı kaydı
- Birim testler (puan + Excel depo)

## v1’de olmayan / sınırlar

- Puanlama, politikalar (AK-01…AK-06 vb.) kaynakla doğrulanmadan **nihai kabul edilmez**
- Resmî Gazete karşılaştırması yapılmadı (AK-00)
- Otomatik ad çekme / kura sonucu yok
- UI ekran görüntüsü doğrulaması bu dokümantasyonda yok
