# Builds dist\AudioGateway-<version>-setup.exe and dist\AudioGateway-<version>-portable.zip.
param(
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [string]$Iscc = 'iscc',
    [string]$Dotnet = 'dotnet'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$dist = Join-Path $root 'dist'
$app = Join-Path $dist 'app'
$portable = Join-Path $dist 'portable\AudioGateway'
if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }

# Self-contained: users do not need to install .NET.
& $Dotnet publish (Join-Path $root 'src\AudioGateway') -c Release -r win-x64 --self-contained true -o $app `
    "-p:Version=$Version" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none
if ($LASTEXITCODE) { throw 'dotnet publish failed' }
Copy-Item (Join-Path $root 'LICENSE') (Join-Path $app 'LICENSE.txt')
Copy-Item (Join-Path $root 'THIRD-PARTY-NOTICES.txt') $app

New-Item -ItemType Directory $portable | Out-Null
Copy-Item "$app\*" $portable -Recurse
Set-Content (Join-Path $portable 'portable.txt') 'This file makes Audio Gateway keep its settings in this folder.' -Encoding Ascii
Compress-Archive $portable (Join-Path $dist "AudioGateway-$Version-portable.zip")

& $Iscc /Qp "/DAppVersion=$Version" (Join-Path $PSScriptRoot 'installer.iss')
if ($LASTEXITCODE) { throw 'Inno Setup failed' }
Get-ChildItem $dist -File | ForEach-Object { '{0} ({1:N1} MB)' -f $_.Name, ($_.Length / 1MB) }
