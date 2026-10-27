# Thay đổi về map so với bản gốc (cập nhật 2026-10-27)

Ghi lại mọi thứ đã sửa liên quan đến map, model và nước, để khi quay lại biết bản mới khác bản cũ ở đâu và cách đưa về như cũ.
Chưa commit tại thời điểm viết.

## 1. Level 1 đang chạy bản copy dùng model Neon

| | Bản cũ | Bản mới |
|---|---|---|
| `Levels.asset` → Level 1 `SceneName` | `S_Diego_City001` | `S_Diego_City001_Neon` |
| Scene gốc `Assets/Scenes/Maps/S_Diego_City001.unity` | | **Không đụng tới**, còn nguyên |
| Scene test | | `S_Diego_City001_Neon.unity` (Neon), `S_Diego_City001_Kenney.unity` (Kenney). Cả hai đã được thêm vào Build Settings |

**Trả Level 1 về map gốc:** `Tools/Hole Game/Model Test/Restore Level 1 Original`.
**Dựng lại bản test:** `Tools/Hole Game/Model Test/Build Level 1 With Neon Models` (hoặc `... Kenney Models`). Lệnh này copy lại scene gốc, nên mọi chỉnh tay trong scene copy sẽ mất.

### Cách swap hoạt động (`Assets/_Game/Editor/ModelSwap.cs`, trước đây tên là `KenneySwap.cs`)
- Swap theo tiền tố tên object (Rigidbody) trong map gốc. Mỗi object **giữ nguyên GameObject, Rigidbody và vị trí**. Chỉ phần hình bị thay, rồi collider được dựng lại thành một BoxCollider bao quanh mesh mới.
- Kích thước: model được fit vào khung cũ.
  - Mặc định co theo nền. Cột, cây thì co theo chiều cao (`FitHeight`). Hàng rào thì kéo giãn từng trục (`Stretch`).
  - Mỗi rule có thêm hệ số `Scale` (cột đèn Neon = 0.7).
  - Nhà: gộp cả tầng và mái chồng lên nhau thành **một** model. Chiều cao không vượt quá chồng tầng cũ (lần đầu nhà bị cao gấp ~2.5 lần nên phải thêm giới hạn này; giới hạn áp dụng cho cả Kenney).
- Bộ Neon đã thay 224 object:

| Neon | Thay cho |
|---|---|
| 5 loại nhà | 10 toà nhà, gộp 27 mảnh tầng/mái |
| xe cảnh sát, sedan, taxi, van | 23 xe |
| ghế, đèn, cọc chắn, thùng rác, trụ cứu hoả, xe hotdog | 98 đồ |
| cây sồi, cây thông, bụi cây, chậu hoa | 93 cây và chậu hoa |

- **Giữ đồ gốc** (bộ Neon chưa có model tương ứng): thùng giấy, ghế gấp, hàng rào, bờ giậu, tường gạch, xích đu, cầu trượt, đài phun nước, biển quảng cáo.
- **Nhân vật giữ đồ gốc**: nhân vật trong map dùng VAT animation. Nhân vật Neon chưa rig và nặng 16k tam giác mỗi con.

## 2. Bộ model Neon Toytown

- **Vị trí:** `Assets/Art/NeonToytown/`. Ban đầu nằm trong `Assets/Resources/NeonToytown_Unity` và đã được chuyển ra, vì mọi thứ trong Resources đều bị đóng vào build (+22MB).
- **Import settings** (`Assets/_Game/Editor/NeonImportSettings.cs`, menu `Tools/Hole Game/Model Test/Optimize Neon Imports`):
  - Không import material, animation, camera hay đèn. Mesh nén mức Medium.
  - Texture tối đa 512px, nén ASTC 6x6 trên Android.
  - Settings này được áp riêng từng file, không dùng AssetPostprocessor (dùng AssetPostprocessor sẽ reimport toàn bộ model của project).
- **Material:** mỗi model có một material trong `Assets/Art/NeonToytown/Materials/`. Material dùng shader `Hole/Master Shader` với texture `<tên>_albedo.png`, nên vẫn có bóng đổ, có fade khi che hole và toon shading giống phần còn lại.
- **Chưa xử lý:**
  - **Tam giác cao.** Level 1 Neon có 250–417k tam giác trên màn hình, trong khi map gốc khoảng 114k. Cần giảm poly (UnityMeshSimplifier, hoặc gen lại model ít poly hơn).
  - Dải neon chưa phát sáng (mới chỉ là màu trong texture).

## 3. Nước biển: viết lại shader

