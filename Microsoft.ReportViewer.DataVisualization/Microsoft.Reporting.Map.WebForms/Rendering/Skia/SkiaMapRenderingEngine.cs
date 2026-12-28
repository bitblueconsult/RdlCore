using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using Microsoft.Reporting.Map.WebForms.Rendering.Skia;
using Microsoft.Reporting.Rendering;
using SkiaSharp;

namespace Microsoft.Reporting.Map.WebForms.Rendering.Skia
{
	internal sealed class SkiaMapRenderingEngine : IMapRenderingEngine
	{
		private SKCanvas canvas;
		private float dpi = 96f;
		private SmoothingMode smoothingMode;
		private TextRenderingHint textRenderingHint;

		internal void BindSurface(SKCanvas surfaceCanvas, float surfaceDpi)
		{
			canvas = surfaceCanvas;
			dpi = surfaceDpi > 0f ? surfaceDpi : 96f;
		}

		private SKCanvas Canvas => canvas ?? throw new InvalidOperationException("Skia Map rendering engine is not bound to a surface.");

		private static SKPaint Native(IPen pen) => ((SkiaPen)pen).NativePaint;

		private static SKPaint Native(IBrush brush) => brush switch
		{
			SkiaSolidBrush b => b.NativePaint,
			SkiaTextureBrush b => b.NativePaint,
			SkiaLinearGradientBrush b => b.NativePaint,
			SkiaPathGradientBrush b => b.NativePaint,
			SkiaHatchBrush b => b.NativePaint,
			_ => throw new NotSupportedException($"Unrecognized IBrush implementation: {brush?.GetType().Name ?? "<null>"}"),
		};

		private SKFont Native(IChartFont font) => ((SkiaChartFont)font).GetNativeFont(dpi);

		private static SKPath Native(IGraphicsPath path) => ((SkiaGraphicsPath)path).NativePath;

		public Matrix Transform
		{
			get => throw new NotSupportedException("Use Transform3x2 on the Skia Map backend.");
			set => throw new NotSupportedException("Use Transform3x2 on the Skia Map backend.");
		}

		public System.Numerics.Matrix3x2 Transform3x2
		{
			get
			{
				SKMatrix m = Canvas.TotalMatrix;
				return new System.Numerics.Matrix3x2(m.ScaleX, m.SkewY, m.SkewX, m.ScaleY, m.TransX, m.TransY);
			}
			set
			{
				Canvas.SetMatrix(new SKMatrix(value.M11, value.M21, value.M31, value.M12, value.M22, value.M32, 0, 0, 1));
			}
		}

		public SmoothingMode SmoothingMode { get => smoothingMode; set => smoothingMode = value; }

		public TextRenderingHint TextRenderingHint { get => textRenderingHint; set => textRenderingHint = value; }

		public CompositingQuality CompositingQuality { get; set; }

		public InterpolationMode InterpolationMode { get; set; }

		public Region Clip
		{
			get => throw new NotSupportedException("Region clipping is not supported on the Skia Map backend.");
			set => throw new NotSupportedException("Region clipping is not supported on the Skia Map backend.");
		}

		public Graphics Graphics
		{
			get => null;
			set
			{
				if (value != null)
				{
					throw new NotSupportedException("The Skia Map backend does not support a System.Drawing.Graphics target.");
				}
			}
		}

		public bool IsClipEmpty => Canvas.LocalClipBounds.IsEmpty;

		// --- Interface-typed drawing surface (Milestone C/D) ---

		public void DrawLine(IPen pen, PointF pt1, PointF pt2) =>
			Canvas.DrawLine(SkiaConvert.ToSKPoint(pt1), SkiaConvert.ToSKPoint(pt2), Native(pen));

		public void DrawLine(IPen pen, float x1, float y1, float x2, float y2) =>
			Canvas.DrawLine(x1, y1, x2, y2, Native(pen));

		public void DrawEllipse(IPen pen, float x, float y, float width, float height) =>
			Canvas.DrawOval(new SKRect(x, y, x + width, y + height), Native(pen));

		public void DrawCurve(IPen pen, PointF[] points, int offset, int numberOfSegments, float tension)
		{
			using SKPath path = BuildCurvePath(points, offset, numberOfSegments, tension);
			Canvas.DrawPath(path, Native(pen));
		}

		public void DrawRectangle(IPen pen, int x, int y, int width, int height) =>
			Canvas.DrawRect(new SKRect(x, y, x + width, y + height), Native(pen));

