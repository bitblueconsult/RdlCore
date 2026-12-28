using System;
using System.Collections.Generic;
using System.Globalization;

namespace Microsoft.ReportingServices.OnDemandReportRendering
{
	internal enum WktGeometryKind
	{
		Point,
		MultiPoint,
		LineString,
		MultiLineString,
		Polygon,
		MultiPolygon
	}

	internal sealed class WktGeometry
	{
		internal WktGeometryKind Kind;

		internal List<Microsoft.Reporting.Map.WebForms.MapPoint> Points = new List<Microsoft.Reporting.Map.WebForms.MapPoint>();

		internal List<List<Microsoft.Reporting.Map.WebForms.MapPoint>> LineStrings = new List<List<Microsoft.Reporting.Map.WebForms.MapPoint>>();

		internal List<List<List<Microsoft.Reporting.Map.WebForms.MapPoint>>> Polygons = new List<List<List<Microsoft.Reporting.Map.WebForms.MapPoint>>>();
	}

	/// <summary>
	/// Minimal WKT (well-known text) geometry parser. Added to fix the empty/dead-code spatial-element
	/// population stubs documented in tasks/map-spatial-data-population-gap.md. Supports POINT,
	/// MULTIPOINT, LINESTRING, MULTILINESTRING, POLYGON and MULTIPOLYGON (2D; optional Z/M ordinates
	/// are ignored).
	/// </summary>
	internal static class WktGeometryParser
	{
		internal static bool TryParsePoint(string wkt, out Microsoft.Reporting.Map.WebForms.MapPoint point)
		{
			point = default(Microsoft.Reporting.Map.WebForms.MapPoint);
			if (!TryParse(wkt, out WktGeometry geometry) || geometry.Kind != WktGeometryKind.Point || geometry.Points.Count == 0)
			{
				return false;
			}
			point = geometry.Points[0];
			return true;
		}

		internal static bool TryParse(string wkt, out WktGeometry geometry)
		{
			geometry = null;
			if (string.IsNullOrWhiteSpace(wkt))
			{
				return false;
			}
			Reader reader = new Reader(wkt.Trim());
			if (!reader.TryReadKeyword(out string keyword))
			{
				return false;
			}
			if (reader.TryReadKeyword("Z") || reader.TryReadKeyword("M") || reader.TryReadKeyword("ZM"))
			{
				reader.SkipWhitespace();
			}
			WktGeometry result = new WktGeometry();
			switch (keyword)
			{
			case "POINT":
				result.Kind = WktGeometryKind.Point;
				if (!reader.TryReadParenthesized(delegate
				{
					if (!reader.TryReadCoordinate(out Microsoft.Reporting.Map.WebForms.MapPoint point, out bool _))
					{
						return false;
					}
					result.Points.Add(point);
					return true;
				}))
				{
					return false;
				}
				geometry = result;
				return result.Points.Count == 1;
			case "MULTIPOINT":
				result.Kind = WktGeometryKind.MultiPoint;
				if (!reader.TryReadParenthesized(() => reader.TryReadCoordinateList(result.Points, allowParenthesizedItems: true)))
				{
					return false;
				}
				geometry = result;
				return result.Points.Count > 0;
			case "LINESTRING":
			{
				result.Kind = WktGeometryKind.LineString;
				List<Microsoft.Reporting.Map.WebForms.MapPoint> line = new List<Microsoft.Reporting.Map.WebForms.MapPoint>();
				if (!reader.TryReadParenthesized(() => reader.TryReadCoordinateList(line, allowParenthesizedItems: false)))
				{
					return false;
				}
				result.LineStrings.Add(line);
				geometry = result;
				return line.Count > 0;
			}
			case "MULTILINESTRING":
			{
				result.Kind = WktGeometryKind.MultiLineString;
				if (!reader.TryReadParenthesized(() => reader.TryReadNestedCoordinateLists(result.LineStrings)))
				{
					return false;
				}
				geometry = result;
				return result.LineStrings.Count > 0;
			}
			case "POLYGON":
			{
				result.Kind = WktGeometryKind.Polygon;
				List<List<Microsoft.Reporting.Map.WebForms.MapPoint>> rings = new List<List<Microsoft.Reporting.Map.WebForms.MapPoint>>();
				if (!reader.TryReadParenthesized(() => reader.TryReadNestedCoordinateLists(rings)))
				{
					return false;
				}
				result.Polygons.Add(rings);
				geometry = result;
				return rings.Count > 0;
			}
			case "MULTIPOLYGON":
			{
				result.Kind = WktGeometryKind.MultiPolygon;
				if (!reader.TryReadParenthesized(() => reader.TryReadPolygonList(result.Polygons)))
				{
					return false;
				}
				geometry = result;
				return result.Polygons.Count > 0;
			}
			default:
				return false;
			}
		}

