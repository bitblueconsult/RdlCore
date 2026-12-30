using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using SkiaSharp;

namespace System.Drawing
{
	public abstract class Brush : IDisposable, ICloneable
	{
		public abstract Brush Clone();

		object ICloneable.Clone() => Clone();

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
		}
	}

	public sealed class SolidBrush : Brush
	{
		public Color Color { get; set; }

		public SolidBrush(Color color)
		{
			Color = color;
		}

		public override Brush Clone() => new SolidBrush(Color);
	}

	public sealed class Pen : IDisposable, ICloneable
	{
		private Brush brush;

		public Color Color { get; set; }
		public float Width { get; set; }
		public DashStyle DashStyle { get; set; } = DashStyle.Solid;
		public LineCap StartCap { get; set; } = LineCap.Flat;
		public LineCap EndCap { get; set; } = LineCap.Flat;
		public DashCap DashCap { get; set; } = DashCap.Flat;
		public LineJoin LineJoin { get; set; } = LineJoin.Miter;
		public PenAlignment Alignment { get; set; } = PenAlignment.Center;
		public float MiterLimit { get; set; } = 10f;
		public float[] DashPattern { get; set; } = Array.Empty<float>();
		public CustomLineCap CustomStartCap { get; set; }
		public CustomLineCap CustomEndCap { get; set; }
		public Matrix Transform { get; set; }
		public Brush Brush
		{
			get => brush ?? new SolidBrush(Color);
			set => brush = value;
		}

		public Pen(Color color)
			: this(color, 1f)
		{
		}

		public Pen(Color color, float width)
		{
			Color = color;
			Width = width;
		}

		public Pen(Brush brush)
			: this(brush, 1f)
		{
		}

		public Pen(Brush brush, float width)
		{
			this.brush = brush;
			Width = width;
			Color = (brush as SolidBrush)?.Color ?? Color.Black;
		}

		public Pen Clone()
		{
			Pen clone = new Pen(Color, Width)
			{
				DashStyle = DashStyle,
				StartCap = StartCap,
				EndCap = EndCap,
				DashCap = DashCap,
				LineJoin = LineJoin,
				Alignment = Alignment,
				MiterLimit = MiterLimit,
				DashPattern = (float[])DashPattern.Clone(),
				CustomStartCap = CustomStartCap,
				CustomEndCap = CustomEndCap,
				Transform = Transform
			};
			clone.brush = brush;
			return clone;
		}

		object ICloneable.Clone() => Clone();

		public void Dispose()
		{
		}

		public void RotateTransform(float angle) => Transform = Transform ?? new Matrix();
		public void RotateTransform(float angle, MatrixOrder order) => RotateTransform(angle);
		public void ScaleTransform(float sx, float sy) { Transform ??= new Matrix(); Transform.Scale(sx, sy); }
		public void ScaleTransform(float sx, float sy, MatrixOrder order) { Transform ??= new Matrix(); Transform.Scale(sx, sy, order); }
		public void TranslateTransform(float dx, float dy) { Transform ??= new Matrix(); Transform.Translate(dx, dy); }
		public void TranslateTransform(float dx, float dy, MatrixOrder order) { Transform ??= new Matrix(); Transform.Translate(dx, dy, order); }
		public void MultiplyTransform(Matrix matrix) { Transform ??= new Matrix(); Transform.Multiply(matrix); }
		public void MultiplyTransform(Matrix matrix, MatrixOrder order) { Transform ??= new Matrix(); Transform.Multiply(matrix, order); }
		public void ResetTransform() => Transform = null;
		public void SetLineCap(LineCap startCap, LineCap endCap, DashCap dashCap) { StartCap = startCap; EndCap = endCap; DashCap = dashCap; }
	}
}

namespace System.Drawing.Drawing2D
{
	public class LinearGradientBrush : Brush
	{
		private Color[] linearColors = { Color.Black, Color.White };
		public Color[] LinearColors { get => linearColors; set { if (value != null) linearColors = value; } }
		public Blend Blend { get; set; } = new Blend();
		public ColorBlend InterpolationColors { get; set; } = new ColorBlend();
		public WrapMode WrapMode { get; set; } = WrapMode.Tile;
		public Matrix Transform { get; set; }
		public RectangleF Rectangle { get; }
		public float Angle { get; set; }

		public LinearGradientBrush(PointF point1, PointF point2, Color color1, Color color2)
		{
			linearColors = new[] { color1, color2 };
			Angle = (float)(Math.Atan2(point2.Y - point1.Y, point2.X - point1.X) * 180.0 / Math.PI);
		}

		public LinearGradientBrush(Point point1, Point point2, Color color1, Color color2)
			: this(new PointF(point1.X, point1.Y), new PointF(point2.X, point2.Y), color1, color2)
		{
		}

