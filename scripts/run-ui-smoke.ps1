$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$dotnet = Join-Path $projectRoot '.dotnet\dotnet.exe'
$project = Join-Path $projectRoot 'src\PVNext.App\PVNext.App.csproj'
$process = Start-Process `
    -FilePath $dotnet `
    -ArgumentList @('run', '--no-build', '--project', $project) `
    -WorkingDirectory $projectRoot `
    -PassThru

try {
    Start-Sleep -Seconds 6
    $process.Refresh()
    if ($process.HasExited) {
        throw "PVNext exited during UI smoke test with code $($process.ExitCode)."
    }

    Write-Output "PVNext UI smoke test passed. Process $($process.Id) remained healthy for 6 seconds."
}
finally {
    $process.Refresh()
    if (-not $process.HasExited) {
        Stop-Process -Id $process.Id
        $process.WaitForExit()
    }
}
