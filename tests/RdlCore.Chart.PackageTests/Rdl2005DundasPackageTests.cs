using Microsoft.Reporting.NETCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace RdlCore.Chart.PackageTests;

[TestClass]
public class Rdl2005DundasPackageTests
{
    private sealed class DundasRow
    {
        public string Category { get; set; }
        public double Value { get; set; }
    }

    [TestMethod]
    public void Rdl2005_DundasChartCriWithDundasFontString_RendersWithoutGdiPlus()
    {
        using var report = new LocalReport();
        string fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "rdl2005-dundas-font.rdlc");
        Assert.IsTrue(File.Exists(fixture), $"Fixture not found: {fixture}");
        using (Stream stream = File.OpenRead(fixture))
        {
            report.LoadReportDefinition(stream);
        }
        report.DataSources.Add(new ReportDataSource("Data", new[]
        {
            new DundasRow { Category = "A", Value = 10 },
            new DundasRow { Category = "B", Value = 20 },
        }));

        byte[] png = report.Render("IMAGE", "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>");
        Assert.IsTrue(png.Length > 100, "2005 Dundas CRI chart should render a non-empty PNG.");
        using SKBitmap bitmap = SKBitmap.Decode(png);
        Assert.IsNotNull(bitmap, "2005 Dundas CRI chart output should decode as PNG.");
        Assert.IsTrue(bitmap.Width > 100 && bitmap.Height > 100, $"Unexpected chart dimensions {bitmap.Width}x{bitmap.Height}.");
    }
}
