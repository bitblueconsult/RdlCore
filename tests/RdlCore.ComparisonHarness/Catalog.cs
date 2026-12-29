namespace RdlCore.ComparisonHarness;

public static class Catalog
{
    public static readonly FormatSpec[] FormatSpecs =
    {
        new() { Id = "PDF", Format = "PDF", Extension = ".pdf" },
        new() { Id = "IMAGE-PNG", Format = "IMAGE", DeviceInfo = "<DeviceInfo><OutputFormat>PNG</OutputFormat></DeviceInfo>", Extension = ".png" },
        new() { Id = "IMAGE-JPEG", Format = "IMAGE", DeviceInfo = "<DeviceInfo><OutputFormat>JPEG</OutputFormat></DeviceInfo>", Extension = ".jpg" },
        new() { Id = "HTML5", Format = "HTML5", Extension = ".html" },
        new() { Id = "HTML4.0", Format = "HTML4.0", Extension = ".html" },
        new() { Id = "MHTML", Format = "MHTML", Extension = ".mhtml" },
        new() { Id = "EXCELOPENXML", Format = "EXCELOPENXML", Extension = ".xlsx" },
        new() { Id = "EXCELTABLES", Format = "EXCELTABLES", Extension = ".xlsx" },
        new() { Id = "WORDOPENXML", Format = "WORDOPENXML", Extension = ".docx" },
        new() { Id = "CSV", Format = "CSV", Extension = ".csv" },
        new() { Id = "CSV2", Format = "CSV2", Extension = ".csv" },
        new() { Id = "XML", Format = "XML", Extension = ".xml" },
        new() { Id = "PPTX", Format = "PPTX", Extension = ".pptx" },
        new() { Id = "PPTX-RASTER", Format = "PPTX", DeviceInfo = "<DeviceInfo><Editable>false</Editable></DeviceInfo>", Extension = ".pptx" },
    };

    private static readonly string[] AllFormats = FormatSpecs.Select(f => f.Id).ToArray();

    private static readonly string[] VisualFormats =
    {
        "PDF", "IMAGE-PNG", "IMAGE-JPEG", "HTML5", "HTML4.0", "MHTML",
        "EXCELOPENXML", "EXCELTABLES", "WORDOPENXML", "PPTX", "PPTX-RASTER",
    };

    public static readonly FixtureDef[] Fixtures =
    {
        new()
        {
            Id = "tabular-groups-merges",
            ReportFile = "tabular-groups-merges.rdlc",
            Features = new[] { "tabular", "tablix", "row-group", "cell-merge", "aggregates", "expressions", "formatting" },
            Formats = AllFormats,
        },
        new()
        {
            Id = "chart-column",
            ReportFile = "chart-column.rdlc",
            Features = new[] { "chart", "column", "series-group", "category-group", "labels", "legend", "title", "axes" },
            Formats = VisualFormats,
        },
        new()
        {
            Id = "sparkline-line",
            ReportFile = "sparkline-line.rdlc",
            Features = new[] { "chart", "sparkline", "line", "minimal-chart" },
            Formats = VisualFormats,
        },
        new()
        {
            Id = "rich-text-image",
            ReportFile = "rich-text-image.rdlc",
            Features = new[] { "rich-text", "multiple-runs", "styles", "embedded-image" },
            Formats = VisualFormats,
        },
        new()
        {
            Id = "subreport-expressions-parameters",
            ReportFile = "subreport-expressions-parameters.rdlc",
            Features = new[] { "subreport", "parameters", "expressions", "aggregates", "tabular", "tablix" },
            Formats = AllFormats,
            HasSubreport = true,
            Parameters = new[] { "ReportTitle" },
        },
        new()
        {
            Id = "map-static",
            ReportFile = "map-static.rdlc",
            Features = new[] { "map", "static-points", "wkt-points", "color-scale-rule", "legend" },
            Formats = VisualFormats,
        },
        new()
        {
            Id = "map-dataset",
            ReportFile = "map-dataset.rdlc",
            Features = new[] { "map", "dataset-bound", "wkt-points", "color-scale-rule" },
            Formats = VisualFormats,
        },
        new()
        {
            Id = "map-wkt",
            ReportFile = "map-wkt.rdlc",
            Features = new[] { "map", "wkt", "polygon", "line", "point", "static-geometry" },
            Formats = VisualFormats,
        },
        new()
        {
            Id = "map-tiles-offline",
            ReportFile = "map-tiles-offline.rdlc",
            Features = new[] { "map", "tile-layer", "offline-tile-provider", "border-skin" },
            Formats = VisualFormats,
            HasMainData = false,
            HasOfflineTiles = true,
        },
        new()
        {
            Id = "map-trade-africa",
            ReportFile = "map-trade-africa.rdlc",
            Features = new[] { "map", "geographic", "mercator", "embedded-polygons", "dataset-bound-points", "color-range-rule", "size-rule", "legend", "title" },
            Formats = VisualFormats,
            DataSetName = "Trade",
        },
        new()
        {
            Id = "map-trade-africa-tiles",
            ReportFile = "map-trade-africa-tiles.rdlc",
            Features = new[] { "map", "geographic", "mercator", "tile-layer", "xyz-tile-provider", "geographic-raster-tiles", "dataset-bound-points", "color-range-rule", "size-rule", "legend", "title" },
            Formats = VisualFormats,
            DataSetName = "Trade",
            HasGeographicTiles = true,
        },
        new()
        {
            Id = "map-trade-accra",
            ReportFile = "map-trade-accra.rdlc",
            Features = new[] { "map", "geographic", "mercator", "embedded-basemap", "embedded-points", "color-range-rule", "size-rule", "legend", "title" },
            Formats = VisualFormats,
            HasMainData = false,
        },
    };

    public static FormatSpec GetFormat(string id)
    {
        foreach (FormatSpec spec in FormatSpecs)
        {
            if (string.Equals(spec.Id, id, StringComparison.Ordinal))
            {
                return spec;
            }
        }
        throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown format id.");
    }

    public static List<string> AllFormatIds()
    {
        return FormatSpecs.Select(f => f.Id).ToList();
    }
}
