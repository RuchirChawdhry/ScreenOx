# Working on ScreenOx

Use Windows, the [.NET 10 SDK and Windows Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0), and [Task](https://taskfile.dev) (`scoop install task`). From a checkout:

```powershell
task build
task run -- list windows
task demo
```

`task test` runs xUnit. `task verify` includes the build, tests and smoke check. Use an interactive Windows desktop for capture checks. To inspect the packaged tool, run `task pack` followed by `task smoke-install`. See [packaging](docs/packaging.md).

## Refresh the example gallery

With ScreenOx installed and Calculator showing a public example, run `.\scripts\gallery.ps1` in PowerShell. Use `-OpenPane` to include the navigation pane. The script writes an HTML contact sheet next to the original images under `.artifacts`. Open it locally, check the labels and review the results before sharing. The script never commits captures.

## Documentation changes

Keep the [CLI reference](docs/cli-reference.md) aligned with `screenox --help` and the [agent guide](docs/mcp.md) aligned with the server’s tool schemas. Run `python scripts/check-docs.py` from the root with Python 3.11 or later. Check [NuGet copy](packaging/README.md) independently because its links must work outside GitHub.

```
screenox/            CLI and MCP server
  Native/            Win32/DWM interop, window enumeration, occlusion estimate
  Capture/           WGC window frames (vendored backend), screen capture, cropping
  Automation/        Cached native UI Automation tree walking
  Commands/          list / capture / tree / demo commands
  Mcp/               stdio server and tool schemas
  Output/            manifest + file naming
screenox.Tests/      xUnit tests for the pure logic (run with: task test)
.github/workflows/   nuget-release.yml CI/release pipeline
scripts/             install.ps1, mcp-stdio-smoke.py (headless MCP smoke)
docs/                nuget-trusted-publishing.md release policy
Taskfile.yml         build / test / run / demo / smoke / verify / clean
```
