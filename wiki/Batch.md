[Cookbook](https://github.com/RuchirChawdhry/ScreenOx/wiki/Home) / Batch capture

# Capture several windows without losing track of failures

## Grab all matches

```powershell
screenox list windows
screenox capture window Notepad
```

This captures every matching window, including other apps whose title contains “Notepad”. Multiple matches get separate subfolders. Review the terminal summary. The command can exit successfully if only one window succeeded.

## Require a result for every handle

Use this for a QA checklist. Paste a comma-separated list of handles from `screenox list windows`. The script tries each one, saves a CSV and raises an error at the end if any capture failed.

```powershell
screenox list windows
$inputText = Read-Host 'Handles separated by commas'
$handles = @($inputText.Split(',') | ForEach-Object { $_.Trim() } | Sort-Object -Unique)
if (@($handles -notmatch '^0x[0-9a-f]+$').Count -gt 0) { throw 'Check each handle' }
$root = New-Item -ItemType Directory -Path (Join-Path $PWD "batch-$([guid]::NewGuid())")
$results = foreach ($handle in $handles) {
    $dir = Join-Path $root.FullName $handle
    screenox capture window $handle --out $dir | Out-Host
    $code = $LASTEXITCODE
    $image = Join-Path $dir 'window.png'
    [pscustomobject]@{
        Handle = $handle
        ExitCode = $code
        Saved = ($code -eq 0 -and (Test-Path -LiteralPath $image -PathType Leaf))
        Image = $image
    }
}
$results | Export-Csv (Join-Path $root.FullName 'results.csv') -NoTypeInformation -Encoding UTF8
$results | Format-Table -AutoSize
if ($results | Where-Object { -not $_.Saved }) { throw 'Review results.csv for failed captures' }
```

Restore minimized windows before retrying. If a window closed and reopened, find its new handle. Each command captures a different moment. For a single instant across displays, use [desktop capture](https://github.com/RuchirChawdhry/ScreenOx/wiki/Displays).
