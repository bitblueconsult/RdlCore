using Microsoft.ReportingServices.Interfaces;
using Microsoft.ReportingServices.Rendering.RichText;
using Microsoft.ReportingServices.Rendering.RPLProcessing;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Microsoft.ReportingServices.Rendering.ImageRenderer
{
	internal sealed class PptxMedia
	{
		internal string EntryPath { get; init; }
		internal string ContentType { get; init; }
		internal string Extension { get; init; }
		internal byte[] Bytes { get; init; }
	}

	internal sealed class PptxSlide
	{
		internal readonly List<string> Shapes = new List<string>();
		internal readonly Dictionary<string, string> MediaRelIds = new Dictionary<string, string>(StringComparer.Ordinal);
		internal int NextShapeId = 2;
		internal int NextRelId = 2;

		internal string GetOrAddImageRelId(string mediaPath)
		{
			if (!MediaRelIds.TryGetValue(mediaPath, out string relId))
			{
				relId = "rId" + NextRelId.ToString(CultureInfo.InvariantCulture);
				NextRelId++;
				MediaRelIds.Add(mediaPath, relId);
			}
			return relId;
		}
	}

	internal sealed class PptxEditableWriter : WriterBase
	{
		private const double EmuPerMillimeter = 36000.0;
		private const double EmuPerPoint = 12700.0;

		internal sealed class MediaEntry
		{
			internal string EntryPath;
			internal string RelativeFromSlides;
			internal string ContentType;
			internal string Extension;
			internal byte[] Bytes;
		}

		private sealed class TableCellData
		{
			internal string Text = string.Empty;
			internal ReportTextRun Style;
			internal RPLElementStyle ElementStyle;
			internal RPLFormat.TextAlignments Alignment = RPLFormat.TextAlignments.Left;
			internal RPLFormat.VerticalAlignments VerticalAlignment = RPLFormat.VerticalAlignments.Top;
			internal RPLFormat.WritingModes WritingMode = RPLFormat.WritingModes.Horizontal;
			internal int RowIndex;
			internal int ColIndex;
			internal int RowSpan = 1;
			internal int ColSpan = 1;
		}

		private readonly List<PptxSlide> m_slides = new List<PptxSlide>();
		private readonly List<MediaEntry> m_media = new List<MediaEntry>();
		private readonly Dictionary<string, MediaEntry> m_mediaByHash = new Dictionary<string, MediaEntry>(StringComparer.Ordinal);
		private readonly float m_imageDpiX;
		private readonly float m_imageDpiY;
		private PptxSlide m_currentSlide;
		private float m_pageWidthMm;
		private float m_pageHeightMm;
		private float m_sectionX;
		private float m_sectionY;

		internal PptxEditableWriter(Renderer renderer, Stream stream, bool disposeRenderer, CreateAndRegisterStream createAndRegisterStream, int imageDpiX, int imageDpiY)
			: base(renderer, stream, disposeRenderer, createAndRegisterStream)
		{
			m_imageDpiX = imageDpiX <= 0 ? 96 : imageDpiX;
			m_imageDpiY = imageDpiY <= 0 ? 96 : imageDpiY;
		}

		internal IReadOnlyList<PptxSlide> Slides => m_slides;
		internal IReadOnlyList<MediaEntry> Media => m_media;
		internal float PageWidthMm => m_pageWidthMm;
		internal float PageHeightMm => m_pageHeightMm;

		internal override float HalfPixelWidthX => SharedRenderer.ConvertToMillimeters(1, m_imageDpiX) / 2f;
		internal override float HalfPixelWidthY => SharedRenderer.ConvertToMillimeters(1, m_imageDpiY) / 2f;

		// Native text export must use the raw RPL text/style hooks rather than the GDI+/Uniscribe
		// RichText path. Leaving this false makes Renderer route both simple and rich text boxes
		// through DrawWrappedText/DrawWrappedRichText, which are also HDC-free on Linux.
		internal override bool SupportsCrossPlatformRichTextPipeline => false;

		internal override bool SupportsNativeTablix => true;

		internal override void BeginReport(int dpiX, int dpiY)
		{
			base.BeginReport(dpiX, dpiY);
		}

		internal override void BeginPage(float pageWidth, float pageHeight)
		{
			if (m_slides.Count == 0)
			{
				m_pageWidthMm = pageWidth;
				m_pageHeightMm = pageHeight;
			}
			m_currentSlide = new PptxSlide();
			m_slides.Add(m_currentSlide);
		}

		internal override void BeginPageSection(RectangleF bounds)
		{
			base.BeginPageSection(bounds);
			m_sectionX = bounds.X;
			m_sectionY = bounds.Y;
		}

		internal override void EndPage()
		{
		}

		internal override void EndReport()
		{
		}

		private static long ToEmu(float millimeters)
		{
			return (long)Math.Round(millimeters * EmuPerMillimeter, MidpointRounding.AwayFromZero);
		}

		private static string Number(float value)
		{
			return ToEmu(value).ToString(CultureInfo.InvariantCulture);
		}

		private float PageX(float localX) => m_sectionX + localX;
		private float PageY(float localY) => m_sectionY + localY;

		private static string EscapeXml(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return string.Empty;
			}
			StringBuilder sb = new StringBuilder(text.Length);
			foreach (char c in text)
			{
				switch (c)
				{
					case '&': sb.Append("&amp;"); break;
					case '<': sb.Append("&lt;"); break;
					case '>': sb.Append("&gt;"); break;
					case '"': sb.Append("&quot;"); break;
					case '\'': sb.Append("&apos;"); break;
					default:
						if (c == '\t' || c == '\n' || c == '\r' || (c >= 0x20 && c < 0xD800) || (c >= 0xE000 && c <= 0xFFFD))
						{
							sb.Append(c);
						}
						break;
				}
			}
			return sb.ToString();
		}

		private static string ColorHex(Color color)
		{
			if (color.IsEmpty)
			{
				color = Color.Black;
			}
			return color.R.ToString("X2", CultureInfo.InvariantCulture)
				+ color.G.ToString("X2", CultureInfo.InvariantCulture)
				+ color.B.ToString("X2", CultureInfo.InvariantCulture);
		}

		private static void AppendSolidFill(StringBuilder sb, Color color)
		{
			sb.Append("<a:solidFill><a:srgbClr val=\"").Append(ColorHex(color)).Append("\"");
			if (color.A < 255)
			{
				sb.Append("><a:alpha val=\"").Append(((int)(color.A * 100000.0 / 255.0)).ToString(CultureInfo.InvariantCulture)).Append("\"/></a:srgbClr>");
			}
			else
			{
				sb.Append("/>");
			}
			sb.Append("</a:solidFill>");
		}

		private static string BorderDashValue(RPLFormat.BorderStyles style)
		{
			switch (style)
			{
				case RPLFormat.BorderStyles.Dotted:
					return "dot";
				case RPLFormat.BorderStyles.Dashed:
					return "dash";
				case RPLFormat.BorderStyles.Double:
					return "solid";
				default:
					return null;
			}
		}

		private static void AppendLineElement(StringBuilder sb, string elementName, Color color, float widthMm, RPLFormat.BorderStyles style)
		{
			if (style == RPLFormat.BorderStyles.None || color.IsEmpty || color == Color.Transparent)
			{
				sb.Append("<").Append(elementName).Append("><a:noFill/></").Append(elementName).Append(">");
				return;
			}
			float width = float.IsNaN(widthMm) || widthMm <= 0f ? 0.2646f : widthMm;
			sb.Append("<").Append(elementName).Append(" w=\"").Append(Number(width)).Append("\" cap=\"flat\" cmpd=\"sng\" algn=\"ctr\">");
			AppendSolidFill(sb, color);
			string dash = BorderDashValue(style);
			if (dash != null)
			{
				sb.Append("<a:prstDash val=\"").Append(dash).Append("\"/>");
			}
			sb.Append("</").Append(elementName).Append(">");
		}

		private static string BuildRunProperties(ITextRunProps style)
		{
			float fontSize = style?.FontSize ?? 10f;
			int sizeHundredths = Math.Max(100, (int)Math.Round(fontSize * 100.0, MidpointRounding.AwayFromZero));
			Color color = style?.Color ?? Color.Black;
			StringBuilder sb = new StringBuilder();
			sb.Append("<a:rPr lang=\"en-US\" sz=\"").Append(sizeHundredths.ToString(CultureInfo.InvariantCulture)).Append("\"");
			if (style?.Bold == true)
			{
				sb.Append(" b=\"1\"");
			}
			if (style?.Italic == true)
			{
				sb.Append(" i=\"1\"");
			}
			if (style?.TextDecoration == RPLFormat.TextDecorations.Underline)
			{
				sb.Append(" u=\"sng\"");
			}
			else if (style?.TextDecoration == RPLFormat.TextDecorations.LineThrough)
			{
				sb.Append(" strike=\"sngStrike\"");
			}
			// DrawingML CT_TextCharacterProperties has no overline attribute (only underline
			// and strikethrough), so RPL Overline runs stay editable without decoration.
			sb.Append(">");
			AppendSolidFill(sb, color);
			string fontFamily = string.IsNullOrWhiteSpace(style?.FontFamily) ? "Arial" : style.FontFamily;
			sb.Append("<a:latin typeface=\"").Append(EscapeXml(fontFamily)).Append("\"/>");
			sb.Append("</a:rPr>");
			return sb.ToString();
		}

		private static string AlignmentValue(RPLFormat.TextAlignments alignment)
		{
			switch (alignment)
			{
				case RPLFormat.TextAlignments.Center:
					return "ctr";
				case RPLFormat.TextAlignments.Right:
					return "r";
				default:
					return "l";
			}
		}

		private static string AnchorValue(RPLFormat.VerticalAlignments alignment)
		{
			switch (alignment)
			{
				case RPLFormat.VerticalAlignments.Middle:
					return "ctr";
				case RPLFormat.VerticalAlignments.Bottom:
					return "b";
				default:
					return "t";
			}
		}

		private static string VerticalTextValue(RPLFormat.WritingModes writingMode)
		{
			switch (writingMode)
			{
				case RPLFormat.WritingModes.Vertical:
					return "vert";
				case RPLFormat.WritingModes.Rotate270:
					return "vert270";
				default:
					return null;
			}
		}

		private static void AppendRun(StringBuilder sb, string text, ITextRunProps style)
		{
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
			for (int i = 0; i < lines.Length; i++)
			{
				if (i > 0)
				{
					sb.Append("<a:br/>");
				}
				if (lines[i].Length == 0)
				{
					continue;
				}
				sb.Append("<a:r>");
				sb.Append(BuildRunProperties(style));
				sb.Append("<a:t xml:space=\"preserve\">").Append(EscapeXml(lines[i])).Append("</a:t>");
				sb.Append("</a:r>");
			}
		}

		private void AddTextShape(RectangleF textPosition, PointF offset, List<(RPLFormat.TextAlignments Alignment, List<(string Text, ITextRunProps Style)> Runs)> paragraphs, RPLFormat.WritingModes writingMode, RPLFormat.VerticalAlignments verticalAlignment, RPLFormat.Directions direction)
		{
			if (m_currentSlide == null || textPosition.Width <= 0f || textPosition.Height <= 0f || paragraphs == null || paragraphs.Count == 0)
			{
				return;
			}
			float x = PageX(textPosition.X + offset.X);
			float y = PageY(textPosition.Y + offset.Y);
			int shapeId = m_currentSlide.NextShapeId++;
			StringBuilder sb = new StringBuilder();
			sb.Append("<p:sp><p:nvSpPr><p:cNvPr id=\"").Append(shapeId.ToString(CultureInfo.InvariantCulture)).Append("\" name=\"TextBox ").Append(shapeId.ToString(CultureInfo.InvariantCulture)).Append("\"/><p:cNvSpPr txBox=\"1\"/><p:nvPr/></p:nvSpPr>");
			sb.Append("<p:spPr><a:xfrm><a:off x=\"").Append(Number(x)).Append("\" y=\"").Append(Number(y))
				.Append("\"/><a:ext cx=\"").Append(Number(textPosition.Width)).Append("\" cy=\"").Append(Number(textPosition.Height))
				.Append("\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom><a:noFill/><a:ln><a:noFill/></a:ln></p:spPr>");
			sb.Append("<p:txBody><a:bodyPr wrap=\"square\" lIns=\"0\" tIns=\"0\" rIns=\"0\" bIns=\"0\" anchor=\"").Append(AnchorValue(verticalAlignment)).Append("\"");
			string verticalValue = VerticalTextValue(writingMode);
			if (verticalValue != null)
			{
				sb.Append(" vert=\"").Append(verticalValue).Append("\"");
			}
			sb.Append("><a:noAutofit/></a:bodyPr><a:lstStyle/>");
			bool wroteAny = false;
			foreach ((RPLFormat.TextAlignments alignment, List<(string Text, ITextRunProps Style)> runs) in paragraphs)
			{
				if (runs == null || runs.Count == 0)
				{
					continue;
				}
				bool paragraphHasText = runs.Any(r => !string.IsNullOrEmpty(r.Text));
				if (!paragraphHasText)
				{
					continue;
				}
				wroteAny = true;
				sb.Append("<a:p><a:pPr algn=\"").Append(AlignmentValue(alignment)).Append("\"");
				if (direction == RPLFormat.Directions.RTL)
				{
					sb.Append(" rtl=\"1\"");
				}
				sb.Append("/>");
				foreach ((string text, ITextRunProps style) in runs)
				{
					AppendRun(sb, text, style);
				}
				sb.Append("</a:p>");
			}
			if (!wroteAny)
			{
				return;
			}
			sb.Append("</p:txBody></p:sp>");
			m_currentSlide.Shapes.Add(sb.ToString());
		}

		internal override void DrawWrappedText(RectangleF textPosition, PointF offset, string text, ITextRunProps style, RPLFormat.TextAlignments alignment)
		{
			DrawWrappedText(textPosition, offset, text, style, alignment, RPLFormat.WritingModes.Horizontal, RPLFormat.VerticalAlignments.Top, RPLFormat.Directions.LTR);
		}

		internal override void DrawWrappedText(RectangleF textPosition, PointF offset, string text, ITextRunProps style, RPLFormat.TextAlignments alignment, RPLFormat.WritingModes writingMode, RPLFormat.VerticalAlignments verticalAlignment, RPLFormat.Directions direction)
		{
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			var paragraphs = new List<(RPLFormat.TextAlignments, List<(string Text, ITextRunProps Style)>)>
			{
				(alignment, new List<(string Text, ITextRunProps Style)> { (text, style) })
			};
			AddTextShape(textPosition, offset, paragraphs, writingMode, verticalAlignment, direction);
		}

		internal override void DrawWrappedRichText(RectangleF textPosition, PointF offset, List<(RPLFormat.TextAlignments Alignment, List<(string Text, ITextRunProps Style)> Runs)> paragraphs)
		{
			DrawWrappedRichText(textPosition, offset, paragraphs, RPLFormat.WritingModes.Horizontal, RPLFormat.VerticalAlignments.Top, RPLFormat.Directions.LTR);
		}

		internal override void DrawWrappedRichText(RectangleF textPosition, PointF offset, List<(RPLFormat.TextAlignments Alignment, List<(string Text, ITextRunProps Style)> Runs)> paragraphs, RPLFormat.WritingModes writingMode, RPLFormat.VerticalAlignments verticalAlignment, RPLFormat.Directions direction)
		{
			AddTextShape(textPosition, offset, paragraphs, writingMode, verticalAlignment, direction);
		}

		private void AddShape(string xml)
		{
			if (m_currentSlide == null)
			{
				return;
			}
			m_currentSlide.Shapes.Add(xml);
		}

		private int NextShapeId()
		{
			if (m_currentSlide == null)
			{
				return 0;
			}
			return m_currentSlide.NextShapeId++;
		}

		internal override void FillRectangle(Color color, RectangleF rectangle)
		{
			if (color.IsEmpty || color == Color.Transparent || rectangle.Width <= 0f || rectangle.Height <= 0f)
			{
				return;
			}
			float x = PageX(rectangle.X);
			float y = PageY(rectangle.Y);
			int shapeId = NextShapeId();
			StringBuilder sb = new StringBuilder();
			sb.Append("<p:sp><p:nvSpPr><p:cNvPr id=\"").Append(shapeId.ToString(CultureInfo.InvariantCulture)).Append("\" name=\"Rectangle ").Append(shapeId.ToString(CultureInfo.InvariantCulture)).Append("\"/><p:cNvSpPr/><p:nvPr/></p:nvSpPr>");
			sb.Append("<p:spPr><a:xfrm><a:off x=\"").Append(Number(x)).Append("\" y=\"").Append(Number(y))
				.Append("\"/><a:ext cx=\"").Append(Number(rectangle.Width)).Append("\" cy=\"").Append(Number(rectangle.Height))
				.Append("\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom>");
			AppendSolidFill(sb, color);
			sb.Append("<a:ln><a:noFill/></a:ln></p:spPr></p:sp>");
			AddShape(sb.ToString());
		}

		internal override void DrawRectangle(Color color, float size, RPLFormat.BorderStyles style, RectangleF rectangle)
		{
			if (style == RPLFormat.BorderStyles.None || color.IsEmpty || color == Color.Transparent || rectangle.Width <= 0f || rectangle.Height <= 0f)
			{
				return;
			}
			float x = PageX(rectangle.X);
			float y = PageY(rectangle.Y);
			int shapeId = NextShapeId();
			StringBuilder sb = new StringBuilder();
			sb.Append("<p:sp><p:nvSpPr><p:cNvPr id=\"").Append(shapeId.ToString(CultureInfo.InvariantCulture)).Append("\" name=\"Border ").Append(shapeId.ToString(CultureInfo.InvariantCulture)).Append("\"/><p:cNvSpPr/><p:nvPr/></p:nvSpPr>");
			sb.Append("<p:spPr><a:xfrm><a:off x=\"").Append(Number(x)).Append("\" y=\"").Append(Number(y))
				.Append("\"/><a:ext cx=\"").Append(Number(rectangle.Width)).Append("\" cy=\"").Append(Number(rectangle.Height))
				.Append("\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom><a:noFill/>");
			AppendLineElement(sb, "a:ln", color, size, style);
			sb.Append("</p:spPr></p:sp>");
			AddShape(sb.ToString());
		}

		internal override void DrawLine(Color color, float size, RPLFormat.BorderStyles style, float x1, float y1, float x2, float y2)
		{
			if (style == RPLFormat.BorderStyles.None || color.IsEmpty || color == Color.Transparent)
			{
				return;
			}
			float px1 = PageX(x1);
			float py1 = PageY(y1);
			float px2 = PageX(x2);
			float py2 = PageY(y2);
			float left = Math.Min(px1, px2);
			float top = Math.Min(py1, py2);
			float width = Math.Abs(px2 - px1);
			float height = Math.Abs(py2 - py1);
			int shapeId = NextShapeId();
			StringBuilder sb = new StringBuilder();
			sb.Append("<p:cxnSp><p:nvCxnSpPr><p:cNvPr id=\"").Append(shapeId.ToString(CultureInfo.InvariantCulture)).Append("\" name=\"Line ").Append(shapeId.ToString(CultureInfo.InvariantCulture)).Append("\"/><p:cNvCxnSpPr/><p:nvPr/></p:nvCxnSpPr>");
			sb.Append("<p:spPr><a:xfrm");
			if (px2 < px1)
			{
				sb.Append(" flipH=\"1\"");
			}
			if (py2 < py1)
			{
				sb.Append(" flipV=\"1\"");
			}
			sb.Append("><a:off x=\"").Append(Number(left)).Append("\" y=\"").Append(Number(top))
				.Append("\"/><a:ext cx=\"").Append(Number(width)).Append("\" cy=\"").Append(Number(height))
				.Append("\"/></a:xfrm><a:prstGeom prst=\"line\"><a:avLst/></a:prstGeom>");
			AppendLineElement(sb, "a:ln", color, size, style);
			sb.Append("</p:spPr></p:cxnSp>");
			AddShape(sb.ToString());
		}

		internal override void FillPolygon(Color color, PointF[] polygon)
		{
			if (color.IsEmpty || color == Color.Transparent || polygon == null || polygon.Length < 3)
			{
				return;
			}
			float minX = polygon[0].X;
			float minY = polygon[0].Y;
			float maxX = minX;
			float maxY = minY;
			for (int i = 1; i < polygon.Length; i++)
			{
				minX = Math.Min(minX, polygon[i].X);
				minY = Math.Min(minY, polygon[i].Y);
				maxX = Math.Max(maxX, polygon[i].X);
				maxY = Math.Max(maxY, polygon[i].Y);
			}
			float x = PageX(minX);
			float y = PageY(minY);
			float width = maxX - minX;
			float height = maxY - minY;
			if (width <= 0f || height <= 0f)
			{
				return;
			}
			long cx = ToEmu(width);
			long cy = ToEmu(height);
			int shapeId = NextShapeId();
			StringBuilder sb = new StringBuilder();
			sb.Append("<p:sp><p:nvSpPr><p:cNvPr id=\"").Append(shapeId.ToString(CultureInfo.InvariantCulture)).Append("\" name=\"Polygon ").Append(shapeId.ToString(CultureInfo.InvariantCulture)).Append("\"/><p:cNvSpPr/><p:nvPr/></p:nvSpPr>");
			sb.Append("<p:spPr><a:xfrm><a:off x=\"").Append(Number(x)).Append("\" y=\"").Append(Number(y))
				.Append("\"/><a:ext cx=\"").Append(cx.ToString(CultureInfo.InvariantCulture)).Append("\" cy=\"").Append(cy.ToString(CultureInfo.InvariantCulture))
				.Append("\"/></a:xfrm><a:custGeom><a:avLst/><a:gdLst/><a:ahLst/><a:cxnLst/><a:rect l=\"0\" t=\"0\" r=\"0\" b=\"0\"/><a:pathLst><a:path w=\"")
				.Append(cx.ToString(CultureInfo.InvariantCulture)).Append("\" h=\"").Append(cy.ToString(CultureInfo.InvariantCulture)).Append("\">");
			for (int i = 0; i < polygon.Length; i++)
			{
				long px = ToEmu(polygon[i].X - minX);
				long py = ToEmu(polygon[i].Y - minY);
				sb.Append(i == 0 ? "<a:moveTo>" : "<a:lnTo>");
				sb.Append("<a:pt x=\"").Append(px.ToString(CultureInfo.InvariantCulture)).Append("\" y=\"").Append(py.ToString(CultureInfo.InvariantCulture)).Append("\"/>");
				sb.Append(i == 0 ? "</a:moveTo>" : "</a:lnTo>");
			}
			sb.Append("<a:close/></a:path></a:pathLst></a:custGeom>");
			AppendSolidFill(sb, color);
			sb.Append("<a:ln><a:noFill/></a:ln></p:spPr></p:sp>");
			AddShape(sb.ToString());
		}

		private static byte[] ReadImageBytes(byte[] directBytes, long offset, RPLReport report)
		{
			if (directBytes != null && directBytes.Length > 0)
			{
				return directBytes;
			}
			if (offset >= 0 && report != null)
			{
				return report.GetImage(offset);
			}
			return null;
		}

		private MediaEntry GetOrCreateMedia(byte[] bytes, string imageName)
		{
			if (bytes == null || bytes.Length == 0)
			{
				return null;
			}
			string hash = Convert.ToHexString(SHA256.HashData(bytes));
			if (m_mediaByHash.TryGetValue(hash, out MediaEntry existing))
			{
				return existing;
			}
			byte[] mediaBytes = bytes;
			string extension = "png";
			string contentType = "image/png";
			bool isPng = bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;
			bool isJpeg = bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xD8;
			if (isJpeg)
			{
				extension = "jpg";
				contentType = "image/jpeg";
			}
			else if (!isPng)
			{
				try
				{
					using SKBitmap bitmap = SKBitmap.Decode(bytes);
					if (bitmap == null)
					{
						return null;
					}
					using SKImage image = SKImage.FromBitmap(bitmap);
					using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
					if (data == null || data.Size == 0)
					{
						return null;
					}
					mediaBytes = data.ToArray();
				}
				catch
				{
					return null;
				}
			}
			int index = m_media.Count + 1;
			string fileName = "image" + index.ToString(CultureInfo.InvariantCulture) + "." + extension;
			var entry = new MediaEntry
			{
				EntryPath = "ppt/media/" + fileName,
				RelativeFromSlides = "../media/" + fileName,
				ContentType = contentType,
				Extension = extension,
				Bytes = mediaBytes,
			};
			m_media.Add(entry);
			m_mediaByHash.Add(hash, entry);
			return entry;
		}

		private void AddPicture(RectangleF destinationMm, byte[] bytes, string imageName, string blipFillContent = null)
		{
			if (m_currentSlide == null || destinationMm.Width <= 0f || destinationMm.Height <= 0f)
			{
				return;
			}
			MediaEntry media = GetOrCreateMedia(bytes, imageName);
			if (media == null)
			{
				return;
			}
			float x = PageX(destinationMm.X);
			float y = PageY(destinationMm.Y);
			string relId = m_currentSlide.GetOrAddImageRelId(media.EntryPath);
			int shapeId = m_currentSlide.NextShapeId++;
			StringBuilder sb = new StringBuilder();
			sb.Append("<p:pic><p:nvPicPr><p:cNvPr id=\"").Append(shapeId.ToString(CultureInfo.InvariantCulture)).Append("\" name=\"Picture ").Append(shapeId.ToString(CultureInfo.InvariantCulture)).Append("\"/><p:cNvPicPr><a:picLocks noChangeAspect=\"1\"/></p:cNvPicPr><p:nvPr/></p:nvPicPr>");
			sb.Append("<p:blipFill><a:blip r:embed=\"").Append(relId).Append("\"/>");
			if (string.IsNullOrEmpty(blipFillContent))
			{
				sb.Append("<a:stretch><a:fillRect/></a:stretch>");
			}
			else
			{
				sb.Append(blipFillContent);
			}
			sb.Append("</p:blipFill>");
			sb.Append("<p:spPr><a:xfrm><a:off x=\"").Append(Number(x)).Append("\" y=\"").Append(Number(y))
				.Append("\"/><a:ext cx=\"").Append(Number(destinationMm.Width)).Append("\" cy=\"").Append(Number(destinationMm.Height))
				.Append("\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></p:spPr></p:pic>");
			m_currentSlide.Shapes.Add(sb.ToString());
		}

		private static (int Width, int Height) DecodeImageSize(byte[] bytes)
		{
			if (bytes == null || bytes.Length == 0)
			{
				return (0, 0);
			}
			try
			{
				using SKBitmap bitmap = SKBitmap.Decode(bytes);
				if (bitmap == null)
				{
					return (0, 0);
				}
				return (bitmap.Width, bitmap.Height);
			}
			catch
			{
				return (0, 0);
			}
		}

		internal override void DrawBackgroundImage(RPLImageData imageData, RPLFormat.BackgroundRepeatTypes repeat, PointF start, RectangleF position)
		{
			if (imageData == null)
			{
				return;
			}
			byte[] bytes = ReadImageBytes(imageData.ImageData, imageData.ImageDataOffset, m_renderer?.RplReport);
			if (bytes == null || bytes.Length == 0)
			{
				return;
			}
			if (repeat == RPLFormat.BackgroundRepeatTypes.Clip)
			{
				AddPicture(position, bytes, imageData.ImageName);
				return;
			}
			(int pixelWidth, int pixelHeight) = DecodeImageSize(bytes);
			if (pixelWidth <= 0 || pixelHeight <= 0)
			{
				AddPicture(position, bytes, imageData.ImageName);
				return;
			}
			// DrawingML a:tile repeats the image instead of stretching it across the shape.
			// 100000 is 100% of the image's native pixel size at 96 DPI; adjust for non-96
			// device DPI so tiled backgrounds match the RDL page renderers' tile size.
			long scaleX = (long)Math.Round(96.0 / m_imageDpiX * 100000.0, MidpointRounding.AwayFromZero);
			long scaleY = (long)Math.Round(96.0 / m_imageDpiY * 100000.0, MidpointRounding.AwayFromZero);
			float nativeWidthMm = pixelWidth * 25.4f / m_imageDpiX;
			float nativeHeightMm = pixelHeight * 25.4f / m_imageDpiY;
			float shapeWidth = position.Width;
			float shapeHeight = position.Height;
			// RepeatX/RepeatY repeat in one direction only; other RDL renderers draw a single
			// native-sized row/column in the other direction, so bound the tiled shape there.
			if (repeat == RPLFormat.BackgroundRepeatTypes.RepeatX)
			{
				shapeHeight = Math.Min(position.Height, nativeHeightMm);
			}
			else if (repeat == RPLFormat.BackgroundRepeatTypes.RepeatY)
			{
				shapeWidth = Math.Min(position.Width, nativeWidthMm);
			}
			string tile = "<a:tile tx=\"0\" ty=\"0\" sx=\"" + scaleX.ToString(CultureInfo.InvariantCulture)
				+ "\" sy=\"" + scaleY.ToString(CultureInfo.InvariantCulture) + "\" algn=\"tl\"/>";
			AddPicture(new RectangleF(position.X, position.Y, shapeWidth, shapeHeight), bytes, imageData.ImageName, tile);
		}

		internal override void DrawDynamicImage(string imageName, Stream imageStream, long imageDataOffset, RectangleF position)
		{
			byte[] bytes = null;
			if (imageStream != null)
			{
				try
				{
					if (imageStream.CanSeek)
					{
						imageStream.Position = 0;
					}
					using MemoryStream buffer = new MemoryStream();
					imageStream.CopyTo(buffer);
					bytes = buffer.ToArray();
				}
				catch
				{
					bytes = null;
				}
			}
			if (bytes == null || bytes.Length == 0)
			{
				bytes = ReadImageBytes(null, imageDataOffset, m_renderer?.RplReport);
			}
			if (bytes == null || bytes.Length == 0)
			{
				return;
			}
			AddPicture(position, bytes, imageName);
		}

		internal override void DrawImage(RectangleF position, RPLImage image, RPLImageProps instanceProperties, RPLImagePropsDef definitionProperties)
		{
			if (instanceProperties == null)
			{
				return;
			}
			RPLImageData imageData = instanceProperties.Image;
			if (imageData == null)
			{
				return;
			}
			byte[] bytes = ReadImageBytes(imageData.ImageData, imageData.ImageDataOffset, m_renderer?.RplReport);
			if (bytes == null || bytes.Length == 0)
			{
				return;
			}
			(int width, int height) = DecodeImageSize(bytes);
			RectangleF destination = position;
			if (width > 0 && height > 0 && definitionProperties != null)
			{
				try
				{
					SharedRenderer.CalculateImageRectangle(position, width, height, m_imageDpiX, m_imageDpiY, definitionProperties.Sizing, out destination, out _);
				}
				catch
				{
					destination = position;
				}
			}
			AddPicture(destination, bytes, imageData.ImageName);
		}

		private static Color GetStyleColor(RPLElementStyle style, byte index)
		{
			if (style == null)
			{
				return Color.Empty;
			}
			object value = style[index];
			if (value is string text && !string.IsNullOrEmpty(text) && !string.Equals(text, "TRANSPARENT", StringComparison.OrdinalIgnoreCase))
			{
				try
				{
					return new RPLReportColor(text).ToColor();
				}
				catch
				{
					return Color.Empty;
				}
			}
			return Color.Empty;
		}

		private static float GetStyleSizeMm(RPLElementStyle style, byte index)
		{
			if (style == null)
			{
				return float.NaN;
			}
			object value = style[index];
			if (value is string text && !string.IsNullOrEmpty(text))
			{
				try
				{
					return (float)new RPLReportSize(text).ToMillimeters();
				}
				catch
				{
					return float.NaN;
				}
			}
			return float.NaN;
		}

		private static RPLFormat.BorderStyles GetStyleBorderStyle(RPLElementStyle style, byte index, RPLFormat.BorderStyles fallback)
		{
			if (style == null)
			{
				return fallback;
			}
			object value = style[index];
			if (value is RPLFormat.BorderStyles borderStyle)
			{
				return borderStyle;
			}
			if (value is byte borderByte)
			{
				return (RPLFormat.BorderStyles)borderByte;
			}
			return fallback;
		}

		private static byte[] ReadAllBytes(Stream stream)
		{
			if (stream == null)
			{
				return null;
			}
			try
			{
				if (stream.CanSeek)
				{
					stream.Position = 0;
				}
				using MemoryStream memory = new MemoryStream();
				stream.CopyTo(memory);
				return memory.ToArray();
			}
			catch
			{
				return null;
			}
		}

		internal override bool TryProcessNativeTablix(RPLTablix tablix, RectangleF position, float[] rowStarts, float[] columnStarts, int rowCount, int columnCount, List<RPLTablixRow> rows)
		{
			if (m_currentSlide == null || tablix == null || rows == null || rows.Count == 0 || rowCount <= 0 || columnCount <= 0 || tablix.RowHeights == null || tablix.ColumnWidths == null)
			{
				return false;
			}
			if (tablix.RowHeights.Length < rowCount || tablix.ColumnWidths.Length < columnCount)
			{
				return false;
			}
			// owners[r, c] points at the anchor TableCellData spanning that grid slot; null
			// means an ordinary empty grid cell.
			var owners = new TableCellData[rowCount, columnCount];
			int rowIndex = 0;
			foreach (RPLTablixRow row in rows)
			{
				if (row == null || row is RPLTablixOmittedRow)
				{
					return false;
				}
				if (row.OmittedHeaders != null && row.OmittedHeaders.Count > 0)
				{
					return false;
				}
				if (rowIndex >= rowCount)
				{
					return false;
				}
				for (int i = 0; i < row.NumCells; i++)
				{
					RPLTablixCell cell = row[i];
					if (cell == null)
					{
						continue;
					}
					int colSpan = cell.ColSpan;
					int rowSpan = cell.RowSpan;
					if (colSpan <= 0 || rowSpan <= 0)
					{
						return false;
					}
					int r = cell.RowIndex >= 0 ? cell.RowIndex : rowIndex;
					int c = cell.ColIndex;
					if (r < 0 || r >= rowCount || c < 0 || c >= columnCount || r + rowSpan > rowCount || c + colSpan > columnCount)
					{
						return false;
					}
					bool anyCovered = false;
					for (int rr = r; rr < r + rowSpan; rr++)
					{
						for (int cc = c; cc < c + colSpan; cc++)
						{
							if (owners[rr, cc] != null)
							{
								anyCovered = true;
							}
						}
					}
					if (cell.Element == null)
					{
						// Placeholder cells inside an already-spanned merged region carry no
						// content; skip them so the rectangular merge stays representable.
						if (anyCovered)
						{
							continue;
						}
						var empty = new TableCellData
						{
							RowIndex = r,
							ColIndex = c,
							RowSpan = rowSpan,
							ColSpan = colSpan,
						};
						for (int rr = r; rr < r + rowSpan; rr++)
						{
							for (int cc = c; cc < c + colSpan; cc++)
							{
								owners[rr, cc] = empty;
							}
						}
						continue;
					}
					if (anyCovered)
					{
						return false;
					}
					if (!(cell.Element is RPLTextBox textBox))
					{
						return false;
					}
					RPLTextBoxProps props = textBox.ElementProps as RPLTextBoxProps;
					RPLTextBoxPropsDef def = props?.Definition as RPLTextBoxPropsDef;
					if (props == null || def == null || !def.IsSimple)
					{
						return false;
					}
					string text = props.Value;
					if ((cell.ElementState & 0x40) == 0 && string.IsNullOrEmpty(text))
					{
						text = def.Value;
					}
					RPLElementStyle style = props.Style;
					ReportTextRun run = new ReportTextRun(style, null, null);
					RPLFormat.TextAlignments alignment = RPLFormat.TextAlignments.General;
					object alignObj = style[25];
					if (alignObj is RPLFormat.TextAlignments textAlignment)
					{
						alignment = textAlignment;
					}
					else if (alignObj is byte alignByte)
					{
						alignment = (RPLFormat.TextAlignments)alignByte;
					}
					if (alignment == RPLFormat.TextAlignments.General)
					{
						alignment = SharedRenderer.GetTextAlignForGeneral(props.TypeCode == TypeCode.Object ? def.SharedTypeCode : props.TypeCode, RPLFormat.Directions.LTR);
					}
					RPLFormat.VerticalAlignments vertical = RPLFormat.VerticalAlignments.Top;
					object verticalObj = style[26];
					if (verticalObj is RPLFormat.VerticalAlignments verticalAlignment)
					{
						vertical = verticalAlignment;
					}
					else if (verticalObj is byte verticalByte)
					{
						vertical = (RPLFormat.VerticalAlignments)verticalByte;
					}
					RPLFormat.WritingModes writingMode = RPLFormat.WritingModes.Horizontal;
					object writingModeObj = style[30];
					if (writingModeObj is RPLFormat.WritingModes cellWritingMode)
					{
						writingMode = cellWritingMode;
					}
					else if (writingModeObj is byte writingModeByte)
					{
						writingMode = (RPLFormat.WritingModes)writingModeByte;
					}
					var data = new TableCellData
					{
						Text = text ?? string.Empty,
						Style = run,
						ElementStyle = style,
						Alignment = alignment,
						VerticalAlignment = vertical,
						WritingMode = writingMode,
						RowIndex = r,
						ColIndex = c,
						RowSpan = rowSpan,
						ColSpan = colSpan,
					};
					for (int rr = r; rr < r + rowSpan; rr++)
					{
						for (int cc = c; cc < c + colSpan; cc++)
						{
							owners[rr, cc] = data;
						}
					}
				}
				rowIndex++;
			}

			float tableWidth = 0f;
			for (int c = 0; c < columnCount; c++)
			{
				tableWidth += tablix.ColumnWidths[c];
			}
			float tableHeight = 0f;
			for (int r = 0; r < rowCount; r++)
			{
				tableHeight += tablix.RowHeights[r];
			}
			if (tableWidth <= 0f || tableHeight <= 0f)
			{
				return false;
			}
			float tableX = PageX(position.X);
			float tableY = PageY(position.Y);
			int tableShapeId = NextShapeId();
			StringBuilder sb = new StringBuilder();
			sb.Append("<p:graphicFrame><p:nvGraphicFramePr><p:cNvPr id=\"").Append(tableShapeId.ToString(CultureInfo.InvariantCulture)).Append("\" name=\"Table ").Append(tableShapeId.ToString(CultureInfo.InvariantCulture))
				.Append("\"/><p:cNvGraphicFramePr><a:graphicFrameLocks noGrp=\"1\"/></p:cNvGraphicFramePr><p:nvPr/></p:nvGraphicFramePr>");
			sb.Append("<p:xfrm><a:off x=\"").Append(Number(tableX)).Append("\" y=\"").Append(Number(tableY))
				.Append("\"/><a:ext cx=\"").Append(Number(tableWidth)).Append("\" cy=\"").Append(Number(tableHeight)).Append("\"/></p:xfrm>");
			sb.Append("<a:graphic><a:graphicData uri=\"http://schemas.openxmlformats.org/drawingml/2006/table\"><a:tbl><a:tblPr firstRow=\"1\" bandRow=\"1\"/><a:tblGrid>");
			for (int c = 0; c < columnCount; c++)
			{
				sb.Append("<a:gridCol w=\"").Append(Number(tablix.ColumnWidths[c])).Append("\"/>");
			}
			sb.Append("</a:tblGrid>");
			for (int r = 0; r < rowCount; r++)
			{
				sb.Append("<a:tr h=\"").Append(Number(tablix.RowHeights[r])).Append("\">");
				for (int c = 0; c < columnCount; c++)
				{
					TableCellData cell = owners[r, c];
					bool isAnchor = cell != null && cell.RowIndex == r && cell.ColIndex == c;
					if (cell != null && !isAnchor)
					{
						bool hMerge = c > cell.ColIndex;
						bool vMerge = r > cell.RowIndex;
						sb.Append("<a:tc");
						if (hMerge)
						{
							sb.Append(" hMerge=\"1\"");
						}
						if (vMerge)
						{
							sb.Append(" vMerge=\"1\"");
						}
						sb.Append("><a:txBody><a:bodyPr/><a:lstStyle/><a:p><a:endParaRPr lang=\"en-US\"/></a:p></a:txBody><a:tcPr/></a:tc>");
						continue;
					}
					sb.Append("<a:tc");
					if (cell != null)
					{
						if (cell.ColSpan > 1)
						{
							sb.Append(" gridSpan=\"").Append(cell.ColSpan.ToString(CultureInfo.InvariantCulture)).Append("\"");
						}
						if (cell.RowSpan > 1)
						{
							sb.Append(" rowSpan=\"").Append(cell.RowSpan.ToString(CultureInfo.InvariantCulture)).Append("\"");
						}
					}
					sb.Append("><a:txBody><a:bodyPr");
					if (cell != null)
					{
						string verticalValue = VerticalTextValue(cell.WritingMode);
						if (verticalValue != null)
						{
							sb.Append(" vert=\"").Append(verticalValue).Append("\"");
						}
					}
					sb.Append("/><a:lstStyle/>");
					if (cell != null && cell.Text.Length > 0)
					{
						sb.Append("<a:p><a:pPr algn=\"").Append(AlignmentValue(cell.Alignment)).Append("\"/>");
						AppendRun(sb, cell.Text, cell.Style);
						sb.Append("</a:p>");
					}
					else
					{
						sb.Append("<a:p><a:endParaRPr lang=\"en-US\"/></a:p>");
					}
					sb.Append("</a:txBody><a:tcPr");
					if (cell?.ElementStyle != null)
					{
						float marL = GetStyleSizeMm(cell.ElementStyle, 15);
						float marR = GetStyleSizeMm(cell.ElementStyle, 16);
						float marT = GetStyleSizeMm(cell.ElementStyle, 17);
						float marB = GetStyleSizeMm(cell.ElementStyle, 18);
						if (!float.IsNaN(marL)) sb.Append(" marL=\"").Append(Number(marL)).Append("\"");
						if (!float.IsNaN(marR)) sb.Append(" marR=\"").Append(Number(marR)).Append("\"");
						if (!float.IsNaN(marT)) sb.Append(" marT=\"").Append(Number(marT)).Append("\"");
						if (!float.IsNaN(marB)) sb.Append(" marB=\"").Append(Number(marB)).Append("\"");
						sb.Append(" anchor=\"").Append(AnchorValue(cell.VerticalAlignment)).Append("\"");
					}
					sb.Append(">");
					if (cell?.ElementStyle != null)
					{
						Color defaultBorderColor = GetStyleColor(cell.ElementStyle, 0);
						RPLFormat.BorderStyles defaultBorderStyle = GetStyleBorderStyle(cell.ElementStyle, 5, RPLFormat.BorderStyles.None);
						float defaultBorderWidth = GetStyleSizeMm(cell.ElementStyle, 10);
						AppendCellBorder(sb, "a:lnL", cell.ElementStyle, 6, 11, 1, defaultBorderStyle, defaultBorderWidth, defaultBorderColor);
						AppendCellBorder(sb, "a:lnR", cell.ElementStyle, 7, 12, 2, defaultBorderStyle, defaultBorderWidth, defaultBorderColor);
						AppendCellBorder(sb, "a:lnT", cell.ElementStyle, 8, 13, 3, defaultBorderStyle, defaultBorderWidth, defaultBorderColor);
						AppendCellBorder(sb, "a:lnB", cell.ElementStyle, 9, 14, 4, defaultBorderStyle, defaultBorderWidth, defaultBorderColor);
						Color background = GetStyleColor(cell.ElementStyle, 34);
						if (!background.IsEmpty && background != Color.Transparent)
						{
							AppendSolidFill(sb, background);
						}
						else
						{
							sb.Append("<a:noFill/>");
						}
					}
					else
					{
						sb.Append("<a:noFill/>");
					}
					sb.Append("</a:tcPr></a:tc>");
				}
				sb.Append("</a:tr>");
			}
			sb.Append("</a:tbl></a:graphicData></a:graphic></p:graphicFrame>");
			m_currentSlide.Shapes.Add(sb.ToString());
			return true;
		}

		private static void AppendCellBorder(StringBuilder sb, string elementName, RPLElementStyle style, byte styleIndex, byte widthIndex, byte colorIndex, RPLFormat.BorderStyles defaultStyle, float defaultWidth, Color defaultColor)
		{
			RPLFormat.BorderStyles borderStyle = GetStyleBorderStyle(style, styleIndex, defaultStyle);
			float width = GetStyleSizeMm(style, widthIndex);
			if (float.IsNaN(width))
			{
				width = defaultWidth;
			}
			Color color = GetStyleColor(style, colorIndex);
			if (color.IsEmpty)
			{
				color = defaultColor;
			}
			AppendLineElement(sb, elementName, color, width, borderStyle);
		}

		internal static void WritePackage(Stream output, IReadOnlyList<PptxSlide> slides, IReadOnlyList<MediaEntry> media, float pageWidthMm, float pageHeightMm)
		{
			if (slides == null || slides.Count == 0)
			{
				throw new InvalidOperationException("PPTX rendering produced no pages.");
			}
			long slideWidthEmu = ToEmu(pageWidthMm > 0f ? pageWidthMm : 254f);
			long slideHeightEmu = ToEmu(pageHeightMm > 0f ? pageHeightMm : 190.5f);

			using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
			{
				StringBuilder contentTypes = new StringBuilder();
				contentTypes.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n");
				contentTypes.Append("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
				contentTypes.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
				contentTypes.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
				contentTypes.Append("<Default Extension=\"png\" ContentType=\"image/png\"/>");
				contentTypes.Append("<Default Extension=\"jpg\" ContentType=\"image/jpeg\"/>");
				contentTypes.Append("<Override PartName=\"/ppt/presentation.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml\"/>");
				contentTypes.Append("<Override PartName=\"/ppt/slideMasters/slideMaster1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.presentationml.slideMaster+xml\"/>");
				contentTypes.Append("<Override PartName=\"/ppt/slideLayouts/slideLayout1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.presentationml.slideLayout+xml\"/>");
				contentTypes.Append("<Override PartName=\"/ppt/theme/theme1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.theme+xml\"/>");
				for (int i = 1; i <= slides.Count; i++)
				{
					contentTypes.Append("<Override PartName=\"/ppt/slides/slide" + i.ToString(CultureInfo.InvariantCulture) + ".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.presentationml.slide+xml\"/>");
				}
				contentTypes.Append("</Types>");
				AddText(archive, "[Content_Types].xml", contentTypes.ToString());

				AddText(archive, "_rels/.rels",
					"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
					"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
					"<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"ppt/presentation.xml\"/>" +
					"</Relationships>");

				StringBuilder presentation = new StringBuilder();
				presentation.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n");
				presentation.Append("<p:presentation xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" xmlns:p=\"http://schemas.openxmlformats.org/presentationml/2006/main\">");
				presentation.Append("<p:sldMasterIdLst><p:sldMasterId id=\"2147483648\" r:id=\"rId1\"/></p:sldMasterIdLst>");
				presentation.Append("<p:sldIdLst>");
				for (int i = 0; i < slides.Count; i++)
				{
					presentation.Append("<p:sldId id=\"" + (256 + i).ToString(CultureInfo.InvariantCulture) + "\" r:id=\"rId" + (i + 2).ToString(CultureInfo.InvariantCulture) + "\"/>");
				}
				presentation.Append("</p:sldIdLst>");
				presentation.Append("<p:sldSz cx=\"" + slideWidthEmu.ToString(CultureInfo.InvariantCulture) + "\" cy=\"" + slideHeightEmu.ToString(CultureInfo.InvariantCulture) + "\"/>");
				presentation.Append("<p:notesSz cx=\"6858000\" cy=\"9144000\"/>");
				presentation.Append("</p:presentation>");
				AddText(archive, "ppt/presentation.xml", presentation.ToString());

				StringBuilder presentationRels = new StringBuilder();
				presentationRels.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n");
				presentationRels.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
				presentationRels.Append("<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/slideMaster\" Target=\"slideMasters/slideMaster1.xml\"/>");
				for (int i = 0; i < slides.Count; i++)
				{
					presentationRels.Append("<Relationship Id=\"rId" + (i + 2).ToString(CultureInfo.InvariantCulture) + "\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/slide\" Target=\"slides/slide" + (i + 1).ToString(CultureInfo.InvariantCulture) + ".xml\"/>");
				}
				presentationRels.Append("</Relationships>");
				AddText(archive, "ppt/_rels/presentation.xml.rels", presentationRels.ToString());

				AddText(archive, "ppt/slideMasters/slideMaster1.xml",
					"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
					"<p:sldMaster xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" xmlns:p=\"http://schemas.openxmlformats.org/presentationml/2006/main\">" +
					"<p:cSld><p:spTree><p:nvGrpSpPr><p:cNvPr id=\"1\" name=\"\"/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr><p:grpSpPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"0\" cy=\"0\"/><a:chOff x=\"0\" y=\"0\"/><a:chExt cx=\"0\" cy=\"0\"/></a:xfrm></p:grpSpPr></p:spTree></p:cSld>" +
					"<p:clrMap bg1=\"lt1\" tx1=\"dk1\" bg2=\"lt2\" tx2=\"dk2\" accent1=\"accent1\" accent2=\"accent2\" accent3=\"accent3\" accent4=\"accent4\" accent5=\"accent5\" accent6=\"accent6\" hlink=\"hlink\" folHlink=\"folHlink\"/>" +
					"<p:sldLayoutIdLst><p:sldLayoutId id=\"2147483649\" r:id=\"rId1\"/></p:sldLayoutIdLst>" +
					"</p:sldMaster>");
				AddText(archive, "ppt/slideMasters/_rels/slideMaster1.xml.rels",
					"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
					"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
					"<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/slideLayout\" Target=\"../slideLayouts/slideLayout1.xml\"/>" +
					"<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/theme\" Target=\"../theme/theme1.xml\"/>" +
					"</Relationships>");

				AddText(archive, "ppt/slideLayouts/slideLayout1.xml",
					"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
					"<p:sldLayout xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" xmlns:p=\"http://schemas.openxmlformats.org/presentationml/2006/main\" type=\"blank\" preserve=\"1\">" +
					"<p:cSld name=\"Blank\"><p:spTree><p:nvGrpSpPr><p:cNvPr id=\"1\" name=\"\"/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr><p:grpSpPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"0\" cy=\"0\"/><a:chOff x=\"0\" y=\"0\"/><a:chExt cx=\"0\" cy=\"0\"/></a:xfrm></p:grpSpPr></p:spTree></p:cSld>" +
					"<p:clrMapOvr><a:masterClrMapping/></p:clrMapOvr>" +
					"</p:sldLayout>");
				AddText(archive, "ppt/slideLayouts/_rels/slideLayout1.xml.rels",
					"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
					"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
					"<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/slideMaster\" Target=\"../slideMasters/slideMaster1.xml\"/>" +
					"</Relationships>");

				AddText(archive, "ppt/theme/theme1.xml",
					"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
					"<a:theme xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" name=\"Office Theme\"><a:themeElements>" +
					"<a:clrScheme name=\"Office\"><a:dk1><a:sysClr val=\"windowText\" lastClr=\"000000\"/></a:dk1><a:lt1><a:sysClr val=\"window\" lastClr=\"FFFFFF\"/></a:lt1><a:dk2><a:srgbClr val=\"1F497D\"/></a:dk2><a:lt2><a:srgbClr val=\"EEECE1\"/></a:lt2><a:accent1><a:srgbClr val=\"4F81BD\"/></a:accent1><a:accent2><a:srgbClr val=\"C0504D\"/></a:accent2><a:accent3><a:srgbClr val=\"9BBB59\"/></a:accent3><a:accent4><a:srgbClr val=\"8064A2\"/></a:accent4><a:accent5><a:srgbClr val=\"4BACC6\"/></a:accent5><a:accent6><a:srgbClr val=\"F79646\"/></a:accent6><a:hlink><a:srgbClr val=\"0000FF\"/></a:hlink><a:folHlink><a:srgbClr val=\"800080\"/></a:folHlink></a:clrScheme>" +
					"<a:fontScheme name=\"Office\"><a:majorFont><a:latin typeface=\"Calibri\"/><a:ea typeface=\"\"/><a:cs typeface=\"\"/></a:majorFont><a:minorFont><a:latin typeface=\"Calibri\"/><a:ea typeface=\"\"/><a:cs typeface=\"\"/></a:minorFont></a:fontScheme>" +
					"<a:fmtScheme name=\"Office\"><a:fillStyleLst><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:fillStyleLst>" +
					"<a:lnStyleLst><a:ln w=\"9525\"><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:ln><a:ln w=\"19050\"><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:ln><a:ln w=\"28575\"><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:ln></a:lnStyleLst>" +
					"<a:effectStyleLst><a:effectStyle><a:effectLst/></a:effectStyle><a:effectStyle><a:effectLst/></a:effectStyle><a:effectStyle><a:effectLst/></a:effectStyle></a:effectStyleLst>" +
					"<a:bgFillStyleLst><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:bgFillStyleLst>" +
					"</a:fmtScheme></a:themeElements></a:theme>");

				for (int i = 0; i < slides.Count; i++)
				{
					int slideNumber = i + 1;
					PptxSlide slide = slides[i];
					StringBuilder slideXml = new StringBuilder();
					slideXml.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n");
					slideXml.Append("<p:sld xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" xmlns:p=\"http://schemas.openxmlformats.org/presentationml/2006/main\">");
					slideXml.Append("<p:cSld><p:spTree><p:nvGrpSpPr><p:cNvPr id=\"1\" name=\"\"/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr><p:grpSpPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"0\" cy=\"0\"/><a:chOff x=\"0\" y=\"0\"/><a:chExt cx=\"0\" cy=\"0\"/></a:xfrm></p:grpSpPr>");
					foreach (string shapeXml in slide.Shapes)
					{
						slideXml.Append(shapeXml);
					}
					slideXml.Append("</p:spTree></p:cSld><p:clrMapOvr><a:masterClrMapping/></p:clrMapOvr></p:sld>");
					AddText(archive, "ppt/slides/slide" + slideNumber.ToString(CultureInfo.InvariantCulture) + ".xml", slideXml.ToString());

					StringBuilder slideRels = new StringBuilder();
					slideRels.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n");
					slideRels.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
					slideRels.Append("<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/slideLayout\" Target=\"../slideLayouts/slideLayout1.xml\"/>");
					foreach (KeyValuePair<string, string> pair in slide.MediaRelIds.OrderBy(p => p.Value, StringComparer.Ordinal))
					{
						MediaEntry mediaEntry = media.FirstOrDefault(m => m.EntryPath == pair.Key);
						string target = mediaEntry != null ? mediaEntry.RelativeFromSlides : "../media/" + Path.GetFileName(pair.Key);
						slideRels.Append("<Relationship Id=\"").Append(pair.Value).Append("\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image\" Target=\"").Append(target).Append("\"/>");
					}
					slideRels.Append("</Relationships>");
					AddText(archive, "ppt/slides/_rels/slide" + slideNumber.ToString(CultureInfo.InvariantCulture) + ".xml.rels", slideRels.ToString());
				}

				foreach (MediaEntry entry in media)
				{
					AddBytes(archive, entry.EntryPath, entry.Bytes);
				}
			}
		}

		private static void AddText(ZipArchive archive, string path, string content)
		{
			AddBytes(archive, path, Encoding.UTF8.GetBytes(content));
		}

		private static void AddBytes(ZipArchive archive, string path, byte[] content)
		{
			ZipArchiveEntry entry = archive.CreateEntry(path, CompressionLevel.Optimal);
			using Stream stream = entry.Open();
			stream.Write(content, 0, content.Length);
		}
	}
}

