$ErrorActionPreference = 'Stop'

$command = Get-Command screenox -ErrorAction SilentlyContinue
if ($command) {
    Write-Host "screenox is already available at $($command.Source)"
    exit 0
}

if ([string]::IsNullOrWhiteSpace($env:LOCALAPPDATA)) {
    throw 'LOCALAPPDATA is not set; cannot determine the per-user install directory.'
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot 'screenox\screenox.csproj'
$installDir = Join-Path $env:LOCALAPPDATA 'ScreenOx\bin'
$exePath = Join-Path $installDir 'screenox.exe'

New-Item -ItemType Directory -Force -Path $installDir | Out-Null

& dotnet publish $projectPath --configuration Release --output $installDir --nologo
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}
if (-not (Test-Path $exePath)) {
    throw "Publish completed but $exePath was not found."
}

$userPath = [Environment]::GetEnvironmentVariable('Path', 'User')
if ($null -eq $userPath) {
    $userPath = ''
}
$pathEntries = @($userPath -split ';' | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
$pathUpdated = $false
if ($pathEntries -notcontains $installDir) {
    if ([string]::IsNullOrWhiteSpace($userPath)) {
        $newUserPath = $installDir
    } elseif ($userPath.EndsWith(';')) {
        $newUserPath = $userPath + $installDir
    } else {
        $newUserPath = $userPath + ';' + $installDir
    }
    [Environment]::SetEnvironmentVariable('Path', $newUserPath, 'User')
    $pathUpdated = $true
}

$env:Path = $installDir + ';' + $env:Path
$installedCommand = Get-Command screenox -ErrorAction SilentlyContinue
if (-not $installedCommand) {
    throw "ScreenOx was published to $exePath but could not be resolved from PATH."
}

Write-Host "ScreenOx installed at $exePath"
if ($pathUpdated) {
    Write-Host "Added $installDir to the current user's PATH."
}
Write-Host 'Restart your terminal or refresh your environment to use screenox in a new shell.'
