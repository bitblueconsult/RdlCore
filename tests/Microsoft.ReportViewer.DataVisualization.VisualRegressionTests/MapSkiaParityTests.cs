using System;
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
	[TestClass]
	public class MapSkiaParityTests
	{
		private static byte[] CreatePng(int width, int height, SKColor color)
		{
			using SKBitmap bitmap = new SKBitmap(width, height);
			using (SKCanvas canvas = new SKCanvas(bitmap))
			{
				canvas.Clear(color);
			}
			using SKImage image = SKImage.FromBitmap(bitmap);
			using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
			return data.ToArray();
		}

		private static int CountPixels(byte[] png, Func<SKColor, bool> predicate)
		{
			using SKBitmap bitmap = SKBitmap.Decode(png);
			Assert.IsNotNull(bitmap);
			int count = 0;
			for (int y = 0; y < bitmap.Height; y++)
			{
				for (int x = 0; x < bitmap.Width; x++)
				{
					if (predicate(bitmap.GetPixel(x, y)))
					{
						count++;
					}
				}
			}
			return count;
		}

		[TestMethod]
		public void SkiaMapResourceFactory_DecodesImageAssetAndDrawsIt()
		{
			using var surface = new SkiaMapRenderSurface(80, 60, 96f, 96f);
			IMapDrawingResourceFactory factory = surface.CreateResourceFactory();
			var graphics = new MapGraphics(null, factory);
			try
			{
				surface.Bind(graphics);
				using IChartImage image = factory.CreateImage(CreatePng(32, 32, new SKColor(255, 0, 0)));
				graphics.DrawImage(image, new Rectangle(10, 10, 32, 32));
				using var stream = new MemoryStream();
				surface.Encode(stream, MapImageFormat.Png);
				Assert.IsTrue(CountPixels(stream.ToArray(), p => p.Red > 200 && p.Green < 60 && p.Blue < 60) > 500);
			}
			finally
			{
				graphics.Close();
			}
		}

		[TestMethod]
		public void SkiaMap_ClipExcludeRing_LeavesInteriorUntouched()
		{
			using var surface = new SkiaMapRenderSurface(160, 120, 96f, 96f);
			IMapDrawingResourceFactory factory = surface.CreateResourceFactory();
			var graphics = new MapGraphics(null, factory);
			try
			{
				surface.Bind(graphics);
				using IGraphicsPath outer = factory.CreatePath();
				outer.AddRectangle(new RectangleF(20f, 20f, 80f, 80f));
				using IGraphicsPath inner = factory.CreatePath();
				inner.AddRectangle(new RectangleF(40f, 40f, 40f, 40f));
				var state = graphics.Save();
				graphics.SetClip(outer, System.Drawing.Drawing2D.CombineMode.Intersect);
				graphics.SetClip(inner, System.Drawing.Drawing2D.CombineMode.Exclude);
				using (IBrush brush = factory.CreateSolidBrush(Color.FromArgb(255, 255, 0, 0)))
				{
					graphics.FillRectangle(brush, new RectangleF(0f, 0f, 160f, 120f));
				}
				graphics.Restore(state);
				using var stream = new MemoryStream();
				surface.Encode(stream, MapImageFormat.Png);
				using SKBitmap bitmap = SKBitmap.Decode(stream.ToArray());
				SKColor ringPixel = bitmap.GetPixel(25, 25);
				SKColor holePixel = bitmap.GetPixel(60, 60);
				SKColor outsidePixel = bitmap.GetPixel(5, 5);
				Assert.IsTrue(ringPixel.Red > 200 && ringPixel.Green < 60, "Ring should be painted red.");
				Assert.IsTrue(holePixel.Red > 200 && holePixel.Green > 200 && holePixel.Blue > 200, "Excluded interior should remain white.");
				Assert.IsTrue(outsidePixel.Red > 200 && outsidePixel.Green > 200 && outsidePixel.Blue > 200, "Outside should remain white.");
			}
			finally
			{
				graphics.Close();
			}
		}

		[TestMethod]
		public void SkiaMap_BorderRegionClipping_RendersBothSunkenAndEmbossBorders()
		{
			foreach (IBorderType border in new IBorderType[] { new SunkenBorder(), new EmbossBorder() })
			{
				using var surface = new SkiaMapRenderSurface(160, 120, 96f, 96f);
				IMapDrawingResourceFactory factory = surface.CreateResourceFactory();
				var graphics = new MapGraphics(null, factory);
				try
				{
					surface.Bind(graphics);
					var frame = new Frame { PageColor = Color.FromArgb(255, 245, 245, 245) };
					border.DrawBorder(graphics, frame, new RectangleF(0f, 0f, 160f, 120f), Color.FromArgb(255, 210, 225, 240), MapHatchStyle.None, "", MapImageWrapMode.Tile, Color.Empty, MapImageAlign.Center, GradientType.None, Color.Empty, Color.FromArgb(255, 80, 80, 80), 1, MapDashStyle.Solid);
					using var stream = new MemoryStream();
					surface.Encode(stream, MapImageFormat.Png);
					Assert.IsTrue(CountPixels(stream.ToArray(), p => p.Red < 245 || p.Green < 245 || p.Blue < 245) > 500, $"{border.Name} border should render content.");
				}
				finally
				{
					graphics.Close();
				}
			}
		}

		[TestMethod]
		public void SkiaMap_RendersNamedImageAssetOnMapCore()
		{
			using var mapControl = new MapControl();
			mapControl.Width = 160;
			mapControl.Height = 120;
			MapCore core = mapControl.mapCore;
			core.AutoUpdates = false;
			core.BackColor = Color.White;
			core.NamedImages.Add(new NamedImage("asset", CreatePng(24, 24, new SKColor(255, 0, 0))));
			MapImage image = core.Images.Add("logo");
			image.Image = "asset";
			image.Location.X = 30f;
			image.Location.Y = 30f;
			image.Size.Width = 40f;
			image.Size.Height = 40f;
			image.Visible = true;
			image.BorderWidth = 0;
			image.ToolTip = "Logo";
			using var surface = new SkiaMapRenderSurface(160, 120, 96f, 96f);
			core.Paint(surface);
			using var stream = new MemoryStream();
			surface.Encode(stream, MapImageFormat.Png);
			Assert.IsTrue(CountPixels(stream.ToArray(), p => p.Red > 200 && p.Green < 60 && p.Blue < 60) > 100, "MapImage asset should render red pixels.");
			core.PopulateImageMaps();
			Assert.IsTrue(core.MapAreas.Count > 0, "Hot-region data should populate image map areas on Skia.");
		}

		[TestMethod]
		public void SkiaMap_RendersTileAssetsOnMapCore()
		{
			using var mapControl = new MapControl();
			mapControl.Width = 200;
			mapControl.Height = 150;
			MapCore core = mapControl.mapCore;
			core.AutoUpdates = false;
			core.GeographyMode = true;
			core.Projection = Projection.Mercator;
			core.BackColor = Color.White;
			Layer layer = new Layer();
			layer.Name = "TileLayer";
			layer.Visibility = LayerVisibility.Shown;
			layer.TileSystem = TileSystem.VirtualEarthRoad;
			layer.TileImageUriFormat = "http://tiles.invalid/{0}/{1}.png";
			layer.TileImageUriSubdomains = new[] { "a" };
			core.Layers.Add(layer);
			byte[] tilePng = CreatePng(256, 256, new SKColor(0, 0, 255));
			core.LoadTilesHandler = (loadLayer, tileUrls, factory) =>
			{
				var result = new TileLoadResult
				{
					Images = new IChartImage[tileUrls.GetLength(0), tileUrls.GetLength(1)],
					Errors = new string[tileUrls.GetLength(0), tileUrls.GetLength(1)]
				};
				for (int i = 0; i < tileUrls.GetLength(0); i++)
				{
					for (int j = 0; j < tileUrls.GetLength(1); j++)
					{
						result.Images[i, j] = factory.CreateImage(tilePng);
					}
				}
				return result;
			};
			using var surface = new SkiaMapRenderSurface(200, 150, 96f, 96f);
			core.Paint(surface);
			using var stream = new MemoryStream();
			surface.Encode(stream, MapImageFormat.Png);
			Assert.IsTrue(CountPixels(stream.ToArray(), p => p.Blue > 200 && p.Red < 60 && p.Green < 60) > 5000, "Tile assets should render blue pixels.");
			core.LoadTilesHandler = null;
		}

		[TestMethod]
		public void SkiaMap_GeographicBasemapAndPointOverlay_RendersThroughSkiaSurface()
		{
			using var mapControl = new MapControl();
			mapControl.Width = 240;
			mapControl.Height = 240;
			MapCore core = mapControl.mapCore;
			core.AutoUpdates = false;
			core.GeographyMode = true;
			core.Projection = Projection.Mercator;
			core.BackColor = Color.White;
			core.Viewport.BackColor = Color.FromArgb(255, 191, 227, 242);
			core.MapLimits.MinimumX = -20;
			core.MapLimits.MinimumY = -37;
			core.MapLimits.MaximumX = 53;
			core.MapLimits.MaximumY = 38;

			Layer basemapLayer = new Layer { Name = "AfricaLand", Visibility = LayerVisibility.Shown };
			core.Layers.Add(basemapLayer);
			Shape africa = core.Shapes.Add("Africa");
			africa.Layer = "AfricaLand";
			africa.Category = "AfricaLand";
			africa.Color = Color.FromArgb(255, 243, 231, 206);
			africa.BorderColor = Color.FromArgb(255, 122, 101, 72);
			africa.BorderWidth = 2;
			MapPoint[] outline =
			{
				new MapPoint(-6, 36), new MapPoint(10, 37), new MapPoint(32, 31), new MapPoint(43, 12),
				new MapPoint(51, 12), new MapPoint(40, -15), new MapPoint(18, -34), new MapPoint(12, -6),
				new MapPoint(9, 4), new MapPoint(-17, 15), new MapPoint(-17, 21), new MapPoint(-6, 36)
			};
			africa.AddSegments(outline, new[] { new ShapeSegment { Type = SegmentType.Polygon, Length = outline.Length } });

			Layer pointLayer = new Layer { Name = "TradePoints", Visibility = LayerVisibility.Shown };
			core.Layers.Add(pointLayer);
			foreach ((string Name, double Lon, double Lat) site in new[] { ("Cairo", 31.2357, 30.0444), ("Lagos", 3.3792, 6.5244), ("CapeTown", 18.4241, -33.9249) })
			{
				Symbol symbol = core.Symbols.Add(site.Name);
				symbol.Layer = "TradePoints";
				symbol.Category = "TradePoints";
				symbol.X = site.Lon;
				symbol.Y = site.Lat;
				symbol.MarkerStyle = MarkerStyle.Circle;
				symbol.Color = Color.FromArgb(255, 185, 28, 28);
				symbol.BorderColor = Color.FromArgb(255, 127, 29, 29);
				symbol.BorderWidth = 1;
				symbol.Width = 16f;
				symbol.Height = 16f;
			}

			using var surface = new SkiaMapRenderSurface(240, 240, 96f, 96f);
			core.Paint(surface);
			using var stream = new MemoryStream();
			surface.Encode(stream, MapImageFormat.Png);
			byte[] png = stream.ToArray();
			Assert.IsTrue(CountPixels(png, p => p.Red > 225 && p.Green > 215 && p.Blue > 180 && p.Blue < 225) > 5000, "Africa basemap polygon should render land pixels through Skia.");
			Assert.IsTrue(CountPixels(png, p => p.Blue > 225 && p.Red < 210 && p.Green > 205) > 5000, "Geographic map should render ocean background pixels through Skia.");
			Assert.IsTrue(CountPixels(png, p => p.Red > 150 && p.Green < 70 && p.Blue < 70) > 120, "Geographic point overlay should render trade markers through Skia.");
		}

		[TestMethod]
		public void MapEmfOutput_IsGuardedOutsideWindows()
		{
			Assert.IsFalse(new SkiaMapRenderSurfaceFactory().SupportsMetafile);
			if (!OperatingSystem.IsWindows())
			{
				using var mapControl = new MapControl();
				mapControl.Width = 60;
				mapControl.Height = 40;
				mapControl.mapCore.AutoUpdates = false;
				using var stream = new MemoryStream();
				PlatformNotSupportedException ex = Assert.ThrowsExactly<PlatformNotSupportedException>(() => mapControl.mapCore.SaveIntoMetafile(stream));
				Assert.IsTrue(ex.Message.Contains("Windows", StringComparison.Ordinal), $"Unexpected EMF guard message: {ex.Message}");
			}
		}

		[TestMethod]
		public void SkiaMap_BufferedElementsRenderContent()
		{
			using var mapControl = new MapControl();
			mapControl.Width = 160;
			mapControl.Height = 120;
			MapCore core = mapControl.mapCore;
			core.AutoUpdates = false;
			core.BackColor = Color.FromArgb(255, 0, 0, 255);
			core.Viewport.BackColor = Color.FromArgb(255, 0, 0, 255);
			using var surface = new SkiaMapRenderSurface(160, 120, 96f, 96f);
			MapGraphics graphics = core.GetGraphics(surface);
			try
			{
				core.RenderElementsBufered(graphics);
			}
			finally
			{
				graphics.Close();
			}
			using var stream = new MemoryStream();
			surface.Encode(stream, MapImageFormat.Png);
			byte[] bufferedPng = stream.ToArray(); using (SKBitmap debugBmp = SKBitmap.Decode(bufferedPng)) { SKColor c0 = debugBmp.GetPixel(80, 60); int n = CountPixels(bufferedPng, p => p.Blue > 200 && p.Red < 60 && p.Green < 60); Assert.IsTrue(n > 5000, $"Buffered elements should render the blue map background. n={n}, center=({c0.Red},{c0.Green},{c0.Blue})"); }
		}

		[TestMethod]
		public void SkiaMap_GridSectionRenderingRendersContent()
		{
			using var mapControl = new MapControl();
			mapControl.Width = 160;
			mapControl.Height = 120;
			MapCore core = mapControl.mapCore;
			core.AutoUpdates = false;
			core.BackColor = Color.FromArgb(255, 0, 128, 0);
			core.Viewport.BackColor = Color.FromArgb(255, 0, 128, 0);
			core.Viewport.OptimizeForPanning = true;
			core.Viewport.EnablePanning = true;
			using var surface = new SkiaMapRenderSurface(160, 120, 96f, 96f);
			core.Paint(surface);
			using var stream = new MemoryStream();
			surface.Encode(stream, MapImageFormat.Png);
			byte[] gridPng = stream.ToArray(); using (SKBitmap debugBmp = SKBitmap.Decode(gridPng)) { SKColor c0 = debugBmp.GetPixel(80, 60); int n = CountPixels(gridPng, p => p.Green > 100 && p.Red < 60 && p.Blue < 60); Assert.IsTrue(n > 5000, $"Grid-section rendering should render content. n={n}, center=({c0.Red},{c0.Green},{c0.Blue}), useGrid={core.UseGridSectionRendering()}"); }
		}

		[TestMethod]
		public void SkiaMap_SingleGridSectionPaintRendersContent()
		{
			using var mapControl = new MapControl();
			mapControl.Width = 160;
			mapControl.Height = 120;
			MapCore core = mapControl.mapCore;
			core.AutoUpdates = false;
			core.Viewport.BackColor = Color.FromArgb(255, 0, 128, 0);
			core.RenderingMode = RenderingMode.GridSections;
			core.RecreateGridSections();
			core.SingleGridSectionX = 1;
			core.SingleGridSectionY = 1;
			Size sectionSize = core.GridSectionSize;
			using var surface = new SkiaMapRenderSurface(sectionSize.Width, sectionSize.Height, 96f, 96f);
			core.Paint(surface);
			using var stream = new MemoryStream();
			surface.Encode(stream, MapImageFormat.Png);
			Assert.IsTrue(CountPixels(stream.ToArray(), p => p.Green > 100 && p.Red < 60 && p.Blue < 60) > 1000, "Single grid section should render content.");
		}

		[TestMethod]
		public void MapCore_SaveToPng_RendersContent()
		{
			using var mapControl = new MapControl();
			mapControl.Width = 120;
			mapControl.Height = 90;
			MapCore core = mapControl.mapCore;
			core.AutoUpdates = false;
			core.Viewport.BackColor = Color.FromArgb(255, 20, 40, 200);
			using var stream = new MemoryStream();
			core.SaveTo(stream, MapImageFormat.Png, -1, null, zoomThumbOnly: false);
			Assert.IsTrue(CountPixels(stream.ToArray(), p => p.Blue > 150 && p.Red < 80) > 3000, "SaveTo PNG should render map content.");
		}	}
}
