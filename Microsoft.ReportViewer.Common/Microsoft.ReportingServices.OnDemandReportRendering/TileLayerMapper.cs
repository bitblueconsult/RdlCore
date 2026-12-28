using Microsoft.Reporting.Map.WebForms;
using Microsoft.Reporting.Map.WebForms.Rendering;
using Microsoft.Reporting.Rendering;
using Microsoft.ReportingServices.Common;
using Microsoft.ReportingServices.ReportProcessing;
using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;

namespace Microsoft.ReportingServices.OnDemandReportRendering
{
	internal class TileLayerMapper
	{
		private bool m_success;

		private Map m_map;

		private MapControl m_coreMap;

		private Dictionary<string, MapTileLayer> m_mapTileLayers;

		internal TileLayerMapper(Map map, MapControl coreMap)
		{
			m_map = map;
			m_coreMap = coreMap;
			m_mapTileLayers = new Dictionary<string, MapTileLayer>();
			m_coreMap.mapCore.LoadTilesHandler = LoadTilesHandler;
			m_coreMap.mapCore.SaveTilesHandler = SaveTilesHandler;
		}

		internal void AddLayer(MapTileLayer mapTileLayer)
		{
			m_mapTileLayers.Add(mapTileLayer.Name, mapTileLayer);
			m_coreMap.Layers[mapTileLayer.Name].TileSystem = GetTileSystem(mapTileLayer);
			m_coreMap.Layers[mapTileLayer.Name].UseSecureConnectionForTiles = GetUseSecureConnection(mapTileLayer);
		}

		private bool GetUseSecureConnection(MapTileLayer mapTileLayer)
		{
			ReportBoolProperty useSecureConnection = mapTileLayer.UseSecureConnection;
			if (useSecureConnection == null)
			{
				return false;
			}
			if (!useSecureConnection.IsExpression)
			{
				return useSecureConnection.Value;
			}
			return mapTileLayer.Instance.UseSecureConnection;
		}

		private TileSystem GetTileSystem(MapTileLayer mapTileLayer)
		{
			ReportEnumProperty<MapTileStyle> tileStyle = mapTileLayer.TileStyle;
			MapTileStyle mapTileStyle = MapTileStyle.Road;
			if (tileStyle != null)
			{
				mapTileStyle = (tileStyle.IsExpression ? mapTileLayer.Instance.TileStyle : tileStyle.Value);
			}
			switch (mapTileStyle)
			{
			case MapTileStyle.Aerial:
				return TileSystem.VirtualEarthAerial;
			case MapTileStyle.Hybrid:
				return TileSystem.VirtualEarthHybrid;
			default:
				return TileSystem.VirtualEarthRoad;
			}
		}

		private bool Embedded(MapTileLayer mapTileLayer)
		{
			return mapTileLayer.MapTiles != null;
		}

		private MapTileLayer GetLayer(string layerName)
		{
			m_mapTileLayers.TryGetValue(layerName, out MapTileLayer value);
			Global.Tracer.Assert(value != null, "null != tileLayer");
			return value;
		}

		private TileLoadResult LoadTilesHandler(Layer layer, string[,] tileUrls, IMapDrawingResourceFactory factory)
		{
			TileLoadResult result = new TileLoadResult
			{
				Images = new IChartImage[tileUrls.GetUpperBound(0) + 1, tileUrls.GetUpperBound(1) + 1],
				Errors = new string[tileUrls.GetUpperBound(0) + 1, tileUrls.GetUpperBound(1) + 1]
			};
			MapTileLayer tileLayer = GetLayer(layer.Name);
			try
			{
				for (int i = 0; i < result.Images.GetLength(0); i++)
				{
					for (int j = 0; j < result.Images.GetLength(1); j++)
					{
						byte[] data = !Embedded(tileLayer) ? GetSnapshotTileData(tileLayer, tileUrls[i, j]) : GetEmbeddedTileData(tileLayer, tileUrls[i, j]);
						if (data == null)
						{
							return null;
						}
						try
						{
							result.Images[i, j] = factory.CreateImage(data);
						}
						catch (Exception)
						{
							return null;
						}
					}
				}
			}
			catch (Exception e)
			{
				if (AsynchronousExceptionDetection.IsStoppingException(e))
				{
					throw;
				}
				return null;
			}
			m_success = result.Images != null;
			return result;
		}

		private byte[] GetSnapshotTileData(MapTileLayer mapTileLayer, string url)
		{
			Stream tileData = mapTileLayer.Instance.GetTileData(url, out string _);
			if (tileData == null)
			{
				return null;
			}
			using MemoryStream memory = new MemoryStream();
			tileData.CopyTo(memory);
			return memory.ToArray();
		}

		private byte[] GetEmbeddedTileData(MapTileLayer mapTileLayer, string url)
		{
			foreach (MapTile mapTile in mapTileLayer.MapTiles)
			{
				if (mapTile.Name == url)
				{
					return Convert.FromBase64String(mapTile.TileData);
				}
			}
			return null;
		}

		private void SaveTilesHandler(Layer layer, string[,] tileUrls, TileLoadResult result)
		{
			MapTileLayer layer2 = GetLayer(layer.Name);
			if (Embedded(layer2) || m_success || result == null)
			{
				return;
			}
			int num = tileUrls.GetUpperBound(0) + 1;
			int num2 = tileUrls.GetUpperBound(1) + 1;
			for (int i = 0; i < num; i++)
			{
				for (int j = 0; j < num2; j++)
				{
					string url = tileUrls[i, j];
					byte[] data = null;
					IChartImage image = result.Images[i, j];
					if (image is Microsoft.Reporting.Map.WebForms.Rendering.Skia.SkiaChartImage skiaImage)
					{
						using SkiaSharp.SKImage snapshot = SkiaSharp.SKImage.FromBitmap(skiaImage.NativeBitmap);
						using SkiaSharp.SKData encoded = snapshot.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
						data = encoded.ToArray();
					}
					else if (image != null && OperatingSystem.IsWindows())
					{
						System.Drawing.Image gdiImage = ((Microsoft.Reporting.Map.WebForms.Rendering.Gdi.GdiChartImage)image).NativeImage;
						using MemoryStream png = new MemoryStream();
						gdiImage.Save(png, ImageFormat.Png);
						data = png.ToArray();
					}
					if (data != null && layer2.Instance.GetTileData(url, out string _) == null)
					{
						layer2.Instance.SetTileData(url, data, null);
					}
				}
			}
		}
	}
}
