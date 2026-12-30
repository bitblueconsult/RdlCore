# Build and test guide

## Prerequisites

- .NET SDK available on the machine
- The repository checked out locally

## Restore and build

From the repository root, run:

```powershell
dotnet restore
```

```powershell
dotnet build RdlCore.sln
```

## Run the renderer-focused tests

On Windows:

```powershell
dotnet test tests/Microsoft.ReportViewer.Chart.Rdl.Tests/Microsoft.ReportViewer.Chart.Rdl.Tests.csproj -c Debug
dotnet test tests/Microsoft.ReportViewer.DataVisualization.VisualRegressionTests/Microsoft.ReportViewer.DataVisualization.VisualRegressionTests.csproj -c Debug
```

The `BoxPlotChartWithLabels` visual test has a known pre-existing 1-pixel baseline difference; all other visual tests should pass (`110/111` current, with the single known BoxPlot diff).

## Packaged Linux Chart/Sparkline tests (Docker)

These tests consume the actual NuGet package from `artifacts/` rather than a project reference, so they validate ILRepack packaging, standalone dependencies, native Skia/HarfBuzz loading, and all public render paths.

From the repository root:

```powershell
# 1. Build the local package (currently Cai.RdlCore 2.2.0)
dotnet pack Microsoft.ReportViewer.NETCore/Microsoft.ReportViewer.NETCore.csproj -c Release -o artifacts

# 2. If rebuilding the same version locally, clear the stale global-package copy
if (Test-Path "$env:USERPROFILE\.nuget\packages\cai.rdlcore\2.2.0") {
    Remove-Item -Recurse -Force "$env:USERPROFILE\.nuget\packages\cai.rdlcore\2.2.0"
}

# 3. Build the no-libgdiplus test image and run package tests (includes memory loop)
docker build -f tests/RdlCore.Chart.PackageTests/Dockerfile -t rdlcore-chart-tests .
docker run --rm --memory=768m --memory-swap=768m rdlcore-chart-tests
```

The test image is `mcr.microsoft.com/dotnet/sdk:10.0` (which includes the ASP.NET Core runtime) plus `libfontconfig1` and `fonts-dejavu-core`. It intentionally does **not** install `libgdiplus`. Tests assert decoded PNG pixels/colors, decompressed PDF image pixels, chart background/marker image colors, long/wrapped labels, Sparkline output, Gauge's explicit unsupported behavior, process RSS stability over repeated renders, and that no `System.Drawing.Common` package/assembly dependency remains in the package output (`DependencyTests`). Current 2.2.0 totals: Windows 64/64 (fresh restore/pack, including Memory), Linux Docker no-libgdiplus 64/64; Chart.Rdl 212/212 including `PortableDrawingDependencyTests`. The direct Windows validation command excludes `TestCategory=Memory` (63 tests); omit the filter to run all 64.

For direct Windows validation of the same package:

```powershell
dotnet test tests/RdlCore.Chart.PackageTests/RdlCore.Chart.PackageTests.csproj -c Debug --filter "TestCategory!=Memory"
```

## Windows vs Linux comparison harness

`tests/RdlCore.ComparisonHarness` renders deterministic fixtures through the packed `Cai.RdlCore` package on Windows and in the no-libgdiplus Docker image (`mcr.microsoft.com/dotnet/sdk:10.0` + `libfontconfig1` + `fonts-dejavu-core`), then classifies every difference.

```powershell
# after packing artifacts/Cai.RdlCore.2.2.0.nupkg
powershell -File tests/RdlCore.ComparisonHarness/run-comparison.ps1
```

The harness covers 138 fixture/format runs per platform (0 unexpected differences for 2.2.0). Default `PPTX` is native editable output; `PPTX-RASTER` exercises the explicit `<DeviceInfo><Editable>false</Editable></DeviceInfo>` fallback. Native and raster text/shape/table XML is normalized and compared through the same archive comparison path; chart/map fallback media and raster slide images compare as media pixel differences using the existing platform classifications. `map-trade-africa-tiles` exercises an RDL `MapTileLayer` through an XYZ `MapTileProvider` against the harness's loopback `GeographicTileServer` (deterministic raster tiles generated from embedded Africa geometry; no external network).

