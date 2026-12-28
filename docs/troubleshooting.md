# Troubleshooting

| Symptom | First check |
| --- | --- |
| PowerShell can’t find ScreenOx | Run `dotnet tool list --global`. Open a fresh terminal and check that `%USERPROFILE%\.dotnet\tools` is on PATH. |
| A framework is missing | Run `dotnet --list-runtimes` and look for `Microsoft.WindowsDesktop.App 10.x`. Install the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) for the tool’s architecture. |
| No match or several matches | Run `screenox list windows --all` and copy the hexadecimal handle. Handles can change when you reopen an app. |
| No usable frame | Restore the app, wait for it to render and retry. Protected content may remain unavailable. |
| The tree is missing a control | Open the relevant view, then run `screenox tree` with the window handle and no depth limit. Custom controls may expose only a parent. |
| A control exists but has no image | Check `Skipped` in the manifest for invalid bounds or a crop outside the frame. |
| Crops look offset | Record the display scales and compare a single-monitor run. The packaged tool runs under the .NET host and does not carry the standalone executable’s DPI manifest. |
| No files in the current folder | Use `--out .\shots`. Check [output precedence](output.md) if you set a custom directory. |
| MCP appears idle | Let the [client](mcp.md) launch the server, then ask it to list screens. |

For a reproducible issue, include the installed tool version, Windows build, display scale, command and sanitized error text. [Review the capture folder](../SECURITY.md) before attaching anything.
