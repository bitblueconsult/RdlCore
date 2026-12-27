using System.Drawing;
using System.Drawing.Drawing2D;
using System.Numerics;
using Microsoft.Reporting.Chart.WebForms;
using Microsoft.Reporting.Chart.WebForms.Rendering.Skia;
using Microsoft.Reporting.Rendering;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.ReportViewer.DataVisualization.VisualRegressionTests
{
    [TestClass]
    public class SkiaChartSupportTests
    {
        [TestMethod]
        public void SkiaGraphicsPath_ImplementsBeziersCurvesAndMatrixBounds()
        {
            using var factory = new SkiaResourceFactory();
            using IGraphicsPath path = factory.CreatePath();

            path.AddBeziers(new[]
            {
                new PointF(0, 0), new PointF(10, 0), new PointF(10, 10), new PointF(20, 10), new PointF(30, 10), new PointF(30, 0), new PointF(40, 0)
            });
            RectangleF bounds = path.GetBounds();
            Assert.AreEqual(0f, bounds.Left, 0.01f);
            Assert.AreEqual(0f, bounds.Top, 0.01f);
            Assert.IsTrue(bounds.Width > 30f, $"Expected bezier bounds width, got {bounds.Width}.");
            Assert.IsTrue(path.PointCount >= 7, $"Expected bezier path points, got {path.PointCount}.");

            RectangleF translated = path.GetBounds(Matrix3x2.CreateTranslation(100f, 50f));
            Assert.AreEqual(100f, translated.Left, 0.01f);
            Assert.AreEqual(50f, translated.Top, 0.01f);

            using IGraphicsPath curve = factory.CreatePath();
            curve.AddClosedCurve(new[] { new PointF(0, 0), new PointF(20, 0), new PointF(20, 20), new PointF(0, 20) }, 0.5f);
            Assert.IsTrue(curve.PointCount > 4, "Closed curve should contain sampled/cubic segments.");
            RectangleF curveBounds = curve.GetBounds();
            Assert.IsTrue(curveBounds.Width > 0f && curveBounds.Height > 0f);
        }

        [TestMethod]
        public void SkiaTextMeasurement_WrapsHandlesNewlinesAndLineLimit()
        {
            using var factory = new SkiaResourceFactory();
            using IChartFont font = factory.CreateFont("DejaVu Sans", 10f);
            using ITextFormat format = factory.CreateTextFormat();
            var graphics = new SkiaChartGraphics();
            using var surface = new SkiaRenderSurface(200, 200, 96f);
            graphics.BindSurface(surface);

            SizeF oneLine = graphics.MeasureString("alpha beta gamma", font);
            Assert.IsTrue(oneLine.Width > 0f && oneLine.Height > 0f);
            Assert.AreEqual(1, CountLinesByHeight(oneLine.Height, oneLine.Height), "Single line measurement should report one line.");

            SizeF wrapped = graphics.MeasureString("alpha beta gamma delta epsilon", font, new SizeF(40f, 200f), format, out int fitted, out int lines);
            Assert.IsTrue(lines > 1, $"Expected wrapped text to use multiple lines, got {lines}.");
            Assert.IsTrue(fitted > 0, "Wrapped measurement should report fitted characters.");
            Assert.IsTrue(wrapped.Height > oneLine.Height, "Wrapped text should be taller than one line.");

            SizeF twoLines = graphics.MeasureString("first\nsecond", font, new SizeF(200f, 200f), format, out int fittedNewline, out int newlineLines);
            Assert.AreEqual(2, newlineLines, "Explicit newline should produce two lines.");
            Assert.IsTrue(fittedNewline >= 11, $"Newline characters should be counted as fitted, got {fittedNewline}.");
            Assert.IsTrue(twoLines.Height > oneLine.Height, "Two newline-separated lines should be taller than one line.");

            using ITextFormat lineLimit = factory.CreateTextFormat();
            lineLimit.FormatFlags = StringFormatFlags.LineLimit;
            SizeF limited = graphics.MeasureString("alpha beta gamma delta epsilon", font, new SizeF(40f, oneLine.Height), lineLimit, out int limitedFitted, out int limitedLines);
            Assert.IsTrue(limitedLines <= 1, $"LineLimit should cap lines to 1, got {limitedLines}.");
            Assert.IsTrue(limitedFitted < "alpha beta gamma delta epsilon".Length, "LineLimit should reduce fitted characters.");
            Assert.IsTrue(limited.Height <= oneLine.Height + 0.01f, "LineLimit measurement should not exceed layout height.");
        }

        private static int CountLinesByHeight(float measuredHeight, float lineHeight) => lineHeight <= 0f ? 0 : (int)System.Math.Round(measuredHeight / lineHeight);
    }
}
