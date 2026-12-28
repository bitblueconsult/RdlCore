using System.Drawing;
using Microsoft.ReportingServices.Rendering.RichText;
using Microsoft.ReportingServices.Rendering.RPLProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.ReportViewer.Chart.Rdl.Tests
{
    [TestClass]
    public class RichTextRplFocusedTests
    {
        [TestMethod]
        public void GlyphData_ScaledAdvancesAndOffsets_AreCachedBetweenReads()
        {
            var shape = new GlyphShapeData(1, 1) { GlyphCount = 1 };
            var glyphData = new GlyphData(shape);
            glyphData.RawAdvances[0] = 100;
            glyphData.RawGOffsets[0] = new GOFFSET { du = 40, dv = -20 };
            glyphData.ScaleFactor = 2f;

            int[] advances1 = glyphData.Advances;
            int[] advances2 = glyphData.Advances;
            GOFFSET[] offsets1 = glyphData.GOffsets;
            GOFFSET[] offsets2 = glyphData.GOffsets;

            Assert.AreSame(advances1, advances2, "Scaled advances should be cached, not reallocated per access");
            Assert.AreSame(offsets1, offsets2, "Scaled offsets should be cached, not reallocated per access");
            Assert.AreEqual(50, advances1[0]);
            Assert.AreEqual(20, offsets1[0].du);
            Assert.AreEqual(-9, offsets1[0].dv);

            glyphData.ScaleFactor = 4f;
            int[] rescaled = glyphData.Advances;
            Assert.AreNotSame(advances1, rescaled, "Changing ScaleFactor should invalidate the cached scaled arrays");
            Assert.AreEqual(25, rescaled[0]);
        }

        [TestMethod]
        public void RPLReportColor_ParsesHexAndNamedColors()
        {
            Assert.AreEqual(Color.FromArgb(255, 0, 128), new RPLReportColor("#ff0080").ToColor());
            Assert.AreEqual(Color.FromArgb(18, 52, 86), new RPLReportColor("#123456").ToColor());
            Assert.AreEqual(Color.Red, new RPLReportColor("Red").ToColor());
            Assert.AreEqual(Color.Empty, new RPLReportColor(string.Empty).ToColor());
        }

        [TestMethod]
        public void RPLReportSize_ParsesUnitsWithoutExtraAllocations()
        {
            Assert.AreEqual(4.2333333d, new RPLReportSize("12pt").ToMillimeters(), 0.0001);
            Assert.AreEqual(25.4d, new RPLReportSize("1in").ToMillimeters(), 0.0001);
            Assert.AreEqual(25.4d, new RPLReportSize("2.54cm").ToMillimeters(), 0.0001);
            Assert.AreEqual(10d, new RPLReportSize("10mm").ToMillimeters(), 0.0001);
        }
    }
}
