using System.Text;
using SkiaSharp;

namespace RdlCore.Chart.PackageTests;

internal sealed class ChartSpec
{
    public string Type { get; init; } = "Column";
    public string Subtype { get; init; }
    public bool ThreeD { get; init; }
    public bool Sunburst { get; init; }
    public bool Sparkline { get; init; }
    public bool UseImages { get; init; }
    public bool LongLabels { get; init; }
}

internal sealed class ChartRow
{
    public string Category { get; set; }
    public string SubCategory { get; set; }
    public string Series { get; set; }
    public double Value { get; set; }
    public double Value2 { get; set; }
}

internal static class ReportFactory
{
    public static string CreatePngBase64()
    {
        using var bitmap = new SKBitmap(12, 12);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(new SKColor(255, 190, 40));
            using var paint = new SKPaint { Color = new SKColor(180, 40, 120) };
            canvas.DrawRect(2, 2, 4, 8, paint);
        }
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return Convert.ToBase64String(data.ToArray());
    }

    public static List<ChartRow> CreateRows(bool longLabels = false)
    {
        string[] categories = longLabels
            ? new[]
            {
                "North America Enterprise and Public Sector",
                "Europe, Middle East and Africa",
                "Asia Pacific including Japan and Australia",
                "Latin America and Caribbean"
            }
            : new[] { "North America", "Europe", "Asia Pacific", "Latin America" };
        string[] series = longLabels
            ? new[] { "Fiscal Year 2024 Actual Revenue", "Fiscal Year 2025 Forecast Revenue" }
            : new[] { "FY 2024", "FY 2025" };
        var rows = new List<ChartRow>();
        double[,] values = { { 12.5, 20.5 }, { 18.0, 24.0 }, { 9.5, 17.0 }, { 14.0, 21.0 }, { 16.0, 23.5 }, { 11.0, 19.0 }, { 7.0, 15.0 }, { 13.5, 22.0 } };
        int index = 0;
        foreach (string category in categories)
        {
            foreach (string serie in series)
            {
                rows.Add(new ChartRow
                {
                    Category = category,
                    SubCategory = index % 2 == 0 ? "A" : "B",
                    Series = serie,
                    Value = values[index, 0],
                    Value2 = values[index, 1]
                });
                index++;
            }
        }
        return rows;
    }

    public static string BuildChartRdl(ChartSpec spec)
    {
        string pngBase64 = spec.UseImages ? CreatePngBase64() : null;
        return Build(spec, pngBase64);
    }

    private static string Build(ChartSpec spec, string pngBase64)
    {
        string embeddedImages = spec.UseImages
            ? $@"<EmbeddedImages><EmbeddedImage Name=""ChartBg""><MIMEType>image/png</MIMEType><ImageData>{pngBase64}</ImageData></EmbeddedImage><EmbeddedImage Name=""MarkerImg""><MIMEType>image/png</MIMEType><ImageData>{pngBase64}</ImageData></EmbeddedImage></EmbeddedImages>"
            : "";
        string chartBackground = spec.UseImages
            ? @"<BackgroundImage><Source>Embedded</Source><Value>ChartBg</Value><MIMEType>image/png</MIMEType><BackgroundRepeat>Repeat</BackgroundRepeat><Position>Center</Position></BackgroundImage>"
            : "";
        string markerBackground = spec.UseImages
            ? @"<Style><BackgroundImage><Source>Embedded</Source><Value>MarkerImg</Value><MIMEType>image/png</MIMEType></BackgroundImage><Border><Color>#3366AA</Color><Style>Solid</Style></Border></Style>"
            : @"<Style><FontFamily>DejaVu Sans</FontFamily><FontSize>9pt</FontSize><BackgroundGradientEndColor>White</BackgroundGradientEndColor><Border><Color>Transparent</Color><Style>Solid</Style></Border></Style>";
        string subtypeXml = spec.Subtype == null ? "" : $"<Subtype>{spec.Subtype}</Subtype>";
        string chartArea = spec.ThreeD
            ? "<ChartThreeDProperties><Enabled>true</Enabled><Rotation>30</Rotation><Inclination>30</Inclination></ChartThreeDProperties>"
            : "";
        string legends = spec.Sparkline
            ? "<ChartLegends />"
            : @"<ChartLegends><ChartLegend Name=""Default""><Style><FontFamily>DejaVu Sans</FontFamily><FontSize>9pt</FontSize></Style><Position>BottomCenter</Position></ChartLegend></ChartLegends>";
        string title = spec.LongLabels
            ? "Quarterly Revenue Performance by Geographic Region and Product Category for Fiscal Planning"
            : "Quarterly Revenue by Category";
        string titles = spec.Sparkline
            ? "<ChartTitles />"
            : $@"<ChartTitles><ChartTitle Name=""Default""><Caption>{title}</Caption><Style><FontFamily>DejaVu Sans</FontFamily><FontSize>11pt</FontSize><FontWeight>Bold</FontWeight><Color>#102040</Color></Style><Position>TopCenter</Position></ChartTitle></ChartTitles>";
        string categoryAxisTitle = spec.LongLabels
            ? "Geographic Region and Operating Segment Description"
            : "Category Axis Label";
        string valueAxisTitle = spec.LongLabels
            ? "Consolidated Revenue in Millions of United States Dollars"
            : "Value Axis Label";
        string axisTitles = spec.Sparkline
            ? ""
            : $@"<ChartAxisTitle><Caption>{categoryAxisTitle}</Caption><Style><FontFamily>DejaVu Sans</FontFamily><FontSize>9pt</FontSize></Style></ChartAxisTitle>";
        string valAxisTitles = spec.Sparkline
            ? ""
            : $@"<ChartAxisTitle><Caption>{valueAxisTitle}</Caption><Style><FontFamily>DejaVu Sans</FontFamily><FontSize>9pt</FontSize></Style></ChartAxisTitle>";
        string catAxisExtra = spec.Sparkline
            ? ""
            : @"<Style><FontFamily>DejaVu Sans</FontFamily><FontSize>9pt</FontSize><Color>#333333</Color></Style>" + axisTitles;
        string valAxisExtra = spec.Sparkline
            ? ""
            : @"<Style><FontFamily>DejaVu Sans</FontFamily><FontSize>9pt</FontSize><Color>#333333</Color></Style>" + valAxisTitles;
        string dataLabel = spec.Sparkline
            ? "<ChartDataLabel><Visible>false</Visible></ChartDataLabel>"
            : @"<ChartDataLabel><Style><FontFamily>DejaVu Sans</FontFamily><FontSize>8pt</FontSize><FontWeight>Bold</FontWeight><Color>#222222</Color><BackgroundColor>#FFFFEECC</BackgroundColor></Style><UseValueAsLabel>true</UseValueAsLabel><Visible>true</Visible><Position>Top</Position></ChartDataLabel>";
        string seriesTypeXml = spec.Sunburst
            ? "<Type>Shape</Type><Subtype>Sunburst</Subtype>"
            : spec.Type == "Pie"
                ? "<Type>Shape</Type>"
                : $"<Type>{spec.Type}</Type>{subtypeXml}";
        string groups = spec.Sunburst
            ? @"<ChartSeriesHierarchy><ChartMembers><ChartMember><Label>Sizes</Label></ChartMember></ChartMembers></ChartSeriesHierarchy>
               <ChartCategoryHierarchy><ChartMembers><ChartMember><Group Name=""CategoryGroup""><GroupExpressions><GroupExpression>=Fields!Category.Value</GroupExpression></GroupExpressions></Group><Label>=Fields!Category.Value</Label><ChartMembers><ChartMember><Group Name=""SubCategoryGroup""><GroupExpressions><GroupExpression>=Fields!SubCategory.Value</GroupExpression></GroupExpressions></Group><Label>=Fields!SubCategory.Value</Label></ChartMember></ChartMembers></ChartMember></ChartMembers></ChartCategoryHierarchy>"
            : @"<ChartSeriesHierarchy><ChartMembers><ChartMember><Group Name=""SeriesGroup""><GroupExpressions><GroupExpression>=Fields!Series.Value</GroupExpression></GroupExpressions></Group><SortExpressions><SortExpression><Value>=Fields!Series.Value</Value></SortExpression></SortExpressions><Label>=Fields!Series.Value</Label></ChartMember></ChartMembers></ChartSeriesHierarchy>
               <ChartCategoryHierarchy><ChartMembers><ChartMember><Group Name=""CategoryGroup""><GroupExpressions><GroupExpression>=Fields!Category.Value</GroupExpression></GroupExpressions></Group><SortExpressions><SortExpression><Value>=Fields!Category.Value</Value></SortExpression></SortExpressions><Label>=Fields!Category.Value</Label></ChartMember></ChartMembers></ChartCategoryHierarchy>";
        string pointValues = spec.Sunburst
            ? "<ChartDataPointValues><Y>=Sum(Fields!Value.Value)</Y></ChartDataPointValues>"
            : spec.Type == "Range"
                ? "<ChartDataPointValues><High>=Sum(Fields!Value.Value)</High><Low>=Sum(Fields!Value2.Value)</Low></ChartDataPointValues>"
                : spec.Type == "Scatter"
                    ? "<ChartDataPointValues><X>=Sum(Fields!Value.Value)</X><Y>=Sum(Fields!Value2.Value)</Y></ChartDataPointValues>"
                    : "<ChartDataPointValues><Y>=Sum(Fields!Value.Value)</Y></ChartDataPointValues>";
        string dataPointXml = spec.Sunburst
            ? $"<ChartDataPoint>{pointValues}</ChartDataPoint>"
            : $@"<ChartDataPoint>{pointValues}{dataLabel}<Style><FontFamily>DejaVu Sans</FontFamily><FontSize>9pt</FontSize>{chartBackground}</Style><ChartMarker><Size>7pt</Size>{markerBackground}</ChartMarker></ChartDataPoint>";
        string customProps = spec.Type is "Line" or "Scatter" or "Range"
            ? @"<CustomProperties><CustomProperty><Name>LabelStyle</Name><Value>Auto</Value></CustomProperty></CustomProperties>"
            : "";
        string width = spec.Sparkline ? "3in" : "6in";
        string height = spec.Sparkline ? "0.9in" : "4in";
        var sb = new StringBuilder();
        sb.Append($@"<?xml version=""1.0"" encoding=""utf-8""?>
<Report xmlns=""http://schemas.microsoft.com/sqlserver/reporting/2016/01/reportdefinition"" xmlns:rd=""http://schemas.microsoft.com/SQLServer/reporting/reportdesigner"">
  {embeddedImages}
  <DataSources><DataSource Name=""LocalSource""><ConnectionProperties><DataProvider>System.Data.DataSet</DataProvider><ConnectString>/* Local Connection */</ConnectString></ConnectionProperties></DataSource></DataSources>
  <DataSets><DataSet Name=""Data""><Query><DataSourceName>LocalSource</DataSourceName><CommandText>/* Local Query */</CommandText></Query><Fields>
    <Field Name=""Category""><DataField>Category</DataField><rd:TypeName>System.String</rd:TypeName></Field>
    <Field Name=""SubCategory""><DataField>SubCategory</DataField><rd:TypeName>System.String</rd:TypeName></Field>
    <Field Name=""Series""><DataField>Series</DataField><rd:TypeName>System.String</rd:TypeName></Field>
    <Field Name=""Value""><DataField>Value</DataField><rd:TypeName>System.Double</rd:TypeName></Field>
    <Field Name=""Value2""><DataField>Value2</DataField><rd:TypeName>System.Double</rd:TypeName></Field>
  </Fields></DataSet></DataSets>
  <ReportSections><ReportSection><Body><ReportItems>
    <Chart Name=""Chart1""><DataSetName>Data</DataSetName>
      {groups}
      <ChartData><ChartSeriesCollection><ChartSeries Name=""Values""><ChartDataPoints>{dataPointXml}</ChartDataPoints>{seriesTypeXml}<Style><FontFamily>DejaVu Sans</FontFamily><FontSize>9pt</FontSize><Color>#3366AA</Color></Style>{customProps}<ValueAxisName>Primary</ValueAxisName><CategoryAxisName>Primary</CategoryAxisName></ChartSeries></ChartSeriesCollection></ChartData>
      <ChartAreas><ChartArea Name=""Default""><ChartCategoryAxes><ChartAxis Name=""Primary"">{catAxisExtra}</ChartAxis></ChartCategoryAxes><ChartValueAxes><ChartAxis Name=""Primary"">{valAxisExtra}</ChartAxis></ChartValueAxes>{chartArea}</ChartArea></ChartAreas>
      {legends}{titles}
      <Top>0in</Top><Left>0in</Left><Height>{height}</Height><Width>{width}</Width>
    </Chart>
  </ReportItems><Height>{height}</Height></Body><Width>{width}</Width><Page><PageHeight>4.5in</PageHeight><PageWidth>6.5in</PageWidth></Page></ReportSection></ReportSections>
</Report>");
        return sb.ToString();
    }

    public static string BuildTabularRdl()
    {
        return @"<?xml version=""1.0"" encoding=""utf-8""?>
<Report xmlns=""http://schemas.microsoft.com/sqlserver/reporting/2016/01/reportdefinition"" xmlns:rd=""http://schemas.microsoft.com/SQLServer/reporting/reportdesigner"">
  <DataSources><DataSource Name=""LocalSource""><ConnectionProperties><DataProvider>System.Data.DataSet</DataProvider><ConnectString>/* Local Connection */</ConnectString></ConnectionProperties></DataSource></DataSources>
  <DataSets><DataSet Name=""Data""><Query><DataSourceName>LocalSource</DataSourceName><CommandText>/* Local Query */</CommandText></Query><Fields>
    <Field Name=""Category""><DataField>Category</DataField><rd:TypeName>System.String</rd:TypeName></Field>
    <Field Name=""Value""><DataField>Value</DataField><rd:TypeName>System.Double</rd:TypeName></Field>
  </Fields></DataSet></DataSets>
  <ReportSections><ReportSection><Body><ReportItems>
    <Tablix Name=""Table1""><DataSetName>Data</DataSetName>
      <TablixBody>
        <TablixColumns><TablixColumn><Width>1.5in</Width></TablixColumn><TablixColumn><Width>1.5in</Width></TablixColumn></TablixColumns>
        <TablixRows>
          <TablixRow><Height>0.25in</Height><TablixCells>
            <TablixCell><CellContents><Textbox Name=""HeaderCategory""><CanGrow>true</CanGrow><Paragraphs><Paragraph><TextRuns><TextRun><Value>Category</Value></TextRun></TextRuns></Paragraph></Paragraphs><Style /></Textbox></CellContents></TablixCell>
            <TablixCell><CellContents><Textbox Name=""HeaderValue""><CanGrow>true</CanGrow><Paragraphs><Paragraph><TextRuns><TextRun><Value>Value</Value></TextRun></TextRuns></Paragraph></Paragraphs><Style /></Textbox></CellContents></TablixCell>
          </TablixCells></TablixRow>
          <TablixRow><Height>0.25in</Height><TablixCells>
            <TablixCell><CellContents><Textbox Name=""CellCategory""><CanGrow>true</CanGrow><Paragraphs><Paragraph><TextRuns><TextRun><Value>=Fields!Category.Value</Value></TextRun></TextRuns></Paragraph></Paragraphs><Style /></Textbox></CellContents></TablixCell>
            <TablixCell><CellContents><Textbox Name=""CellValue""><CanGrow>true</CanGrow><Paragraphs><Paragraph><TextRuns><TextRun><Value>=Fields!Value.Value</Value></TextRun></TextRuns></Paragraph></Paragraphs><Style /></Textbox></CellContents></TablixCell>
          </TablixCells></TablixRow>
        </TablixRows>
      </TablixBody>
      <TablixColumnHierarchy><TablixMembers><TablixMember /><TablixMember /></TablixMembers></TablixColumnHierarchy>
      <TablixRowHierarchy><TablixMembers><TablixMember /><TablixMember><Group Name=""Details""><GroupExpressions><GroupExpression>=Fields!Category.Value</GroupExpression></GroupExpressions></Group></TablixMember></TablixMembers></TablixRowHierarchy>
      <Top>0in</Top><Left>0in</Left><Height>1in</Height><Width>3in</Width>
    </Tablix>
  </ReportItems><Height>1in</Height></Body><Width>3in</Width><Page><PageHeight>2in</PageHeight><PageWidth>4in</PageWidth></Page></ReportSection></ReportSections>
</Report>";
    }

    public static string BuildMultiPageTablixRdl()
    {
        return @"<?xml version=""1.0"" encoding=""utf-8""?>
<Report xmlns=""http://schemas.microsoft.com/sqlserver/reporting/2016/01/reportdefinition"" xmlns:rd=""http://schemas.microsoft.com/SQLServer/reporting/reportdesigner"">
  <DataSources><DataSource Name=""LocalSource""><ConnectionProperties><DataProvider>System.Data.DataSet</DataProvider><ConnectString>/* Local Connection */</ConnectString></ConnectionProperties></DataSource></DataSources>
  <DataSets><DataSet Name=""Data""><Query><DataSourceName>LocalSource</DataSourceName><CommandText>/* Local Query */</CommandText></Query><Fields>
    <Field Name=""Category""><DataField>Category</DataField><rd:TypeName>System.String</rd:TypeName></Field>
    <Field Name=""Value""><DataField>Value</DataField><rd:TypeName>System.Double</rd:TypeName></Field>
  </Fields></DataSet></DataSets>
  <ReportSections><ReportSection><Body><ReportItems>
    <Tablix Name=""PagedTable""><DataSetName>Data</DataSetName>
      <TablixBody>
        <TablixColumns><TablixColumn><Width>1.5in</Width></TablixColumn><TablixColumn><Width>1.5in</Width></TablixColumn></TablixColumns>
        <TablixRows>
          <TablixRow><Height>0.25in</Height><TablixCells>
            <TablixCell><CellContents><Textbox Name=""HeaderCategory""><CanGrow>true</CanGrow><Paragraphs><Paragraph><TextRuns><TextRun><Value>Category</Value><Style><FontFamily>DejaVu Sans</FontFamily><FontSize>10pt</FontSize></Style></TextRun></TextRuns></Paragraph></Paragraphs><Style /></Textbox></CellContents></TablixCell>
            <TablixCell><CellContents><Textbox Name=""HeaderValue""><CanGrow>true</CanGrow><Paragraphs><Paragraph><TextRuns><TextRun><Value>Value</Value><Style><FontFamily>DejaVu Sans</FontFamily><FontSize>10pt</FontSize></Style></TextRun></TextRuns></Paragraph></Paragraphs><Style /></Textbox></CellContents></TablixCell>
          </TablixCells></TablixRow>
          <TablixRow><Height>0.25in</Height><TablixCells>
            <TablixCell><CellContents><Textbox Name=""CellCategory""><CanGrow>true</CanGrow><Paragraphs><Paragraph><TextRuns><TextRun><Value>=Fields!Category.Value</Value><Style><FontFamily>DejaVu Sans</FontFamily><FontSize>10pt</FontSize></Style></TextRun></TextRuns></Paragraph></Paragraphs><Style /></Textbox></CellContents></TablixCell>
            <TablixCell><CellContents><Textbox Name=""CellValue""><CanGrow>true</CanGrow><Paragraphs><Paragraph><TextRuns><TextRun><Value>=Fields!Value.Value</Value><Style><FontFamily>DejaVu Sans</FontFamily><FontSize>10pt</FontSize></Style></TextRun></TextRuns></Paragraph></Paragraphs><Style /></Textbox></CellContents></TablixCell>
          </TablixCells></TablixRow>
        </TablixRows>
      </TablixBody>
      <TablixColumnHierarchy><TablixMembers><TablixMember /><TablixMember /></TablixMembers></TablixColumnHierarchy>
      <TablixRowHierarchy><TablixMembers><TablixMember /><TablixMember><Group Name=""Details""><GroupExpressions><GroupExpression>=Fields!Value.Value</GroupExpression></GroupExpressions></Group></TablixMember></TablixMembers></TablixRowHierarchy>
      <Top>0in</Top><Left>0in</Left><Height>1in</Height><Width>3in</Width>
    </Tablix>
  </ReportItems><Height>1in</Height></Body><Width>3in</Width><Page><PageHeight>0.75in</PageHeight><PageWidth>4in</PageWidth></Page></ReportSection></ReportSections>
</Report>";
    }

    public static string BuildGaugeRdl()
    {
        return @"<?xml version=""1.0"" encoding=""utf-8""?>
<Report xmlns=""http://schemas.microsoft.com/sqlserver/reporting/2016/01/reportdefinition"" xmlns:rd=""http://schemas.microsoft.com/SQLServer/reporting/reportdesigner"">
  <DataSources><DataSource Name=""LocalSource""><ConnectionProperties><DataProvider>System.Data.DataSet</DataProvider><ConnectString>/* Local Connection */</ConnectString></ConnectionProperties></DataSource></DataSources>
  <DataSets><DataSet Name=""Data""><Query><DataSourceName>LocalSource</DataSourceName><CommandText>/* Local Query */</CommandText></Query><Fields><Field Name=""Value""><DataField>Value</DataField><rd:TypeName>System.Double</rd:TypeName></Field></Fields></DataSet></DataSets>
  <ReportSections><ReportSection><Body><ReportItems><GaugePanel Name=""SimpleGauge""><DataSetName>Data</DataSetName><RadialGauges><RadialGauge Name=""RadialGauge1""><GaugeScales><RadialScale Name=""DefaultScale""><MinimumValue><Value>0</Value></MinimumValue><MaximumValue><Value>100</Value></MaximumValue><GaugePointers><RadialPointer Name=""Needle""><GaugeInputValue><Value>=Sum(Fields!Value.Value)</Value></GaugeInputValue><Type>Needle</Type></RadialPointer></GaugePointers></RadialScale></GaugeScales></RadialGauge></RadialGauges><Top>0in</Top><Left>0in</Left><Height>3in</Height><Width>3in</Width></GaugePanel></ReportItems><Height>3in</Height></Body><Width>3in</Width><Page><PageHeight>3.5in</PageHeight><PageWidth>3.5in</PageWidth></Page></ReportSection></ReportSections>
</Report>";
    }
}
