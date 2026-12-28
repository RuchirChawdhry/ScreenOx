[Cookbook](https://github.com/RuchirChawdhry/ScreenOx/wiki/Home) / Windows

# Capture a window while you keep working

## Pick exactly one window

Open the app and leave it restored. Copy its hexadecimal handle from the list, including the `0x` prefix.

```powershell
screenox list windows
$target = Read-Host 'Window handle'
if ($target -notmatch '^0x[0-9a-f]+$') { throw 'Expected a hexadecimal handle' }
$out = Join-Path $PWD "window-$([guid]::NewGuid())"
screenox capture window $target --out $out
if ($LASTEXITCODE -ne 0) { throw 'Check the handle and restore the window' }
Invoke-Item (Join-Path $out 'window.png')
```

Cover the app with another window and repeat. You should still see the target. Minimized, protected or unrendered windows can fail. If you reopen the app, look up its new handle.

## Compare compact and wide layouts

Keep `$target` from above. Set the first size before you run this block.

```powershell
$pair = Join-Path $PWD "compare-$([guid]::NewGuid())"
foreach ($size in 'compact','wide') {
    if ($size -eq 'wide') { Read-Host 'Widen the same window, then press Enter' }
    screenox capture window $target --out (Join-Path $pair $size)
    if ($LASTEXITCODE -ne 0) { throw "Capture failed at $size" }
}
Invoke-Item $pair
```

Compare the two `window.png` files. Check the end of long labels, the rightmost toolbar button and the gap between the last row and the status bar. Keep the monitor and scale unchanged so you can isolate the resize.

## Make a small bug-report attachment

```powershell
screenox capture window $target --format jpeg
```

Use the printed output path. For small text or one-pixel borders, stick with the default PNG. If the bug involves an overlapping popup, [capture the monitor](https://github.com/RuchirChawdhry/ScreenOx/wiki/Displays) to include what you actually saw.

[Next: isolate a control](https://github.com/RuchirChawdhry/ScreenOx/wiki/Controls)
