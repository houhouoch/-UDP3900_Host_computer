$ErrorActionPreference = 'Stop'

$openDesign = Join-Path $env:LOCALAPPDATA 'Programs\Open Design\Open Design.exe'
if (-not (Test-Path -LiteralPath $openDesign)) {
    throw 'Open Design is not installed. Download the Windows x64 release from https://github.com/nexu-io/open-design/releases.'
}

$previousDisablePlugins = $env:OD_CODEX_DISABLE_PLUGINS
try {
    # Keep Open Design's Codex connection test below its 45-second timeout.
    # This is an Open Design-supported switch and only affects Codex processes
    # launched by Open Design.
    $env:OD_CODEX_DISABLE_PLUGINS = '1'
    Start-Process -FilePath $openDesign
}
finally {
    if ($null -eq $previousDisablePlugins) {
        Remove-Item Env:OD_CODEX_DISABLE_PLUGINS -ErrorAction SilentlyContinue
    }
    else {
        $env:OD_CODEX_DISABLE_PLUGINS = $previousDisablePlugins
    }
}

Write-Output "Opened Open Design: $openDesign"
