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

		public void Encode(Stream stream, MapImageFormat format) => Encode(stream, format, -1);

		public void Encode(Stream stream, MapImageFormat format, int compression)
		{
			string text = format.ToString();
			ImageFormatConverter converter = new ImageFormatConverter();
			ImageFormat imageFormat = (ImageFormat)converter.ConvertFromString(text);
			ImageCodecInfo codec = null;
			EncoderParameters parameters = null;
			if (compression >= 0 && compression <= 100 && "JPEG,PNG,BMP".IndexOf(text.ToUpperInvariant(), StringComparison.Ordinal) != -1)
			{
				string mime = "image/" + text.ToLowerInvariant();
				foreach (ImageCodecInfo candidate in ImageCodecInfo.GetImageEncoders())
				{
					if (candidate.MimeType == mime)
					{
						codec = candidate;
						break;
					}
				}
				parameters = new EncoderParameters(1);
				parameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 100L - (long)compression);
			}
			if (codec != null)
			{
				NativeBitmap.Save(stream, codec, parameters);
			}
			else
			{
				NativeBitmap.Save(stream, imageFormat);
			}
		}

		public Microsoft.Reporting.Rendering.IChartImage CreateSnapshot() => new GdiChartImage(NativeBitmap.Clone(new Rectangle(0, 0, NativeBitmap.Width, NativeBitmap.Height), NativeBitmap.PixelFormat));

		public void MakeTransparent(Color color) => NativeBitmap.MakeTransparent(color);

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
