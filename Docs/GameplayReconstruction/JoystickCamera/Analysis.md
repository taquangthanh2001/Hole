# Joystick and camera: reference analysis

Reference: `gameplay.mp4` (576x1280, 21.9 fps, 10.8 s, hole size 3 to 4, 21 of 237 frames are duplicates). Zoom by size comes from the longer `Assets/-----.mp4` (266 s, size 1 to 16). Measured frame by frame with OpenCV: hole ellipse, knob, ring, median ground feature flow. Pixel values are scaled to a 1080-wide screen.

## 1. Directly observed

| Item | Measurement |
|---|---|
| Ring radius | 149 px (145 to 153) |
| Knob radius | 74 px, about half the ring |
| Knob travel | Stays on the ring while running: median 1.00 x radius, up to 1.10 |
| Ring position while dragging | Moves with the finger, from (0.33, 0.59) to (0.73, 0.88) of the screen, x from the left, y from the top |
| Stick after release | Knob centred, ring at (0.50, 0.75), stays visible |
| Hole at rest | (0.50, 0.51) of the screen, y from the top |
| Hole while running | x 0.454 to 0.547, y 0.475 to 0.530, returns to rest when stopped |
| Roll | 0: vertical edges meet at x = 288 of 576 |
| Road directions | Near 40 and 130 degrees on screen in all frames, so yaw does not change with the stick |
| Hole outline | Height over width 0.73 to 0.76 |
| Vertical vanishing point | 712 px below the centre at 1280 height. Median of 9 samples from only 3 to 5 lines each |
| Stopping | Ground flow reaches zero within 2 to 3 frames of release, about 100 ms |
| Ground speed on screen | Steady stretches 0.35 to 0.50 screen widths a second. The long video stays 0.30 to 0.42 from size 4 to 16 |
| Hole width against screen | Size 3: 0.40, size 4: 0.42. Long video: about 0.18 at size 1, 0.39 at size 3, 0.41 at size 4 to 6, 0.45 to 0.51 at size 7 and above |

Hole width means the dark inside, not the rim.

## 2. Inferred

- **Dynamic joystick:** the ring is pulled by the finger. The video does not show whether a touch-down jumps the ring to the finger, because no slow touch-down appears.
- **Constant speed past the dead zone:** speed at 0.5 to 0.7 of the travel (405 px/s, 14 frames) is no lower than at full travel. Thin evidence.
- **Screen-relative direction:** ground motion follows the knob, median difference 6 degrees, with a wide spread (-9 to 23).
- **Perspective camera:** vertical edges converge.
- **Pitch about 49 degrees:** from the hole's outline, near the screen centre where perspective distorts it least.
- **Vertical field of view about 75 degrees:** from the vanishing point and that pitch. Depends on few lines.
- **Yaw about 40 degrees:** from road directions, assuming the maps' streets run along the world axes.
- **Camera lags, no look-ahead:** hole offset grows with speed in the direction of travel, about 0.06 to 0.08 s (correlation 0.77 and 0.71). This is close to a follow time constant of 0.07 s.
- **No camera dead zone:** the hole returns to its rest point after stopping.
- **Zoom follows size:** the hole's share of the screen changes slowly while its size grows.

## 3. Unknown

- Touch-down behaviour of the ring, and where the stick may be touched.
- Dead zone size and the low end of the speed curve: the video has no frames with a short drag.
- Acceleration time: direction delay peaks broadly between 46 and 137 ms, and duplicate frames and input latency blur it.
- The reference game's world scale and hole radius per size.

## 4. Values used

All are estimates from the items above.

| Value | Used | Basis |
|---|---|---|
| Joystick mode | Dynamic, visible at rest at (0.5, 0.25 from the bottom) | Observed, touch-down inferred |
| Radius, knob | 149, disc radius 74 | Observed |
| Dead zone | 0.08 | Requested start value, not measured |
| Analog | Off | Inferred |
| Pitch, yaw, field of view | 49, 40, 75 | Inferred |
| Screen target | (0.5, 0.49 from the bottom) | Observed |
| Follow damping | 0.07 s | Inferred, replaces the requested start value of 0.20 s |
| Camera dead zone, look-ahead | 0, 0 | Inferred, replaces the requested start value of 0.12 |
| Base distance, per radius | 12.8, 6.9 | Keeps the earlier visible street width at the wider field of view |
| Speed scale | 0.85 of the earlier speed, all holes | Fitted to about 0.42 screen widths a second |
| Accel, stop, turn | 0.10, 0.07, 0.10 s | Near the observed stop, accel not measurable |
| Shadow distance | 2.4 x camera distance, at most 70 | Not from the video: frame budget of a Redmi Note 12 |

## 5. Validation in the Editor

| Check | Reference | Game |
|---|---|---|
| Hole at rest | (0.50, 0.49 from the bottom) | (0.500, 0.490) |
| Hole offset while running | Up to 4.7% of the width | 3.2 to 3.9% |
| Screen speed | About 0.42 widths/s | 0.48 at size 1, 0.41 at size 8 |
| Stop | About 100 ms | About 100 ms, slides 0.29 to 0.48 m |
| 90 degree turn | Not measurable | 149 ms |
| Reverse | Not measurable | 217 to 232 ms |
| Stick events | | Drag right moves along the camera's right. Dragging past the ring pulls it. Release returns it to rest and stops the hole. Sent as pointer events by a test tool, not a real finger |

Not tested: a real finger on a phone, frame rate on a phone, Fixed and Floating modes.

## 6. Remaining differences

- **Hole share of the screen.** Reference 0.42 at size 4, game about 0.20. The game's hole is small against its props (a car is about 1.15 hole widths at size 4, about 0.5 in the reference), so matching the hole's share would also double the car's. The street scale was kept instead. `BaseDistance` and `DistancePerRadius` change this.
- **Frame cost.** The wider view shows more of the map. With the shadow limit, triangles peak at 672k (level 7, 16 and 1 measured, size up to 18), under the phone's roughly 750k budget. Draw batches are 650 to 1030 with a big hole, much higher than the earlier camera, and their cost on the phone is not measured.
- **Shadows.** Beyond 70 m no shadows are drawn, which can show at the top of the screen with a big hole.
- **Occlusion.** At this view, towers the hole can already swallow can cover it. The fader only fades objects too big to swallow.
- **Speed for bots.** The 0.85 scale also slows bots, so match pacing changes a little.