		private sealed class Reader
		{
			private readonly string text;
			private int position;

			internal Reader(string text)
			{
				this.text = text;
			}

			internal void SkipWhitespace()
			{
				while (position < text.Length && char.IsWhiteSpace(text[position]))
				{
					position++;
				}
			}

			internal bool TryReadKeyword(out string keyword)
			{
				keyword = null;
				SkipWhitespace();
				int start = position;
				while (position < text.Length && char.IsLetter(text[position]))
				{
					position++;
				}
				if (position == start)
				{
					return false;
				}
				keyword = text.Substring(start, position - start).ToUpperInvariant();
				return true;
			}

			internal bool TryReadKeyword(string expected)
			{
				int saved = position;
				if (TryReadKeyword(out string keyword) && keyword == expected)
				{
					return true;
				}
				position = saved;
				return false;
			}

			private bool TryConsume(char expected)
			{
				SkipWhitespace();
				if (position < text.Length && text[position] == expected)
				{
					position++;
					return true;
				}
				return false;
			}

			internal bool TryReadParenthesized(Func<bool> inner)
			{
				if (!TryConsume('('))
				{
					return false;
				}
				if (!inner())
				{
					return false;
				}
				return TryConsume(')');
			}

			internal bool TryReadCoordinate(out Microsoft.Reporting.Map.WebForms.MapPoint point, out bool any)
			{
				point = default(Microsoft.Reporting.Map.WebForms.MapPoint);
				any = false;
				double x;
				if (!TryReadNumber(out x))
				{
					return false;
				}
				double y;
				if (!TryReadNumber(out y))
				{
					return false;
				}
				point = new Microsoft.Reporting.Map.WebForms.MapPoint(x, y);
				any = true;
				while (true)
				{
					int saved = position;
					if (!TryReadNumber(out double _))
					{
						position = saved;
						break;
					}
				}
				return true;
			}

			internal bool TryReadCoordinateList(List<Microsoft.Reporting.Map.WebForms.MapPoint> points, bool allowParenthesizedItems)
			{
				while (true)
				{
					SkipWhitespace();
					bool needClose = allowParenthesizedItems && position < text.Length && text[position] == '(';
					if (needClose && !TryConsume('('))
					{
						return false;
					}
					if (!TryReadCoordinate(out Microsoft.Reporting.Map.WebForms.MapPoint point, out bool _))
					{
						return false;
					}
					points.Add(point);
					if (needClose && !TryConsume(')'))
					{
						return false;
					}
					SkipWhitespace();
					if (!TryConsume(','))
					{
						return true;
					}
				}
			}

			internal bool TryReadNestedCoordinateLists(List<List<Microsoft.Reporting.Map.WebForms.MapPoint>> lists)
			{
				SkipWhitespace();
				do
				{
					List<Microsoft.Reporting.Map.WebForms.MapPoint> list = new List<Microsoft.Reporting.Map.WebForms.MapPoint>();
					if (!TryReadParenthesized(() => TryReadCoordinateList(list, allowParenthesizedItems: false)))
					{
						return false;
					}
					lists.Add(list);
					SkipWhitespace();
				}
				while (TryConsume(','));
				return lists.Count > 0;
			}

			internal bool TryReadPolygonList(List<List<List<Microsoft.Reporting.Map.WebForms.MapPoint>>> polygons)
			{
				SkipWhitespace();
				do
				{
					List<List<Microsoft.Reporting.Map.WebForms.MapPoint>> rings = new List<List<Microsoft.Reporting.Map.WebForms.MapPoint>>();
					if (!TryReadParenthesized(() => TryReadNestedCoordinateLists(rings)))
					{
						return false;
					}
					polygons.Add(rings);
					SkipWhitespace();
				}
				while (TryConsume(','));
				return polygons.Count > 0;
			}

			private bool TryReadNumber(out double value)
			{
				SkipWhitespace();
				int start = position;
				while (position < text.Length && (char.IsDigit(text[position]) || text[position] == '+' || text[position] == '-' || text[position] == '.' || text[position] == 'e' || text[position] == 'E'))
				{
					position++;
				}
				value = 0.0;
				if (position == start)
				{
					return false;
				}
				string token = text.Substring(start, position - start);
				if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
				{
					return false;
				}
				return true;
			}
		}
	}
}
