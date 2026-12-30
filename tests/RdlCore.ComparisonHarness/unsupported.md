# Unsupported / known platform gaps (Cai.RdlCore 2.2.0)

This file is generated from the committed template in `tests/RdlCore.ComparisonHarness/unsupported.md` and copied into `artifacts/2.2.0-comparison/unsupported.md`.

## Removed in 2.0.0 (both platforms)

- `Gauge` / GaugePanel report items: Gauge rendering is intentionally removed from the Skia-only package. Reports containing Gauge fail explicitly instead of invoking GDI+.
- `Map` report items were removed in 2.0.0 and restored in 2.1.0 with the Skia Map engine; see below for the remaining Map boundaries.
- `IMAGE` formats `BMP`, `GIF`, `TIFF`, `EMF`, `EMFPLUS`: removed from the Skia-only package. Use `PNG` or `JPEG`.
- `Excel` (binary XLS) and `WORD` (binary DOC): removed. Use `EXCELOPENXML`, `EXCELTABLES`, or `WORDOPENXML`.
- `EMF`/metafile and `SVG` chart export: removed; `ChartImage.GetImage(): Bitmap` throws `PlatformNotSupportedException`.
- WinForms viewer (`Microsoft.ReportViewer.WinForms`): not part of the Skia-only package.

## 2.2.0 dependency/API changes

- `System.Drawing.Common` is no longer a package, compile, or assembly dependency of `Cai.RdlCore`. Legacy Chart/Map model signatures that still mention `System.Drawing.*` types resolve to portable managed compatibility types shipped by the package (`Microsoft.ReportViewer.DataVisualization` -> `Microsoft.Reporting.Compat`), not GDI+. Consumers that also reference `System.Drawing.Common` may see duplicate `System.Drawing.*` type conflicts (CS0433) and should avoid mixing GDI+ types with these model signatures; rendering itself always uses the SkiaSharp/Rendering abstractions.
- Map rendering now uses the Skia Map backend on Windows and Linux (the GDI+ Map backend/adapters and Map SVG renderer are retired); Map GDI `Paint`/`PrintPaint` entry points throw `PlatformNotSupportedException`.
- Map `EMF` output (`MapCore.SaveIntoMetafile` / `MapMapper.GetEmfImage`) and `IMAGE` EMF/EMF+ output throw `PlatformNotSupportedException` on all platforms.

## Platform-specific or internal limitations

- Map tile layers default to offline/static/embedded tiles. The optional XYZ `MapTileProvider` uses the configured URL template and cache; the end-of-lifed Bing/VirtualEarth online metadata service is not required. The `map-trade-africa-tiles` fixture uses a loopback deterministic server that rasterizes embedded Africa geometry into schematic XYZ PNG tiles; no external OSM/Bing imagery or labels are bundled, and production tile endpoints remain the caller's responsibility.
- `RPL` is an internal format and is not exposed through public `LocalReport.Render` on either platform (throws `ArgumentOutOfRangeException`).
- RDL 2005 schema Dundas Chart/Gauge CRI font strings are parsed with the portable `DundasFontDescriptor` parser (no GDI+/libgdiplus required); current-schema reports are the supported path.
- macOS is not part of the current verification matrix.
- Windows vs Linux visual differences are documented in `comparison/report.md`: both platforms use Skia for Chart and Map, but Windows and Linux do not share the same installed font set, producing expected font rasterization, layout-metric, and PDF font-subset differences (including media pixels inside chart/map fallbacks).
- `PPTX` defaults to native editable DrawingML slides: text/shapes/lines/borders, native tables for simple tablixes including rectangular merged cells (`gridSpan`/`rowSpan`/`hMerge`/`vMerge`), vertical/rotated text (`bodyPr vert`), background-image tiling (`a:blipFill/a:tile` for Repeat/RepeatX/RepeatY), and picture shapes for images and dynamic chart/map fallbacks. Existing `<DeviceInfo><Editable>true</Editable></DeviceInfo>` remains accepted. Explicit raster fallback (`<DeviceInfo><Editable>false</Editable></DeviceInfo>` or `<DeviceInfo><Raster>true</Raster></DeviceInfo>`, `Raster=true` wins if both are set) emits the previous one-PNG-picture-per-page slides. Native mode remains layout-approximate: text wrapping/clipping is delegated to PowerPoint, DrawingML has no overline text decoration (overline runs stay editable but render undecorated), `Clip` backgrounds remain one stretched picture, non-rectangular/complex merged tablixes fall back to editable text/shapes, and chart/map labels stay inside their picture fallback (not editable).
