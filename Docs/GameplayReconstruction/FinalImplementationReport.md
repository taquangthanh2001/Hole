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
