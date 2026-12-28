using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Microsoft.Reporting.Rendering;

namespace Microsoft.Reporting.Map.WebForms
{
	internal class SunkenBorder : IBorderType
	{
		protected float defaultRadiusSize = 15f;

		protected float outsideShadowRate = 0.9f;

		protected bool sunken = true;

		protected bool drawBottomShadow = true;

		protected bool drawOutsideTopLeftShadow;

		protected float[] cornerRadius = new float[8]
		{
			15f,
			15f,
			15f,
			15f,
			15f,
			15f,
			15f,
			15f
		};

		protected SizeF sizeLeftTop = SizeF.Empty;

		protected SizeF sizeRightBottom = SizeF.Empty;

		protected bool drawScrews;

		public virtual string Name => "Sunken";

		public virtual RectangleF GetTitlePositionInBorder()
		{
			return RectangleF.Empty;
		}

		public virtual void AdjustAreasPosition(MapGraphics graph, ref RectangleF areasRect)
		{
			SizeF size = new SizeF(sizeLeftTop);
			SizeF size2 = new SizeF(sizeRightBottom);
			size.Width += defaultRadiusSize * 0.7f;
			size.Height += defaultRadiusSize * 0.85f;
			size2.Width += defaultRadiusSize * 0.7f;
			size2.Height += defaultRadiusSize * 0.7f;
			size = graph.GetRelativeSize(size);
			size2 = graph.GetRelativeSize(size2);
			if (size.Width > 30f)
			{
				size.Width = 0f;
			}
			if (size.Height > 30f)
			{
				size.Height = 0f;
			}
			if (size2.Width > 30f)
			{
				size2.Width = 0f;
			}
			if (size2.Height > 30f)
			{
				size2.Height = 0f;
			}
			areasRect.X += size.Width;
			areasRect.Width -= Math.Min(areasRect.Width, size.Width + size2.Width);
			areasRect.Y += size.Height;
			areasRect.Height -= Math.Min(areasRect.Height, size.Height + size2.Height);
			if (areasRect.Right > 100f)
			{
				if (areasRect.Width > 100f - areasRect.Right)
				{
					areasRect.Width -= 100f - areasRect.Right;
				}
				else
				{
					areasRect.X -= 100f - areasRect.Right;
				}
			}
			if (areasRect.Bottom > 100f)
			{
				if (areasRect.Height > 100f - areasRect.Bottom)
				{
					areasRect.Height -= 100f - areasRect.Bottom;
				}
				else
				{
					areasRect.Y -= 100f - areasRect.Bottom;
				}
			}
		}

