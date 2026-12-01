# Dựng một map hoàn chỉnh từ model nền và model item

Tài liệu này gom **mọi yêu cầu đã duyệt** khi làm Map 1 (Khu công nghiệp, 2026-11-10). Làm map mới thì đọc hết một lượt, làm đúng thứ tự mục 3, kiểm tra theo mục 4 rồi mới báo xong. Quy tắc chung về số lượng và độ dày vẫn theo `README_GenMap.md`.

Kết quả mẫu: scene `Assets/_Game/Levels/Generated/L_Map1_A.unity`, ảnh so sánh trong `Docs/LevelData/LayoutDemo/map01_khu_cong_nghiep/A_Natural/`.

## 0. Bản v3 của Excel (2026-11-12): 5 theme, mỗi theme 2 map

- Chỉ còn 5 theme: Map 2, 5, 8, 9, 10. Mỗi theme có 2 map: bản gốc (`Map 2`) và bản "a" (`Map 2a`) khác hình đảo, khác số lượng, **dùng chung model**.
  - Thư mục của bản "a": `map02a_beach_resort`. Trong `Assets/Art/map02a_…/background/` chỉ có nền `background_no_wall_02a.glb`; item và tường lấy từ `map02_…`.
  - Layout ở `LayoutDemo/map02a_…/A_Natural`, scene `L_Map2a_A`.
- **Item level là cỡ hố:** hố cỡ k ăn item cấp 1..k.
  - Cấp được nhảy (1, 2, 3, 4, 6, 8, 10, 15). `LevelGrowth` cho hố lớn qua từng cỡ 1..15; cỡ không có item mới chỉ to dần, tổng điểm để lên cỡ kế giữ như khi không nhảy.
  - `1.1` và `1.2` là 2 loại item cùng cấp 1. Loại 1.2 là người, xếp thành nhóm 3–4.
  - Model giữ tên file cũ (`L5_speedboat_02.glb`); cấp thật luôn đọc từ Excel.
- Các script đọc Excel qua `level_config.py`, theo tên cột, không theo vị trí. Xếp chỗ vẫn theo bậc 1..8 (thứ hạng của cấp).
- Một map v3:
  ```bash
  P=Docs/LevelData/ExcelMaps/tools
  python $P/make_people_models.py              # 5 model người cấp 1.2 (Codex vẽ 4 góc + Rodin), một lần cho cả 5 theme
  python $P/make_ground_new.py map02a_beach_resort   # Codex vẽ nền mới theo sheet "Khu vực" (hình đảo, đường, khu, điểm nhấn)
  bash $P/layout_map.sh map02a_beach_resort          # diện tích theo Excel, nền glb, xếp map
  python $P/ground_tiles_auto.py map02a_beach_resort
  # Unity: Temp/glb_map.txt = map02a_beach_resort, Build GLB Prefabs For Map From File; Temp/generated_request.txt = "2a A", Import From File
  ```
- Đưa vào game: `Tools/Hole Game/Levels/Use V3 Maps For Levels 1-30` (level 1–10 theo thứ tự 2, 2a, 5, 5a, 8, 8a, 9, 9a, 10, 10a; thời gian, bot, độ khó, xu lấy từ Excel).
- **Level 11–30 (2026-11-14):** mỗi theme thêm 4 đảo `b`–`e` (`map02b_beach_resort`…), dùng chung model của theme.
  - Số liệu copy nguyên dòng Excel: `b`, `d` lấy của `Map N`; `c`, `e` lấy của `Map Na`. Chỉ hình đảo và kiểu đường khác (sheet "Khu vực").
  - Thứ tự level: 11–20 là 2b, 2c, 5b, 5c, 8b, 8c, 9b, 9c, 10b, 10c; 21–30 là 2d, 2e, 5d, 5e, 8d, 8e, 9d, 9e, 10d, 10e.
  - Sửa số liệu một map thì sửa dòng của nó trong Excel, chạy lại `layout_map.sh`, import, rồi `excel_goals.py` và menu Use V3 Maps.
  - `Temp/glb_map.txt` và `Temp/generated_request.txt` nhận nhiều map, mỗi dòng một map.

