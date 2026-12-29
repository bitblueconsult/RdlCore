using System.Text.Json.Serialization;

namespace RdlCore.ComparisonHarness;

public sealed class FormatSpec
{
    public string Id { get; init; }
    public string Format { get; init; }
    public string DeviceInfo { get; init; }
    public string Extension { get; init; }
}

public sealed class FixtureDef
{
    public string Id { get; init; }
    public string ReportFile { get; init; }
    public string[] Features { get; init; }
    public string[] Formats { get; init; }
    public bool HasMainData { get; init; } = true;
    public string DataSetName { get; init; } = "Data";
    public bool HasSubreport { get; init; }
    public bool HasOfflineTiles { get; init; }
    public bool HasGeographicTiles { get; init; }
    public string[] Parameters { get; init; } = Array.Empty<string>();
}

public sealed class PlatformManifest
{
    public int SchemaVersion { get; set; } = 1;
    public string Package { get; set; } = "Cai.RdlCore";
    public string PackageVersion { get; set; } = "2.1.0";
    public string Platform { get; set; }
    public string OsDescription { get; set; }
    public string ProcessArchitecture { get; set; }
    public string FrameworkDescription { get; set; }
    public List<FixtureManifest> Fixtures { get; set; } = new();
    public List<RunManifest> Runs { get; set; } = new();
}

public sealed class FixtureManifest
{
    public string Id { get; set; }
    public string ReportFile { get; set; }
    public List<string> Features { get; set; } = new();
    public List<string> Formats { get; set; } = new();
}

public sealed class RunManifest
{
    public string Fixture { get; set; }
    public string Variant { get; set; }
    public string Format { get; set; }
    public string DeviceInfo { get; set; }
    public string Status { get; set; }
    public string ErrorType { get; set; }
    public string ErrorMessage { get; set; }
    public string Output { get; set; }
    public long Bytes { get; set; }
    public string Sha256 { get; set; }
}

public sealed class ComparisonReport
{
    public int SchemaVersion { get; set; } = 1;
    public string Package { get; set; } = "Cai.RdlCore";
    public string PackageVersion { get; set; } = "2.1.0";
    public Dictionary<string, int> ClassificationCounts { get; set; } = new();
    public int TotalRuns { get; set; }
    public int ComparedRuns { get; set; }
    public int UnexpectedCount { get; set; }
    public List<ComparisonEntry> Entries { get; set; } = new();
}

public sealed class ComparisonEntry
{
    public string Fixture { get; set; }
    public string Variant { get; set; }
    public string Format { get; set; }
    public string WindowsStatus { get; set; }
    public string LinuxStatus { get; set; }
    public string Classification { get; set; }
    public string Details { get; set; }
    [JsonExtensionData]
    public Dictionary<string, object> Extra { get; set; }
}

public sealed class RootManifest
{
    public int SchemaVersion { get; set; } = 1;
    public string Package { get; set; } = "Cai.RdlCore";
    public string PackageVersion { get; set; } = "2.1.0";
    public string Harness { get; set; } = "RdlCore.ComparisonHarness";
    public List<FixtureManifest> Fixtures { get; set; } = new();
    public List<string> Formats { get; set; } = new();
    public int WindowsRuns { get; set; }
    public int LinuxRuns { get; set; }
    public int ComparisonEntries { get; set; }
    public Dictionary<string, int> ClassificationCounts { get; set; } = new();
    public List<string> Artifacts { get; set; } = new();
}
