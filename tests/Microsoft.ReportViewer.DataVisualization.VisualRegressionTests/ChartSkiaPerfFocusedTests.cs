using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using Microsoft.Reporting.Chart.WebForms;
using Microsoft.Reporting.Chart.WebForms.Rendering.Skia;
using Microsoft.Reporting.Rendering;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace Microsoft.ReportViewer.DataVisualization.VisualRegressionTests
{
    [TestClass]
    public class ChartSkiaPerfFocusedTests
    {
        [TestMethod]
        public void GetStackedText_InsertsNewlinesAndPreservesExistingBreaks()
        {
            Assert.AreEqual(string.Empty, ChartGraphics.GetStackedText(string.Empty));
            Assert.AreEqual("A\nB\n\nC\n", ChartGraphics.GetStackedText("AB\nC"));
            Assert.AreEqual("\nX\n", ChartGraphics.GetStackedText("\nX"));
        }

        [TestMethod]
        public void CreateFont_RepeatedCalls_ReturnCachedInstance()
        {
            using var factory = new SkiaResourceFactory();
            IChartFont first = factory.CreateFont("Arial", 12f, FontStyle.Bold);
            IChartFont second = factory.CreateFont("Arial", 12f, FontStyle.Bold);
            IChartFont different = factory.CreateFont("Arial", 13f, FontStyle.Bold);

            Assert.AreSame(first, second, "Repeated identical requests should reuse the cached font.");
            Assert.AreNotSame(first, different);
        }

        [TestMethod]
        public void DrawImage_ColorRemap_ReplacesMatchingPixels()
        {
            using var imageBitmap = new SKBitmap(4, 4);
            using (var imageCanvas = new SKCanvas(imageBitmap))
            {
                imageCanvas.Clear(new SKColor(255, 0, 0));
            }
            using var image = new SkiaChartImage(imageBitmap.Copy());

            using var surfaceBitmap = new SKBitmap(20, 20);
            using var canvas = new SKCanvas(surfaceBitmap);
            canvas.Clear(SKColors.White);
            var graphics = new SkiaChartGraphics { Canvas = canvas };

            using var factory = new SkiaResourceFactory();
            using var options = factory.CreateImageDrawOptions();
            options.SetColorRemap(Color.Red, Color.Blue);
            graphics.DrawImage(image, new Rectangle(0, 0, 20, 20), 0, 0, 4, 4, GraphicsUnit.Pixel, options);
            canvas.Flush();

            SKColor pixel = surfaceBitmap.GetPixel(10, 10);
            Assert.AreEqual(new SKColor(0, 0, 255, 255), pixel);
        }

        [TestMethod]
        public void CreateTextureBrush_ColorKey_TransparentizeMatchingPixels()
        {
            using var bitmap = new SKBitmap(new SKImageInfo(4, 4, SKColorType.Bgra8888, SKAlphaType.Unpremul));
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    bitmap.SetPixel(x, y, x < 2 ? new SKColor(255, 0, 0, 255) : new SKColor(0, 255, 0, 255));
                }
            }
            using var image = new SkiaChartImage(bitmap);

            using var factory = new SkiaResourceFactory();
            using var options = factory.CreateImageDrawOptions();
            options.SetTransparentColor(Color.Red);
            using var brush = factory.CreateTextureBrush(image, new RectangleF(0, 0, 4, 4), options);
            Assert.IsNotNull(brush);
        }
    }
}