		public void DrawRectangle(IPen pen, float x, float y, float width, float height) =>
			Canvas.DrawRect(new SKRect(x, y, x + width, y + height), Native(pen));

		public void DrawPolygon(IPen pen, PointF[] points)
		{
			using SKPath path = ToClosedSKPath(points);
			Canvas.DrawPath(path, Native(pen));
		}

		public void DrawPath(IPen pen, IGraphicsPath path) => Canvas.DrawPath(Native(path), Native(pen));

		public void DrawPie(IPen pen, float x, float y, float width, float height, float startAngle, float sweepAngle) =>
			Canvas.DrawArc(new SKRect(x, y, x + width, y + height), startAngle, sweepAngle, useCenter: true, Native(pen));

		public void DrawArc(IPen pen, float x, float y, float width, float height, float startAngle, float sweepAngle) =>
			Canvas.DrawArc(new SKRect(x, y, x + width, y + height), startAngle, sweepAngle, useCenter: false, Native(pen));

		public void DrawEllipse(IPen pen, RectangleF rect) => Canvas.DrawOval(SkiaConvert.ToSKRect(rect), Native(pen));

		public void DrawLines(IPen pen, PointF[] points)
		{
			using SKPath path = new SKPath();
			path.AddPoly(Array.ConvertAll(points, SkiaConvert.ToSKPoint), close: false);
			Canvas.DrawPath(path, Native(pen));
		}

		public void FillEllipse(IBrush brush, RectangleF rect) => Canvas.DrawOval(SkiaConvert.ToSKRect(rect), Native(brush));

		public void FillPath(IBrush brush, IGraphicsPath path) => Canvas.DrawPath(Native(path), Native(brush));

		public void FillPath(IBrush brush, IGraphicsPath path, float angle, bool useBrushOffset, bool circularFill) =>
			Canvas.DrawPath(Native(path), Native(brush));

		public void FillRectangle(IBrush brush, RectangleF rect) => Canvas.DrawRect(SkiaConvert.ToSKRect(rect), Native(brush));

		public void FillRectangle(IBrush brush, float x, float y, float width, float height) =>
			Canvas.DrawRect(new SKRect(x, y, x + width, y + height), Native(brush));

		public void FillPolygon(IBrush brush, PointF[] points)
		{
			using SKPath path = ToClosedSKPath(points);
			Canvas.DrawPath(path, Native(brush));
		}

		public void FillPie(IBrush brush, float x, float y, float width, float height, float startAngle, float sweepAngle) =>
			Canvas.DrawArc(new SKRect(x, y, x + width, y + height), startAngle, sweepAngle, useCenter: true, Native(brush));

		public void DrawString(string s, IChartFont font, IBrush brush, RectangleF layoutRectangle, ITextFormat format) =>
			DrawAlignedString(s, Native(font), Native(brush), layoutRectangle, format);

		public void DrawString(string s, IChartFont font, IBrush brush, PointF point, ITextFormat format) =>
			DrawAlignedString(s, Native(font), Native(brush), new RectangleF(point.X, point.Y, 0f, 0f), format);

		public SizeF MeasureString(string text, IChartFont font, SizeF layoutArea, ITextFormat stringFormat)
		{
			SkiaTextLayout layout = LayoutText(text, Native(font), layoutArea.Width, layoutArea.Height, stringFormat);
			return new SizeF(layout.Width, layout.Height);
		}

		public SizeF MeasureString(string text, IChartFont font)
		{
			SkiaTextLayout layout = LayoutText(text, Native(font), 0f, 0f, null);
			return new SizeF(layout.Width, layout.Height);
		}

		public void DrawImage(IChartImage image, Rectangle destRect, int srcX, int srcY, int srcWidth, int srcHeight, GraphicsUnit srcUnit, IImageDrawOptions imageAttr) =>
			DrawImageCore(image, destRect, srcX, srcY, srcWidth, srcHeight, imageAttr);

		public void DrawImage(IChartImage image, Rectangle destRect, float srcX, float srcY, float srcWidth, float srcHeight, GraphicsUnit srcUnit, IImageDrawOptions imageAttrs) =>
			DrawImageCore(image, destRect, srcX, srcY, srcWidth, srcHeight, imageAttrs);

		public void DrawImage(IChartImage image, RectangleF rect) =>
			Canvas.DrawBitmap(((SkiaChartImage)image).NativeBitmap, SkiaConvert.ToSKRect(rect));

