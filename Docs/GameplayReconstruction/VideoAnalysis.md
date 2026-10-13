# Video Analysis — `Assets/-----.mp4`

- Format: 576×1280 portrait, ~22.8 fps, 266.7 s (6083 frames).
- Method: OpenCV (`opencv-python-headless` through `uv`, no FFmpeg installed) extracted one frame every 2 s into 17 contact sheets (8 frames each), read in chronological order.
- Limits: **audio was not analysed** (frames only). Anything between two 2-second samples is inferred. Phone overlays (ad banners, "Incoming Ad", OS notifications, 88–98 s app switch) are not part of the game and are ignored.

Legend: **OBSERVED** = seen in frames · **INFERRED** = reasoned from several frames · **PROPOSED** = our design choice.

## 1. Timeline

| t (s) | State | Player / event | Reaction / UI | Tag |
|---|---|---|---|---|
| 0 | Playing (level start) | Hole "Size 1" centered, floating joystick under it | Top bar: `LEVEL 2` badge, green clock `10:00`, `SCORE`, bar `0/1000` | OBSERVED |
| 4–14 | Playing | Player drives along street | Dark full-width banner in the middle-upper screen: "**Eat everything** until you get **1000 points**!" (green highlights) | OBSERVED |
| 16 | Playing | Banner now docked under the score bar, stays there until the end | `+1` popup above hole, gold star sparkle | OBSERVED |
| 16–48 | Playing | Eats lamps, hydrants, people, manhole covers, one by one | Each item `+1`; size bar (yellow) under "Size 1" fills | OBSERVED |
| 32–34 | Playing | Hole drives over open water next to the sea wall | Hole and rim render over water | OBSERVED |
| 40–42 | Playing | Cars drive past on the road | Cars are moving traffic | OBSERVED |
| 48 | Playing | Hole under a building | Building becomes transparent | OBSERVED |
| 58 | Size-up | Score ~10 → "Size 2" | Hole radius larger, camera a bit higher | OBSERVED |
| 64 | Kill | Player swallows bot "Tygar" | "**KILL!**" with skull above hole; skull counter appears top-right | OBSERVED |
| 70 | Size-up | Size 3 at ~20 pts | — | OBSERVED |
| 78–84 | Playing | Eats cones, lamps | `+3` popup appears for some items (lamp/cone groups) | OBSERVED |
| 106–108 | Playing | Drives under tall buildings | Whole buildings fade transparent (pink/glass look) | OBSERVED |
| 112 | Size-up | Size 4 at ~59 pts | Gold "**Size 4**" text above hole + white glow ring around hole | OBSERVED |
| 114 | Kill | Second kill | "**DOUBLE KILL!**", row of 2 skulls, dark hole with big white skull inside | OBSERVED |
| 116 | Kill reward | — | `+10` popup | OBSERVED |
| 126–160 | Playing | Size 5–6, eats whole buildings floor by floor | Floors tilt and drop into hole one by one, each `+1` | OBSERVED |
| 132 / 134 | Kills | 3rd and 4th kills | "**TRIPLE KILL!**" (3 skulls), "**MULTI KILL!**" (4 skulls) | OBSERVED |
| 140 | Size-up | Size 6 | Gold "Size 6" + glow ring | OBSERVED |
| 164–176 | Size-up | Size 7 (~200 pts), Size 8 (~262 pts) | Camera zooms out further | OBSERVED |
| 190 | Kill | 5th kill | "Size 9" + "**MEGA KILL!**" | OBSERVED |
| 200–202 | Kill | 6th–7th kill | "**MONSTER KILL!**" (row of 7 skulls); `+20` popup | OBSERVED |
| 210 | Milestone | ~502/1000 | "**Halfway there!**" (white, magenta glow) | OBSERVED |
| 214 | Kill | 9 kills | "**RAMPAGE!**" + 9 skulls, Size 12 | OBSERVED |
| 216–246 | Playing | Size 12–15, eats skyscrapers & helipad tower; again over water | Huge objects tilt into hole | OBSERVED |
| 246 | Size-up | Size 15 | Gold "Size 15" + glow ring | OBSERVED |
| 248 | Kill | 10 kills | "**DOMINATION!**" + 10 skulls | OBSERVED |
| 250 | Milestone | ~864/1000 | "**Almost there!**" (gold) | OBSERVED |
| 252 | Kill | 11 kills | "**UNSTOPPABLE!**" + 11 skulls | OBSERVED |
| 262–264 | Playing | Size 16, 974/1000 | — | OBSERVED |
| 266 | Win | Score reached 1000 at 06:3x left | Result: "**Well Done!**", confetti, rewards (100 coins-like icon, 5 mushrooms), chest progress `1/4` | OBSERVED |

