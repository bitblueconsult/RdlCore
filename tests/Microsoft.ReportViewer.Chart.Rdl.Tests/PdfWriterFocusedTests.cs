using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using Microsoft.ReportingServices.Interfaces;
using Microsoft.ReportingServices.Rendering.ImageRenderer;
using Microsoft.ReportingServices.Rendering.RichText;
using Microsoft.ReportingServices.Rendering.RPLProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.ReportViewer.Chart.Rdl.Tests
{
    [TestClass]
    public class PdfWriterFocusedTests
    {
        [TestMethod]
        public void AddUniqueGlyph_ReturnsNullForDuplicateAndKeepsSortedOrder()
        {
            var font = new PDFFont(null, "Arial", "Helvetica", null, null, null, null, PdfFontStyle.Regular, 1000, 0f, internalFont: true, simulateItalic: false, simulateBold: false);

            Assert.IsNotNull(font.AddUniqueGlyph(66, 600f));
            Assert.IsNotNull(font.AddUniqueGlyph(65, 500f));
            Assert.IsNull(font.AddUniqueGlyph(66, 600f));
            Assert.IsNotNull(font.AddUniqueGlyph(67, 700f));

            Assert.AreEqual(3, font.UniqueGlyphs.Count);
            Assert.AreEqual((ushort)65, font.UniqueGlyphs[0].Glyph);
            Assert.AreEqual((ushort)66, font.UniqueGlyphs[1].Glyph);
            Assert.AreEqual((ushort)67, font.UniqueGlyphs[2].Glyph);
            Assert.IsNull(font.AddUniqueGlyph(65, 500f));
        }

        [TestMethod]
        public void WrapLines_ReportsWidthsAndPreservesWrapOutputCompatibility()
        {
            using var fontCache = new ShapedFontCache();
            List<WrappedTextLine> wrapped = ShapedTextWrapper.WrapLines("Hello world", "Arial", 12f, false, false, 1000f, fontCache);
            List<string> textOnly = ShapedTextWrapper.Wrap("Hello world", "Arial", 12f, false, false, 1000f, fontCache);

            Assert.AreEqual(1, wrapped.Count);
            Assert.AreEqual(1, textOnly.Count);
            Assert.AreEqual(textOnly[0], wrapped[0].Text);
            Assert.IsTrue(wrapped[0].WidthPoints > 0f);
            Assert.AreEqual(
                ShapedTextMetrics.MeasureTotalWidthPoints("Hello world", "Arial", 12f, false, false, fontCache),
                wrapped[0].WidthPoints,
                0.01f);
        }

        private sealed class TestTextRunProps : ITextRunProps
        {
            public string FontFamily { get; set; } = "Arial";
            public float FontSize { get; set; } = 12f;
            public Color Color { get; set; } = Color.Black;
            public bool Bold { get; set; }
            public bool Italic { get; set; }
            public RPLFormat.TextDecorations TextDecoration { get; set; } = RPLFormat.TextDecorations.None;
            public int IndexInParagraph { get; set; }
            public string FontKey { get; set; }

            public void AddSplitIndex(int index)
            {
            }
        }

        [TestMethod]
        public void WrapParagraph_ReportsFragmentWidths()
        {
            using var fontCache = new ShapedFontCache();
            var style = new TestTextRunProps();
            var runs = new List<(string Text, ITextRunProps Style)> { ("Hello", style) };
            List<List<StyledLineFragment>> lines = ShapedStyledTextWrapper.WrapParagraph(runs, 1000f, fontCache);

            Assert.AreEqual(1, lines.Count);
            Assert.AreEqual(1, lines[0].Count);
            Assert.IsTrue(lines[0][0].WidthPoints > 0f);
        }

        [TestMethod]
        public void DrawWrappedText_EscapesParenthesesAndBackslash()
        {
            string pdf = RenderContentStream(writer =>
            {
                var style = new TestTextRunProps();
                writer.DrawWrappedText(new RectangleF(0f, 0f, 100f, 20f), PointF.Empty, "a(b)c\\d", style, RPLFormat.TextAlignments.Left);
            });

            StringAssert.Contains(pdf, @"(a\(b\)c\\d) Tj");
        }

        private static string RenderContentStream(System.Action<PDFWriter> draw)
        {
            using var renderer = new Renderer(physicalPagination: true);
            using var stream = new MemoryStream();
            using var writer = new PDFWriter(renderer, stream, disposeRenderer: false, CreateAndRegisterStream, 96, 96)
            {
                HumanReadablePDF = true
            };

            writer.BeginReport(96, 96);
            writer.BeginPage(210f, 297f);
            writer.BeginPageSection(new RectangleF(0f, 0f, 200f, 280f));
            draw(writer);
            writer.EndPageSection();
            writer.EndPage();

            stream.Position = 0;
            using var reader = new StreamReader(stream, Encoding.Latin1);
            return reader.ReadToEnd();

            static Stream CreateAndRegisterStream(string name, string extension, Encoding encoding, string mimeType, bool willSeek, StreamOper operation)
            {
                return new MemoryStream();
            }
        }
    }
}
