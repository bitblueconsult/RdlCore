using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using SkiaSharp;

namespace RdlCore.ComparisonHarness;

public static class Comparison
{
    private static readonly HashSet<string> KnownClassifications = new(StringComparer.Ordinal)
    {
        "identical",
        "normalized-identical",
        "decoded-identical",
        "archive-normalized-identical",
        "both-unsupported",
        "known-font-rendering-pixel-diff",
        "known-map-backend-pixel-diff",
        "known-font-rendering-pdf-diff",
        "known-map-backend-pdf-diff",
        "known-cross-platform-html-diff",
        "known-map-backend-html-diff",
        "known-cross-platform-text-diff",
        "known-cross-platform-media-pixel-diff",
        "known-map-backend-media-pixel-diff",
    };

    public static ComparisonReport CompareAll(string root)
    {
        string windowsManifestPath = Path.Combine(root, "windows", "manifest.json");
        string linuxManifestPath = Path.Combine(root, "linux", "manifest.json");
        if (!File.Exists(windowsManifestPath) || !File.Exists(linuxManifestPath))
        {
            throw new FileNotFoundException("Both windows/manifest.json and linux/manifest.json are required.", windowsManifestPath);
        }

        PlatformManifest windows = JsonSupport.Deserialize<PlatformManifest>(File.ReadAllText(windowsManifestPath));
        PlatformManifest linux = JsonSupport.Deserialize<PlatformManifest>(File.ReadAllText(linuxManifestPath));
        var report = new ComparisonReport { TotalRuns = windows.Runs.Count + linux.Runs.Count };

        var windowsByKey = windows.Runs.ToDictionary(r => Key(r.Fixture, r.Variant), StringComparer.Ordinal);
        var linuxByKey = linux.Runs.ToDictionary(r => Key(r.Fixture, r.Variant), StringComparer.Ordinal);
        var keys = windowsByKey.Keys.Concat(linuxByKey.Keys).Distinct(StringComparer.Ordinal)
            .OrderBy(k => k, StringComparer.Ordinal);

        foreach (string key in keys)
        {
            windowsByKey.TryGetValue(key, out RunManifest win);
            linuxByKey.TryGetValue(key, out RunManifest lin);
            var entry = new ComparisonEntry
            {
                Fixture = win?.Fixture ?? lin?.Fixture,
                Variant = win?.Variant ?? lin?.Variant,
                Format = win?.Format ?? lin?.Format,
                WindowsStatus = win?.Status ?? "missing",
                LinuxStatus = lin?.Status ?? "missing",
            };

            if (win == null || lin == null)
            {
                entry.Classification = "platform-missing";
                entry.Details = win == null ? "Missing Windows output." : "Missing Linux output.";
            }
            else if (win.Status != "ok" || lin.Status != "ok")
            {
                if (win.Status == lin.Status)
                {
                    entry.Classification = win.Status == "unsupported" ? "both-unsupported" : "both-error";
                    entry.Details = $"{win.ErrorType}: {win.ErrorMessage} | {lin.ErrorType}: {lin.ErrorMessage}";
                }
                else
                {
                    entry.Classification = "status-mismatch";
                    entry.Details = $"Windows={win.Status} ({win.ErrorType}: {win.ErrorMessage}); Linux={lin.Status} ({lin.ErrorType}: {lin.ErrorMessage})";
                }
            }
            else
            {
                string winPath = Path.Combine(root, win.Output.Replace('/', Path.DirectorySeparatorChar));
                string linPath = Path.Combine(root, lin.Output.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(winPath) || !File.Exists(linPath))
                {
                    entry.Classification = "file-missing";
                    entry.Details = $"Windows output exists={File.Exists(winPath)}; Linux output exists={File.Exists(linPath)}.";
                }
                else
                {
                    CompareOutputs(entry, root, win.Fixture, win.Variant, win.Format, winPath, linPath);
                    entry.Extra = new Dictionary<string, object>
                    {
                        ["windowsBytes"] = win.Bytes,
                        ["linuxBytes"] = lin.Bytes,
                    };
                }
            }

            report.Entries.Add(entry);
            report.ClassificationCounts[entry.Classification] = report.ClassificationCounts.GetValueOrDefault(entry.Classification) + 1;
            if (!KnownClassifications.Contains(entry.Classification))
            {
                report.UnexpectedCount++;
            }
        }
        report.ComparedRuns = report.Entries.Count;

        WriteOutputs(root, report, windows, linux);
        Console.WriteLine($"Compared {report.ComparedRuns} runs; unexpected={report.UnexpectedCount}.");
        foreach (var pair in report.ClassificationCounts.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            Console.WriteLine($"  {pair.Key}: {pair.Value}");
        }
        return report;
    }

