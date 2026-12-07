param([switch]$ForcePlaceholder)
$ErrorActionPreference = "Stop"
$RootDir = Split-Path -Parent $PSScriptRoot
$DistDir = Join-Path $RootDir "dist"
$ExePath = Join-Path $DistDir "PDFPack.exe"
$PdfiumDist = Join-Path $DistDir "pdfium.dll"
$ManifestSrc = Join-Path $RootDir "store\msix\AppxManifest.xml"
$AssetsSrc = Join-Path $RootDir "store\msix\Assets"

if (-not (Test-Path $ExePath) -or -not (Test-Path $PdfiumDist)) { throw "Missing $ExePath or $PdfiumDist. Run .\scripts\build.ps1 first." }
$ManifestText = Get-Content $ManifestSrc -Raw
if (-not $ForcePlaceholder -and $ManifestText -match "PLACEHOLDER") {
    throw "AppxManifest.xml still contains PLACEHOLDER notice. Reserve 'PDFPack by GrafiGrow' in Partner Center first."
}
$MakeAppx = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin\*\x64\makeappx.exe" -ErrorAction SilentlyContinue | Sort-Object FullName -Descending | Select-Object -First 1
if (-not $MakeAppx) { throw "makeappx.exe not found" }

$StageDir = Join-Path $DistDir "msix-stage"
if (Test-Path $StageDir) { Remove-Item -Recurse -Force $StageDir }
New-Item -ItemType Directory -Force -Path (Join-Path $StageDir "Assets") | Out-Null
Copy-Item $ExePath (Join-Path $StageDir "PDFPack.exe") -Force
Copy-Item $PdfiumDist (Join-Path $StageDir "pdfium.dll") -Force
Copy-Item $ManifestSrc (Join-Path $StageDir "AppxManifest.xml") -Force
Copy-Item "$AssetsSrc\*" (Join-Path $StageDir "Assets") -Force

$OutMsix = Join-Path $DistDir "PDFPackByGrafiGrow.msix"
if (Test-Path $OutMsix) { Remove-Item -Force $OutMsix }
& $MakeAppx.FullName pack /o /d $StageDir /p $OutMsix
if ($LASTEXITCODE -ne 0) { throw "makeappx failed" }
Write-Host "Packed: $OutMsix" -ForegroundColor Green
