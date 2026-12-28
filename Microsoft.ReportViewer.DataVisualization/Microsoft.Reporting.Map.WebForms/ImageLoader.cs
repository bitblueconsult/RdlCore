using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.IO;
using System.Net.Http;
using Microsoft.Reporting.Map.WebForms.Rendering;
using Microsoft.Reporting.Rendering;

namespace Microsoft.Reporting.Map.WebForms
{
	internal class ImageLoader : IDisposable, IServiceProvider
	{
		private static readonly HttpClient httpClient = new HttpClient();

		private Hashtable imageData;

		private readonly Dictionary<string, IChartImage> imageResources = new Dictionary<string, IChartImage>(StringComparer.OrdinalIgnoreCase);

		private IServiceContainer serviceContainer;

		private ImageLoader()
		{
		}

		public ImageLoader(IServiceContainer container)
		{
			if (container == null)
			{
				throw new ArgumentNullException("ImageLoader - Valid Service Container object must be provided");
			}
			serviceContainer = container;
		}

		[EditorBrowsable(EditorBrowsableState.Never)]
		public object GetService(Type serviceType)
		{
			if (serviceType == typeof(ImageLoader))
			{
				return this;
			}
			throw new ArgumentException("ImageLoader - Image loader do not provide service of type: " + serviceType.ToString());
		}

		public void Dispose()
		{
			foreach (IChartImage image in imageResources.Values)
			{
				image?.Dispose();
			}
			imageResources.Clear();
			imageData = null;
			GC.SuppressFinalize(this);
		}

		public IChartImage LoadImageResource(IMapDrawingResourceFactory factory, string imageURL, bool saveImage = true)
		{
			if (factory == null)
			{
				throw new ArgumentNullException(nameof(factory));
			}
			string key = factory.GetType().Name + "|" + imageURL;
			if (saveImage)
			{
				lock (imageResources)
				{
					if (imageResources.TryGetValue(key, out IChartImage cached))
					{
						return cached;
					}
				}
			}
			byte[] data = LoadImageData(imageURL, saveImage);
			IChartImage image = factory.CreateImage(data);
			if (saveImage)
			{
				lock (imageResources)
				{
					if (imageResources.TryGetValue(key, out IChartImage existing))
					{
						image.Dispose();
						return existing;
					}
					imageResources.Add(key, image);
				}
			}
			return image;
		}

		public Image LoadImage(string imageURL)
		{
			return LoadImage(imageURL, saveImage: true);
		}

		public Image LoadImage(string imageURL, bool saveImage)
		{
			byte[] data = LoadImageData(imageURL, saveImage);
			return Image.FromStream(new MemoryStream(data, writable: false));
		}

		private byte[] LoadImageData(string imageURL, bool saveImage)
		{
			if (serviceContainer != null)
			{
				MapCore mapCore = (MapCore)serviceContainer.GetService(typeof(MapCore));
				if (mapCore != null)
				{
					foreach (NamedImage namedImage in mapCore.NamedImages)
					{
						if (namedImage.Name == imageURL)
						{
							byte[] namedData = namedImage.GetImageData();
							if (namedData != null)
							{
								return namedData;
							}
						}
					}
				}
			}
			if (imageData == null)
			{
				imageData = new Hashtable(StringComparer.OrdinalIgnoreCase);
			}
			if (imageData.Contains(imageURL))
			{
				return (byte[])imageData[imageURL];
			}
			byte[] data = null;
			Uri uri = null;
			try
			{
				uri = new Uri(imageURL);
			}
			catch (Exception)
			{
			}
			if (uri == null)
			{
				MapControl mapControl = (MapControl)serviceContainer?.GetService(typeof(MapControl));
				if (mapControl != null)
				{
					if (imageURL.StartsWith("~", StringComparison.Ordinal) && !string.IsNullOrEmpty(mapControl.applicationDocumentURL))
					{
						try
						{
							uri = new Uri(mapControl.applicationDocumentURL + imageURL.Substring(1));
						}
						catch (Exception)
						{
						}
					}
					else
					{
						string text = mapControl.webFormDocumentURL;
						int num = text.LastIndexOf('/');
						if (num != -1)
						{
							text = text.Substring(0, num + 1);
						}
						try
						{
							uri = new Uri(new Uri(text), imageURL);
						}
						catch (Exception)
						{
						}
					}
				}
			}
			if (uri != null)
			{
				try
				{
					using HttpResponseMessage response = httpClient.Send(new HttpRequestMessage(HttpMethod.Get, uri));
					response.EnsureSuccessStatusCode();
					using Stream responseStream = response.Content.ReadAsStream();
					using MemoryStream memoryStream = new MemoryStream();
					responseStream.CopyTo(memoryStream);
					data = memoryStream.ToArray();
				}
				catch (Exception)
				{
					data = null;
				}
			}
			if (data == null)
			{
				data = LoadFromFile(imageURL);
			}
			if (data == null)
			{
				throw new ArgumentException(SR.ExceptionCannotLoadImageFromLocation(imageURL));
			}
			if (saveImage)
			{
				imageData[imageURL] = data;
			}
			return data;
		}

		private byte[] LoadFromFile(string fileName)
		{
			try
			{
				if (File.Exists(fileName))
				{
					return File.ReadAllBytes(fileName);
				}
				return null;
			}
			catch (Exception)
			{
				return null;
			}
		}
	}
}
