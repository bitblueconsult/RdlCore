using System;
using System.Collections.Generic;
using Microsoft.Reporting.Map.WebForms;

namespace Microsoft.ReportingServices.OnDemandReportRendering
{
	internal static class SpatialGeometryBuilder
	{
		internal static bool TryApplyGeometry(ISpatialElement element, string wkt)
		{
			if (element == null || !WktGeometryParser.TryParse(wkt, out WktGeometry geometry))
			{
				return false;
			}
			if (element is Symbol symbol)
			{
				if ((geometry.Kind == WktGeometryKind.Point || geometry.Kind == WktGeometryKind.MultiPoint) && geometry.Points.Count > 0)
				{
					symbol.SetPoints(geometry.Points.ToArray());
					return true;
				}
				return false;
			}
			if (element is Path path)
			{
				if (geometry.Kind != WktGeometryKind.LineString && geometry.Kind != WktGeometryKind.MultiLineString)
				{
					return false;
				}
				List<Microsoft.Reporting.Map.WebForms.MapPoint> allPoints = new List<Microsoft.Reporting.Map.WebForms.MapPoint>();
				List<PathSegment> segments = new List<PathSegment>();
				foreach (List<Microsoft.Reporting.Map.WebForms.MapPoint> line in geometry.LineStrings)
				{
					if (line == null || line.Count < 2)
					{
						continue;
					}
					segments.Add(new PathSegment
					{
						Type = SegmentType.PolyLine,
						Length = line.Count
					});
					allPoints.AddRange(line);
				}
				if (segments.Count == 0)
				{
					return false;
				}
				path.AddSegments(allPoints.ToArray(), segments.ToArray());
				return true;
			}
			if (element is Shape shape)
			{
				if (geometry.Kind != WktGeometryKind.Polygon && geometry.Kind != WktGeometryKind.MultiPolygon)
				{
					return false;
				}
				List<Microsoft.Reporting.Map.WebForms.MapPoint> allPoints = new List<Microsoft.Reporting.Map.WebForms.MapPoint>();
				List<ShapeSegment> segments = new List<ShapeSegment>();
				foreach (List<List<Microsoft.Reporting.Map.WebForms.MapPoint>> polygon in geometry.Polygons)
				{
					foreach (List<Microsoft.Reporting.Map.WebForms.MapPoint> ring in polygon)
					{
						List<Microsoft.Reporting.Map.WebForms.MapPoint> normalizedRing = NormalizeRing(ring);
						if (normalizedRing.Count < 3)
						{
							continue;
						}
						segments.Add(new ShapeSegment
						{
							Type = SegmentType.Polygon,
							Length = normalizedRing.Count
						});
						allPoints.AddRange(normalizedRing);
					}
				}
				if (segments.Count == 0)
				{
					return false;
				}
				shape.AddSegments(allPoints.ToArray(), segments.ToArray());
				return true;
			}
			return false;
		}

		private static List<Microsoft.Reporting.Map.WebForms.MapPoint> NormalizeRing(List<Microsoft.Reporting.Map.WebForms.MapPoint> ring)
		{
			List<Microsoft.Reporting.Map.WebForms.MapPoint> result = new List<Microsoft.Reporting.Map.WebForms.MapPoint>(ring ?? new List<Microsoft.Reporting.Map.WebForms.MapPoint>());
			if (result.Count > 1 && result[0].X == result[result.Count - 1].X && result[0].Y == result[result.Count - 1].Y)
			{
				result.RemoveAt(result.Count - 1);
			}
			return result;
		}
	}
}
