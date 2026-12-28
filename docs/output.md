# Output and manifests

Output directory precedence (shared by CLI and MCP):

1. `--out <dir>` / `out_dir` - the exact folder; relative paths resolve against the
   current directory via `Path.GetFullPath` and results use that absolute destination.
2. `SCREENOX_OUTPUT_DIR` environment variable - base folder (must be absolute);
   ScreenOx creates a unique `<prefix>[-<app>]-<timestamp>-<guid>` subfolder inside it.
3. `%LOCALAPPDATA%\ScreenOx\config.json` - an `output_directory` property (must be
   absolute) with the same base-folder behavior, e.g. `{ "output_directory": "C:\\Captures" }`.
4. Default: `%LOCALAPPDATA%\ScreenOx\Captures`.

Non-explicit captures never write to the current directory, and each such capture gets a
unique folder (timestamp + GUID), so simultaneous or same-millisecond captures cannot
collide. Non-absolute env/config base folders and invalid config fail with actionable
errors.
`task demo` and `task smoke` set `SCREENOX_OUTPUT_DIR` to the repo `.artifacts` folder
to keep development captures in the repo. `tree` writes files only when `--out` is
explicitly given.

Use a fresh directory for each explicit `--out`. Reusing one can leave old files alongside new results.

## Read the manifest

This abbreviated example illustrates the field names. Coordinates and IDs are examples.

```json
{
  "TargetKind": "window-elements",
  "Mode": "wgc",
  "Format": "png",
  "Images": [
    {
      "File": "elements/e12_Button_Five.png",
      "Kind": "element",
      "Label": "Five",
      "ElementId": "e12",
      "Rect": { "X": 440, "Y": 310, "Width": 72, "Height": 48 }
    }
  ],
  "Skipped": []
}
```

Resolve `File` relative to the manifest. `Rect` uses screen coordinates. `ControlType`, `Name` and `AutomationId` describe the accessible control when available. An optional `Note` can flag corrected bounds. `Skipped` records an element ID, name, control type and reason.

[Query a real capture in PowerShell](examples.md#find-every-button-crop)
