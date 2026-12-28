[Cookbook](https://github.com/RuchirChawdhry/ScreenOx/wiki/Home) / Displays

# Capture what’s on the screen

## Record a popup on one monitor

Use desktop capture when the overlap itself matters. Close private windows and silence notifications first. Monitor indices start at zero.

```powershell
screenox list screens
$index = Read-Host 'Monitor index'
if ($index -notmatch '^[0-9]+$') { throw 'Enter a monitor number' }
Write-Host 'Open the popup now. Capturing in five seconds.'
Start-Sleep -Seconds 5
screenox capture desktop --monitor $index
```

For index 0, look for `monitor-0.png` in the output folder. If a popup straddles two displays, repeat with `screenox capture desktop --monitor all`. That writes one combined `desktop.png`. It includes visible pixels from every display.

## Inventory the taskbar

```powershell
$out = Join-Path $PWD "taskbar-$([guid]::NewGuid())"
screenox capture taskbar --parts --out $out
if ($LASTEXITCODE -ne 0) { throw 'Check that the taskbar is rendered' }
Get-ChildItem $out
Get-ChildItem (Join-Path $out 'parts') -Filter *.png -ErrorAction SilentlyContinue |
    Select-Object -First 10 Name
```

Expect a taskbar image, a control tree, a manifest and crops for accessible parts. If several taskbars are found, look for numbered images and trees such as `taskbar-0.png` and `tree-0.txt`. A taskbar index need not match a monitor index.

For just the strip, run `screenox capture taskbar`. To include an open flyout that belongs to a separate window, use the timed monitor recipe above.