## 1. Đầu vào cần có

| Thứ | Chỗ để | Yêu cầu |
|---|---|---|
| Model nền | `Assets/Art/<map>/background/background_no_wall.glb` | Tấm phẳng, **không có tường viền**, một ảnh texture phủ cả tấm (UV trải thẳng theo x/z) |
| Model tường | `Assets/Art/<map>/background/wall_straight.glb` | Một đoạn tường thẳng, chiều dài nằm theo trục x |
| Model item | `Assets/Art/<map>/items/L<level>_<tên>_01.glb` | Một model cho mỗi dòng trong Excel; tên file có cấp item |
| Nhà nhiều tầng | `Assets/Art/<map>/items/parts/` | Thân và mái tách rời để chồng tầng (như `warehouse_body` và `warehouse_roof`) |
| Số lượng | `Docs/LevelData/LevelConfig_800item_v2.xlsx` | Nguồn sự thật về số lượng, cấp, kích thước chân đế, cột "Di chuyển" |
| Ảnh demo | `Docs/LevelData/LayoutV5_Dense/map<NN>_demo.png` | Mẫu để xếp cho giống |

## 2. Yêu cầu bắt buộc (đều đã bị sửa ít nhất một lần, đừng làm lại sai)

### 2.1 Luật ăn
- **Hố cỡ k chỉ nuốt item cấp 1..k**, xét theo cấp, không xét theo kích thước (`LevelGrowth`, `ItemLevelTag`).
- Cỡ hố tính từ vật lớn nhất mỗi cấp; **tường không tính vào** cỡ hố (tên bắt đầu bằng `wall_`).

### 2.2 Số lượng
- Đúng từng loại như Excel. Xe chạy, tường, nhà kho thêm cho dày **không** làm lệch số của các loại có trong Excel.
- Vật có "Di chuyển = Có" mà cho chạy thì **lấy từ chính số Excel** (bãi đỗ hoặc cửa kho bớt đi đúng số đó).

### 2.2a Không giảm chất lượng (yêu cầu của anh, 2026-11-11)
- **Mọi map phải đẹp nhất, giống Map 1:** model giữ nguyên như Hyper3D xuất ra, không cắt số tam giác; ảnh màu 2048 cho cả item lẫn nền.
- Không tự hạ chất lượng để nhẹ máy. Nếu điện thoại chậm thì báo anh kèm số FPS đo được, anh quyết.
- **LOD (anh đồng ý 2026-11-13):** model gốc giữ nguyên và vẫn được vẽ khi to trên màn hình; khi nhỏ thì game vẽ bản nhẹ (khoảng 6000 rồi 1200 tam giác). Sau khi dựng model cho map mới, chạy `Tools/Hole Game/Levels/Build Model LODs` (tạo `<tên>_mesh_lod1/_lod2.asset` cạnh model, ghi bảng `Assets/Resources/ModelLods.asset`). Không chạy thì map vẫn chạy nhưng nặng (35 triệu tam giác/map, 5–14 triệu trên màn hình).
- **Mặt đất phải nét như Map 1:** luôn chạy bước làm nét mặt đất, không dùng thẳng ảnh nền AI.
  - Map 1: `ground_tiles.py`, shader `Hole/Ground Tiles`.
  - Map 2–9 và map mới: `ground_tiles_auto.py <map>`, shader `Hole/Ground Surfaces` (xem mục "Chạy gọn một map").

### 2.3 Nền
- **Nền phải nét ở mọi góc camera:** không dùng thẳng một ảnh 2048 cho cả đảo, vì như vậy chỉ khoảng 6 điểm ảnh một mét. Chạy `ground_tiles.py`, shader `Hole/Ground Tiles` sẽ vẽ từng loại mặt (đường, bê tông bãi, gạch sân, lề, cỏ, vạch trắng, vạch vàng).
- **Mép theo khuôn, không nguệch ngoạc:**
  - Đoạn gần thẳng dài trên 3 m kẻ thẳng hẳn; đoạn cong làm thành cung mượt; góc bo tròn.
  - Vỉa hè là **một dải rộng đều** dọc mép đường; bồn cỏ và sân có viền lề đều khoảng 40 cm.
  - Vạch kẻ có độ dày đều; vạch đứt giữa đường là các hình chữ nhật giống hệt nhau.
  - Mỗi vùng một màu đều, vân lặp chỉ rất nhẹ.
