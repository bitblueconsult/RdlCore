using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Reporting.NETCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace Microsoft.ReportViewer.Chart.Rdl.Tests
{
    /// <summary>
    /// End-to-end smoke and content tests for the Map engine through the real LocalReport.Render path.
    /// The Map engine renders through the GDI+ backend on Windows and the Skia backend on Linux/macOS
    /// (see docs/platform-support.md), so these assertions must hold on both platforms without GDI+.
    /// </summary>
    [TestClass]
    public class MapRdlTests
    {
        [TestMethod]
        public void SimpleMap_RendersToImage()
        {
            var report = new LocalReport();
            using (var fs = new FileStream(Path.Combine(AppContext.BaseDirectory, "Reports", "SimpleMapReport.rdlc"), FileMode.Open))
            {
                report.LoadReportDefinition(fs);
            }

            const string deviceInfo = "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>";
            var actual = report.Render("IMAGE", deviceInfo);

            Assert.IsTrue(actual.Length > 8, "IMAGE output should not be empty");
            byte[] pngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            for (int i = 0; i < pngSignature.Length; i++)
            {
                Assert.AreEqual(pngSignature[i], actual[i], "Output should be a well-formed PNG image");
            }
        }

        /// <summary>
        /// Exercises the static-MapPoints-plus-MapColorRangeRule path fixed in
        /// EmbeddedSpatialDataMapper.AddSpatialElement (see tasks/map-spatial-data-population-gap.md).
        /// Asserts real rendered content (green-to-red color-scale swatches and non-blank pixels), not
        /// just a valid PNG signature - a blank/error image on either backend must fail this test.
        /// </summary>
        [TestMethod]
        public void MapWithStaticPointsAndColorScale_RendersToImage()
        {
            var report = new LocalReport();
            using (var fs = new FileStream(Path.Combine(AppContext.BaseDirectory, "Reports", "MapColorScaleReport.rdlc"), FileMode.Open))
            {
                report.LoadReportDefinition(fs);
            }

            const string deviceInfo = "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>";
            var actual = report.Render("IMAGE", deviceInfo);

            Assert.IsTrue(actual.Length > 8, "IMAGE output should not be empty");
            byte[] pngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            for (int i = 0; i < pngSignature.Length; i++)
            {
                Assert.AreEqual(pngSignature[i], actual[i], "Output should be a well-formed PNG image");
            }

            using (SKBitmap bitmap = SKBitmap.Decode(actual))
            {
                Assert.IsNotNull(bitmap, "PNG output should decode.");
                int nonWhite = 0;
                int green = 0;
                int red = 0;
                for (int y = 0; y < bitmap.Height; y++)
                {
                    for (int x = 0; x < bitmap.Width; x++)
                    {
                        SKColor pixel = bitmap.GetPixel(x, y);
                        if (pixel.Red < 245 || pixel.Green < 245 || pixel.Blue < 245)
                        {
                            nonWhite++;
                        }
                        if (pixel.Green > 100 && pixel.Red < 80 && pixel.Blue < 80)
                        {
                            green++;
                        }
                        if (pixel.Red > 200 && pixel.Green < 60 && pixel.Blue < 60)
                        {
                            red++;
                        }
                    }
                }
                Assert.IsTrue(nonWhite > 1000, $"Expected rendered map content, got only {nonWhite} non-white pixels.");
                Assert.IsTrue(green > 100, $"Expected green portion of the color scale, got {green} green pixels.");
                Assert.IsTrue(red > 100, $"Expected red portion of the color scale, got {red} red pixels.");
            }

            var resultsDir = Path.Combine(AppContext.BaseDirectory, "Results");
            Directory.CreateDirectory(resultsDir);
            File.WriteAllBytes(Path.Combine(resultsDir, "MapColorScaleReport.png"), actual);
        }

        [TestMethod]
        public void MapWithDatasetBoundPointsAndColorScale_RendersToImage()
        {
            var report = new LocalReport();
            using (var fs = new FileStream(Path.Combine(AppContext.BaseDirectory, "Reports", "MapDatasetReport.rdlc"), FileMode.Open))
            {
                report.LoadReportDefinition(fs);
            }
            var rows = new List<MapDataRow>
            {
                new() { Id = 1, Location = "POINT (0 0)", Value = 10 },
                new() { Id = 2, Location = "POINT (1 1)", Value = 50 },
                new() { Id = 3, Location = "POINT (2 2)", Value = 90 },
            };
            report.DataSources.Add(new ReportDataSource("Data", rows));

            const string deviceInfo = "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>";
            var actual = report.Render("IMAGE", deviceInfo);

            Assert.IsTrue(actual.Length > 8, "IMAGE output should not be empty");
            byte[] pngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            for (int i = 0; i < pngSignature.Length; i++)
            {
                Assert.AreEqual(pngSignature[i], actual[i], "Output should be a well-formed PNG image");
            }
            using (SKBitmap bitmap = SKBitmap.Decode(actual))
            {
                Assert.IsNotNull(bitmap, "PNG output should decode.");
                int nonWhite = 0;
                int green = 0;
                int red = 0;
                for (int y = 0; y < bitmap.Height; y++)
                {
                    for (int x = 0; x < bitmap.Width; x++)
                    {
                        SKColor pixel = bitmap.GetPixel(x, y);
                        if (pixel.Red < 245 || pixel.Green < 245 || pixel.Blue < 245)
                        {
                            nonWhite++;
                        }
                        if (pixel.Green > 100 && pixel.Red < 80 && pixel.Blue < 80)
                        {
                            green++;
                        }
                        if (pixel.Red > 200 && pixel.Green < 60 && pixel.Blue < 60)
                        {
                            red++;
                        }
                    }
                }
                Assert.IsTrue(nonWhite > 1000, $"Expected rendered dataset map content, got only {nonWhite} non-white pixels.");
                Assert.IsTrue(green > 100, $"Expected green portion of the dataset color scale, got {green} green pixels.");
                Assert.IsTrue(red > 100, $"Expected red portion of the dataset color scale, got {red} red pixels.");
            }
        }

        [TestMethod]
        public void MapWithEmbeddedPolygonLineAndPointGeometry_RendersToImage()
        {
            var report = new LocalReport();
            using (var fs = new FileStream(Path.Combine(AppContext.BaseDirectory, "Reports", "MapGeometryReport.rdlc"), FileMode.Open))
            {
                report.LoadReportDefinition(fs);
            }

            const string deviceInfo = "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>";
            var actual = report.Render("IMAGE", deviceInfo);

            Assert.IsTrue(actual.Length > 8, "IMAGE output should not be empty");
            byte[] pngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            for (int i = 0; i < pngSignature.Length; i++)
            {
                Assert.AreEqual(pngSignature[i], actual[i], "Output should be a well-formed PNG image");
            }
            using (SKBitmap bitmap = SKBitmap.Decode(actual))
            {
                Assert.IsNotNull(bitmap, "PNG output should decode.");
                int green = 0;
                int blue = 0;
                int red = 0;
                for (int y = 0; y < bitmap.Height; y++)
                {
                    for (int x = 0; x < bitmap.Width; x++)
                    {
                        SKColor pixel = bitmap.GetPixel(x, y);
                        if (pixel.Green > 100 && pixel.Red < 80 && pixel.Blue < 80)
                        {
                            green++;
                        }
                        if (pixel.Blue > 180 && pixel.Red < 80 && pixel.Green < 80)
                        {
                            blue++;
                        }
                        if (pixel.Red > 200 && pixel.Green < 60 && pixel.Blue < 60)
                        {
                            red++;
                        }
                    }
                }
                var resultsDir = Path.Combine(AppContext.BaseDirectory, "Results");
                Directory.CreateDirectory(resultsDir);
                File.WriteAllBytes(Path.Combine(resultsDir, "MapGeometryReport.png"), actual);
                Assert.IsTrue(green > 500, $"Expected embedded polygon fill, got {green} green pixels.");
                Assert.IsTrue(blue > 100, $"Expected embedded line stroke, got {blue} blue pixels.");
                Assert.IsTrue(red > 20, $"Expected embedded point markers, got {red} red pixels.");
            }
        }

        [TestMethod]
        public void MapWithSunkenBorderSkin_RendersToImage()
        {
            var report = new LocalReport();
            using (var fs = new FileStream(Path.Combine(AppContext.BaseDirectory, "Reports", "MapBorderSkinReport.rdlc"), FileMode.Open))
            {
                report.LoadReportDefinition(fs);
            }

            const string deviceInfo = "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>";
            var actual = report.Render("IMAGE", deviceInfo);

            Assert.IsTrue(actual.Length > 8, "IMAGE output should not be empty");
            byte[] pngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            for (int i = 0; i < pngSignature.Length; i++)
            {
                Assert.AreEqual(pngSignature[i], actual[i], "Output should be a well-formed PNG image");
            }
            using (SKBitmap bitmap = SKBitmap.Decode(actual))
            {
                Assert.IsNotNull(bitmap, "PNG output should decode.");
                int nonWhite = 0;
                for (int y = 0; y < bitmap.Height; y++)
                {
                    for (int x = 0; x < bitmap.Width; x++)
                    {
                        SKColor pixel = bitmap.GetPixel(x, y);
                        if (pixel.Red < 245 || pixel.Green < 245 || pixel.Blue < 245)
                        {
                            nonWhite++;
                        }
                    }
                }
                Assert.IsTrue(nonWhite > 1000, $"Expected rendered border-skin map content, got only {nonWhite} non-white pixels.");
            }
        }

        [TestMethod]
        public void TradeInAfrica_GeographicMapWithBasemapPointsAndLegend_RendersRecognizableOutput()
        {
            var report = new LocalReport();
            using (var fs = new FileStream(Path.Combine(AppContext.BaseDirectory, "Reports", "map-trade-africa.rdlc"), FileMode.Open))
            {
                report.LoadReportDefinition(fs);
            }
            var rows = new List<MapDataRow>
            {
                new() { Id = 1, City = "Casablanca", Location = "POINT (-7.5898 33.5731)", Value = 72 },
                new() { Id = 2, City = "Cairo", Location = "POINT (31.2357 30.0444)", Value = 85 },
                new() { Id = 3, City = "Dakar", Location = "POINT (-17.4467 14.6928)", Value = 48 },
                new() { Id = 4, City = "Lagos", Location = "POINT (3.3792 6.5244)", Value = 95 },
                new() { Id = 5, City = "Addis Ababa", Location = "POINT (38.7578 9.0084)", Value = 54 },
                new() { Id = 6, City = "Nairobi", Location = "POINT (36.8219 -1.2921)", Value = 77 },
                new() { Id = 7, City = "Kinshasa", Location = "POINT (15.2663 -4.4419)", Value = 39 },
                new() { Id = 8, City = "Johannesburg", Location = "POINT (28.0473 -26.2041)", Value = 88 },
                new() { Id = 9, City = "Cape Town", Location = "POINT (18.4241 -33.9249)", Value = 66 },
            };
            report.DataSources.Add(new ReportDataSource("Trade", rows));

            const string deviceInfo = "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>";
            byte[] actual = report.Render("IMAGE", deviceInfo);

            AssertPngSignature(actual);
            using (SKBitmap bitmap = SKBitmap.Decode(actual))
            {
                Assert.IsNotNull(bitmap, "Trade in Africa PNG should decode.");
                Assert.IsTrue(bitmap.Width >= 500 && bitmap.Height >= 500, $"Unexpected Trade in Africa PNG dimensions {bitmap.Width}x{bitmap.Height}.");
                SaveResult("TradeInAfrica.png", actual);
                int landPixels = 0;
                int seaPixels = 0;
                int lakePixels = 0;
                int warmMarkerPixels = 0;
                int legendPixels = 0;
                int darkTextPixels = 0;
                for (int y = 0; y < bitmap.Height; y++)
                {
                    for (int x = 0; x < bitmap.Width; x++)
                    {
                        SKColor pixel = bitmap.GetPixel(x, y);
                        if (IsNear(pixel, 0xF3, 0xE7, 0xCE, 18))
                        {
                            landPixels++;
                        }
                        else if (IsNear(pixel, 0xBF, 0xE3, 0xF2, 18))
                        {
                            seaPixels++;
                        }
                        else if (IsNear(pixel, 0x7C, 0xC4, 0xE8, 20))
                        {
                            lakePixels++;
                        }
                        else if (IsTradeMarkerColor(pixel))
                        {
                            warmMarkerPixels++;
                        }
                        if (IsNear(pixel, 0xF1, 0xF5, 0xF9, 3))
                        {
                            legendPixels++;
                        }
                        if (pixel.Red < 70 && pixel.Green < 80 && pixel.Blue < 110)
                        {
                            darkTextPixels++;
                        }
                    }
                }
                Assert.IsTrue(landPixels > 20000, $"Expected recognizable Africa landmass fill, got {landPixels} land pixels.");
                Assert.IsTrue(seaPixels > 20000, $"Expected ocean background around Africa, got {seaPixels} sea pixels.");
                Assert.IsTrue(lakePixels > 150, $"Expected African lake polygons, got {lakePixels} lake pixels.");
                Assert.IsTrue(warmMarkerPixels > 300, $"Expected colored trade point markers, got {warmMarkerPixels} marker pixels.");
                Assert.IsTrue(legendPixels > 500, $"Expected rendered legend panel, got {legendPixels} legend pixels.");
                Assert.IsTrue(darkTextPixels > 1000, $"Expected title/labels/legend text, got {darkTextPixels} dark text pixels.");
            }
        }

        [TestMethod]
        public void TradeInAccra_GeographicMapWithEmbeddedBasemapAndPoints_RendersRecognizableOutput()
        {
            var report = new LocalReport();
            using (var fs = new FileStream(Path.Combine(AppContext.BaseDirectory, "Reports", "map-trade-accra.rdlc"), FileMode.Open))
            {
                report.LoadReportDefinition(fs);
            }

            const string deviceInfo = "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>";
            byte[] actual = report.Render("IMAGE", deviceInfo);

            AssertPngSignature(actual);
            using (SKBitmap bitmap = SKBitmap.Decode(actual))
            {
                Assert.IsNotNull(bitmap, "Trade in Accra PNG should decode.");
                Assert.IsTrue(bitmap.Width >= 500 && bitmap.Height >= 350, $"Unexpected Trade in Accra PNG dimensions {bitmap.Width}x{bitmap.Height}.");
                SaveResult("TradeInAccra.png", actual);
                int landPixels = 0;
                int seaPixels = 0;
                int roadPixels = 0;
                int warmMarkerPixels = 0;
                int legendPixels = 0;
                int darkTextPixels = 0;
                for (int y = 0; y < bitmap.Height; y++)
                {
                    for (int x = 0; x < bitmap.Width; x++)
                    {
                        SKColor pixel = bitmap.GetPixel(x, y);
                        if (IsNear(pixel, 0xF1, 0xE8, 0xD8, 18))
                        {
                            landPixels++;
                        }
                        else if (IsNear(pixel, 0xBF, 0xE3, 0xF2, 18))
                        {
                            seaPixels++;
                        }
                        else if (pixel.Red > 140 && pixel.Green > 60 && pixel.Green < 140 && pixel.Blue < 60)
                        {
                            roadPixels++;
                        }
                        else if (IsTradeMarkerColor(pixel))
                        {
                            warmMarkerPixels++;
                        }
                        if (IsNear(pixel, 0xF1, 0xF5, 0xF9, 3))
                        {
                            legendPixels++;
                        }
                        if (pixel.Red < 70 && pixel.Green < 80 && pixel.Blue < 110)
                        {
                            darkTextPixels++;
                        }
                    }
                }
                Assert.IsTrue(landPixels > 20000, $"Expected Accra land area, got {landPixels} land pixels.");
                Assert.IsTrue(seaPixels > 8000, $"Expected Gulf of Guinea water area, got {seaPixels} sea pixels.");
                Assert.IsTrue(roadPixels > 150, $"Expected Accra/Tema road lines, got {roadPixels} road pixels.");
                Assert.IsTrue(warmMarkerPixels > 400, $"Expected trade site markers in Accra, got {warmMarkerPixels} marker pixels.");
                Assert.IsTrue(legendPixels > 500, $"Expected rendered legend panel, got {legendPixels} legend pixels.");
                Assert.IsTrue(darkTextPixels > 800, $"Expected title/labels/legend text, got {darkTextPixels} dark text pixels.");
            }
        }

        private static bool IsNear(SKColor pixel, byte r, byte g, byte b, int tolerance)
        {
            return Math.Abs(pixel.Red - r) <= tolerance
                && Math.Abs(pixel.Green - g) <= tolerance
                && Math.Abs(pixel.Blue - b) <= tolerance;
        }

        private static bool IsTradeMarkerColor(SKColor pixel)
        {
            return IsNear(pixel, 0xFD, 0xE6, 0x8A, 12)
                || IsNear(pixel, 0xF9, 0xC2, 0x4B, 18)
                || IsNear(pixel, 0xF5, 0x9E, 0x0B, 18)
                || IsNear(pixel, 0xB9, 0x1C, 0x1C, 18);
        }

        private static void SaveResult(string fileName, byte[] png)
        {
            var resultsDir = Path.Combine(AppContext.BaseDirectory, "Results");
            Directory.CreateDirectory(resultsDir);
            File.WriteAllBytes(Path.Combine(resultsDir, fileName), png);
        }

        private static void AssertPngSignature(byte[] actual)
        {
            Assert.IsTrue(actual.Length > 8, "IMAGE output should not be empty");
            byte[] pngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            for (int i = 0; i < pngSignature.Length; i++)
            {
                Assert.AreEqual(pngSignature[i], actual[i], "Output should be a well-formed PNG image");
            }
        }
    }

    internal sealed class MapDataRow
    {
        public int Id { get; set; }

        public string Location { get; set; }

        public string City { get; set; }

        public double Value { get; set; }
    }
}
