using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Reporting.NETCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace RdlCore.Chart.PackageTests;

[TestClass]
public class ChartRenderingTests
{
    private const string PngDeviceInfo = "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>";

    [TestMethod]
    [DataRow("Column", null, false, false, DisplayName = "Column")]
    [DataRow("Bar", null, false, false, DisplayName = "Bar")]
    [DataRow("Line", null, false, false, DisplayName = "Line")]
    [DataRow("Pie", null, false, false, DisplayName = "Pie")]
    [DataRow("Area", null, false, false, DisplayName = "Area")]
    [DataRow("Column", "Stacked", false, false, DisplayName = "StackedColumn")]
    [DataRow("Range", null, false, false, DisplayName = "Range")]
    [DataRow("Scatter", null, false, false, DisplayName = "Scatter")]
    [DataRow("Column", null, true, false, DisplayName = "Column3D")]
    [DataRow("Shape", "Sunburst", false, true, DisplayName = "Sunburst")]
    public void Chart_RendersNonBlankPdfAndPng(string type, string subtype, bool threeD, bool sunburst)
    {
        var spec = new ChartSpec { Type = type, Subtype = subtype, ThreeD = threeD, Sunburst = sunburst };
        string rdl = ReportFactory.BuildChartRdl(spec);
        var rows = ReportFactory.CreateRows();
        int minDistinctColors = OperatingSystem.IsWindows() && sunburst ? 3 : 6;

        byte[] pdf = RenderRdl(rdl, rows, "PDF");
        AssertPdfContainsNonBlankChartImage(pdf, minNonWhitePixels: 1000, minDistinctColors: minDistinctColors);

        byte[] png = RenderRdl(rdl, rows, "IMAGE", PngDeviceInfo);
        AssertPngIsNonBlankChartPage(png, minNonWhitePixels: 1500, minDistinctColors: minDistinctColors);
    }

    [TestMethod]
    public void SparklineLineChart_RendersThroughRealRdlPath_NonBlankPdfAndPng()
    {
        var spec = new ChartSpec { Type = "Line", Sparkline = true };
        string rdl = ReportFactory.BuildChartRdl(spec);
        var rows = ReportFactory.CreateRows();

        byte[] pdf = RenderRdl(rdl, rows, "PDF");
        AssertPdfContainsNonBlankChartImage(pdf, minNonWhitePixels: 100, minDistinctColors: 3);

        byte[] png = RenderRdl(rdl, rows, "IMAGE", PngDeviceInfo);
        AssertPngIsNonBlankChartPage(png, minNonWhitePixels: 200, minDistinctColors: 3);
        AssertDarkPixelsInTopBand(png, minDarkPixels: 10);
    }

    [TestMethod]
    public void LongWrappedLabels_TitleAxisLegendAndDataLabels_RenderNonBlank()
    {
        var spec = new ChartSpec { Type = "Column", LongLabels = true };
        string rdl = ReportFactory.BuildChartRdl(spec);
        var rows = ReportFactory.CreateRows(longLabels: true);

        byte[] pdf = RenderRdl(rdl, rows, "PDF");
        AssertPdfContainsNonBlankChartImage(pdf, minNonWhitePixels: 1000, minDistinctColors: 6);

        byte[] png = RenderRdl(rdl, rows, "IMAGE", PngDeviceInfo);
        AssertPngIsNonBlankChartPage(png, minNonWhitePixels: 1500, minDistinctColors: 6);
        AssertDarkPixelsInTopBand(png, minDarkPixels: 300);
    }

    [TestMethod]
    public void BackgroundAndMarkerImages_DecodeAndRenderOnLinux()
    {
        byte[] png = RenderRdl(ReportFactory.BuildChartRdl(new ChartSpec { Type = "Column", UseImages = true }), ReportFactory.CreateRows(), "IMAGE", PngDeviceInfo);
        AssertPngIsNonBlankChartPage(png, 1500, 6);
        var columnPixels = CountImageColors(png);
        Assert.IsTrue(columnPixels.Yellow >= 100, $"Expected tiled background image yellow pixels, got {columnPixels.Yellow}.");
        Assert.IsTrue(columnPixels.Magenta >= 100, $"Expected tiled background image magenta pixels, got {columnPixels.Magenta}.");

        byte[] markerPng = RenderRdl(ReportFactory.BuildChartRdl(new ChartSpec { Type = "Line", UseImages = true }), ReportFactory.CreateRows(), "IMAGE", PngDeviceInfo);
        AssertPngIsNonBlankChartPage(markerPng, 1000, 6);
        var markerPixels = CountImageColors(markerPng);
        Assert.IsTrue(markerPixels.Yellow + markerPixels.Magenta >= 20, $"Expected marker background image pixels, got yellow={markerPixels.Yellow}, magenta={markerPixels.Magenta}.");
    }

