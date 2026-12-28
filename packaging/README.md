# ScreenOx

Capture an entire Windows app or save each accessible control as its own image. You can leave your editor in front while ScreenOx captures the window behind it.

## Try it with Calculator

Install the [.NET 10 SDK and Windows Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows x64. The window capture API requires Windows 10 version 1903 or later, including Windows 11.

```powershell
dotnet tool install --global ScreenOx
screenox demo calc --out .\calculator
explorer.exe .\calculator
```

Calculator opens if needed. Compare `window.png` with the individual images in `buttons/`. The `tree.txt` file lists accessible controls and `manifest.json` maps the images to their screen coordinates.

## Capture your own app

```powershell
screenox list windows
screenox capture window Calculator
screenox tree Calculator
screenox capture elements Calculator
```

Replace `Calculator` with a title, process ID or window handle. A title can match **several windows**. Use a handle for one specific window. Restore minimized windows first.

Captures go under `%LOCALAPPDATA%\ScreenOx\Captures` unless you set `--out` or change the [output settings](https://github.com/RuchirChawdhry/ScreenOx/blob/main/docs/output.md). PNG is the default. Add `--format jpeg` for JPEG.

## Connect an agent

Configure a local stdio server with command `screenox` and arguments `["mcp"]`. Start with `list_windows` and `get_tree` to identify the target. Check for sensitive content before sharing images or app text with a client.

[Client setup and tools](https://github.com/RuchirChawdhry/ScreenOx/blob/main/docs/mcp.md) · [CLI reference](https://github.com/RuchirChawdhry/ScreenOx/blob/main/docs/cli-reference.md) · [Troubleshooting](https://github.com/RuchirChawdhry/ScreenOx/blob/main/docs/troubleshooting.md) · [Source and MIT license](https://github.com/RuchirChawdhry/ScreenOx)
