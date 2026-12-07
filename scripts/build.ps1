param(
    [string]$Version = "1.0.0",
    [switch]$SkipInstaller
)

$ErrorActionPreference = "Stop"

$RootDir = Split-Path -Parent $PSScriptRoot
$SrcDir = Join-Path $RootDir "src"
$LibDir = Join-Path $RootDir "lib"
$AssetsDir = Join-Path $RootDir "assets"
$DistDir = Join-Path $RootDir "dist"
$PortableStage = Join-Path $DistDir "portable\PDFPack-v$Version-Portable"

Write-Host "==> Building PDFPack v$Version" -ForegroundColor Cyan

$Csc = @("$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe", "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $Csc) { throw "Could not find csc.exe (.NET Framework 4.x)." }

$PdfSharpDll = Join-Path $LibDir "PdfSharp.dll"
if (-not (Test-Path $PdfSharpDll)) { throw "Missing $PdfSharpDll" }
$PdfiumDll = Join-Path $LibDir "pdfium.dll"
$PdfiumGz = Join-Path $LibDir "pdfium.dll.gz"
if (-not (Test-Path $PdfiumDll) -or -not (Test-Path $PdfiumGz)) { throw "Missing $PdfiumDll or $PdfiumGz" }
Write-Host "    Renderer: Embedded MIT PdfSharp + Apache-2.0 Chromium PDFium (100% CPU, zero GPU crashes)." -ForegroundColor Green

New-Item -ItemType Directory -Force -Path $DistDir | Out-Null
$OutExe = Join-Path $DistDir "PDFPack.exe"
$IconPath = Join-Path $AssetsDir "app.ico"
$ManifestPath = Join-Path $SrcDir "app.manifest"
$CsFiles = Get-ChildItem -Path $SrcDir -Filter "*.cs" | ForEach-Object { $_.FullName }

$CscArgs = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:x64",
    "/codepage:65001",
    "/utf8output",
    "/r:System.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Core.dll",
    "/r:$PdfSharpDll",
    "/resource:$PdfSharpDll,PDFPack.PdfSharp.dll",
    "/resource:$PdfiumGz,PDFPack.pdfium.dll.gz",
    "/win32manifest:$ManifestPath",
    "/out:$OutExe"
)
if (Test-Path $IconPath) {
    $CscArgs += "/win32icon:$IconPath"
}
$CscArgs += $CsFiles

Write-Host "==> Compiling self-contained PDFPack.exe (x64)..."
& $Csc @CscArgs
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $OutExe)) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Copy-Item $PdfiumDll (Join-Path $DistDir "pdfium.dll") -Force
$ExeInfo = Get-Item $OutExe
Write-Host "    Compiled: $($ExeInfo.FullName) ($($ExeInfo.Length) bytes)" -ForegroundColor Green

if (Test-Path (Join-Path $DistDir "portable")) { Remove-Item -Recurse -Force (Join-Path $DistDir "portable") }
New-Item -ItemType Directory -Force -Path $PortableStage | Out-Null
Copy-Item $OutExe (Join-Path $PortableStage "PDFPack.exe")
Copy-Item $PdfiumDll (Join-Path $PortableStage "pdfium.dll")
if (Test-Path $IconPath) { Copy-Item $IconPath (Join-Path $PortableStage "app.ico") }
Copy-Item (Join-Path $RootDir "LICENSE") (Join-Path $PortableStage "LICENSE")
Copy-Item (Join-Path $RootDir "README.md") (Join-Path $PortableStage "README.md")

$PortableZip = Join-Path $DistDir "PDFPack-v$Version-Portable-win.zip"
if (Test-Path $PortableZip) { Remove-Item $PortableZip -Force }
Compress-Archive -Path "$PortableStage\*" -DestinationPath $PortableZip -CompressionLevel Optimal
Write-Host "    Packaged Portable ZIP: $PortableZip" -ForegroundColor Green

if (-not $SkipInstaller) {
    $Iscc = @("C:\Program Files (x86)\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "C:\Program Files\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($Iscc) {
        $IssPath = Join-Path $RootDir "installer\PDFPack.iss"
        Write-Host "==> Building Windows Setup Installer with $Iscc"
        & $Iscc "/DMyAppVersion=$Version" $IssPath
        if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed" }
        Write-Host "    Built Setup Installer: $(Join-Path $DistDir "PDFPack-v$Version-Setup.exe")" -ForegroundColor Green
    }
}

$Artifacts = Get-ChildItem -Path $DistDir -File | Where-Object { $_.Name -match '\.(exe|zip)$' } | Sort-Object Name
$SumLines = foreach ($f in $Artifacts) {
    $h = (Get-FileHash -Path $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$h  $($f.Name)"
}
$SumFile = Join-Path $DistDir "SHA256SUMS.txt"
$SumLines | Out-File -FilePath $SumFile -Encoding utf8
Write-Host "==> Checksums written to $SumFile" -ForegroundColor Green
Get-Content $SumFile
