using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Reporting.Map.WebForms;
using Microsoft.Reporting.NETCore;
using RdlCore.TestSupport;

namespace RdlCore.ComparisonHarness;

public sealed class SalesRow
{
    public string Region { get; set; }
    public string Category { get; set; }
    public string SubCategory { get; set; }
    public string Series { get; set; }
    public double Value { get; set; }
    public double Value2 { get; set; }
    public double Target { get; set; }
    public int Id { get; set; }
    public string Location { get; set; }
    public string City { get; set; }
    public string Notes { get; set; }
}

public static class FixtureData
{
    public static List<SalesRow> CreateRows(string fixtureId)
    {
        switch (fixtureId)
        {
            case "tabular-groups-merges":
            case "subreport-expressions-parameters":
                return CreateSalesRows();
            case "chart-column":
            case "sparkline-line":
                return CreateChartRows();
            case "map-dataset":
                return new List<SalesRow>
                {
                    new() { Id = 1, Location = "POINT (0 0)", Value = 10 },
                    new() { Id = 2, Location = "POINT (1 1)", Value = 50 },
                    new() { Id = 3, Location = "POINT (2 2)", Value = 90 },
                };
            case "map-trade-africa":
            case "map-trade-africa-tiles":
                return new List<SalesRow>
                {
                    new() { Id = 1, City = "Casablanca", Location = "POINT (-7.5898 33.5731)", Value = 72 },
                    new() { Id = 2, City = "Cairo", Location = "POINT (31.2357 30.0444)", Value = 85 },
                    new() { Id = 3, City = "Dakar", Location = "POINT (-17.4467 14.6928)", Value = 48 },
                    new() { Id = 4, City = "Lagos", Location = "POINT (3.3792 6.5244)", Value = 95 },
                    new() { Id = 5, City = "Addis Ababa", Location = "POINT (38.7578 9.0084)", Value = 54 },
                    new() { Id = 6, City = "Nairobi", Location = "POINT (36.8219 -1.2921)", Value = 77 },
                    new() { Id = 7, City = "Kinshasa", Location = "POINT (15.2663 -4.4419)", Value = 39 },
                    new() { Id = 8, City = "Johannesburg", Location = "POINT (28.0473 -26.2041)", Value = 88 },
                    new() { Id = 9, City = "Cape Town", Location = "POINT (18.4241 -33.9249)", Value = 66 },
                };
            default:
                return new List<SalesRow>();
        }
    }

    private static List<SalesRow> CreateSalesRows()
    {
        return new List<SalesRow>
        {
            new() { Region = "North", Category = "Widgets", SubCategory = "A", Series = "2024", Value = 10, Target = 12, Notes = "alpha" },
            new() { Region = "North", Category = "Widgets", SubCategory = "B", Series = "2025", Value = 15, Target = 12, Notes = "beta" },
            new() { Region = "North", Category = "Gadgets", SubCategory = "A", Series = "2024", Value = 20, Target = 18, Notes = "gamma" },
            new() { Region = "South", Category = "Widgets", SubCategory = "B", Series = "2024", Value = 12, Target = 12, Notes = "delta" },
            new() { Region = "South", Category = "Gadgets", SubCategory = "A", Series = "2025", Value = 8, Target = 10, Notes = "epsilon" },
            new() { Region = "South", Category = "Gadgets", SubCategory = "B", Series = "2025", Value = 14, Target = 13, Notes = "zeta" },
        };
    }

    private static List<SalesRow> CreateChartRows()
    {
        string[] categories = { "North America", "Europe", "Asia Pacific", "Latin America" };
        string[] series = { "FY 2024", "FY 2025" };
        double[,] values = { { 12.5, 20.5 }, { 18.0, 24.0 }, { 9.5, 17.0 }, { 14.0, 21.0 }, { 16.0, 23.5 }, { 11.0, 19.0 }, { 7.0, 15.0 }, { 13.5, 22.0 } };
        var rows = new List<SalesRow>();
        int index = 0;
        foreach (string category in categories)
        {
            foreach (string serie in series)
            {
                rows.Add(new SalesRow
                {
                    Region = category,
                    Category = category,
                    SubCategory = index % 2 == 0 ? "A" : "B",
                    Series = serie,
                    Value = values[index, 0],
                    Value2 = values[index, 1],
                });
                index++;
            }
        }
        return rows;
    }
}