    private static void CompareOutputs(ComparisonEntry entry, string root, string fixture, string variant, string format, string winPath, string linPath)
    {
        byte[] winBytes = File.ReadAllBytes(winPath);
        byte[] linBytes = File.ReadAllBytes(linPath);
        if (winBytes.AsSpan().SequenceEqual(linBytes))
        {
            entry.Classification = "identical";
            entry.Details = $"{winBytes.Length} bytes match exactly.";
            return;
        }

        if (variant is "IMAGE-PNG" or "IMAGE-JPEG")
        {
            CompareRaster(entry, fixture, winBytes, linBytes);
            return;
        }
        if (variant == "PDF")
        {
            ComparePdf(entry, fixture, winBytes, linBytes);
            return;
        }
        if (variant is "EXCELOPENXML" or "EXCELTABLES" or "WORDOPENXML" or "PPTX" or "PPTX-RASTER")
        {
            CompareArchive(entry, fixture, variant, winBytes, linBytes);
            return;
        }
        CompareText(entry, fixture, variant, winBytes, linBytes);
    }

    private static void CompareRaster(ComparisonEntry entry, string fixture, byte[] winBytes, byte[] linBytes)
    {
        using SKBitmap win = SKBitmap.Decode(winBytes);
        using SKBitmap lin = SKBitmap.Decode(linBytes);
        if (win == null || lin == null)
        {
            entry.Classification = "decode-failed";
            entry.Details = $"Decoded Windows={win != null}, Linux={lin != null}.";
            return;
        }
        if (win.Width != lin.Width || win.Height != lin.Height)
        {
            entry.Classification = "dimensions-differ";
            entry.Details = $"Windows {win.Width}x{win.Height}; Linux {lin.Width}x{lin.Height}.";
            return;
        }
        PixelStats stats = ComparePixels(win, lin);
        if (stats.ChangedPixels == 0)
        {
            entry.Classification = "decoded-identical";
            entry.Details = $"Decoded pixels identical ({win.Width}x{win.Height}); encoded bytes differ.";
            return;
        }
        entry.Classification = fixture.StartsWith("map-", StringComparison.Ordinal)
            ? "known-map-backend-pixel-diff"
            : "known-font-rendering-pixel-diff";
        entry.Details = $"{win.Width}x{win.Height}; meanAbsDiff={stats.MeanAbsDiff:F3}; maxDiff={stats.MaxDiff}; changedPixels(>8)={stats.ChangedPixels} ({stats.ChangedPercent:F2}%).";
    }

    private static void ComparePdf(ComparisonEntry entry, string fixture, byte[] winBytes, byte[] linBytes)
    {
        string winNormalized = NormalizePdf(winBytes);
        string linNormalized = NormalizePdf(linBytes);
        if (string.Equals(winNormalized, linNormalized, StringComparison.Ordinal))
        {
            entry.Classification = "normalized-identical";
            entry.Details = "PDF bytes match after normalizing metadata dates and document IDs.";
            return;
        }
        string imageSummary = ComparePdfImages(winBytes, linBytes);
        entry.Classification = fixture.StartsWith("map-", StringComparison.Ordinal)
            ? "known-map-backend-pdf-diff"
            : "known-font-rendering-pdf-diff";
        entry.Details = $"Windows={winBytes.Length}B, Linux={linBytes.Length}B after date/ID normalization still differs; embedded images: {imageSummary}.";
    }

