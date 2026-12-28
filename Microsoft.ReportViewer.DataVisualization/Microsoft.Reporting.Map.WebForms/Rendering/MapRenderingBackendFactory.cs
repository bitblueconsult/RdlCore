using System;
using Microsoft.Reporting.Map.WebForms.Rendering;
using Microsoft.Reporting.Map.WebForms.Rendering.Gdi;
using Microsoft.Reporting.Map.WebForms.Rendering.Skia;

namespace Microsoft.Reporting.Map.WebForms
{
	internal static class MapRenderingBackendFactory
	{
		internal static IMapRenderSurfaceFactory CreateRenderSurfaceFactory() =>
			OperatingSystem.IsWindows() ? new GdiMapRenderSurfaceFactory() : new SkiaMapRenderSurfaceFactory();

		internal static IMapDrawingResourceFactory CreateDrawingResourceFactory() =>
			OperatingSystem.IsWindows() ? new GdiMapResourceFactory() : new SkiaMapResourceFactory();
	}
}
