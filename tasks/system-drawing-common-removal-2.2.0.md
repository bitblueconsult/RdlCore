# Cai.RdlCore 2.2.0: remove `System.Drawing.Common` compile dependency

**Status: planned for 2.2.0 (not started in 2.1.0).** 2.1.0 keeps `System.Drawing.Common` as a
compile-time dependency because legacy Chart model public/internal signatures expose GDI-typed
members (`Font`, `GraphicsPath`, `Pen`, `Image`, etc.). The supported render paths do not load
GDI+ native libraries on Linux (confirmed by Windows/Linux no-libgdiplus package tests), but the
assembly reference remains.

## Scope and plan

1. Inventory remaining `System.Drawing` public/internal API surface on Chart model classes
   (`Microsoft.Reporting.Chart.WebForms.*`) and the `Paint`/drawing helpers that still accept or
   return concrete GDI+ types for backwards compatibility. Include `ChartImage.GetImage(): Bitmap`
   as an explicitly documented permanent exception (external return-type contract; keep it
   platform-guarded and throwing `PlatformNotSupportedException` off Windows).
2. Introduce portable descriptor/resource types (family/size/style font descriptors, path data,
   color/pen/brush descriptors, image bytes/handle) following the existing
   `Microsoft.Reporting.Rendering` interfaces and `MapFontDescriptor`/Skia adapter patterns.
3. Migrate model signatures behind compatibility shims where feasible; avoid a big-bang rewrite:
   keep old overloads only where they can be compiled without `System.Drawing.Common`, otherwise
   replace with descriptor overloads and update the internal `ChartMapper`/renderer call sites.
4. Remove `PackageReference Include="System.Drawing.Common"` from `Microsoft.ReportViewer.Common`,
   `Microsoft.ReportViewer.DataVisualization`, and `Microsoft.ReportViewer.NETCore`, plus the
   ILRepack exclusion entries that become unnecessary. Verify GDI+-only legacy paths remain
   explicitly guarded/removed (`Gauge`, EMF/metafile, `ChartImage.GetImage`).
5. Verify: solution build 0 errors, Windows fresh-restore package tests, Linux Docker
   no-libgdiplus package tests, Chart.Rdl/MapRdl tests, and comparison harness totals; repack and
   record SHA256. Update `docs/platform-support.md`, `TODO.md`, and `docs/decisions.md` when done.

## Out of scope / permanent boundaries (do not regress)

- `ChartImage.GetImage(float): Bitmap` cannot be satisfied off Windows; keep explicit guard.
- Map EMF output and IMAGE EMF/EMF+/TIFF remain Windows-only.
- Bing/VirtualEarth metadata remains end-of-lifed; XYZ `MapTileProvider` is the network tile path.
- DrawingML overline limitation and chart/map picture fallbacks in PPTX are documented limitations.
