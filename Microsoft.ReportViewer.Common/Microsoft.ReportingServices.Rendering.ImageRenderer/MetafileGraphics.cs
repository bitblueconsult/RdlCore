using Microsoft.ReportingServices.Rendering.HPBProcessing;
using System;
using System.IO;

namespace Microsoft.ReportingServices.Rendering.ImageRenderer
{
	internal sealed class MetafileGraphics : Graphics
	{
		internal MetafileGraphics(float dpiX, float dpiY)
			: base(dpiX, dpiY)
		{
		}

		internal override void CacheHdc(bool createNewHdc)
		{
			base.CacheHdc(createNewHdc: true);
		}

		internal override void ReleaseCachedHdc(bool releaseHdc)
		{
			base.ReleaseCachedHdc(releaseHdc: true);
		}

		internal override void Save(Stream outputStream, PaginationSettings.FormatEncoding outputFormat)
		{
			throw new PlatformNotSupportedException("EMF/EMF+ image output was removed with the System.Drawing.Common dependency. Use PNG or JPEG.");
		}

		internal void NewPage(Stream stream, PaginationSettings.FormatEncoding outputFormat, float pageWidth, float pageHeight, int dpiX, int dpiY)
		{
			throw new PlatformNotSupportedException("EMF/EMF+ image output was removed with the System.Drawing.Common dependency. Use PNG or JPEG.");
		}
	}
}
