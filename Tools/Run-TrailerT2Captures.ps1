# Trailer T2 ("In a world..."): the in-game footage, recorded from the current build (the latest release) the same way as T1
# (ClipRecorder "<name>@tr": the scene's own camera, 1920x1080 at 30 fps, -trailerfps, no screen text, no guide light) with -noskips so
# every line plays in full and the scene keeps its real pace. One short check run per piece, one at a time, muted, minimized, Below Normal.
# A key is a capture name (contained), a dialogue line id, or "@t<s>". Only one clip records at a time (a key met while recording is skipped).
# No spoilers: nothing from the finale's chamber, Panther's sacrifice, the memories, heaven, the credits, the race result; no villain beaten.
# Usage: powershell -File Tools/Run-TrailerT2Captures.ps1 [-Out <dir>] [-Only moon,venus,...]
param([string]$Out = "$PSScriptRoot\..\Builds\Trailer\clips_t2", [string]$Only = "")
$repo = Resolve-Path "$PSScriptRoot\.."
$Out = [System.IO.Path]::GetFullPath($Out)
$c = '-trailerfps -noskips'
$runs = [ordered]@{
  "moon"     = "-chapter1 $c -stopafter 120 -memclips `"s01_cell_start=t2_cell@tr:6;s01_02_7=t2_first_contact@tr:22;t_jump_xbox=t2_moon_jump@tr:6`"";
  "reveal"   = "-chapter1 -ch1cp 6 $c -stopafter 420 -memclips `"tr13_hanging_into_the_cut=t2_moon_climb@tr:8;c04_the_cat_watches_her=t2_cat_still@tr:6;s08_liftoff_rising=t2_saucer_lift@tr:6;s10_14_7=t2_galley@tr:9`"";
  "venus"    = "-chapter2 $c -stopafter 600 -memclips `"v04_c01_landscape_insert=t2_venus_gardens@tr:5;VEN_B01_13=t2_multitudes@tr:5;v12b_b03_the_walkway_collapses=t2_venus_collapse@tr:6`"";
  "worm"     = "-r13 encounter $c -stopafter 400 -memclips `"VEN_C06_07=t2_wormmaster_line@tr:5;boss_wormmaster_lash_telegraph=t2_wormmaster_fight@tr:5`"";
  "mars"     = "-marscp 4 $c -stopafter 900 -memclips `"qf44_04a_on_ledge_1=t2_mars_climb@tr:8;m22_wide_the_bridge_aligns=t2_mars_bridge@tr:5;MAR_07_01=t2_viper_line@tr:6;boss_viper_strike_telegraph=t2_viper_strike@tr:5;boss_viper_stagger_1=t2_viper_combo@tr:7`"";
  "europa"   = "-europacp 1 $c -stopafter 300 -memclips `"e05_wide_below_the_ice=t2_europa_ice@tr:6;e06_the_huge_one_beneath_the_bike=t2_whale@tr:6`"";
  "europa2"  = "-europacp 4 $c -stopafter 1100 -memclips `"EUR_08_02=t2_tunneler_exchange@tr:16;qf13_14b_the_blast_erupts=t2_europa_escape@tr:7;qf16_02_passage_a=t2_warp@tr:7`"";
  "asteroid" = "-astcp 2 $c -stopafter 500 -memclips `"a10_the_city_that_still_works_wide=t2_ast_city@tr:5;a16_low_angle_he_rises=t2_machinist_rise@tr:6;a33_she_drops_to_the_maintenance_ledge=t2_ast_climb@tr:8`"";
  "foundry"  = "-astcp 6 $c -stopafter 500 -memclips `"boss_machinist_stagger_1=t2_machinist_combo@tr:8;boss_machinist_cutter_swing_telegraph=t2_machinist_cutter@tr:5`"";
  "biaveh"   = "-biacp 0 $c -stopafter 400 -memclips `"BIA_02_06=t2_bia_door@tr:16;BIA_05_03=t2_ratwing_line@tr:5`"";
  "cattalus" = "-catcp 1 $c -stopafter 200 -memclips `"ctl_control_back_Cattalus=t2_cattalus@tr:6`"";
  "race"     = "-catcp 3 $c -stopafter 200 -memclips `"c21d_duchess_in_her_racer_at_the_grid=t2_duchess_grid@tr:6;c21_race_the_scratching_post_ascent=t2_race@tr:6`"";
  # second pass (the moments the first pass missed or framed poorly): -Only p2venus,p2foundry,...
  "p2venus"    = "-chapter2 $c -stopafter 260 -memclips `"v12_c02_tremor_vessel=t2_venus_collapse2@tr:14`"";
  "p2foundry"  = "-astcp 6 $c -stopafter 600 -memclips `"boss_machinist_stagger_2=t2_machinist_combo@tr:6;a45_she_touches_the_rune=t2_rune_touch@tr:7`"";
  "p2europa2"  = "-europacp 4 $c -stopafter 320 -memclips `"e21_tunneler_across_the_window=t2_tunneler_window@tr:6`"";
  "p2asteroid" = "-astcp 2 $c -stopafter 500 -memclips `"a13_junction2_aligned=t2_ast_junction@tr:5;a34_she_hauls_herself_up=t2_ast_climb2@tr:6`"";
  "p2race"     = "-catcp 3 $c -stopafter 200 -memclips `"c22d_duchess_mid_race_side=t2_duchess_side@tr:5;c22e_duchess_mid_race_chase=t2_duchess_chase@tr:5`"";
  "p2raceplay" = "-catplay -catcp 3 $c -stopafter 120 -memclips `"@t12.5=t2_duchess_grid@tr:7;@t30.5=t2_duchess_side@tr:6`"";  # her shots are second-angle captures (no clip trigger): game-time keys
  # T2b (Dan): Panther growing from small to full size right in front of the camera (VEN_B01; "@trcat" = ClipRecorder's fixed low camera
  # in front of him, framed for his full size), recorded from "I'd have to lie on the floor." on (needs build 2024+): -Only t2bvenus
  "t2bvenus"   = "-chapter2 $c -stopafter 170 -memclips `"VEN_B01_10=t2_cat_grows@trcat:10`"";
  "p2cattalus" = "-catcp 1 $c -stopafter 200 -memclips `"c03_a_cat_waits_at_the_public_gate=t2_cat_gate@tr:5;c05_juniper_approaches=t2_juniper@tr:5`"";
}
$sel = if ($Only) { $Only.Split(",") } else { @($runs.Keys | Where-Object { -not $_.StartsWith("p2") }) }
foreach ($k in $sel) {
  $dir = Join-Path $Out $k; if (Test-Path $dir) { Remove-Item -Recurse -Force $dir }
  $r = & "$PSScriptRoot\Run-Check.ps1" -Out $dir -Exe "$repo\Unity\Builds\Seven\SevenDemo.exe" -Args $runs[$k] -TimeoutSec 1500
  $log = Join-Path $dir "capture_log.txt"
  if (Test-Path $log) { Select-String -Path $log -Pattern "TRAILER CLIP" | ForEach-Object { "$k : $($_.Line)" } } else { "$k : no capture_log ($r)" }
}
