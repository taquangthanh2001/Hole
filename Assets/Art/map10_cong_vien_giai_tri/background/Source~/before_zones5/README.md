# Nền Map 10 cũ (trước khi chia 5 khu, 2026-12-02)

Folder này giữ bản nền hồng công viên, có bố cục theo Trang tính 5 bản 2 (commit 0061b0fb).
Unity bỏ qua các folder có đuôi `~`, nên những file ở đây không ảnh hưởng gì tới game.

| File | Chép đè vào |
|---|---|
| `background_no_wall_10.glb` | `Assets/Art/map10_cong_vien_giai_tri/background/` |
| `background_no_wall_10_albedo.png` | `Assets/Art/map10_cong_vien_giai_tri/Built/background_no_wall_10/` |
| `GroundTiles/*` | `Assets/Art/map10_cong_vien_giai_tri/background/GroundTiles/` |
| `unity_level_sheet5v2.json` (đổi tên thành `unity_level.json`) | `Docs/LevelData/LayoutDemo/map10_cong_vien_giai_tri/A_Natural/` |

## Dùng lại nền cũ

1. Chép các file như bảng trên. Nếu chỉ muốn đổi nền mà giữ bố cục 5 khu thì bỏ qua file `.json`. Nhưng vật sẽ không khớp với lối đi của nền cũ.
2. Mở Unity, ghi `map10_cong_vien_giai_tri` vào `Temp/glb_map.txt`, rồi chạy menu `Tools/Hole Game/Models/Refresh Ground For Map From File`.
3. Ghi `10 A` vào `Temp/generated_request.txt`, rồi chạy menu `Tools/Hole Dev/Generated Levels/Import From File`.

Cách khác: lấy lại cả level từ git bằng lệnh `git checkout 0061b0fb -- <các file trên> Assets/_Game/Levels/Generated/L_Map10_A.unity`.