		public LinearGradientBrush(RectangleF rect, Color color1, Color color2, float angle)
			: this(new PointF(rect.Left, rect.Top), new PointF(rect.Right, rect.Bottom), color1, color2)
		{
			Rectangle = rect;
			Angle = angle;
		}

		public LinearGradientBrush(RectangleF rect, Color color1, Color color2, float angle, bool isAngleScaleable)
			: this(rect, color1, color2, angle)
		{
		}

		public LinearGradientBrush(Rectangle rect, Color color1, Color color2, float angle, bool isAngleScaleable)
			: this(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height), color1, color2, angle)
		{
		}

		public LinearGradientBrush(Rectangle rect, Color color1, Color color2, float angle)
			: this(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height), color1, color2, angle)
		{
		}

		public LinearGradientBrush(PointF point1, PointF point2, Color color1, Color color2, bool dummy)
			: this(point1, point2, color1, color2)
		{
		}

		public override Brush Clone() => new LinearGradientBrush(LinearColors[0], LinearColors[1])
		{
			LinearColors = (Color[])LinearColors.Clone(),
			Blend = Blend,
			InterpolationColors = InterpolationColors,
			WrapMode = WrapMode,
			Transform = Transform == null ? null : Transform.Clone(),
			Angle = Angle
		};

		private LinearGradientBrush(Color c1, Color c2)
		{
			linearColors = new[] { c1, c2 };
		}

		public void RotateTransform(float angle) => RotateTransform(angle, MatrixOrder.Prepend);
		public void RotateTransform(float angle, MatrixOrder order) { Transform ??= new Matrix(); Transform.Rotate(angle, order); }
		public void TranslateTransform(float dx, float dy) => TranslateTransform(dx, dy, MatrixOrder.Prepend);
		public void TranslateTransform(float dx, float dy, MatrixOrder order) { Transform ??= new Matrix(); Transform.Translate(dx, dy, order); }
		public void MultiplyTransform(Matrix matrix) => MultiplyTransform(matrix, MatrixOrder.Prepend);
		public void MultiplyTransform(Matrix matrix, MatrixOrder order) { Transform ??= new Matrix(); Transform.Multiply(matrix, order); }
		public void ScaleTransform(float sx, float sy) => ScaleTransform(sx, sy, MatrixOrder.Prepend);
		public void ScaleTransform(float sx, float sy, MatrixOrder order) { Transform ??= new Matrix(); Transform.Scale(sx, sy, order); }
		public void SetSigmaBellShape(float focus) { }
		public void SetSigmaBellShape(float focus, float scale) { }
		public void SetBlendTriangularShape(float focus) { }
		public void SetBlendTriangularShape(float focus, float scale) { }
	}

	public sealed class PathGradientBrush : Brush
	{
		private readonly GraphicsPath path;
		public Color CenterColor { get; set; } = Color.Black;
		public Color[] SurroundColors { get; set; } = Array.Empty<Color>();
		public PointF CenterPoint { get; set; }
		public PointF FocusScales { get; set; } = new PointF(1f, 1f);
		public Blend Blend { get; set; } = new Blend();
		public ColorBlend InterpolationColors { get; set; } = new ColorBlend();
		public WrapMode WrapMode { get; set; }
		public Matrix Transform { get; set; }

		public PathGradientBrush(GraphicsPath path)
		{
			this.path = path?.Clone();
			if (path != null)
			{
				RectangleF bounds = path.GetBounds();
				CenterPoint = new PointF(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f);
			}
		}

		public PathGradientBrush(PointF[] points)
			: this(CreatePath(points))
		{
		}

		public PathGradientBrush(Point[] points)
			: this(CreatePath(points))
		{
		}

		private static GraphicsPath CreatePath(PointF[] points)
		{
			GraphicsPath p = new GraphicsPath();
			p.AddPolygon(points ?? Array.Empty<PointF>());
			return p;
		}

		private static GraphicsPath CreatePath(Point[] points)
		{
			GraphicsPath p = new GraphicsPath();
			if (points != null)
			{
				PointF[] pts = new PointF[points.Length];
				for (int i = 0; i < points.Length; i++)
				{
					pts[i] = new PointF(points[i].X, points[i].Y);
				}
				p.AddPolygon(pts);
			}
			return p;
		}

		public override Brush Clone() => new PathGradientBrush(path ?? new GraphicsPath())
		{
			CenterColor = CenterColor,
			SurroundColors = (Color[])SurroundColors.Clone(),
			CenterPoint = CenterPoint,
			FocusScales = FocusScales,
			Blend = Blend,
			InterpolationColors = InterpolationColors,
			WrapMode = WrapMode,
			Transform = Transform == null ? null : Transform.Clone()
		};

		public void RotateTransform(float angle) => RotateTransform(angle, MatrixOrder.Prepend);
		public void RotateTransform(float angle, MatrixOrder order) { Transform ??= new Matrix(); Transform.Rotate(angle, order); }
		public void TranslateTransform(float dx, float dy) => TranslateTransform(dx, dy, MatrixOrder.Prepend);
		public void TranslateTransform(float dx, float dy, MatrixOrder order) { Transform ??= new Matrix(); Transform.Translate(dx, dy, order); }
		public void MultiplyTransform(Matrix matrix) => MultiplyTransform(matrix, MatrixOrder.Prepend);
		public void MultiplyTransform(Matrix matrix, MatrixOrder order) { Transform ??= new Matrix(); Transform.Multiply(matrix, order); }
		public void ScaleTransform(float sx, float sy) => ScaleTransform(sx, sy, MatrixOrder.Prepend);
		public void ScaleTransform(float sx, float sy, MatrixOrder order) { Transform ??= new Matrix(); Transform.Scale(sx, sy, order); }
		public void SetSigmaBellShape(float focus) { }
		public void SetSigmaBellShape(float focus, float scale) { }
		public void SetBlendTriangularShape(float focus) { }
		public void SetBlendTriangularShape(float focus, float scale) { }
	}

	public sealed class HatchBrush : Brush
	{
		public HatchStyle HatchStyle { get; }
		public Color ForegroundColor { get; }
		public Color BackgroundColor { get; }

		public HatchBrush(HatchStyle hatchStyle, Color foreColor)
			: this(hatchStyle, foreColor, Color.Empty)
		{
		}

		public HatchBrush(HatchStyle hatchStyle, Color foreColor, Color backColor)
		{
			HatchStyle = hatchStyle;
			ForegroundColor = foreColor;
			BackgroundColor = backColor;
		}

		public override Brush Clone() => new HatchBrush(HatchStyle, ForegroundColor, BackgroundColor);
	}
}

