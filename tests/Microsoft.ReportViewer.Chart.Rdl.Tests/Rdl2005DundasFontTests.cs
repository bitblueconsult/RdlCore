using System;
using System.IO;
using Microsoft.Reporting.NETCore;
using Microsoft.ReportingServices.RdlObjectModel2005.Upgrade;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace Microsoft.ReportViewer.Chart.Rdl.Tests
{
    [TestClass]
    public class Rdl2005DundasFontTests
    {
        [TestMethod]
        public void ParseFont_ReadsFamilySizeAndStyles()
        {
            DundasFontDescriptor descriptor = DundasFontDescriptor.Parse("Microsoft Sans Serif, 8pt");

            Assert.AreEqual("Microsoft Sans Serif", descriptor.FamilyName);
            Assert.AreEqual(8f, descriptor.SizeInPoints);
            Assert.IsFalse(descriptor.Bold);
            Assert.IsFalse(descriptor.Italic);
            Assert.IsFalse(descriptor.Underline);
            Assert.IsFalse(descriptor.Strikeout);
        }

        [TestMethod]
        public void ParseFont_ReadsMultipleStylesAndUnits()
        {
            DundasFontDescriptor descriptor = DundasFontDescriptor.Parse("Arial, 12px, style=Bold, Italic, Underline, Strikeout");

            Assert.AreEqual("Arial", descriptor.FamilyName);
            Assert.AreEqual(9f, descriptor.SizeInPoints);
            Assert.IsTrue(descriptor.Bold);
            Assert.IsTrue(descriptor.Italic);
            Assert.IsTrue(descriptor.Underline);
            Assert.IsTrue(descriptor.Strikeout);
        }

        [TestMethod]
        public void ParseFont_IgnoresGdiFlagsAndClampsSize()
        {
            DundasFontDescriptor withGdi = DundasFontDescriptor.Parse("DejaVu Sans, 11pt, style=Bold, GdiCharSet=204, GdiVerticalFont");
            Assert.AreEqual("DejaVu Sans", withGdi.FamilyName);
            Assert.AreEqual(11f, withGdi.SizeInPoints);
            Assert.IsTrue(withGdi.Bold);

            DundasFontDescriptor tooSmall = DundasFontDescriptor.Parse("Arial, 0.25pt");
            Assert.AreEqual(1f, tooSmall.SizeInPoints);

            DundasFontDescriptor tooLarge = DundasFontDescriptor.Parse("Arial, 400pt");
            Assert.AreEqual(200f, tooLarge.SizeInPoints);
        }

        [TestMethod]
        public void ParseFont_InvalidStringThrows()
        {
            Assert.Throws<FormatException>(() => DundasFontDescriptor.Parse(""));
            Assert.Throws<FormatException>(() => DundasFontDescriptor.Parse("Arial"));
            Assert.Throws<FormatException>(() => DundasFontDescriptor.Parse("Arial, 12pt, style=Unknown"));
        }

        [TestMethod]
        public void Rdl2005Report_WithDundasChartFontCustomProperties_RendersWithoutGdiPlus()
        {
            using var report = new LocalReport();
            using (var stream = new FileStream(Path.Combine(AppContext.BaseDirectory, "Reports", "rdl2005-dundas-font.rdlc"), FileMode.Open))
            {
                report.LoadReportDefinition(stream);
            }
            report.DataSources.Add(new ReportDataSource("Data", new[]
            {
                new DundasDataRow { Category = "A", Value = 10 },
                new DundasDataRow { Category = "B", Value = 20 },
            }));

            byte[] png = report.Render("IMAGE", "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>");

            Assert.IsTrue(png.Length > 100, "2005 Dundas CRI chart should render a non-empty PNG.");
            using SKBitmap bitmap = SKBitmap.Decode(png);
            Assert.IsNotNull(bitmap, "2005 Dundas CRI chart output should decode as PNG.");
            Assert.IsTrue(bitmap.Width > 100 && bitmap.Height > 100, $"Unexpected chart dimensions {bitmap.Width}x{bitmap.Height}.");
        }
    }

    public sealed class DundasDataRow
    {
        public string Category { get; set; }

        public double Value { get; set; }
    }
}
