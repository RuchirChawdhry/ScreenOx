# PowerShell recipes

## Check the text on a button

Open the application, find its window handle and inspect its tree. Replace the sample handle and element ID before running the last two commands.

```powershell
screenox list windows --all
screenox tree 0x1A2B
screenox capture element 0x1A2B e12 --out .\review
```

If you know the accessible name, try `screenox capture element Calculator "Square root"`. Names depend on the language of the app.

## Compare two layouts

```powershell
screenox capture window Calculator --out .\before
# Resize Calculator or change its theme, then run the next line.
screenox capture window Calculator --out .\after
```

Open the two `window.png` files side by side. Use the same handle for both commands if several windows match.

## Find every button crop

```powershell
screenox demo calc --out .\inventory
if ($LASTEXITCODE -ne 0) { throw 'Calculator capture failed' }
$report = Get-Content .\inventory\manifest.json -Raw | ConvertFrom-Json
$report.Images | Where-Object Kind -eq 'button' | Select-Object ElementId, Label, File
$report.Skipped | Format-Table ElementId, Name, Reason
```

## Check the output on a second display

Run `screenox list screens` first. If monitor 1 exists, use `screenox capture desktop --monitor 1 --format jpeg`. Close anything private on that display first.

[All options](cli-reference.md)
