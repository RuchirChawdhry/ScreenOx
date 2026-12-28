<div align="center">
  <img src="assets/screenox.webp" width="144" height="144" alt="">
  <h1>ScreenOx</h1>
  <p><strong>Capture a Windows app, right down to a single button.</strong></p>

[![NuGet](https://img.shields.io/nuget/v/ScreenOx?logo=nuget&color=0879c9)](https://www.nuget.org/packages/ScreenOx)
[![Downloads](https://img.shields.io/nuget/dt/ScreenOx?color=0879c9)](https://www.nuget.org/packages/ScreenOx)
[![Release workflow](https://github.com/RuchirChawdhry/ScreenOx/actions/workflows/nuget-release.yml/badge.svg)](https://github.com/RuchirChawdhry/ScreenOx/actions/workflows/nuget-release.yml)
[![.NET 10](https://img.shields.io/badge/.NET-10-512bd4)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![MCP](https://img.shields.io/badge/MCP-stdio-087f83)](docs/mcp.md)
[![MIT](https://img.shields.io/badge/license-MIT-238636)](LICENSE)

[Documentation](https://ruchirchawdhry.github.io/ScreenOx/) · [Install](#install) · [Quick start](#quick-start) · [MCP](#use-with-an-ai-agent) · [Recipe wiki](https://github.com/RuchirChawdhry/ScreenOx/wiki) · [Source](wiki/Home.md) · [CLI reference](docs/cli-reference.md) · [Troubleshooting](docs/troubleshooting.md)
</div>

You’re writing a guide and need a picture of one button. You could bring the app to the front, take a screenshot and crop it by hand. Then do it again for the next twenty buttons.

ScreenOx is a Windows screenshot CLI and MCP server that can save those buttons in one pass. It captures the window, asks Windows UI Automation where each control sits, and saves each usable crop alongside the original image. You can keep working in the window in front.

![Illustration showing Calculator behind Notes, its unobstructed capture, and individual button images with a UI tree and manifest](assets/capture.svg)

*Illustration of a single capture. Try it with Windows Calculator below.*

## Install

On Windows x64, install the [.NET 10 SDK and Windows Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0). For window, control and taskbar captures you’ll need Windows 11 or Windows 10 with [the window capture API introduced in 1903](https://learn.microsoft.com/windows/win32/api/windows.graphics.capture.interop/nf-windows-graphics-capture-interop-igraphicscaptureiteminterop-createforwindow). That’s the API minimum. See [.NET’s supported Windows versions](https://learn.microsoft.com/dotnet/core/install/windows) for runtime support.

```powershell
dotnet tool install --global ScreenOx
screenox --help
```

<details>
<summary>Update or uninstall</summary>

```powershell
dotnet tool update --global ScreenOx
dotnet tool uninstall --global ScreenOx
```

</details>

## Quick start

Run this in PowerShell from a folder where you’d like to keep the results.

```powershell
screenox demo calc --out .\calculator
explorer.exe .\calculator
```

ScreenOx opens Calculator if needed. Start with `window.png`, then look in `buttons/`. Pick a button and find its filename in `manifest.json` to see the exact rectangle it came from.

Want the navigation items too? Run `screenox demo calc --open-pane --out .\with-sidebar`. This can activate Calculator while it opens the pane and tries to restore it afterwards.

[Generate a browsable gallery from Calculator](CONTRIBUTING.md#refresh-the-example-gallery)

### Try your own app

```powershell
screenox list windows
screenox tree Calculator
screenox capture elements Calculator --out .\controls
```

Replace `Calculator` with your window title. **Every matching window is included.** To pick just one, copy its handle from `list windows`. For one control, use an ID from the current tree.

```powershell
# Replace both sample IDs with yours.
screenox capture element 0x1A2B e12 --out .\button
```

## Use with an AI agent

ScreenOx includes a local [Model Context Protocol server](docs/mcp.md). In a client that uses `mcpServers`, add this entry to your configuration.

```json
{
  "mcpServers": {
    "screenox": { "command": "screenox", "args": ["mcp"] }
  }
}
```

Try a narrowly scoped request first.

> List the open windows and let me pick one. Inspect its control tree, capture the Save button and tell me whether its label is clipped.

Your client can receive screenshots, window titles and text exposed by the app. Check the target before sharing a capture, especially on a desktop with private messages open.

[VS Code, Codex and other clients · All eight tools](docs/mcp.md)

## Examples

| What you need | PowerShell |
| --- | --- |
| A covered window, without switching focus | `screenox capture window Calculator` |
| A JPEG for a bug report | `screenox capture window Calculator --format jpeg` |
| One image per accessible control | `screenox capture elements Calculator` |
| A shallow view of the control tree | `screenox tree Calculator --max-depth 3` |
| The taskbar and its accessible parts | `screenox capture taskbar --parts` |
| Monitor numbers | `screenox list screens` |
| The first monitor | `screenox capture desktop --monitor 0` |
| The entire virtual desktop | `screenox capture desktop` |

[Browse the recipe wiki](https://github.com/RuchirChawdhry/ScreenOx/wiki) · [PowerShell snippets](docs/examples.md) · [Every command and flag](docs/cli-reference.md)

## Where the files go

By default, each capture gets a fresh folder under `%LOCALAPPDATA%\ScreenOx\Captures`. Use `--out` for an exact destination or set a base directory for the current PowerShell session.

```powershell
$env:SCREENOX_OUTPUT_DIR = 'C:\Captures'
```

| Calculator demo output | What to look for |
| --- | --- |
| `window.png` | The original window frame |
| `elements/` and `buttons/` | Individual controls and a separate selection of buttons |
| `titlebar/`, `icon.png`, `sidebar/` | Window details and navigation when available |
| `tree.txt` | Control names and IDs |
| `manifest.json` | Image paths, screen coordinates and reasons for skipped crops |

[Output settings and manifest fields](docs/output.md)

## What happens when the window is covered?

Window captures use Windows Graphics Capture. Another app can cover the target while ScreenOx reads its surface. If Windows supplies no usable frame, the command fails instead of quietly saving whatever happens to be in front. **Desktop captures record the visible pixels**, including overlapping windows.

Restore minimized windows first. Protected content may be unavailable, and custom controls can be missing from the accessibility tree. Check `Skipped` in the manifest for controls outside the frame.

[Capture internals](docs/architecture.md) · [Research notes](SCREENSHOT-RESEARCH.md) · [Troubleshooting](docs/troubleshooting.md)

## Building from source

With [Task](https://taskfile.dev) installed, run `task build` and `task demo` from the repository root. Development captures go under `.artifacts`.

[Contributing and local checks](CONTRIBUTING.md) · [Packaging](docs/packaging.md) · [Releases](https://github.com/RuchirChawdhry/ScreenOx/releases) · [Security](SECURITY.md)

## Credits and license

ScreenOx uses [native Windows UI Automation with cached properties](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-cachingforclients) for control discovery. Its capture backend is adapted from [WgcSharp](https://github.com/Giltanas/WgcSharp).

[MIT license](LICENSE) · [Third-party notices](THIRD-PARTY-NOTICES.md) · [Dependency notices](packaging/DependencyNotices.md)