public static class Renderer
{
    private const string ParameterTitleValue = "2.1.0 Comparison Title";

    public static PlatformManifest RenderAll(string root, string fixturesSourceDir, string fixtureFilter = null)
    {
        Prepare(root, fixturesSourceDir);
        string platform = OperatingSystem.IsWindows() ? "windows" : "linux";
        string platformDir = Path.Combine(root, platform);
        if (Directory.Exists(platformDir))
        {
            CleanDirectory(platformDir);
        }
        Directory.CreateDirectory(platformDir);
        string reportsDir = Path.Combine(root, "Reports");

        var manifest = new PlatformManifest
        {
            Platform = platform,
            OsDescription = RuntimeInformation.OSDescription,
            ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
            FrameworkDescription = RuntimeInformation.FrameworkDescription,
        };
        foreach (FixtureDef fixture in Catalog.Fixtures)
        {
            manifest.Fixtures.Add(new FixtureManifest
            {
                Id = fixture.Id,
                ReportFile = fixture.ReportFile,
                Features = fixture.Features.ToList(),
                Formats = fixture.Formats.ToList(),
            });
        }

        OfflineTileServer tileServer = null;
        GeographicTileServer geoTileServer = null;
        if (Catalog.Fixtures.Any(f => f.HasOfflineTiles))
        {
            tileServer = new OfflineTileServer();
        }
        if (Catalog.Fixtures.Any(f => f.HasGeographicTiles))
        {
            geoTileServer = new GeographicTileServer();
        }

        try
        {
            foreach (FixtureDef fixture in Catalog.Fixtures)
            {
                if (!string.IsNullOrEmpty(fixtureFilter) && !string.Equals(fixture.Id, fixtureFilter, StringComparison.Ordinal))
                {
                    continue;
                }
                if (fixture.HasGeographicTiles)
                {
                    MapTileProvider.Default = new MapTileProvider
                    {
                        UrlTemplate = $"http://127.0.0.1:{geoTileServer.Port}/tiles/{{z}}/{{x}}/{{y}}.png",
                        TimeoutMilliseconds = 5000,
                    };
                }
                else if (fixture.HasOfflineTiles)
                {
                    MapTileProvider.Default = new MapTileProvider
                    {
                        UrlTemplate = $"http://127.0.0.1:{tileServer.Port}/tiles/{{z}}/{{x}}/{{y}}.png",
                        TimeoutMilliseconds = 5000,
                    };
                }
                else
                {
                    MapTileProvider.Default = null;
                }
                string fixtureOutputDir = Path.Combine(platformDir, fixture.Id);
                Directory.CreateDirectory(fixtureOutputDir);
                foreach (string formatId in fixture.Formats)
                {
                    FormatSpec spec = Catalog.GetFormat(formatId);
                    RunManifest run = RenderOne(root, platformDir, reportsDir, fixture, spec);
                    manifest.Runs.Add(run);
                    if (!string.Equals(run.Status, "ok", StringComparison.Ordinal))
                    {
                        Console.WriteLine($"[{run.Status}] {fixture.Id}/{spec.Id}: {run.ErrorType}: {run.ErrorMessage}");
                    }
                }
            }
        }
        finally
        {
            MapTileProvider.Default = null;
            tileServer?.Dispose();
            geoTileServer?.Dispose();
        }

        string manifestPath = Path.Combine(platformDir, "manifest.json");
        File.WriteAllText(manifestPath, JsonSupport.Serialize(manifest));
        Comparison.WriteRootManifest(root);
        Console.WriteLine($"Rendered {manifest.Runs.Count(r => r.Status == "ok")}/{manifest.Runs.Count} runs for {platform}.");
        return manifest;
    }