    [TestMethod]
    public void GaugeRemainsUnsupportedOnNonWindows_AndDoesNotRenderFakeGauge()
    {
        byte[] pdf = RenderRdl(ReportFactory.BuildGaugeRdl(), new[] { new { Value = 42.0 } }, "PDF");
        AssertPdfContainsNonBlankChartImage(pdf, minNonWhitePixels: 50, minDistinctColors: 1);
        if (!OperatingSystem.IsWindows())
        {
            byte[] png = RenderRdl(ReportFactory.BuildGaugeRdl(), new[] { new { Value = 42.0 } }, "IMAGE", PngDeviceInfo);
            using SKBitmap bitmap = SKBitmap.Decode(png);
            Assert.IsNotNull(bitmap);
            int saturated = 0;
            for (int y = 0; y < bitmap.Height; y += 2)
            {
                for (int x = 0; x < bitmap.Width; x += 2)
                {
                    SKColor pixel = bitmap.GetPixel(x, y);
                    int max = Math.Max(pixel.Red, Math.Max(pixel.Green, pixel.Blue));
                    int min = Math.Min(pixel.Red, Math.Min(pixel.Green, pixel.Blue));
                    if (max - min > 40)
                    {
                        saturated++;
                    }
                }
            }
            Assert.AreEqual(0, saturated, "Linux Gauge output must be an explicit unsupported error image, not fake gauge drawing.");
        }
    }

    [TestMethod]
    [TestCategory("Memory")]
    public void RepeatedChartRenderLoop_HasStableProcessMemory()
    {
        var spec = new ChartSpec { Type = "Column" };
        string rdl = ReportFactory.BuildChartRdl(spec);
        var rows = ReportFactory.CreateRows();
        for (int i = 0; i < 8; i++)
        {
            RenderChartPair(rdl, rows);
        }
        CollectAndWait();
        var samples = new List<long>();
        for (int batch = 0; batch < 6; batch++)
        {
            for (int i = 0; i < 8; i++)
            {
                RenderChartPair(rdl, rows);
            }
            CollectAndWait();
            samples.Add(GetProcessRssBytes());
        }
        long earlyMin = samples.Take(3).Min();
        long lateMin = samples.Skip(3).Min();
        long growth = lateMin - earlyMin;
        Assert.IsTrue(growth < 48L * 1024 * 1024, $"Process RSS grew {growth / (1024 * 1024)} MB between early and late repeated chart-render batches (samples MB: {string.Join(", ", samples.Select(s => s / (1024 * 1024)))}).");
    }

    private static void RenderChartPair(string rdl, List<ChartRow> rows)
    {
        RenderRdl(rdl, rows, "PDF");
        RenderRdl(rdl, rows, "IMAGE", PngDeviceInfo);
    }

