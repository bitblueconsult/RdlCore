param(
    [string]$Root = (Join-Path $PSScriptRoot "..\..\artifacts\2.2.0-comparison")
)

$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "RdlCore.ComparisonHarness.csproj"
dotnet run --project $project -c Debug -- compare --root $Root
exit $LASTEXITCODE