namespace System.Drawing
{
	public sealed class TextureBrush : Brush
	{
		public WrapMode WrapMode { get; set; } = WrapMode.Tile;
		public Matrix Transform { get; set; }
		public Image Image { get; }

		public TextureBrush(Image image)
		{
			Image = image;
		}

		public TextureBrush(Image image, WrapMode wrapMode)
		{
			Image = image;
			WrapMode = wrapMode;
		}

		public TextureBrush(Image image, RectangleF dstRect)
		{
			Image = image;
		}

		public TextureBrush(Image image, RectangleF dstRect, ImageAttributes imageAttr)
		{
			Image = image;
		}

		public TextureBrush(Image image, Rectangle dstRect, ImageAttributes imageAttr)
		{
			Image = image;
		}

		public TextureBrush(Image image, WrapMode wrapMode, RectangleF dstRect)
		{
			Image = image;
			WrapMode = wrapMode;
		}

		public TextureBrush(Image image, WrapMode wrapMode, Rectangle dstRect)
		{
			Image = image;
			WrapMode = wrapMode;
		}

		public override Brush Clone() => new TextureBrush(Image, WrapMode)
		{
			Transform = Transform == null ? null : Transform.Clone()
		};

		public void RotateTransform(float angle) => RotateTransform(angle, MatrixOrder.Prepend);
		public void RotateTransform(float angle, MatrixOrder order) { Transform ??= new Matrix(); Transform.Rotate(angle, order); }
		public void TranslateTransform(float dx, float dy) => TranslateTransform(dx, dy, MatrixOrder.Prepend);
		public void TranslateTransform(float dx, float dy, MatrixOrder order) { Transform ??= new Matrix(); Transform.Translate(dx, dy, order); }
		public void MultiplyTransform(Matrix matrix) => MultiplyTransform(matrix, MatrixOrder.Prepend);
		public void MultiplyTransform(Matrix matrix, MatrixOrder order) { Transform ??= new Matrix(); Transform.Multiply(matrix, order); }
		public void ScaleTransform(float sx, float sy) => ScaleTransform(sx, sy, MatrixOrder.Prepend);
		public void ScaleTransform(float sx, float sy, MatrixOrder order) { Transform ??= new Matrix(); Transform.Scale(sx, sy, order); }
		public void ResetTransform() => Transform = null;
	}

	public class Image : IDisposable, ICloneable
	{
		protected int width;
		protected int height;
		protected byte[] pixels;

		public int Width => width;
		public int Height => height;
		public Size Size => new Size(width, height);
		public float HorizontalResolution { get; set; } = 96f;
		public float VerticalResolution { get; set; } = 96f;
		public SizeF PhysicalDimension => new SizeF(width * 96f / HorizontalResolution, height * 96f / VerticalResolution);
		public PixelFormat PixelFormat { get; protected set; } = PixelFormat.Format32bppArgb;
		public ImageFormat RawFormat { get; protected set; } = ImageFormat.Png;
		public object Tag { get; set; }
		public Guid FrameDimensionsList { get; set; }

		private readonly List<PropertyItem> propertyItems = new List<PropertyItem>();

		public PropertyItem[] PropertyItems => propertyItems.ToArray();

		public void SetPropertyItem(PropertyItem item)
		{
			if (item != null)
			{
				propertyItems.Add(item);
			}
		}

