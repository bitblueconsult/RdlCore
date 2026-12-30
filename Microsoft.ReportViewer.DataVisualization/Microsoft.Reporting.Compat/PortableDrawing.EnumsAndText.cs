using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Numerics;

namespace System.Drawing
{
	[Flags]
	public enum FontStyle
	{
		Regular = 0,
		Bold = 1,
		Italic = 2,
		Underline = 4,
		Strikeout = 8
	}

	public enum GraphicsUnit
	{
		World = 0,
		Display = 1,
		Pixel = 2,
		Point = 3,
		Inch = 4,
		Document = 5,
		Millimeter = 6
	}

	public enum ContentAlignment
	{
		TopLeft = 1,
		TopCenter = 2,
		TopRight = 4,
		MiddleLeft = 16,
		MiddleCenter = 32,
		MiddleRight = 64,
		BottomLeft = 256,
		BottomCenter = 512,
		BottomRight = 1024
	}

	public enum StringAlignment
	{
		Near = 0,
		Center = 1,
		Far = 2
	}

	[Flags]
	public enum StringFormatFlags
	{
		DirectionRightToLeft = 0x00000001,
		DirectionVertical = 0x00000002,
		FitBlackBox = 0x00000004,
		DisplayFormatControl = 0x00000020,
		NoFontFallback = 0x00000400,
		MeasureTrailingSpaces = 0x00000800,
		NoWrap = 0x00001000,
		LineLimit = 0x00002000,
		NoClip = 0x00004000
	}

	public enum StringTrimming
	{
		None = 0,
		Character = 1,
		Word = 2,
		EllipsisCharacter = 3,
		EllipsisWord = 4,
		EllipsisPath = 5
	}

	public enum HotkeyPrefix
	{
		None = 0,
		Show = 1,
		Hide = 2
	}

	public sealed class StringFormat : IDisposable, ICloneable
	{
		public StringAlignment Alignment { get; set; }
		public StringAlignment LineAlignment { get; set; }
		public StringFormatFlags FormatFlags { get; set; }
		public StringTrimming Trimming { get; set; }
		public HotkeyPrefix HotkeyPrefix { get; set; }
		public StringDigitSubstitute DigitSubstitutionMethod { get; set; }
		public int TabStopCount => tabStops.Count;
		private readonly List<float> tabStops = new List<float>();

		public StringFormat()
		{
		}

		public StringFormat(StringFormatFlags options)
		{
			FormatFlags = options;
		}

		public StringFormat(StringFormatFlags options, int language)
		{
			FormatFlags = options;
		}

		public StringFormat(StringFormat format)
		{
			if (format != null)
			{
				Alignment = format.Alignment;
				LineAlignment = format.LineAlignment;
				FormatFlags = format.FormatFlags;
				Trimming = format.Trimming;
				HotkeyPrefix = format.HotkeyPrefix;
				DigitSubstitutionMethod = format.DigitSubstitutionMethod;
				tabStops.AddRange(format.tabStops);
			}
		}

		public static StringFormat GenericDefault => new StringFormat();

		public static StringFormat GenericTypographic => new StringFormat(StringFormatFlags.NoClip);

		public void SetTabStops(float firstTabOffset, float[] tabStops)
		{
			this.tabStops.Clear();
			if (tabStops != null)
			{
				this.tabStops.AddRange(tabStops);
			}
		}

		public float[] GetTabStops(out float firstTabOffset)
		{
			firstTabOffset = 0f;
			return tabStops.ToArray();
		}

		public void SetDigitSubstitution(int language, StringDigitSubstitute substitute)
		{
			DigitSubstitutionMethod = substitute;
		}

		public StringFormat Clone() => (StringFormat)MemberwiseClone();

		object ICloneable.Clone() => Clone();

		public void Dispose()
		{
		}
	}

	public enum StringDigitSubstitute
	{
		User = 0,
		None = 1,
		National = 2,
		Traditional = 3
	}

	public sealed class FontFamily : IDisposable
	{
		public string Name { get; }

		public FontFamily(string name)
		{
			Name = name ?? "Arial";
		}

		public FontFamily(string name, bool validate)
			: this(name)
		{
		}

		public static FontFamily GenericSansSerif => new FontFamily("Arial");

		public static FontFamily GenericSerif => new FontFamily("Times New Roman");

		public static FontFamily GenericMonospace => new FontFamily("Courier New");

		public static FontFamily[] Families => new[] { new FontFamily("Microsoft Sans Serif"), new FontFamily("Arial"), new FontFamily("Segoe UI"), new FontFamily("Times New Roman"), new FontFamily("Courier New") };

		public string GetName(int language) => Name;

		public bool IsStyleAvailable(FontStyle style) => true;

		public int GetEmHeight(FontStyle style) => 2048;

		public int GetCellAscent(FontStyle style) => 1900;

		public int GetCellDescent(FontStyle style) => 500;

		public int GetLineSpacing(FontStyle style) => 2400;

		public void Dispose()
		{
		}

		public override string ToString() => Name;

		public override bool Equals(object obj) => obj is FontFamily other && string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase);

