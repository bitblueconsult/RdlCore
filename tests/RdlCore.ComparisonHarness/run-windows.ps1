param(
    [string]$Root = (Join-Path $PSScriptRoot "..\..\artifacts\2.1.0-comparison")
)

$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "RdlCore.ComparisonHarness.csproj"
dotnet run --project $project -c Debug -- render --root $Root
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
