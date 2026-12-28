param(
    [string]$Root = (Join-Path $PSScriptRoot "..\..\artifacts\2.1.0-comparison")
)

& (Join-Path $PSScriptRoot "run-windows.ps1") -Root $Root
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& (Join-Path $PSScriptRoot "run-linux-docker.ps1") -Root $Root
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& (Join-Path $PSScriptRoot "run-compare.ps1") -Root $Root
exit $LASTEXITCODE
