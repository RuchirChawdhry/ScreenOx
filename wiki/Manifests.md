[Cookbook](https://github.com/RuchirChawdhry/ScreenOx/wiki/Home) / Manifests

# Turn screenshots into an inventory

## Load a fresh capture

```powershell
$out = Join-Path $PWD "inventory-$([guid]::NewGuid())"
screenox demo calc --out $out
if ($LASTEXITCODE -ne 0) { throw 'No Calculator inventory available' }
$report = Get-Content (Join-Path $out 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$report.Images | Group-Object Kind | Sort-Object Count -Descending | Format-Table Count, Name
```

Use the same PowerShell session for the next examples. Calculator groups some images twice, once as general elements and again as buttons. Count only one group when measuring controls.

## Export the buttons to a spreadsheet

```powershell
$csv = Join-Path $out 'buttons.csv'
$report.Images | Where-Object Kind -eq 'button' |
    Select-Object ElementId, Label, AutomationId, File,
        @{Name='Width'; Expression={$_.Rect.Width}},
        @{Name='Height'; Expression={$_.Rect.Height}} |
    Export-Csv -LiteralPath $csv -NoTypeInformation -Encoding UTF8
Import-Csv $csv | Select-Object -First 5
```

Each row links a label to an image path relative to the capture folder. Import the CSV as text if the app contains labels that a spreadsheet might interpret as formulas.

## Check for missing files and skipped controls

```powershell
$missing = @($report.Images | Where-Object {
    -not (Test-Path -LiteralPath (Join-Path $out $_.File) -PathType Leaf)
})
"Missing files: $($missing.Count)"
$missing | Select-Object File, Label
$report.Skipped | Group-Object Reason | Format-Table Count, Name
$report.Skipped | Select-Object -First 10 ElementId, Name, Reason
```

A missing file is one the manifest references but you can’t find on disk. A skipped control never produced a crop. Scroll offscreen controls into view and capture again. For a suspicious crop, inspect entries with `Note` and compare their rectangles against the window’s screen coordinates.

[Manifest fields and output precedence](https://github.com/RuchirChawdhry/ScreenOx/blob/main/docs/output.md)
