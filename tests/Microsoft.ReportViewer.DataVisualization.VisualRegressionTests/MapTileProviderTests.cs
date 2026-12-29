using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Reporting.Map.WebForms;
using Microsoft.Reporting.Map.WebForms.Rendering.Skia;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace Microsoft.ReportViewer.DataVisualization.VisualRegressionTests
{
	[TestClass]
	public class MapTileProviderTests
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

		[TestMethod]
		public void MapTileProvider_FetchesXyzTileWithHeadersAuthAndCaches()
		{
			byte[] png = CreatePng(16, 16, new SKColor(0, 0, 255));
			using var server = new FakeTileServer(png);
			var provider = new MapTileProvider
			{
				UrlTemplate = $"http://127.0.0.1:{server.Port}/osm/{{z}}/{{x}}/{{y}}.png",
				UserAgent = "Cai.RdlCore.Tests/2.1.0 (rdlcore-tests@example.invalid)",
				UserName = "user",
				Password = "pass",
				TimeoutMilliseconds = 3000
			};
			provider.Headers["X-Custom"] = "value";

			byte[] first = provider.FetchTile(3, 4, 5, out string error);
			Assert.IsNull(error);
			CollectionAssert.AreEqual(png, first);
			byte[] second = provider.FetchTile(3, 4, 5, out string error2);
			Assert.IsNull(error2);
			CollectionAssert.AreEqual(png, second);

			Assert.AreEqual(1, server.Requests.Count, "Second fetch should be served from the memory cache.");
			var request = server.Requests[0];
			Assert.AreEqual("/osm/3/4/5.png", request.Path);
			Assert.AreEqual("value", request.Headers["X-Custom"]);
			Assert.AreEqual("Cai.RdlCore.Tests/2.1.0 (rdlcore-tests@example.invalid)", request.Headers["User-Agent"]);
			string expectedAuth = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("user:pass"));
			Assert.AreEqual(expectedAuth, request.Headers["Authorization"]);
		}

		[TestMethod]
		public void MapTileProvider_UsesBearerTokenAndCustomHeaders()
		{
			byte[] png = CreatePng(16, 16, new SKColor(255, 128, 0));
			using var server = new FakeTileServer(png);
			var provider = new MapTileProvider
			{
				UrlTemplate = $"http://127.0.0.1:{server.Port}/tiles/{{z}}/{{x}}/{{y}}.png",
				BearerToken = "secret-token",
				TimeoutMilliseconds = 3000
			};
			provider.Headers["X-Custom"] = "header-value";

			byte[] first = provider.FetchTile(4, 2, 3, out string error);
			Assert.IsNull(error);
			CollectionAssert.AreEqual(png, first);
			var request = server.Requests[0];
			Assert.AreEqual("/tiles/4/2/3.png", request.Path);
			Assert.AreEqual("Bearer secret-token", request.Headers["Authorization"]);
			Assert.AreEqual("header-value", request.Headers["X-Custom"]);
		}

		[TestMethod]
		public void MapTileProvider_UsesDiskCacheAcrossInstances()
		{
			byte[] png = CreatePng(16, 16, new SKColor(0, 128, 0));
			string cacheDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "map-tile-cache-" + Guid.NewGuid().ToString("N"));
			try
			{
				using var server = new FakeTileServer(png);
				string template = $"http://127.0.0.1:{server.Port}/tiles/{{z}}/{{x}}/{{y}}.png";
				var firstProvider = new MapTileProvider { UrlTemplate = template, CacheDirectory = cacheDirectory };
				Assert.IsNotNull(firstProvider.FetchTile(2, 1, 1, out string error));
				Assert.IsNull(error);
				Assert.AreEqual(1, server.Requests.Count);

				var secondProvider = new MapTileProvider { UrlTemplate = template, CacheDirectory = cacheDirectory };
				byte[] second = secondProvider.FetchTile(2, 1, 1, out string error2);
				Assert.IsNull(error2);
				CollectionAssert.AreEqual(png, second);
				Assert.AreEqual(1, server.Requests.Count, "Second provider should read the tile from the disk cache.");
			}
			finally
			{
				if (Directory.Exists(cacheDirectory))
				{
					Directory.Delete(cacheDirectory, recursive: true);
				}
			}
		}

		[TestMethod]
		public void MapTileProvider_ReportsHttpFailureAndTimeout()
		{
			using var server = new FakeTileServer(CreatePng(8, 8, new SKColor(255, 0, 0)));
			server.StatusCode = 404;
			var provider = new MapTileProvider
			{
				UrlTemplate = $"http://127.0.0.1:{server.Port}/missing/{{z}}/{{x}}/{{y}}.png",
				TimeoutMilliseconds = 2000
			};
			byte[] data = provider.FetchTile(1, 0, 0, out string error);
			Assert.IsNull(data);
			Assert.IsNotNull(error);
			StringAssert.Contains(error, "404");

			server.StatusCode = 200;
			server.DelayMilliseconds = 500;
			provider.TimeoutMilliseconds = 100;
			byte[] slowData = provider.FetchTile(1, 0, 1, out string timeoutError);
			Assert.IsNull(slowData);
			Assert.IsNotNull(timeoutError);
			Assert.IsTrue(timeoutError.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0, $"Unexpected timeout error: {timeoutError}");
		}

		[TestMethod]
		public void MapTileProvider_ResolvesSubdomainsAndTmsCoordinates()
		{
			var provider = new MapTileProvider
			{
				UrlTemplate = "https://{s}.tiles.example/{z}/{x}/{-y}.png",
				Subdomains = "ab"
			};
			Assert.AreEqual("https://a.tiles.example/2/0/3.png", provider.ResolveUrl(2, 0, 0));
			Assert.AreEqual("https://b.tiles.example/2/1/3.png", provider.ResolveUrl(2, 1, 0));
		}

		[TestMethod]
		public void MapTileProvider_RendersTilesThroughMapCore()
		{
			using var server = new FakeTileServer(CreatePng(256, 256, new SKColor(0, 0, 255)));
			var provider = new MapTileProvider
			{
				UrlTemplate = $"http://127.0.0.1:{server.Port}/tiles/{{z}}/{{x}}/{{y}}.png",
				TimeoutMilliseconds = 3000
			};
			using var mapControl = new MapControl();
			mapControl.Width = 200;
			mapControl.Height = 150;
			MapCore core = mapControl.mapCore;
			core.AutoUpdates = false;
			core.GeographyMode = true;
			core.Projection = Projection.Mercator;
			core.Viewport.BackColor = Color.White;
			core.TileProvider = provider;
			Layer layer = new Layer();
			layer.Name = "ProviderTiles";
			layer.Visibility = LayerVisibility.Shown;
			layer.TileSystem = TileSystem.VirtualEarthRoad;
			core.Layers.Add(layer);

			using var surface = new SkiaMapRenderSurface(200, 150, 96f, 96f);
			core.Paint(surface);
			using var stream = new MemoryStream();
			surface.Encode(stream, MapImageFormat.Png);
			using SKBitmap bitmap = SKBitmap.Decode(stream.ToArray());
			int blue = 0;
			for (int y = 0; y < bitmap.Height; y++)
			{
				for (int x = 0; x < bitmap.Width; x++)
				{
					SKColor pixel = bitmap.GetPixel(x, y);
					if (pixel.Blue > 200 && pixel.Red < 60 && pixel.Green < 60)
					{
						blue++;
					}
				}
			}
			Assert.IsTrue(blue > 5000, $"Provider tiles should render blue pixels through MapCore, got {blue}.");
			Assert.IsTrue(server.Requests.Count > 0, "Provider should have requested tiles from the local fake server.");
			Assert.IsTrue(server.Requests.All(r => r.Path.StartsWith("/tiles/", StringComparison.Ordinal) && r.Path.EndsWith(".png", StringComparison.Ordinal)), "Requests should use the XYZ URL template.");
		}
	}
}