    private static byte[] RenderRdl(string rdl, object rows, string format, string deviceInfo = null)
    {
        using var report = new LocalReport();
        using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(rdl)))
        {
            report.LoadReportDefinition(stream);
        }
        report.DataSources.Add(new ReportDataSource("Data", rows));
        return deviceInfo == null ? report.Render(format) : report.Render(format, deviceInfo);
    }

    private static void AssertPngIsNonBlankChartPage(byte[] png, int minNonWhitePixels, int minDistinctColors)
    {
        AssertPngSignature(png);
        using SKBitmap bitmap = SKBitmap.Decode(png);
        Assert.IsNotNull(bitmap, "PNG output could not be decoded.");
        Assert.IsTrue(bitmap.Width >= 200 && bitmap.Height >= 100, $"Unexpected PNG dimensions {bitmap.Width}x{bitmap.Height}.");
        int nonWhite = 0;
        var colors = new HashSet<int>();
        for (int y = 0; y < bitmap.Height; y += 2)
        {
            for (int x = 0; x < bitmap.Width; x += 2)
            {
                SKColor pixel = bitmap.GetPixel(x, y);
                if (!(pixel.Red > 245 && pixel.Green > 245 && pixel.Blue > 245))
                {
                    nonWhite++;
                }
                colors.Add((pixel.Red << 16) | (pixel.Green << 8) | pixel.Blue);
            }
        }
        Assert.IsTrue(nonWhite >= minNonWhitePixels, $"PNG looks blank: non-white sampled pixels={nonWhite}, expected >= {minNonWhitePixels}.");
        Assert.IsTrue(colors.Count >= minDistinctColors, $"PNG lacks rendered chart content: distinct sampled colors={colors.Count}, expected >= {minDistinctColors}.");
    }

    private static void AssertDarkPixelsInTopBand(byte[] png, int minDarkPixels)
    {
        using SKBitmap bitmap = SKBitmap.Decode(png);
        Assert.IsNotNull(bitmap);
        int bandHeight = Math.Max(1, bitmap.Height / 4);
        int dark = 0;
        for (int y = 0; y < bandHeight; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                SKColor pixel = bitmap.GetPixel(x, y);
                if (pixel.Red < 110 && pixel.Green < 110 && pixel.Blue < 120)
                {
                    dark++;
                }
            }
        }
        Assert.IsTrue(dark >= minDarkPixels, $"Expected dark title/label pixels in top band, got {dark}.");
    }

    private static (int Yellow, int Magenta) CountImageColors(byte[] png)
    {
        using SKBitmap bitmap = SKBitmap.Decode(png);
        Assert.IsNotNull(bitmap);
        int yellow = 0;
        int magenta = 0;
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                SKColor pixel = bitmap.GetPixel(x, y);
                if (Math.Abs(pixel.Red - 255) <= 25 && Math.Abs(pixel.Green - 190) <= 25 && Math.Abs(pixel.Blue - 40) <= 25)
                {
                    yellow++;
                }
                if (Math.Abs(pixel.Red - 180) <= 25 && Math.Abs(pixel.Green - 40) <= 25 && Math.Abs(pixel.Blue - 120) <= 25)
                {
                    magenta++;
                }
            }
        }
        return (yellow, magenta);
    }

    private static void AssertPdfContainsNonBlankChartImage(byte[] pdf, int minNonWhitePixels, int minDistinctColors)
    {
        string header = Encoding.ASCII.GetString(pdf, 0, Math.Min(5, pdf.Length));
        Assert.AreEqual("%PDF-", header, "Output is not a PDF document.");
        string latin1 = Encoding.Latin1.GetString(pdf);
        Assert.IsTrue(latin1.Contains("/Subtype /Image"), "PDF does not contain an image XObject for the chart.");
        var imageMatches = Regex.Matches(latin1, @"/Subtype\s*/Image(?<dict>[^>]*?)>>\s*stream\r?\n", RegexOptions.Singleline);
        Assert.IsTrue(imageMatches.Count > 0, "No PDF image stream found.");
        var images = new List<(int Width, int Height, byte[] Pixels)>();
        foreach (Match match in imageMatches)
        {
            string dict = match.Groups["dict"].Value;
            if (!dict.Contains("/FlateDecode", StringComparison.Ordinal) || !dict.Contains("/DeviceRGB", StringComparison.Ordinal))
            {
                continue;
            }
            int width = ParsePdfInt(dict, "/Width");
            int height = ParsePdfInt(dict, "/Height");
            int length = ParsePdfInt(dict, "/Length");
            Assert.IsTrue(width > 0 && height > 0 && length > 0, "Invalid PDF image dictionary.");
            int streamStart = match.Index + match.Length;
            Assert.IsTrue(streamStart + length <= pdf.Length, "PDF image stream is truncated.");
            byte[] compressed = new byte[length];
            Array.Copy(pdf, streamStart, compressed, 0, length);
            using var input = new MemoryStream(compressed);
            using var zlib = new ZLibStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            zlib.CopyTo(output);
            byte[] pixels = output.ToArray();
            if (pixels.Length >= width * height * 3)
            {
                images.Add((width, height, pixels));
            }
        }
        Assert.IsTrue(images.Count > 0, "PDF chart image was not decodable as Flate RGB pixels.");
        int bestNonWhite = 0;
        int bestDistinct = 0;
        foreach (var image in images)
        {
            int nonWhite = 0;
            var colors = new HashSet<int>();
            int pixelCount = image.Width * image.Height;
            int step = Math.Max(1, pixelCount / 120000);
            for (int index = 0; index < pixelCount; index += step)
            {
                int offset = index * 3;
                byte r = image.Pixels[offset];
                byte g = image.Pixels[offset + 1];
                byte b = image.Pixels[offset + 2];
                if (!(r > 245 && g > 245 && b > 245))
                {
                    nonWhite++;
                }
                colors.Add((r << 16) | (g << 8) | b);
            }
            bestNonWhite = Math.Max(bestNonWhite, nonWhite);
            bestDistinct = Math.Max(bestDistinct, colors.Count);
        }
        Assert.IsTrue(bestNonWhite >= minNonWhitePixels, $"PDF embedded chart image looks blank: non-white pixels={bestNonWhite}.");
        Assert.IsTrue(bestDistinct >= minDistinctColors, $"PDF embedded chart image lacks rendered colors: distinct colors={bestDistinct}.");
    }

    private static int ParsePdfInt(string dict, string key)
    {
        Match match = Regex.Match(dict, Regex.Escape(key) + @"\s+(\d+)");
        return match.Success ? int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : 0;
    }

    private static void AssertPngSignature(byte[] png)
    {
        byte[] signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        Assert.IsTrue(png.Length > signature.Length, "PNG output too short.");
        for (int i = 0; i < signature.Length; i++)
        {
            Assert.AreEqual(signature[i], png[i], $"Invalid PNG signature byte at {i}.");
        }
    }

    private static void CollectAndWait()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Thread.Sleep(150);
    }

    private static long GetProcessRssBytes()
    {
        if (File.Exists("/proc/self/statm"))
        {
            string[] parts = File.ReadAllText("/proc/self/statm").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1 && long.TryParse(parts[1], out long residentPages))
            {
                return residentPages * Environment.SystemPageSize;
            }
        }
        return Environment.WorkingSet;
    }
}
