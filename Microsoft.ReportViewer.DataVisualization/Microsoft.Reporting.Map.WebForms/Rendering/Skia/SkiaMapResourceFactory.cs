using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using Microsoft.Reporting.Map.WebForms.Rendering;
using Microsoft.Reporting.Map.WebForms.Rendering.Skia;
using Microsoft.Reporting.Rendering;
using SkiaSharp;

namespace Microsoft.Reporting.Map.WebForms.Rendering.Skia
{
	internal sealed class SkiaMapResourceFactory : IMapDrawingResourceFactory, IDisposable
	{
		private readonly Dictionary<string, SkiaChartFont> fontCache = new Dictionary<string, SkiaChartFont>(StringComparer.Ordinal);
		private bool disposed;

		private SkiaChartFont GetOrCreateFont(string familyName, float size, FontStyle style)
		{
			string key = string.Format(CultureInfo.InvariantCulture, "{0}|{1:R}|{2}", familyName ?? string.Empty, size, (int)style);
			if (!fontCache.TryGetValue(key, out SkiaChartFont font))
			{
				font = new SkiaChartFont(familyName, size, style);
				fontCache.Add(key, font);
			}
			return font;
		}

		public IPen CreatePen(Color color, float width) => new SkiaPen(color, width);

		public IPen CreatePen(IBrush brush, float width)
		{
			SKPaint source = brush switch
			{
				SkiaSolidBrush b => b.NativePaint,
				SkiaTextureBrush b => b.NativePaint,
				SkiaLinearGradientBrush b => b.NativePaint,
				SkiaPathGradientBrush b => b.NativePaint,
				SkiaHatchBrush b => b.NativePaint,
				_ => throw new NotSupportedException($"CreatePen(IBrush, float): unsupported brush kind {brush?.GetType().Name ?? "<null>"}."),
			};
			return new SkiaPen(source, width);
		}

		public ISolidBrush CreateSolidBrush(Color color) => new SkiaSolidBrush(color);

		public ILinearGradientBrush CreateLinearGradientBrush(RectangleF rect, Color startColor, Color endColor, float angle) =>
			new SkiaLinearGradientBrush(rect, startColor, endColor, angle);

		public ILinearGradientBrush CreateLinearGradientBrush(PointF point1, PointF point2, Color color1, Color color2) =>
			new SkiaLinearGradientBrush(point1, point2, color1, color2);

		public IHatchBrush CreateHatchBrush(HatchStyle style, Color foreColor, Color backColor) =>
			new SkiaHatchBrush(style, foreColor, backColor);

		public IPathGradientBrush CreatePathGradientBrush(IGraphicsPath path) => new SkiaPathGradientBrush(path);

		public ITextureBrush CreateTextureBrush(IChartImage image, RectangleF rect, IImageDrawOptions options)
		{
			if (!(image is SkiaChartImage skiaImage))
			{
				throw new NotSupportedException("SkiaMapResourceFactory requires a Skia-backed IChartImage.");
			}
			SKBitmap bitmap = skiaImage.NativeBitmap;
			SkiaImageDrawOptions skiaOptions = options as SkiaImageDrawOptions;
			SKBitmap ownedBitmap = null;
			if (skiaOptions?.TransparentColor is Color transparentColor)
			{
				bitmap = ownedBitmap = ApplyColorKey(bitmap, transparentColor);
			}
			(SKShaderTileMode tmx, SKShaderTileMode tmy) = ToTileModes(skiaOptions?.WrapMode ?? WrapMode.Clamp);
			float scaleX = bitmap.Width == 0 ? 1f : rect.Width / bitmap.Width;
			float scaleY = bitmap.Height == 0 ? 1f : rect.Height / bitmap.Height;
			SKMatrix localMatrix = SKMatrix.CreateScaleTranslation(scaleX, scaleY, rect.X, rect.Y);
			SKPaint paint = new SKPaint
			{
				Style = SKPaintStyle.Fill,
				IsAntialias = true,
				Shader = SKShader.CreateBitmap(bitmap, tmx, tmy, localMatrix),
			};
			return new SkiaTextureBrush(paint, skiaOptions?.WrapMode ?? WrapMode.Clamp, ownedBitmap);
		}

		public IImageDrawOptions CreateImageDrawOptions() => new SkiaImageDrawOptions();