		public void RemovePropertyItem(int propid)
		{
			propertyItems.RemoveAll(p => p.Id == propid);
		}

		public void Save(Stream stream, ImageCodecInfo encoder, EncoderParameters encoderParams)
		{
			Save(stream, RawFormat ?? ImageFormat.Png);
		}

		protected Image()
		{
		}

		protected Image(int width, int height)
		{
			this.width = Math.Max(0, width);
			this.height = Math.Max(0, height);
		}

		public static Image FromStream(Stream stream)
		{
			return Bitmap.FromStream(stream);
		}

		public static Image FromStream(Stream stream, bool useEmbeddedColorManagement)
		{
			return Bitmap.FromStream(stream);
		}

		public static Image FromFile(string filename)
		{
			return Bitmap.FromFile(filename);
		}

		public virtual void Save(Stream stream, ImageFormat format)
		{
			Bitmap.SaveToStream(this, stream, format);
		}

		public void Save(Stream stream)
		{
			Save(stream, RawFormat ?? ImageFormat.Png);
		}

		public void Save(string filename)
		{
			using FileStream stream = new FileStream(filename, FileMode.Create, FileAccess.Write);
			Save(stream);
		}

		public void Save(string filename, ImageFormat format)
		{
			using FileStream stream = new FileStream(filename, FileMode.Create, FileAccess.Write);
			Save(stream, format);
		}

		public virtual Image Clone()
		{
			Bitmap clone = new Bitmap(width, height, PixelFormat);
			if (pixels != null)
			{
				clone.pixels = (byte[])pixels.Clone();
			}
			clone.HorizontalResolution = HorizontalResolution;
			clone.VerticalResolution = VerticalResolution;
			clone.RawFormat = RawFormat;
			return clone;
		}

		object ICloneable.Clone() => Clone();

		public virtual void Dispose()
		{
		}

		public Image GetThumbnailImage(int thumbWidth, int thumbHeight, Image.GetThumbnailImageAbort callback, IntPtr callbackData)
		{
			return new Bitmap(Math.Max(1, thumbWidth), Math.Max(1, thumbHeight));
		}

		public delegate bool GetThumbnailImageAbort();

		public void RotateFlip(RotateFlipType rotateFlipType)
		{
		}
	}

	public static class Brushes
	{
		public static SolidBrush Black { get; } = new SolidBrush(Color.Black);
		public static SolidBrush White { get; } = new SolidBrush(Color.White);
		public static SolidBrush Red { get; } = new SolidBrush(Color.Red);
		public static SolidBrush Green { get; } = new SolidBrush(Color.Green);
		public static SolidBrush Blue { get; } = new SolidBrush(Color.Blue);
		public static SolidBrush Yellow { get; } = new SolidBrush(Color.Yellow);
		public static SolidBrush Gray { get; } = new SolidBrush(Color.Gray);
		public static SolidBrush LightGray { get; } = new SolidBrush(Color.LightGray);
		public static SolidBrush DarkGray { get; } = new SolidBrush(Color.DarkGray);
		public static SolidBrush Transparent { get; } = new SolidBrush(Color.Transparent);
		public static SolidBrush Orange { get; } = new SolidBrush(Color.Orange);
		public static SolidBrush Purple { get; } = new SolidBrush(Color.Purple);
		public static SolidBrush Cyan { get; } = new SolidBrush(Color.Cyan);
		public static SolidBrush Magenta { get; } = new SolidBrush(Color.Magenta);
		public static SolidBrush Brown { get; } = new SolidBrush(Color.Brown);
		public static SolidBrush Pink { get; } = new SolidBrush(Color.Pink);
	}

	public static class Pens
	{
		public static Pen Black { get; } = new Pen(Color.Black);
		public static Pen White { get; } = new Pen(Color.White);
		public static Pen Red { get; } = new Pen(Color.Red);
		public static Pen Green { get; } = new Pen(Color.Green);
		public static Pen Blue { get; } = new Pen(Color.Blue);
		public static Pen Yellow { get; } = new Pen(Color.Yellow);
		public static Pen Gray { get; } = new Pen(Color.Gray);
		public static Pen LightGray { get; } = new Pen(Color.LightGray);
		public static Pen DarkGray { get; } = new Pen(Color.DarkGray);
		public static Pen Transparent { get; } = new Pen(Color.Transparent);
		public static Pen Orange { get; } = new Pen(Color.Orange);
		public static Pen Purple { get; } = new Pen(Color.Purple);
		public static Pen Cyan { get; } = new Pen(Color.Cyan);
		public static Pen Magenta { get; } = new Pen(Color.Magenta);
	}

	public delegate bool GraphicsDrawImageAbort(IntPtr callbackdata);

	public sealed class Bitmap : Image
	{
		public Bitmap(int width, int height)
			: base(width, height)
		{
		}