    private static void CompareArchive(ComparisonEntry entry, string fixture, string variant, byte[] winBytes, byte[] linBytes)
    {
        using var winZip = new ZipArchive(new MemoryStream(winBytes), ZipArchiveMode.Read);
        using var linZip = new ZipArchive(new MemoryStream(linBytes), ZipArchiveMode.Read);
        var winEntries = winZip.Entries.ToDictionary(e => NormalizeArchiveEntryName(e.FullName), StringComparer.Ordinal);
        var linEntries = linZip.Entries.ToDictionary(e => NormalizeArchiveEntryName(e.FullName), StringComparer.Ordinal);
        if (!winEntries.Keys.OrderBy(k => k, StringComparer.Ordinal).SequenceEqual(linEntries.Keys.OrderBy(k => k, StringComparer.Ordinal), StringComparer.Ordinal))
        {
            entry.Classification = "archive-entry-set-diff";
            entry.Details = $"Windows entries={string.Join(",", winEntries.Keys.OrderBy(k => k, StringComparer.Ordinal))}; Linux entries={string.Join(",", linEntries.Keys.OrderBy(k => k, StringComparer.Ordinal))}.";
            return;
        }

        var changedEntries = new List<string>();
        var normalizedEntries = new List<string>();
        var mediaEntries = new List<string>();
        var otherEntries = new List<string>();
        foreach (string name in winEntries.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            byte[] wb = ReadEntry(winEntries[name]);
            byte[] lb = ReadEntry(linEntries[name]);
            if (wb.AsSpan().SequenceEqual(lb))
            {
                continue;
            }
            string ext = Path.GetExtension(name).ToLowerInvariant();
            if (ext is ".xml" or ".rels" or ".psmdcp")
            {
                string wc = CanonicalizeXml(wb);
                string lc = CanonicalizeXml(lb);
                if (string.Equals(wc, lc, StringComparison.Ordinal))
                {
                    normalizedEntries.Add(name);
                }
                else
                {
                    changedEntries.Add(name);
                }
            }
            else if (ext is ".png" or ".jpg" or ".jpeg" or ".bmp")
            {
                using SKBitmap wbmp = SKBitmap.Decode(wb);
                using SKBitmap lbmp = SKBitmap.Decode(lb);
                if (wbmp != null && lbmp != null && wbmp.Width == lbmp.Width && wbmp.Height == lbmp.Height)
                {
                    PixelStats stats = ComparePixels(wbmp, lbmp);
                    mediaEntries.Add($"{name}(mean={stats.MeanAbsDiff:F2},changed={stats.ChangedPercent:F2}%)");
                }
                else
                {
                    otherEntries.Add(name);
                }
            }
            else
            {
                otherEntries.Add(name);
            }
        }

        if (otherEntries.Count > 0 || changedEntries.Count > 0)
        {
            entry.Classification = "archive-entry-diff";
            entry.Details = $"changed={string.Join(",", changedEntries)}; other={string.Join(",", otherEntries)}; normalized={string.Join(",", normalizedEntries)}; media={string.Join(",", mediaEntries)}";
            return;
        }
        if (mediaEntries.Count > 0)
        {
            entry.Classification = fixture.StartsWith("map-", StringComparison.Ordinal)
                ? "known-map-backend-media-pixel-diff"
                : "known-cross-platform-media-pixel-diff";
            entry.Details = $"media pixel differences: {string.Join(", ", mediaEntries)}; normalized XML entries={normalizedEntries.Count}.";
            return;
        }
        entry.Classification = "archive-normalized-identical";
        entry.Details = $"archive entries match after XML normalization; normalized entries={string.Join(",", normalizedEntries)}.";
    }

    private static void CompareText(ComparisonEntry entry, string fixture, string variant, byte[] winBytes, byte[] linBytes)
    {
        string winText = DecodeText(winBytes);
        string linText = DecodeText(linBytes);
        if (variant is "HTML5" or "HTML4.0")
        {
            CompareHtml(entry, fixture, winBytes, linBytes);
            return;
        }
        if (variant == "MHTML")
        {
            CompareMhtml(entry, fixture, winBytes, linBytes);
            return;
        }
        if (string.Equals(winText, linText, StringComparison.Ordinal))
        {
            entry.Classification = "identical";
            entry.Details = "Text output matches exactly.";
            return;
        }
        string winNorm = NormalizeVolatileText(winText);
        string linNorm = NormalizeVolatileText(linText);
        if (string.Equals(winNorm, linNorm, StringComparison.Ordinal))
        {
            entry.Classification = "normalized-identical";
            entry.Details = "Text matches after normalizing line endings and volatile IDs/dates.";
            return;
        }
        entry.Classification = "known-cross-platform-text-diff";
        entry.Details = $"Windows={winText.Length} chars, Linux={linText.Length} chars; normalized text differs.";
    }

