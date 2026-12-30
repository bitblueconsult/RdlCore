using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace System.Drawing
{
	public sealed class Graphics : IDisposable, ICloneable
	{
		private Region clip = new Region();
		private Matrix transform = new Matrix();

		public Region Clip { get => clip; set => clip = value ?? new Region(); }
		public Matrix Transform { get => transform; set => transform = value ?? new Matrix(); }
		public SmoothingMode SmoothingMode { get; set; }
		public TextRenderingHint TextRenderingHint { get; set; }
		public CompositingQuality CompositingQuality { get; set; }
		public CompositingMode CompositingMode { get; set; }
		public InterpolationMode InterpolationMode { get; set; }
		public PixelOffsetMode PixelOffsetMode { get; set; }
		public GraphicsUnit PageUnit { get; set; } = GraphicsUnit.Pixel;
		public float PageScale { get; set; } = 1f;
		public float DpiX { get; set; } = 96f;
		public float DpiY { get; set; } = 96f;
		public bool IsClipEmpty => clip == null || clip.IsEmpty(this);
		public bool IsVisibleClipEmpty => IsClipEmpty;
		public Region VisibleClipBoundsRegion => clip;
		public RectangleF VisibleClipBounds => clip?.GetBounds(this) ?? RectangleF.Empty;

		private Graphics()
		{
		}

		public static Graphics FromImage(Image image)
		{
			return new Graphics
			{
				DpiX = image?.HorizontalResolution ?? 96f,
				DpiY = image?.VerticalResolution ?? 96f
			};
		}

		public static Graphics FromHdc(IntPtr hdc) => new Graphics();

		public static Graphics FromHwnd(IntPtr hwnd) => new Graphics();

		public Graphics Clone() => new Graphics
		{
			clip = clip?.Clone() ?? new Region(),
			transform = transform?.Clone() ?? new Matrix(),
			SmoothingMode = SmoothingMode,
			TextRenderingHint = TextRenderingHint,
			CompositingQuality = CompositingQuality,
			InterpolationMode = InterpolationMode,
			PixelOffsetMode = PixelOffsetMode,
			PageUnit = PageUnit,
			DpiX = DpiX,
			DpiY = DpiY
		};

		object ICloneable.Clone() => Clone();

		public void Dispose()
		{
		}

		public void Flush()
		{
		}

		public void Clear(Color color)
		{
		}

		public GraphicsState Save() => new GraphicsState();

		public void Restore(GraphicsState gstate)
		{
		}

		public void ResetClip() => clip = new Region();

		public void SetClip(RectangleF rect) => clip = new Region(rect);

		public void SetClip(Rectangle rect) => SetClip(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height));

		public void SetClip(GraphicsPath path, CombineMode combineMode) => clip = new Region(path);

		public void SetClip(RectangleF rect, CombineMode combineMode) => clip = new Region(rect);

		public void SetClip(Region region, CombineMode combineMode) => clip = region?.Clone() ?? new Region();

		public void ExcludeClip(Rectangle rect)
		{
		}

		public void ExcludeClip(Region region)
		{
		}

		public void IntersectClip(Rectangle rect)
		{
		}

		public void IntersectClip(Region region)
		{
		}

		public void ResetTransform() => transform = new Matrix();

		public void TranslateTransform(float dx, float dy) => TranslateTransform(dx, dy, MatrixOrder.Prepend);

		public void TranslateTransform(float dx, float dy, MatrixOrder order) => transform.Translate(dx, dy, order);

		public void RotateTransform(float angle) => RotateTransform(angle, MatrixOrder.Prepend);

		public void RotateTransform(float angle, MatrixOrder order) => transform.Rotate(angle, order);

		public void ScaleTransform(float sx, float sy) => ScaleTransform(sx, sy, MatrixOrder.Prepend);

		public void ScaleTransform(float sx, float sy, MatrixOrder order) => transform.Scale(sx, sy, order);

		public void MultiplyTransform(Matrix matrix) => MultiplyTransform(matrix, MatrixOrder.Prepend);

		public void MultiplyTransform(Matrix matrix, MatrixOrder order) => transform.Multiply(matrix, order);

		public PointF[] TransformPoints(PointF[] pts) => pts;

		public void DrawLine(Pen pen, float x1, float y1, float x2, float y2) { }
		public void DrawLine(Pen pen, PointF pt1, PointF pt2) { }
		public void DrawLine(Pen pen, int x1, int y1, int x2, int y2) { }
		public void DrawLine(Pen pen, Point pt1, Point pt2) { }
		public void DrawLines(Pen pen, PointF[] points) { }
		public void DrawLines(Pen pen, Point[] points) { }
		public void DrawRectangle(Pen pen, float x, float y, float width, float height) { }
		public void DrawRectangle(Pen pen, int x, int y, int width, int height) { }
		public void DrawRectangle(Pen pen, Rectangle rect) { }
		public void DrawRectangle(Pen pen, RectangleF rect) { }
		public void DrawRectangles(Pen pen, Rectangle[] rects) { }
		public void DrawRectangles(Pen pen, RectangleF[] rects) { }
		public void FillRectangle(Brush brush, float x, float y, float width, float height) { }
		public void FillRectangle(Brush brush, int x, int y, int width, int height) { }
		public void FillRectangle(Brush brush, Rectangle rect) { }
		public void FillRectangle(Brush brush, RectangleF rect) { }
		public void FillRectangles(Brush brush, Rectangle[] rects) { }
		public void FillRectangles(Brush brush, RectangleF[] rects) { }
		public void DrawEllipse(Pen pen, float x, float y, float width, float height) { }
		public void DrawEllipse(Pen pen, Rectangle rect) { }
		public void DrawEllipse(Pen pen, RectangleF rect) { }
		public void FillEllipse(Brush brush, float x, float y, float width, float height) { }
		public void FillEllipse(Brush brush, Rectangle rect) { }
		public void FillEllipse(Brush brush, RectangleF rect) { }
		public void DrawPath(Pen pen, GraphicsPath path) { }
		public void FillPath(Brush brush, GraphicsPath path) { }
		public void DrawPolygon(Pen pen, PointF[] points) { }
		public void DrawPolygon(Pen pen, Point[] points) { }
		public void FillPolygon(Brush brush, PointF[] points) { }
		public void FillPolygon(Brush brush, Point[] points) { }
		public void DrawPie(Pen pen, float x, float y, float width, float height, float startAngle, float sweepAngle) { }
		public void DrawPie(Pen pen, RectangleF rect, float startAngle, float sweepAngle) => DrawPie(pen, rect.X, rect.Y, rect.Width, rect.Height, startAngle, sweepAngle);
		public void FillPie(Brush brush, float x, float y, float width, float height, float startAngle, float sweepAngle) { }
		public void FillPie(Brush brush, Rectangle rect, float startAngle, float sweepAngle) { }
		public void DrawArc(Pen pen, float x, float y, float width, float height, float startAngle, float sweepAngle) { }
		public void DrawArc(Pen pen, RectangleF rect, float startAngle, float sweepAngle) => DrawArc(pen, rect.X, rect.Y, rect.Width, rect.Height, startAngle, sweepAngle);
		public void DrawCurve(Pen pen, PointF[] points) { }
		public void DrawCurve(Pen pen, PointF[] points, float tension) { }
		public void DrawCurve(Pen pen, PointF[] points, int offset, int numberOfSegments) { }
		public void DrawCurve(Pen pen, PointF[] points, int offset, int numberOfSegments, float tension) { }
		public void DrawBezier(Pen pen, PointF pt1, PointF pt2, PointF pt3, PointF pt4) { }
		public void FillRegion(Brush brush, Region region) { }
		public void DrawIcon(Icon icon, int x, int y) { }
		public void DrawIcon(Icon icon, Rectangle targetRect) { }
		public void DrawIconUnstretched(Icon icon, Rectangle targetRect) { }
		public void DrawImage(Image image, PointF point) { }
		public void DrawImage(Image image, float x, float y) { }
		public void DrawImage(Image image, int x, int y) { }
		public void DrawImage(Image image, Point point) { }
		public void DrawImage(Image image, PointF[] destPoints) { }
		public void DrawImage(Image image, Point[] destPoints) { }
		public void DrawImage(Image image, RectangleF rect) { }
		public void DrawImage(Image image, Rectangle rect) { }
		public void DrawImage(Image image, RectangleF destRect, RectangleF srcRect, GraphicsUnit srcUnit) { }
		public void DrawImage(Image image, Rectangle destRect, Rectangle srcRect, GraphicsUnit srcUnit) { }
		public void DrawImage(Image image, Rectangle destRect, float srcX, float srcY, float srcWidth, float srcHeight, GraphicsUnit srcUnit) { }
		public void DrawImage(Image image, Rectangle destRect, int srcX, int srcY, int srcWidth, int srcHeight, GraphicsUnit srcUnit) { }
		public void DrawImage(Image image, Rectangle destRect, float srcX, float srcY, float srcWidth, float srcHeight, GraphicsUnit srcUnit, ImageAttributes imageAttr) { }
		public void DrawImage(Image image, Rectangle destRect, int srcX, int srcY, int srcWidth, int srcHeight, GraphicsUnit srcUnit, ImageAttributes imageAttr) { }
		public void DrawImage(Image image, PointF[] destPoints, RectangleF srcRect, GraphicsUnit srcUnit) { }
		public void DrawImage(Image image, PointF[] destPoints, RectangleF srcRect, GraphicsUnit srcUnit, ImageAttributes imageAttr, bool dummy) { }
		public void DrawImage(Image image, PointF[] destPoints, RectangleF srcRect, GraphicsUnit srcUnit, ImageAttributes imageAttr) { }
		public void DrawImage(Image image, PointF[] destPoints, RectangleF srcRect, GraphicsUnit srcUnit, ImageAttributes imageAttr, GraphicsDrawImageAbort callback) { }
		public void DrawImage(Image image, PointF[] destPoints, RectangleF srcRect, GraphicsUnit srcUnit, ImageAttributes imageAttr, GraphicsDrawImageAbort callback, int callbackData) { }
		public void DrawImage(Image image, Rectangle destRect, float srcX, float srcY, float srcWidth, float srcHeight, GraphicsUnit srcUnit, ImageAttributes imageAttr, GraphicsDrawImageAbort callback) { }
		public void DrawImageUnscaled(Image image, int x, int y) { }
		public void DrawImageUnscaled(Image image, Point point) { }
		public void DrawImageUnscaled(Image image, int x, int y, int width, int height) { }
		public void DrawImageUnscaled(Image image, Rectangle rect) { }

		public void DrawString(string s, Font font, Brush brush, float x, float y) { }
		public void DrawString(string s, Font font, Brush brush, PointF point) { }
		public void DrawString(string s, Font font, Brush brush, RectangleF layoutRectangle) { }
		public void DrawString(string s, Font font, Brush brush, RectangleF layoutRectangle, StringFormat format) { }
		public void DrawString(string s, Font font, Brush brush, PointF point, StringFormat format) { }
		public void DrawString(string s, Font font, Brush brush, Rectangle rect) { }
		public void DrawString(string s, Font font, Brush brush, int x, int y) { }

		public SizeF MeasureString(string text, Font font)
		{
			return new SizeF((text?.Length ?? 0) * font.Size * 0.55f, font.Height);
		}

		public SizeF MeasureString(string text, Font font, SizeF layoutArea) => MeasureString(text, font);

		public SizeF MeasureString(string text, Font font, int width) => MeasureString(text, font);

		public SizeF MeasureString(string text, Font font, int width, StringFormat stringFormat) => MeasureString(text, font);

		public void AddMetafileComment(byte[] data) { }

		public SizeF MeasureString(string text, Font font, PointF origin, StringFormat stringFormat) => MeasureString(text, font);

		public SizeF MeasureString(string text, Font font, SizeF layoutArea, StringFormat stringFormat) => MeasureString(text, font);

		public SizeF MeasureString(string text, Font font, SizeF layoutArea, StringFormat stringFormat, out int charactersFitted, out int linesFilled)
		{
			charactersFitted = text?.Length ?? 0;
			linesFilled = 1;
			return MeasureString(text, font);
		}

		public SizeF MeasureString(string text, Font font, RectangleF layoutArea, StringFormat stringFormat, out int charactersFitted, out int linesFilled)
		{
			return MeasureString(text, font, new SizeF(layoutArea.Width, layoutArea.Height), stringFormat, out charactersFitted, out linesFilled);
		}

		public Region[] MeasureCharacterRanges(string text, Font font, RectangleF layoutRect, StringFormat stringFormat) => Array.Empty<Region>();

		public RectangleF MeasureString(string text, Font font, PointF origin, StringFormat stringFormat, out int charactersFitted, out int linesFilled)
		{
			charactersFitted = text?.Length ?? 0;
			linesFilled = 1;
			SizeF size = MeasureString(text, font);
			return new RectangleF(origin.X, origin.Y, size.Width, size.Height);
		}

		public RectangleF ClipBounds => VisibleClipBounds;

		public IntPtr GetHdc() => IntPtr.Zero;

		public void ReleaseHdc()
		{
		}

		public void ReleaseHdc(IntPtr hdc)
		{
		}

		public void ReleaseHdcInternal(IntPtr hdc)
		{
		}

		public void GetClip(Region region)
		{
		}

		public void ExcludeClip(RectangleF rect)
		{
		}

		public void SetClip(Graphics g)
		{
		}

		public void SetClip(Graphics g, CombineMode combineMode)
		{
		}

		public void DrawImageUnscaledAndClipped(Image image, Rectangle rect)
		{
		}

		public sealed class State
		{
		}
	}

	public sealed class Icon : IDisposable, ICloneable
	{
		public Size Size { get; } = new Size(16, 16);
		public int Width => Size.Width;
		public int Height => Size.Height;

		public Icon(Stream stream)
		{
		}

		public Icon(string fileName)
		{
		}

		public Icon(Icon original, Size size)
		{
			Size = size;
		}

		public Icon(Icon original, int width, int height)
			: this(original, new Size(width, height))
		{
		}

		public Icon Clone() => new Icon(this, Size);

		object ICloneable.Clone() => Clone();

		public void Dispose()
		{
		}

		public Bitmap ToBitmap() => new Bitmap(Width, Height);
	}
}

