param(
    [ValidateSet('Release', 'Debug')]
    [string]$Configuration = 'Release',
    [switch]$NoRestore
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$solution = Join-Path $root 'ICE.sln'

$dotnetArgs = @('build', $solution, '-c', $Configuration, '-p:Platform=x64', '-v', 'minimal')
if ($NoRestore) { $dotnetArgs += '--no-restore' }

& dotnet @dotnetArgs
if ($LASTEXITCODE -ne 0) {
    throw "ICE CN build failed with exit code $LASTEXITCODE"
}

$packagedZip = Join-Path $root "ICE\bin\x64\$Configuration\ICE\latest.zip"
if (-not (Test-Path -LiteralPath $packagedZip)) {
    throw "ICEDalamudPackager output was not found: $packagedZip"
}

$artifactDir = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Path $artifactDir -Force | Out-Null
$artifact = Join-Path $artifactDir 'Ices-Cosmic-Exploration-1.0.0.7-zh-CN-CN-1223.zip'
Copy-Item -LiteralPath $packagedZip -Destination $artifact -Force

Write-Host "CN package: $artifact"
