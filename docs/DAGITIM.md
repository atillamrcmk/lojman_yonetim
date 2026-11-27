# Dağıtım

## Yayın

Self-contained, tek klasör (hedef makinede .NET SDK / Visual Studio / Python / Excel kurulumu gerekmez):

```powershell
dotnet publish src\Lojman.Desktop\Lojman.Desktop.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o dist\LojmanYonetimi-win-x64
```

Hazır paket: `dist\LojmanYonetimi-win-x64\LojmanYonetimi.exe` (~71 MB, single-file).

## Veri konumu

Dağıtımda: `%LocalAppData%\AziziyeLojman\LojmanVerileri.xlsx`  
Yedekler aynı klasör altında tutulur. Geliştirme çalıştırmasında çözüm kökündeki `data\` kullanılır.

## Doğrulanan ortam

| Öğe | Durum |
|-----|--------|
| Windows x64, derleme makinesi `10.0.26300` | doğrulandı (bu makinede derleme/test) |
| Diğer Windows sürümleri | **iddia edilmiyor** |
| win-arm64 / x86 | test edilmedi |

ClosedXML ile xlsx okunur/yazılır; Microsoft Excel kurulumu şart değildir. Beyanname şablonu (`21.5.848345-Ek.XLSX`) yazdırma için opsiyonel; yoksa şablon yazımı hata verir, ana uygulama çalışmaya devam eder.
