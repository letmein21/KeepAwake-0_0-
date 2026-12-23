# Builds StayAwake.exe with the C# compiler that ships with .NET Framework 4.8. No SDK or downloads required.
# Usage:  powershell -ExecutionPolicy Bypass -File build.ps1
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
$bin = Join-Path $root 'bin'
New-Item -ItemType Directory -Force $bin | Out-Null

$refs = '/r:System.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll'
$common = '/nologo', '/optimize+', '/target:winexe', '/platform:anycpu', '/utf8output', '/codepage:65001'
$src = Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object FullName

& $csc @common @refs "/out:$bin\StayAwake.exe" "/win32manifest:$root\src\app.manifest" @src
if ($LASTEXITCODE -ne 0) { throw 'StayAwake build failed' }
Copy-Item "$root\src\App.config" "$bin\StayAwake.exe.config" -Force
Write-Host "Built: $bin\StayAwake.exe"