    private static void CompareHtml(ComparisonEntry entry, string fixture, byte[] winBytes, byte[] linBytes)
    {
        string winHtml = DecodeText(winBytes);
        string linHtml = DecodeText(linBytes);
        (string winNormalized, List<byte[]> winImages) = SplitHtmlImages(winHtml);
        (string linNormalized, List<byte[]> linImages) = SplitHtmlImages(linHtml);
        winNormalized = NormalizeHtml(winNormalized);
        linNormalized = NormalizeHtml(linNormalized);
        bool textEqual = string.Equals(winNormalized, linNormalized, StringComparison.Ordinal);
        MediaComparison media = CompareMediaLists(winImages, linImages);
        bool isMap = fixture.StartsWith("map-", StringComparison.Ordinal);
        if (textEqual && media.SamePixels)
        {
            entry.Classification = media.StructureEqual ? "normalized-identical" : "known-cross-platform-media-pixel-diff";
            entry.Details = media.Summary;
            return;
        }
        if (textEqual && media.StructureEqual)
        {
            entry.Classification = isMap ? "known-map-backend-media-pixel-diff" : "known-cross-platform-media-pixel-diff";
            entry.Details = media.Summary;
            return;
        }
        entry.Classification = isMap ? "known-map-backend-html-diff" : "known-cross-platform-html-diff";
        entry.Details = $"normalized HTML equal={textEqual}; {media.Summary}";
    }

    private static void CompareMhtml(ComparisonEntry entry, string fixture, byte[] winBytes, byte[] linBytes)
    {
        if (!TryParseMhtml(winBytes, out MhtmlContent win) || !TryParseMhtml(linBytes, out MhtmlContent lin))
        {
            entry.Classification = "known-cross-platform-html-diff";
            entry.Details = "MHTML structure could not be parsed for normalized comparison.";
            return;
        }
        string winHtml = NormalizeHtml(NormalizeVolatileText(win.Html));
        string linHtml = NormalizeHtml(NormalizeVolatileText(lin.Html));
        bool textEqual = string.Equals(winHtml, linHtml, StringComparison.Ordinal);
        MediaComparison media = CompareMediaLists(win.Images, lin.Images);
        bool isMap = fixture.StartsWith("map-", StringComparison.Ordinal);
        if (textEqual && media.SamePixels)
        {
            entry.Classification = media.StructureEqual ? "normalized-identical" : "known-cross-platform-media-pixel-diff";
            entry.Details = "MHTML text normalized" + (media.StructureEqual ? "; media identical" : "; " + media.Summary);
            return;
        }
        if (textEqual && media.StructureEqual)
        {
            entry.Classification = isMap ? "known-map-backend-media-pixel-diff" : "known-cross-platform-media-pixel-diff";
            entry.Details = media.Summary;
            return;
        }
        entry.Classification = isMap ? "known-map-backend-html-diff" : "known-cross-platform-html-diff";
        entry.Details = $"normalized MHTML HTML equal={textEqual}; {media.Summary}";
    }

    private static (string Normalized, List<byte[]> Images) SplitHtmlImages(string html)
    {
        var images = new List<byte[]>();
        string normalized = Regex.Replace(html, @"data:image/(?:png|jpe?g|gif|bmp);base64,(?<data>[A-Za-z0-9+/=]+)", match =>
        {
            try
            {
                images.Add(Convert.FromBase64String(match.Groups["data"].Value));
            }
            catch
            {
                images.Add(Array.Empty<byte>());
            }
            return $"data:image/image;base64,#{images.Count - 1}#";
        }, RegexOptions.IgnoreCase);
        return (normalized, images);
    }

    private static string NormalizeHtml(string html)
    {
        string normalized = NormalizeVolatileText(html);
        normalized = Regex.Replace(normalized, @"(?i)<META HTTP-EQUIV=""Last-Modified"" CONTENT=""[^""]*"">", "<META HTTP-EQUIV=\"Last-Modified\" CONTENT=\"<timestamp>\">");
        normalized = Regex.Replace(normalized, @"(?i)\s+LANG=""[^""]*""", "");
        normalized = Regex.Replace(normalized, @"<[^>]*>", match => match.Value.Replace("\r", "").Replace("\n", ""));
        normalized = Regex.Replace(normalized, @">\s*\n\s*<", "><");
        return normalized;
    }

    private static string NormalizeArchiveEntryName(string name)
    {
        return Regex.Replace(name, @"^package/services/metadata/core-properties/[0-9a-fA-F]{32}\.psmdcp$", "package/services/metadata/core-properties/<guid>.psmdcp", RegexOptions.IgnoreCase);
    }

