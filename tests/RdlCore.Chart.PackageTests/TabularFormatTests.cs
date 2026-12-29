using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Microsoft.Reporting.NETCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace RdlCore.Chart.PackageTests;

[TestClass]
public class TabularFormatTests
{
    private const string SubreportMainFixture = "subreport-expressions-parameters.rdlc";
    private const string SubreportDetailFixture = "SubreportDetail.rdlc";
    private const string GroupedFixture = "tabular-groups-merges.rdlc";

    [TestMethod]
    public void SubreportFixture_Csv2_EmitsOnlyFirstTableWithCleanHeaderAndRows()
    {
        byte[] output = Render(SubreportMainFixture, "CSV2", withSubreport: true);
        string csv = Encoding.UTF8.GetString(output).TrimStart('\uFEFF');
        string expected =
            "Category,Series,Value\r\n" +
            "Widgets,2024,10.00\r\n" +
            "Widgets,2025,15.00\r\n" +
            "Gadgets,2024,20.00\r\n" +
            "Gadgets,2025,8.00\r\n";
        Assert.AreEqual(expected, csv);
    }

    [TestMethod]
    public void SubreportFixture_ExcelTables_EmitsOneSheetPerTablix()
    {
        byte[] output = Render(SubreportMainFixture, "EXCELTABLES", withSubreport: true);
        List<XlsxSheet> sheets = ReadXlsx(output);
        CollectionAssert.AreEqual(new[] { "SubTable", "MainTable" }, sheets.Select(s => s.Name).ToArray());
        foreach (XlsxSheet sheet in sheets)
        {
            AssertSheetCells(sheet,
                ("A1", "Category"), ("B1", "Series"), ("C1", "Value"),
                ("A2", "Widgets"), ("B2", "2024"), ("C2", "10.00"),
                ("A3", "Widgets"), ("B3", "2025"), ("C3", "15.00"),
                ("A4", "Gadgets"), ("B4", "2024"), ("C4", "20.00"),
                ("A5", "Gadgets"), ("B5", "2025"), ("C5", "8.00"));
            Assert.AreEqual(15, sheet.Cells.Count, $"Sheet '{sheet.Name}' has unexpected extra cells.");
        }
    }

    [TestMethod]
    public void GroupedMergedTablix_Csv2_EmitsCleanTableWithoutRepeatedHeadersOrBlankRows()
    {
        byte[] output = Render(GroupedFixture, "CSV2");
        string csv = Encoding.UTF8.GetString(output).TrimStart('\uFEFF');
        string expected =
            "Region / Category,Series,Value,\r\n" +
            "Region: North,Region: North,Region total,45\r\n" +
            "North,Gadgets,2024,20.00\r\n" +
            "North,Widgets,2024,10.00\r\n" +
            "North,Widgets,2025,15.00\r\n" +
            "Region: South,Region: South,Region total,34\r\n" +
            "South,Gadgets,2025,8.00\r\n" +
            "South,Widgets,2024,12.00\r\n" +
            "Grand total,Grand total,Rows: 6,79\r\n";
        Assert.AreEqual(expected, csv);
    }

    [TestMethod]
    public void GroupedMergedTablix_ExcelTables_EmitsSingleSheetWithMergesAndRows()
    {
        byte[] output = Render(GroupedFixture, "EXCELTABLES");
        List<XlsxSheet> sheets = ReadXlsx(output);
        Assert.AreEqual(1, sheets.Count, "Expected exactly one worksheet for the grouped tablix.");
        XlsxSheet sheet = sheets[0];
        Assert.AreEqual("GroupedTable", sheet.Name);
        AssertSheetCells(sheet,
            ("A1", "Region / Category"), ("B1", "Series"), ("C1", "Value"), ("D1", ""),
            ("A2", "Region: North"), ("C2", "Region total"), ("D2", "45"),
            ("A3", "North"), ("B3", "Gadgets"), ("C3", "2024"), ("D3", "20.00"),
            ("A4", "North"), ("B4", "Widgets"), ("C4", "2024"), ("D4", "10.00"),
            ("A5", "North"), ("B5", "Widgets"), ("C5", "2025"), ("D5", "15.00"),
            ("A6", "Region: South"), ("C6", "Region total"), ("D6", "34"),
            ("A7", "South"), ("B7", "Gadgets"), ("C7", "2025"), ("D7", "8.00"),
            ("A8", "South"), ("B8", "Widgets"), ("C8", "2024"), ("D8", "12.00"),
            ("A9", "Grand total"), ("C9", "Rows: 6"), ("D9", "79"));
        CollectionAssert.AreEqual(new[] { "A2:B2", "A6:B6", "A9:B9" }, sheet.Merges);
    }

    private static byte[] Render(string fixtureFile, string format, bool withSubreport = false)
    {
        using var report = new LocalReport();
        using (Stream stream = File.OpenRead(FixturePath(fixtureFile)))
        {
            report.LoadReportDefinition(stream);
        }
        if (withSubreport)
        {
            using (Stream subStream = File.OpenRead(FixturePath(SubreportDetailFixture)))
            {
                report.LoadSubreportDefinition("SubreportDetail", subStream);
            }
            report.SubreportProcessing += (_, e) =>
            {
                if (e.DataSourceNames.Any(name => string.Equals(name, "Data", StringComparison.OrdinalIgnoreCase)))
                {
                    e.DataSources.Add(new ReportDataSource("Data", CreateSalesRows()));
                }
            };
            report.SetParameters(new ReportParameter("ReportTitle", "2.1.0 Comparison Title"));
        }
        report.DataSources.Add(new ReportDataSource("Data", CreateSalesRows()));
        return report.Render(format);
    }

