# Examples

## Excel example

The Excel abstraction can be used through the renderer factory to write a simple workbook to a stream:

```csharp
var renderer = ReportRendererFactory.CreateExcelRenderer();
using var stream = new MemoryStream();
renderer.RenderToExcel(data, stream);
```

## PDF example

The PDF abstraction can be used to write a simple document stream:

```csharp
var renderer = ReportRendererFactory.CreatePdfRenderer();
using var stream = new MemoryStream();
renderer.RenderToPdf("Hello from RdlCore", stream);
```

## Resource adapter example

The resource adapter can normalize a resource payload before it is written:

```csharp
var adapter = new ImageResourceAdapter();
using var output = new MemoryStream();
adapter.WriteResource(resourceValue, output);
```

## Map XYZ tile provider example (optional, network)

Offline/static/embedded map tiles remain the default and the test suite stays hermetic (the `map-trade-africa-tiles` fixture uses a loopback tile server in `tests/RdlCore.TestSupport/GeographicTileServer.cs`; no third-party tiles are committed). To opt into network tiles for a report containing a `MapTileLayer`, configure `MapTileProvider.Default` before rendering and clear it afterward.

Public OpenStreetMap-style endpoint:

```csharp
using Microsoft.Reporting.Map.WebForms;

var provider = new MapTileProvider
{
    UrlTemplate = "https://tile.openstreetmap.org/{z}/{x}/{y}.png",
    UserAgent = "MyReportingApp/1.0 (ops@example.com)",
    TimeoutMilliseconds = 10000,
    CacheDirectory = Path.Combine(Path.GetTempPath(), "myapp-map-tiles"),
    MaxMemoryCacheEntries = 512,
};

MapTileProvider.Default = provider;
try
{
    byte[] png = report.Render("IMAGE",
        "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>");
}
finally
{
    MapTileProvider.Default = null;
}
```

Self-hosted / internal tile server (recommended for production or high volume):

```csharp
MapTileProvider.Default = new MapTileProvider
{
    UrlTemplate = "https://tiles.internal.example/{z}/{x}/{y}.png",
    UserAgent = "MyReportingApp/1.0 (gist@example.com)",
    // Optional auth/headers:
    // BearerToken = "<token>",
    // Headers = { ["X-Tenant"] = "reporting" },
};
```

Compliance notes:

- Set a real, identifying `UserAgent` (application/version plus contact) for public tile services; do not use a generic library default for bulk/production traffic.
- Display the provider's required attribution alongside the rendered map (for OpenStreetMap, e.g. a text box/link reading `© OpenStreetMap contributors`, linked per the provider's attribution guidelines). `MapTileLayer` does not draw attribution automatically.
- Follow the provider's tile usage policy (for OpenStreetMap see the OpenStreetMap Foundation Tile Usage Policy): no bulk downloading/prefetching, respect caching/rate limits, and use a self-hosted or commercial tile endpoint for production/high-volume rendering.
- Only download tiles you are licensed to use; keep the offline/embedded fixture path for hermetic tests and air-gapped deployments.
