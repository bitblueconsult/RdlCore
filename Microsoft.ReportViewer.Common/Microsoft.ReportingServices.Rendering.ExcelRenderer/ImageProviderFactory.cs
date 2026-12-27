using System.Runtime.InteropServices;

namespace Microsoft.ReportingServices.Rendering.ExcelRenderer
{
	/// <summary>
	/// Factory for creating platform-specific image providers.
	/// </summary>
	internal static class ImageProviderFactory
	{
		/// <summary>
		/// Create appropriate image provider for current platform.
		/// </summary>
		public static IImageProvider CreateProvider()
		{
			return new CrossPlatformImageProvider();
		}
	}
}
