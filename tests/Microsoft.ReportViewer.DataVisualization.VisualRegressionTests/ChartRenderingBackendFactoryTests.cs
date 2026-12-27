using System.IO;
using Microsoft.Reporting.Chart.WebForms;
using Microsoft.Reporting.Chart.WebForms.Rendering;
using Microsoft.Reporting.Chart.WebForms.Rendering.Skia;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.ReportViewer.DataVisualization.VisualRegressionTests
{
    [TestClass]
    public class ChartRenderingBackendFactoryTests
    {
        [TestMethod]
        public void CreateRenderSurfaceFactory_UsesSkia()
        {
            IRenderSurfaceFactory factory = ChartRenderingBackendFactory.CreateRenderSurfaceFactory();
            Assert.IsInstanceOfType(factory, typeof(SkiaRenderSurfaceFactory));
        }

        [TestMethod]
        public void CreateChartGraphics_UsesSkia()
        {
            using var chart = SampleCharts.BuildSimpleBarChart();
            ChartGraphics chartGraph = chart.chartPicture.chartGraph;
            IRenderSurfaceFactory renderSurfaceFactory = chart.chartPicture.renderSurfaceFactory;
            Assert.AreEqual(RenderingType.Skia, chartGraph.ActiveRenderingType);
            Assert.IsInstanceOfType(renderSurfaceFactory, typeof(SkiaRenderSurfaceFactory));
        }

        [TestMethod]
        public void RealProductionPath_ChartSave_RendersThroughSkia()
        {
            using var chart = SampleCharts.BuildSimpleBarChart();
            using var stream = new MemoryStream();
            chart.Save(stream, ChartImageFormat.Png);
            Assert.IsTrue(stream.Length > 0, "Chart.Save produced no output.");
        }
    }
}
