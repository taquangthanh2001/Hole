# Final Implementation Report

## Done
- Video `Assets/-----.mp4` analysed frame-by-frame (2 s sampling) → VideoAnalysis.md.
- Score model like the video: +1/+2/+3 per object, +10/+20 per kill; growth uses separate size-weighted XP.
- HUD: `LEVEL N` badge; goal banner big in the middle for 8 s then docked under the score bar.
- Kill feedback: names by total kills (KILL! → UNSTOPPABLE!), skull row, big skull in the victim's hole.
- Milestones: "Halfway there!" (new) and "Almost there!".
- Size-up: gold "Size N" + rim pulse/white flash.
- Swallowing: objects tip over the rim for 0.3 s then drop straight through (no more objects stuck at the rim).
- Occluders: whole building stack fades, only when it is still too big to eat.
- Goals of all 21 levels re-calibrated for the new score model.
- People animate: ripped skinned characters had Animators without controllers (T-pose); `CharacterAnimationSet` (Resources) hands out idle / dance / walk / run controllers on load and a falling anim when swallowed.
- No floating people/props: path walkers stand on the path height; pieces hanging in the air with no support are hidden on load.
- Denser maps: `MapRuntime.FillEmptyGround` clones props/people/cars into clusters on free ground; match time doubled; test mode (no timer, never ends) in `Tools/Hole Game`.

## Tested
See ValidationChecklist.md: compile, Level 1/2 play with autopilot and captures, 21 full-time calibration runs plus win/lose re-checks.

## Still different from the video
- Timer/goal scale: video level 2 = 10:00 / 1000 pts on a huge map; our maps are smaller (100–180 s, goals 70–280).
- Holes cannot drive onto open water near the shore (video 32 s, 224 s).
- Win screen has coins only (no mushrooms / chest progress, no meta systems in the project).
- Blue arrow next to the player's hole in the video: its meaning could not be determined from frames, not implemented.
- Score bar sparkle at the fill head not implemented.
- Audio not analysed (frames only).

## Blockers / risks
- Autopilot calibration on large maps is noisy (same level 62–141 pts between runs); goals for City Islands and Metropolis may need tuning after real play.
- The MCP HTTP server stopped once during the session; it was restarted with `uvx --from mcpforunityserver==10.3.0 mcp-for-unity --transport http --http-url http://127.0.0.1:8080`.

## How to run
1. Open `Assets/_Game/Scenes/Game.unity`, press Play.
2. Pick a level on the Home screen, press PLAY. Drag anywhere to move (WASD/arrows also work in the Editor).
3. Dev tools: `Tools/Hole Dev/*` (autopilot, 3x time, captures), `Tools/Hole Game/Unlock All Levels`.

## Upgrade pass (2026-10-26): fun, juice, looks, meta, modes