- **Chấm nâu (chỗ trồng cây) trên ảnh nền phải được xoá** khỏi texture (`clean_ground_dots.py`), và **mỗi chấm phải có một cây** đứng đúng chỗ.
- Nền xoay 180° cho khớp hướng camera của demo (`groundYaw = 180`).

### 2.4 Biển và tường
- Mọi map là **đảo giữa biển** (material `Water_CityRevised`), không có gờ kè tím của level cũ.
- **Tường bám theo viền của chính model nền** (đọc từ file glb), không lấy theo ảnh. Cạnh dài trên 15 m kẻ thành **một đường thẳng tuyệt đối**; chỗ bo góc giữ mọi đỉnh của model.
- Tường gồm từng đoạn rời, **dài vừa miệng hố cỡ 1** (khoảng 1,9 m), nối khít nhau (mỗi đoạn kéo dài thêm 4%), đứng lùi vào trong mép đảo 0,6 m.
- **Chỉ chiều dài bị cắt ngắn:** chiều cao và độ dày giữ như đoạn 6 m (`width = 6`, importer phóng to không đều). Phóng to đều cả ba chiều thì tường bị lùn, anh đã chê.
- Tường là item cấp 1, hố cỡ 1 nuốt được, không tính vào Excel.

### 2.5 Nhà
- Nhà kho đặt trên các ô sân có vạch cửa, **cửa quay về phía dải vạch**. Ô sân đọc tay trên ảnh nền.
- Nhà máy đặt trên các sân lớn không có vạch cửa.
- **Không nhà nào chìa ra đường:** cách mép đường ít nhất 1 m. Chạm đường thì dịch ra quãng ngắn nhất; không có chỗ thì thu nhỏ.
- Không nhà nào đè chấm cây, đè bãi xe hay sân container.
- Nhà kho thêm trên sân trống (để dày như demo) cũng theo đủ các luật trên.

### 2.6 Xe đỗ, container
- **Xe tải chỉ đỗ trong bãi có vạch**, mỗi vạch một xe, không đỗ trên đường. Cả thân xe nằm trên đất, cách tường 2 m và cách mép đường 1,5 m.
- **Container chỉ nằm trong sân lưới vàng**, xếp hàng gọn, chia đều các sân, không đứng lẻ.
- Khung bãi và khung sân **đọc tay theo vạch thật trên ảnh nền** (dò tự động bắt nhầm). Khung lệch là xe và container tràn ra ngoài.

### 2.7 Đường thông thoáng, gờ giảm tốc
- Đường giữ trống, **ít gờ**: chỉ khoảng 5 chỗ trên đường. Mỗi chỗ là một vạch kín ngang đường (các gờ nối liền), cách đều nhau, cách ngã ba ít nhất 30 m.
- Số gờ còn lại xếp thành **hàng ngắn 3–4 gờ cắt ngang lối đi** giữa nhà, bãi và sân, các hàng cách nhau ít nhất 16 m, nằm ngang hoặc dọc theo nhà.

### 2.8 Người, xe nâng
- **Không ai đứng trên đường hoặc sát mép đường** (chừa trống 3 m hai bên).
- Xe nâng: 2 xe ở mỗi cửa kho, quay đầu vào cửa; phần còn lại dọc các sân container.
- Công nhân đứng **nhóm 3–4 người** quay vào nhau: ở cửa kho, quanh nhà máy, cạnh bãi xe, cạnh sân container.

