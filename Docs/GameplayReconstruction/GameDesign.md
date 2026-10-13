# Game Design — Hole.io-style city eater

Source of truth: `Assets/-----.mp4` (see VideoAnalysis.md).

## Pillars
1. One-thumb control: a floating joystick drives a black hole across a city.
2. Swallow anything smaller than the hole; the hole grows; bigger things become edible.
3. Race the clock to a score goal while rival holes compete and can be eaten (or eat you).

## Loop
Home → Play level → (goal reached ⇒ **Well Done!** + rewards ⇒ next level) / (timer ends ⇒ **Time's Up!** ⇒ retry) → Home.

## Match rules
| Rule | Value | Tag |
|---|---|---|
| Goal | Per level (`LevelDef.Goal`), capped at 70% of the map's total score | PROPOSED (video level 2: 1000 on a much larger map) |
| Timer | Per level (`LevelDef.TimeLimit`, 100–180 s) | PROPOSED (video: 10:00; our maps are smaller) |
| Score per object | +1 (footprint < 4 m), +2 (< 9 m), +3 (larger) | INFERRED from popups |
| Kill reward | +10, or +20 when the victim is Size ≥ 8 | OBSERVED values, INFERRED threshold |
| Growth | Hidden XP = footprint^1.6 × 0.8 per object; size N needs 1.2(N−1)² + 3.5(N−1) XP | PROPOSED, tuned to the video's size pace |
| Swallow condition | Object footprint ≤ 2 × radius × 0.95 and its centre inside the hole | PROPOSED |
| Hole vs hole | Bigger level and ≥ 8% bigger radius, covering the smaller hole ⇒ kill, victim respawns after 3 s with 1/3 of its XP | PROPOSED |
| Milestones | 50% "Halfway there!", 85% "Almost there!" | OBSERVED |
| Kill names (by total kills) | 1 KILL!, 2 DOUBLE KILL!, 3 TRIPLE KILL!, 4 MULTI KILL!, 5 MEGA KILL!, 6–7 MONSTER KILL!, 8–9 RAMPAGE!, 10 DOMINATION!, 11+ UNSTOPPABLE! | OBSERVED |

## Levels
21 ripped city maps (`Assets/_Game/Data/Levels.asset`), difficulty slots rise with the index (bot count 2→7, bot skill 0.25→0.90, coin reward 40→200).

## Out of scope (no assets / meta systems in this project)
Ads, secondary currency (mushrooms), chest progression, skins.