- **Bản cũ:** `Assets/Shader/Hole_Water.shader` là shader "dựng tạm" của công cụ rip (shader gốc bị mất). Nó chỉ tô một màu xanh phẳng với gợn sin nhẹ và bỏ qua màu cùng texture của material.
- **Bản mới** (cùng tên shader `Hole/Water`, giữ nguyên tên property nên material cũ vẫn dùng được):
  - `Color1` là màu nước nông, `Color2` là màu nước sâu, `Color3` là màu bọt.
  - Texture `water_masks.png`: kênh R là đường vân mạng lưới, G là noise chậm, B là noise mịn. Vân được bẻ cong bằng noise để trông như ánh sáng khúc xạ.
  - Có viền bọt sát bờ, sóng bọt chạy vào bờ, đốm lấp lánh ngoài khơi và nhận bóng đổ.
  - Property mới: `_CausticScale` (0.07), `_CausticStrength` (0.45), `_FlowSpeed` (1).
  - Màu khai báo kiểu `Vector` như bản gốc. Project chạy ở color space Gamma.
- **Khoảng cách tới bờ:** `Assets/_Game/Scripts/Map/WaterShore.cs` dựng một texture khoảng cách tới đất (1 ô = 1m, tới 12m) lúc load map, từ lưới mặt đất của `MapRuntime` (có tính cả đảo). Texture này được đặt global: `_ShoreTex`, `_ShoreRect`, `_ShoreEnabled`. Cách này không cần bật depth texture nên rẻ trên mobile. `GameManager.LoadLevelMap` gọi `WaterShore.Apply` / `Clear`.
- **`MapRuntime`:** thêm `LandCells`, `LandWidth`, `LandHeight`, `LandMin`. Đây là bản sao của lưới đất **trước khi** bỏ các đảo, chỉ dùng cho bờ biển. Lưới đi lại của hole vẫn như cũ.
- **Áp dụng cho:** 15/21 level dùng material `Water_CityRevised` hoặc `Water_Level_Templates`. Riêng `S_Aleksandr_UFO_NEW` dùng shader nước khác và chưa được sửa.
- **Đã test:** M_BeachPlease (Level 11) đẹp.
  - Ở Level 1, biển trông tối vì nằm ngoài vùng chơi; game gốc cố ý phủ tối vùng ngoài khu chơi, đây không phải lỗi.
  - Bờ biển được tính theo khung bao các mảng đất, nên với bờ xéo hoặc cong viền bọt có thể hơi vuông.

## 4. Thay đổi hiển thị và hiệu năng ảnh hưởng mọi map

- **`RenderCuller`** (gắn lên camera): vật đứng yên nhỏ dưới 3px thì ẩn renderer, dưới 16px thì tắt bóng. Logic và vật lý không bị ảnh hưởng. Có thể bật/tắt bằng nút CULL trên overlay perf.
- **`FollowCamera.MaxShadowDistance = 130`** (trước là 220).
- **`PerfMonitor`:** overlay hiệu năng và file `perf_log.csv`. **Phải đổi `PerfMonitor.Show = false` trước khi phát hành.**
- **Thanh kinh nghiệm dưới hole** (`WorldOverlay.cs`): thay sprite cũ (bị méo thành hình xì gà) bằng thanh bo tròn 120×16 vẽ bằng code, màu theo hole.

## 5. Tool hỗ trợ test

- **`Assets/_Game/Editor/DevCommandFile.cs`:** dùng khi MCP mất kết nối. Ghi lệnh vào `Temp/dev_cmd.txt` (`play`, `stop`, `menu <đường dẫn menu>`), kết quả được ghi ra `Temp/dev_cmd_log.txt`.
- **`ModelSwapAutoRun.cs`:** nếu có file `Temp/neon_build.txt` hoặc `Temp/kenney_build.txt` thì tự chạy bản build tương ứng sau khi compile xong.
- **`DevPlayTools`:** thêm menu `Dump Overlay`.

## Danh sách file

- **Mới:**
  - `Scripts/Map/WaterShore.cs`, `Scripts/Hole/RenderCuller.cs`, `Scripts/Core/PerfMonitor.cs`
  - `Editor/ModelSwap.cs`, `Editor/ModelSwapAutoRun.cs`, `Editor/NeonImportSettings.cs`, `Editor/DevCommandFile.cs`
  - `Assets/Art/NeonToytown/**`
  - `Assets/Scenes/Maps/S_Diego_City001_Neon.unity`
- **Sửa:**
  - `Assets/Shader/Hole_Water.shader`
  - `Scripts/Map/MapRuntime.cs`, `Scripts/Core/GameManager.cs`, `Scripts/Core/FollowCamera.cs`, `Scripts/UI/WorldOverlay.cs`
  - `Editor/DevPlayTools.cs`
  - `Data/Levels.asset` (Level 1 → Neon)
  - `ProjectSettings` (`enableFrameTimingStats: 1`)
- **Đổi tên:** `Editor/KenneySwap*.cs` → `Editor/ModelSwap*.cs`. Menu cũ `Kenney Test/...` giờ là `Model Test/...`.
