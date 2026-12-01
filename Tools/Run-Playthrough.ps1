# QF48 (24): record a whole playthrough (one MP4 per chapter) on a build, to watch instead of playing. The player-style whole-game run
# through the virtual gamepad: nothing skipped, real game speed, 1920x1080 at 30 fps with the game's own sound (rendered with the
# frames: nothing comes out of the speakers). Minimized, never takes the focus, Below Normal.
# Usage: powershell -File Tools/Run-Playthrough.ps1 -Out <dir> [-Exe <path>] [-Order europa,biaveh] [-TimeoutMin 900]
param([Parameter(Mandatory=$true)][string]$Out, [string]$Exe = "$PSScriptRoot\..\Unity\Builds\Seven\SevenDemo.exe", [string]$Order = "europa,biaveh", [int]$TimeoutMin = 900, [string]$Extra = "")
New-Item -ItemType Directory -Force $Out | Out-Null
$Exe = (Resolve-Path $Exe).Path; $Out = (Resolve-Path $Out).Path; $cap = Join-Path $Out "_run"
New-Item -ItemType Directory -Force $cap | Out-Null
$cmd = "`"$Exe`" -capture `"$cap`" -record `"$Out`" -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -logFile `"$cap\Player.log`" -playtest 5 -playtestfrom 4 -wholegame $Order $Extra"
$si = ([wmiclass]"Win32_ProcessStartup").CreateInstance(); $si.ShowWindow = 7; $si.PriorityClass = 16384
$r = ([wmiclass]"Win32_Process").Create($cmd, (Split-Path $Exe), $si)
if ($r.ReturnValue -ne 0) { Write-Output "start failed: $($r.ReturnValue)"; exit 1 }
$procId = $r.ProcessId; $t0 = Get-Date
while (Get-Process -Id $procId -ErrorAction SilentlyContinue) { if (((Get-Date) - $t0).TotalMinutes -gt $TimeoutMin) { Stop-Process -Id $procId -Force; Write-Output "TIMEOUT after $TimeoutMin min"; break }; Start-Sleep -Seconds 10 }
Write-Output ("recorded in {0:0} min" -f ((Get-Date) - $t0).TotalMinutes)
