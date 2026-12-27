using Microsoft.Reporting.Chart.WebForms.Rendering.Skia;

namespace Microsoft.Reporting.Chart.WebForms.Rendering
{
	internal static class ChartRenderingBackendFactory
	{
		internal static IRenderSurfaceFactory CreateRenderSurfaceFactory() => new SkiaRenderSurfaceFactory();

		internal static ChartGraphics CreateChartGraphics(CommonElements common) =>
			new ChartGraphics(common, new SkiaResourceFactory()) { ActiveRenderingType = RenderingType.Skia };
	}
}
