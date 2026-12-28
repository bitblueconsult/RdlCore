using System;
using System.Drawing;
using Microsoft.Reporting.Map.WebForms.Rendering.Gdi;
using Microsoft.Reporting.Map.WebForms.Rendering.Skia;
using Microsoft.Reporting.Rendering;

namespace Microsoft.Reporting.Map.WebForms
{
	internal class BufferBitmap : IDisposable
	{
		private IMapRenderSurface surface;

		private Size size;

		private bool disposed;

		private RenderingType? backend;

		public Size Size
		{
			get
			{
				return size;
			}
			set
			{
				if (size != value)
				{
					size = value;
					Invalidate();
				}
			}
		}

		internal IMapRenderSurface Surface
		{
			get
			{
				if (surface == null)
				{
					Invalidate();
				}
				return surface;
			}
		}

		internal RenderingType? Backend
		{
			get
			{
				return backend;
			}
			set
			{
				if (backend != value)
				{
					backend = value;
					Invalidate();
				}
			}
		}

		public BufferBitmap()
		{
			Size = new Size(5, 5);
		}

		private void DisposeObjects()
		{
			if (surface != null)
			{
				surface.Dispose();
				surface = null;
			}
		}

		internal void Invalidate()
		{
			DisposeObjects();
			int width = Math.Max(1, size.Width);
			int height = Math.Max(1, size.Height);
			IMapRenderSurfaceFactory factory = backend switch
			{
				RenderingType.Skia => new SkiaMapRenderSurfaceFactory(),
				RenderingType.Gdi => new GdiMapRenderSurfaceFactory(),
				_ => MapRenderingBackendFactory.CreateRenderSurfaceFactory(),
			};
			surface = factory.CreateRasterSurface(width, height, 96f, 96f);
		}

		internal IChartImage CreateSnapshot() => Surface.CreateSnapshot();

		public void Dispose()
		{
			Dispose(disposing: true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			if (!disposed && disposing)
			{
				DisposeObjects();
			}
			disposed = true;
		}

		~BufferBitmap()
		{
			Dispose(disposing: false);
		}
	}
}
