[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$Version = '1.0.0'
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$project = Join-Path $root 'TestP\TestP.csproj'
$profile = 'TestP-win-x64'
$publishDir = Join-Path $root 'artifacts\publish\win-x64'
$iconPath = Join-Path $root 'TestP\Assets\TestP.ico'
$logoPath = Join-Path $root 'Installer\Assets\TestP-logo.png'
$wxlPath = Join-Path $root 'Installer\thm.ru-RU.wxl'
$msiPath = Join-Path $root "artifacts\TestP-$Version-win-x64.msi"
$setupPath = Join-Path $root 'artifacts\TestPSetup.exe'

# Locate WiX Toolset (v5 is required: v7 asks to accept the OSMF EULA).
$wixExe = $null
$cmd = Get-Command wix -ErrorAction SilentlyContinue
if ($cmd) { $wixExe = $cmd.Source }
if (-not $wixExe) {
    $candidate = Join-Path $env:USERPROFILE '.dotnet\tools\wix.exe'
    if (Test-Path $candidate) { $wixExe = $candidate }
}
if (-not $wixExe) {
    throw 'WiX Toolset 5 not found. Install it: dotnet tool install --global wix --version 5.0.2'
}

$wixVersion = (& $wixExe --version | Select-Object -First 1).Trim()
Write-Host "WiX: $wixVersion"
if ($wixVersion -match '^7\.') {
    throw 'WiX 7 requires OSMF EULA acceptance. Use WiX 5: dotnet tool uninstall -g wix; dotnet tool install -g wix --version 5.0.2'
}
$toolVersion = ($wixVersion -split '\+')[0]

$extensions = @('WixToolset.UI.wixext', 'WixToolset.BootstrapperApplications.wixext')
$installed = (& $wixExe extension list -g 2>$null | Out-String)
foreach ($ext in $extensions) {
    if ($installed -notmatch [regex]::Escape($ext)) {
        Write-Host "Adding WiX extension $ext $toolVersion"
        & $wixExe extension add -g "$ext/$toolVersion"
        if ($LASTEXITCODE -ne 0) { throw "Failed to add WiX extension $ext" }
    }
}

New-Item -ItemType Directory -Force -Path (Join-Path $root 'artifacts') | Out-Null

Write-Host 'Publishing TestP (self-contained, single-file, win-x64)...'
& dotnet publish $project -c $Configuration -p:PublishProfile=$profile
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }
if (-not (Test-Path (Join-Path $publishDir 'TestP.exe'))) {
    throw "Published exe not found: $publishDir\TestP.exe"
}

Write-Host "Building MSI: $msiPath"
& $wixExe build (Join-Path $root 'Installer\Package.wxs') -arch x64 -culture ru-RU -pdbtype none `
    -d "PublishDir=$publishDir" `
    -d "IconPath=$iconPath" `
    -ext WixToolset.UI.wixext `
    -o $msiPath
if ($LASTEXITCODE -ne 0) { throw "MSI build failed with exit code $LASTEXITCODE" }

Write-Host "Building setup bundle: $setupPath"
& $wixExe build (Join-Path $root 'Installer\Bundle.wxs') -arch x64 -culture ru-RU -pdbtype none `
    -d "MsiPath=$msiPath" `
    -d "IconPath=$iconPath" `
    -d "LogoPath=$logoPath" `
    -d "ThmWxl=$wxlPath" `
    -ext WixToolset.BootstrapperApplications.wixext `
    -o $setupPath
if ($LASTEXITCODE -ne 0) { throw "Bundle build failed with exit code $LASTEXITCODE" }

Write-Host ''
Write-Host 'Done:'
Get-Item $msiPath, $setupPath | ForEach-Object {
    Write-Host ("  {0}  ({1:N0} bytes)" -f $_.FullName, $_.Length)
}
