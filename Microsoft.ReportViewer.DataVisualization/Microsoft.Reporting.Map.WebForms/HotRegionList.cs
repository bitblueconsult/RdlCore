using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Numerics;
using Microsoft.Reporting.Map.WebForms.Rendering;
using Microsoft.Reporting.Rendering;

namespace Microsoft.Reporting.Map.WebForms
{
	internal class HotRegionList : MapObject
	{
		private ArrayList list = new ArrayList();

		private Dictionary<object, int> selectedObjectIndex = new Dictionary<object, int>();

		private float scaleFactorX = 1f;

		private float scaleFactorY = 1f;

		internal ArrayList List => list;

		internal float ScaleFactorX
		{
			get
			{
				return scaleFactorX;
			}
			set
			{
				scaleFactorX = value;
			}
		}

		internal float ScaleFactorY
		{
			get
			{
				return scaleFactorY;
			}
			set
			{
				scaleFactorY = value;
			}
		}

		public HotRegionList(object parent)
			: base(parent)
		{
		}

		internal int FindHotRegionOfObject(object obj)
		{
			if (selectedObjectIndex.TryGetValue(obj, out int value))
			{
				return value;
			}
			return -1;
		}

		internal void RemoveHotRegionOfObject(object obj)
		{
			int num = 0;
			HotRegion hotRegion;
			while (true)
			{
				if (num < list.Count)
				{
					hotRegion = (HotRegion)list[num];
					if (hotRegion.SelectedObject == obj)
					{
						break;
					}
					num++;
					continue;
				}
				return;
			}
			list.RemoveAt(num);
			selectedObjectIndex.Remove(hotRegion.SelectedObject);
			hotRegion.Dispose();
		}

		internal void SetHotRegion(MapGraphics g, object selectedObject, params GraphicsPath[] pathArray)
		{
			SetHotRegion(g, selectedObject, PointF.Empty, pathArray);
		}

		internal void SetHotRegion(MapGraphics g, object selectedObject, PointF pinPoint, params GraphicsPath[] pathArray)
		{
			if (pathArray == null || pathArray.Length == 0)
			{
				return;
			}
			IGraphicsPath[] resources = new IGraphicsPath[pathArray.Length];
			for (int i = 0; i < pathArray.Length; i++)
			{
				if (pathArray[i] != null)
				{
					resources[i] = g.ResourceFactory.WrapPath(pathArray[i]);
				}
			}
			SetHotRegionCore(g, selectedObject, pinPoint, resources, pathArray);
		}

		internal void SetHotRegion(MapGraphics g, object selectedObject, params IGraphicsPath[] pathArray)
		{
			SetHotRegion(g, selectedObject, PointF.Empty, pathArray);
		}

		internal void SetHotRegion(MapGraphics g, object selectedObject, PointF pinPoint, params IGraphicsPath[] pathArray)
		{
			if (pathArray == null || pathArray.Length == 0)
			{
				return;
			}
			IGraphicsPath[] resources = new IGraphicsPath[pathArray.Length];
			GraphicsPath[] native = g.ActiveRenderingType == RenderingType.Gdi ? new GraphicsPath[pathArray.Length] : null;
			bool hasPath = false;
			for (int i = 0; i < pathArray.Length; i++)
			{
				IGraphicsPath source = pathArray[i];
				if (source == null)
				{
					continue;
				}
				hasPath = true;
				IGraphicsPath clone = g.ResourceFactory.CreatePath(source.PathPoints, source.PathTypes);
				clone.FillMode = source.FillMode;
				resources[i] = clone;
				if (native != null)
				{
					native[i] = new GraphicsPath(clone.PathPoints, clone.PathTypes, clone.FillMode);
				}
			}
			if (!hasPath)
			{
				return;
			}
			SetHotRegionCore(g, selectedObject, pinPoint, resources, native);
		}

		private void SetHotRegionCore(MapGraphics g, object selectedObject, PointF pinPoint, IGraphicsPath[] resourcePaths, GraphicsPath[] nativePaths)
		{
			System.Numerics.Matrix3x2 transform = g.Transform3x2;
			IGraphicsPath[] resources = new IGraphicsPath[resourcePaths.Length];
			GraphicsPath[] native = nativePaths != null ? new GraphicsPath[resourcePaths.Length] : null;
			for (int i = 0; i < resourcePaths.Length; i++)
			{
				if (resourcePaths[i] == null)
				{
					continue;
				}
				IGraphicsPath clone = g.ResourceFactory.CreatePath(resourcePaths[i].PathPoints, resourcePaths[i].PathTypes);
				clone.FillMode = resourcePaths[i].FillMode;
				clone.Transform(transform);
				resources[i] = clone;
				if (native != null && nativePaths[i] != null)
				{
					native[i] = new GraphicsPath(clone.PathPoints, clone.PathTypes, clone.FillMode);
				}
			}
			HotRegion hotRegion;
			if (!selectedObjectIndex.ContainsKey(selectedObject))
			{
				hotRegion = new HotRegion();
				int value = list.Add(hotRegion);
				selectedObjectIndex[selectedObject] = value;
			}
			else
			{
				int index = selectedObjectIndex[selectedObject];
				hotRegion = (HotRegion)list[index];
			}
			hotRegion.SelectedObject = selectedObject;
			hotRegion.Paths = native;
			hotRegion.ResourcePaths = resources;
			if (!pinPoint.IsEmpty)
			{
				pinPoint.X += transform.M31;
				pinPoint.Y += transform.M32;
			}
			hotRegion.PinPoint = pinPoint;
		}

