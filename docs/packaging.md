# Packaging ScreenOx


- Repository: https://github.com/RuchirChawdhry/ScreenOx (also the package's
  `RepositoryUrl`/`PackageProjectUrl`).
- `task pack` publishes the app for win-x64 (framework-dependent,
  `--self-contained false`) and packs RID-specific .NET 10 tool packages into
  `.artifacts/nuget` using the dedicated `packaging/screenox.Packaging.csproj`
  (net10.0, `PackAsTool` + `ToolPackageRuntimeIdentifiers=win-x64`):
  - `ScreenOx.win-x64.<version>.nupkg` — framework-dependent win-x64 payload
    (`tools/net10.0/win-x64/`, `DotnetToolRidPackage`). Requires the .NET 10
    Windows Desktop Runtime; no self-contained runtime is bundled.
  - `ScreenOx.<version>.nupkg` — pointer package (`DotnetTool`) whose
    `DotnetToolSettings.xml` (`Version=2`) lists `ScreenOx.win-x64` so the
    .NET CLI selects it at install time on Windows x64. There is no `any`
    fallback: non-win-x64 platforms have no installable package.
- Package layout for the RID payload: `screenox.dll`, `screenox.deps.json`,
  `screenox.runtimeconfig.json`, all runtime dependency DLLs, and a
  `DotnetToolSettings.xml`. The exe host, PDBs and the Windows SDK projection
  DLL are excluded; dependencies are bundled, so there are no separate NuGet
  dependency packages to restore.
- `task smoke-install` installs from the local `.artifacts/nuget` feed into an
  isolated `--tool-path` (`.artifacts/tool-install`), verifies the win-x64
  RID-specific package was selected (target `net10.0/win-x64`,
  framework-dependent), and runs CLI `--help` plus the MCP
  initialize/`tools/list` smoke.
- Caveat: the exe host (which carries the DPI-aware `app.manifest`) is not
  packed; the `dotnet` shim hosts `screenox.dll`, so DPI awareness follows the
  runtime host rather than the exe manifest. No OS display settings are changed.
- Releases publish from GitHub Actions (`.github/workflows/nuget-release.yml`):
  a strict vSemVer tag (e.g. `v0.5.0`) triggers build/test/pack/install-smoke,
  then publishes the RID-specific package to NuGet.org FIRST and the pointer
  package LAST, via OIDC trusted publishing (no long-lived API keys). The same
  tag creates a GitHub release with both nupkgs and SHA256 checksums.
  `workflow_dispatch` validates only. See
  [trusted publishing](nuget-trusted-publishing.md).


The [package README](../packaging/README.md) and 128 px PNG icon are bundled at the package root. Check both before tagging. Existing package versions retain their original contents.
