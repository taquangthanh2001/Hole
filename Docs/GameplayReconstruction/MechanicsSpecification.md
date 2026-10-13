# Mechanics Specification

All paths are under `Assets/_Game/Scripts/`.

## M1 Movement
- Input: `FloatingJoystick` (touch/mouse) or WASD/arrows in the Editor → `GameManager.TickPlaying` → `Hole.MoveInput`.
- Speed: `5.8 + 0.75 × radius` m/s (`Hole.MoveSpeed`), kinematic `Rigidbody.MovePosition` in FixedUpdate.
- Bounds: `MapRuntime.Clamp` (play rectangle) + `MapRuntime.IsOnGround` walk grid; at an edge the hole slides along it.

## M2 Swallow
1. `Hole.GrabEdibles` overlaps a sphere (radius + 2.5) on the OnGround layer every physics step.
2. An `Edible` qualifies when `Metric ≤ Capacity` (Capacity = 2r × 0.95) and its centre is within `r − 0.3 × min(Metric, r)`.
3. `Edible.StartFalling` → layer InHole (collides only with the hole's wall colliders), dynamic body.
4. For the first 0.3 s (`HoleManager.TipTime`) it is a free physics body that tips over the rim; if the hole leaves in that window it returns to the ground (or transfers to another hole that covers it).
5. Then `Edible.SinkStep` takes over: kinematic, slides to the hole centre, tips toward it and accelerates down (45 m/s²), so it is swallowed whole and never wedges on the rim. When its top is below the ground (or after 3 s) `Hole.Consume` adds score and XP and fires `OnAte`.
- Stacked pieces (`EdibleGroup`): when one piece starts falling, the rest wake up as physics bodies so buildings collapse.
- Support check (any map hierarchy): when a piece starts falling, `HoleManager.ReleaseStackAbove` finds every idle piece resting on it (and on those, recursively) and makes it a physics body, so upper floors, roofs and wall segments drop instead of floating.

## M3 Score vs growth
- `Edible.Score` ∈ {1, 2, 3} (thresholds `Edible.SmallScoreMetric = 4`, `LargeScoreMetric = 9`) → `Hole.Score` (goal, HUD, popups).
- `Edible.Points` = footprint^1.6 × 0.8 → `Hole.Xp` (growth only).
- `Hole.XpForLevel(n) = round(1.2(n−1)² + 3.5(n−1))`, `RadiusForLevel(n) = 0.9 + 0.31(n−1)`; the radius animates toward the target.

## M4 Hole vs hole
`HoleManager.ResolveHoleVsHole`: A kills B when A.level > B.level, A.r ≥ 1.08 × B.r and distance < A.r − 0.35 × B.r. Reward: score +10 (+20 if B is Size ≥ `Hole.BigKillSize` = 8), XP 10 + B.Xp/4.

## M5 Camera
`FollowCamera`: pitch 52°, distance 28 + 8 × radius (smoothed), follows the player hole.

## M6 Occluders
`OccluderFader` sphere-casts camera → player hole; any edible that is **too big to swallow** fades with its whole stack (floors, roof, props on top). Edible-sized objects stay solid.

## M7 Feedback
| Event | Feedback | Code |
|---|---|---|
| Eat | `+N` popup, swallow SFX | `GameManager.OnPlayerAte` → `WorldOverlay.Popup` |
| Size up | gold "Size N" above the hole, rim pulse + white flash, SFX | `GameManager` OnSizeUp → `HoleVisual.Flash` |
| Kill | kill name + skull row, skull icon in the victim's hole, counter, SFX | `GameManager.HandleKill` → `GameHUD.ShowKillStreak`, `WorldOverlay.IconPopup` |
| Eaten | "Eaten by X!", respawn countdown | `GameManager.HandleKill`, `GameHUD.SetRespawn` |
| 50% / 85% | "Halfway there!" / "Almost there!" | `GameManager.TickPlaying` |
| Start | goal banner big in the middle for 8 s, then docked under the bar | `GameHUD.ShowGoalHint` |

## M8 Flow
`GameManager` states: Boot → Home → Loading → Playing → Result. Win when score ≥ goal; lose when the timer ends. Win unlocks the next level and pays `CoinReward + 10 × kills`.