## 2. Core mechanics

| Mechanic | Finding | Tag |
|---|---|---|
| Control | Floating joystick: appears where the finger touches (white ring + white knob), hole moves in knob direction at constant speed | OBSERVED |
| Movement limits | Hole cannot leave the map; it can cross water near the shore | OBSERVED |
| Swallow rule | Only objects smaller than the hole fall in; bigger buildings stay solid and fade when the hole is under them | OBSERVED |
| Falling | Objects tip over the rim, tilt, slide in; stacked floors fall one by one | OBSERVED |
| Score | Nearly every object = `+1`; some `+3`; kill `+10`, bigger kill `+20` | OBSERVED (values), INFERRED (rule) |
| Growth | Size is independent from score: Size 2 at ~10 pts, 3 ~20, 4 ~59, 5 ~101, 6 ~134, 7 ~200, 8 ~262, 9 ~330, 10 ~410, 12 ~589, 13 ~625, 14 ~710, 15 ~795, 16 ~937 | OBSERVED (sample points) |
| Growth driver | Points per object stay ~+1 while the gap between sizes grows → growth uses a hidden XP weighted by object size | INFERRED |
| Kill rule | Bigger hole swallows a smaller one when it covers it | OBSERVED |
| Win | Reach the goal (1000) before the timer (10:00) ends | OBSERVED |
| Lose | Timer reaches 0 | INFERRED (not shown) |

## 3. Camera

- Perspective, tilted ~50° from horizontal, hole slightly below screen centre. OBSERVED
- Starts very close (Size 1 fills ~1/4 of screen width); distance grows with every size; smooth follow, no visible lag spikes. OBSERVED
- No camera clamp seen at the map edges (the sea is visible beyond). OBSERVED

## 4. UI/UX

- Top bar: level badge, clock icon + `mm:ss`, skull + kill count (from 1st kill), `SCORE` label, wide green progress bar with `x/goal` and a sparkle at the fill head when score increases. OBSERVED
- Goal banner: middle first (≈10 s), then docked under the progress bar for the whole match. OBSERVED
- Under every hole: name (bots), small yellow size-progress bar, `Size N`. OBSERVED
- `+N` popups float up from the hole. OBSERVED
- Colored triangles on the screen edge point to off-screen holes. OBSERVED
- Kill streak text with a row of skulls (one per kill). OBSERVED
- Milestones: "Halfway there!", "Almost there!". OBSERVED
- Win screen: "Well Done!", confetti, reward icons, chest progress. OBSERVED

## 5. Environment

- City blocks: roads with lane marks and crosswalks, sidewalks, parks with trees and benches, sea walls and open water on the borders. OBSERVED
- Small props: lamps, hydrants, trash cans, cones, benches, parking meters, people. OBSERVED
- Medium: cars, vans, taxis, police cars, buses, trees, billboards. OBSERVED
- Large: stacked 3–6 floor buildings, office towers, a cylindrical helipad tower, skyscrapers. OBSERVED
- Bright pastel palette, soft shadows. OBSERVED
