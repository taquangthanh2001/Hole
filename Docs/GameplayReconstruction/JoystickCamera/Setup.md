# Joystick and camera: setup

## Scripts

| Script | Job |
|---|---|
| `Scripts/UI/MobileJoystick.cs` | Fixed, Floating or Dynamic stick on the full-screen `JoystickArea` image. Replaces `FloatingJoystick` (same `.meta`, so the scene link holds). |
| `Scripts/Hole/HoleMovementController.cs` | Stick to ground direction relative to the camera, speed and ramp tuning. Added at runtime by `GameManager`. `Hole` still moves its kinematic Rigidbody in `FixedUpdate` with interpolation. |
| `Scripts/Core/HoleCameraController.cs` | Fixed pitch and yaw, follow, zoom by size, shake, shadow distance. Replaces `FollowCamera` (same `.meta`). |
| `Scripts/UI/GameplayCalibrationPanel.cs` | Live sliders. Editor and development builds only. |
| `Scripts/UI/GameplayDebugOverlay.cs` | Live numbers. Editor and development builds only. |
| `Editor/ReferenceControlsSetup.cs` | Writes the measured values into the Game scene. |

Cinemachine is installed, but the project's own camera already handles shake, zoom by size and shadow distance, so it stays a custom controller.

## Apply the values

`Tools/Hole Game/Apply Reference Controls` opens `Assets/_Game/Scenes/Game.unity`, sets the joystick sprites and sizes, the joystick fields, the camera fields and the camera's field of view, then saves the scene. It changes nothing else. Afterwards the values are ordinary Inspector values on `HUD/JoystickArea` and `Main Camera`.

## Tune while playing

Press Play in the Editor, or run a development build.

- **F2** or the **TUNE** button: sliders for joystick, movement and camera. **Print values to the console** logs the current set. Changes end when Play stops, so copy the good ones to the Inspector.
- **F3** or the **DEBUG** button: stick vector, hole speed and position, hole on screen, camera position, tracking error, pitch, yaw, field of view.

Release builds contain neither panel.

## Update order

Stick events arrive through the EventSystem. `GameManager` turns them into `Hole.MoveInput` in `Update`. `Hole` moves in `FixedUpdate`. `HoleCameraController` reads the interpolated transform in `LateUpdate`.

## Measuring again

`Tools/Hole Dev/Movement Probe` drives the hole with scripted input at size 1 and size 8 and writes `Temp/movement_probe.txt` and `.csv`. `Tools/Hole Dev/Stick Event From File` sends finger events from `Temp/dev_stick.txt` (`down x y`, `drag x y`, `up`, in screen fractions). `Tools/Hole Dev/Dump View` writes the hole's screen position to `Temp/dev_view.txt`.

## Going back

The earlier camera values were pitch 52, yaw 0, field of view 42, base distance 26, distance per radius 14, follow time constant 0.125 s, look-ahead 0.45 s. Set `Yaw` to 0 for a straight-on map. `Hole.SpeedScale` of 1 restores the earlier speed.
