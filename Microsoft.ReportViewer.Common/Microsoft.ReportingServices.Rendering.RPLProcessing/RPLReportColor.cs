using System;
using System.Drawing;

namespace Microsoft.ReportingServices.Rendering.RPLProcessing
{
	internal sealed class RPLReportColor
	{
		private string m_color;

		private Color m_GDIColor = Color.Empty;

		public RPLReportColor(string color)
		{
			m_color = color;
			ParseColor();
		}

		public override string ToString()
		{
			return m_color;
		}

		public Color ToColor()
		{
			return m_GDIColor;
		}

		private void ParseColor()
		{
			if (string.IsNullOrEmpty(m_color))
			{
				m_GDIColor = Color.Empty;
			}
			else if (m_color.Length == 7 && m_color[0] == '#' && IsHexColor(m_color))
			{
				ColorFromArgb();
			}
			else
			{
				m_GDIColor = Color.FromName(m_color);
			}
		}

		private static bool IsHexColor(string color)
		{
			for (int i = 1; i < 7; i++)
			{
				char c = color[i];
				bool isHex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
				if (!isHex)
				{
					return false;
				}
			}
			return true;
		}

		private static int ParseHexByte(string color, int offset)
		{
			int high = HexValue(color[offset]);
			int low = HexValue(color[offset + 1]);
			return (high << 4) | low;
		}

		private static int HexValue(char c)
		{
			if (c >= '0' && c <= '9')
			{
				return c - '0';
			}
			if (c >= 'a' && c <= 'f')
			{
				return c - 'a' + 10;
			}
			return c - 'A' + 10;
		}

		private void ColorFromArgb()
		{
			try
			{
				int red = ParseHexByte(m_color, 1);
				int green = ParseHexByte(m_color, 3);
				int blue = ParseHexByte(m_color, 5);
				m_GDIColor = Color.FromArgb(red, green, blue);
			}
			catch
			{
				m_GDIColor = Color.FromArgb(0, 0, 0);
			}
		}
	}
}
