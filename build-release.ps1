# Builds release\FlashlightOffhand-<version>-SPT4.1.x.zip, laid out to extract into the SPT folder.
# It does not deploy to the SPT folder (SptDeploy=false), so the game may stay open.
param([string]$SptDir = "D:\Spt")
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

$proj = "FlashlightOffhand.Client\FlashlightOffhand.Client.csproj"
$version = ([xml](Get-Content $proj)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1

# No debug info, and mapped source paths: the DLL must not hold folder names from this computer.
dotnet build $proj -c Release --nologo -v quiet --no-incremental -p:SptDir="$SptDir" -p:DebugType=none -p:DebugSymbols=false -p:SptDeploy=false -p:PathMap="$PSScriptRoot=/src" | Out-Host
if ($LASTEXITCODE -ne 0) { throw "Build failed" }

$stage = "release\stage"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
$plugin = New-Item -ItemType Directory -Force "$stage\BepInEx\plugins\FlashlightOffhand"
Copy-Item "FlashlightOffhand.Client\bin\Release\netstandard2.1\FlashlightOffhand.Client.dll" $plugin
Copy-Item LICENSE, README.md, CHANGELOG.md $plugin

$zip = "release\FlashlightOffhand-$version-SPT4.1.x.zip"
if (Test-Path $zip) { Remove-Item $zip }
& "$env:SystemRoot\System32\tar.exe" -a -c -f $zip -C $stage BepInEx
if ($LASTEXITCODE -ne 0) { throw "Zip failed" }
Write-Host "OK  $zip"
