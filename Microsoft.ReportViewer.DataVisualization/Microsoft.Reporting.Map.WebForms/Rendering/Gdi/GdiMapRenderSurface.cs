using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Microsoft.Reporting.Map.WebForms;
using Microsoft.Reporting.Map.WebForms.Rendering;

namespace Microsoft.Reporting.Map.WebForms.Rendering.Gdi
{
	internal sealed class GdiMapRenderSurface : IMapRenderSurface
	{
		internal Bitmap NativeBitmap { get; }

		internal Graphics NativeGraphics { get; }

		private readonly float dpiX;

		private readonly float dpiY;

		internal GdiMapRenderSurface(int width, int height, float dpiX, float dpiY)
		{
			this.dpiX = dpiX;
			this.dpiY = dpiY;
			NativeBitmap = new Bitmap(width, height);
			NativeBitmap.SetResolution(dpiX, dpiY);
			NativeGraphics = Graphics.FromImage(NativeBitmap);
		}

		public int Width => NativeBitmap.Width;

		public int Height => NativeBitmap.Height;

		public float DpiX => dpiX;

		public float DpiY => dpiY;

		public IMapDrawingResourceFactory CreateResourceFactory() => new GdiMapResourceFactory();

		public void Bind(MapGraphics graphics)
		{
			graphics.ActiveRenderingType = RenderingType.Gdi;
			graphics.Graphics = NativeGraphics;
		}

		public void Encode(Stream stream, MapImageFormat format)
		{
			ImageFormat imageFormat = format switch
			{
				MapImageFormat.Jpeg => ImageFormat.Jpeg,
				MapImageFormat.Bmp => ImageFormat.Bmp,
				MapImageFormat.Gif => ImageFormat.Gif,
				MapImageFormat.Tiff => ImageFormat.Tiff,
				_ => ImageFormat.Png,
			};
			NativeBitmap.Save(stream, imageFormat);
		}

		public void Dispose()
		{
			NativeGraphics.Dispose();
			NativeBitmap.Dispose();
		}
	}

	internal sealed class GdiMapRenderSurfaceFactory : IMapRenderSurfaceFactory
	{
		public IMapRenderSurface CreateRasterSurface(int width, int height, float dpiX, float dpiY) =>
			new GdiMapRenderSurface(width, height, dpiX, dpiY);

		public bool SupportsMetafile => true;
	}
}