		public Bitmap(int width, int height, PixelFormat format)
			: base(width, height)
		{
			PixelFormat = format;
		}

		public Bitmap(int width, int height, Graphics g)
			: base(width, height)
		{
		}

		public Bitmap(Image original)
			: base(original?.Width ?? 0, original?.Height ?? 0)
		{
			if (original is Bitmap bitmap && bitmap.pixels != null)
			{
				pixels = (byte[])bitmap.pixels.Clone();
			}
		}

		public Bitmap(Image original, Size newSize)
			: base(newSize.Width, newSize.Height)
		{
		}

		public Bitmap(Image original, int width, int height)
			: base(width, height)
		{
		}

		public Bitmap(string filename)
			: this(File.ReadAllBytes(filename))
		{
		}

		public Bitmap(Stream stream)
			: this(LoadStream(stream))
		{
		}

		private Bitmap(byte[] data)
			: base(0, 0)
		{
			if (data == null)
			{
				return;
			}
			using SKBitmap decoded = SKBitmap.Decode(data);
			if (decoded != null)
			{
				width = decoded.Width;
				height = decoded.Height;
				pixels = decoded.Bytes;
				RawFormat = ImageFormat.Png;
			}
		}

		private static byte[] LoadBytes(string filename) => File.ReadAllBytes(filename);

		private static byte[] LoadStream(Stream stream)
		{
			using MemoryStream memory = new MemoryStream();
			stream.CopyTo(memory);
			return memory.ToArray();
		}

		public static new Bitmap FromStream(Stream stream) => new Bitmap(LoadStream(stream));

		public static new Bitmap FromStream(Stream stream, bool useEmbeddedColorManagement) => FromStream(stream);

		public static new Bitmap FromFile(string filename) => new Bitmap(filename);

		public void SetResolution(float xDpi, float yDpi)
		{
			HorizontalResolution = xDpi;
			VerticalResolution = yDpi;
		}

		public void MakeTransparent()
		{
			MakeTransparent(Color.White);
		}

		public void MakeTransparent(Color transparentColor)
		{
		}

		public Color GetPixel(int x, int y)
		{
			if (pixels != null && x >= 0 && y >= 0 && x < width && y < height)
			{
				int offset = (y * width + x) * 4;
				if (offset + 3 < pixels.Length)
				{
					return Color.FromArgb(pixels[offset + 3], pixels[offset + 2], pixels[offset + 1], pixels[offset]);
				}
			}
			return Color.Empty;
		}

		public void SetPixel(int x, int y, Color color)
		{
		}

		public Bitmap Clone(RectangleF rect, PixelFormat format)
		{
			Bitmap clone = new Bitmap(Math.Max(1, (int)Math.Ceiling(rect.Width)), Math.Max(1, (int)Math.Ceiling(rect.Height)), format);
			clone.HorizontalResolution = HorizontalResolution;
			clone.VerticalResolution = VerticalResolution;
			clone.RawFormat = RawFormat;
			return clone;
		}

		public Bitmap Clone(Rectangle rect, PixelFormat format) => Clone(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height), format);

		public BitmapData LockBits(Rectangle rect, ImageLockMode flags, PixelFormat format)
		{
			return new BitmapData
			{
				Width = rect.Width,
				Height = rect.Height,
				PixelFormat = format,
				Stride = rect.Width * 4,
				Scan0 = IntPtr.Zero
			};
		}

		public void UnlockBits(BitmapData bitmapdata)
		{
		}

		public IntPtr GetHbitmap()
		{
			return IntPtr.Zero;
		}

		public IntPtr GetHbitmap(Color background)
		{
			return IntPtr.Zero;
		}

		public void SaveAdd(EncoderParameters encoderParams)
		{
		}

		public void SaveAdd(Image image, EncoderParameters encoderParams)
		{
		}

		public void SetResolution(float xDpi, float yDpi, bool dummy)
		{
			SetResolution(xDpi, yDpi);
		}

		internal static void SaveToStream(Image image, Stream stream, ImageFormat format)
		{
			if (image is Bitmap bitmap && bitmap.pixels != null && bitmap.width > 0 && bitmap.height > 0)
			{
				SKImageInfo info = new SKImageInfo(bitmap.width, bitmap.height, SKColorType.Bgra8888, SKAlphaType.Premul);
				using SKBitmap skBitmap = new SKBitmap(info);
				Marshal.Copy(bitmap.pixels, 0, skBitmap.GetPixels(), Math.Min(bitmap.pixels.Length, info.BytesSize));
				using SKImage skImage = SKImage.FromBitmap(skBitmap);
				SKEncodedImageFormat skFormat = format == ImageFormat.Jpeg ? SKEncodedImageFormat.Jpeg : SKEncodedImageFormat.Png;
				using SKData data = skImage.Encode(skFormat, 90);
				if (data != null)
				{
					data.SaveTo(stream);
					return;
				}
			}
			// Empty placeholder image: emit a minimal transparent PNG so callers never get an empty stream.
			using SKBitmap placeholder = new SKBitmap(Math.Max(1, image?.Width ?? 1), Math.Max(1, image?.Height ?? 1));
			using SKImage placeholderImage = SKImage.FromBitmap(placeholder);
			using SKData placeholderData = placeholderImage.Encode(SKEncodedImageFormat.Png, 100);
			placeholderData?.SaveTo(stream);
		}
	}
}

