# Implementation Tasks

Gap analysis: the existing game (`Assets/_Game`) already covered most of the video. This pass implements what was still different.

| # | Task | Phase | Files | Status |
|---|---|---|---|---|
| T1 | Floating joystick, hole movement, edge sliding, camera follow | 1 | FloatingJoystick, Hole, FollowCamera | existed |
| T2 | Swallow by size, tip/fall physics, stacked building collapse | 2 | Hole, HoleManager, Edible | existed |
| T3 | Hole growth, radius animation, camera zoom by size | 3 | Hole, FollowCamera | existed |
| T4 | 21 city maps, edibles from ripped map content, traffic, walk grid | 4 | MapRuntime, PathMover, LevelDatabase | existed |
| T5 | HUD (badge, timer, kills, score bar), labels, `+N`, off-screen arrows, result screen | 5 | GameHUD, WorldOverlay, ResultScreen | existed |
| T6 | Whole-stack occluder fading, only for objects still too big | 6 | OccluderFader | done (previous request) |
| T7 | **Score separated from growth XP**: +1/+2/+3 per object, kill +10/+20 | 2/3 | Edible, Hole, MapRuntime, GameManager | done |
| T8 | **Level badge shows `LEVEL N`** | 5 | GameManager | done |
| T9 | **Goal banner**: big in the middle for 8 s, then docked under the score bar for the whole match | 5 | GameHUD | done |
| T10 | **Kill names by total kills** (KILL … UNSTOPPABLE) + **skull row** | 5 | GameManager, GameHUD | done |
| T11 | **Skull icon inside the victim's hole** on kill | 6 | WorldOverlay, GameManager | done |
| T12 | **"Halfway there!"** at 50% | 7 | GameManager | done |
| T13 | **Size-up feedback**: gold "Size N" + rim pulse/white flash | 6 | HoleVisual, Hole, GameManager | done |
| T14 | Calibration goal override menu for re-tuning goals with the new score model | 7 | DevPlayTools, GameManager | done |
| T15 | Re-calibrate the 21 level goals with autopilot runs | 7 | GameSetup level table | done (see report: big maps are noisy) |
| T16 | Compile + play test + capture comparison | 9–11 | — | done |
| T17 | Swallow whole: scripted drop after a 0.3 s tip, no more objects stuck on the rim | 2 | Edible.SinkStep, HoleManager | done (user request) |