    private static string FixturePath(string name)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
        Assert.IsTrue(File.Exists(path), $"Fixture not found: {path}");
        return path;
    }

    private static List<SalesRow> CreateSalesRows()
    {
        return new List<SalesRow>
        {
            new() { Region = "North", Category = "Widgets", SubCategory = "A", Series = "2024", Value = 10, Target = 12, Notes = "alpha" },
            new() { Region = "North", Category = "Widgets", SubCategory = "B", Series = "2025", Value = 15, Target = 12, Notes = "beta" },
            new() { Region = "North", Category = "Gadgets", SubCategory = "A", Series = "2024", Value = 20, Target = 18, Notes = "gamma" },
            new() { Region = "South", Category = "Widgets", SubCategory = "B", Series = "2024", Value = 12, Target = 12, Notes = "delta" },
            new() { Region = "South", Category = "Gadgets", SubCategory = "A", Series = "2025", Value = 8, Target = 10, Notes = "epsilon" },
            new() { Region = "South", Category = "Gadgets", SubCategory = "B", Series = "2025", Value = 14, Target = 13, Notes = "zeta" },
        };
    }

    private static void AssertSheetCells(XlsxSheet sheet, params (string Cell, string Value)[] expected)
    {
        foreach ((string cell, string value) in expected)
        {
            Assert.IsTrue(sheet.Cells.TryGetValue(cell, out string actual), $"Sheet '{sheet.Name}' missing cell {cell}.");
            Assert.AreEqual(value, actual, $"Unexpected value in sheet '{sheet.Name}' cell {cell}.");
        }
    }

    private sealed class XlsxSheet
    {
        public string Name { get; init; }
        public Dictionary<string, string> Cells { get; } = new Dictionary<string, string>();
        public List<string> Merges { get; } = new List<string>();
    }

    private static List<XlsxSheet> ReadXlsx(byte[] bytes)
    {
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace relNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        using var stream = new MemoryStream(bytes);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var sharedStrings = new List<string>();
        ZipArchiveEntry sharedEntry = archive.GetEntry("xl/sharedStrings.xml");
        if (sharedEntry != null)
        {
            XDocument sharedDoc = LoadXml(sharedEntry);
            foreach (XElement si in sharedDoc.Root.Elements(ns + "si"))
            {
                sharedStrings.Add(string.Concat(si.Descendants(ns + "t").Select(t => t.Value)));
            }
        }
        XDocument workbook = LoadXml(archive.GetEntry("xl/workbook.xml"));
        XDocument relationships = LoadXml(archive.GetEntry("xl/_rels/workbook.xml.rels"));
        var targets = relationships.Root.Elements()
            .Where(e => e.Name.LocalName == "Relationship")
            .ToDictionary(e => (string)e.Attribute("Id"), e => (string)e.Attribute("Target"));
        var sheets = new List<XlsxSheet>();
        foreach (XElement sheetElement in workbook.Root.Element(ns + "sheets").Elements(ns + "sheet"))
        {
            string name = (string)sheetElement.Attribute("name");
            string relationshipId = (string)sheetElement.Attribute(XName.Get("id", relNs.NamespaceName));
            string target = targets[relationshipId];
            string entryName = target.StartsWith("/", StringComparison.Ordinal) ? target.TrimStart('/') : "xl/" + target.TrimStart('/');
            XDocument worksheet = LoadXml(archive.GetEntry(entryName));
            var sheet = new XlsxSheet { Name = name };
            XElement sheetData = worksheet.Root.Element(ns + "sheetData");
            foreach (XElement row in sheetData.Elements(ns + "row"))
            {
                foreach (XElement cell in row.Elements(ns + "c"))
                {
                    string cellRef = (string)cell.Attribute("r");
                    string type = (string)cell.Attribute("t");
                    string value;
                    if (type == "s")
                    {
                        XElement v = cell.Element(ns + "v");
                        value = v != null ? sharedStrings[int.Parse(v.Value, System.Globalization.CultureInfo.InvariantCulture)] : string.Empty;
                    }
                    else if (type == "inlineStr")
                    {
                        value = string.Concat(cell.Descendants(ns + "t").Select(t => t.Value));
                    }
                    else
                    {
                        value = cell.Element(ns + "v")?.Value ?? string.Empty;
                    }
                    sheet.Cells[cellRef] = value;
                }
            }
            XElement merges = worksheet.Root.Element(ns + "mergeCells");
            if (merges != null)
            {
                foreach (XElement merge in merges.Elements(ns + "mergeCell"))
                {
                    sheet.Merges.Add((string)merge.Attribute("ref"));
                }
            }
            sheets.Add(sheet);
        }
        return sheets;
    }

    private static XDocument LoadXml(ZipArchiveEntry entry)
    {
        Assert.IsNotNull(entry, "Expected XLSX entry is missing.");
        using Stream stream = entry.Open();
        return XDocument.Load(stream);
    }
}

internal sealed class SalesRow
{
    public string Region { get; set; }
    public string Category { get; set; }
    public string SubCategory { get; set; }
    public string Series { get; set; }
    public double Value { get; set; }
    public double Value2 { get; set; }
    public double Target { get; set; }
    public int Id { get; set; }
    public string Location { get; set; }
    public string Notes { get; set; }
}