namespace System.Drawing.Imaging
{
	public enum PixelFormat
	{
		Format1bppIndexed = 1985,
		Format4bppIndexed = 1026,
		Format8bppIndexed = 1986,
		Format24bppRgb = 137224,
		Format32bppArgb = 2498570,
		Format32bppPArgb = 925707,
		Format32bppRgb = 139273,
		Format48bppRgb = 1060876,
		Format64bppArgb = 3423786,
		Format64bppPArgb = 1851406
	}

	public enum ImageLockMode
	{
		ReadOnly = 1,
		WriteOnly = 2,
		ReadWrite = 3,
		UserInputBuffer = 4
	}

	public sealed class ImageFormat
	{
		public Guid Guid { get; }

		internal ImageFormat(string guid)
		{
			Guid = new Guid(guid);
		}

		public static ImageFormat MemoryBmp { get; } = new ImageFormat("b96b3caa-0728-11d3-9d7b-0000f81ef32e");
		public static ImageFormat Bmp { get; } = new ImageFormat("b96b3cab-0728-11d3-9d7b-0000f81ef32e");
		public static ImageFormat Emf { get; } = new ImageFormat("b96b3cac-0728-11d3-9d7b-0000f81ef32e");
		public static ImageFormat Wmf { get; } = new ImageFormat("b96b3cad-0728-11d3-9d7b-0000f81ef32e");
		public static ImageFormat Jpeg { get; } = new ImageFormat("b96b3cae-0728-11d3-9d7b-0000f81ef32e");
		public static ImageFormat Png { get; } = new ImageFormat("b96b3caf-0728-11d3-9d7b-0000f81ef32e");
		public static ImageFormat Gif { get; } = new ImageFormat("b96b3cb0-0728-11d3-9d7b-0000f81ef32e");
		public static ImageFormat Tiff { get; } = new ImageFormat("b96b3cb1-0728-11d3-9d7b-0000f81ef32e");
		public static ImageFormat Icon { get; } = new ImageFormat("b96b3cb2-0728-11d3-9d7b-0000f81ef32e");
		public static ImageFormat Exif { get; } = new ImageFormat("b96b3cb1-0728-11d3-9d7b-0000f81ef32e");

		public override bool Equals(object obj) => obj is ImageFormat other && Guid == other.Guid;

		public override int GetHashCode() => Guid.GetHashCode();

		public override string ToString()
		{
			if (Guid == Png.Guid) return "Png";
			if (Guid == Jpeg.Guid) return "Jpeg";
			if (Guid == Bmp.Guid) return "Bmp";
			if (Guid == Gif.Guid) return "Gif";
			if (Guid == Tiff.Guid) return "Tiff";
			return "MemoryBmp";
		}
	}

	public sealed class ImageFormatConverter : TypeConverter
	{
		public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

		public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
		{
			if (value is string text)
			{
				return ConvertFromString(text);
			}
			return base.ConvertFrom(context, culture, value);
		}

		public object ConvertFromString(string text)
		{
			return (text ?? string.Empty).Trim().ToLowerInvariant() switch
			{
				"bmp" => ImageFormat.Bmp,
				"gif" => ImageFormat.Gif,
				"jpg" or "jpeg" => ImageFormat.Jpeg,
				"png" => ImageFormat.Png,
				"tif" or "tiff" => ImageFormat.Tiff,
				"emf" => ImageFormat.Emf,
				"wmf" => ImageFormat.Wmf,
				_ => ImageFormat.Png
			};
		}

		public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
		{
			if (destinationType == typeof(string) && value is ImageFormat format)
			{
				return format.ToString();
			}
			return base.ConvertTo(context, culture, value, destinationType);
		}
	}

	public enum ColorAdjustType
	{
		Default = 0,
		Bitmap = 1,
		Brush = 2,
		Pen = 3,
		Text = 4,
		Count = 5,
		Any = 6
	}

	public enum ColorMatrixFlag
	{
		Default = 0,
		SkipGrays = 1,
		AltGrays = 2
	}

	public sealed class ColorMatrix
	{
		private readonly float[,] values = new float[5, 5];

		public ColorMatrix()
		{
			values[0, 0] = 1f;
			values[1, 1] = 1f;
			values[2, 2] = 1f;
			values[3, 3] = 1f;
			values[4, 4] = 1f;
		}

