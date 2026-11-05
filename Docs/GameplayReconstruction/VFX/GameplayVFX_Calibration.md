# Gameplay feedback: calibration

Edit `Assets/_Game/Resources/GameplayVFXProfile.asset` in the Inspector, or use the F4 panel while playing. In the Editor, panel changes to the asset stay after Play.

## Measured fall times

Seconds from the start of a fall until the object is gone, player's hole, Editor, autopilot. Read them with F4 or `Tools/Hole Dev/Dump Fall Times` (`Temp/fall_times.txt`).

| Class | Before | Now, median | Now, 90th percentile | Samples |
|---|---|---|---|---|
| Small | 0.24 | 0.14 | 0.14 | 3 |
| Medium | 0.48 | 0.34 | 0.36 | 18 |
| Vehicle | 0.56 | 0.30 | 0.30 | 6 |
| Building | 1.34 | 0.62 | 0.68 | 33 |

The owner asked for falls about twice as fast as the first version, so these sit below the brief's starting ranges on purpose. The medium class moved between 0.24 and 0.34 across runs, depending on what the autopilot ate. Samples for small objects and vehicles are few. Falls also end after 3 s at most.

## What to change

| You see | Change |
|---|---|
| A class falls too fast or slow | Its `Acceleration`, then `TipSeconds` |
| Objects snap to the middle | Lower `Centering` |
| Buildings barely tip | Raise `TipSpeed` and `MaxTipAngle` |
| Intro too long | `FlySeconds`, `HoldSeconds`, `RiseSeconds` |
| Intro stutters on a phone | Lower `Intro.DistanceScale` |
| Size-up pop too strong | `SizeUp.Punch` |
| Score popups crowd the hole | `Score.LifeSeconds`, `Score.Rise` |
| See-through buildings too faint | `Occlusion.Alpha` |

## Not validated

- Phone frame rate during the intro. The Editor number taken for it is not reliable.
- Side-by-side timing per frame against the video. Timing was compared through measured values and sampled frames.
- Real touch input in this flow.
