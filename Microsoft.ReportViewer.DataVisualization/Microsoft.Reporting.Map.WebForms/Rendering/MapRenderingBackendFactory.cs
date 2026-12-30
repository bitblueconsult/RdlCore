using System;
using Microsoft.Reporting.Map.WebForms.Rendering;
using Microsoft.Reporting.Map.WebForms.Rendering.Skia;

namespace Microsoft.Reporting.Map.WebForms
{
	internal static class MapRenderingBackendFactory
	{
		internal static IMapRenderSurfaceFactory CreateRenderSurfaceFactory() =>
			new SkiaMapRenderSurfaceFactory();

		internal static IMapDrawingResourceFactory CreateDrawingResourceFactory() =>
			new SkiaMapResourceFactory();
	}
}