		public ColorMatrix(float[][] matrix)
		{
			values[0, 0] = values[1, 1] = values[2, 2] = values[3, 3] = values[4, 4] = 1f;
			if (matrix != null)
			{
				for (int row = 0; row < Math.Min(5, matrix.Length); row++)
				{
					for (int col = 0; col < Math.Min(5, matrix[row]?.Length ?? 0); col++)
					{
						values[row, col] = matrix[row][col];
					}
				}
			}
		}

		public float this[int row, int col] { get => values[row, col]; set => values[row, col] = value; }
		public float[,] Matrix => values;
		public float Matrix00 { get => values[0, 0]; set => values[0, 0] = value; }
		public float Matrix01 { get => values[0, 1]; set => values[0, 1] = value; }
		public float Matrix02 { get => values[0, 2]; set => values[0, 2] = value; }
		public float Matrix03 { get => values[0, 3]; set => values[0, 3] = value; }
		public float Matrix04 { get => values[0, 4]; set => values[0, 4] = value; }
		public float Matrix10 { get => values[1, 0]; set => values[1, 0] = value; }
		public float Matrix11 { get => values[1, 1]; set => values[1, 1] = value; }
		public float Matrix12 { get => values[1, 2]; set => values[1, 2] = value; }
		public float Matrix13 { get => values[1, 3]; set => values[1, 3] = value; }
		public float Matrix14 { get => values[1, 4]; set => values[1, 4] = value; }
		public float Matrix20 { get => values[2, 0]; set => values[2, 0] = value; }
		public float Matrix21 { get => values[2, 1]; set => values[2, 1] = value; }
		public float Matrix22 { get => values[2, 2]; set => values[2, 2] = value; }
		public float Matrix23 { get => values[2, 3]; set => values[2, 3] = value; }
		public float Matrix24 { get => values[2, 4]; set => values[2, 4] = value; }
		public float Matrix30 { get => values[3, 0]; set => values[3, 0] = value; }
		public float Matrix31 { get => values[3, 1]; set => values[3, 1] = value; }
		public float Matrix32 { get => values[3, 2]; set => values[3, 2] = value; }
		public float Matrix33 { get => values[3, 3]; set => values[3, 3] = value; }
		public float Matrix34 { get => values[3, 4]; set => values[3, 4] = value; }
		public float Matrix40 { get => values[4, 0]; set => values[4, 0] = value; }
		public float Matrix41 { get => values[4, 1]; set => values[4, 1] = value; }
		public float Matrix42 { get => values[4, 2]; set => values[4, 2] = value; }
		public float Matrix43 { get => values[4, 3]; set => values[4, 3] = value; }
		public float Matrix44 { get => values[4, 4]; set => values[4, 4] = value; }
	}

	public sealed class ImageAttributes : IDisposable, ICloneable
	{
		public ColorMatrix ColorMatrix { get; private set; }
		public WrapMode WrapMode { get; private set; }

		public ImageAttributes()
		{
		}

		public ImageAttributes(ColorAdjustType type)
		{
		}

		public void SetColorMatrix(ColorMatrix newColorMatrix)
		{
			ColorMatrix = newColorMatrix;
		}

		public void SetColorMatrix(ColorMatrix newColorMatrix, ColorMatrixFlag flags)
		{
			ColorMatrix = newColorMatrix;
		}

		public void SetColorMatrix(ColorMatrix newColorMatrix, ColorMatrixFlag mode, ColorAdjustType type)
		{
			ColorMatrix = newColorMatrix;
		}

		public void ClearColorMatrix()
		{
			ColorMatrix = null;
		}

		public void ClearColorMatrix(ColorAdjustType type)
		{
			ColorMatrix = null;
		}

		public void SetWrapMode(WrapMode mode)
		{
			WrapMode = mode;
		}

		public void SetWrapMode(WrapMode mode, Color color)
		{
			WrapMode = mode;
		}

		public void SetWrapMode(WrapMode mode, Color color, bool clamp)
		{
			WrapMode = mode;
		}

		public void SetRemapTable(ColorMap[] map)
		{
		}

		public void SetRemapTable(ColorMap[] map, ColorAdjustType type)
		{
		}

		public void SetColorKey(Color colorLow, Color colorHigh)
		{
		}

		public void SetColorKey(Color colorLow, Color colorHigh, ColorAdjustType type)
		{
		}

		public void ClearColorKey()
		{
		}

		public void SetGamma(float gamma)
		{
		}

		public void SetGamma(float gamma, ColorAdjustType type)
		{
		}

		public void SetThreshold(float threshold)
		{
		}

		public void SetThreshold(float threshold, ColorAdjustType type)
		{
		}

		public void SetOutputChannel(ColorChannelFlag flags)
		{
		}

		public void SetOutputChannel(ColorChannelFlag flags, ColorAdjustType type)
		{
		}

		public ImageAttributes Clone()
		{
			return new ImageAttributes
			{
				ColorMatrix = ColorMatrix,
				WrapMode = WrapMode
			};
		}

		object ICloneable.Clone() => Clone();