### 2.9 Xe chạy
- Xe tải rộng gần bằng đường nên **chạy một chiều quanh vòng đường khép kín**, theo đường tim đường.
- Mỗi nhánh đường cụt có một xe nâng chạy tới cuối nhánh rồi quay lại, dừng cách ngã ba 14 m.
- **Đầu xe đi trước:** với model của Map 1, xe tải và xe nâng cần quay thêm 180° (`DRIVE_YAW`). Map mới phải kiểm tra lại bằng ảnh chụp.
- Xe chỉ dừng nhường xe khác và nhường hố ăn được nó; xe cán qua gờ; bị chắn quá 2,5 giây thì quay đầu.

## 2b. Từ ảnh tới model 3D (làm trước mục 3)

Thứ tự: ảnh model 4 góc → model 3D → xếp map. Map 2 làm theo cách này (2026-11-10).

```bash
P=Docs/LevelData/ExcelMaps/tools; M=map02_beach_resort
# Khóa Hyper3D Rodin để ngoài dự án (không commit): HYPER3D_KEY_FILE trỏ tới file chứa khóa. Mỗi model 0,5 credit.
export HYPER3D_KEY_FILE=<file khóa>
# 1. Item: mỗi ảnh 4 góc (Docs/LevelData/Models/<map>/L<k>_<tên>.png) -> Assets/Art/<map>/items/L<k>_<tên>.glb
python $P/rodin_3d.py Docs/LevelData/Models/$M/L1_seashell_02.png Assets/Art/$M/items/L1_seashell_02.glb
# 2. Item L7 chia tầng: prompt thân + mái, tạo 2 ảnh bằng Codex (đính kèm ảnh L7), rồi 2 model vào items/parts/
python $P/parts_prompts.py Docs/LevelData/Models/$M/L7_beach_cafe_02.png
codex exec --skip-git-repo-check "$(cat .../parts/prompts/beach_cafe_02_body.txt)" --image Docs/LevelData/Models/$M/L7_beach_cafe_02.png
python $P/rodin_3d.py .../parts/beach_cafe_02_body.png Assets/Art/$M/items/parts/beach_cafe_02_body.glb   # và _roof
# 3. Tường: cắt đoạn thẳng (2 góc nhìn) từ background/wall.png, rồi rodin_3d.py --views 2 -> background/wall_straight_<nn>.glb
# 4. Nền: Codex vẽ lại background_no_wall.png thành ảnh nhìn thẳng từ trên xuống, nước một màu xanh (prompt: background/ground_top_prompt.txt)
python $P/make_ground_glb.py Docs/LevelData/MapAssets/$M/background/ground_top.png Assets/Art/$M/background/background_no_wall_<nn>.glb --area 26000
```

- **Tên model phải khác nhau giữa các map** (game tìm prefab theo tên trong mọi `Assets/Art/*/Built/`): tường `wall_straight_<nn>`, nền `background_no_wall_<nn>`.
- Thân và mái `<tên>_body` + `<tên>_roof` tự ghép thành `<tên>`, gồm 3 tầng thân và 1 mái; hố ăn từng tầng.
  - Khi dựng level, khoảng một nửa số nhà 3 tầng còn 2 tầng (chọn theo id của item, dựng lại vẫn giống nhau).
  - Số tầng riêng: bảng `StackFloors` trong `GlbModelBuilder.cs` (vòng ngựa gỗ Map 10: 1 tầng).
  - Thân có móng ở đáy (móng đá nhà gỗ Map 8): bảng `UpperFloorBaseCut`, các tầng trên bỏ phần móng để khít, không hở.
  - Tầng quá cao: bảng `BodyHeightScale` (tháp canh Map 9: 0,6).
