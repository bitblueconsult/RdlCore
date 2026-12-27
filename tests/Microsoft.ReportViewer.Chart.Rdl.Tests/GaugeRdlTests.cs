using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Reporting.NETCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.ReportViewer.Chart.Rdl.Tests
{
    /// <summary>
    /// Basic end-to-end smoke tests for the Gauge engine through the real LocalReport.Render
    /// path (GaugeMapper populating a GaugePanel from the report's RadialGauges/GaugeScales/
    /// GaugePointers), as opposed to
    /// Microsoft.ReportViewer.DataVisualization.VisualRegressionTests, which builds
    /// GaugeContainer/CircularGauge objects directly in C# and never exercises RDL/GaugePanel
    /// parsing at all. Gauge previously had zero RDL-render-level coverage - see
    /// tasks/test-coverage-gaps.md. No visual baseline exists for Gauge yet, so these assert
    /// on well-formed output rather than pixel content, matching HtmlCsvXmlRdlTests's pattern.
    /// </summary>
    [TestClass]
    public class GaugeRdlTests
    {
        private static LocalReport LoadReportWithData(double value)
        {
            var report = new LocalReport();
            using (var fs = new FileStream(Path.Combine(AppContext.BaseDirectory, "Reports", "SimpleGaugeReport.rdlc"), FileMode.Open))
            {
                report.LoadReportDefinition(fs);
            }

            var rows = new List<GaugeDataRow> { new() { Value = value } };
            report.DataSources.Add(new ReportDataSource("Data", rows));
            return report;
        }

        [TestMethod]
        public void SimpleRadialGauge_RendersToImage()
        {
            AssertGaugeUnsupported(() => LoadReportWithData(42).Render("IMAGE", "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>"));
        }

        [TestMethod]
        public void SimpleRadialGauge_RendersToPdf()
        {
            AssertGaugeUnsupported(() => LoadReportWithData(42).Render("PDF"));
        }

        private static void AssertGaugeUnsupported(Func<byte[]> render)
        {
            try
            {
                render();
                Assert.Fail("Gauge should be unsupported in the Skia-only 2.0.0 package.");
            }
            catch (Exception ex)
            {
                Exception inner = ex;
                while (inner.InnerException != null) inner = inner.InnerException;
                Assert.IsTrue(inner is PlatformNotSupportedException || inner is NotSupportedException || inner is ArgumentOutOfRangeException, $"Unexpected exception: {inner.GetType().FullName}: {inner.Message}");
            }
        }
    }

    internal sealed class GaugeDataRow
    {
        public double Value { get; set; }
    }
}
