using System.Text;
using Microsoft.Reporting.Map.WebForms;
using Microsoft.Reporting.NETCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using RdlCore.TestSupport;
using SkiaSharp;

namespace RdlCore.Chart.PackageTests;

[TestClass]
public class MapTilePackageTests
{
    private sealed class TradeRow
    {
        public int Id { get; set; }
        public string Location { get; set; }
        public string City { get; set; }
        public double Value { get; set; }
    }

    private static List<TradeRow> CreateTradeRows()
    {
        return new List<TradeRow>
        {
            new() { Id = 1, City = "Casablanca", Location = "POINT (-7.5898 33.5731)", Value = 72 },
            new() { Id = 2, City = "Cairo", Location = "POINT (31.2357 30.0444)", Value = 85 },
            new() { Id = 3, City = "Dakar", Location = "POINT (-17.4467 14.6928)", Value = 48 },
            new() { Id = 4, City = "Lagos", Location = "POINT (3.3792 6.5244)", Value = 95 },
            new() { Id = 5, City = "Addis Ababa", Location = "POINT (38.7578 9.0084)", Value = 54 },
            new() { Id = 6, City = "Nairobi", Location = "POINT (36.8219 -1.2921)", Value = 77 },
            new() { Id = 7, City = "Kinshasa", Location = "POINT (15.2663 -4.4419)", Value = 39 },
            new() { Id = 8, City = "Johannesburg", Location = "POINT (28.0473 -26.2041)", Value = 88 },
            new() { Id = 9, City = "Cape Town", Location = "POINT (18.4241 -33.9249)", Value = 66 },
        };
    }