		private void DrawImageCore(IChartImage image, RectangleF destRect, float srcX, float srcY, float srcWidth, float srcHeight, IImageDrawOptions imageAttr)
		{
			SKBitmap bitmap = ((SkiaChartImage)image).NativeBitmap;
			SkiaImageDrawOptions options = imageAttr as SkiaImageDrawOptions;
			SKBitmap ownedBitmap = null;
			using SKPaint paint = new SKPaint();
			if (options != null)
			{
				if (options.TransparentColor is Color transparentColor || options.HasColorRemap)
				{
					bitmap = ownedBitmap = ApplyColorKey(bitmap, options);
				}
				if (options.HasChannelTransform)
				{
					float alpha = options.AlphaScale * options.Opacity;
					float[] matrix = new float[]
					{
						options.RedScale, 0f, 0f, 0f, 0f,
						0f, options.GreenScale, 0f, 0f, 0f,
						0f, 0f, options.BlueScale, 0f, 0f,
						0f, 0f, 0f, alpha, 0f
					};
					paint.ColorFilter = SKColorFilter.CreateColorMatrix(matrix);
				}
			}
			try
			{
				float left = Math.Max(0f, srcX);
				float top = Math.Max(0f, srcY);
				float right = Math.Min(bitmap.Width, srcX + srcWidth);
				float bottom = Math.Min(bitmap.Height, srcY + srcHeight);
				if (right <= left || bottom <= top)
				{
					return;
				}
				SKRect srcRect = new SKRect(left, top, right, bottom);
				SKRect dest = SkiaConvert.ToSKRect(destRect);
				if (srcWidth > 0f && srcHeight > 0f && (left != srcX || top != srcY || right != srcX + srcWidth || bottom != srcY + srcHeight))
				{
					float scaleX = destRect.Width / srcWidth;
					float scaleY = destRect.Height / srcHeight;
					dest = new SKRect(destRect.X + (left - srcX) * scaleX, destRect.Y + (top - srcY) * scaleY, destRect.X + (right - srcX) * scaleX, destRect.Y + (bottom - srcY) * scaleY);
				}
				Canvas.DrawBitmap(bitmap, srcRect, dest, paint);
			}
			finally
			{
				ownedBitmap?.Dispose();
			}
		}

		private static SKBitmap ApplyColorKey(SKBitmap source, SkiaImageDrawOptions options)
		{
			SKBitmap result = source.Copy();
			SKColor? keyColor = options.TransparentColor.HasValue ? SkiaConvert.ToSKColor(options.TransparentColor.Value) : (SKColor?)null;
			SKColor remapFrom = options.ColorRemapFrom.HasValue ? SkiaConvert.ToSKColor(options.ColorRemapFrom.Value) : default;
			SKColor remapTo = options.ColorRemapTo.HasValue ? SkiaConvert.ToSKColor(options.ColorRemapTo.Value) : default;
			for (int y = 0; y < result.Height; y++)
			{
				for (int x = 0; x < result.Width; x++)
				{
					SKColor pixel = result.GetPixel(x, y);
					if (keyColor.HasValue && pixel.Red == keyColor.Value.Red && pixel.Green == keyColor.Value.Green && pixel.Blue == keyColor.Value.Blue)
					{
						result.SetPixel(x, y, SKColors.Transparent);
					}
					else if (options.HasColorRemap && pixel.Red == remapFrom.Red && pixel.Green == remapFrom.Green && pixel.Blue == remapFrom.Blue && pixel.Alpha == remapFrom.Alpha)
					{
						result.SetPixel(x, y, remapTo);
					}
				}
			}
			return result;
		}

		public GraphicsState Save()
		{
			Canvas.Save();
			return null;
		}

		public void Restore(GraphicsState gstate) => Canvas.Restore();

		public void ResetClip()
		{
		}

		public void SetClip(RectangleF rect) => Canvas.ClipRect(SkiaConvert.ToSKRect(rect), SKClipOperation.Intersect, antialias: false);

		public void SetClip(RectangleF rect, CombineMode combineMode)
		{
			SKClipOperation op = combineMode == CombineMode.Exclude ? SKClipOperation.Difference : SKClipOperation.Intersect;
			Canvas.ClipRect(SkiaConvert.ToSKRect(rect), op, antialias: false);
		}

		public RectangleF GetClipBounds()
		{
			SKRect bounds = Canvas.LocalClipBounds;
			return new RectangleF(bounds.Left, bounds.Top, bounds.Width, bounds.Height);
		}