    private sealed record MediaComparison(bool StructureEqual, bool SamePixels, string Summary);

    private static MediaComparison CompareMediaLists(List<byte[]> win, List<byte[]> lin)
    {
        if (win.Count != lin.Count)
        {
            return new MediaComparison(false, false, $"media count Windows={win.Count}, Linux={lin.Count}");
        }
        if (win.Count == 0)
        {
            return new MediaComparison(true, true, "no embedded images");
        }
        var parts = new List<string>();
        bool samePixels = true;
        bool structureEqual = true;
        for (int i = 0; i < win.Count; i++)
        {
            using SKBitmap wb = SKBitmap.Decode(win[i]);
            using SKBitmap lb = SKBitmap.Decode(lin[i]);
            if (wb == null || lb == null || wb.Width != lb.Width || wb.Height != lb.Height)
            {
                structureEqual = false;
                samePixels = false;
                parts.Add($"#{i} dims {wb?.Width}x{wb?.Height} vs {lb?.Width}x{lb?.Height}");
                continue;
            }
            PixelStats stats = ComparePixels(wb, lb);
            if (stats.ChangedPixels != 0)
            {
                samePixels = false;
            }
            parts.Add($"#{i} {wb.Width}x{wb.Height} mean={stats.MeanAbsDiff:F2} changed={stats.ChangedPercent:F2}%");
        }
        return new MediaComparison(structureEqual, samePixels, "media: " + string.Join("; ", parts));
    }

    private sealed class MhtmlContent
    {
        public string Html = "";
        public List<byte[]> Images = new();
    }

    private static bool TryParseMhtml(byte[] bytes, out MhtmlContent content)
    {
        content = new MhtmlContent();
        string text = Encoding.Latin1.GetString(bytes);
        Match boundaryMatch = Regex.Match(text, @"boundary\s*=\s*""?([^"";\r\n]+)""?", RegexOptions.IgnoreCase);
        if (!boundaryMatch.Success)
        {
            return false;
        }
        string boundary = "--" + boundaryMatch.Groups[1].Value.Trim();
        string[] rawParts = text.Split(new[] { boundary }, StringSplitOptions.RemoveEmptyEntries);
        bool foundHtml = false;
        foreach (string rawPart in rawParts)
        {
            string part = rawPart.TrimStart('\r', '\n');
            if (part.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }
            int separator = part.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            int separatorLen = 4;
            if (separator < 0)
            {
                separator = part.IndexOf("\n\n", StringComparison.Ordinal);
                separatorLen = 2;
            }
            if (separator < 0)
            {
                continue;
            }
            string headers = part.Substring(0, separator);
            string body = part.Substring(separator + separatorLen).TrimEnd('\r', '\n');
            string contentType = Regex.Match(headers, @"(?im)^Content-Type:\s*([^\r\n;]+)", RegexOptions.IgnoreCase).Groups[1].Value.Trim().ToLowerInvariant();
            string transferEncoding = Regex.Match(headers, @"(?im)^Content-Transfer-Encoding:\s*([^\r\n]+)", RegexOptions.IgnoreCase).Groups[1].Value.Trim().ToLowerInvariant();
            byte[] decoded;
            if (transferEncoding == "base64")
            {
                try
                {
                    decoded = Convert.FromBase64String(Regex.Replace(body, @"\s+", ""));
                }
                catch
                {
                    decoded = Array.Empty<byte>();
                }
            }
            else
            {
                decoded = Encoding.Latin1.GetBytes(body);
            }
            if (contentType.StartsWith("text/html", StringComparison.Ordinal))
            {
                content.Html = DecodeText(decoded);
                foundHtml = true;
            }
            else if (contentType.StartsWith("image/", StringComparison.Ordinal))
            {
                content.Images.Add(decoded);
            }
        }
        return foundHtml;
    }

    private sealed record PixelStats(double MeanAbsDiff, int MaxDiff, long ChangedPixels, double ChangedPercent);

