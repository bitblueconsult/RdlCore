using Microsoft.Reporting.Map.WebForms.Rendering;
using System;
using System.Drawing;
using Microsoft.Reporting.Rendering;

namespace Microsoft.Reporting.Map.WebForms
{
	/// <summary>
	/// Stores a model font as either an explicitly supplied <see cref="Font"/> (Windows/WinForms
	/// callers) or a portable family/size/style descriptor. Render paths call
	/// <see cref="CreateResource"/> so non-Windows backends never need to construct a GDI+ Font.
	/// </summary>
	internal struct MapFontDescriptor
	{
		private Font explicitFont;
		private string family;
		private float size;
		private FontStyle style;

		internal MapFontDescriptor(string family, float size, FontStyle style = FontStyle.Regular)
		{
			explicitFont = null;
			this.family = family;
			this.size = size;
			this.style = style;
		}

		internal static MapFontDescriptor Default(string family, float size, FontStyle style = FontStyle.Regular) =>
			new MapFontDescriptor(family, size, style);

		internal Font ExplicitFont => explicitFont;

		internal string Family => family;

		internal float Size => size;

		internal FontStyle Style => style;

		internal void SetFont(Font value)
		{
			if (value == null)
			{
				explicitFont = null;
				return;
			}
			explicitFont = value;
			family = value.FontFamily.Name;
			size = value.Size;
			style = value.Style;
		}

		internal void SetDescriptor(string familyName, float sizeInPoints, FontStyle fontWeightStyle)
		{
			explicitFont = null;
			family = familyName;
			size = sizeInPoints;
			style = fontWeightStyle;
		}

		internal IChartFont CreateResource(IMapDrawingResourceFactory factory)
		{
			if (explicitFont != null)
			{
				return factory.WrapFont(explicitFont);
			}
			return factory.CreateFont(family, size, style);
		}

		internal Font GetConcreteFont()
		{
			if (explicitFont != null)
			{
				return explicitFont;
			}
			if (!OperatingSystem.IsWindows())
			{
				return null;
			}
			return new Font(family, size, style);
		}

		internal bool IsDefault(string defaultFamily, float defaultSize, FontStyle defaultStyle = FontStyle.Regular)
		{
			if (explicitFont == null)
			{
				return true;
			}
			return explicitFont.FontFamily.Name == defaultFamily
				&& explicitFont.Size == defaultSize
				&& explicitFont.Style == defaultStyle;
		}
	}
}
