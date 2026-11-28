# Trailer T1: the in-game footage for the trailer, recorded from the current build (ClipRecorder "<name>@tr": the scene's own camera,
# 1920x1080 at 30 fps from game time stepped at 1/60 s (-trailerfps), no screen text, no guide light). One short check run per world,
# one at a time, muted, minimized, Below Normal (Run-Check.ps1). A key is a capture name (contained), a dialogue line id, or "@t<s>".
# No spoilers: nothing from the finale's chamber, Panther's sacrifice, the ascent, heaven or the credits.
# Usage: powershell -File Tools/Run-TrailerCaptures.ps1 [-Out <dir>] [-Only moon,venus,...]
param([string]$Out = "$PSScriptRoot\..\Builds\Trailer\clips", [string]$Only = "")
$repo = Resolve-Path "$PSScriptRoot\.."
$runs = [ordered]@{
  "moon"     = '-chapter1 -trailerfps -stopafter 70 -memclips "s01_cell_start=tr_moon_cell@tr:7;s01_03_cat=tr_moon_panther@tr:5"';
  "reveal"   = '-chapter1 -ch1cp 6 -trailerfps -stopafter 260 -memclips "qf9_reveal_start=tr_city_reveal@tr:7;s07_silver_saucer_low_angle=tr_saucer_bay@tr:4;s08_04_cat=tr_beam_banter@tr:6;s08_liftoff_rising=tr_saucer_lift@tr:6"';
  "venus"    = '-chapter2 -trailerfps -stopafter 480 -memclips "v04_c01_landscape_insert=tr_venus_gardens@tr:5;high_wide_2=tr_venus_ride@tr:5;v13b_b03_slab_lifted=tr_venus_tk@tr:4;v14b_c03_guardian_standing_cape=tr_venus_guardian@tr:4;VEN_C04_14=tr_venus_find_him@tr:4"';
  "worm"     = '-r13 encounter -trailerfps -stopafter 300 -memclips "boss_wormmaster_slam_wave_telegraph=tr_wormmaster@tr:5"';
  "mars"     = '-marscp 4 -trailerfps -stopafter 720 -memclips "qf44_04a_on_ledge_1=tr_mars_climb@tr:8;m18b_his_sentries_drop_in=tr_mars_sentries@tr:4;m22_wide_the_bridge_aligns=tr_mars_bridge@tr:5;boss_viper_machine_sweep_telegraph=tr_mars_viper@tr:4;m34_she_touches_the_rune=tr_mars_rune@tr:7"';
  "europa"   = '-europacp 1 -trailerfps -stopafter 260 -memclips "e05_wide_below_the_ice=tr_europa_ice@tr:6;qf15_01_ride_05=tr_europa_ride@tr:5"';
  "europa2"  = '-europacp 4 -trailerfps -stopafter 560 -memclips "e16_tunneler_on_the_screen_low_angle=tr_tunneler_screen@tr:4;qf13_14b_the_blast_erupts=tr_europa_escape@tr:5"';
  "asteroid" = '-astcp 2 -trailerfps -stopafter 300 -memclips "a10_the_city_that_still_works_wide=tr_ast_city@tr:5;a13_junction2_aligned=tr_ast_junction@tr:4"';
  "foundry"  = '-astcp 6 -trailerfps -stopafter 360 -memclips "boss_machinist_cutter_swing_telegraph=tr_ast_foundry@tr:5"';
  "biaveh"   = '-biacp 0 -trailerfps -stopafter 200 -memclips "ba04_three_orbs=tr_bia_orbs@tr:5;ba06b_hovering_the_door=tr_bia_iris@tr:6"';
  "ratwing"  = '-biacp 5 -trailerfps -stopafter 300 -memclips "boss_ratwing_swoop_telegraph=tr_ratwing@tr:5"';
  "cattalus" = '-catcp 1 -trailerfps -stopafter 160 -memclips "ctl_control_back_Cattalus=tr_cattalus@tr:6"';
}
$sel = if ($Only) { $Only.Split(",") } else { @($runs.Keys) }
foreach ($k in $sel) {
  $dir = Join-Path $Out $k; if (Test-Path $dir) { Remove-Item -Recurse -Force $dir }
  $r = & "$PSScriptRoot\Run-Check.ps1" -Out $dir -Exe "$repo\Unity\Builds\Seven\SevenDemo.exe" -Args $runs[$k] -TimeoutSec 1200
  $log = Join-Path $dir "capture_log.txt"
  if (Test-Path $log) { Select-String -Path $log -Pattern "TRAILER CLIP" | ForEach-Object { "$k : $($_.Line)" } } else { "$k : no capture_log ($r)" }
}