		public void SetClip(GraphicsPath path, CombineMode combineMode) =>
			throw new NotSupportedException("Concrete GraphicsPath clipping is not supported on the Skia Map backend.");

		public void SetClip(IGraphicsPath path, CombineMode combineMode)
		{
			SKClipOperation op = combineMode == CombineMode.Exclude ? SKClipOperation.Difference : SKClipOperation.Intersect;
			Canvas.ClipPath(Native(path), op, antialias: false);
		}

		public void TranslateTransform(float dx, float dy) => Canvas.Translate(dx, dy);

		public void BeginSelection(string hRef, string title)
		{
		}

		public void EndSelection()
		{
		}

		// --- Concrete GDI+-typed members: unreachable on the converted rendering paths ---

		private static NotSupportedException Unsupported([System.Runtime.CompilerServices.CallerMemberName] string member = "") =>
			new NotSupportedException($"{member}: the Skia Map backend only supports the interface-typed Rendering.* overloads.");

		public void DrawLine(Pen pen, PointF pt1, PointF pt2) => throw Unsupported();
		public void DrawLine(Pen pen, float x1, float y1, float x2, float y2) => throw Unsupported();
		public void DrawImage(Image image, Rectangle destRect, int srcX, int srcY, int srcWidth, int srcHeight, GraphicsUnit srcUnit, ImageAttributes imageAttr) => throw Unsupported();
		public void DrawEllipse(Pen pen, float x, float y, float width, float height) => throw Unsupported();
		public void DrawCurve(Pen pen, PointF[] points, int offset, int numberOfSegments, float tension) => throw Unsupported();
		public void DrawRectangle(Pen pen, int x, int y, int width, int height) => throw Unsupported();
		public void DrawPolygon(Pen pen, PointF[] points) => throw Unsupported();
		public void DrawString(string s, Font font, Brush brush, RectangleF layoutRectangle, StringFormat format) => throw Unsupported();
		public void DrawString(string s, Font font, Brush brush, PointF point, StringFormat format) => throw Unsupported();
		public void DrawImage(Image image, Rectangle destRect, float srcX, float srcY, float srcWidth, float srcHeight, GraphicsUnit srcUnit, ImageAttributes imageAttrs) => throw Unsupported();
		public void DrawRectangle(Pen pen, float x, float y, float width, float height) => throw Unsupported();
		public void DrawPath(Pen pen, GraphicsPath path) => throw Unsupported();
		public void DrawPie(Pen pen, float x, float y, float width, float height, float startAngle, float sweepAngle) => throw Unsupported();
		public void DrawArc(Pen pen, float x, float y, float width, float height, float startAngle, float sweepAngle) => throw Unsupported();
		public void DrawImage(Image image, RectangleF rect) => throw Unsupported();
		public void DrawEllipse(Pen pen, RectangleF rect) => throw Unsupported();
		public void DrawLines(Pen pen, PointF[] points) => throw Unsupported();
		public void FillEllipse(Brush brush, RectangleF rect) => throw Unsupported();
		public void FillPath(Brush brush, GraphicsPath path) => throw Unsupported();
		public void FillPath(Brush brush, GraphicsPath path, float angle, bool useBrushOffset, bool circularFill) => throw Unsupported();
		public void FillRegion(Brush brush, Region region) => throw Unsupported();
		public void FillRectangle(Brush brush, RectangleF rect) => throw Unsupported();
		public void FillRectangle(Brush brush, float x, float y, float width, float height) => throw Unsupported();
		public void FillPolygon(Brush brush, PointF[] points) => throw Unsupported();
		public void FillPie(Brush brush, float x, float y, float width, float height, float startAngle, float sweepAngle) => throw Unsupported();
		public SizeF MeasureString(string text, Font font, SizeF layoutArea, StringFormat stringFormat) => throw Unsupported();
		public SizeF MeasureString(string text, Font font) => throw Unsupported();