namespace System.Drawing.Printing
{
	[Serializable]
	public class Margins : ICloneable
	{
		public int Left { get; set; }
		public int Right { get; set; }
		public int Top { get; set; }
		public int Bottom { get; set; }

		public Margins()
		{
		}

		public Margins(int left, int right, int top, int bottom)
		{
			Left = left;
			Right = right;
			Top = top;
			Bottom = bottom;
		}

		public object Clone() => MemberwiseClone();

		public override bool Equals(object obj) => obj is Margins other && Left == other.Left && Right == other.Right && Top == other.Top && Bottom == other.Bottom;

		public override int GetHashCode() => HashCode.Combine(Left, Right, Top, Bottom);
	}

	public enum PaperKind
	{
		Custom = 0,
		Letter = 1,
		Legal = 5,
		A4 = 9,
		A3 = 8,
		A5 = 11,
		Ledger = 4,
		Statement = 6,
		Tabloid = 3,
		Executive = 7
	}

	public class PaperSize
	{
		public string PaperName { get; set; }
		public int Width { get; set; }
		public int Height { get; set; }
		public PaperKind Kind { get; set; }
		public int RawKind { get; set; }

		public PaperSize()
		{
		}

		public PaperSize(string name, int width, int height)
		{
			PaperName = name;
			Width = width;
			Height = height;
		}
	}

