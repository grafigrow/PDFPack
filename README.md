# PDFPack

**100% Offline PDF Merger, Splitter, Page Organizer & Image-to-PDF Converter for Windows 10 & 11 — zero paywalls, zero uploads, zero watermarks.**

[![Windows 10 / 11](https://img.shields.io/badge/Windows-10%20%2F%2011-0078D4?style=flat-square&logo=windows)](https://github.com/grafigrow/PDFPack/releases)
[![.NET Framework 4.x](https://img.shields.io/badge/.NET%20Framework-4.x%20Built--in-512BD4?style=flat-square)](https://github.com/grafigrow/PDFPack)
[![License: MIT](https://img.shields.io/badge/License-MIT-34D399?style=flat-square)](LICENSE)

> **Never upload private bank statements, IDs, or contracts to paywalled websites.**
> **PDFPack by GrafiGrow** merges PDFs losslessly, splits/extracts page ranges, packs JPG/PNG screenshots into crisp PDFs, and renders PDF pages back to PNG/JPG using Windows' built-in PDF engine — 100% locally on your PC.

---

## Features

- **Lossless PDF Merger:** Combine unlimited PDFs in custom order, specify per-file page ranges (`1-3, 5`), and optionally rotate pages (`90°`, `180°`, `270°`) while keeping vector text selectable.
- **PDF Splitter & Extractor:** Extract any page range into one clean PDF or split every page into separate `page_001.pdf` files.
- **Images to PDF:** Pack JPG, PNG, BMP, or TIFF scans/photos into A4, US Letter, or Fit-to-Image PDFs with configurable margins.
- **PDF to Images (150–300 DPI):** Export crisp PNG or JPEG images per page via the offline Apache-2.0 Chromium `PDFium` CPU renderer.
- **Self-Contained & Offline:** Uses embedded MIT `PdfSharp.dll` + Apache-2.0 `pdfium.dll` — zero internet uploads, zero watermarks, zero telemetry.

---

## Build & Verify From Source

```powershell
git clone https://github.com/grafigrow/PDFPack.git
cd PDFPack
.\scripts\build.ps1
.\scripts\test.ps1
```