Outputs, per-platform manifests and the comparison report are written under `artifacts/2.2.0-comparison/` (`Reports/`, `windows/`, `linux/`, `comparison/`, `manifest.json`, `unsupported.md`). The comparison exits non-zero on any unexpected classification.

## Verifying cross-platform paths under WSL

Building/testing under WSL (Ubuntu) is a real, low-cost way to exercise the actual non-Windows code paths (`OperatingSystem.IsWindows()` reads `false`) without a separate Linux box, and has caught real bugs that unit tests alone missed (see `docs/platform-support.md`'s PDF section, 2026-07-27). From the repo root, in a WSL shell:

```bash
# from your checkout root under WSL
dotnet build tests/Microsoft.ReportViewer.Chart.Rdl.Tests/Microsoft.ReportViewer.Chart.Rdl.Tests.csproj -c Debug
dotnet test tests/Microsoft.ReportViewer.Chart.Rdl.Tests/Microsoft.ReportViewer.Chart.Rdl.Tests.csproj -c Debug
dotnet test tests/RdlCore.Chart.PackageTests/RdlCore.Chart.PackageTests.csproj -c Debug --filter "TestCategory!=Memory"
```

Prefer the Docker package-test workflow above as the release gate: it validates the actual packed assembly, not a project reference.

Building the whole solution (`RdlCore.sln`) fails under WSL with `NETSDK1100` — expected, since `Microsoft.ReportViewer.WinForms` targets `net10.0-windows7` and is intentionally Windows-only; build the individual cross-platform projects/test projects above instead.

A handful of test failures under WSL are environment artifacts, not product bugs — they hardcode paths to Windows-only fonts (`simsun.ttc`, `cambria.ttc`, `msyh.ttc`) that don't exist on a Linux box: `IsTtc_RealTtcFont_ReturnsTrue`, `TryExtractTtcFace_*`, `DrawWrappedText_WithTtcBackedFont_EmbedsExtractedSingleFaceNotWholeContainer`, `GetFallbackFontCrossPlatform_MissingCjkGlyph_ResolvesAFontThatCoversIt`.

`SimpleTextbox_RendersToWord`/`ImageReport_RendersToWord` (in `WordRendererRdlTests.cs`) previously failed under WSL with `MarshalDirectiveException` from `StructuredStorage.OLEStructuredStorage.StgCreateDocfile` (the binary Word 97 `.doc` container was built via real Windows COM interop) — **fixed 2026-07-30**, see `tasks/word-renderer-cross-platform.md`; both formats now pass under WSL.

`SunburstChartWithCategoryHierarchy_MatchesBaseline` is no longer blocked by `MapperBase.FontCache` GDI+ font construction: the non-Windows font cache now returns null without probing GDI+, ChartMapper records RDL font descriptors, and the Skia path builds fonts from them. The packaged Linux Docker suite renders Sunburst, other Chart types, and Sparkline reports to PDF/PNG with no GDI+ fallback exceptions.

## Recommended validation workflow

1. Restore dependencies.
2. Build the individual cross-platform projects/tests (the whole solution includes the Windows-only WinForms project).
3. Run the Windows chart RDL and visual-regression tests.
4. Pack `Cai.RdlCore` and run the Linux Docker package tests, including the memory category.
5. Confirm the format matrix in `docs/platform-support.md` still matches observed output.
6. If a change touches the HTML rendering path, verify that resource adaptation still behaves as expected.
7. Record any new limitations in `docs/platform-support.md`/`docs/troubleshooting.md`.
8. For changes touching PDF/RichText's cross-platform branches specifically, actually run the affected tests under WSL or the Docker package tests — unit tests that construct a fresh `TextRun`/shaping call directly can pass while a real end-to-end render still crashes, if the bug is in a reuse/caching path that only fresh construction skips.
