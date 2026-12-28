# NuGet trusted publishing policy

ScreenOx is published to NuGet.org from GitHub Actions using **OIDC trusted
publishing** - no NuGet API key, PAT, or other long-lived secret is stored in
GitHub or anywhere else.

## Trust relationship

| Setting | Value |
| --- | --- |
| Repository | `RuchirChawdhry/ScreenOx` (https://github.com/RuchirChawdhry/ScreenOx) |
| Workflow | `.github/workflows/nuget-release.yml` |
| Environment | `nuget` |
| NuGet username variable | `vars.NUGET_USER` (GitHub Actions variable, not a secret) |
| Package IDs | `ScreenOx` (pointer), `ScreenOx.win-x64` (RID payload) |

On nuget.org, the package owner configures a trusted publisher for each
package ID: GitHub Actions, owner `RuchirChawdhry`, repository `ScreenOx`,
workflow `nuget-release.yml`, environment `nuget`. The publisher scope must
cover **new versions and updates of `ScreenOx` and `ScreenOx.win-x64`** (and
initial creation of each package on first publish). There is no `ScreenOx.any`
package.

> **Action required before the first RID-specific release:** the current
> trusted publisher only covers `ScreenOx`. The `ScreenOx.win-x64` scope must
> be approved on nuget.org before tagging `v0.5.0`.

## Release flow

1. Push a strict vSemVer tag, e.g. `v0.5.0` or `v0.5.0-beta.1`
   (`vMAJOR.MINOR.PATCH[-prerelease]`). `+build` metadata and leading-zero numeric
   prerelease identifiers are rejected (NuGet normalization collision). The tag
   version must match `packaging/screenox.Packaging.csproj` `<Version>` and the MCP
   `ServerVersion` constant in `screenox/Mcp/McpServer.cs` - bump both before tagging.
   Anything else fails validation.
2. The `validate` job (windows-latest, .NET 10) derives the package version from
   the tag, restores, builds, runs the test suite, publishes for `win-x64`
   (framework-dependent), packs both RID-specific packages (`ScreenOx.win-x64`
   and the `ScreenOx` pointer), verifies nuspec versions/layouts and pointer
   settings (version-2 `DotnetToolSettings.xml` listing only
   `ScreenOx.win-x64`), installs the tool from the local feed into an isolated
   `--tool-path`, verifies the win-x64 RID payload was selected (target
   `net10.0/win-x64`, framework-dependent), and smoke-tests CLI `--help` plus
   MCP initialize/`tools/list` (no interactive captures on headless CI).
3. Both `.nupkg` files and a `checksums.sha256` are uploaded as a workflow
   artifact.
4. Only for version tags, the `publish` job runs in the `nuget` environment with
   `contents: write` and `id-token: write`, exchanges GitHub's OIDC token via
   `NuGet/login@v1` using `vars.NUGET_USER`, downloads the artifact, and pushes
   to nuget.org in order: `ScreenOx.win-x64` FIRST, then the `ScreenOx` pointer
   package LAST, so the pointer never references a missing sub-package. The same
   tag also creates a GitHub release with both nupkgs and the checksum file.

`workflow_dispatch` runs validation only and never publishes.

## Environment protection

The `nuget` GitHub environment can require approved reviewers before a publish
job proceeds, giving a manual gate on every release. Configure it under
Settings -> Environments.

## Local releases

`task pack` / `task smoke-install` remain the local validation path; real
capture smoke tests (Calculator, taskbar) run locally before tagging, never on
CI runners.