- Item chia tầng (2026-11-11): Map 3 và Map 9 chia tháp canh L6 (tháp Map 9 hình trụ tròn: prompt phần thân/mái phải ghi rõ ROUND/CYLINDER, nếu không Codex vẽ hộp vuông); đền L7 Map 3 và bồn phun nước L7 Map 9 là model nguyên khối.
- Model nhiều phần, mỗi phần là một vật ăn riêng (`Neon_parts_floor`, component `ModelPart`):
  - Map 6: xe thang + máy bay `airplane_06` (máy bay cấp 8, dài tối đa 1,6 lần xe, cửa máy bay ở đầu thang). Khi import level, xe thang nào cũng có máy bay, thang chĩa vào cửa máy bay. Cặp xe + máy bay thu còn 75% kích thước layout. Xe giữ chỗ cũ nếu máy bay vừa (có thể xoay 90°), nếu không cả cặp dời tới chỗ trống gần nhất (tối đa 120 m). Máy bay không đè xe thang, tháp, nhà ga, tường, máy bay khác. Đồ nhỏ cấp ≤5 nằm dưới thì dời ra chỗ trống gần nhất (số lượng item giữ nguyên). Chi tiết từng xe ghi ở `Temp/plane_park.txt`;
  - Map 10: khung vòng đu quay `ferris_frame_10` + 8 cabin `ferris_cabin_red_10`/`_teal_10` (cấp 3), khung đổ thì cabin rơi xuống.
  - Model phần nằm ở `items/parts/`, ảnh và prompt ở `Docs/LevelData/Models/<map>/parts/`.
- Xem nhanh một prefab đã dựng: ghi đường dẫn prefab (và góc nhìn) vào `Temp/prefab_shot.txt`, chạy `Tools/Hole Dev/Render Prefab From File`, ảnh ở `Temp/prefab_shot.png`.
- Sau khi dựng prefab, chạy `Reimport Prefabs For Map From File` rồi mới dựng level, nếu không level báo `MISSING MESH`.
- Dựng prefab: ghi tên map vào `Temp/glb_map.txt`, chạy `Tools/Hole Game/Models/Build GLB Prefabs For Map From File`. Dựng đủ chất lượng (mục 2.2a): giữ nguyên số tam giác, ảnh màu 2048. Nếu import báo `MISSING MESH`, chạy `Reimport Prefabs For Map From File`.
- Map không có đường (bãi biển, công viên…) xếp bằng `layout_zones.py <map>`, luật từng map ở bảng `MAPS` đầu file: lô nhà, ô vàng, lối đi, bãi cát. Đồ nhỏ cấp 1–2 được phóng to (vỏ sò 0,3 m → 1,4 m), vì nhỏ quá thì hố cỡ 1 không nhìn thấy.
- Chơi thử: ghi `map02` vào `Temp/test_map.txt`, chạy `Tools/Hole Dev/Generated Levels/Test Map From File As The Only Level`.

### Chạy gọn một map (Map 3–9 làm theo cách này, 2026-11-11)

```bash
export HYPER3D_KEY_FILE=<file khóa> PYTHONPATH=Temp/pylib; P=Docs/LevelData/ExcelMaps/tools
python $P/make_map_models.py map03_dao_nui_lua      # mọi model: tường, thân và mái L7 (Codex), nền nhìn từ trên (Codex), item (Rodin)
bash $P/layout_map.sh map03_dao_nui_lua             # nền theo diện tích Excel, dò khu vực, xếp map (layout_auto.py)
python $P/ground_tiles_auto.py map03_dao_nui_lua    # nền nét (sau khi có background_no_wall_<nn>.glb)
# Unity: ghi tên map vào Temp/glb_map.txt, chạy Tools/Hole Game/Models/Build GLB Prefabs For Map From File
```

- **`ground_tiles_auto.py`** (2026-11-11) tự chia ảnh nền thành tối đa 8 mặt theo màu (vùng lớn nhất là nền, các vùng khác và các đường viền mảnh vẽ đè lên):
  - vùng: mép làm mượt rồi kẻ thẳng đoạn dài, góc bo tròn;
  - đường viền: mỗi mảnh kẻ lại thẳng như vùng; mảnh nào kẻ sai (diện tích lệch quá 25%) thì giữ bản làm mượt, tránh mảng tam giác lạ;
  - mỗi mặt có một ảnh khoảng cách (SDF) nên mép nét ở mọi mức zoom; vân hạt rất nhẹ, chỉ chỗ ảnh vẽ gạch rõ (lối đi Map 2) mới có vân gạch lát.
- Xem `Assets/Art/<map>/background/Source~/ground_tiles_check.png` (trái: ảnh gốc, phải: bản vẽ lại) trước khi dựng.
- Builder tự đổi vật liệu nền sang `Hole/Ground Surfaces` khi có `GroundTiles/surfaces.json`. Đổi độ mạnh vân hay màu thì chạy lại script rồi dựng lại map (khoảng 25 giây một map).

