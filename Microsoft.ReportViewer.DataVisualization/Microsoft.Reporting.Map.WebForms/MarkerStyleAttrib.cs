using System.Drawing;
using Microsoft.Reporting.Rendering;

namespace Microsoft.Reporting.Map.WebForms
{
	internal class MarkerStyleAttrib
	{
		public IGraphicsPath path;

		public IBrush brush;

		public MarkerStyleAttrib()
		{
			path = null;
			brush = null;
		}

		public void Dispose()
		{
			if (path != null)
			{
				path.Dispose();
			}
			if (brush != null)
			{
				brush.Dispose();
			}
		}
	}
}
