using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using Microsoft.Reporting.Rendering;

namespace Microsoft.Reporting.Chart.WebForms.Rendering.Skia
{
	/// <summary>
	/// <see cref="SetTransparentColor"/>/<see cref="SetWrapMode"/> are real (E1) — both are pure
	/// state consumed by <see cref="SkiaResourceFactory.CreateTextureBrush(IChartImage, RectangleF, IImageDrawOptions)"/>
	/// (colour-key via a per-pixel bitmap copy, wrap mode via <c>SKShaderTileMode</c>). The
	/// remaining members have no consumer yet on this backend (no <c>DrawImage(IChartImage,...)</c>
	/// overload is wired up) — still spike stubs.
	/// </summary>
	internal sealed class SkiaImageDrawOptions : IImageDrawOptions
	{
		internal Color? TransparentColor { get; private set; }

		internal WrapMode WrapMode { get; private set; } = WrapMode.Tile;

		internal float Opacity { get; private set; } = 1f;

		internal float RedScale { get; private set; } = 1f;

		internal float GreenScale { get; private set; } = 1f;

		internal float BlueScale { get; private set; } = 1f;

		internal float AlphaScale { get; private set; } = 1f;

		internal Color? ColorRemapFrom { get; private set; }

		internal Color? ColorRemapTo { get; private set; }

		internal bool HasChannelTransform => RedScale != 1f || GreenScale != 1f || BlueScale != 1f || AlphaScale != 1f || Opacity != 1f;

		internal bool HasColorRemap => ColorRemapFrom.HasValue && ColorRemapTo.HasValue;

		public void SetColorRemap(Color from, Color to)
		{
			ColorRemapFrom = from;
			ColorRemapTo = to;
		}

		public void SetTransparentColor(Color color) => TransparentColor = color;

		public void SetWrapMode(WrapMode mode) => WrapMode = mode;

		public void SetOpacity(float opacity) => Opacity = Math.Clamp(opacity, 0f, 1f);

		public void SetChannelScale(float red, float green, float blue, float alpha)
		{
			RedScale = red;
			GreenScale = green;
			BlueScale = blue;
			AlphaScale = alpha;
		}

		public void Dispose()
		{
		}
	}
}
