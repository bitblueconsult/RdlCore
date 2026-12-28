using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;

namespace Microsoft.Reporting.Map.WebForms
{
	[Description("Image with a unique name, saved as a resource.")]
	[DefaultProperty("Name")]
	[TypeConverter(typeof(NamedImageConverter))]
	internal class NamedImage : NamedElement
	{
		private Image image;

		private byte[] imageData;

		[SRDescription("DescriptionAttributeNamedImage_Image")]
		public Image Image
		{
			get
			{
				return image;
			}
			set
			{
				image = value;
			}
		}

		internal byte[] ImageData
		{
			get
			{
				return imageData;
			}
			set
			{
				imageData = value;
			}
		}

		public NamedImage()
		{
		}

		public NamedImage(string name, Image image)
		{
			Name = name;
			this.image = image;
		}

		internal NamedImage(string name, byte[] imageData)
		{
			Name = name;
			this.imageData = imageData;
		}

		internal byte[] GetImageData()
		{
			if (imageData != null)
			{
				return imageData;
			}
			if (image != null && OperatingSystem.IsWindows())
			{
				using MemoryStream stream = new MemoryStream();
				image.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
				imageData = stream.ToArray();
				return imageData;
			}
			return null;
		}

		public override string ToString()
		{
			return Name;
		}

		internal override void Invalidate()
		{
			if (Common != null)
			{
				Common.MapCore.InvalidateAndLayout();
			}
		}
	}
}