		public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Name ?? string.Empty);

		public static implicit operator FontFamily(string name) => new FontFamily(name);
	}

	public sealed class Font : IDisposable, ICloneable
	{
		public string Name { get; }
		public string OriginalFontName { get; }
		public FontFamily FontFamily { get; }
		public float Size { get; }
		public FontStyle Style { get; }
		public GraphicsUnit Unit { get; }
		public byte GdiCharSet { get; }
		public bool GdiVerticalFont { get; }
		public bool Bold => (Style & FontStyle.Bold) != 0;
		public bool Italic => (Style & FontStyle.Italic) != 0;
		public bool Underline => (Style & FontStyle.Underline) != 0;
		public bool Strikeout => (Style & FontStyle.Strikeout) != 0;
		public float SizeInPoints => Unit switch
		{
			GraphicsUnit.Point => Size,
			GraphicsUnit.Pixel => Size * 72f / 96f,
			GraphicsUnit.Inch => Size * 72f,
			GraphicsUnit.Millimeter => Size * 72f / 25.4f,
			GraphicsUnit.Document => Size * 72f / 300f,
			_ => Size
		};

		public float Height
		{
			get
			{
				float dpi = 96f;
				return Unit switch
				{
					GraphicsUnit.Point => Size * dpi / 72f,
					GraphicsUnit.Inch => Size * dpi,
					GraphicsUnit.Millimeter => Size * dpi / 25.4f,
					GraphicsUnit.Document => Size * dpi / 300f,
					_ => Size
				};
			}
		}

		public Font(string familyName, float emSize)
			: this(familyName, emSize, FontStyle.Regular, GraphicsUnit.Point)
		{
		}

		public Font(string familyName, float emSize, FontStyle style)
			: this(familyName, emSize, style, GraphicsUnit.Point)
		{
		}

		public Font(string familyName, float emSize, FontStyle style, GraphicsUnit unit)
		{
			Name = familyName ?? "Arial";
			OriginalFontName = Name;
			FontFamily = new FontFamily(Name);
			Size = emSize;
			Style = style;
			Unit = unit;
		}

		public Font(string familyName, float emSize, FontStyle style, GraphicsUnit unit, byte gdiCharSet)
			: this(familyName, emSize, style, unit)
		{
			GdiCharSet = gdiCharSet;
		}

		public Font(string familyName, float emSize, FontStyle style, GraphicsUnit unit, byte gdiCharSet, bool gdiVerticalFont)
			: this(familyName, emSize, style, unit, gdiCharSet)
		{
			GdiVerticalFont = gdiVerticalFont;
		}

		public Font(FontFamily family, float emSize)
			: this(family?.Name, emSize, FontStyle.Regular, GraphicsUnit.Point)
		{
		}

		public Font(FontFamily family, float emSize, FontStyle style)
			: this(family?.Name, emSize, style, GraphicsUnit.Point)
		{
		}

		public Font(FontFamily family, float emSize, FontStyle style, GraphicsUnit unit)
			: this(family?.Name, emSize, style, unit)
		{
		}

		public Font(FontFamily family, float emSize, FontStyle style, GraphicsUnit unit, byte gdiCharSet)
			: this(family?.Name, emSize, style, unit, gdiCharSet)
		{
		}

		public Font(Font prototype, FontStyle newStyle)
			: this(prototype?.Name, prototype?.Size ?? 8f, newStyle, prototype?.Unit ?? GraphicsUnit.Point)
		{
		}

		public float GetHeight() => Height;

		public float GetHeight(float dpi)
		{
			return Unit switch
			{
				GraphicsUnit.Point => Size * dpi / 72f,
				GraphicsUnit.Inch => Size * dpi,
				GraphicsUnit.Millimeter => Size * dpi / 25.4f,
				GraphicsUnit.Document => Size * dpi / 300f,
				_ => Size
			};
		}

		public float GetHeight(Graphics graphics) => GetHeight(graphics?.DpiY ?? 96f);

		public IntPtr ToHfont() => IntPtr.Zero;

		public Font Clone() => new Font(this, Style);

		object ICloneable.Clone() => Clone();

		public void Dispose()
		{
		}

		public override string ToString() => $"{Name}, {Size}pt, style={Style}";

		public override bool Equals(object obj) => obj is Font other && string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase) && Size == other.Size && Style == other.Style && Unit == other.Unit;

		public override int GetHashCode() => HashCode.Combine(Name?.ToLowerInvariant(), Size, Style, Unit);
	}

	public class FontConverter : TypeConverter
	{
		public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

		public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
		{
			if (value is string text)
			{
				string[] parts = text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
				if (parts.Length >= 2 && float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float size))
				{
					return new Font(parts[0].Trim(), size);
				}
				return new Font(text.Trim(), 8f);
			}
			return base.ConvertFrom(context, culture, value);
		}

		public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
		{
			if (destinationType == typeof(string) && value is Font font)
			{
				return font.ToString();
			}
			return base.ConvertTo(context, culture, value, destinationType);
		}
	}

	[AttributeUsage(AttributeTargets.All)]
	public sealed class ToolboxBitmapAttribute : Attribute
	{
		public ToolboxBitmapAttribute(Type t)
		{
		}

		public ToolboxBitmapAttribute(Type t, string name)
		{
		}

		public ToolboxBitmapAttribute(string imageFile)
		{
		}

		public ToolboxBitmapAttribute(Type t, string name, bool foo)
		{
		}
	}
}

namespace System.Drawing.Text
{
	public enum TextRenderingHint
	{
		SystemDefault = 0,
		SingleBitPerPixelGridFit = 1,
		SingleBitPerPixel = 2,
		AntiAliasGridFit = 3,
		AntiAlias = 4,
		ClearTypeGridFit = 5
	}
}
