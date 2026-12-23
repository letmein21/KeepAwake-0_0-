# Checks the built StayAwake.exe: icons render, the F15 nudge resets the idle timer, and the running app
# holds a "keep awake" request with Windows. Usage: powershell -ExecutionPolicy Bypass -File tests\verify.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root 'bin\StayAwake.exe'
$out = Join-Path $PSScriptRoot 'out'
New-Item -ItemType Directory -Force $out | Out-Null
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
$fail = 0
function Check([string]$name, [bool]$ok, [string]$detail = '') {
    if (-not $ok) { $script:fail++ }
    Write-Host ("[{0}] {1}  {2}" -f $(if ($ok) { 'PASS' } else { 'FAIL' }), $name, $detail) -ForegroundColor $(if ($ok) { 'Green' } else { 'Red' })
}

Add-Type @'
using System; using System.Runtime.InteropServices;
public static class PowerProbe {
    [DllImport("powrprof.dll")] static extern uint CallNtPowerInformation(int level, IntPtr inBuf, uint inLen, out uint outBuf, uint outLen);
    public static uint SystemExecutionState() { uint v; CallNtPowerInformation(16, IntPtr.Zero, 0, out v, 4); return v; }
}
'@

$asm = [Reflection.Assembly]::LoadFrom($exe)

# 1. Icons render at several DPI sizes and aren't blank
foreach ($size in 16, 24, 32) {
    foreach ($active in $true, $false) {
        $ico = [StayAwake.CupIcon]::Create($size, $active)
        $bmp = $ico.ToBitmap()
        $opaque = 0
        for ($x = 0; $x -lt $bmp.Width; $x++) { for ($y = 0; $y -lt $bmp.Height; $y++) { if ($bmp.GetPixel($x, $y).A -gt 0) { $opaque++ } } }
        $big = New-Object Drawing.Bitmap 128, 128
        $g = [Drawing.Graphics]::FromImage($big); $g.InterpolationMode = 'NearestNeighbor'; $g.Clear([Drawing.Color]::FromArgb(32, 32, 32))
        $g.DrawImage($bmp, 0, 0, 128, 128); $g.Dispose()
        $big.Save((Join-Path $out ("icon-{0}-{1}.png" -f $size, $(if ($active) { 'on' } else { 'off' }))))
        Check "Icon $size px active=$active draws" ($opaque -gt ($size * $size / 10)) "$opaque visible pixels"
    }
}

# 2. F15 nudge resets the idle timer (waits for you to be idle for 2s first)
$deadline = (Get-Date).AddSeconds(20)
while ([StayAwake.Native]::IdleMilliseconds() -lt 2000 -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 250 }
$before = [StayAwake.Native]::IdleMilliseconds()
$sent = [StayAwake.Native]::SendF15()
Start-Sleep -Milliseconds 100
$after = [StayAwake.Native]::IdleMilliseconds()
Check 'F15 nudge resets idle timer' ($sent -and $before -ge 2000 -and $after -lt 1000) "idle before=${before}ms after=${after}ms"

# 3. Running app holds the keep-awake request; stopping it releases it
$baseline = [PowerProbe]::SystemExecutionState()
$p = Start-Process $exe -PassThru
Start-Sleep -Seconds 3
$running = [PowerProbe]::SystemExecutionState()
Check 'App is running' (-not $p.HasExited) "pid $($p.Id)"
Check 'System + display required while running' (($running -band 3) -eq 3) ("state 0x{0:X} (baseline 0x{1:X})" -f $running, $baseline)
$req = try { (& { $ErrorActionPreference = 'Continue'; powercfg /requests 2>&1 } | Out-String) } catch { '' }
if ($req -match 'StayAwake.exe') { Check 'powercfg /requests lists StayAwake' $true '' }
else { Write-Host '[INFO] powercfg /requests did not list StayAwake (it usually needs an admin prompt)' }
Stop-Process -Id $p.Id -Force; $p.WaitForExit()
Start-Sleep -Seconds 1
$after = [PowerProbe]::SystemExecutionState()
Check 'Request released after app exits' (($after -band 3) -eq ($baseline -band 3)) ("state 0x{0:X}" -f $after)

if ($fail) { Write-Host "$fail check(s) failed" -ForegroundColor Red; exit 1 } else { Write-Host 'All checks passed' -ForegroundColor Green }