### Done
- Balance: goals = original x1.15, time limits = original x0.8 (a full-time autopilot run on Back Alley ate 309/313 objects: the map, not the clock, was the limit, so the doubled timer only made wins come early). Stars (1-3) reward finishing with time left.
- Modes (`LevelDef.Mode`, default rotation `LevelDef.DefaultModeFor`): every 5th level is **Battle** (be #1 when time runs out), the 3rd of each block is **Solo** (no bots, eat 60% of the city).
- Live leaderboard in the HUD (top 4 + your rank), "30 SECONDS LEFT!", timer throb in the last 10 s, goal banner fades after 4 s.
- Juice: haptics (`Haptics`, Android VibrationEffect, toggle on Home), camera shake (big swallows, kills, being eaten), particle bursts/rings (`Fx`), combo bonus (+5 per 10 chained swallows).
- Power-ups (`PowerUps`): Speed, Magnet, Size Up, +10 s, respawning on the map; ~5% of small props are golden (x5 score, sparkles).
- Looks: main-light shadows in `Hole/Master Shader` (ShadowCaster pass + toon-tinted receive; map renderers get casting turned on at load), animated swirl inside holes and a glint running around the rim, camera 13% further out.
- Meta (`Meta`): coin shop with 11 rim skins (Rainbow cycles) and 3 upgrades (Start Size, Speed, Extra Time), daily reward (7-day streak), result screen with stars, coin count-up and rays.
- Runtime UI is built in code (`UIKit`) from `Resources/GameArt` (Tools/Hole Game/Setup Game Art), so the Game scene did not need rebuilding.

### Tested (Editor, autopilot)
Home + daily reward + shop (both tabs), Classic L2 (loss 128/240 before the rebalance), Battle L5 (finished #2), Solo L3 (3-star win), shadows visible on props/cars/people. No console errors.

### Not verified
Haptics on a real device, performance of 2048 shadow map on low-end phones, the new goals across all 21 levels (only L2/L3/L5 played).

## Polish pass (2026-10-26, after a playtest review scored the game 6.5/10)

### Done
- Camera: `FollowCamera.DistancePerRadius` 6.5 -> 14 (scene value too). A size-25 hole used to fill ~85% of the screen width; it now stays around a third. Shadow distance is clamped to 40-220.
- Difficulty: Classic goals ramp from x1 (L1) to x1.25 (L21), capped at 1.4x a fair share of the map's base score (`TotalScore / (bots + 1)`), because all holes eat from one pool. Stars: 3 if >= 50% of the time is left, 2 if >= 25%. A Classic win while a bot out-scores you is capped at 2 stars and titled "Goal Reached!".
- Loss screen: animated "N% of the goal" bar; "So Close!" title at >= 85%. Result titles shrink to fit the panel.
- HUD: bot name tags hide in the top fifth of the screen (they drew over the leaderboard); one centre message at a time (banner and streak cancel each other); the "SCORE" caption is gone (the bar already shows score/goal).
- Bots no longer share names within a match.
- Home: Sound and Vibrate are matching round icon buttons generated with Codex (`Assets/Art/Generated/btn_*.png`, wired through `GameArt`); the shop badge is a small hole in the skin colour instead of a lone dark dot.

### Tested (Editor, autopilot)
L1 win (3 stars, before the star change). L11 at goal 550: lost at 484 when the map ran out, which led to the fair-share cap. L11 at goal 480: won at 482 with 47 s left, #2 behind a bot, so 1 star and "Goal Reached!". Home buttons, shop badge, HUD without the caption. No console errors.

### Not verified
L11 at the final cap (~420). Other levels with the new goals. The "So Close!" title (needs a loss at >= 85%).

## Feel pass (2026-10-26)
- Falling edibles, path movers (cars) and fleeing people use Rigidbody interpolation: physics steps at 50 Hz, the screen at 60, so they used to stutter (the hole was already interpolated).
- Hole movement ramps: full speed in 0.1 s, stop in 0.07 s (`Hole.AccelTime/StopTime`), instead of instant start/stop.
- `Hole.MoveSpeed` = 5.8 + 1.3 x radius (was 0.75): with the farther camera a big hole halved its on-screen speed.
- Joystick: full speed at 45% of the ring (`m_fullSpeedAt`), dead zone 12%; dragging past the ring pulls the base along.
- Occluder fade eases over 0.15 s through per-slot property blocks (`OccluderFader.FadeSeconds`) instead of popping; the renderer-wide block (golden props, VAT) is carried over.
- Shader fixes for player builds: `Hole/Master Shader` no longer relies on the stripped `_MS_IS_TRANSPARENT` keyword (alpha always comes from the colour); TMP Mobile `OUTLINE_ON` is `multi_compile_local`.
- Tested: Level 1 (Kenney test map) autopilot win 212/210 with 63 s left; fade in/out under a building with no errors. Not tested on a device.

## Render culling + on-device perf log (2026-10-27)

- `Scripts/Hole/RenderCuller.cs` (added to the camera by GameManager, bound per level): idle edibles under 3 px on screen get `Renderer.enabled = false`, under 16 px stop casting shadows. Colliders, rigidbodies, movers and scoring are untouched; anything falling/loose is restored at once. 600 objects re-checked per frame.
- `FollowCamera.MaxShadowDistance = 130` (was a hard 220): late-game shadow pass no longer covers most of the map.
- `Scripts/Core/PerfMonitor.cs` (`PerfMonitor.Show` const, turn off before shipping): bottom-left overlay (FPS, worst frame, CPU/GPU ms via FrameTimingManager, batches, setpass, tris, GC/frame, memory, culler counts; tap to collapse, "CULL" button toggles the culler) and `Application.persistentDataPath/perf_log.csv` (one row per second while playing + `# summary` row and `[Perf]` logcat line per level). `enableFrameTimingStats` turned on in Player Settings. Batch/tris counters need a Development Build.
- Editor measurement (L11, autopilot 3x, RTX 2060): 60 fps either way; CPU 3.5-5.4 ms, GPU ~1.2 ms. The culler hides only 0-3 objects (almost nothing gets under 3 px at 1080x2400) and drops shadows on 50-120 objects; batches swing 150-560 with what is on screen, so its effect is within run-to-run noise on desktop. Real verdict needs the phone log (CULL ON vs OFF).

## Map / model / water changes (2026-10-27)

See `Docs/README_MapChanges.md` (Level 1 now on the Neon copy, Neon pack import, ModelSwap tool, rewritten Hole/Water shader + WaterShore, how to restore).

## Longer rounds (2026-10-27)

- Classic / Solo rounds no longer stop at the goal: reaching it shows "GOAL! KEEP EATING!" (win secured) and play goes on until the timer runs out, or until 97% of the city is eaten. Endless mode unchanged.
- Stars from final score / goal: 2 stars from x1.25, 3 stars from x1.6 (`GameManager.TwoStarGoal` / `ThreeStarGoal`); Classic still needs #1 for 3. The result screen says the score needed for 3 stars.
- Goal floor `GameManager.MinGoal = 210` for Classic / Solo, unless the city is too small (then at most 1.6x a fair share, Solo at most 80% of the city).
- Hole growth x1.5 slower (`Hole.GrowthCost`): at x1 an autopilot reached size 32 and ate the whole Level 1 map in ~80 s.
- Autopilot, 3x speed: L1 goal 210 reached with ~35 s left, final 320 (2 stars), full 160 s played; L11 goal 380 reached with ~100 s left, final 564, #1 (best bot 433), full 240 s played.