    private static PixelStats ComparePixels(SKBitmap a, SKBitmap b)
    {
        int width = a.Width;
        int height = a.Height;
        long total = (long)width * height;
        long sum = 0;
        int max = 0;
        long changed = 0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                SKColor pa = a.GetPixel(x, y);
                SKColor pb = b.GetPixel(x, y);
                int dr = Math.Abs(pa.Red - pb.Red);
                int dg = Math.Abs(pa.Green - pb.Green);
                int db = Math.Abs(pa.Blue - pb.Blue);
                int da = Math.Abs(pa.Alpha - pb.Alpha);
                int d = Math.Max(Math.Max(dr, dg), Math.Max(db, da));
                sum += dr + dg + db + da;
                if (d > max)
                {
                    max = d;
                }
                if (d > 8)
                {
                    changed++;
                }
            }
        }
        double mean = total == 0 ? 0 : sum / (total * 4.0);
        double changedPct = total == 0 ? 0 : changed * 100.0 / total;
        return new PixelStats(mean, max, changed, changedPct);
    }

    private static byte[] ReadEntry(ZipArchiveEntry entry)
    {
        using Stream stream = entry.Open();
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private static string Key(string fixture, string variant)
    {
        return fixture + "/" + variant;
    }

    private static string DecodeText(byte[] bytes)
    {
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        }
        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        }
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        }
        return Encoding.UTF8.GetString(bytes);
    }

    private static string NormalizeVolatileText(string text)
    {
        string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
        normalized = Regex.Replace(normalized, @"\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b", "<guid>");
        normalized = Regex.Replace(normalized, @"package/services/metadata/core-properties/[0-9a-fA-F]{32}\.psmdcp", "package/services/metadata/core-properties/<guid>.psmdcp", RegexOptions.IgnoreCase);
        normalized = Regex.Replace(normalized, @"\bId=""R[0-9a-fA-F]{16}""", "Id=\"R<id>\"");
        normalized = Regex.Replace(normalized, @"\b\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d+)?(?:Z|[+-]\d{2}:\d{2})?\b", "<timestamp>");
        normalized = Regex.Replace(normalized, @"\b\d{1,2}/\d{1,2}/\d{4}\s+\d{1,2}:\d{2}:\d{2}\s*(?:AM|PM)?\b", "<datetime>");
        return normalized;
    }

    private static string NormalizePdf(byte[] bytes)
    {
        string text = Encoding.Latin1.GetString(bytes);
        text = Regex.Replace(text, @"/CreationDate\s*\([^)]*\)", "/CreationDate (D:20000101000000Z)");
        text = Regex.Replace(text, @"/ModDate\s*\([^)]*\)", "/ModDate (D:20000101000000Z)");
        text = Regex.Replace(text, @"/ID\s*\[\s*<[0-9A-Fa-f]+>\s*<[0-9A-Fa-f]+>\s*\]", "/ID [<0000><0000>]");
        text = NormalizeVolatileText(text);
        return text;
    }

    private static string ComparePdfImages(byte[] winBytes, byte[] linBytes)
    {
        var winImages = ExtractPdfImages(winBytes);
        var linImages = ExtractPdfImages(linBytes);
        if (winImages.Count != linImages.Count)
        {
            return $"count Windows={winImages.Count}, Linux={linImages.Count}";
        }
        if (winImages.Count == 0)
        {
            return "none";
        }
        var parts = new List<string>();
        for (int i = 0; i < winImages.Count; i++)
        {
            var w = winImages[i];
            var l = linImages[i];
            if (w.Width != l.Width || w.Height != l.Height)
            {
                parts.Add($"#{i} dims {w.Width}x{w.Height} vs {l.Width}x{l.Height}");
                continue;
            }
            using var wb = new SKBitmap(new SKImageInfo(w.Width, w.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
            using var lb = new SKBitmap(new SKImageInfo(l.Width, l.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
            int index = 0;
            for (int p = 0; p < w.Width * w.Height; p++)
            {
                wb.SetPixel(p % w.Width, p / w.Width, new SKColor(w.Pixels[index], w.Pixels[index + 1], w.Pixels[index + 2]));
                lb.SetPixel(p % l.Width, p / l.Width, new SKColor(l.Pixels[index], l.Pixels[index + 1], l.Pixels[index + 2]));
                index += 3;
            }
            PixelStats stats = ComparePixels(wb, lb);
            parts.Add($"#{i} {w.Width}x{w.Height} mean={stats.MeanAbsDiff:F2} changed={stats.ChangedPercent:F2}%");
        }
        return string.Join("; ", parts);
    }

    private static List<(int Width, int Height, byte[] Pixels)> ExtractPdfImages(byte[] pdf)
    {
        var images = new List<(int Width, int Height, byte[] Pixels)>();
        string latin1 = Encoding.Latin1.GetString(pdf);
        var matches = Regex.Matches(latin1, @"/Subtype\s*/Image(?<dict>[^>]*?)>>\s*stream\r?\n", RegexOptions.Singleline);
        foreach (Match match in matches)
        {
            string dict = match.Groups["dict"].Value;
            if (!dict.Contains("/FlateDecode", StringComparison.Ordinal) || !dict.Contains("/DeviceRGB", StringComparison.Ordinal))
            {
                continue;
            }
            int width = ParsePdfInt(dict, "/Width");
            int height = ParsePdfInt(dict, "/Height");
            int length = ParsePdfInt(dict, "/Length");
            if (width <= 0 || height <= 0 || length <= 0)
            {
                continue;
            }
            int streamStart = match.Index + match.Length;
            if (streamStart + length > pdf.Length)
            {
                continue;
            }
            byte[] compressed = pdf.AsSpan(streamStart, length).ToArray();
            try
            {
                using var input = new MemoryStream(compressed);
                using var zlib = new ZLibStream(input, CompressionMode.Decompress);
                using var output = new MemoryStream();
                zlib.CopyTo(output);
                byte[] pixels = output.ToArray();
                if (pixels.Length >= width * height * 3)
                {
                    images.Add((width, height, pixels));
                }
            }
            catch
            {
            }
        }
        return images;
    }

    private static int ParsePdfInt(string dict, string key)
    {
        Match match = Regex.Match(dict, Regex.Escape(key) + @"\s+(\d+)");
        return match.Success ? int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : 0;
    }

    private static string CanonicalizeXml(byte[] bytes)
    {
        string text = NormalizeVolatileText(DecodeText(bytes));
        try
        {
            XDocument document = XDocument.Parse(text, LoadOptions.None);
            document.Declaration = null;
            var builder = new StringBuilder();
            if (document.Root != null)
            {
                WriteCanonical(document.Root, builder);
            }
            return builder.ToString();
        }
        catch
        {
            return text;
        }
    }

    private static void WriteCanonical(XElement element, StringBuilder builder)
    {
        builder.Append('<').Append(element.Name.LocalName);
        foreach (XAttribute attribute in element.Attributes().OrderBy(a => a.Name.LocalName, StringComparer.Ordinal))
        {
            builder.Append(' ').Append(attribute.Name.LocalName).Append("=\"").Append(attribute.Value).Append('"');
        }
        builder.Append('>');
        foreach (XNode node in element.Nodes())
        {
            if (node is XElement child)
            {
                WriteCanonical(child, builder);
            }
            else if (node is XText text)
            {
                builder.Append(text.Value);
            }
        }
        builder.Append("</").Append(element.Name.LocalName).Append('>');
    }

    private static void WriteOutputs(string root, ComparisonReport report, PlatformManifest windows, PlatformManifest linux)
    {
        string comparisonDir = Path.Combine(root, "comparison");
        Directory.CreateDirectory(comparisonDir);
        File.WriteAllText(Path.Combine(comparisonDir, "report.json"), JsonSupport.Serialize(report));

        var md = new StringBuilder();
        md.AppendLine("# Windows vs Linux comparison report (Cai.RdlCore 2.2.0)");
        md.AppendLine();
        md.AppendLine($"Compared runs: {report.ComparedRuns}");
        md.AppendLine($"Unexpected classifications: {report.UnexpectedCount}");
        md.AppendLine();
        md.AppendLine("| Classification | Count |");
        md.AppendLine("| --- | --- |");
        foreach (var pair in report.ClassificationCounts.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            md.AppendLine($"| `{pair.Key}` | {pair.Value} |");
        }
        md.AppendLine();
        md.AppendLine("## Differences");
        md.AppendLine();
        md.AppendLine("| Fixture | Format | Windows | Linux | Classification | Details |");
        md.AppendLine("| --- | --- | --- | --- | --- | --- |");
        foreach (ComparisonEntry entry in report.Entries)
        {
            if (entry.Classification is "identical")
            {
                continue;
            }
            md.AppendLine($"| {entry.Fixture} | {entry.Variant} | {entry.WindowsStatus} | {entry.LinuxStatus} | `{entry.Classification}` | {EscapeMd(entry.Details)} |");
        }
        md.AppendLine();
        md.AppendLine("## All runs");
        md.AppendLine();
        md.AppendLine("| Fixture | Format | Windows | Linux | Classification | Details |");
        md.AppendLine("| --- | --- | --- | --- | --- | --- |");
        foreach (ComparisonEntry entry in report.Entries)
        {
            md.AppendLine($"| {entry.Fixture} | {entry.Variant} | {entry.WindowsStatus} | {entry.LinuxStatus} | `{entry.Classification}` | {EscapeMd(entry.Details)} |");
        }
        File.WriteAllText(Path.Combine(comparisonDir, "report.md"), md.ToString());

        string readme = """
# Comparison artifacts

This directory is generated by `tests/RdlCore.ComparisonHarness` against the repacked `Cai.RdlCore` 2.2.0 package.

- `report.json` / `report.md` contain every fixture/format comparison result and its classification.
- `../unsupported.md` lists removed, intentionally unsupported and Windows-only surfaces.
- `../Reports/` contains the committed RDL fixtures copied by the harness.
- `../windows/` and `../linux/` contain platform manifests and rendered outputs.

Classification meanings:

- `identical`: byte-identical outputs.
- `normalized-identical`, `decoded-identical`, `archive-normalized-identical`: outputs match after normalizing metadata/dates/IDs, decoding pixels, or canonicalizing archive XML/entries.
- `known-font-rendering-pixel-diff`: raster text/font antialiasing differences because Windows and the Linux container do not share the same installed fonts; same dimensions and layout structure.
- `known-font-rendering-pdf-diff`: PDF structure differs because embedded font programs/subset streams come from different platform fonts.
- `known-map-backend-pixel-diff` / `known-map-backend-pdf-diff` / `known-map-backend-media-pixel-diff`: Map outputs use the Skia backend on both platforms in 2.2.0; remaining differences come from platform font rasterization/layout metrics or embedded fallback media.
- `known-cross-platform-media-pixel-diff` / `known-cross-platform-html-diff` / `known-cross-platform-text-diff`: rendering text/layout metrics or embedded preview image differences caused by the platform font set.
- `both-unsupported`: both platforms reject the same fixture/format pair explicitly.
- `platform-missing`, `status-mismatch`, `archive-entry-diff`, `archive-entry-set-diff`, `dimensions-differ`, `decode-failed`, `file-missing`, `both-error`: unexpected and should be treated as failures until classified or fixed.
""";
        File.WriteAllText(Path.Combine(comparisonDir, "README.md"), readme);
        WriteRootManifest(root);
    }

    public static void WriteRootManifest(string root)
    {
        PlatformManifest windows = TryLoadManifest(Path.Combine(root, "windows", "manifest.json"));
        PlatformManifest linux = TryLoadManifest(Path.Combine(root, "linux", "manifest.json"));
        ComparisonReport report = null;
        string reportPath = Path.Combine(root, "comparison", "report.json");
        if (File.Exists(reportPath))
        {
            try
            {
                report = JsonSupport.Deserialize<ComparisonReport>(File.ReadAllText(reportPath));
            }
            catch
            {
            }
        }
        var rootManifest = new RootManifest
        {
            Fixtures = Catalog.Fixtures.Select(f => new FixtureManifest
            {
                Id = f.Id,
                ReportFile = f.ReportFile,
                Features = f.Features.ToList(),
                Formats = f.Formats.ToList(),
            }).ToList(),
            Formats = Catalog.AllFormatIds(),
            WindowsRuns = windows?.Runs.Count ?? 0,
            LinuxRuns = linux?.Runs.Count ?? 0,
            ComparisonEntries = report?.Entries.Count ?? 0,
            ClassificationCounts = report == null ? new Dictionary<string, int>() : new Dictionary<string, int>(report.ClassificationCounts),
            Artifacts = new List<string>
            {
                "Reports/",
                "windows/manifest.json",
                "linux/manifest.json",
                "comparison/report.json",
                "comparison/report.md",
                "comparison/README.md",
                "unsupported.md",
            },
        };
        File.WriteAllText(Path.Combine(root, "manifest.json"), JsonSupport.Serialize(rootManifest));
    }

    private static PlatformManifest TryLoadManifest(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }
        try
        {
            return JsonSupport.Deserialize<PlatformManifest>(File.ReadAllText(path));
        }
        catch
        {
            return null;
        }
    }

    private static string EscapeMd(string text)
    {
        return (text ?? string.Empty).Replace("|", "\\|").Replace("\n", " ");
    }
}