		private void DrawAlignedString(string s, SKFont font, SKPaint paint, RectangleF layoutRectangle, ITextFormat format)
		{
			bool vertical = format != null && (format.FormatFlags & StringFormatFlags.DirectionVertical) != 0;
			RectangleF effectiveRect = layoutRectangle;
			float centerX = layoutRectangle.X + layoutRectangle.Width / 2f;
			float centerY = layoutRectangle.Y + layoutRectangle.Height / 2f;
			if (vertical)
			{
				effectiveRect = new RectangleF(centerX - layoutRectangle.Height / 2f, centerY - layoutRectangle.Width / 2f, layoutRectangle.Height, layoutRectangle.Width);
			}

			SkiaTextLayout layout = LayoutText(s, font, effectiveRect.Width, effectiveRect.Height, format);
			font.GetFontMetrics(out var metrics);

			var lineAlignment = format?.LineAlignment ?? StringAlignment.Near;
			float top = lineAlignment switch
			{
				StringAlignment.Center => effectiveRect.Y + (effectiveRect.Height - layout.Height) / 2f,
				StringAlignment.Far => effectiveRect.Y + effectiveRect.Height - layout.Height,
				_ => effectiveRect.Y,
			};

			if (vertical)
			{
				Canvas.Save();
				Canvas.RotateDegrees(90, centerX, centerY);
			}
			for (int i = 0; i < layout.Lines.Count; i++)
			{
				SkiaTextLine line = layout.Lines[i];
				float x = layout.Alignment switch
				{
					StringAlignment.Center => effectiveRect.X + (effectiveRect.Width - line.Width) / 2f,
					StringAlignment.Far => effectiveRect.X + effectiveRect.Width - line.Width,
					_ => effectiveRect.X,
				};
				float baselineY = top + i * layout.LineHeight - metrics.Ascent;
				Canvas.DrawText(line.Text, x, baselineY, SKTextAlign.Left, font, paint);
			}
			if (vertical)
			{
				Canvas.Restore();
			}
		}

		private sealed class SkiaTextLine
		{
			internal string Text;
			internal float Width;
			internal int SourceLength;
		}

		private sealed class SkiaTextLayout
		{
			internal readonly List<SkiaTextLine> Lines = new List<SkiaTextLine>();
			internal float Width;
			internal float Height;
			internal float LineHeight;
			internal int CharactersFitted;
			internal StringAlignment Alignment;
			internal int LineCount => Lines.Count;
		}

