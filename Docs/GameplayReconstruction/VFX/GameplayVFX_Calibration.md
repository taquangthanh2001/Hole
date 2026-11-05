# Gameplay feedback: calibration

Edit `Assets/_Game/Resources/GameplayVFXProfile.asset` in the Inspector, or use the F4 panel while playing. In the Editor, panel changes to the asset stay after Play.

## Measured fall times

Seconds from the start of a fall until the object is gone, player's hole, Editor, autopilot. Read them with F4 or `Tools/Hole Dev/Dump Fall Times` (`Temp/fall_times.txt`).

| Class | Target | Median | 90th percentile | Samples |
|---|---|---|---|---|
| Small | 0.12 to 0.25 | 0.24 | 0.28 | 14 |
| Medium | 0.3 to 0.6 | 0.48 | 0.68 | 48 |
| Vehicle | 0.5 to 0.9 | 0.56 | 0.66 | 8 |
| Building | 0.9 to 1.7 | 1.34 | 1.54 | 16 |

An earlier run with 31 building samples gave a median of 1.44 s. Falls also end after 3 s at most.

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
