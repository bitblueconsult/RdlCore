# RdlCore
> **Internal tool. Not distributed externally.** This is a fork maintained for our own use, not a public open-source project. See the licensing notice below and the [License](#license) section before using it.

# RdlCore Edition

This project is a **fork of RdlCore**, based on the work and modifications made by **ShadowedMists**, which itself is a fork of **lkosson/reportviewercore**.

The goal of this fork is to provide a fully functional RDLC/RDL reporting engine for **.NET 10**, supporting both **Windows** and **Linux** environments, while removing legacy GDI+ dependencies and fixing multiple issues discovered during the migration to a true cross-platform architecture.

## 2.2.1 (NuGet package metadata)

- Added MIT license metadata (PackageLicenseExpression) and packaged the repository README in Cai.RdlCore.nupkg to clear NuGet.org license/readme warnings.
- No runtime behavior changes from 2.2.0. Package: `E:\work\nugetLocal\Cai.RdlCore.2.2.1.nupkg`; SHA256 `7d13fd46a90e4604ca8ce3392998b9c8ea5c00e89ee16e4936b2d28c1a7c83e4`.

## 2.2.0 (System.Drawing.Common removal)

- Removed the `System.Drawing.Common` package, compile, and assembly dependency from `Cai.RdlCore`, `Microsoft.ReportViewer.Common`, and `Microsoft.ReportViewer.DataVisualization`. The packed `Cai.RdlCore.2.2.0.nupkg` has no `System.Drawing.Common` dependency/assembly reference (only the runtime `System.Drawing.Primitives` framework reference remains for `Color`/`PointF`/`RectangleF`/`SizeF`).
- Added a portable managed compatibility layer (`Microsoft.Reporting.Compat` in `Microsoft.ReportViewer.DataVisualization`) for retrained legacy Chart/Map model signatures and enums that still expose `System.Drawing.*` names (`Font`/`FontFamily`, `Pen`/`Brush`, `GraphicsPath`/`Region`, `Matrix`, `StringFormat`, `Image`/`Bitmap` metadata/codec helpers, printing descriptors). These types are pure managed/SkiaSharp-backed descriptors, not GDI+; all production rendering continues through the existing `Microsoft.Reporting.Rendering` ports and SkiaSharp backends.
- **Breaking API note:** because the package no longer references `System.Drawing.Common`, consumers that also reference `System.Drawing.Common` may see duplicate `System.Drawing.*` type conflicts (e.g. CS0433) when using retained Chart/Map model signatures. Consumers should not mix GDI+ types with those signatures; `ChartImage.GetImage(): Bitmap` and all EMF/metafile paths throw `PlatformNotSupportedException`.
- Map rendering now uses the Skia Map backend on Windows and Linux; the GDI+ Map surface/adapters and Map SVG renderer are retired (Map GDI `Paint`/`PrintPaint` throw `PlatformNotSupportedException`). Chart/Sparkline/PDF/IMAGE/HTML/Excel/Word/PPTX/CSV2/EXCELTABLES behavior is preserved and verified.
- Added package/source dependency tests (`DependencyTests`, `PortableDrawingDependencyTests`) verifying no `System.Drawing.Common` package/assembly reference in source, build output, or the packed nupkg.
- Verification on 2026-12-30: solution build 0 errors; Windows package tests 64/64 (fresh restore/pack); Linux Docker no-libgdiplus package tests 64/64; Chart.Rdl tests 212/212 (includes 2 new dependency tests); VisualRegression 110/111 (only the documented pre-existing BoxPlot 1-pixel baseline diff); Windows-vs-Linux comparison 138/138 runs per platform with 0 unexpected differences (`artifacts/2.2.0-comparison/`). Package artifact: `artifacts/Cai.RdlCore.2.2.0.nupkg` (copied to `E:\work\nugetLocal\Cai.RdlCore.2.2.0.nupkg`); SHA256 `417583d8bd0def33bd13be980bdc6f144798528d2079230dbc32d354454b95e8` (7,339,161 bytes).

## 2.1.0 (Skia Map, tabular/PPTX renderers, performance)

- Restored the Map renderer on the Skia-only line: Skia Map backend and parity coverage, static/dataset-bound/WKT spatial data with rules and color-scale legends, portable image/tile/border assets, and the optional XYZ `MapTileProvider` (User-Agent/custom headers, Basic/Bearer auth, memory/disk cache, timeouts, offline tile fixtures). Added `map-trade-africa-tiles`, a hermetic RDL `MapTileLayer` + XYZ provider fixture served by a loopback deterministic geographic raster tile generator built from the embedded Africa geometry (schematic tiles, no external network/OSM/Bing imagery). Optional public-OSM/self-hosted XYZ configuration, required User-Agent/attribution and compliance notes are in `docs/examples.md`/`docs/usage-guide.md`; offline/embedded tiles remain the default. Map EMF output remains explicitly Windows-only.
- Added `CSV2` (tabular-only CSV), `EXCELTABLES` (one worksheet per table), and `PPTX` exporters. Default `PPTX` output is now native editable slides: text boxes/text runs (including vertical/rotated writing modes and vertical alignment), rectangles/lines/borders, native PowerPoint tables for simple tablixes including rectangular merged cells (`gridSpan`/`rowSpan`/`hMerge`/`vMerge`), background-image tiling via `a:blipFill/a:tile`, and picture shapes for embedded images/dynamic charts/maps. Complex or unsupported layouts fall back to editable shapes/text or pictures instead of flattening the whole page; charts/maps remain picture fallbacks. Pass `<DeviceInfo><Editable>false</Editable></DeviceInfo>` or `<DeviceInfo><Raster>true</Raster></DeviceInfo>` (Raster wins if both) to opt into the previous raster output (one PNG picture per report page); existing `Editable=true` callers remain valid. Limitations: editable text layout is delegated to PowerPoint (no forced line breaks/clipping), DrawingML has no overline text decoration so overline runs render undecorated, `Clip` backgrounds remain a single stretched picture, and non-rectangular/complex merged tablixes still fall back to editable shapes/text.
- Applied the PDF/IMAGE/Chart/RichText performance work (P1-P4): pooled/reused Skia objects, cached text layouts/fonts/font keys/glyph advances, and span/array-pool parsing.
- Unified RichText/PDF text shaping, measurement, and pagination on the Skia/HarfBuzz pipeline on both Windows and Linux, fixing default embedded-font PDF text rendering on Windows.
- Added `tests/RdlCore.ComparisonHarness`: deterministic RDL fixtures and a Windows-vs-Linux comparison run covering features and the supported formats (`PDF`, `IMAGE` PNG/JPEG, `HTML5`, `HTML4.0`, `MHTML`, `EXCELOPENXML`, `EXCELTABLES`, `WORDOPENXML`, `CSV`, `CSV2`, `XML`, `PPTX`, `PPTX-RASTER`), 138 fixture/format runs per platform with 0 unexpected differences. See `docs/platform-support.md` and `artifacts/2.1.0-comparison/`.
- Removed formats and items from 2.0.0 (Gauge, WinForms viewer, binary XLS/DOC, EMF/metafile/SVG, BMP/GIF/TIFF/EMF IMAGE) remain unsupported and fail explicitly.
- `System.Drawing.Common` remained a compile-time dependency in 2.1.0 for legacy Chart model signatures; it was removed in 2.2.0.
- Current local 2.1.0 package also includes the CSV2/EXCELTABLES tablix extraction fixes, geographic Map fixtures/legend binding fix, `map-trade-africa-tiles` deterministic XYZ tile basemap fixture, default native editable PPTX with explicit raster opt-out, merged native tables, vertical/rotated text, background tiling, documented overline limitation, portable RDL 2005 Dundas CRI font-string parsing (no GDI+/libgdiplus on Linux), Map `MapTileProvider.UserAgent` + OSM/self-hosted XYZ configuration/compliance docs, and the remaining Bing Map `WebRequest` sites migrated to `HttpClient` (0 `SYSLIB0014` warnings). Verification on 2026-12-29: solution build 0 errors; Windows package tests 62/62 (fresh restore); Linux Docker no-libgdiplus package tests 62/62; Chart.Rdl tests 210/210 (including MapRdlTests/Rdl2005DundasFontTests); Map/Bing VisualRegression tests 27/27; and 138/138 Windows-vs-Linux comparison runs per platform with 0 unexpected differences. Package artifact: `artifacts/Cai.RdlCore.2.1.0.nupkg` (also copied to `E:\work\nugetLocal\Cai.RdlCore.2.1.0.nupkg`); SHA256 `0f25521bc1d8f00888372d512633e53a0de2a9d76ae5c74e601447f7a2a0f596` (7,333,461 bytes).

## 2.0.0 (Skia-only stripped package)

- Removed Gauge, Map, WinForms viewer, binary Excel/XLS, binary Word/DOC, EMF/metafile and SVG chart export from the Skia-only line.
- `WORDOPENXML` (DOCX), `EXCELOPENXML` (XLSX), PDF, HTML, CSV, XML, and IMAGE PNG/JPEG remain supported.
- Chart rendering now always uses Skia on all platforms; GDI+ backend selection and GDI image renderer branches are disabled at runtime.
- RDL reports containing removed features (Gauge, Map, binary Excel/Word, EMF/metafile output, unsupported IMAGE formats) fail explicitly.
- The `with-windows-gdi` branch preserves the previous full Windows/GDI-compatible implementation.
- `System.Drawing.Common` remained a compile-time dependency in 2.0.0-2.1.0; removed in 2.2.0 via the portable compatibility layer.

## 1.0.2 (Linux Chart/Sparkline package)

Based on `6782cfec5d4f56208aa45870c91dc45faa9674d1` plus the Linux chart packaging/rendering fixes in the local `linux-chart-skia` branch.

- Do not merge `System.Drawing.Common`, `System.Private.Windows.GdiPlus`,
  `System.Private.Windows.Core`, `SkiaSharp`, `SkiaSharp.HarfBuzz`, or `HarfBuzzSharp`
  into `Microsoft.ReportViewer.NETCore.dll`; they ship as normal standalone NuGet
  dependencies so Linux can resolve `libSkiaSharp`/`libHarfBuzzSharp` without a
  throwing GDI+ `DllImportResolver`.
- Complete the non-Windows Chart/Sparkline Skia path: RDL font descriptors,
  measurement/wrapping/newlines, curves, background/marker image decoding,
  bounded raster-surface retries, and native Skia resource disposal.
- Guard Windows-only features on non-Windows with clear
  `PlatformNotSupportedException`/`NotSupportedException`: EMF/metafile and SVG
  export, `ChartImage.GetImage(): Bitmap`, binary Excel, BMP/GIF/TIFF/EMF/EMFPLUS
  IMAGE output. Gauge remains unsupported on Linux and fails explicitly.
- Package-level Linux Docker tests cover Chart/Sparkline PDF+PNG rendering,
  legends/titles/labels/images, repeated-render memory stability, and the format
  confirmation matrix. See `docs/platform-support.md` and `docs/build-and-test.md`.

## 1.0.1

- Keep merged types public (`ILRepack Internalize="false"`) so RDLC expression hosts compile.
- Route the legacy report-processing expression compiler through the Roslyn-backed
  `VBExpressionCodeProvider`, enabling data-bound/parameterized RDLC reports.
- Package the `System.CodeDom`/`Microsoft.CodeAnalysis` dependencies required by the expression host.
- Verified PDF/DOCX/XLSX/HTML5/CSV with a data-bound RDL 2016 report.

---

# Main Features and Improvements

## Linux Compatibility

Several modifications were implemented to allow report generation on Linux without relying on Windows-only APIs.

Key improvements include:

- Removal of remaining GDI+ dependencies in document generation paths.
- Migration of image processing to **SkiaSharp**.
- Cross-platform image loading and metadata handling.
- HarfBuzz integration and native library support.
- Full PDF and Word document generation on Linux.
- Improved font handling using SkiaSharp typefaces.

---

## Word Renderer Fixes

A major issue prevented Word (.docx) generation on Linux due to indirect usage of GDI+ APIs.

### Fixes

- Replaced image metadata extraction based on System.Drawing.Image.
- Introduced platform-aware image processing through:
  - ImageProviderFactory
  - CrossPlatformImageProvider
- Eliminated Image.FromStream() dependency in Linux execution paths.

### Result

Word document generation now works correctly on both Windows and Linux.

---

## PDF Renderer Fixes

### HarfBuzz Support

- Added support for libHarfBuzzSharp.so.
- Corrected package compatibility between SkiaSharp, SkiaSharp.HarfBuzz and HarfBuzzSharp.

### Text Rendering Fixes

A critical issue was discovered where generated PDFs displayed all characters overlapping each other.

#### Root Cause

Glyph advances were written to the PDF using pixel units rather than the 1000-units-per-em coordinate space required by the PDF specification.

#### Fix

Implemented proper normalization of glyph widths generated through the SkiaSharp/HarfBuzz text rendering pipeline.

#### Result

- Correct character spacing.
- Proper text layout.
- Visual output matching the Windows implementation.

---

## Font Handling Improvements

- Migration to SKTypeface font resolution.
- Cross-platform font fallback support.
- Improved PDF font embedding.
- Better Unicode and complex text shaping support.

---

# Building the Project

## Important

**Do not use the Visual Studio Build command to create distributable binaries.**

Always use the .NET CLI.

### Publish (Recommended)

```bash
dotnet publish -c Release
```

For Linux:

```bash
dotnet publish -c Release -r linux-x64 --self-contained false
```

This guarantees:

- Proper dependency resolution.
- Inclusion of SkiaSharp native libraries.
- Inclusion of HarfBuzz native libraries.
- Correct runtime asset generation.
- Correct runtimes directory structure.

---

# Linux Requirements

```bash
sudo apt update

sudo apt install -y \
    fontconfig \
    libfontconfig1
```

---

# Windows Fonts on Linux

## Highly Recommended

To achieve visual consistency between reports generated on Windows and Linux, Microsoft fonts should be installed on the Linux server.

Commonly used fonts include:

- Arial
- Calibri
- Tahoma
- Segoe UI
- Times New Roman
- Verdana

Without these fonts installed, SkiaSharp will use fallback fonts which may lead to:

- Layout differences
- Text alignment differences
- Different line wrapping
- Different text sizes
- Visual differences between Windows and Linux generated documents

### Installing Fonts

```bash
sudo mkdir -p /usr/share/fonts/truetype/msfonts
```

Copy the desired .ttf files into that directory and rebuild the cache:

```bash
sudo fc-cache -f -v
```

Verify installed fonts:

```bash
fc-list
```

---

# Validated Environment

- .NET 10
- Windows 11
- Ubuntu Server
- SkiaSharp 3.119.1
- SkiaSharp.HarfBuzz 3.119.1
- HarfBuzzSharp 8.3.1.2

---

# Credits

This project is based on the excellent work provided by:

- Microsoft ReportViewer
- lkosson/reportviewercore
- ShadowedMists/RdlCore

Additional Linux compatibility fixes, PDF rendering improvements, Word rendering improvements, and cross-platform adaptations were implemented by **NicFT** for use with modern .NET 10 environments.

