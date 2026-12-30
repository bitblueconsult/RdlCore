# Current project status

## Release status

- Current release line: **Cai.RdlCore 2.2.1** (2026-12-30)
- `main` contains the 2.1.0 and 2.2.0 work; `with-working-maps` is the pre-2.2.0 baseline branch.
- Package file: `E:\work\nugetLocal\Cai.RdlCore.2.2.1.nupkg` (built from `artifacts/Cai.RdlCore.2.2.1.nupkg`)
- SHA256: `7d13fd46a90e4604ca8ce3392998b9c8ea5c00e89ee16e4936b2d28c1a7c83e4`
- Not pushed to nuget.org.

## What 2.2.1 includes

- Packaging metadata: MIT license expression and packaged repository README included to satisfy NuGet.org license/readme requirements (2.2.1).
- System.Drawing.Common dependency removed; legacy Chart/Map model signatures use the portable `Microsoft.Reporting.Compat` facade and all actual rendering uses SkiaSharp/portable paths.
- Map engine restored and Skia-backed on Windows and Linux (M1-M6): offline/embedded assets, clipping, buffered/grid sections, hot regions, static/dataset/WKT geometries, optional XYZ `MapTileProvider`, and geographic Africa/Accra fixtures.
- `CSV2` and `EXCELTABLES` use tablix report-item identity; CSV2 emits the first table only and EXCELTABLES creates one sheet per tablix named from the tablix name.
- `PPTX` defaults to native editable DrawingML (text/runs, shapes, lines, borders, tables including rectangular merges, vertical text, background tiling) with chart/map picture fallbacks. Explicit raster fallback is selected with `<DeviceInfo><Editable>false</Editable></DeviceInfo>` or `<DeviceInfo><Raster>true</Raster></DeviceInfo>`.
- Performance work P1-P4 (PDFWriter, IMAGE, Chart/Skia, RichText/RPL allocations), unified Skia/HarfBuzz RichText/PDF shaping, and the 138-run/platform Windows-vs-Linux comparison harness with 0 unexpected differences.

## Verification

- Windows package tests: 64/64 (fresh restore/pack).
- Linux Docker package tests without libgdiplus: 64/64.
- Chart.Rdl tests: 212/212.
- Visual regression: 110/111; only pre-existing BoxPlotChartWithLabels 1-pixel baseline diff.
- Comparison harness: 138/138 per platform, 0 unexpected differences.
- Dependency tests confirm the package has no `System.Drawing.Common` dependency or GDI+ assembly.

## Known limitations and boundaries

### PPTX sparkline blur

`sparkline-line` is a chart/sparkline rendered as a dynamic image fallback, not native DrawingML. The fallback image is rendered at 96 DPI and embedded at native size in the slide (for example, 288x86 px image placed at the same physical size). It is not stretched in the PPTX, but it is a low-resolution raster compared with editable vector text, so it looks soft on high-DPI displays or when zoomed. Fixes would be: render dynamic chart/map fallback images at higher DPI in editable PPTX mode, or emit native PowerPoint chart XML for supported chart types.

### Other documented boundaries

- Native PPTX charts/maps and their labels are not editable; they remain picture fallbacks.
- PPTX complex/non-rectangular merged tablixes fall back to editable text/shapes rather than native `a:tbl`; PowerPoint controls final wrapping/clipping; DrawingML has no overline decoration; `Clip` backgrounds remain stretched.
- Map EMF output, IMAGE EMF/EMFPLUS, `ChartImage.GetImage(): Bitmap`, and GDI entry points are unsupported on all platforms in 2.2.0 and throw `PlatformNotSupportedException`.
- Gauge, WinForms viewer, binary Excel/Word, and removed IMAGE formats remain intentionally unsupported from the Skia-only package; `with-windows-gdi` preserves the legacy GDI implementation.
- The geographic XYZ tile fixture uses deterministic local tiles rendered from embedded Africa geometry, not licensed OSM/Bing imagery; production callers supply their own tile endpoint and attribution.
- RDL 2005 reports containing legacy Dundas Chart/Gauge custom report items remain a narrow compatibility boundary; current-schema reports are the supported path.
- macOS is not part of the current verification matrix.
- Consumers that also reference `System.Drawing.Common` may hit duplicate `System.Drawing.*` type conflicts (CS0433) because of the retained portable compatibility signatures.

