# Cai.RdlCore 2.2.0: remove `System.Drawing.Common` compile/package dependency

**Status: complete (2026-12-30).**

`Cai.RdlCore` 2.2.0 removes the `System.Drawing.Common` package, compile, and assembly dependency. The packed `Cai.RdlCore.2.2.0.nupkg` declares no `System.Drawing.Common` dependency and the merged `Microsoft.ReportViewer.NETCore.dll` references only the runtime framework `System.Drawing.Primitives` (for `Color`/`PointF`/`RectangleF`/`SizeF`), not `System.Drawing.Common`/`System.Private.Windows.GdiPlus`/`System.Private.Windows.Core`.

## What was implemented

1. **Package/build cleanup:** removed `PackageReference Include="System.Drawing.Common"` from `Microsoft.ReportViewer.DataVisualization` and `Microsoft.ReportViewer.NETCore`, removed the `RdlCore.NETCore.nuspec` dependency, and removed the now-unnecessary GDI+ shim exclusions from `ILRepack.targets`. Bumped `Cai.RdlCore` to `2.2.0`.
2. **Portable compatibility facade:** added `Microsoft.ReportViewer.DataVisualization/Microsoft.Reporting.Compat/` with managed/SkiaSharp-backed implementations of retained legacy Chart/Map `System.Drawing.*` type names and enums (`Font`/`FontFamily`, `Pen`/`Brush` family, `GraphicsPath`/`Region`, `Matrix`, `StringFormat`, `Image`/`Bitmap` metadata + codec/attribute helpers, portable printing descriptors). Production rendering remains on the existing `Microsoft.Reporting.Rendering` ports and SkiaSharp; the facade does not load GDI+.
3. **GDI-only boundaries:** retired the GDI+ Map adapters/surface and Map SVG renderer (`MapRenderingBackendFactory` now selects Skia on all platforms); Map GDI `Paint`/`PrintPaint`, Map/IMAGE EMF/metafile paths, and `ChartImage.GetImage(): Bitmap` throw `PlatformNotSupportedException`. `MetafileGraphics` and `OWCChart.GetImage` no longer depend on `System.Drawing.Imaging.Metafile`; `MapMapper.GetEmfImage` throws.
4. **Tests:** added `tests/RdlCore.Chart.PackageTests/DependencyTests.cs` (merged assembly/app output/deps/nupkg have no `System.Drawing.Common`) and `tests/Microsoft.ReportViewer.Chart.Rdl.Tests/PortableDrawingDependencyTests.cs` (repository source/project files and built assemblies have no forbidden dependency).
5. **Docs:** updated `README.md`, `docs/platform-support.md`, `docs/decisions.md`, `docs/rendering-abstractions.md`, `docs/build-and-test.md`, `TODO.md`, and comparison harness `unsupported.md`/scripts. Explicit breaking API note: consumers that also reference `System.Drawing.Common` may see duplicate `System.Drawing.*` type conflicts (CS0433) for retained Chart/Map model signatures.

## Verification (2026-12-30)

- `dotnet build RdlCore.sln -c Debug --no-restore`: 0 errors.
- Windows package tests fresh restore/pack: **64/64** (62 baseline + 2 new dependency tests).
- Linux Docker no-libgdiplus package tests: **64/64**.
- Chart.Rdl tests: **212/212** (210 baseline + 2 new source/assembly dependency tests).
- VisualRegression: **110/111** (only the documented pre-existing `BoxPlotChartWithLabels` 1-pixel baseline difference; all Map/Skia tests pass).
- Comparison harness: **138/138** runs per platform, **0 unexpected** differences (`artifacts/2.2.0-comparison/`).
- Package: `artifacts/Cai.RdlCore.2.2.0.nupkg` copied to `E:\work\nugetLocal\Cai.RdlCore.2.2.0.nupkg` after clearing cache; SHA256 `417583d8bd0def33bd13be980bdc6f144798528d2079230dbc32d354454b95e8`, size 7,339,161 bytes.

## Permanent boundaries

- `ChartImage.GetImage(): Bitmap` cannot produce a GDI+ bitmap and always throws `PlatformNotSupportedException`; the `Bitmap` return type resolves to the portable compatibility type.
- Chart/Map EMF/EMF+/metafile export throws `PlatformNotSupportedException` on all platforms.
- Map EMF/Map GDI interactive rendering remains retired (Skia Map backend is the only path).
- Bing/VirtualEarth online metadata remains end-of-lifed (optional XYZ `MapTileProvider` remains the network tile path).
- DrawingML overline limitation and chart/map picture fallbacks in PPTX remain documented limitations.