- **`layout_auto.py`** đọc số lượng và cỡ từ Excel, tự tách lối đi và các lô theo màu, rồi đặt theo cấp: L8 giữa lô rộng nhất, L7 và L6 thành khối quanh L8, L5 thành hàng trong lô còn lại, L4 và L3 thành nhóm dọc mép, L1 và L2 rải thành cụm.
- **Máy nhận sai lối đi** thì chỉ màu lô: `--block-rgb r,g,b`. Lô dính vào vòng cỏ ven mép thì thêm `--edge 9`. Thiếu chỗ cho nhà lớn thì tăng diện tích: `AREA=52000 bash layout_map.sh …`.
- Tham số đã dùng:

  | Map | Tham số |
  |---|---|
  | 4 | `--block-rgb 254,222,166` |
  | 5 | `--block-rgb 140,210,20 --edge 9` |
  | 6 | `--block-at 400,400` |
  | 7 | `AREA=52000 … --block-rgb 129,208,2` |
  | 9 | `AREA=56000` |
  | 3, 8, 10 | mặc định |
- **Item level 15 giữ cỡ gốc** (Excel Items, cột D: khách sạn 25, sở thú 23, tòa thị chính 24, lâu đài 30, vòng đu quay 28). Không thu nhỏ để vừa map: hố cỡ 15 tự nới theo item (`LevelGrowth`), còn map thì nới diện tích.
- **Diện tích khi đổi cỡ item**: diện tích cũ + 1,3 × phần diện tích chân đế tăng thêm. Sau khi xếp, so log `placed {...}` với số lượng trong Excel. Thiếu item nào thì tăng diện tích ×1,1 rồi xếp lại, tối đa 4 lần. Diện tích đã dùng (2026-11-17), làm tròn:

  | Map | Diện tích |
  |---|---|
  | 2, 2b, 2d | 47.700, 52.500, 52.500 |
  | 2c | 62.900 |
  | 8 / 8b | 46.000 / 41.800 |
  | 9, 9a, 9b | 79.300, 82.800, 79.300 |
  | 10 | 50.800 |
- Tường `wall_straight_<nn>` được builder tự xoay cho chiều dài nằm theo trục x (Map 10 xuất ra theo trục z).
- Đưa các map vào game: `Tools/Hole Game/Levels/Use New Maps For Levels 1-10` (level 1–10 = Map 1–10, giữ chế độ, thời gian, bot và thưởng của từng vị trí), rồi `File/Save Project` để Build Settings được ghi ra.
- L7 không có tường hay mái (như bồn phun nước Map 9) (Map 10: vòng quay ngựa gỗ, thân là một tầng sàn có ngựa, mái là mái che) thì viết prompt riêng vào `parts/prompts/<tên>_body.txt` và `_roof.txt` trước khi chạy; script sẽ giữ nguyên prompt đã có.

## 2c. Bố cục theo kế hoạch (anh duyệt trên Map 10, 2026-12-01)

Bố cục rải ngẫu nhiên bị chê "bừa bãi, thiếu khoa học". Mọi map từ nay xếp theo kế hoạch như Map 10 (`ExcelMaps/tools/layout_park.py`, scene `L_Map10_A`). Mỗi theme viết luật riêng theo cùng khung dưới đây (Map 10 là công viên: vòng quay, đu quay, xe điện đụng, quầy, xe đồ ăn).

