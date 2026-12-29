using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Microsoft.Reporting.NETCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RdlCore.Chart.PackageTests;

[TestClass]
public class PptxEditableTests
{
    private const string EditableDeviceInfo = "<DeviceInfo><Editable>true</Editable></DeviceInfo>";
    private static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
    private static readonly XNamespace P = "http://schemas.openxmlformats.org/presentationml/2006/main";

    [TestMethod]
    public void EditablePptx_TabularFixture_UsesNativeTableAndEditableText()
    {
        byte[] pptx = Render(ReportFactory.BuildTabularRdl(), ReportFactory.CreateRows(), EditableDeviceInfo);
        using ZipArchive zip = OpenZip(pptx);
        Assert.IsNotNull(zip.GetEntry("ppt/presentation.xml"));
        Assert.IsNotNull(zip.GetEntry("ppt/slides/slide1.xml"));
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        Assert.IsTrue(slide.Descendants(A + "tbl").Any(), "Editable tabular PPTX should contain a native DrawingML table.");
        Assert.AreEqual(0, slide.Descendants(P + "pic").Count(), "Simple tabular editable slide should not be flattened to a picture.");
        string[] texts = slide.Descendants(A + "t").Select(t => t.Value).ToArray();
        CollectionAssert.Contains(texts, "Category");
        CollectionAssert.Contains(texts, "Value");
        CollectionAssert.Contains(texts, "North America");
    }

    [TestMethod]
    public void EditablePptx_RichTextAndImage_ContainsNativeTextRunsAndPicture()
    {
        byte[] pptx = RenderFixture("rich-text-image.rdlc", null, EditableDeviceInfo);
        using ZipArchive zip = OpenZip(pptx);
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        var textShapes = slide.Descendants(P + "sp")
            .Where(sp => sp.Descendants(P + "cNvSpPr").Any(c => (string)c.Attribute("txBox") == "1"))
            .ToList();
        Assert.IsTrue(textShapes.Count >= 2, "Expected native editable text shapes for the rich text fixture.");
        string allText = string.Concat(slide.Descendants(A + "t").Select(t => t.Value));
        StringAssert.Contains(allText, "IMPORTANT: ");
        StringAssert.Contains(allText, "rich text mixes bold, color and regular runs");
        StringAssert.Contains(allText, "Second paragraph in italic serif text.");
        Assert.IsTrue(slide.Descendants(A + "srgbClr").Any(c => (string)c.Attribute("val") == "AA2020"));
        Assert.IsTrue(slide.Descendants(A + "srgbClr").Any(c => (string)c.Attribute("val") == "2040AA"));
        Assert.IsTrue(slide.Descendants(P + "pic").Any(), "Embedded image should be a native picture shape.");
        Assert.IsNotNull(zip.GetEntry("ppt/media/image1.png"));
        StringAssert.Contains(ReadEntry(zip, "ppt/slides/_rels/slide1.xml.rels"), "relationships/image");
    }

    [TestMethod]
    public void EditablePptx_ChartFallback_UsesPictureShape()
    {
        string rdl = ReportFactory.BuildChartRdl(new ChartSpec { Type = "Column" });
        byte[] pptx = Render(rdl, ReportFactory.CreateRows(), EditableDeviceInfo);
        using ZipArchive zip = OpenZip(pptx);
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        Assert.IsTrue(slide.Descendants(P + "pic").Any(), "Chart complex element should fall back to a picture shape.");
        Assert.IsTrue(zip.Entries.Any(e => e.FullName.StartsWith("ppt/media/image", StringComparison.Ordinal)), "Chart fallback image should be embedded in the PPTX package.");
    }

