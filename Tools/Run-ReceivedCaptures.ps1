# QF69 (28): FIN_12's moving "Received" shots, recorded from the current build's real chapter scenes (like the trailer clips):
# ClipRecorder "<key>=rec_N_world@rec:SECONDS" -> ReceivedRecorderQF69 (its own camera on the world's people, a slow orbit + push-in,
# the record arriving as a soft white light coming up, the speakers turning their heads to it; 7 / Panther / bike / saucer hidden every
# frame and counted; no screen text, no guide light), 1920x1080 JPG frames at 30 fps (-trailerfps: game time stepped at 1/60 s).
# One check run per world, ONE AT A TIME (they share the seven_test_* keys), muted, minimized without focus, Below Normal (Run-Check.ps1);
# each run ends by itself once its clip is recorded (else at -stopafter). Then Tools/Video/encode_received.py -> Art/Video/received/*.mp4
# (grayscale h264), which Build everything copies and converts to VP8 WebM. A key is a capture name (contained) or a dialogue line id.
# Usage: powershell -File Tools/Run-ReceivedCaptures.ps1 [-Out <dir>] [-Only venus,mars,...] [-Exe <SevenDemo.exe>] [-NoEncode]
param([string]$Out = "", [string]$Only = "", [string]$Exe = "", [switch]$NoEncode)
$repo = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
if (-not $Out) { $Out = Join-Path $env:TEMP "seven_received" }
$Out = [System.IO.Path]::GetFullPath($Out)                    # absolute: Run-Check starts the exe in the game folder (QF44 rule)
if ($Out.StartsWith((Join-Path $repo "Unity\Builds"), [System.StringComparison]::OrdinalIgnoreCase)) { throw "-Out must not be inside the build folder (it would ship): $Out" }
if (-not $Exe) { $Exe = Join-Path $repo "Unity\Builds\Seven\SevenDemo.exe" }
$Exe = (Resolve-Path $Exe).Path
$c = '-trailerfps -noskips'
$s = '5.5'
$runs = [ordered]@{
  "venus"      = "-venusselect C03 $c -stopafter 300 -memclips `"v14b_c03_guardian_standing_cape=rec_1_venus@rec:$s`"";
  "mars"       = "-marscp 6 $c -stopafter 600 -memclips `"m38_the_display_a_route_that_stops=rec_2_mars@rec:$s`"";
  "europa"     = "-europacp 1 $c -stopafter 420 -memclips `"e08_wide_meeting_space_keeper=rec_3_europa@rec:$s`"";
  "asteroid"   = "-astcp 8 $c -stopafter 500 -memclips `"AST_09_08=rec_4_asteroid@rec:$s`"";
  "mothership" = "-biacp 6 $c -stopafter 500 -memclips `"BIA_11_01=rec_5_mothership@rec:$s`"";
  "cattalus"   = "-catcp 2 $c -stopafter 400 -memclips `"c12_the_trophy_rotates_on_the_screen=rec_6_cattalus@rec:$s`"";
  "meadow"     = "-catcp 5 $c -stopafter 400 -memclips `"c50_the_meadow_the_leaning_tree=rec_7_cattalus_meadow@rec:$s`"";
}
$sel = if ($Only) { $Only.Split(",") | ForEach-Object { $_.Trim() } } else { @($runs.Keys) }
$t0 = Get-Date; $dirs = @(); $ok = 0
foreach ($k in $sel) {
  if (-not $runs.Contains($k)) { Write-Output "$k : unknown run (one of: $($runs.Keys -join ', '))"; continue }
  $dir = Join-Path $Out $k; if (Test-Path $dir) { Remove-Item -Recurse -Force $dir }
  $r = & (Join-Path $PSScriptRoot "Run-Check.ps1") -Out $dir -Exe $Exe -Args $runs[$k] -TimeoutSec 1500 -Width 1280 -Height 720
  $log = Join-Path $dir "capture_log.txt"
  $hit = $false
  if (Test-Path $log) { Select-String -Path $log -Pattern "RECEIVED CLIP" | ForEach-Object { "$k : $($_.Line)"; $hit = $true } }
  if (-not $hit) { Write-Output "$k : NO CLIP RECORDED ($(($r | Select-Object -First 1))) - see $log (the trigger key never fired?)" } else { $ok++ }
  $dirs += $dir
}
Write-Output ("recorded {0} / {1} in {2:0} min -> {3}" -f $ok, $sel.Count, ((Get-Date) - $t0).TotalMinutes, $Out)
if (-not $NoEncode -and $dirs.Count -gt 0) {
  $py = "C:\Users\danmo\AppData\Local\Python\bin"; if (Test-Path $py) { $env:PATH = "$py;$env:PATH" }   # ahead of the Windows Store alias
  Push-Location $repo
  try { python Tools/Video/encode_received.py @dirs } finally { Pop-Location }
}
