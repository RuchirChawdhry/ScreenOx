[CmdletBinding()]
param([switch] $OpenPane)

$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot "..\.artifacts\gallery-$([guid]::NewGuid().ToString('N'))"
$options = @('demo', 'calc', '--out', $root)
if ($OpenPane) { $options += '--open-pane' }
& screenox @options
if ($LASTEXITCODE -ne 0) { throw 'ScreenOx could not capture Calculator.' }

$manifest = Get-Content (Join-Path $root 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$cards = foreach ($item in $manifest.Images) {
    if ($item.Kind -eq 'element') { continue }
    $src = (($item.File -split '/') | ForEach-Object { [uri]::EscapeDataString($_) }) -join '/'
    $label = [Net.WebUtility]::HtmlEncode("$($item.Kind) / $($item.Label)")
    "<figure><img src='$src' alt='$label'><figcaption>$label</figcaption></figure>"
}
$page = @"
<!doctype html><html lang="en"><meta charset="utf-8"><title>ScreenOx / Calculator</title>
<style>
body{background:#040821;color:#e6f4ff;font:16px Segoe UI,sans-serif;margin:5%}
main{display:grid;gap:16px;grid-template-columns:repeat(auto-fit,minmax(180px,1fr))}
figure{margin:0;padding:16px;background:#102044;border-radius:12px;text-align:center}
figure:first-child{grid-column:1/-1}img{max-width:100%}figcaption{color:#61ebff;margin-top:12px;overflow-wrap:anywhere}
</style><h1>ScreenOx / Calculator</h1><main>$($cards -join [Environment]::NewLine)</main></html>
"@
$path = Join-Path $root 'index.html'
Set-Content -Path $path -Value $page -Encoding UTF8
Write-Output $path