    [TestMethod]
    public void EditablePptx_MultiPageReport_ProducesNativeTextOnMultipleSlides()
    {
        var rows = new List<SalesRow>
        {
            new() { Category = "Row1", Value = 1 },
            new() { Category = "Row2", Value = 2 },
            new() { Category = "Row3", Value = 3 },
            new() { Category = "Row4", Value = 4 },
            new() { Category = "Row5", Value = 5 },
            new() { Category = "Row6", Value = 6 },
        };
        byte[] pptx = Render(ReportFactory.BuildMultiPageTablixRdl(), rows, EditableDeviceInfo);
        using ZipArchive zip = OpenZip(pptx);
        var slideEntries = zip.Entries
            .Where(e => e.FullName.StartsWith("ppt/slides/slide", StringComparison.Ordinal) && e.FullName.EndsWith(".xml", StringComparison.Ordinal))
            .OrderBy(e => e.FullName, StringComparer.Ordinal)
            .ToList();
        Assert.IsTrue(slideEntries.Count >= 2, $"Expected a multi-page PPTX, got {slideEntries.Count} slide(s).");
        int slidesWithNativeText = 0;
        foreach (ZipArchiveEntry slideEntry in slideEntries)
        {
            XDocument slide = LoadXml(zip, slideEntry.FullName);
            if (slide.Descendants(A + "t").Any() || slide.Descendants(A + "tbl").Any())
            {
                slidesWithNativeText++;
            }
        }
        Assert.IsTrue(slidesWithNativeText >= 2, $"Expected native content on at least two slides, got {slidesWithNativeText}.");
    }

    [TestMethod]
    public void DefaultRasterPptx_StillEmbedsOnePicturePerPage()
    {
        byte[] pptx = Render(ReportFactory.BuildTabularRdl(), ReportFactory.CreateRows(), null);
        using ZipArchive zip = OpenZip(pptx);
        Assert.IsNotNull(zip.GetEntry("ppt/media/image1.png"));
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        Assert.IsTrue(slide.Descendants(P + "pic").Any(), "Default PPTX mode must remain raster picture slides.");
        Assert.AreEqual(0, slide.Descendants(A + "t").Count(), "Default PPTX mode should not emit native text shapes.");
        Assert.AreEqual(0, slide.Descendants(A + "tbl").Count(), "Default PPTX mode should not emit native tables.");
    }

    private static byte[] RenderFixture(string fixtureFile, IEnumerable<object> rows, string deviceInfo)
    {
        using var report = new LocalReport();
        using (Stream stream = File.OpenRead(FixturePath(fixtureFile)))
        {
            report.LoadReportDefinition(stream);
        }
        if (rows != null)
        {
            report.DataSources.Add(new ReportDataSource("Data", rows));
        }
        return deviceInfo == null ? report.Render("PPTX") : report.Render("PPTX", deviceInfo);
    }

    private static byte[] Render(string rdl, IEnumerable<object> rows, string deviceInfo)
    {
        using var report = new LocalReport();
        using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(rdl)))
        {
            report.LoadReportDefinition(stream);
        }
        if (rows != null)
        {
            report.DataSources.Add(new ReportDataSource("Data", rows));
        }
        return deviceInfo == null ? report.Render("PPTX") : report.Render("PPTX", deviceInfo);
    }

    private static string FixturePath(string name)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
        Assert.IsTrue(File.Exists(path), $"Fixture not found: {path}");
        return path;
    }

    private static ZipArchive OpenZip(byte[] bytes)
    {
        return new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
    }

    private static XDocument LoadXml(ZipArchive zip, string entryName)
    {
        ZipArchiveEntry entry = zip.GetEntry(entryName);
        Assert.IsNotNull(entry, $"Missing PPTX entry '{entryName}'.");
        using Stream stream = entry.Open();
        return XDocument.Load(stream);
    }

    private static string ReadEntry(ZipArchive zip, string entryName)
    {
        ZipArchiveEntry entry = zip.GetEntry(entryName);
        Assert.IsNotNull(entry, $"Missing PPTX entry '{entryName}'.");
        using Stream stream = entry.Open();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