    private static void CleanDirectory(string path)
    {
        foreach (string file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
        {
            try
            {
                File.SetAttributes(file, FileAttributes.Normal);
                File.Delete(file);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
        foreach (string directory in Directory.EnumerateDirectories(path, "*", SearchOption.AllDirectories)
            .OrderByDescending(d => d.Length))
        {
            try
            {
                Directory.Delete(directory, recursive: true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    public static void Prepare(string root, string fixturesSourceDir)
    {
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(Path.Combine(root, "Reports"));
        Directory.CreateDirectory(Path.Combine(root, "windows"));
        Directory.CreateDirectory(Path.Combine(root, "linux"));
        Directory.CreateDirectory(Path.Combine(root, "comparison"));
        if (string.IsNullOrEmpty(fixturesSourceDir) || !Directory.Exists(fixturesSourceDir))
        {
            return;
        }
        foreach (string source in Directory.GetFiles(fixturesSourceDir))
        {
            File.Copy(source, Path.Combine(root, "Reports", Path.GetFileName(source)), overwrite: true);
        }
        string unsupportedTemplate = Path.Combine(fixturesSourceDir, "..", "unsupported.md");
        if (File.Exists(unsupportedTemplate))
        {
            File.Copy(unsupportedTemplate, Path.Combine(root, "unsupported.md"), overwrite: true);
        }
    }

    private static RunManifest RenderOne(string root, string platformDir, string reportsDir, FixtureDef fixture, FormatSpec spec)
    {
        var run = new RunManifest
        {
            Fixture = fixture.Id,
            Variant = spec.Id,
            Format = spec.Format,
            DeviceInfo = spec.DeviceInfo,
        };
        try
        {
            using var report = new LocalReport();
            using (var mainStream = File.OpenRead(Path.Combine(reportsDir, fixture.ReportFile)))
            {
                report.LoadReportDefinition(mainStream);
            }
            List<SalesRow> rows = FixtureData.CreateRows(fixture.Id);
            if (fixture.HasSubreport)
            {
                using (var subStream = File.OpenRead(Path.Combine(reportsDir, "SubreportDetail.rdlc")))
                {
                    report.LoadSubreportDefinition("SubreportDetail", subStream);
                }
                report.SubreportProcessing += (_, e) =>
                {
                    if (e.DataSourceNames.Any(name => string.Equals(name, "Data", StringComparison.OrdinalIgnoreCase)))
                    {
                        e.DataSources.Add(new ReportDataSource("Data", FixtureData.CreateRows("subreport-expressions-parameters")));
                    }
                };
            }
            if (fixture.HasMainData)
            {
                report.DataSources.Add(new ReportDataSource(fixture.DataSetName, rows));
            }
            if (fixture.Parameters.Length > 0)
            {
                report.SetParameters(fixture.Parameters.Select(name => new ReportParameter(name, ParameterTitleValue)));
            }
            byte[] output = string.IsNullOrEmpty(spec.DeviceInfo)
                ? report.Render(spec.Format)
                : report.Render(spec.Format, spec.DeviceInfo);
            string filePath = Path.Combine(platformDir, fixture.Id, spec.Id + spec.Extension);
            File.WriteAllBytes(filePath, output);
            run.Status = "ok";
            run.Output = Path.GetRelativePath(root, filePath).Replace('\\', '/');
            run.Bytes = output.Length;
            run.Sha256 = Hash(output);
            Console.WriteLine($"[ok] {fixture.Id}/{spec.Id}: {output.Length} bytes");
        }
        catch (Exception ex)
        {
            if (Environment.GetEnvironmentVariable("HARNESS_DEBUG") == "1")
            {
                Console.Error.WriteLine(ex);
            }
            Exception inner = Unwrap(ex);
            bool unsupported = inner is PlatformNotSupportedException or NotSupportedException or ArgumentOutOfRangeException;
            run.Status = unsupported ? "unsupported" : "error";
            run.ErrorType = inner.GetType().FullName;
            run.ErrorMessage = inner.Message;
        }
        return run;
    }

    private static Exception Unwrap(Exception exception)
    {
        Exception current = exception;
        while (current.InnerException != null)
        {
            current = current.InnerException;
        }
        return current;
    }

    private static string Hash(byte[] bytes)
    {
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }
}

public static class JsonSupport
{
    public static readonly System.Text.Json.JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Serialize<T>(T value)
    {
        return System.Text.Json.JsonSerializer.Serialize(value, Options) + "\n";
    }

    public static T Deserialize<T>(string json)
    {
        return System.Text.Json.JsonSerializer.Deserialize<T>(json, Options);
    }
}
