using Microsoft.Reporting.Map.WebForms.Rendering;

namespace Microsoft.Reporting.Map.WebForms
{
	internal delegate TileLoadResult LoadTilesHandler(Layer layer, string[,] tileUrls, IMapDrawingResourceFactory factory);
}