		public void Dispose()
		{
		}
	}

	public sealed class ColorMap
	{
		public Color OldColor { get; set; }
		public Color NewColor { get; set; }
	}

	public enum ColorChannelFlag
	{
		Red = 0,
		Green = 1,
		Blue = 2
	}

	[StructLayout(LayoutKind.Sequential)]
	public sealed class BitmapData
	{
		public int Width;
		public int Height;
		public int Stride;
		public PixelFormat PixelFormat;
		public IntPtr Scan0;
		public IntPtr Reserved;
	}

	public sealed class Encoder
	{
		public Guid Guid { get; }

		public Encoder(Guid guid)
		{
			Guid = guid;
		}

		public static Encoder Quality { get; } = new Encoder(new Guid("1d5be4b5-fa4a-452d-9cdd-5db35105e7eb"));
		public static Encoder Compression { get; } = new Encoder(new Guid("e09d739d-ccd4-44ee-8eba-3fbf8be4fc58"));
		public static Encoder ColorDepth { get; } = new Encoder(new Guid("66087055-ad66-4c7c-9a18-38a2310b8337"));
		public static Encoder ScanMethod { get; } = new Encoder(new Guid("3a4e2661-3109-4e56-8536-42c570537727"));
		public static Encoder Version { get; } = new Encoder(new Guid("24d18c76-814a-41a4-bf53-1c219cccf797"));
		public static Encoder RenderMethod { get; } = new Encoder(new Guid("6d42c53a-229a-4825-8bb7-5c99e2b9a8b8"));
		public static Encoder SaveFlag { get; } = new Encoder(new Guid("292266fc-2b8b-4b3a-9c2c-4a9b0c9c9b6b"));
		public static Encoder Transformation { get; } = new Encoder(new Guid("8d0eb2d1-a58e-4ea8-aa14-108074b7b6f9"));
		public static Encoder LuminanceTable { get; } = new Encoder(new Guid("edb78d91-b509-4905-b79c-8d9776b84f6f"));
		public static Encoder ChrominanceTable { get; } = new Encoder(new Guid("f2cc12a6-2406-4e42-93b3-001a44c940d1"));
	}

	public sealed class EncoderParameter : IDisposable
	{
		public Encoder Encoder { get; set; }
		public long Value { get; set; }
		public int NumberOfValues { get; set; }

		public EncoderParameter(Encoder encoder, long value)
		{
			Encoder = encoder;
			Value = value;
			NumberOfValues = 1;
		}

		public EncoderParameter(Encoder encoder, int value)
			: this(encoder, (long)value)
		{
		}

		public EncoderParameter(Encoder encoder, byte[] value)
		{
			Encoder = encoder;
		}

		public void Dispose()
		{
		}
	}

	public sealed class EncoderParameters : IDisposable
	{
		public EncoderParameter[] Param { get; set; }

		public EncoderParameters()
		{
			Param = new EncoderParameter[1];
		}

		public EncoderParameters(int count)
		{
			Param = new EncoderParameter[Math.Max(1, count)];
		}

		public void Dispose()
		{
		}
	}

	public sealed class ImageCodecInfo
	{
		public Guid Clsid { get; set; }
		public Guid FormatID { get; set; }
		public string CodecName { get; set; }
		public string DllName { get; set; }
		public string FormatDescription { get; set; }
		public string FilenameExtension { get; set; }
		public string MimeType { get; set; }

		public static ImageCodecInfo[] GetImageEncoders()
		{
			return new[]
			{
				new ImageCodecInfo { MimeType = "image/png", CodecName = "PNG", FilenameExtension = "*.png" },
				new ImageCodecInfo { MimeType = "image/jpeg", CodecName = "JPEG", FilenameExtension = "*.jpg" },
				new ImageCodecInfo { MimeType = "image/bmp", CodecName = "BMP", FilenameExtension = "*.bmp" },
				new ImageCodecInfo { MimeType = "image/gif", CodecName = "GIF", FilenameExtension = "*.gif" },
				new ImageCodecInfo { MimeType = "image/tiff", CodecName = "TIFF", FilenameExtension = "*.tif" }
			};
		}

		public static ImageCodecInfo[] GetImageDecoders() => GetImageEncoders();
	}

	public sealed class PropertyItem
	{
		public int Id { get; set; }
		public short Len { get; set; }
		public short Type { get; set; }
		public byte[] Value { get; set; }
	}

	public enum EmfType
	{
		EmfOnly = 3,
		EmfPlusOnly = 4,
		EmfPlusDual = 5
	}
}

namespace System.Drawing
{
	public enum RotateFlipType
	{
		RotateNoneFlipNone = 0,
		Rotate90FlipNone = 1,
		Rotate180FlipNone = 2,
		Rotate270FlipNone = 3,
		RotateNoneFlipX = 4,
		Rotate90FlipX = 5,
		Rotate180FlipX = 6,
		Rotate270FlipX = 7
	}
}
