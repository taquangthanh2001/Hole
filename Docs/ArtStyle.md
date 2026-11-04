# Art style — Glossy Toy Casual 3D

Quy chuẩn hình ảnh của game. Mọi ảnh gen mới (Codex `$imagegen`) và mọi màn UI mới phải theo đúng file này.
Ảnh mẫu tham chiếu: `Assets/Templates/` (3 ảnh chụp game mẫu: HUD, Home, Settings).

## Áp dụng trong project

| Phần | Ở đâu |
|---|---|
| Bộ ảnh UI (khung kem viền xanh, dải tiêu đề, nút xanh lá / cyan / kem / đỏ, ô đếm, thanh tiến trình, nút tròn, ô bật/tắt) | `Assets/Art/Generated/UI/` — nạp vào `GameArt` bằng **Tools/Hole Game/Setup Game Art** (9-slice đặt sẵn) |
| Font Lilita One (OFL) | `Assets/Art/Fonts/` — tạo font TMP và gắn cho mọi chữ bằng **Tools/Hole Game/Setup UI Font** |
| Chữ trắng viền navy + bóng đổ | `UIKit.Text(..., outline > 0)` (UI dựng bằng code) và `LilitaOne SDF Outlined.mat` (chữ trong scene) |
| Chữ nâu trên nền kem | `UIKit.TextBrown` (#946039), `outline = 0` |
| Popup chuẩn (khung kem + dải tiêu đề xanh) | `UIKit.Popup(...)` |

Khi gen ảnh bằng Codex: dán **prompt ngắn** ở cuối file vào đầu prompt, kèm `--image` các ảnh trong `Assets/Templates/`, nền trong suốt.

---

## MASTER ART STYLE PROMPT — GLOSSY TOY CASUAL 3D

Create game artwork in a **premium, polished, colorful 3D casual mobile game style**, combining **stylized toy-like 3D environments** with **glossy, chunky, cartoon-inspired 2D UI art**.

### 1. Overall Art Direction

- Friendly, playful, colorful, charming, and highly polished casual mobile game aesthetic.
- Toy-like miniature world with soft, rounded, exaggerated proportions.
- Clean, approachable visual language, suitable for mainstream mobile casual games.
- Bright, vibrant, visually satisfying appearance.
- Strong readability with clear silhouettes and simple shapes.
- Consistent art direction across environments, characters, icons, buttons, and panels.
- Avoid realistic rendering, flat minimalism, overly detailed textures, or complex visual noise.

### 2. 3D Environment Art

- Stylized low-to-mid-poly 3D models with smooth beveled edges.
- Miniature diorama aesthetic, resembling colorful plastic toys.
- Simplified architectural details and exaggerated object proportions.
- Soft pastel materials with subtle gradients.
- Smooth, clean surfaces with minimal texture noise.
- Soft ambient occlusion and gentle directional lighting.
- Subtle contact shadows to enhance volume and depth.
- Bright, cheerful atmosphere with soft color transitions.
- Slightly exaggerated perspective and isometric-inspired presentation when appropriate.
- Objects should look solid, rounded, and tactile.

### 3. UI Art Style

**Glossy Cartoon / Candy Casual / Soft Skeuomorphic UI**

- Large rounded shapes with thick, smooth borders.
- Chunky, inflated, three-dimensional button appearance.
- Glossy plastic-like materials.
- Strong vertical gradients with brighter upper surfaces.
- Darker lower edges to simulate physical thickness.
- Layered outlines and subtle bevel highlights.
- Soft but noticeable drop shadows beneath buttons and panels.
- Colorful, high-saturation interactive elements.
- Cream-colored popup bodies with bold blue headers.
- Buttons and panels should feel like polished, molded plastic toys.
- Avoid flat UI, thin outlines, sharp corners, glassmorphism, and realistic metallic materials.

### 4. Color Palette

| Vai trò | Màu |
|---|---|
| Primary Blue | `#477DFA` |
| Dark Blue Outline | `#20245C` |
| Cyan | `#05CBF1` |
| CTA Green | `#04DC06` |
| Highlight Lime | `#89F000` |
| Warm Cream | `#F6D8A0` |
| Panel Ivory | `#FFF0CF` |
| Warm Brown Text | `#946039` |

- Vibrant, saturated colors for UI components.
- Softer pastel colors for 3D environments.
- Bright highlights contrasted with darker outlines.
- Use smooth color gradients instead of flat solid fills for glossy elements.
- Maintain clear visual separation between foreground UI and background environments.

### 5. Typography Art Style

**Primary Font: Lilita One** — **Secondary Font: Fredoka Bold / SemiBold**

- Bold, heavy, rounded sans-serif typography.
- Wide, friendly letterforms with soft corners.
- Playful, chunky cartoon lettering.
- White text fills for primary headings and buttons.
- Thick dark-blue outlines around important text.
- Subtle downward offset shadows to create a raised, dimensional appearance.
- Warm brown text on cream-colored secondary buttons and panels.
- Strong visual weight, clear silhouettes, and high contrast.
- Avoid thin, condensed, elegant, serif, or futuristic typography.

Typography effects: white face `#FFFFFF`, dark navy outline `#20245C`, deep shadow `#11194D`, slight downward text extrusion, smooth anti-aliased edges.

### 6. Icon Art Style

- Chunky, playful cartoon icons.
- Bold silhouettes and rounded geometry.
- Glossy or semi-glossy plastic appearance.
- Thick blue or dark-purple outlines.
- Soft bevel highlights.
- Subtle dimensional extrusion.
- Bright, saturated colors.
- Minimal internal details.
- Consistent volume, lighting, and outline thickness.
- Icons should visually match the button and typography style.

### 7. Lighting & Materials

- Soft studio-like lighting.
- Bright ambient illumination.
- Gentle directional highlights.
- Smooth plastic-like materials with subtle specular reflections.
- Soft shadows with controlled contrast.
- Rounded bevels that catch highlights naturally.
- Subtle ambient occlusion for depth.
- No harsh realistic reflections or highly detailed surface imperfections.

### 8. Visual Quality Target

- High-quality, production-ready casual mobile game artwork.
- Clean and polished presentation.
- Soft, dimensional, glossy, toy-like appearance.
- Strong consistency between all visual elements.
- Appealing, colorful, playful, and professional.
- Maintain the visual charm of premium stylized mobile arcade and puzzle games.

### 9. Negative Style Constraints

Avoid: flat minimalist UI; realistic or photorealistic rendering; sharp geometric corners; thin typography; thin line icons; dark or gritty atmosphere; excessive texture details; heavy grain or noise; metallic industrial surfaces; overly complex patterns; anime or hand-painted fantasy art styles; inconsistent outlines; excessively strong bloom; washed-out or desaturated UI colors.

### 10. Core Style Identity

**Premium Stylized 3D Casual Mobile Game + Glossy Cartoon UI + Chunky Rounded Typography + Vibrant Candy Colors + Soft Toy-like Materials + Playful 3D Depth.**

All generated artwork must preserve this visual identity consistently.

---

## Prompt ngắn (dán vào đầu prompt Codex)

```
Premium polished casual mobile game art style, stylized toy-like 3D aesthetics, soft low-poly rounded geometry, miniature diorama appearance, smooth beveled edges, colorful pastel environments, glossy chunky cartoon UI, candy-like plastic buttons, thick dark-blue outlines, vibrant blue cyan and lime-green gradients, cream-colored panels, soft dimensional extrusion, subtle bevel highlights, playful rounded typography resembling Lilita One and Fredoka Bold, bold white lettering with dark navy outlines and soft drop shadows, chunky colorful 2.5D icons, soft ambient lighting, gentle ambient occlusion, clean surfaces, strong silhouettes, bright cheerful atmosphere, consistent polished professional mobile game art direction. Avoid flat design, photorealism, sharp corners, thin fonts, thin outlines, excessive texture noise, and harsh shadows.
```
