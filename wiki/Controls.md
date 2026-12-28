[Cookbook](https://github.com/RuchirChawdhry/ScreenOx/wiki/Home) / Controls

# From a window to a single button

## Find the control

Open your app to the view you want to document. Copy its handle from the list.

```powershell
screenox list windows
$target = Read-Host 'Window handle, including 0x'
if ($target -notmatch '^0x[0-9a-f]+$') { throw 'Use a hexadecimal handle' }
screenox tree $target --max-depth 3
```

The short tree helps you find the right pane. For a specific control, run a full walk, then enter an ID such as `e12` from that output.

```powershell
screenox tree $target
$id = Read-Host 'Element ID'
screenox capture element $target $id
```

Look for the saved path in the terminal. IDs can shift when menus open or lists change. Refresh the tree after changing the view. A unique accessible name also works, for example `screenox capture element Calculator "Square root"` on an English installation.

## Collect every button from one frame

Keep `$target` from above. This saves the whole window and all usable control crops, then copies just the buttons to a separate folder.

```powershell
$out = Join-Path $PWD "controls-$([guid]::NewGuid())"
screenox capture elements $target --out $out
if ($LASTEXITCODE -ne 0) { throw 'Element capture failed' }
$report = Get-Content (Join-Path $out 'manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$buttons = New-Item -ItemType Directory -Path (Join-Path $out 'buttons')
foreach ($image in $report.Images) {
    if ($image.ControlType -eq 'Button') {
        Copy-Item -LiteralPath (Join-Path $out $image.File) -Destination $buttons.FullName
    }
}
Invoke-Item $buttons.FullName
```

For a toolbar, open `tree.txt` and match the child IDs under the toolbar to the filenames. The button filter includes buttons elsewhere in the window too.

## The button is visible but missing

Check `tree.txt` first. If the app exposes only a parent canvas, capture that parent. If the control appears in the tree, [inspect the skipped entries](https://github.com/RuchirChawdhry/ScreenOx/wiki/Manifests). A control can have a name but no usable rectangle.