	public class PrinterSettings
	{
		public bool IsValid { get; set; }
		public PrinterSettings.PaperSizeCollection PaperSizes { get; } = new PrinterSettings.PaperSizeCollection();

		public string PrinterName { get; set; }
		public bool SupportsColor { get; set; } = true;
		public PrinterResolution DefaultPageSettingsResolution { get; set; } = new PrinterResolution();

		public class PaperSizeCollection : List<PaperSize>
		{
		}
	}

	public enum PaperSourceKind
	{
		Upper = 0,
		Lower = 1,
		Middle = 2,
		Manual = 3,
		Envelope = 4,
		ManualFeed = 5,
		AutomaticFeed = 6,
		TractorFeed = 7,
		SmallFormat = 8,
		LargeFormat = 9,
		Custom = 257
	}

	public class PaperSource
	{
		public string SourceName { get; set; }
		public PaperSourceKind Kind { get; set; }
		public int RawKind { get; set; }
	}

	public enum PrinterResolutionKind
	{
		Custom = 0,
		Draft = -1,
		Low = -2,
		Medium = -3,
		High = -4
	}

	public class PrinterResolution
	{
		public PrinterResolutionKind Kind { get; set; }
		public int X { get; set; }
		public int Y { get; set; }
	}

	public class PageSettings : ICloneable
	{
		public PaperSize PaperSize { get; set; } = new PaperSize();
		public PaperSource PaperSource { get; set; } = new PaperSource();
		public PrinterResolution PrinterResolution { get; set; } = new PrinterResolution();
		public Margins Margins { get; set; } = new Margins();
		public bool Landscape { get; set; }
		public PrinterSettings PrinterSettings { get; set; } = new PrinterSettings();
		public bool Color { get; set; }
		public float HardMarginX { get; set; }
		public float HardMarginY { get; set; }

		public object Clone() => MemberwiseClone();
	}
}
