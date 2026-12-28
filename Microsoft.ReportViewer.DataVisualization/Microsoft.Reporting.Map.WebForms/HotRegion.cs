using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Numerics;
using Microsoft.Reporting.Rendering;

namespace Microsoft.Reporting.Map.WebForms
{
	internal class HotRegion : IDisposable
	{
		private GraphicsPath[] paths;

		private IGraphicsPath[] resourcePaths;

		private RectangleF boundingRectangle = RectangleF.Empty;

		private object selectedObject;

		private PointF circularPinPoint = PointF.Empty;

		private PointF[] pointsPoint = new PointF[1];

		private PointF lastOffset = PointF.Empty;

		private bool doNotDispose;

		protected bool disposed;

		internal GraphicsPath[] Paths
		{
			get
			{
				return paths;
			}
			set
			{
				paths = value;
				BoundingRectangle = RectangleF.Empty;
			}
		}

		internal IGraphicsPath[] ResourcePaths
		{
			get
			{
				return resourcePaths;
			}
			set
			{
				resourcePaths = value;
				BoundingRectangle = RectangleF.Empty;
			}
		}

		internal RectangleF BoundingRectangle
		{
			get
			{
				if (boundingRectangle == RectangleF.Empty)
				{
					bool has = false;
					RectangleF a = RectangleF.Empty;
					if (resourcePaths != null && resourcePaths.Length != 0)
					{
						for (int i = 0; i < resourcePaths.Length; i++)
						{
							if (resourcePaths[i] != null)
							{
								RectangleF bounds = resourcePaths[i].GetBounds();
								a = has ? RectangleF.Union(a, bounds) : bounds;
								has = true;
							}
						}
					}
					if (!has && paths != null && paths.Length != 0)
					{
						for (int i = 0; i < paths.Length; i++)
						{
							if (paths[i] != null)
							{
								RectangleF bounds = paths[i].GetBounds();
								a = has ? RectangleF.Union(a, bounds) : bounds;
								has = true;
							}
						}
					}
					if (has)
					{
						boundingRectangle = a;
					}
				}
				return boundingRectangle;
			}
			set
			{
				boundingRectangle = value;
			}
		}

		internal object SelectedObject
		{
			get
			{
				return selectedObject;
			}
			set
			{
				selectedObject = value;
			}
		}

		internal PointF PinPoint
		{
			get
			{
				return circularPinPoint;
			}
			set
			{
				circularPinPoint = value;
			}
		}

		internal bool DoNotDispose
		{
			get
			{
				return doNotDispose;
			}
			set
			{
				doNotDispose = value;
			}
		}

		internal HotRegion()
		{
		}

		public void Dispose()
		{
			Dispose(disposing: true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			if (!disposed && !DoNotDispose && disposing)
			{
				if (paths != null)
				{
					for (int i = 0; i < paths.Length; i++)
					{
						paths[i]?.Dispose();
					}
					paths = null;
				}
				if (resourcePaths != null)
				{
					for (int i = 0; i < resourcePaths.Length; i++)
					{
						resourcePaths[i]?.Dispose();
					}
					resourcePaths = null;
				}
			}
			disposed = true;
		}

		internal void OffsetBy(PointF sectionOffset)
		{
			PointF pointF = new PointF(sectionOffset.X - lastOffset.X, sectionOffset.Y - lastOffset.Y);
			if (paths != null)
			{
				using Matrix matrix = new Matrix();
				matrix.Translate(pointF.X, pointF.Y);
				for (int i = 0; i < paths.Length; i++)
				{
					paths[i]?.Transform(matrix);
				}
			}
			if (resourcePaths != null)
			{
				Matrix3x2 matrix = Matrix3x2.CreateTranslation(pointF.X, pointF.Y);
				for (int i = 0; i < resourcePaths.Length; i++)
				{
					resourcePaths[i]?.Transform(matrix);
				}
			}
			lastOffset = sectionOffset;
			BoundingRectangle = RectangleF.Empty;
		}
	}
}
