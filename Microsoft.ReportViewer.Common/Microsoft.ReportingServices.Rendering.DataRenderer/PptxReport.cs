using Microsoft.ReportingServices.Interfaces;
using Microsoft.ReportingServices.OnDemandReportRendering;
using Microsoft.ReportingServices.Rendering.HPBProcessing;
using Microsoft.ReportingServices.Rendering.ImageRenderer;
using Microsoft.ReportingServices.Rendering.RPLProcessing;

using SkiaSharp;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Microsoft.ReportingServices.Rendering.DataRenderer
{
	internal sealed class PptxReport : DataRendererBase
	{
		public override string LocalizedName => "PowerPoint Presentation";

		protected override void InternalRender(Microsoft.ReportingServices.OnDemandReportRendering.Report report, NameValueCollection reportServerParameters, NameValueCollection deviceInfo, NameValueCollection clientCapabilities, CreateAndRegisterStream createAndRegisterStream)
		{
			if (!IsRasterFallbackRequested(deviceInfo))
			{
				RenderEditable(report, reportServerParameters, deviceInfo, clientCapabilities, createAndRegisterStream);
				return;
			}
			var pageStreams = new List<MemoryStream>();
			var imageRenderer = new Microsoft.ReportingServices.Rendering.ImageRenderer.ImageRenderer();
			var imageDeviceInfo = new NameValueCollection(deviceInfo ?? new NameValueCollection());
			imageDeviceInfo["OutputFormat"] = "PNG";
			if (string.IsNullOrEmpty(imageDeviceInfo["DpiX"]))
			{
				imageDeviceInfo["DpiX"] = "96";
			}
			if (string.IsNullOrEmpty(imageDeviceInfo["DpiY"]))
			{
				imageDeviceInfo["DpiY"] = "96";
			}
			Hashtable props = new Hashtable();
			imageRenderer.Render(report, reportServerParameters, imageDeviceInfo, clientCapabilities, ref props, (name, extension, encoding, mimeType, willSeek, operation) =>
			{
				var ms = new MemoryStream();
				pageStreams.Add(ms);
				return ms;
			});
			var pages = new List<byte[]>();
			foreach (MemoryStream pageStream in pageStreams)
			{
				byte[] pageBytes = pageStream.ToArray();
				if (pageBytes.Length > 8 && pageBytes[0] == 0x89 && pageBytes[1] == 0x50 && pageBytes[2] == 0x4E && pageBytes[3] == 0x47)
				{
					pages.Add(pageBytes);
				}
			}
			if (pages.Count == 0)
			{
				throw new InvalidOperationException("PPTX rendering produced no pages.");
			}
			Stream output = createAndRegisterStream(report.Name, "pptx", null, "application/vnd.openxmlformats-officedocument.presentationml.presentation", willSeek: true, StreamOper.CreateAndRegister);
			WritePackage(output, pages);
		}

		private static bool IsRasterFallbackRequested(NameValueCollection deviceInfo)
		{
			// Native editable output is the default. Raster fallback is explicit through
			// Raster=true (takes precedence) or Editable=false.
			if (TryGetBoolSetting(deviceInfo, "Raster", out bool raster) && raster)
			{
				return true;
			}
			if (TryGetBoolSetting(deviceInfo, "Editable", out bool editable) && !editable)
			{
				return true;
			}
			return false;
		}

		private static bool TryGetBoolSetting(NameValueCollection deviceInfo, string settingName, out bool value)
		{
			value = false;
			if (deviceInfo == null)
			{
				return false;
			}
			for (int i = 0; i < deviceInfo.Count; i++)
			{
				string key = deviceInfo.GetKey(i);
				if (!string.Equals(key, settingName, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				string text = deviceInfo.Get(i);
				if (bool.TryParse(text, out bool parsed))
				{
					value = parsed;
				}
				else
				{
					value = string.Equals(text, "1", StringComparison.Ordinal) || string.Equals(text, "yes", StringComparison.OrdinalIgnoreCase);
				}
				return true;
			}
			return false;
		}

		private void RenderEditable(Microsoft.ReportingServices.OnDemandReportRendering.Report report, NameValueCollection reportServerParameters, NameValueCollection deviceInfo, NameValueCollection clientCapabilities, CreateAndRegisterStream createAndRegisterStream)
		{
			var editableDeviceInfo = new NameValueCollection(deviceInfo ?? new NameValueCollection());
			editableDeviceInfo["OutputFormat"] = "PNG";
			if (string.IsNullOrEmpty(editableDeviceInfo["DpiX"]))
			{
				editableDeviceInfo["DpiX"] = "96";
			}
			if (string.IsNullOrEmpty(editableDeviceInfo["DpiY"]))
			{
				editableDeviceInfo["DpiY"] = "96";
			}
			Hashtable renderProperties = new Hashtable();
			var paginationSettings = new PaginationSettings(report, editableDeviceInfo);
			paginationSettings.MeasureImageDpiX = paginationSettings.DpiX;
			paginationSettings.MeasureImageDpiY = paginationSettings.DpiY;
			paginationSettings.MeasureTextDpi = paginationSettings.DpiX;
			paginationSettings.UseGenericDefault = true;
			Stream output = createAndRegisterStream(report.Name, "pptx", null, "application/vnd.openxmlformats-officedocument.presentationml.presentation", willSeek: true, StreamOper.CreateAndRegister);
			using (var hpbProcessing = new Microsoft.ReportingServices.Rendering.HPBProcessing.HPBProcessing(report, paginationSettings, createAndRegisterStream, ref renderProperties))
			{
				hpbProcessing.SetContext(hpbProcessing.PaginationSettings.StartPage, hpbProcessing.PaginationSettings.EndPage);
				using (var renderer = new Renderer(physicalPagination: true))
				using (var writer = new PptxEditableWriter(renderer, output, disposeRenderer: false, createAndRegisterStream, paginationSettings.DpiX, paginationSettings.DpiY))
				{
					writer.BeginReport(paginationSettings.MeasureTextDpi, paginationSettings.MeasureTextDpi);
					int pageNumber = paginationSettings.StartPage;
					while (true)
					{
						hpbProcessing.GetNextPage(out RPLReport rplReport);
						if (rplReport == null)
						{
							break;
						}
						renderer.ProcessPage(rplReport, pageNumber, hpbProcessing.SharedFontCache, hpbProcessing.GlyphCache);
						rplReport.Release();
						rplReport = null;
						pageNumber++;
					}
					writer.EndReport();
					PptxEditableWriter.WritePackage(output, writer.Slides, writer.Media, writer.PageWidthMm, writer.PageHeightMm);
				}
			}
			output.Flush();
		}

		private static void WritePackage(Stream output, List<byte[]> pages)
		{
			SKBitmap firstBitmap = null;
			foreach (byte[] page in pages)
			{
				firstBitmap = SKBitmap.Decode(page);
				if (firstBitmap != null)
				{
					break;
				}
			}
			int slideWidthPx = firstBitmap?.Width ?? 960;
			int slideHeightPx = firstBitmap?.Height ?? 720;
			firstBitmap?.Dispose();
			long slideWidthEmu = slideWidthPx * 9525L;
			long slideHeightEmu = slideHeightPx * 9525L;

			using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
			{
				StringBuilder contentTypes = new StringBuilder();
				contentTypes.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n");
				contentTypes.Append("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
				contentTypes.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
				contentTypes.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
				contentTypes.Append("<Default Extension=\"png\" ContentType=\"image/png\"/>");
				contentTypes.Append("<Override PartName=\"/ppt/presentation.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml\"/>");
				contentTypes.Append("<Override PartName=\"/ppt/slideMasters/slideMaster1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.presentationml.slideMaster+xml\"/>");
				contentTypes.Append("<Override PartName=\"/ppt/slideLayouts/slideLayout1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.presentationml.slideLayout+xml\"/>");
				contentTypes.Append("<Override PartName=\"/ppt/theme/theme1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.theme+xml\"/>");
				for (int i = 1; i <= pages.Count; i++)
				{
					contentTypes.Append("<Override PartName=\"/ppt/slides/slide" + i + ".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.presentationml.slide+xml\"/>");
				}
				contentTypes.Append("</Types>");
				AddText(archive, "[Content_Types].xml", contentTypes.ToString());

				AddText(archive, "_rels/.rels",
					"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
					"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
					"<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"ppt/presentation.xml\"/>" +
					"</Relationships>");

				StringBuilder presentation = new StringBuilder();
				presentation.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n");
				presentation.Append("<p:presentation xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" xmlns:p=\"http://schemas.openxmlformats.org/presentationml/2006/main\">");
				presentation.Append("<p:sldMasterIdLst><p:sldMasterId id=\"2147483648\" r:id=\"rId1\"/></p:sldMasterIdLst>");
				presentation.Append("<p:sldIdLst>");
				for (int i = 0; i < pages.Count; i++)
				{
					presentation.Append("<p:sldId id=\"" + (256 + i).ToString(CultureInfo.InvariantCulture) + "\" r:id=\"rId" + (i + 2).ToString(CultureInfo.InvariantCulture) + "\"/>");
				}
				presentation.Append("</p:sldIdLst>");
				presentation.Append("<p:sldSz cx=\"" + slideWidthEmu.ToString(CultureInfo.InvariantCulture) + "\" cy=\"" + slideHeightEmu.ToString(CultureInfo.InvariantCulture) + "\"/>");
				presentation.Append("<p:notesSz cx=\"6858000\" cy=\"9144000\"/>");
				presentation.Append("</p:presentation>");
				AddText(archive, "ppt/presentation.xml", presentation.ToString());

				StringBuilder presentationRels = new StringBuilder();
				presentationRels.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n");
				presentationRels.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
				presentationRels.Append("<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/slideMaster\" Target=\"slideMasters/slideMaster1.xml\"/>");
				for (int i = 0; i < pages.Count; i++)
				{
					presentationRels.Append("<Relationship Id=\"rId" + (i + 2).ToString(CultureInfo.InvariantCulture) + "\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/slide\" Target=\"slides/slide" + (i + 1).ToString(CultureInfo.InvariantCulture) + ".xml\"/>");
				}
				presentationRels.Append("</Relationships>");
				AddText(archive, "ppt/_rels/presentation.xml.rels", presentationRels.ToString());

				AddText(archive, "ppt/slideMasters/slideMaster1.xml",
					"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
					"<p:sldMaster xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" xmlns:p=\"http://schemas.openxmlformats.org/presentationml/2006/main\">" +
					"<p:cSld><p:spTree><p:nvGrpSpPr><p:cNvPr id=\"1\" name=\"\"/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr><p:grpSpPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"0\" cy=\"0\"/><a:chOff x=\"0\" y=\"0\"/><a:chExt cx=\"0\" cy=\"0\"/></a:xfrm></p:grpSpPr></p:spTree></p:cSld>" +
					"<p:clrMap bg1=\"lt1\" tx1=\"dk1\" bg2=\"lt2\" tx2=\"dk2\" accent1=\"accent1\" accent2=\"accent2\" accent3=\"accent3\" accent4=\"accent4\" accent5=\"accent5\" accent6=\"accent6\" hlink=\"hlink\" folHlink=\"folHlink\"/>" +
					"<p:sldLayoutIdLst><p:sldLayoutId id=\"2147483649\" r:id=\"rId1\"/></p:sldLayoutIdLst>" +
					"</p:sldMaster>");
				AddText(archive, "ppt/slideMasters/_rels/slideMaster1.xml.rels",
					"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
					"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
					"<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/slideLayout\" Target=\"../slideLayouts/slideLayout1.xml\"/>" +
					"<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/theme\" Target=\"../theme/theme1.xml\"/>" +
					"</Relationships>");

				AddText(archive, "ppt/slideLayouts/slideLayout1.xml",
					"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
					"<p:sldLayout xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" xmlns:p=\"http://schemas.openxmlformats.org/presentationml/2006/main\" type=\"blank\" preserve=\"1\">" +
					"<p:cSld name=\"Blank\"><p:spTree><p:nvGrpSpPr><p:cNvPr id=\"1\" name=\"\"/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr><p:grpSpPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"0\" cy=\"0\"/><a:chOff x=\"0\" y=\"0\"/><a:chExt cx=\"0\" cy=\"0\"/></a:xfrm></p:grpSpPr></p:spTree></p:cSld>" +
					"<p:clrMapOvr><a:masterClrMapping/></p:clrMapOvr>" +
					"</p:sldLayout>");
				AddText(archive, "ppt/slideLayouts/_rels/slideLayout1.xml.rels",
					"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
					"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
					"<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/slideMaster\" Target=\"../slideMasters/slideMaster1.xml\"/>" +
					"</Relationships>");

				AddText(archive, "ppt/theme/theme1.xml",
					"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
					"<a:theme xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" name=\"Office Theme\"><a:themeElements>" +
					"<a:clrScheme name=\"Office\"><a:dk1><a:sysClr val=\"windowText\" lastClr=\"000000\"/></a:dk1><a:lt1><a:sysClr val=\"window\" lastClr=\"FFFFFF\"/></a:lt1><a:dk2><a:srgbClr val=\"1F497D\"/></a:dk2><a:lt2><a:srgbClr val=\"EEECE1\"/></a:lt2><a:accent1><a:srgbClr val=\"4F81BD\"/></a:accent1><a:accent2><a:srgbClr val=\"C0504D\"/></a:accent2><a:accent3><a:srgbClr val=\"9BBB59\"/></a:accent3><a:accent4><a:srgbClr val=\"8064A2\"/></a:accent4><a:accent5><a:srgbClr val=\"4BACC6\"/></a:accent5><a:accent6><a:srgbClr val=\"F79646\"/></a:accent6><a:hlink><a:srgbClr val=\"0000FF\"/></a:hlink><a:folHlink><a:srgbClr val=\"800080\"/></a:folHlink></a:clrScheme>" +
					"<a:fontScheme name=\"Office\"><a:majorFont><a:latin typeface=\"Calibri\"/><a:ea typeface=\"\"/><a:cs typeface=\"\"/></a:majorFont><a:minorFont><a:latin typeface=\"Calibri\"/><a:ea typeface=\"\"/><a:cs typeface=\"\"/></a:minorFont></a:fontScheme>" +
					"<a:fmtScheme name=\"Office\"><a:fillStyleLst><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:fillStyleLst>" +
					"<a:lnStyleLst><a:ln w=\"9525\"><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:ln><a:ln w=\"19050\"><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:ln><a:ln w=\"28575\"><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:ln></a:lnStyleLst>" +
					"<a:effectStyleLst><a:effectStyle><a:effectLst/></a:effectStyle><a:effectStyle><a:effectLst/></a:effectStyle><a:effectStyle><a:effectLst/></a:effectStyle></a:effectStyleLst>" +
					"<a:bgFillStyleLst><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill><a:solidFill><a:schemeClr val=\"phClr\"/></a:solidFill></a:bgFillStyleLst>" +
					"</a:fmtScheme></a:themeElements></a:theme>");

				for (int i = 0; i < pages.Count; i++)
				{
					int slideNumber = i + 1;
					SKBitmap bitmap = SKBitmap.Decode(pages[i]);
					double scale = 1.0;
					if (bitmap != null)
					{
						scale = Math.Min((double)slideWidthPx / bitmap.Width, (double)slideHeightPx / bitmap.Height);
						bitmap.Dispose();
					}
					long pictureWidth = (long)Math.Round(slideWidthPx * scale * 9525.0);
					long pictureHeight = (long)Math.Round(slideHeightPx * scale * 9525.0);
					long pictureX = (slideWidthEmu - pictureWidth) / 2;
					long pictureY = (slideHeightEmu - pictureHeight) / 2;
					AddText(archive, "ppt/slides/slide" + slideNumber.ToString(CultureInfo.InvariantCulture) + ".xml",
						"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
						"<p:sld xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" xmlns:p=\"http://schemas.openxmlformats.org/presentationml/2006/main\">" +
						"<p:cSld><p:spTree><p:nvGrpSpPr><p:cNvPr id=\"1\" name=\"\"/><p:cNvGrpSpPr/><p:nvPr/></p:nvGrpSpPr><p:grpSpPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"0\" cy=\"0\"/><a:chOff x=\"0\" y=\"0\"/><a:chExt cx=\"0\" cy=\"0\"/></a:xfrm></p:grpSpPr>" +
						"<p:pic><p:nvPicPr><p:cNvPr id=\"2\" name=\"Picture 1\"/><p:cNvPicPr><a:picLocks noChangeAspect=\"1\"/></p:cNvPicPr><p:nvPr/></p:nvPicPr>" +
						"<p:blipFill><a:blip r:embed=\"rId2\"/><a:stretch><a:fillRect/></a:stretch></p:blipFill>" +
						"<p:spPr><a:xfrm><a:off x=\"" + pictureX.ToString(CultureInfo.InvariantCulture) + "\" y=\"" + pictureY.ToString(CultureInfo.InvariantCulture) + "\"/><a:ext cx=\"" + pictureWidth.ToString(CultureInfo.InvariantCulture) + "\" cy=\"" + pictureHeight.ToString(CultureInfo.InvariantCulture) + "\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></p:spPr></p:pic>" +
						"</p:spTree></p:cSld></p:sld>");
					AddText(archive, "ppt/slides/_rels/slide" + slideNumber.ToString(CultureInfo.InvariantCulture) + ".xml.rels",
						"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n" +
						"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
						"<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/slideLayout\" Target=\"../slideLayouts/slideLayout1.xml\"/>" +
						"<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image\" Target=\"../media/image" + slideNumber.ToString(CultureInfo.InvariantCulture) + ".png\"/>" +
						"</Relationships>");
					AddBytes(archive, "ppt/media/image" + slideNumber.ToString(CultureInfo.InvariantCulture) + ".png", pages[i]);
				}
			}
		}

		private static void AddText(ZipArchive archive, string path, string content)
		{
			AddBytes(archive, path, Encoding.UTF8.GetBytes(content));
		}

		private static void AddBytes(ZipArchive archive, string path, byte[] content)
		{
			ZipArchiveEntry entry = archive.CreateEntry(path, CompressionLevel.Optimal);
			using (Stream stream = entry.Open())
			{
				stream.Write(content, 0, content.Length);
			}
		}
	}
}
