# Gameplay feedback: setup

Nothing to wire: `GameManager` adds the runtime parts. `Tools/Hole Game/Create VFX Profile` created `Assets/_Game/Resources/GameplayVFXProfile.asset`. Without the asset the defaults in code apply.

## Where each requested part lives

The project already had most of these systems, so they were extended instead of duplicated.

| Requested | Lives in | Change |
|---|---|---|
| `GameplayIntroCameraController` | New | Fly-in. Scales `HoleCameraController` distance and pitch, so no camera handoff is needed. |
| `GameplayVFXProfile` | New | All values. |
| `GameplayVFXDebugPanel` | New | Sliders and measured fall times. F4 or the VFX button. Editor and development builds only. |
| `SwallowProfile` | New, `Map/SwallowProfile.cs` | One per object class. |
| `SwallowEventDispatcher` | New, same file | Started, completed, size up, gameplay started. |
| `SwallowableObject` | `Edible` | `SwallowKind`, profile-driven `SinkStep`. |
| `SwallowAnimationController` | `HoleManager.ResolveFalling` + `Edible` | Rim time per class. Concurrent falls already worked. |
| Masking and occlusion below ground | `HoleMask` stencil, `HoleInterior` | Unchanged. |
| `HoleVisualController` | `HoleVisual`, `HoleSkinRim` | Size-up punch on the look only. Skins unchanged. |
| `HoleSizeUpVFXController` | `SizeUpGlow`, `WorldOverlay.SizeUp`, `HoleVisual.Flash` | Timing from the profile. |
| `FloatingScoreManager` | `WorldOverlay.Popup` | Pooled already. Pop, eased rise, fade from the profile. |
| `MultiSwallowFeedbackController` | `GameManager.OnPlayerSwallowed` | Combo popup off by default, bonus points stay. |
| `HUDFeedbackController` | `GameHUD` | HUD fades in at match start. |
| `CameraOcclusionController` | `OccluderFader` | Alpha, fade and restore from the profile. |
| Direction arrow | `Hole/HoleDirectionArrow.cs` | New. An arrowhead with a hollow back on the ground outside the rim, shaped after `Assets/Templates/Screenshot 2026-11-05 174144.png`, in the hole's colour, growing with the hole. |

## Flow

PLAY on a new match: Home fades, the view rises and flies in, then `StartMatch`. CONTINUE skips the intro. RETRY and NEXT: the fly-in starts behind the level wipe as it opens. The clock, HUD and movement begin when the fly-in ends.

## Camera shake

`Feedback.CameraShake` is off by default, including kills and being swallowed. Turning it on restores them. Vibration does not depend on it.
