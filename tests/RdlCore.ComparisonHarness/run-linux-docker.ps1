param(
    [string]$Root = (Join-Path $PSScriptRoot "..\..\artifacts\2.2.0-comparison")
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$hostRoot = [System.IO.Path]::GetFullPath($Root)
New-Item -ItemType Directory -Force -Path $hostRoot | Out-Null
$mountRoot = $hostRoot.Replace("\", "/")
if ($mountRoot -match "^([A-Za-z]):/(.*)$") {
    $mountRoot = "/" + $Matches[1].ToLowerInvariant() + "/" + $Matches[2]
}

docker build -f (Join-Path $PSScriptRoot "Dockerfile") -t rdlcore-comparison-harness $repoRoot
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

docker run --rm --entrypoint sh rdlcore-comparison-harness -c "ldconfig -p | grep -i gdiplus && exit 7 || true; ldconfig -p | grep -iq gdiplus && exit 7; echo 'confirmed: no libgdiplus in image'"
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

docker run --rm -v "${mountRoot}:/out" rdlcore-comparison-harness
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
