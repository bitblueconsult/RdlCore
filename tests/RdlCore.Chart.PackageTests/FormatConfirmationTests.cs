using System.IO.Compression;
using System.Text;
using Microsoft.Reporting.NETCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RdlCore.Chart.PackageTests;

[TestClass]
public class FormatConfirmationTests
{
    private static byte[] RenderFormat(string format, string deviceInfo = null)
    {
        string rdl = ReportFactory.BuildChartRdl(new ChartSpec { Type = "Column" });
        var rows = ReportFactory.CreateRows();
        using var report = new LocalReport();
        using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(rdl)))
        {
            report.LoadReportDefinition(stream);
        }
        report.DataSources.Add(new ReportDataSource("Data", rows));
        return deviceInfo == null ? report.Render(format) : report.Render(format, deviceInfo);
    }

    [TestMethod]
    [DataRow("PDF", DisplayName = "PDF")]
    [DataRow("HTML5", DisplayName = "HTML5")]
    [DataRow("HTML4.0", DisplayName = "HTML4.0")]
    [DataRow("MHTML", DisplayName = "MHTML")]
    [DataRow("EXCELOPENXML", DisplayName = "EXCELOPENXML")]
    [DataRow("WORDOPENXML", DisplayName = "WORDOPENXML")]
    [DataRow("CSV", DisplayName = "CSV")]
    [DataRow("XML", DisplayName = "XML")]
    public void CrossPlatformFormat_RendersUsableOutput(string format)
    {
        byte[] output = RenderFormat(format);
        Assert.IsTrue(output.Length > 100, $"{format} output unexpectedly small.");
        switch (format)
        {
            case "PDF":
                Assert.AreEqual("%PDF-", Encoding.ASCII.GetString(output, 0, 5));
                break;
            case "HTML5":
                Assert.AreEqual("<!DOCTYPE html>", Encoding.UTF8.GetString(output, 0, 15), "HTML5 output signature changed.");
                break;
            case "HTML4.0":
                Assert.IsTrue(Encoding.UTF8.GetString(output, 0, Math.Min(100, output.Length)).Contains("HTML 4.0"), "HTML4.0 signature changed.");
                break;
            case "MHTML":
                Assert.IsTrue(Encoding.ASCII.GetString(output, 0, Math.Min(100, output.Length)).StartsWith("MIME-Version:", StringComparison.Ordinal));
                break;
            case "EXCELOPENXML":
                AssertZipContains(output, "xl/workbook.xml");
                break;
            case "WORDOPENXML":
                AssertZipContains(output, "word/document.xml");
                break;
            case "CSV":
                string csv = Encoding.UTF8.GetString(output);
                StringAssert.Contains(csv, "FY 2024");
                StringAssert.Contains(csv, "North America");
                break;
            case "XML":
                string xml = Encoding.UTF8.GetString(output);
                StringAssert.Contains(xml, "<Report");
                StringAssert.Contains(xml, "North America");
                break;
        }
    }

    [TestMethod]
    [DataRow("IMAGE", "PNG", DisplayName = "IMAGE:PNG")]
    [DataRow("IMAGE", "JPEG", DisplayName = "IMAGE:JPEG")]
    public void CrossPlatformImageFormat_RendersUsableOutput(string format, string imageFormat)
    {
        byte[] output = RenderFormat(format, $"<DeviceInfo><OutputFormat>{imageFormat}</OutputFormat></DeviceInfo>");
        Assert.IsTrue(output.Length > 1000, $"{imageFormat} output unexpectedly small.");
        if (imageFormat == "PNG")
        {
            byte[] signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            for (int i = 0; i < signature.Length; i++)
            {
                Assert.AreEqual(signature[i], output[i]);
            }
        }
        else
        {
            Assert.AreEqual(0xFF, output[0]);
            Assert.AreEqual(0xD8, output[1]);
        }
    }

    [TestMethod]
    [DataRow("WORD", "WORD", DisplayName = "WORD")]
    [DataRow("Excel", "Excel", DisplayName = "Excel")]
    [DataRow("IMAGE", "BMP", DisplayName = "IMAGE:BMP")]
    [DataRow("IMAGE", "GIF", DisplayName = "IMAGE:GIF")]
    [DataRow("IMAGE", "TIFF", DisplayName = "IMAGE:TIFF")]
    [DataRow("IMAGE", "EMF", DisplayName = "IMAGE:EMF")]
    [DataRow("IMAGE", "EMFPLUS", DisplayName = "IMAGE:EMFPLUS")]
    public void RemovedFormat_FailsClearlyOnAllPlatforms(string format, string expected)
    {
        string deviceInfo = format == "IMAGE" ? $"<DeviceInfo><OutputFormat>{expected}</OutputFormat></DeviceInfo>" : null;
        var exception = CaptureException(() => RenderFormat(format, deviceInfo));
        Exception inner = exception;
        while (inner.InnerException != null)
        {
            inner = inner.InnerException;
        }
        Assert.IsTrue(
            inner is PlatformNotSupportedException || inner is NotSupportedException || inner is ArgumentOutOfRangeException,
            $"{format}/{expected} should fail as removed/unsupported with a clear exception, got {inner.GetType().FullName}: {inner.Message}");
    }

    [TestMethod]
    public void Csv2AndExcelTables_RenderTabularReport()
    {
        string rdl = ReportFactory.BuildTabularRdl();
        var rows = ReportFactory.CreateRows();
        byte[] csv2;
        byte[] xlsx;
        using (var report = new LocalReport())
        {
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(rdl)))
            {
                report.LoadReportDefinition(stream);
            }
            report.DataSources.Add(new ReportDataSource("Data", rows));
            csv2 = report.Render("CSV2");
            xlsx = report.Render("EXCELTABLES");
        }
        string csv = Encoding.UTF8.GetString(csv2);
        StringAssert.Contains(csv, "Category");
        StringAssert.Contains(csv, "North America");
        AssertZipContains(xlsx, "xl/workbook.xml");
    }

    [TestMethod]
    public void Pptx_DefaultRendersEditableSlidesForReportPages()
    {
        string rdl = ReportFactory.BuildTabularRdl();
        byte[] pptx;
        using (var report = new LocalReport())
        {
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(rdl)))
            {
                report.LoadReportDefinition(stream);
            }
            report.DataSources.Add(new ReportDataSource("Data", ReportFactory.CreateRows()));
            pptx = report.Render("PPTX");
        }
        using (var zip = new System.IO.Compression.ZipArchive(new MemoryStream(pptx)))
        {
            Assert.IsNotNull(zip.GetEntry("ppt/presentation.xml"));
            Assert.IsNotNull(zip.GetEntry("ppt/slides/slide1.xml"));
            string slideXml;
            using (var reader = new StreamReader(zip.GetEntry("ppt/slides/slide1.xml").Open(), Encoding.UTF8))
            {
                slideXml = reader.ReadToEnd();
            }
            StringAssert.Contains(slideXml, "<a:tbl>", "Default PPTX should render native editable tables.");
            StringAssert.Contains(slideXml, "North America", "Default PPTX should render native editable text.");
        }
    }

    [TestMethod]
    [DataRow("<DeviceInfo><Editable>false</Editable></DeviceInfo>", DisplayName = "Editable=false")]
    [DataRow("<DeviceInfo><Raster>true</Raster></DeviceInfo>", DisplayName = "Raster=true")]
    public void Pptx_ExplicitRasterDeviceInfo_RendersRasterSlidesForReportPages(string deviceInfo)
    {
        string rdl = ReportFactory.BuildTabularRdl();
        byte[] pptx;
        using (var report = new LocalReport())
        {
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(rdl)))
            {
                report.LoadReportDefinition(stream);
            }
            report.DataSources.Add(new ReportDataSource("Data", ReportFactory.CreateRows()));
            pptx = report.Render("PPTX", deviceInfo);
        }
        using (var zip = new System.IO.Compression.ZipArchive(new MemoryStream(pptx)))
        {
            Assert.IsNotNull(zip.GetEntry("ppt/presentation.xml"));
            Assert.IsNotNull(zip.GetEntry("ppt/slides/slide1.xml"));
            Assert.IsNotNull(zip.GetEntry("ppt/media/image1.png"));
        }
    }

    [TestMethod]
    public void RplIsInternal_AndNotAvailableThroughPublicLocalReportRender()
    {
        var exception = CaptureException(() => RenderFormat("RPL"));
        Exception inner = exception;
        while (inner.InnerException != null)
        {
            inner = inner.InnerException;
        }
        Assert.IsInstanceOfType(inner, typeof(ArgumentOutOfRangeException));
    }

    private static Exception CaptureException(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            return ex;
        }
        Assert.Fail("Expected exception was not thrown.");
        return null;
    }

    private static void AssertZipContains(byte[] bytes, string entryName)
    {
        using var stream = new MemoryStream(bytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        Assert.IsNotNull(archive.GetEntry(entryName), $"Expected ZIP entry '{entryName}'.");
    }

    private static void AssertOleSignature(byte[] bytes, string format)
    {
        byte[] signature = { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 };
        Assert.IsTrue(bytes.Length > signature.Length, $"{format} output too short.");
        for (int i = 0; i < signature.Length; i++)
        {
            Assert.AreEqual(signature[i], bytes[i], $"{format} OLE signature mismatch at {i}.");
        }
    }
}
