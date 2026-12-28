# ScreenOx cookbook

Need a clean screenshot while your editor is covering the app? Want a folder of button images for a manual? Pick the result you want below. Each page starts with a runnable PowerShell example.

| I want to… | Start here |
| --- | --- |
| Try ScreenOx without setting up a project | [First capture](#first-capture) |
| Capture one window and compare two layouts | [Windows and before-and-after shots](Windows.md) |
| Find a button, save its image or extract a whole toolbar | [Controls and accessibility trees](Controls.md) |
| Capture one monitor, the entire desktop or the taskbar | [Displays and taskbars](Displays.md) |
| Turn a capture into a CSV or investigate missing crops | [Working with manifests](Manifests.md) |
| Capture several windows and spot partial failures | [Batch capture](Batch.md) |
| Ask an agent to inspect an app | [MCP walkthroughs](Agents.md) |

## First capture

With the [Windows prerequisites](../README.md#install) installed, open PowerShell in a writable folder. Skip the first line if ScreenOx is already installed.

```powershell
dotnet tool install --global ScreenOx
$out = Join-Path $PWD "calculator-$(Get-Date -Format yyyyMMdd-HHmmssfff)"
screenox demo calc --out $out
if ($LASTEXITCODE -ne 0) { throw 'Could not capture Calculator' }
Invoke-Item $out
```

Open **window.png**, then **buttons**. Choose a small image and look up its filename in **manifest.json**. Its rectangle tells you where the control was on screen. The demo can launch Calculator. Restore it first if it’s minimized.

For the navigation pane, run `screenox demo calc --open-pane`. Calculator may take focus while ScreenOx opens the pane and tries to restore it. For a browsable contact sheet, use the [gallery script](../CONTRIBUTING.md#refresh-the-example-gallery).

## Before you run a recipe

- Use a fresh output folder. An explicit `--out` directory can retain images from an earlier run.
- Without `--out`, look under `%LOCALAPPDATA%\ScreenOx\Captures` unless you changed the [output settings](../docs/output.md).
- Review images, filenames, trees and manifests before sharing. Even a covered app can expose private text.

[CLI reference](../docs/cli-reference.md) · [Troubleshooting](../docs/troubleshooting.md) · [ScreenOx](../README.md)
