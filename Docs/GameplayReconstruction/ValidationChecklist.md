# Validation Checklist

Tested 2026-10-13 in the Unity 6000.3.6f1 Editor (Play mode driven over MCP, autopilot + dev captures).
PASS = actually run and observed. NOT VERIFIED = implemented but not observed in a test run.

| Mechanic | Video ref | Expected | Implementation | Test | Status |
|---|---|---|---|---|---|
| Compile | — | 0 errors | all scripts | Unity refresh + console | PASS |
| Joystick movement | 0–14 s | hole follows knob, joystick appears at touch | FloatingJoystick, Hole | earlier sessions + dev input | PASS |
| Swallow by size | 16–60 s | only objects that fit fall in | Hole.GrabEdibles | autopilot run, Level 1 | PASS |
| Swallowed whole, not stuck | (user request) | objects drop through quickly, none wait on the rim | Edible.SinkStep, HoleManager | Level 1: 148 eaten, never more than 2 falling at once | PASS |
| Score +1/+2/+3, kill +10/+20 | 16 s, 116 s, 202 s | small popups, +20 on big kill | Edible.Score, Hole.RegisterKill | capture `+2`, `+20` | PASS |
| Growth independent from score | 58–262 s | size grows with object size | Hole.AddScore xp | Size 7 at 53 pts; Size 12 at 89 pts | PASS |
| Size-up feedback | 112 s | gold "Size N" + glowing ring | HoleVisual.Flash, GameManager | capture at size 7 and 12 | PASS |
| Level badge | 0 s | `LEVEL N` | GameManager → GameHUD | capture | PASS |
| Goal banner intro → docked | 4–16 s | middle first, then under score bar | GameHUD.ShowGoalHint | captures at ~2 s and ~12 s | PASS |
| Kill names + skull row | 64–252 s | KILL!, DOUBLE KILL! … with N skulls | GameManager.KillNames, GameHUD.ShowKillStreak | capture "DOUBLE KILL!" + 2 skulls | PASS (1–2 kills seen; names 3–11 NOT VERIFIED on screen) |
| Skull in victim hole | 114 s | big white skull | WorldOverlay.IconPopup | capture | PASS |
| Kill counter | 64 s | skull + count top-right | GameHUD.SetKills | capture shows 2 | PASS |
| Halfway there! | 210 s | at 50% of goal | GameManager | Level 1 capture at 52/100 | PASS |
| Almost there! | 250 s | at 85% of goal | GameManager | — (existed before) | NOT VERIFIED this session |
| No floating floors after eating the base | (user report) | upper floors / wall segments drop when their support is eaten | HoleManager.ReleaseStackAbove | Demo Day autopilot: 659/771 eaten, floating pieces 32 → 32 (the 32 are part of the original map: walkers and planks on a raised deck) | PASS |
| Occluder fade (whole stack, only too-big) | 48 s, 106 s | building fades as one | OccluderFader | captures (previous request) | PASS |
| Win / lose flow | 266 s | Well Done! on goal, Time's Up! on timer | GameManager.EndRoutine | autopilot runs ended in Result state (wins at L3, L4, L6, L14; losses elsewhere) | PASS |
| Level goals winnable | — | autopilot can reach the goal | Levels.asset | 21 full-time runs + re-checks | PASS for small/medium maps, Big Downtown and Pyramid Scheme (won with 120–140 s left). City Islands and Metropolis: autopilot results swing 50–150 between runs (it gets eaten by strong bots); goals set near the median (100 / 80), NOT VERIFIED as a reliable win |
| Runtime errors | — | none | — | console after every run | PASS (only an unrelated warning: legacy AnimationClip `Duck_Idle`) |
| Missing scripts | — | none | — | maps load and convert without errors | PASS |
