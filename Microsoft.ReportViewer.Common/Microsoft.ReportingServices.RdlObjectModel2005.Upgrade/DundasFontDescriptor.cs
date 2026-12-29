using System;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.ReportingServices.RdlObjectModel;

namespace Microsoft.ReportingServices.RdlObjectModel2005.Upgrade
{
	internal readonly struct DundasFontDescriptor
	{
		private static readonly Regex SizePattern = new Regex(
			@"^\s*([+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?)\s*([a-zA-Z]*)\s*$",
			RegexOptions.Compiled | RegexOptions.CultureInvariant);

		internal string FamilyName { get; }

		internal float SizeInPoints { get; }

		internal bool Bold { get; }

		internal bool Italic { get; }

		internal bool Underline { get; }

		internal bool Strikeout { get; }

		internal DundasFontDescriptor(string familyName, float sizeInPoints, bool bold, bool italic, bool underline, bool strikeout)
		{
			FamilyName = familyName;
			SizeInPoints = sizeInPoints;
			Bold = bold;
			Italic = italic;
			Underline = underline;
			Strikeout = strikeout;
		}

		internal static DundasFontDescriptor Parse(string fontString)
		{
			if (string.IsNullOrWhiteSpace(fontString))
			{
				throw new FormatException("Font string is empty.");
			}
			string[] parts = fontString.Split(',');
			if (parts.Length < 2)
			{
				throw new FormatException("Invalid font string '" + fontString + "'.");
			}
			string familyName = parts[0].Trim();
			if (familyName.Length == 0)
			{
				throw new FormatException("Font family is missing in '" + fontString + "'.");
			}
			float sizeInPoints = ParseSizeInPoints(parts[1].Trim(), fontString);
			sizeInPoints = Math.Min(Math.Max(sizeInPoints, (float)Constants.MinimumFontSize.ToPoints()), (float)Constants.MaximumFontSize.ToPoints());
			bool bold = false;
			bool italic = false;
			bool underline = false;
			bool strikeout = false;
			bool inStyle = false;
			for (int i = 2; i < parts.Length; i++)
			{
				string token = parts[i].Trim();
				if (token.Length == 0)
				{
					continue;
				}
				int equals = token.IndexOf('=');
				if (equals >= 0)
				{
					string key = token.Substring(0, equals).Trim();
					string value = token.Substring(equals + 1).Trim();
					if (key.Equals("GdiCharSet", StringComparison.OrdinalIgnoreCase))
					{
						inStyle = false;
						continue;
					}
					if (key.Equals("GdiVerticalFont", StringComparison.OrdinalIgnoreCase))
					{
						inStyle = false;
						continue;
					}
					if (key.Equals("style", StringComparison.OrdinalIgnoreCase))
					{
						inStyle = true;
						ApplyStyleTokens(value, fontString, ref bold, ref italic, ref underline, ref strikeout);
						continue;
					}
					inStyle = false;
					continue;
				}
				if (token.Equals("GdiVerticalFont", StringComparison.OrdinalIgnoreCase))
				{
					inStyle = false;
					continue;
				}
				if (inStyle)
				{
					ApplyStyleTokens(token, fontString, ref bold, ref italic, ref underline, ref strikeout);
				}
			}
			return new DundasFontDescriptor(familyName, sizeInPoints, bold, italic, underline, strikeout);
		}

		private static void ApplyStyleTokens(string value, string fontString, ref bool bold, ref bool italic, ref bool underline, ref bool strikeout)
		{
			if (string.IsNullOrWhiteSpace(value))
			{
				return;
			}
			string[] tokens = value.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
			foreach (string token in tokens)
			{
				if (token.Equals("Regular", StringComparison.OrdinalIgnoreCase))
				{
					bold = false;
					italic = false;
					underline = false;
					strikeout = false;
				}
				else if (token.Equals("Bold", StringComparison.OrdinalIgnoreCase))
				{
					bold = true;
				}
				else if (token.Equals("Italic", StringComparison.OrdinalIgnoreCase))
				{
					italic = true;
				}
				else if (token.Equals("Underline", StringComparison.OrdinalIgnoreCase))
				{
					underline = true;
				}
				else if (token.Equals("Strikeout", StringComparison.OrdinalIgnoreCase))
				{
					strikeout = true;
				}
				else
				{
					throw new FormatException("Unknown font style '" + token + "' in '" + fontString + "'.");
				}
			}
		}

		private static float ParseSizeInPoints(string sizeText, string fontString)
		{
			Match match = SizePattern.Match(sizeText);
			if (!match.Success || !float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
			{
				throw new FormatException("Invalid font size '" + sizeText + "' in '" + fontString + "'.");
			}
			string unit = match.Groups[2].Value.ToLowerInvariant();
			switch (unit)
			{
			case "":
			case "pt":
				return value;
			case "px":
				return value * 0.75f;
			case "in":
				return value * 72f;
			case "cm":
				return value * 72f / 2.54f;
			case "mm":
				return value * 72f / 25.4f;
			default:
				throw new FormatException("Unsupported font size unit '" + unit + "' in '" + fontString + "'.");
			}
		}
	}
}
