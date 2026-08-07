$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$dotnet = Join-Path $projectRoot '.dotnet\dotnet.exe'
$artifactRoot = Join-Path $projectRoot 'artifacts'
$output = Join-Path $projectRoot 'artifacts\publish\win-x64'

$resolvedArtifactRoot = [System.IO.Path]::GetFullPath($artifactRoot) + [System.IO.Path]::DirectorySeparatorChar
$resolvedOutput = [System.IO.Path]::GetFullPath($output)
if (-not $resolvedOutput.StartsWith($resolvedArtifactRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to clean publish output outside the project artifacts directory: $resolvedOutput"
}

if (Test-Path -LiteralPath $resolvedOutput) {
    Remove-Item -LiteralPath $resolvedOutput -Recurse -Force
}

& $dotnet publish (Join-Path $projectRoot 'src\PVNext.App\PVNext.App.csproj') `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    --output $output `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None `
    -p:DebugSymbols=false

if ($LASTEXITCODE -ne 0) {
    throw "PVNext publish failed with exit code $LASTEXITCODE."
}

Get-ChildItem -LiteralPath $resolvedOutput -Filter '*.pdb' -File |
    Remove-Item -Force

Write-Output "Published PVNext to $output"