**Khung bố cục, theo thứ tự xếp:**
1. **Lối đi để trống:** vật lớn chỉ đứng trong các lô (khối đất giữa các lối đi).
2. **Điểm nhấn (cấp cao nhất):** chia cho các lô theo diện tích, rải đều trong lô (k-means đất trống). Lô nào cũng có điểm nhấn.
3. **Cụm quanh điểm nhấn:** vật cấp kế đứng thành quảng trường, vật phụ đứng vòng quanh, quay vào trong (ví dụ: đu quay + 2–3 ngựa).
4. **Vật cùng loại đứng thành nhóm hình học:** sân 2×4, dãy 4 dọc mép lối đi, đôi dọc mép. Không đứng lẻ.
5. **Đồ nhỏ (cấp 1.1 / 1.2 / 2) chỉ theo mẫu, không rải cụm ngẫu nhiên:**
   - **1.1:** đoạn 3 cái cách 2,4 m chạy giữa **mọi** lối đi. Khoảng hở được tính để phủ đều cả mạng lối đi. Đây là vệt cho hố cỡ 1 ăn theo.
   - **1.2 (người):** xếp hàng thẳng ở cửa vào trò chơi (8 ở điểm nhấn, 5 ở cụm), một người trước mỗi quầy.
   - **2:** hai đầu mỗi đôi xe/quầy nhỏ (bỏng ngô – xe – xe – bỏng ngô).
   - **Số còn lại:** khối 3×4 rồi 2×3, thẳng theo cạnh lô, ưu tiên giữa map, các khối giãn cách nhau.
   - Mọi món trong một mẫu xoay **cùng một hướng**.
6. **Hướng:** vật có mặt trước (vòng quay, quầy) quay về camera (Y≈220, xem `GeneratedLevelImporter.FacingYaw`). Vật dài nằm dọc lối đi.
7. **Chỗ xuất phát:** trên lối đi có nhiều đồ nhỏ nhất trong 14 m, không có vật lớn trong 10 m. Bot giãn ra xa.

**Lưu ý kỹ thuật (đã sai một lần):**
- `footprint()` xoay theo -yaw như game: muốn cạnh dài nằm theo hướng ảnh `deg` thì dùng `along(deg)`, không dùng `deg`.
- Kích thước trong bảng `FOOT` phải đo trong game (`Tools/Hole Dev/Dump Item Points`, dòng `side`/`frame`), không lấy từ file model.
- Toạ độ numpy phải ép `float` trước khi ghi json, nếu không file bị cắt ngang.

**Các bước:**
```bash
P=Docs/LevelData/ExcelMaps/tools
ZONES_OUT=Temp/park_zones.npz LEVEL_XLSX=Docs/LevelData/LevelConfig_trang5.xlsx python $P/layout_auto.py <map>   # chỉ ghi vùng đất/lối đi/lô
LEVEL_XLSX=Docs/LevelData/LevelConfig_trang5.xlsx python $P/layout_park.py <map> --check-only Temp/plan.png       # xem sơ đồ trước
LEVEL_XLSX=Docs/LevelData/LevelConfig_trang5.xlsx python $P/layout_park.py <map>                                  # ghi unity_level.json + layout_park.png
# Unity (đang không Play): Temp/generated_request.txt = "<số map> A", Tools/Hole Dev/Generated Levels/Import From File
```

**Kiểm tra trước khi báo xong:**
- Báo cáo import ghi "counts match".
- Trong Play, `Dump Item Points` ghi `overlapping pairs ...: 0`.
- Chụp ảnh từ hướng camera game: đồ nhỏ thành hàng/khối, lối đi có vệt 1.1, điểm nhấn quay mặt về camera.

## 3. Các bước (đúng thứ tự)

```bash
P=Docs/LevelData/ExcelMaps/tools
# 1. Ảnh nền nhìn từ trên xuống + kích thước model -> Temp/ground_top.png, Temp/ground_top.json
python $P/make_ground_top.py Assets/Art/<map>/background/background_no_wall.glb
# 2. Dò đất, đường, ô sân -> Temp/ground_land.png, ground_road.png, ground_slots.json, ground_slots.png (xem lại ảnh này)
python $P/detect_ground.py
# 3. Xoá chấm cây khỏi texture, ghi chỗ trồng cây -> background/Source~/background_no_wall_albedo.png, Temp/tree_spots.json
python $P/clean_ground_dots.py
# 4. Nền nét -> background/GroundTiles/ (+ Source~/ground_tiles_check.png để xem)
python $P/ground_tiles.py
# 5. Bố cục -> LayoutDemo/<map>/A_Natural/unity_level.json + layout_on_ground.png (xem lại ảnh này)
python $P/layout_from_ground.py
```

