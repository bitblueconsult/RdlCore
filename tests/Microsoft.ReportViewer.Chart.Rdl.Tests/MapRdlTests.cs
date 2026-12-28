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
    }

    internal sealed class MapDataRow
    {
        public int Id { get; set; }

        public string Location { get; set; }

        public double Value { get; set; }
    }
}
