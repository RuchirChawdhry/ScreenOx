# Packaging ScreenOx


- Repository: https://github.com/RuchirChawdhry/ScreenOx (also the package's
  `RepositoryUrl`/`PackageProjectUrl`).
- `task pack` publishes the app framework-dependent (`net10.0-windows`, Release) and packs
  the lean tool package for ScreenOx into `.artifacts/nuget` using the dedicated
  `packaging/screenox.Packaging.csproj` (net10.0).
- Package layout: `tools/net10.0/any/` with `screenox.dll`, `screenox.deps.json`,
  `screenox.runtimeconfig.json`, all runtime dependency DLLs, and
  `DotnetToolSettings.xml` (`Name=screenox`, `EntryPoint=screenox.dll`, `Runner=dotnet`).
  The exe host, PDBs and the Windows SDK projection DLL are excluded; dependencies are
  bundled, so there are no separate NuGet dependency packages to restore.
- `task smoke-install` installs from the local `.artifacts/nuget` feed into an isolated
  `--tool-path` (`.artifacts/tool-install`) and runs the installed shim.
- Caveat: the exe host (which carries the DPI-aware `app.manifest`) is not packed; the
  `dotnet` shim hosts `screenox.dll`, so DPI awareness follows the runtime host rather
  than the exe manifest. No OS display settings are changed.
- Releases publish from GitHub Actions (`.github/workflows/nuget-release.yml`): a strict
  vSemVer tag (`v0.4.0`) triggers build/test/pack/install-smoke and publishes to NuGet.org
  via OIDC trusted publishing (no long-lived API keys). `workflow_dispatch` validates only. See
  [trusted publishing](nuget-trusted-publishing.md).


The [package README](../packaging/README.md) and 128 px PNG icon are bundled at the package root. Check both before tagging. Existing package versions retain their original contents.