6. Unity: `Tools/Hole Game/Models/Build Map 1 GLB Prefabs (Full Detail)`. Nếu báo `MISSING MESH` thì chạy `Reimport Map 1 Prefabs`.
7. Unity: `Tools/Hole Game/Generated Levels/Import All (Variant A)`. Báo cáo phải có "counts match" và "every model has its mesh".
8. Chơi thử: `Tools/Hole Dev/Generated Levels/Test Map 1 As The Only Level`, rồi `Tools/Hole Dev/Play From Loading`.
9. Trước khi commit: `Tools/Hole Dev/Generated Levels/Restore All Levels` (đang Play thì Build Settings không trả về được, phải thoát Play trước).

**Phải đọc tay cho từng map** (đầu file `layout_from_ground.py`, toạ độ điểm ảnh trên `Temp/ground_top.png`):
- `FACTORIES`: tâm các sân nhà máy.
- `PADS`: tâm và bề rộng các ô sân nhà kho.
- `STALLS`: các bãi đỗ xe tải, kèm hướng vạch `'h'` hoặc `'v'`.
- `YARDS`: các sân lưới vàng.

Vẽ ảnh nền có lưới toạ độ để đọc. Đọc xong chạy lại bước 5 và xem `layout_on_ground.png`; ảnh này vẽ đúng hướng và kích thước thật của từng vật.

## 4. Kiểm tra trước khi báo xong

- **Số liệu:**
  - Bước 5 in đủ số từng loại như Excel.
  - "tree spots N trees on spots N": chấm nào cũng có cây.
  - "trucks in stalls" đủ.
  - Không có dòng "warehouse … smaller" hay "factory … NO clear spot" mà chưa xem lại.
- **Ảnh toàn cảnh:** `Tools/Hole Dev/Capture Map Overview`, đang Play mới chụp được.
- **Ảnh trong game:**
  - Bật tab Game trước khi chụp (`Window/General/Game`). Không bật thì công cụ trả lại **ảnh cũ**.
  - Dùng `Temp/generated_teleport.txt` cùng menu `Teleport Player From File` để tới từng chỗ.
  - Chụp ít nhất: chỗ xuất phát, một góc bờ tường, một đoạn đường có xe chạy, một bãi xe, một khu nhà kho.
- **Hố cỡ 1 ăn tường:** cho hố chạy dọc tường, rồi `Dump Eaten`: số `wall_straight` bị ăn phải lớn hơn 0.
- **Xe chạy:** `Tools/Hole Dev/Generated Levels/Dump Movers` vài lần trong khoảng 1 phút. Không xe nào đứng yên mãi; nếu có, cột "blocked by" cho biết vật chắn.
- **FPS:** khoảng 60 trên PC. Ghi lại nếu số vật tăng mạnh (tường đoạn ngắn làm Map 1 lên khoảng 1.470 vật).

## 5. Việc còn mở khi làm map khác

- Công cụ đang **viết cứng cho Map 1**:
  - `ArtRoot` trong `GlbModelBuilder.cs`.
  - Tên menu "Build Map 1…" và "Test Map 1…".
  - Đường dẫn mặc định trong các script Python.
  - Thư mục đầu ra `LayoutDemo/map01_khu_cong_nghiep` trong `layout_from_ground.py`.

  Làm map 2 thì việc đầu tiên là đưa các chỗ này thành tham số theo tên map.
- Ngưỡng màu khi dò đường, cỏ, lề, vạch, chấm cây đang chỉnh theo bảng màu Map 1. Map có màu khác thì kiểm tra lại bằng `ground_slots.png` và `ground_tiles_check.png` trước khi đi tiếp.
- Các loại item riêng của map (tên model, cấp, `SIZES`, luật đặt) nằm trong `layout_from_ground.py`. Map khác loại (khu dân cư, cảng…) cần luật đặt riêng cho từng loại, nhưng vẫn theo các nguyên tắc ở mục 2: nhà không chạm đường, xe trong bãi, đồ nhỏ thành nhóm, đường thông thoáng.
