using System;
using SkiaSharp;

namespace Microsoft.Reporting.Chart.WebForms.Rendering.Skia
{
	/// <summary>
	/// Allocation-free pixel-buffer color key/remap for the Skia bitmap paths that
	/// previously called <see cref="SKBitmap.GetPixel"/>/<see cref="SKBitmap.SetPixel"/>
	/// once per pixel. Handles the common 4-byte layouts directly and falls back to the
	/// per-pixel API only for rare partially-transparent premultiplied pixels.
	/// </summary>
	internal static class SkiaBitmapPixelOps
	{
		internal static bool TryApplyColorKey(SKBitmap bitmap, SKColor? keyColor, bool hasColorRemap, SKColor remapFrom, SKColor remapTo)
		{
			SKColorType colorType = bitmap.ColorType;
			if (colorType != SKColorType.Bgra8888 && colorType != SKColorType.Rgba8888)
			{
				return false;
			}
			SKAlphaType alphaType = bitmap.AlphaType;
			if (alphaType != SKAlphaType.Opaque && alphaType != SKAlphaType.Unpremul && alphaType != SKAlphaType.Premul)
			{
				return false;
			}
			IntPtr pixelAddress = bitmap.GetPixels();
			if (pixelAddress == IntPtr.Zero)
			{
				return false;
			}

			bool isBgra = colorType == SKColorType.Bgra8888;
			bool isPremul = alphaType == SKAlphaType.Premul;
			bool hasKey = keyColor.HasValue;
			byte keyR = hasKey ? keyColor.Value.Red : (byte)0;
			byte keyG = hasKey ? keyColor.Value.Green : (byte)0;
			byte keyB = hasKey ? keyColor.Value.Blue : (byte)0;
			byte fromR = hasColorRemap ? remapFrom.Red : (byte)0;
			byte fromG = hasColorRemap ? remapFrom.Green : (byte)0;
			byte fromB = hasColorRemap ? remapFrom.Blue : (byte)0;
			byte fromA = hasColorRemap ? remapFrom.Alpha : (byte)0;
			byte toR = hasColorRemap ? remapTo.Red : (byte)0;
			byte toG = hasColorRemap ? remapTo.Green : (byte)0;
			byte toB = hasColorRemap ? remapTo.Blue : (byte)0;
			byte toA = hasColorRemap ? remapTo.Alpha : (byte)0;

			int width = bitmap.Width;
			int height = bitmap.Height;
			int rowBytes = bitmap.RowBytes;
			unsafe
			{
				byte* basePtr = (byte*)pixelAddress;
				for (int y = 0; y < height; y++)
				{
					byte* row = basePtr + y * rowBytes;
					for (int x = 0; x < width; x++)
					{
						byte* pixel = row + x * 4;
						byte b = isBgra ? pixel[0] : pixel[2];
						byte g = pixel[1];
						byte r = isBgra ? pixel[2] : pixel[0];
						byte a = pixel[3];
						if (isPremul && a != 0 && a != 255)
						{
							SKColor color = bitmap.GetPixel(x, y);
							if (hasKey && color.Red == keyR && color.Green == keyG && color.Blue == keyB)
							{
								bitmap.SetPixel(x, y, SKColors.Transparent);
							}
							else if (hasColorRemap && color.Red == fromR && color.Green == fromG && color.Blue == fromB && color.Alpha == fromA)
							{
								bitmap.SetPixel(x, y, remapTo);
							}
							continue;
						}
						if (isPremul && a == 0)
						{
							r = 0;
							g = 0;
							b = 0;
						}
						if (hasKey && r == keyR && g == keyG && b == keyB)
						{
							pixel[0] = 0;
							pixel[1] = 0;
							pixel[2] = 0;
							pixel[3] = 0;
						}
						else if (hasColorRemap && r == fromR && g == fromG && b == fromB && a == fromA)
						{
							pixel[0] = isBgra ? toB : toR;
							pixel[1] = toG;
							pixel[2] = isBgra ? toR : toB;
							pixel[3] = toA;
						}
					}
				}
			}
			return true;
		}
	}
}
