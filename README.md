<img src="assets/icon.svg" width="64" height="64" alt="">

# ScreenOx

A Windows CLI for capturing screenshots of the desktop, windows, the taskbar, and every
UI Automation element inside a window - built for both humans and agents. Benchmark target:
Windows Calculator (`demo calc` captures the whole window, titlebar, icon, all buttons, and
the navigation sidebar whole and per item).

Created in [T3 Code](https://t3.codes).

## Requirements

- Windows 10 1803+ (Windows Graphics Capture)
- .NET 10 SDK
- [go-task](https://taskfile.dev) (`scoop install task`) for the task runner

## Install the .NET tool

On Windows 11, install the .NET 10 SDK and .NET 10 Windows Desktop Runtime, then:

```powershell
dotnet tool install --global ScreenOx
screenox --help
screenox list windows
screenox capture window Calculator
```

For an update, run `dotnet tool update --global ScreenOx`. Agents can launch the
stdio MCP server with command `screenox` and arguments `["mcp"]`.
Windows is required; the .NET tool package does not support Linux or macOS.

## Quick start

```bash
task build                          # incremental build
task run -- list windows            # list top-level windows
task run -- capture window Calculator
task demo                           # benchmark: capture Calculator into .artifacts
task test                           # run the test suite
task verify                         # build + test + smoke check
```

## Commands

```
screenox list windows [--all]                 List top-level windows (handle, pid, title, bounds)
screenox list screens                         List monitors

screenox capture desktop [--monitor N|all]    Capture the virtual screen or one monitor
screenox capture window <query>               Capture a whole window
screenox capture taskbar [--parts]            Capture the taskbar, optionally each UIA part
screenox capture elements <query>             Capture every UIA element in a window
screenox capture element <query> <id|name>    Capture one UIA element (id from 'tree')

screenox tree <query> [--max-depth N]         Dump the UIA tree of a window
screenox demo calc [--open-pane]              Benchmark: capture Calculator completely
```

`<query>` is a window handle (`0x1A2B`), process id, or title/process substring.

## Capture model

- **Window, element, and taskbar captures use Windows Graphics Capture** (vendored WGC
  backend in `Capture/WgcWindowCapture.cs`, derived from
  [WgcSharp](https://github.com/Giltanas/WgcSharp) 1.1.1, MIT - see THIRD-PARTY-NOTICES.md).
  They read the window's composited surface, so they are correct **even when the window is
  occluded** - no focus steal, no window-state changes. Element and taskbar-part captures
  are cropped from a single WGC frame of the parent window. The backend accepts the first
  frame that contains any opaque pixel (bounded by a 2s deadline and 5 distinct frames) and
  rejects fully transparent frames; the stock WgcSharp loop discarded the first frame and
  accepted the second unvalidated, which timed out or returned empty frames for static
  surfaces like the taskbar.
- Window, element, and taskbar captures are **WGC-only**: when WGC produces no valid frame
  (blank, unrendered, cloaked, or capture-protected surface) the command fails with an
  actionable error and a nonzero exit code - screen pixels are never substituted, regardless
  of occlusion. Element and taskbar-part images are cropped from the same validated frame,
  clipped to its bounds; elements lying fully outside the frame are skipped and recorded with
  a reason in `manifest.json` (`Skipped`). One exception: some Win32 UIA proxies (notably a
  ComboBox's inner text child) report **parent-relative** bounds - when a child rect misses
  its parent but lands fully inside it once offset by the parent's origin, the rect is
  corrected, cropped, and the correction is recorded as a `Note` on the manifest image entry.
- **Desktop captures read screen pixels** - a monitor has no window handle, and window
  capture here is WGC-only.
- **Minimized windows cannot be captured** - restore them manually first.
- Capture is always passive. The only opt-in side effect is `demo calc --open-pane`, which
  toggles Calculator's sidebar via UIA invoke (this may activate the app) and restores it
  afterwards. Without the flag, a run performs no invokes at all.

## Output

Output directory precedence (shared by CLI and MCP):

1. `--out <dir>` / `out_dir` - the exact folder; relative paths resolve against the
   current directory via `Path.GetFullPath` and results use that absolute destination.
2. `SCREENOX_OUTPUT_DIR` environment variable - base folder (must be absolute);
   ScreenOx creates a unique `<prefix>[-<app>]-<timestamp>-<guid>` subfolder inside it.
3. `%LOCALAPPDATA%\ScreenOx\config.json` - an `output_directory` property (must be
   absolute) with the same base-folder behavior, e.g. `{ "output_directory": "C:\\Captures" }`.
4. Default: `%LOCALAPPDATA%\ScreenOx\Captures`.

Non-explicit captures never write to the current directory, and every capture gets a
unique folder (timestamp + GUID), so simultaneous or same-millisecond captures cannot
collide. Non-absolute env/config base folders and invalid config fail with actionable
errors.
`task demo` and `task smoke` set `SCREENOX_OUTPUT_DIR` to the repo `.artifacts` folder
to keep development captures in the repo. `tree` writes files only when `--out` is
explicitly given.

Example capture contents:

```
.artifacts/calc-demo-.../
  window.png                 whole window (WGC frame)
  elements/                  every UIA element, cropped from the frame
  buttons/  titlebar/  icon.png  sidebar/   demo groups
  tree.txt                   UIA tree with stable element ids (e0, e1, ...)
  manifest.json              every image: file, kind, label, screen rect, element id
```

Window-based captures record `mode: "wgc"`; desktop captures read screen pixels by design.
Skipped elements are listed in `manifest.json` with their skip reason.

## NuGet tool package

- Repository: https://github.com/RuchirChawdhry/ScreenOx (also the package's
  `RepositoryUrl`/`PackageProjectUrl`).
- `task pack` publishes the app framework-dependent (`net10.0-windows`, Release) and packs
  the lean tool package **ScreenOx 0.4.0** into `.artifacts/nuget` using the dedicated
  `packaging/screenox.Packaging.csproj` (net10.0).
- Package layout: `tools/net10.0/any/` with `screenox.dll`, `screenox.deps.json`,
  `screenox.runtimeconfig.json`, all runtime dependency DLLs, and
  `DotnetToolSettings.xml` (`Name=screenox`, `EntryPoint=screenox.dll`, `Runner=dotnet`).
  The exe host, PDBs and the Windows SDK projection DLL are excluded; dependencies are
  bundled, so install needs no restore from a remote feed.
- `task smoke-install` installs from the local `.artifacts/nuget` feed into an isolated
  `--tool-path` (`.artifacts/tool-install`) and runs the installed shim.
- Caveat: the exe host (which carries the DPI-aware `app.manifest`) is not packed; the
  `dotnet` shim hosts `screenox.dll`, so DPI awareness follows the runtime host rather
  than the exe manifest. No OS display settings are changed.
- Releases publish from GitHub Actions (`.github/workflows/nuget-release.yml`): a strict
  vSemVer tag (`v0.4.0`) triggers build/test/pack/install-smoke and publishes to NuGet.org
  via OIDC trusted publishing (no long-lived API keys). `workflow_dispatch` validates only. See
  [docs/nuget-trusted-publishing.md](docs/nuget-trusted-publishing.md).

## Project layout

```
screenox/            the CLI
  Native/            Win32/DWM interop, window enumeration, occlusion estimate
  Capture/           WGC window frames (vendored backend), screen capture, cropping
  Automation/        UIA tree walking (FlaUI)
  Commands/          list / capture / tree / demo commands
  Output/            manifest + file naming
screenox.Tests/      xUnit tests for the pure logic (run with: task test)
.github/workflows/   nuget-release.yml CI/release pipeline
scripts/             install.ps1, mcp-stdio-smoke.py (headless MCP smoke)
docs/                nuget-trusted-publishing.md release policy
Taskfile.yml         build / test / run / demo / smoke / verify / clean
```

## Docs

- [SCREENSHOT-RESEARCH.md](SCREENSHOT-RESEARCH.md) - survey of Windows capture methods + empirical WGC findings
- [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) - licenses for vendored code
- [docs/nuget-trusted-publishing.md](docs/nuget-trusted-publishing.md) - NuGet.org OIDC trusted publishing policy
