using System.Drawing;
using System.IO;
using Microsoft.Reporting.Map.WebForms;
using Microsoft.Reporting.Map.WebForms.Rendering;
using Microsoft.Reporting.Map.WebForms.Rendering.Skia;
using Microsoft.Reporting.Rendering;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace Microsoft.ReportViewer.DataVisualization.VisualRegressionTests
{
    /// <summary>
    /// Milestone C/D coverage for the Map render-surface abstraction and Skia backend. Deliberately
    /// constructs the Skia surface/engine directly so this test exercises the Skia rendering path on
    /// Windows too, not just on non-Windows where the platform factory selects it.
    /// </summary>
    [TestClass]
    public class MapSkiaRenderingTests
    {
        [TestMethod]
        public void SkiaMapRenderSurface_DrawsInterfaceResourcesAndEncodesPng()
        {
            using var surface = new SkiaMapRenderSurface(120, 80, 96f, 96f);
            IMapDrawingResourceFactory factory = surface.CreateResourceFactory();
            var graphics = new MapGraphics(null, factory);
            try
            {
                surface.Bind(graphics);
                Assert.AreEqual(RenderingType.Skia, graphics.ActiveRenderingType);

                using (ISolidBrush fill = factory.CreateSolidBrush(Color.FromArgb(255, 0, 128, 0)))
                {
                    graphics.FillRectangle(fill, new RectangleF(10f, 10f, 50f, 40f));
                }
                using (IPen pen = factory.CreatePen(Color.FromArgb(255, 255, 0, 0), 2f))
                {
                    graphics.DrawLine(pen, 0f, 0f, 120f, 80f);
                }
                using (IChartFont font = factory.CreateFont("sans-serif", 10f))
                using (ITextFormat format = factory.CreateTextFormat())
                using (ISolidBrush textBrush = factory.CreateSolidBrush(Color.Black))
                {
                    graphics.DrawString("Map", font, textBrush, new RectangleF(70f, 50f, 40f, 20f), format);
                }

                using var stream = new MemoryStream();
                surface.Encode(stream, MapImageFormat.Png);
                byte[] png = stream.ToArray();

                Assert.IsTrue(png.Length > 8, "Encoded PNG should not be empty.");
                byte[] pngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
                for (int i = 0; i < pngSignature.Length; i++)
                {
                    Assert.AreEqual(pngSignature[i], png[i], "Output should be a well-formed PNG image.");
                }

                using SKBitmap bitmap = SKBitmap.Decode(png);
                Assert.IsNotNull(bitmap, "PNG output should decode.");
                SKColor insideFill = bitmap.GetPixel(30, 30);
                Assert.AreEqual(0, insideFill.Red, "Fill red channel");
                Assert.AreEqual(128, insideFill.Green, "Fill green channel");
                Assert.AreEqual(0, insideFill.Blue, "Fill blue channel");
                int redLinePixels = 0;
                for (int x = 0; x < bitmap.Width; x++)
                {
                    SKColor pixel = bitmap.GetPixel(x, (int)(x * 80f / 120f));
                    if (pixel.Red > 180 && pixel.Green < 80 && pixel.Blue < 80)
                    {
                        redLinePixels++;
                    }
                }
                Assert.IsTrue(redLinePixels > 20, $"Expected red diagonal stroke, got {redLinePixels} red pixels.");
            }
            finally
            {
                graphics.Close();
            }
        }
    }
}
