using System;
using System.IO;
using Microsoft.Reporting.Map.WebForms;
using Microsoft.Reporting.Map.WebForms.Rendering;
using SkiaSharp;

namespace Microsoft.Reporting.Map.WebForms.Rendering.Skia
{
	internal sealed class SkiaMapRenderSurface : IMapRenderSurface
	{
		internal SKSurface NativeSurface { get; }

		public int Width { get; }

		public int Height { get; }

		public float DpiX { get; }

		public float DpiY { get; }

		internal SkiaMapRenderSurface(int width, int height, float dpiX, float dpiY)
		{
			Width = width;
			Height = height;
			DpiX = dpiX > 0f ? dpiX : 96f;
			DpiY = dpiY > 0f ? dpiY : 96f;
			SKImageInfo info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
			NativeSurface = SKSurface.Create(info);
			NativeSurface.Canvas.Clear(SKColors.White);
		}

		public IMapDrawingResourceFactory CreateResourceFactory() => new SkiaMapResourceFactory();

		public void Bind(MapGraphics graphics)
		{
			graphics.ActiveRenderingType = RenderingType.Skia;
			graphics.BindSkiaSurface(NativeSurface.Canvas, DpiX);
		}

		public void Encode(Stream stream, MapImageFormat format)
		{
			SKEncodedImageFormat skiaFormat = format switch
			{
				MapImageFormat.Jpeg => SKEncodedImageFormat.Jpeg,
				MapImageFormat.Png => SKEncodedImageFormat.Png,
				_ => throw new PlatformNotSupportedException($"Map image format {format} is not supported by the Skia renderer."),
			};
			using SKImage image = NativeSurface.Snapshot();
			using SKData data = image.Encode(skiaFormat, 100);
			if (data == null || data.Size == 0)
			{
				throw new InvalidOperationException($"Skia failed to encode the map surface as {format}.");
			}
			byte[] bytes = data.ToArray();
			stream.Write(bytes, 0, bytes.Length);
		}

		public void Dispose() => NativeSurface.Dispose();
	}

	internal sealed class SkiaMapRenderSurfaceFactory : IMapRenderSurfaceFactory
	{
		public IMapRenderSurface CreateRasterSurface(int width, int height, float dpiX, float dpiY) =>
			new SkiaMapRenderSurface(width, height, dpiX, dpiY);

		public bool SupportsMetafile => false;
	}
}