    private static byte[] RenderAfricaTileMap()
    {
        using var report = new LocalReport();
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "map-trade-africa-tiles.rdlc");
        Assert.IsTrue(File.Exists(fixture), $"Fixture not found: {fixture}");
        using (Stream stream = File.OpenRead(fixture))
        {
            report.LoadReportDefinition(stream);
        }
        report.DataSources.Add(new ReportDataSource("Trade", CreateTradeRows()));
        return report.Render("IMAGE", "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>");
    }

    [TestMethod]
    public void MapTileLayerRdl_WithXyzProvider_RendersGeographicAfricaBasemapAndCaches()
    {
        string cacheDirectory = Path.Combine(Path.GetTempPath(), "map-rdl-tile-cache-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var server = new GeographicTileServer();
            var provider = new MapTileProvider
            {
                UrlTemplate = $"http://127.0.0.1:{server.Port}/tiles/{{z}}/{{x}}/{{y}}.png",
                UserAgent = "Cai.RdlCore.Tests/2.1.0 (rdlcore-tests@example.invalid)",
                UserName = "tileuser",
                Password = "tilepass",
                CacheDirectory = cacheDirectory,
                TimeoutMilliseconds = 5000,
            };
            provider.Headers["X-Tile-Test"] = "1";
            MapTileProvider.Default = provider;

            byte[] png = RenderAfricaTileMap();
            AssertPngSignature(png);
            Assert.IsTrue(server.RequestCount > 0, "RDL MapTileLayer should request XYZ tiles through MapTileProvider.");
            var requests = server.Requests;
            Assert.IsTrue(requests.All(r => r.Path.StartsWith("/tiles/", StringComparison.Ordinal) && r.Path.EndsWith(".png", StringComparison.Ordinal)), "Requests should use the XYZ URL template.");
            string expectedAuth = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("tileuser:tilepass"));
            Assert.IsTrue(requests.All(r => r.Headers.TryGetValue("Authorization", out string auth) && auth == expectedAuth), "Tile requests should carry Basic authorization.");
            Assert.IsTrue(requests.All(r => r.Headers.TryGetValue("X-Tile-Test", out string header) && header == "1"), "Tile requests should carry custom headers.");
            Assert.IsTrue(requests.All(r => r.Headers.TryGetValue("User-Agent", out string userAgent) && userAgent == "Cai.RdlCore.Tests/2.1.0 (rdlcore-tests@example.invalid)"), "Tile requests should carry the configured User-Agent.");

            using (SKBitmap bitmap = SKBitmap.Decode(png))
            {
                Assert.IsNotNull(bitmap, "Tile basemap map PNG should decode.");
                int land = 0;
                int sea = 0;
                int lake = 0;
                int markers = 0;
                for (int y = 0; y < bitmap.Height; y++)
                {
                    for (int x = 0; x < bitmap.Width; x++)
                    {
                        SKColor pixel = bitmap.GetPixel(x, y);
                        if (IsNear(pixel, 0xF3, 0xE7, 0xCE, 18))
                        {
                            land++;
                        }
                        else if (IsNear(pixel, 0xBF, 0xE3, 0xF2, 18))
                        {
                            sea++;
                        }
                        else if (IsNear(pixel, 0x7C, 0xC4, 0xE8, 20))
                        {
                            lake++;
                        }
                        else if (IsTradeMarkerColor(pixel))
                        {
                            markers++;
                        }
                    }
                }
                Assert.IsTrue(land > 15000, $"Expected recognizable Africa landmass from raster tiles, got {land} land pixels.");
                Assert.IsTrue(sea > 15000, $"Expected ocean background from raster tiles, got {sea} sea pixels.");
                Assert.IsTrue(lake > 100, $"Expected lake pixels from raster tiles, got {lake} lake pixels.");
                Assert.IsTrue(markers > 200, $"Expected trade point markers over the tile basemap, got {markers} marker pixels.");
            }

            int requestCount = server.RequestCount;
            byte[] second = RenderAfricaTileMap();
            AssertPngSignature(second);
            Assert.AreEqual(requestCount, server.RequestCount, "Provider memory cache should serve repeated tile renders without network requests.");
        }
        finally
        {
            MapTileProvider.Default = null;
            if (Directory.Exists(cacheDirectory))
            {
                Directory.Delete(cacheDirectory, recursive: true);
            }
        }
    }

    [TestMethod]
    public void MapTileLayerRdl_ProviderTimeout_RendersErrorFallbackWithoutThrowing()
    {
        using var server = new GeographicTileServer { DelayMilliseconds = 500 };
        var provider = new MapTileProvider
        {
            UrlTemplate = $"http://127.0.0.1:{server.Port}/tiles/{{z}}/{{x}}/{{y}}.png",
            TimeoutMilliseconds = 100,
        };
        MapTileProvider.Default = provider;
        try
        {
            byte[] png = RenderAfricaTileMap();
            AssertPngSignature(png);
            Assert.IsTrue(server.RequestCount > 0, "Timed-out tile layer should still attempt provider requests.");
            using SKBitmap bitmap = SKBitmap.Decode(png);
            Assert.IsNotNull(bitmap, "Timeout fallback map PNG should decode.");
            Assert.IsTrue(bitmap.Width > 100 && bitmap.Height > 100, "Timeout fallback map should preserve report dimensions.");
        }
        finally
        {
            MapTileProvider.Default = null;
        }
    }

    private static bool IsNear(SKColor pixel, byte r, byte g, byte b, int tolerance)
    {
        return Math.Abs(pixel.Red - r) <= tolerance
            && Math.Abs(pixel.Green - g) <= tolerance
            && Math.Abs(pixel.Blue - b) <= tolerance;
    }

    private static bool IsTradeMarkerColor(SKColor pixel)
    {
        return IsNear(pixel, 0xFD, 0xE6, 0x8A, 12)
            || IsNear(pixel, 0xF9, 0xC2, 0x4B, 18)
            || IsNear(pixel, 0xF5, 0x9E, 0x0B, 18)
            || IsNear(pixel, 0xB9, 0x1C, 0x1C, 18);
    }

    private static void AssertPngSignature(byte[] actual)
    {
        Assert.IsTrue(actual.Length > 8, "IMAGE output should not be empty");
        byte[] signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        for (int i = 0; i < signature.Length; i++)
        {
            Assert.AreEqual(signature[i], actual[i], "Output should be a well-formed PNG image");
        }
    }
}
