using System;
using System.IO;
using Microsoft.Reporting.Map.WebForms.Rendering;

namespace Microsoft.Reporting.Map.WebForms
{
	internal interface IMapRenderSurface : IDisposable
	{
		int Width { get; }

		int Height { get; }

		float DpiX { get; }

		float DpiY { get; }

		IMapDrawingResourceFactory CreateResourceFactory();

		void Bind(MapGraphics graphics);

		void Encode(Stream stream, MapImageFormat format);
	}

	internal interface IMapRenderSurfaceFactory
	{
		IMapRenderSurface CreateRasterSurface(int width, int height, float dpiX, float dpiY);

		bool SupportsMetafile { get; }
	}
}