		public virtual void DrawBorder(MapGraphics graph, Frame borderSkin, RectangleF rect, Color backColor, MapHatchStyle backHatchStyle, string backImage, MapImageWrapMode backImageMode, Color backImageTranspColor, MapImageAlign backImageAlign, GradientType backGradientType, Color backSecondaryColor, Color borderColor, int borderWidth, MapDashStyle borderStyle)
		{
			RectangleF rectangleF = MapGraphics.Round(rect);
			RectangleF rectangleF2 = rectangleF;
			float num = 0.3f + 0.4f * (float)(borderSkin.PageColor.R + borderSkin.PageColor.G + borderSkin.PageColor.B) / 765f;
			Color color = Color.FromArgb((int)((float)(int)backColor.R * num), (int)((float)(int)backColor.G * num), (int)((float)(int)backColor.B * num));
			num += 0.2f;
			Color centerColor = Color.FromArgb((int)((float)(int)borderSkin.PageColor.R * num), (int)((float)(int)borderSkin.PageColor.G * num), (int)((float)(int)borderSkin.PageColor.B * num));
			if (borderSkin.PageColor == Color.Transparent)
			{
				centerColor = Color.FromArgb(60, 0, 0, 0);
			}
			Color.FromArgb((int)((float)(int)backColor.R * num), (int)((float)(int)backColor.G * num), (int)((float)(int)backColor.B * num));
			float val = defaultRadiusSize;
			val = Math.Max(val, 2f);
			val = Math.Min(val, rect.Width / 2f);
			val = Math.Min(val, rect.Height / 2f);
			val = (float)Math.Ceiling(val);
			using (IBrush pageBrush = graph.ResourceFactory.CreateSolidBrush(borderSkin.PageColor))
			{
				graph.FillRectangle(pageBrush, rect);
			}
			if (drawOutsideTopLeftShadow)
			{
				rectangleF2 = rectangleF;
				rectangleF2.X -= val * 0.3f;
				rectangleF2.Y -= val * 0.3f;
				rectangleF2.Width -= val * 0.3f;
				rectangleF2.Height -= val * 0.3f;
				graph.DrawRoundedRectShadowAbs(rectangleF2, cornerRadius, val, Color.FromArgb(128, Color.Black), borderSkin.PageColor, outsideShadowRate);
			}
			rectangleF2 = rectangleF;
			rectangleF2.X += val * 0.3f;
			rectangleF2.Y += val * 0.3f;
			rectangleF2.Width -= val * 0.3f;
			rectangleF2.Height -= val * 0.3f;
			graph.DrawRoundedRectShadowAbs(rectangleF2, cornerRadius, val, centerColor, borderSkin.PageColor, outsideShadowRate);
			rectangleF2 = rectangleF;
			rectangleF2.Width -= val * 0.3f;
			rectangleF2.Height -= val * 0.3f;
			IGraphicsPath graphicsPath = graph.CreateRoundedRectPath(rectangleF2, cornerRadius);
			graph.DrawPathAbs(graphicsPath, backColor, backHatchStyle, backImage, backImageMode, backImageTranspColor, backImageAlign, backGradientType, backSecondaryColor, borderColor, borderWidth, borderStyle, PenAlignment.Inset);
			graphicsPath?.Dispose();
			if (drawScrews)
			{
				RectangleF empty = RectangleF.Empty;
				float num2 = val * 0.4f;
				empty.X = rectangleF2.X + num2;
				empty.Y = rectangleF2.Y + num2;
				empty.Width = val * 0.55f;
				empty.Height = empty.Width;
				DrawScrew(graph, empty);
				empty.X = rectangleF2.Right - num2 - empty.Width;
				DrawScrew(graph, empty);
				empty.X = rectangleF2.Right - num2 - empty.Width;
				empty.Y = rectangleF2.Bottom - num2 - empty.Height;
				DrawScrew(graph, empty);
				empty.X = rectangleF2.X + num2;
				empty.Y = rectangleF2.Bottom - num2 - empty.Height;
				DrawScrew(graph, empty);
			}
			if (drawBottomShadow)
			{
				rectangleF2 = rectangleF;
				rectangleF2.Width -= val * 0.3f;
				rectangleF2.Height -= val * 0.3f;
				using (IGraphicsPath outerPath = graph.CreateRoundedRectPath(new RectangleF(rectangleF2.X - val, rectangleF2.Y - val, rectangleF2.Width + 0.5f * val, rectangleF2.Height + 0.5f * val), cornerRadius))
				using (IGraphicsPath innerPath = graph.CreateRoundedRectPath(rectangleF2, cornerRadius))
				{
					GraphicsState clipState = graph.Save();
					graph.SetClip(outerPath, CombineMode.Intersect);
					graph.SetClip(innerPath, CombineMode.Exclude);
					rectangleF2.X -= 0.5f * val;
					rectangleF2.Width += 0.5f * val;
					rectangleF2.Y -= 0.5f * val;
					rectangleF2.Height += 0.5f * val;
					graph.DrawRoundedRectShadowAbs(rectangleF2, cornerRadius, val, Color.Transparent, Color.FromArgb(175, sunken ? Color.White : color), 1f);
					graph.Restore(clipState);
				}
			}
			rectangleF2 = rectangleF;
			rectangleF2.Width -= val * 0.3f;
			rectangleF2.Height -= val * 0.3f;
			using (IGraphicsPath outerPath2 = graph.CreateRoundedRectPath(new RectangleF(rectangleF2.X + val * 0.5f, rectangleF2.Y + val * 0.5f, rectangleF2.Width - 0.2f * val, rectangleF2.Height - 0.2f * val), cornerRadius))
			{
				RectangleF rect2 = rectangleF2;
				rect2.Width += val;
				rect2.Height += val;
				using (IGraphicsPath complementPath = graph.CreateRoundedRectPath(rect2, cornerRadius))
				using (IGraphicsPath intersectPath = graph.CreateRoundedRectPath(rectangleF2, cornerRadius))
				{
					GraphicsState clipState2 = graph.Save();
					graph.SetClip(outerPath2, CombineMode.Intersect);
					graph.SetClip(complementPath, CombineMode.Exclude);
					graph.SetClip(intersectPath, CombineMode.Intersect);
					graph.DrawRoundedRectShadowAbs(rect2, cornerRadius, val, Color.Transparent, Color.FromArgb(175, sunken ? color : Color.White), 1f);
					graph.Restore(clipState2);
				}
			}
		}

		public bool IsVisible(MapGraphics g)
		{
			RectangleF areasRect = new RectangleF(0f, 0f, 100f, 100f);
			AdjustAreasPosition(g, ref areasRect);
			return !g.GetAbsoluteRectangle(areasRect).Contains(g.GetClipBounds());
		}

		private void DrawScrew(MapGraphics graph, RectangleF rect)
		{
			using (IPen pen = graph.ResourceFactory.CreatePen(Color.FromArgb(128, 255, 255, 255), 1f))
			{
				graph.DrawEllipse(pen, rect.X, rect.Y, rect.Width, rect.Height);
				graph.DrawLine(pen, rect.X + 2f, rect.Y + rect.Height - 2f, rect.Right - 2f, rect.Y + 2f);
			}
			using (IPen pen2 = graph.ResourceFactory.CreatePen(Color.FromArgb(128, Color.Black), 1f))
			{
				graph.DrawEllipse(pen2, rect.X + 1f, rect.Y + 1f, rect.Width, rect.Height);
				graph.DrawLine(pen2, rect.X + 3f, rect.Y + rect.Height - 1f, rect.Right - 1f, rect.Y + 3f);
			}
		}
	}
}
