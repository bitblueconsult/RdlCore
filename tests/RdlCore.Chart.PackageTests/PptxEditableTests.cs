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
    public void DefaultPptx_TabularFixture_UsesNativeTableAndEditableText()
    {
        byte[] pptx = Render(ReportFactory.BuildTabularRdl(), ReportFactory.CreateRows(), null);
        using ZipArchive zip = OpenZip(pptx);
        Assert.IsNotNull(zip.GetEntry("ppt/presentation.xml"));
        Assert.IsNotNull(zip.GetEntry("ppt/slides/slide1.xml"));
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        Assert.IsTrue(slide.Descendants(A + "tbl").Any(), "Default PPTX should contain a native DrawingML table.");
        Assert.AreEqual(0, slide.Descendants(P + "pic").Count(), "Simple tabular default slide should not be flattened to a picture.");
        string[] texts = slide.Descendants(A + "t").Select(t => t.Value).ToArray();
        CollectionAssert.Contains(texts, "Category");
        CollectionAssert.Contains(texts, "Value");
        CollectionAssert.Contains(texts, "North America");
    }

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
    public void DefaultPptx_RichTextAndImage_ContainsNativeTextRunsAndPicture()
    {
        byte[] pptx = RenderFixture("rich-text-image.rdlc", null, null);
        using ZipArchive zip = OpenZip(pptx);
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        var textShapes = slide.Descendants(P + "sp")
            .Where(sp => sp.Descendants(P + "cNvSpPr").Any(c => (string)c.Attribute("txBox") == "1"))
            .ToList();
        Assert.IsTrue(textShapes.Count >= 2, "Expected native default text shapes for the rich text fixture.");
        string allText = string.Concat(slide.Descendants(A + "t").Select(t => t.Value));
        StringAssert.Contains(allText, "IMPORTANT: ");
        StringAssert.Contains(allText, "Second paragraph in italic serif text.");
        Assert.IsTrue(slide.Descendants(P + "pic").Any(), "Embedded image should be a native picture shape by default.");
        Assert.IsNotNull(zip.GetEntry("ppt/media/image1.png"));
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
    public void DefaultPptx_ChartFallback_UsesPictureShape()
    {
        string rdl = ReportFactory.BuildChartRdl(new ChartSpec { Type = "Column" });
        byte[] pptx = Render(rdl, ReportFactory.CreateRows(), null);
        using ZipArchive zip = OpenZip(pptx);
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        Assert.IsTrue(slide.Descendants(P + "pic").Any(), "Default chart complex element should fall back to a picture shape.");
        Assert.IsTrue(zip.Entries.Any(e => e.FullName.StartsWith("ppt/media/image", StringComparison.Ordinal)), "Default chart fallback image should be embedded in the PPTX package.");
    }

    [TestMethod]
    public void DefaultPptx_MapFallback_UsesPictureShape()
    {
        byte[] pptx = RenderFixture("map-trade-accra.rdlc", null, null);
        using ZipArchive zip = OpenZip(pptx);
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        Assert.IsTrue(slide.Descendants(P + "pic").Any(), "Default map complex element should fall back to a picture shape.");
        Assert.IsTrue(zip.Entries.Any(e => e.FullName.StartsWith("ppt/media/image", StringComparison.Ordinal)), "Default map fallback image should be embedded in the PPTX package.");
    }

    [TestMethod]
    public void DefaultPptx_MultiPageReport_ProducesNativeTextOnMultipleSlides()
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
        byte[] pptx = Render(ReportFactory.BuildMultiPageTablixRdl(), rows, null);
        using ZipArchive zip = OpenZip(pptx);
        var slideEntries = zip.Entries
            .Where(e => e.FullName.StartsWith("ppt/slides/slide", StringComparison.Ordinal) && e.FullName.EndsWith(".xml", StringComparison.Ordinal))
            .OrderBy(e => e.FullName, StringComparer.Ordinal)
            .ToList();
        Assert.IsTrue(slideEntries.Count >= 2, $"Expected a default multi-page PPTX, got {slideEntries.Count} slide(s).");
        int slidesWithNativeText = 0;
        foreach (ZipArchiveEntry slideEntry in slideEntries)
        {
            XDocument slide = LoadXml(zip, slideEntry.FullName);
            if (slide.Descendants(A + "t").Any() || slide.Descendants(A + "tbl").Any())
            {
                slidesWithNativeText++;
            }
        }
        Assert.IsTrue(slidesWithNativeText >= 2, $"Expected native default content on at least two slides, got {slidesWithNativeText}.");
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
    [DataRow("<DeviceInfo><Editable>false</Editable></DeviceInfo>", DisplayName = "Editable=false")]
    [DataRow("<DeviceInfo><Raster>true</Raster></DeviceInfo>", DisplayName = "Raster=true")]
    [DataRow("<DeviceInfo><Editable>true</Editable><Raster>true</Raster></DeviceInfo>", DisplayName = "Raster=true overrides Editable=true")]
    public void ExplicitRasterPptx_EmbedsOnePicturePerPage(string rasterDeviceInfo)
    {
        byte[] pptx = Render(ReportFactory.BuildTabularRdl(), ReportFactory.CreateRows(), rasterDeviceInfo);
        using ZipArchive zip = OpenZip(pptx);
        Assert.IsNotNull(zip.GetEntry("ppt/media/image1.png"));
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        Assert.IsTrue(slide.Descendants(P + "pic").Any(), "Explicit raster PPTX mode must use picture slides.");
        Assert.AreEqual(0, slide.Descendants(A + "t").Count(), "Explicit raster PPTX mode should not emit native text shapes.");
        Assert.AreEqual(0, slide.Descendants(A + "tbl").Count(), "Explicit raster PPTX mode should not emit native tables.");
    }

    [TestMethod]
    public void DefaultPptx_MergedGroupedTablix_UsesNativeTableWithGridSpanAndHMerge()
    {
        var rows = new List<GroupedRow>
        {
            new() { Region = "North", Category = "Widgets", Series = "2024", Value = 10, Target = 12 },
            new() { Region = "North", Category = "Gadgets", Series = "2025", Value = 20, Target = 18 },
        };
        byte[] pptx = RenderFixture("tabular-groups-merges.rdlc", rows, null);
        using ZipArchive zip = OpenZip(pptx);
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        XElement table = slide.Descendants(A + "tbl").SingleOrDefault();
        Assert.IsNotNull(table, "Merged rectangular tablix should be emitted as a native DrawingML table by default.");
        Assert.AreEqual(0, slide.Descendants(P + "pic").Count(), "Default native merged table should not be flattened to a picture.");
        var cells = table.Descendants(A + "tc").ToList();
        Assert.IsTrue(cells.Any(tc => (string)tc.Attribute("gridSpan") == "2"), "Expected a gridSpan=\"2\" merged cell.");
        Assert.IsTrue(cells.Any(tc => (string)tc.Attribute("hMerge") == "1"), "Expected an hMerge=\"1\" covered cell.");
        string[] defaultTexts = table.Descendants(A + "t").Select(t => t.Value).ToArray();
        CollectionAssert.Contains(defaultTexts, "Region / Category");
        CollectionAssert.Contains(defaultTexts, "Grand total");
    }

    [TestMethod]
    public void EditablePptx_MergedGroupedTablix_UsesNativeTableWithGridSpanAndHMerge()
    {
        var rows = new List<GroupedRow>
        {
            new() { Region = "North", Category = "Widgets", Series = "2024", Value = 10, Target = 12 },
            new() { Region = "North", Category = "Gadgets", Series = "2025", Value = 20, Target = 18 },
        };
        byte[] pptx = RenderFixture("tabular-groups-merges.rdlc", rows, EditableDeviceInfo);
        using ZipArchive zip = OpenZip(pptx);
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        XElement table = slide.Descendants(A + "tbl").SingleOrDefault();
        Assert.IsNotNull(table, "Merged rectangular tablix should be emitted as a native DrawingML table.");
        Assert.AreEqual(0, slide.Descendants(P + "pic").Count(), "Native merged table should not be flattened to a picture.");
        var cells = table.Descendants(A + "tc").ToList();
        Assert.IsTrue(cells.Any(tc => (string)tc.Attribute("gridSpan") == "2"), "Expected a gridSpan=\"2\" merged cell.");
        Assert.IsTrue(cells.Any(tc => (string)tc.Attribute("hMerge") == "1"), "Expected an hMerge=\"1\" covered cell.");
        string[] texts = table.Descendants(A + "t").Select(t => t.Value).ToArray();
        CollectionAssert.Contains(texts, "Region / Category");
        CollectionAssert.Contains(texts, "Grand total");
    }

    [TestMethod]
    public void EditablePptx_TableWithVerticalWritingMode_PreservesBodyPrVert()
    {
        string rdl = ReportFactory.BuildTabularRdl().Replace(
            "<Value>Category</Value></TextRun></TextRuns></Paragraph></Paragraphs><Style />",
            "<Value>Category</Value></TextRun></TextRuns></Paragraph></Paragraphs><Style><WritingMode>Rotate270</WritingMode></Style>");
        byte[] pptx = Render(rdl, ReportFactory.CreateRows(), EditableDeviceInfo);
        using ZipArchive zip = OpenZip(pptx);
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        XElement table = slide.Descendants(A + "tbl").SingleOrDefault();
        Assert.IsNotNull(table, "Tabular textbox should be emitted as a native DrawingML table.");
        XElement cellBody = table.Descendants(A + "tc").Select(tc => tc.Element(A + "txBody")?.Element(A + "bodyPr")).FirstOrDefault(bp => bp?.Attribute("vert") != null);
        Assert.IsNotNull(cellBody, "Expected table cell bodyPr with vertical text orientation.");
        Assert.AreEqual("vert270", (string)cellBody.Attribute("vert"));
    }

    [TestMethod]
    public void EditablePptx_VerticalAndRotatedText_PreservesBodyPrOrientation()
    {
        byte[] pptx = Render(BuildVerticalRotatedTextRdl(), null, EditableDeviceInfo);
        using ZipArchive zip = OpenZip(pptx);
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        XElement verticalShape = slide.Descendants(P + "sp").FirstOrDefault(sp => sp.Descendants(A + "t").Any(t => t.Value == "Vertical sample"));
        Assert.IsNotNull(verticalShape, "Vertical textbox should remain an editable text shape.");
        XElement verticalBody = verticalShape.Descendants(A + "bodyPr").Single();
        Assert.AreEqual("vert", (string)verticalBody.Attribute("vert"));
        Assert.AreEqual("ctr", (string)verticalBody.Attribute("anchor"));
        XElement rotatedShape = slide.Descendants(P + "sp").FirstOrDefault(sp => sp.Descendants(A + "t").Any(t => t.Value == "Rotated sample"));
        Assert.IsNotNull(rotatedShape, "Rotated textbox should remain an editable text shape.");
        XElement rotatedBody = rotatedShape.Descendants(A + "bodyPr").Single();
        Assert.AreEqual("vert270", (string)rotatedBody.Attribute("vert"));
        Assert.AreEqual("b", (string)rotatedBody.Attribute("anchor"));
    }

    [TestMethod]
    public void EditablePptx_OverlineTextDecoration_StaysEditableWithoutUnsupportedAttribute()
    {
        byte[] pptx = Render(BuildOverlineRdl(), null, EditableDeviceInfo);
        using ZipArchive zip = OpenZip(pptx);
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        XElement shape = slide.Descendants(P + "sp").FirstOrDefault(sp => sp.Descendants(A + "t").Any(t => t.Value == "Overline sample"));
        Assert.IsNotNull(shape, "Overline textbox should remain editable text.");
        XElement run = shape.Descendants(A + "r").Single(r => r.Element(A + "t")?.Value == "Overline sample");
        XElement runProps = run.Element(A + "rPr");
        Assert.IsNotNull(runProps);
        Assert.IsNull(runProps.Attribute("u"), "Overline must not be mis-mapped to underline.");
        Assert.IsNull(runProps.Attribute("strike"), "Overline must not be mis-mapped to strikethrough.");
        Assert.IsFalse(
            shape.DescendantsAndSelf().Any(e => e.Name.LocalName.Contains("overline", StringComparison.OrdinalIgnoreCase)
                || e.Attributes().Any(a => a.Name.LocalName.Contains("overline", StringComparison.OrdinalIgnoreCase))),
            "DrawingML has no overline attribute/element; none should be emitted.");
    }

    [TestMethod]
    public void EditablePptx_BackgroundImageRepeat_UsesDrawingMLTileAndClipStaysStretch()
    {
        byte[] pptx = Render(BuildBackgroundTilingRdl(), null, EditableDeviceInfo);
        using ZipArchive zip = OpenZip(pptx);
        XDocument slide = LoadXml(zip, "ppt/slides/slide1.xml");
        var pictures = slide.Descendants(P + "pic").ToList();
        Assert.AreEqual(3, pictures.Count, "Expected one native picture per background rectangle.");
        var tiles = pictures.Select(p => p.Element(P + "blipFill")?.Element(A + "tile")).Where(t => t != null).ToList();
        var stretches = pictures.Select(p => p.Element(P + "blipFill")?.Element(A + "stretch")).Where(s => s != null).ToList();
        Assert.AreEqual(2, tiles.Count, "Repeat/RepeatX backgrounds should use a:blipFill/a:tile.");
        Assert.AreEqual(1, stretches.Count, "Clip background should remain a stretched picture.");
        foreach (XElement tile in tiles)
        {
            Assert.AreEqual("100000", (string)tile.Attribute("sx"));
            Assert.AreEqual("100000", (string)tile.Attribute("sy"));
        }
    }

    private sealed class GroupedRow
    {
        public string Region { get; set; }
        public string Category { get; set; }
        public string Series { get; set; }
        public double Value { get; set; }
        public double Target { get; set; }
    }



    private static string BuildVerticalRotatedTextRdl()
    {
        return @"<?xml version=""1.0"" encoding=""utf-8""?>
<Report xmlns=""http://schemas.microsoft.com/sqlserver/reporting/2016/01/reportdefinition"" xmlns:rd=""http://schemas.microsoft.com/SQLServer/reporting/reportdesigner"">
  <ReportSections><ReportSection><Body><ReportItems>
    <Textbox Name=""VerticalText"">
      <Top>0.1in</Top><Left>0.1in</Left><Height>2in</Height><Width>0.6in</Width>
      <Style><WritingMode>Vertical</WritingMode><VerticalAlign>Middle</VerticalAlign></Style>
      <Paragraphs><Paragraph><TextRuns><TextRun><Value>Vertical sample</Value><Style><FontFamily>DejaVu Sans</FontFamily><FontSize>10pt</FontSize></Style></TextRun></TextRuns></Paragraph></Paragraphs>
    </Textbox>
    <Textbox Name=""RotatedText"">
      <Top>0.1in</Top><Left>1in</Left><Height>2in</Height><Width>0.6in</Width>
      <Style><WritingMode>Rotate270</WritingMode><VerticalAlign>Bottom</VerticalAlign></Style>
      <Paragraphs><Paragraph><TextRuns><TextRun><Value>Rotated sample</Value><Style><FontFamily>DejaVu Sans</FontFamily><FontSize>10pt</FontSize></Style></TextRun></TextRuns></Paragraph></Paragraphs>
    </Textbox>
  </ReportItems><Height>2.2in</Height></Body><Width>2in</Width>
  <Page><PageHeight>2.5in</PageHeight><PageWidth>2.5in</PageWidth></Page></ReportSection></ReportSections>
</Report>";
    }

    private static string BuildOverlineRdl()
    {
        return @"<?xml version=""1.0"" encoding=""utf-8""?>
<Report xmlns=""http://schemas.microsoft.com/sqlserver/reporting/2016/01/reportdefinition"" xmlns:rd=""http://schemas.microsoft.com/SQLServer/reporting/reportdesigner"">
  <ReportSections><ReportSection><Body><ReportItems>
    <Textbox Name=""OverlineText"">
      <Top>0.1in</Top><Left>0.1in</Left><Height>0.4in</Height><Width>3in</Width>
      <Paragraphs><Paragraph><TextRuns><TextRun><Value>Overline sample</Value><Style><FontFamily>DejaVu Sans</FontFamily><FontSize>12pt</FontSize><TextDecoration>Overline</TextDecoration></Style></TextRun></TextRuns></Paragraph></Paragraphs>
    </Textbox>
  </ReportItems><Height>0.6in</Height></Body><Width>3.5in</Width>
  <Page><PageHeight>1in</PageHeight><PageWidth>3.5in</PageWidth></Page></ReportSection></ReportSections>
</Report>";
    }

    private static string BuildBackgroundTilingRdl()
    {
        string png = ReportFactory.CreatePngBase64();
        return $@"<?xml version=""1.0"" encoding=""utf-8""?>
<Report xmlns=""http://schemas.microsoft.com/sqlserver/reporting/2016/01/reportdefinition"" xmlns:rd=""http://schemas.microsoft.com/SQLServer/reporting/reportdesigner"">
  <EmbeddedImages><EmbeddedImage Name=""TilePng""><MIMEType>image/png</MIMEType><ImageData>{png}</ImageData></EmbeddedImage></EmbeddedImages>
  <ReportSections><ReportSection><Body><ReportItems>
    <Rectangle Name=""TileBoth""><Top>0.1in</Top><Left>0.1in</Left><Height>0.8in</Height><Width>0.8in</Width>
      <Style><BackgroundImage><Source>Embedded</Source><Value>TilePng</Value><MIMEType>image/png</MIMEType><BackgroundRepeat>Repeat</BackgroundRepeat></BackgroundImage></Style>
    </Rectangle>
    <Rectangle Name=""TileX""><Top>0.1in</Top><Left>1.1in</Left><Height>0.8in</Height><Width>0.8in</Width>
      <Style><BackgroundImage><Source>Embedded</Source><Value>TilePng</Value><MIMEType>image/png</MIMEType><BackgroundRepeat>RepeatX</BackgroundRepeat></BackgroundImage></Style>
    </Rectangle>
    <Rectangle Name=""ClipOne""><Top>0.1in</Top><Left>2.1in</Left><Height>0.8in</Height><Width>0.8in</Width>
      <Style><BackgroundImage><Source>Embedded</Source><Value>TilePng</Value><MIMEType>image/png</MIMEType><BackgroundRepeat>Clip</BackgroundRepeat></BackgroundImage></Style>
    </Rectangle>
  </ReportItems><Height>1in</Height></Body><Width>3.1in</Width>
  <Page><PageHeight>1.2in</PageHeight><PageWidth>3.3in</PageWidth></Page></ReportSection></ReportSections>
</Report>";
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