		private static SkiaTextLayout LayoutText(string text, SKFont font, float layoutWidth, float layoutHeight, ITextFormat format)
		{
			font.GetFontMetrics(out var metrics);
			float lineHeight = metrics.Descent - metrics.Ascent;
			if (lineHeight <= 0f)
			{
				lineHeight = font.Size;
			}
			var result = new SkiaTextLayout
			{
				LineHeight = lineHeight,
				Alignment = format?.Alignment ?? StringAlignment.Near
			};
			float maxWidth = layoutWidth > 0f && !float.IsInfinity(layoutWidth) ? layoutWidth : 0f;
			bool noWrap = format != null && (format.FormatFlags & StringFormatFlags.NoWrap) != 0;
			bool wrap = maxWidth > 0f && !noWrap;
			StringTrimming trimming = format?.Trimming ?? StringTrimming.None;
			string normalized = (text ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
			string[] paragraphs = normalized.Split('\n');
			for (int paragraphIndex = 0; paragraphIndex < paragraphs.Length; paragraphIndex++)
			{
				List<SkiaTextLine> paragraphLines = WrapParagraph(paragraphs[paragraphIndex], font, wrap ? maxWidth : 0f);
				if (paragraphIndex < paragraphs.Length - 1 && paragraphLines.Count > 0)
				{
					paragraphLines[paragraphLines.Count - 1].SourceLength++;
				}
				foreach (SkiaTextLine line in paragraphLines)
				{
					if (maxWidth > 0f && line.Width > maxWidth && trimming != StringTrimming.None)
					{
						line.Text = TrimLine(line.Text, font, maxWidth);
						line.Width = font.MeasureText(line.Text);
					}
					result.Lines.Add(line);
				}
			}
			if (result.Lines.Count == 0)
			{
				result.Lines.Add(new SkiaTextLine { Text = string.Empty, Width = 0f, SourceLength = 0 });
			}

			int maxLines = int.MaxValue;
			bool lineLimit = format != null && (format.FormatFlags & StringFormatFlags.LineLimit) != 0;
			if (lineLimit && layoutHeight > 0f && !float.IsInfinity(layoutHeight))
			{
				maxLines = (int)Math.Floor(layoutHeight / lineHeight);
				if (maxLines < 0)
				{
					maxLines = 0;
				}
			}
			if (result.Lines.Count > maxLines)
			{
				result.Lines.RemoveRange(maxLines, result.Lines.Count - maxLines);
			}

			float widest = 0f;
			int charactersFitted = 0;
			foreach (SkiaTextLine line in result.Lines)
			{
				widest = Math.Max(widest, line.Width);
				charactersFitted += line.SourceLength;
			}
			result.Width = widest;
			result.Height = result.Lines.Count * lineHeight;
			result.CharactersFitted = Math.Min(normalized.Length, charactersFitted);
			return result;
		}

		private static List<SkiaTextLine> WrapParagraph(string paragraph, SKFont font, float maxWidth)
		{
			var lines = new List<SkiaTextLine>();
			if (paragraph.Length == 0)
			{
				lines.Add(new SkiaTextLine { Text = string.Empty, Width = 0f, SourceLength = 0 });
				return lines;
			}
			if (maxWidth <= 0f)
			{
				lines.Add(new SkiaTextLine { Text = paragraph, Width = font.MeasureText(paragraph), SourceLength = paragraph.Length });
				return lines;
			}
			string[] words = paragraph.Split(' ');
			string current = null;
			int currentSourceLength = 0;
			foreach (string word in words)
			{
				string candidate = current == null ? word : current + " " + word;
				int candidateSourceLength = current == null ? word.Length : currentSourceLength + 1 + word.Length;
				if (font.MeasureText(candidate) <= maxWidth)
				{
					current = candidate;
					currentSourceLength = candidateSourceLength;
					continue;
				}
				if (current != null)
				{
					lines.Add(new SkiaTextLine { Text = current, Width = font.MeasureText(current), SourceLength = currentSourceLength });
					current = null;
					currentSourceLength = 0;
				}
				string remaining = word;
				while (remaining.Length > 0 && font.MeasureText(remaining) > maxWidth)
				{
					int fit = FindFittingPrefix(remaining, font, maxWidth);
					if (fit <= 0)
					{
						fit = 1;
					}
					string piece = remaining.Substring(0, fit);
					lines.Add(new SkiaTextLine { Text = piece, Width = font.MeasureText(piece), SourceLength = piece.Length });
					remaining = remaining.Substring(fit);
				}
				current = remaining;
				currentSourceLength = remaining.Length;
			}
			if (current != null || lines.Count == 0)
			{
				string line = current ?? string.Empty;
				lines.Add(new SkiaTextLine { Text = line, Width = font.MeasureText(line), SourceLength = currentSourceLength });
			}
			return lines;
		}

		private static int FindFittingPrefix(string text, SKFont font, float maxWidth)
		{
			int low = 0;
			int high = text.Length;
			while (low < high)
			{
				int mid = low + (high - low + 1) / 2;
				if (font.MeasureText(text.Substring(0, mid)) <= maxWidth)
				{
					low = mid;
				}
				else
				{
					high = mid - 1;
				}
			}
			return low;
		}

		private static string TrimLine(string text, SKFont font, float maxWidth)
		{
			const string ellipsis = "...";
			float ellipsisWidth = font.MeasureText(ellipsis);
			if (ellipsisWidth > maxWidth)
			{
				return string.Empty;
			}
			int low = 0;
			int high = text.Length;
			while (low < high)
			{
				int mid = low + (high - low + 1) / 2;
				if (font.MeasureText(text.Substring(0, mid)) + ellipsisWidth <= maxWidth)
				{
					low = mid;
				}
				else
				{
					high = mid - 1;
				}
			}
			return text.Substring(0, low).TrimEnd() + ellipsis;
		}

		private static SKPath ToClosedSKPath(PointF[] points)
		{
			var path = new SKPath();
			path.AddPoly(Array.ConvertAll(points, SkiaConvert.ToSKPoint), close: true);
			return path;
		}

		private static SKPath BuildCurvePath(PointF[] points, int offset, int numberOfSegments, float tension)
		{
			SKPath path = new SKPath();
			path.MoveTo(SkiaConvert.ToSKPoint(points[offset]));
			float t = tension / 3f;
			for (int i = 0; i < numberOfSegments; i++)
			{
				int i0 = offset + i;
				PointF p0 = i0 > 0 ? points[i0 - 1] : points[i0];
				PointF p1 = points[i0];
				PointF p2 = points[i0 + 1];
				PointF p3 = i0 + 2 < points.Length ? points[i0 + 2] : p2;
				SKPoint c1 = new SKPoint(p1.X + (p2.X - p0.X) * t, p1.Y + (p2.Y - p0.Y) * t);
				SKPoint c2 = new SKPoint(p2.X - (p3.X - p1.X) * t, p2.Y - (p3.Y - p1.Y) * t);
				path.CubicTo(c1, c2, SkiaConvert.ToSKPoint(p2));
			}
			return path;
		}
	}
}
