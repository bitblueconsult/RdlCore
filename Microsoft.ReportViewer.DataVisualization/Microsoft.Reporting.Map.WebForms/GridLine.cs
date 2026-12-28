using System.Drawing;
using Microsoft.Reporting.Rendering;

namespace Microsoft.Reporting.Map.WebForms
{
	internal struct GridLine
	{
		public GridType GridType;

		public PointF[] Points;

		public IGraphicsPath Path;

		public RectangleF LabelRect;

		public double Coordinate;

		public PointF[] SelectionMarkerPositions;

		public void Dispose()
		{
			if (Path != null)
			{
				Path.Dispose();
			}
		}
	}
}
