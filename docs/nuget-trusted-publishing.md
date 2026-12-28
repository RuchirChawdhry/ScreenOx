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
| Package ID | `ScreenOx` |

On nuget.org, the package owner configures a trusted publisher for package
`ScreenOx`: GitHub Actions, owner `RuchirChawdhry`, repository `ScreenOx`,
workflow `nuget-release.yml`, environment `nuget`. The publisher scope covers
**new versions and updates of `ScreenOx`** (and initial creation of the
package on first publish).

## Release flow

1. Push a strict vSemVer tag, e.g. `v0.4.0` or `v0.5.0-beta.1`
   (`vMAJOR.MINOR.PATCH[-prerelease]`). `+build` metadata and leading-zero numeric
   prerelease identifiers are rejected (NuGet normalization collision). The tag
   version must match `packaging/screenox.Packaging.csproj` `<Version>` and the MCP
   `ServerVersion` constant in `screenox/Mcp/McpServer.cs` - bump both before tagging.
   Anything else fails validation.
2. The `validate` job (windows-latest, .NET 10) derives the package version from
   the tag, restores, builds, runs the test suite, packs `ScreenOx`, verifies the
   nuspec version/layout, installs the tool from the local package into an
   isolated `--tool-path`, and smoke-tests CLI `--help` plus MCP
   initialize/`tools/list` (no interactive captures on headless CI).
3. The `.nupkg` is uploaded as a workflow artifact.
4. Only for version tags, the `publish` job runs in the `nuget` environment with
   `id-token: write`, exchanges GitHub's OIDC token via `NuGet/login@v1` using
   `vars.NUGET_USER`, downloads the artifact, and pushes it to nuget.org.

`workflow_dispatch` runs validation only and never publishes.

## Environment protection

The `nuget` GitHub environment can require approved reviewers before a publish
job proceeds, giving a manual gate on every release. Configure it under
Settings -> Environments.

## Local releases

`task pack` / `task smoke-install` remain the local validation path; real
capture smoke tests (Calculator, taskbar) run locally before tagging, never on
CI runners.
