# Lojman Yonetimi - tasinabilir (flas / masaustu) paket
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host "Uygulama kapatiliyor (varsa)..."
Get-Process -Name "LojmanYonetimi","Lojman.Desktop" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 800

$dist = Join-Path $root "dist\LojmanYonetimi-win-x64"
$desktop = [Environment]::GetFolderPath("Desktop")
$masa = Join-Path $desktop "LojmanYonetimi"
$flashReady = Join-Path $root "dist\FLASH_KOPYALA"

Write-Host "Yayimlaniyor (self-contained win-x64)..."
dotnet publish "src\Lojman.Desktop\Lojman.Desktop.csproj" -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -o $dist
if ($LASTEXITCODE -ne 0) { throw "Publish basarisiz" }

$dataSrc = Join-Path $root "data\LojmanVerileri.xlsx"
$dataDstDir = Join-Path $dist "data"
New-Item -ItemType Directory -Force -Path $dataDstDir | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $dataDstDir "Yedekler") | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $dataDstDir "logs") | Out-Null

if (Test-Path $dataSrc) {
    Copy-Item $dataSrc (Join-Path $dataDstDir "LojmanVerileri.xlsx") -Force
    Write-Host "Guncel veri kopyalandi."
} else {
    Write-Host "Uyari: kaynak veri yok; ilk acilista bos dosya olusur."
}

$docsSrc = Join-Path $root "docs"
if (Test-Path $docsSrc) {
    $docsDst = Join-Path $dist "docs"
    New-Item -ItemType Directory -Force -Path $docsDst | Out-Null
    Copy-Item (Join-Path $docsSrc "*") $docsDst -Recurse -Force -ErrorAction SilentlyContinue
}
$kullanim = Join-Path $root "docs\NASIL_KULLANILIR.txt"
if (Test-Path $kullanim) {
    Copy-Item $kullanim (Join-Path $dist "NASIL_KULLANILIR.txt") -Force
}

$oku = @"
Lojman Yonetimi - Tasinabilir Kurulum
=====================================

BU KLASORU OLDUGU GIBI KOPYALAYIN
- USB flash bellege veya
- Diger bilgisayarin Masaustu\LojmanYonetimi klasorune

CALISTIRMA
1) LojmanYonetimi.exe dosyasina cift tiklayin
   (veya BASLAT.bat)

.NET KURULUMU GEREKMEZ
- Paket self-contained (Windows 10/11 x64)

VERILER
- Tum kayitlar bu klasordeki data\LojmanVerileri.xlsx icindedir
- Yedekler: data\Yedekler\
- Veriyi baska yere tasirsaniz data klasorunu de birlikte tasiyin

KURULUM (istege bagli)
- KURULUM_MASAUSTU.bat calistirin -> Masaustu\LojmanYonetimi kopyalanir

NOT
- Ayni anda tek kopya calisir
- Antivirus ilk acilista uyari verirse yine de calistir secin
"@
[System.IO.File]::WriteAllText((Join-Path $dist "OKU.txt"), $oku, [System.Text.UTF8Encoding]::new($false))

$baslat = "@echo off`r`ncd /d `"%~dp0`"`r`nstart `"`" `"LojmanYonetimi.exe`"`r`n"
[System.IO.File]::WriteAllText((Join-Path $dist "BASLAT.bat"), $baslat, [System.Text.Encoding]::ASCII)

$kurulum = @"
@echo off
setlocal
set SRC=%~dp0
set DEST=%USERPROFILE%\Desktop\LojmanYonetimi
echo.
echo Lojman Yonetimi masaustune kopyalaniyor...
echo Hedef: %DEST%
echo.
if exist "%DEST%\LojmanYonetimi.exe" (
  echo Mevcut kurulum bulundu. Uzerine yazilacak.
)
mkdir "%DEST%" 2>nul
xcopy "%SRC%*" "%DEST%\" /E /I /Y /H /Q
if errorlevel 1 (
  echo Kopyalama basarisiz.
  pause
  exit /b 1
)
echo.
echo Tamam. Masaustu\LojmanYonetimi klasorunden BASLAT.bat veya LojmanYonetimi.exe ile acin.
echo.
pause
explorer "%DEST%"
"@
[System.IO.File]::WriteAllText((Join-Path $dist "KURULUM_MASAUSTU.bat"), $kurulum, [System.Text.Encoding]::ASCII)

if (Test-Path $flashReady) { Remove-Item $flashReady -Recurse -Force }
New-Item -ItemType Directory -Force -Path $flashReady | Out-Null
Copy-Item (Join-Path $dist "*") $flashReady -Recurse -Force

# Masaustune kur: mevcut data\ korunur (kullanici kayitlari silinmesin)
New-Item -ItemType Directory -Force -Path $masa | Out-Null
$masaData = Join-Path $masa "data\LojmanVerileri.xlsx"
$tmpData = $null
if (Test-Path $masaData) {
    $tmpData = Join-Path $env:TEMP ("LojmanVerileri_koru_" + [guid]::NewGuid().ToString("N") + ".xlsx")
    Copy-Item $masaData $tmpData -Force
}
Get-ChildItem $masa -Force | Where-Object { $_.Name -ne "data" } | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
Copy-Item (Join-Path $dist "*") $masa -Recurse -Force
if ($tmpData -and (Test-Path $tmpData)) {
    New-Item -ItemType Directory -Force -Path (Join-Path $masa "data") | Out-Null
    Copy-Item $tmpData (Join-Path $masa "data\LojmanVerileri.xlsx") -Force
    Remove-Item $tmpData -Force -ErrorAction SilentlyContinue
    Write-Host "Mevcut masaustu verisi korundu."
}

$lnkPath = Join-Path $desktop "Lojman Yonetimi.lnk"
try {
    $w = New-Object -ComObject WScript.Shell
    $lnk = $w.CreateShortcut($lnkPath)
    $lnk.TargetPath = Join-Path $masa "LojmanYonetimi.exe"
    $lnk.WorkingDirectory = $masa
    $lnk.Description = "Aziziye Acik CIK - Lojman Yonetimi"
    $lnk.Save()
} catch {
    Write-Host "Kisayol olusturulamadi (onemsiz): $_"
}

Write-Host ""
Write-Host "Hazir:"
Write-Host "  Masaustu paket : $masa"
Write-Host "  Flas kopyasi   : $flashReady"
Write-Host "  Dist           : $dist"
Write-Host "  Kisayol        : $lnkPath"
Write-Host ""
Write-Host "Flasa: dist\FLASH_KOPYALA klasorunun tamamini USB'ye kopyalayin."
Write-Host "Diger PC: USB'den KURULUM_MASAUSTU.bat calistirin veya klasoru Masaustu'ne kopyalayin."
