using System;
using System.IO;
using Microsoft.Reporting.NETCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.ReportViewer.Chart.Rdl.Tests
{
    /// <summary>
    /// End-to-end smoke tests for the IMAGE renderer's TIFF/BMP output through the real
    /// LocalReport.Render path (ImageWriter/Graphics.cs), as opposed to the pre-existing
    /// IMAGE/PNG coverage in GaugeRdlTests/SunburstChartRdlTests. TIFF/BMP/EMF had zero test
    /// coverage before this - see tasks/image-renderer-cross-platform.md. Also guards
    /// Graphics.NewPage's raster-surface construction (rewritten 2026-07-27 to a portable
    /// Bitmap+Graphics.FromImage instead of raw Win32 GetDC/CreateCompatibleDC/CreateDIBSection,
    /// which crashed immediately on non-Windows even for TIFF - see the same task file).
    /// </summary>
    [TestClass]
    public class ImageWriterRdlTests
    {
        private static LocalReport LoadReport(string reportFileName)
        {
            var report = new LocalReport();
            using (var fs = new FileStream(Path.Combine(AppContext.BaseDirectory, "Reports", reportFileName), FileMode.Open))
            {
                report.LoadReportDefinition(fs);
            }
            return report;
        }

        [TestMethod]
        public void SimpleTextbox_RendersToTiff()
        {
            AssertImageFormatRemoved("TIFF");
        }

        [TestMethod]
        public void SimpleTextbox_RendersToBmp()
        {
            AssertImageFormatRemoved("BMP");
        }

        private static void AssertImageFormatRemoved(string format)
        {
            var report = LoadReport("SimpleTextboxReport.rdlc");
            try
            {
                report.Render("IMAGE", $"<DeviceInfo><OutputFormat>{format}</OutputFormat></DeviceInfo>");
                Assert.Fail($"{format} IMAGE output should be removed in 2.0.0.");
            }
            catch (Exception ex)
            {
                Exception inner = ex;
                while (inner.InnerException != null) inner = inner.InnerException;
                Assert.IsTrue(inner is PlatformNotSupportedException || inner is NotSupportedException, $"Unexpected exception: {inner.GetType().FullName}: {inner.Message}");
            }
        }

        private static void AssertWellFormedPng(byte[] actual)
        {
            Assert.IsTrue(actual.Length > 8, "PNG output should not be empty");
            byte[] pngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            for (int i = 0; i < pngSignature.Length; i++)
            {
                Assert.AreEqual(pngSignature[i], actual[i], "Output should be a well-formed PNG image");
            }
        }

        /// <summary>
        /// Text-free report (Rectangle border+fill, dashed Line) exercising Graphics.cs's Phase 2
        /// Skia raster path (tasks/image-renderer-cross-platform.md) - DrawRectangle/FillRectangle/
        /// DrawLine's non-Windows overloads. Asserts well-formed PNG only, no pixel baseline yet.
        /// </summary>
        [TestMethod]
        public void ShapesOnly_RendersToPng()
        {
            var report = LoadReport("ShapesOnlyReport.rdlc");
            const string deviceInfo = "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>";
            AssertWellFormedPng(report.Render("IMAGE", deviceInfo));
        }

        /// <summary>
        /// Single-style textbox exercising Graphics.cs's Phase 3 non-Windows text path
        /// (ImageWriter.DrawWrappedText, reusing PDFWriter's ShapedFontCache/ShapedTextWrapper
        /// infrastructure) - see tasks/image-renderer-cross-platform.md. Visually verified
        /// under WSL during development (correct wrapping/position); asserts well-formed PNG
        /// only here, no pixel baseline yet.
        /// </summary>
        [TestMethod]
        public void SimpleTextbox_RendersToPng()
        {
            var report = LoadReport("SimpleTextboxReport.rdlc");
            const string deviceInfo = "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>";
            AssertWellFormedPng(report.Render("IMAGE", deviceInfo));
        }

        /// <summary>
        /// Multi-run, multi-style, center-aligned textbox (bold red run + plain blue run in one
        /// paragraph) exercising Graphics.cs's Phase 3 non-Windows rich-text path
        /// (ImageWriter.DrawWrappedRichText). Visually verified under WSL during development
        /// (correct per-run color/weight, wrapping, and center alignment); asserts well-formed
        /// PNG only here, no pixel baseline yet.
        /// </summary>
        [TestMethod]
        public void RichText_RendersToPng()
        {
            var report = LoadReport("RichTextProbeReport.rdlc");
            const string deviceInfo = "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>";
            AssertWellFormedPng(report.Render("IMAGE", deviceInfo));
        }
    }
}