		internal HotRegion[] CheckHotRegions(int x, int y, Type[] objectTypes, bool needTooltipOnly)
		{
			ArrayList arrayList = new ArrayList();
			IMapDrawingResourceFactory factory = MapRenderingBackendFactory.CreateDrawingResourceFactory();
			for (int num = list.Count - 1; num >= 0; num--)
			{
				HotRegion hotRegion = (HotRegion)list[num];
				if (!IsOfType(objectTypes, hotRegion.SelectedObject) || (needTooltipOnly && (!(hotRegion.SelectedObject is IToolTipProvider) || ((IToolTipProvider)hotRegion.SelectedObject).GetToolTip() == string.Empty)))
				{
					continue;
				}
				Shape shape = hotRegion.SelectedObject as Shape;
				Path path = hotRegion.SelectedObject as Path;
				Symbol symbol = hotRegion.SelectedObject as Symbol;
				GridAttributes gridAttributes = hotRegion.SelectedObject as GridAttributes;
				if (shape != null || path != null || symbol != null || gridAttributes != null)
				{
					RectangleF rectangleF = new RectangleF(Common.MapCore.Viewport.GetAbsoluteLocation(), Common.MapCore.Viewport.GetAbsoluteSize());
					rectangleF.X *= ScaleFactorX;
					rectangleF.Y *= ScaleFactorY;
					rectangleF.Width *= ScaleFactorX;
					rectangleF.Height *= ScaleFactorY;
					if (!rectangleF.Contains(x, y))
					{
						continue;
					}
				}
				IGraphicsPath[] paths = hotRegion.ResourcePaths;
				if (paths == null || paths.Length == 0)
				{
					continue;
				}
				foreach (IGraphicsPath graphicsPath in paths)
				{
					if (graphicsPath == null)
					{
						continue;
					}
					IGraphicsPath graphicsPath2 = graphicsPath;
					float x2 = x;
					float y2 = y;
					bool flag = false;
					if (shape != null || path != null || gridAttributes != null)
					{
						RectangleF bounds = graphicsPath.GetBounds();
						float num2 = Math.Max(bounds.Width, bounds.Height);
						if (num2 > 1000f)
						{
							float num3 = num2 / 1000f;
							PointF[] pathPoints = graphicsPath.PathPoints;
							for (int j = 0; j < pathPoints.Length; j++)
							{
								pathPoints[j].X /= num3;
								pathPoints[j].Y /= num3;
							}
							graphicsPath2 = factory.CreatePath(pathPoints, graphicsPath.PathTypes);
							graphicsPath2.FillMode = graphicsPath.FillMode;
							flag = true;
							x2 = (float)x / num3;
							y2 = (float)y / num3;
						}
					}
					if (path != null)
					{
						ISpatialElement spatial = path;
						float width = Math.Max(spatial.BorderWidth, 7f);
						using IPen pen = factory.CreatePen(spatial.BorderColor, width);
						if (graphicsPath2.IsOutlineVisible(new PointF(x2, y2), pen))
						{
							if (flag)
							{
								graphicsPath2.Dispose();
							}
							arrayList.Add(hotRegion);
							goto IL_03ae;
						}
					}
					else if (gridAttributes != null)
					{
						float width2 = Math.Max(gridAttributes.LineWidth, 5f);
						using IPen pen2 = factory.CreatePen(gridAttributes.LineColor, width2);
						if (graphicsPath2.IsOutlineVisible(new PointF(x2, y2), pen2))
						{
							if (flag)
							{
								graphicsPath2.Dispose();
							}
							arrayList.Add(hotRegion);
							goto IL_03ae;
						}
					}
					else if (symbol != null)
					{
						RectangleF bounds2 = graphicsPath2.GetBounds();
						if (bounds2.Width < 3f)
						{
							bounds2.Inflate(3f - bounds2.Width, 0f);
						}
						if (bounds2.Height < 3f)
						{
							bounds2.Inflate(0f, 3f - bounds2.Height);
						}
						if (bounds2.Contains(x2, y2))
						{
							if (flag)
							{
								graphicsPath2.Dispose();
							}
							arrayList.Add(hotRegion);
							break;
						}
					}
					if (gridAttributes == null && graphicsPath2.IsVisible(new PointF(x2, y2)))
					{
						if (flag)
						{
							graphicsPath2.Dispose();
						}
						arrayList.Add(hotRegion);
						break;
					}
				}
				IL_03ae:;
			}
			if (arrayList.Count > 0)
			{
				return (HotRegion[])arrayList.ToArray(typeof(HotRegion));
			}
			return null;
		}

		internal bool IsOfType(Type[] objectTypes, object obj)
		{
			if (objectTypes.Length == 0)
			{
				return true;
			}
			for (int i = 0; i < objectTypes.Length; i++)
			{
				if (objectTypes[i].IsInstanceOfType(obj))
				{
					return true;
				}
			}
			return false;
		}

		internal void ClearContentElements()
		{
			for (int num = list.Count - 1; num >= 0; num--)
			{
				HotRegion hotRegion = list[num] as HotRegion;
				if (hotRegion != null && (hotRegion.SelectedObject is IContentElement || hotRegion.SelectedObject is GridAttributes))
				{
					list.RemoveAt(num);
					selectedObjectIndex.Remove(hotRegion.SelectedObject);
					hotRegion.Dispose();
				}
			}
		}

		internal void Clear()
		{
			foreach (HotRegion item in list)
			{
				item.Dispose();
			}
			list.Clear();
			selectedObjectIndex.Clear();
		}
	}
}
