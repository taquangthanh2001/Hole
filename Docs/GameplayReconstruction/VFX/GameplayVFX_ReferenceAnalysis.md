# Gameplay feedback: reference analysis

Reference: `Assets/Templates/gameplay.mp4` (576x1280, 18.6 fps, 69.7 s). The low frame rate limits timing precision to about 50 ms, and the clip's compression hides fine detail. Frames were sampled for three windows: 1.6 to 8.25 s, 27.2 to 29.3 s and 47.8 to 53.1 s. Hole width was measured on every frame. The other windows in the brief were only seen in single frames.

This work matches motion and timing. It keeps the project's own look: its hole skins, HUD, font and English text.

## Confirmed visible

| Event | Observed |
|---|---|
| Intro | Aerial view at 1.95 s, steep angle, holes as tiny dots. Almost still until about 2.3 s. Comes down until about 4.4 s, slowing at the end. |
| HUD | Objective banner on top during the intro, gone by 5.45 s. HUD fades in at about 5.8 to 6.15 s. The clock starts then. |
| Size up, 27.4 to 28.2 s | Hole look grows quickly, widest about 0.2 to 0.3 s in, about 1.28x in frames, then settles back by about 28.1 s. |
| Size-up text | Warm "size" text above the hole for about 0.55 to 0.7 s, rising and fading. |
| Size-up glow | Pale cream glow around the rim, about 27.75 to 28.1 s. Sparkles. Arrows rising behind the text. |
| Score | "+1" in white near the hole, several overlapping during fast swallowing. |
| Buildings, 48 to 53 s | Floors separate, each tips and drops on its own. A floor takes around 1 s. No visible screen shake. |
| Combo | No combo banner in the sampled frames. |
| Direction | Small triangle beside the rim, pointing along the motion. |

## Inferred

- Fly-in about 2.1 s with an in-out ease.
- Aerial distance about 6x gameplay: hole width about 0.03 of the screen against 0.19. The game uses 4x, see below.
- Aerial pitch about 18 degrees steeper than gameplay, judged by eye.
- Parts below ground are hidden by a mask: objects are cut off at the opening.

## Unknown

- Exact fall curves per object: objects overlap and the frame rate is low.
- Whether input works during the intro.
- Whether the hole's real swallow size pops with its look.
- Reference windows 34 to 43 s and 65 to 70 s were not studied frame by frame.

## Differences kept on purpose

- Hole rim, HUD, objective banner art, text style and language stay the project's own.
- Aerial distance is 4x instead of about 6x, to draw less of the map on a weak phone. Not measured on a phone.
- The game has a Home screen, so from Home the view rises first, then flies in. After a level wipe it starts at the aerial view.