		public IChartImage CreateImage(byte[] data)
		{
			SKBitmap bitmap = SKBitmap.Decode(data);
			if (bitmap == null)
			{
				throw new InvalidDataException("Skia failed to decode map image data.");
			}
			return new SkiaChartImage(bitmap);
		}

		public IChartImage WrapImage(Image image)
		{
			if (!OperatingSystem.IsWindows())
			{
				throw new PlatformNotSupportedException("Wrapping a System.Drawing.Image requires Windows GDI+; use the portable image path instead.");
			}
			using MemoryStream stream = new MemoryStream();
			image.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
			stream.Position = 0;
			return new SkiaChartImage(SKBitmap.Decode(stream));
		}

		public IChartFont CreateFont(string familyName, float sizeInPoints) => GetOrCreateFont(familyName, sizeInPoints, FontStyle.Regular);

		public IChartFont CreateFont(string familyName, float size, FontStyle style) => GetOrCreateFont(familyName, size, style);

		public IChartFont CreateFont(string familyName, float size, FontStyle style, GraphicsUnit unit) => GetOrCreateFont(familyName, size, style);

		public IChartFont WrapFont(Font font)
		{
			if (!OperatingSystem.IsWindows())
			{
				throw new PlatformNotSupportedException("Wrapping System.Drawing.Font requires Windows GDI+; use a font descriptor instead.");
			}
			return GetOrCreateFont(font.FontFamily.Name, font.Size, font.Style);
		}

		public ITextFormat CreateTextFormat() => new SkiaTextFormat();

		public ITextFormat CreateTypographicTextFormat() => new SkiaTextFormat();

		public ITextFormat CreateDefaultTextFormat() => new SkiaTextFormat();

		public ITextFormat WrapTextFormat(StringFormat format)
		{
			if (!OperatingSystem.IsWindows())
			{
				throw new PlatformNotSupportedException("Wrapping System.Drawing.StringFormat requires Windows GDI+; use ITextFormat instead.");
			}
			return new SkiaTextFormat
			{
				Alignment = format.Alignment,
				LineAlignment = format.LineAlignment,
				FormatFlags = format.FormatFlags,
				Trimming = format.Trimming,
			};
		}

		public IGraphicsPath CreatePath() => new SkiaGraphicsPath();

		public IGraphicsPath CreatePath(PointF[] points, byte[] types) => new SkiaGraphicsPath(points, types);

		public IGraphicsPath WrapPath(GraphicsPath path)
		{
			throw new PlatformNotSupportedException("Wrapping a GDI+ GraphicsPath is not supported on the Skia Map backend.");
		}

		public GraphicsPath UnwrapPath(IGraphicsPath path) => null;

		public IPen WrapPen(Pen pen)
		{
			throw new PlatformNotSupportedException("Wrapping a GDI+ Pen is not supported on the Skia Map backend.");
		}

		public IBrush WrapBrush(Brush brush)
		{
			throw new PlatformNotSupportedException("Wrapping a GDI+ Brush is not supported on the Skia Map backend.");
		}

		private static SKBitmap ApplyColorKey(SKBitmap source, Color keyColor)
		{
			SKBitmap result = source.Copy();
			SKColor key = SkiaConvert.ToSKColor(keyColor);
			for (int y = 0; y < result.Height; y++)
			{
				for (int x = 0; x < result.Width; x++)
				{
					SKColor pixel = result.GetPixel(x, y);
					if (pixel.Red == key.Red && pixel.Green == key.Green && pixel.Blue == key.Blue)
					{
						result.SetPixel(x, y, SKColors.Transparent);
					}
				}
			}
			return result;
		}

		private static (SKShaderTileMode x, SKShaderTileMode y) ToTileModes(WrapMode mode) => mode switch
		{
			WrapMode.Tile => (SKShaderTileMode.Repeat, SKShaderTileMode.Repeat),
			WrapMode.TileFlipX => (SKShaderTileMode.Mirror, SKShaderTileMode.Repeat),
			WrapMode.TileFlipY => (SKShaderTileMode.Repeat, SKShaderTileMode.Mirror),
			WrapMode.TileFlipXY => (SKShaderTileMode.Mirror, SKShaderTileMode.Mirror),
			_ => (SKShaderTileMode.Clamp, SKShaderTileMode.Clamp),
		};

		public void Dispose()
		{
			if (disposed)
			{
				return;
			}
			disposed = true;
			foreach (SkiaChartFont font in fontCache.Values)
			{
				font.Dispose();
			}
			fontCache.Clear();
		}
	}
}
