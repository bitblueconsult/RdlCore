using System.Drawing.Drawing2D;

namespace Microsoft.Reporting.Map.WebForms
{
	internal class ImageSmoothingState
	{
		public MapGraphics g;

		private SmoothingMode oldSmoothingMode;

		private CompositingQuality compositingQuality;

		private InterpolationMode oldInterpolationMode;

		public ImageSmoothingState(MapGraphics g)
		{
			this.g = g;
		}

		public void Set()
		{
			oldSmoothingMode = g.SmoothingMode;
			compositingQuality = g.CompositingQuality;
			oldInterpolationMode = g.InterpolationMode;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.CompositingQuality = CompositingQuality.HighQuality;
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
		}

		public void Restore()
		{
			g.SmoothingMode = oldSmoothingMode;
			g.CompositingQuality = compositingQuality;
			g.InterpolationMode = oldInterpolationMode;
		}
	}
}
