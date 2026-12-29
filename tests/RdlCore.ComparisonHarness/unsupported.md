# Unsupported / known platform gaps (Cai.RdlCore 2.1.0)

This file is generated from the committed template in `tests/RdlCore.ComparisonHarness/unsupported.md` and copied into `artifacts/2.1.0-comparison/unsupported.md`.

## Removed in 2.0.0 (both platforms)

- `Gauge` / GaugePanel report items: Gauge rendering is intentionally removed from the Skia-only package. Reports containing Gauge fail explicitly instead of invoking GDI+.
- `Map` report items were removed in 2.0.0 and restored in 2.1.0 with the Skia Map engine; see below for the remaining Map boundaries.
- `IMAGE` formats `BMP`, `GIF`, `TIFF`, `EMF`, `EMFPLUS`: removed from the Skia-only package. Use `PNG` or `JPEG`.
- `Excel` (binary XLS) and `WORD` (binary DOC): removed. Use `EXCELOPENXML`, `EXCELTABLES`, or `WORDOPENXML`.
- `EMF`/metafile and `SVG` chart export: removed; `ChartImage.GetImage(): Bitmap` throws `PlatformNotSupportedException` on non-Windows.
- WinForms viewer (`Microsoft.ReportViewer.WinForms`): not part of the Skia-only package.

## Platform-specific or internal limitations

- Map `EMF` output (`MapCore.SaveIntoMetafile`) is permanently Windows-only and throws `PlatformNotSupportedException` on Linux/macOS.
- Map tile layers default to offline/static/embedded tiles. The optional XYZ `MapTileProvider` uses the configured URL template and cache; the end-of-lifed Bing/VirtualEarth online metadata service is not required. The `map-trade-africa-tiles` fixture uses a loopback deterministic server that rasterizes embedded Africa geometry into schematic XYZ PNG tiles; no external OSM/Bing imagery or labels are bundled, and production tile endpoints remain the caller's responsibility.
- `RPL` is an internal format and is not exposed through public `LocalReport.Render` on either platform (throws `ArgumentOutOfRangeException`).
- RDL 2005 schema reports containing legacy Dundas Chart/Gauge custom report items can still require GDI+ font construction during upgrade; current-schema reports are the supported path.
- macOS is not part of the current verification matrix.
- `System.Drawing.Common` remains a compile-time dependency in 2.1.0 because legacy Chart model signatures expose GDI-typed members. Complete removal is deferred to 2.2.0.
- Windows vs Linux visual differences are documented in `comparison/report.md`: Windows Map rendering uses the GDI+ map surface while Linux uses the Skia map surface, and Windows/Linux do not share the same installed font set, producing expected font rasterization and PDF font-subset differences.
- `PPTX` defaults to native editable DrawingML slides: text/shapes/lines/borders, native tables for simple tablixes including rectangular merged cells (`gridSpan`/`rowSpan`/`hMerge`/`vMerge`), vertical/rotated text (`bodyPr vert`), background-image tiling (`a:blipFill/a:tile` for Repeat/RepeatX/RepeatY), and picture shapes for images and dynamic chart/map fallbacks. Existing `<DeviceInfo><Editable>true</Editable></DeviceInfo>` remains accepted. Explicit raster fallback (`<DeviceInfo><Editable>false</Editable></DeviceInfo>` or `<DeviceInfo><Raster>true</Raster></DeviceInfo>`, `Raster=true` wins if both are set) emits the previous one-PNG-picture-per-page slides. Native mode remains layout-approximate: text wrapping/clipping is delegated to PowerPoint, DrawingML has no overline text decoration (overline runs stay editable but render undecorated), `Clip` backgrounds remain one stretched picture, non-rectangular/complex merged tablixes fall back to editable text/shapes, and chart/map labels stay inside their picture fallback (not editable).
