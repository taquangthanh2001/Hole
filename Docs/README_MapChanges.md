# Thay đổi về map so với bản gốc (cập nhật 2026-10-27)

Ghi lại mọi thứ đã sửa liên quan đến map, model và nước, để khi quay lại biết bản mới khác bản cũ ở đâu và cách đưa về như cũ.
Chưa commit tại thời điểm viết.

## Dọn item trên map: đồng bộ, hợp lí, không rắc linh tinh (2026-11-02)

- Kiểm tra Level 1 qua 24 góc chụp và bảng thống kê "Dump Edible Census". Bảng này cho biết loại item, nguồn (map gốc hay đồ rắc thêm) và loại nền dưới item.
- Lỗi tìm thấy:
  - Khoảng 800 item rắc thêm thành ô lưới trên vỉa hè và giữa đường (thùng rác, ghế, xe).
  - Trụ cứu hỏa và cọc chắn đứng giữa đường.
  - Xe đậu trên vỉa hè và bãi cỏ.
  - Ghế bị tường biển đâm xuyên.
  - Nhà và chung cư lẫn lộn trong cùng một khu.
  - Ghế, chậu thu nhỏ xíu do thay cho ghế, bàn nhỏ của map gốc.
- Sửa ở `MapRuntime`:
  - Đọc loại nền từ tên tile: đường, vỉa hè, công viên, bãi đỗ, sân thể thao (`KindAt`).
  - `HideStrayProps` ẩn đồ đường phố nằm trên đường, bãi đỗ hoặc sân thể thao, và xe đậu (không chạy) trên vỉa hè, cỏ hoặc sân.
  - `FillEmptyGround` chỉ rắc trong công viên, mỗi chỗ một hàng ngắn 2–3 bụi cây, chậu hoa hoặc cây cùng loại. Không rắc thùng rác, ghế, xe hay người nữa.
  - `FillWithBuildings` chọn mẫu nhà theo căn gần nhất, để nhà thêm vào hợp với khu.
- Sửa ở `WaterShore`: tường biển không chạy xuyên qua nhà, và ẩn đồ nhỏ nằm ngay trên đường tường.
- Sửa ở `ModelSwap`:
  - Mỗi khu 30 m chỉ một loại nhà: nhà thấp, chung cư (2 phần), cửa hàng + cafe, hoặc văn phòng.
  - Bỏ đồ trang trí bị thu nhỏ dưới 0,55 lần (`MinPropScale`).
  - Khoảng cách tối thiểu: thùng rác 8 m, trụ cứu hỏa 15 m, cọc chắn 12 m.
- Kết quả Level 1:
  - Ẩn 29 đồ đặt sai chỗ, công viên có 52 cây, bụi, chậu hoa rắc thêm.
  - Item thường (không tính tầng nhà) giảm từ khoảng 1.700 xuống khoảng 550.
  - 60 FPS.
- Đã build lại cả 53 level. Level 7, 20, 43 chạy khoảng 60 FPS, không lỗi.

## Nhà ghép từ model tầng, tường biển ăn được (2026-10-30)

- Model mới:
  - `Buildings/apartment_floor` và `Buildings/office_floor`: mỗi model là một tầng 7×7×2,5 m.
  - `Props/seawall`: một đoạn tường dài 2 m.
  - Họa sĩ để nhầm vào `Optimized`, đã chuyển về đúng thư mục. Ba bản FBX nhiều material để lẫn ở đó được cất vào `Temp/kit_loose`.
- `ModelSwap`:
  - `Theme.Stacks` thay apartment và office bằng một chồng tầng.
  - Số tầng tính từ chiều cao nhà gốc, từ 2 đến 8 tầng.
  - Mỗi tầng xoay ngẫu nhiên một góc 90°.
  - Nhà được đặt tên `Neon_apartment_floor` hoặc `Neon_office_floor`, các tầng con tên `Floor0..N`.
- `BuildingSlicer`:
  - Nhà dạng chồng tầng được tách thành từng tầng, không cắt mesh nữa.
  - Mỗi tầng là một vật ăn được, giữ cơ chế cũ: ăn tầng dưới thì cả chồng sụp.
  - Nhà không phải dạng chồng tầng vẫn cắt như trước.
- `WaterShore`:
  - Dọc mọi đoạn bờ thẳng dài từ 1,5 m trở lên, dựng các đoạn tường biển trên gờ kè, mỗi đoạn là một vật ăn được.
  - Đoạn tường được kéo giãn nhẹ để nối khít nhau. Ở góc bờ, trụ đầu tường của hai cạnh gặp nhau.
  - Ăn tường xong hố vẫn ra biển như cũ.
  - Mesh và material lấy từ `GameArt.SeaWallMesh` và `GameArt.SeaWallMaterial`. Hai trường này được gán ở bước chuẩn bị Neon (menu Assign Neon Sea Wall).
- `NeonOptimizeMeshes`:
  - Có giới hạn tam giác riêng cho từng model và menu "Optimize New Neon Meshes" chỉ tối ưu model mới.
  - Kết quả chưa đạt mục tiêu: apartment_floor còn khoảng 4.100 tam giác, office_floor khoảng 2.400, seawall khoảng 2.200.
- Kết quả:
  - Level 1: 78 nhà thành 519 tầng, 548 đoạn tường biển, 60 FPS trong editor.
  - Đã build lại cả 53 level.
- Cách bỏ: xóa `Stacks` trong theme Neon, để `GameArt.SeaWallMesh` trống, rồi build lại các level Neon.

## Chỉ chia tầng cho apartment và office (2026-10-29)

- `Edible.IsBuilding` dựa vào tên model Neon (`Neon_apartment`, `Neon_office`, `Neon_house`, `Neon_cafe`, `Neon_shop`, `Neon_gas_station`), không dựa vào tên nhóm cha nữa. Trước đây cây và ghế nằm trong nhóm `Buildings` của map cũng bị coi là nhà và bị chia tầng.
- `BuildingSlicer` chỉ chia tầng cho apartment và office. House, cafe, shop, gas station bị ăn nguyên căn.
- Level 1: số nhà bị chia tầng giảm từ 165 xuống 82.
- Bước tiếp theo: thay phần tự cắt tầng bằng bộ model tầng rời (tầng trệt, tầng giữa, mái) do họa sĩ làm. Tường biển sẽ là các mảng nối nhau, hố ăn được và ăn xong vẫn ra biển như cũ.

## Bố cục map gọn lại: đèn, cây, cây xăng, khu nhà, tầng nhà (2026-10-29)

- `ModelSwap` (Neon):
  - Mỗi khu 30×30 m dùng một kiểu nhà: nhà ở (house + apartment), cửa hàng (shop + cafe) hoặc trung tâm (office + apartment). Không còn cảnh trộn lẫn mọi kiểu.
  - Cây xăng không còn nằm trong bộ nhà ngẫu nhiên. Chỉ vật gốc có tên gas station, petrol hoặc fuel mới thành cây xăng.
  - Xóa coin và gem của bản gốc. Trước đây chúng bị đổi thành các hàng trụ cứu hỏa và cọc chắn nằm ngang đường.
  - Đồ cùng loại đặt quá gần nhau thì bị bỏ bớt (`NeonSpacing`):
    - Đèn: cách nhau 10 m.
    - Trụ cứu hỏa: 6 m.
    - Chậu hoa: 6 m.
    - Cọc chắn: 5 m.
    - Thùng rác: 4 m.
    - Cây: 4 m.
    - Bụi cây: 3 m.
  - Level 1 bị bỏ khoảng 680 vật.
- `MapRuntime`:
  - Nhà rải thêm bỏ qua cây xăng và được xếp thành dãy 2–4 căn cùng mẫu, cách nhau 1,2 m.
  - Cụm đồ rải thêm không lấy đèn, cột, trụ cứu hỏa, cây, biển báo, cọc chắn.
- Các tầng của một toà nhà dùng chung kích thước của tầng nhỏ nhất, nên ăn được tầng 1 thì ăn được các tầng còn lại.
- `OccluderFader` không làm mờ toà nhà đang sụp, tức là sau khi tầng dưới đã bị ăn.

## 53 level theo map của bản gốc, toàn bộ model Neon (2026-10-29)

- Map Level 1 cũ (`S_Diego_City001`, ~105×100 m) là map nhỏ, bản gốc chỉ dùng trong danh sách thử nghiệm. Level của bản gốc là thành phố ~250×310 m.
- `Data/Levels.asset`: 53 level, xếp theo thứ tự danh sách `AB_AssetPack30` của bản gốc (Big City, City Blocks, Pyramid Scheme, Harbour Town, Beach Please…). Tiếp theo là 3 thành phố lớn (Mega/Giga/Train City, 250–400 m), rồi các map M/L đã có, cuối cùng là các map S nhỏ.
  - Độ khó tăng theo vị trí: bot 2 → 8, độ khôn 0.25 → 0.85, xu thưởng 40 → 200. Chế độ chơi lặp theo nhịp Classic, Classic, Solo, Classic, Battle. Back Alley vẫn là map đêm.
- Map mới import (`Assets/Scenes/Levels/Original/`, 18 map) lấy từ thư mục bản gốc `Assets/HoleIO_Levels_Models~` (đã thêm `~` để Unity bỏ qua).
  - Bản rip khác nên GUID khác. Mesh, material và texture được nối sang asset cùng tên trong project. MonoBehaviour và Animator bị bỏ (giống các map `Surge` có sẵn).
  - Material mặt đất cát `M_Atlas_City_Ground_GridPainter_Sand` → `M_Atlas_City_Ground_GridPainter` (cùng atlas).
  - Đổi tên: `City (CityDensity)` → `City_CityDensity` (tương tự CityExtended, CityTrain), `M_Next Day Devourly` → `M_NextDayDevourly`.
  - Script import nằm ngoài repo. Muốn import thêm map thì báo để làm lại.
- Chuyển Neon: menu `Tools/Hole Dev/Build Neon Levels From File` (`Temp/dev_neon.txt` = các chỉ số level, bắt đầu từ 0). Dùng `ModelSwap.BuildNeonLevel`.
- Không chuyển các map theo chủ đề riêng: Pirates, Jurassic, Mars, Winter, Scifi, FTUE đồ ăn, tutorial công viên 30 m.
- `MapRuntime`: bỏ `GroundCollider` nằm sâu (y < -1, map thành phố có một khối xoay 45° ở y -6.45). Mặt đất tự tạo phủ hết phần ground của map, và vùng chơi lấy theo nó khi map lớn hơn 100 m.
- `EatGoals.Build`:
  - Level 1–4 đòi ít hơn (×0.6 / 0.7 / 0.8 / 0.9).
  - Có trần theo level: khối nhà 40 + 6×level (tối đa 200), xe/cây 10 + 2×level (tối đa 60), đồ nhỏ 30 + 4×level (tối đa 150).
- Đã chạy thử cả 53 level trong Editor: 60 FPS, map 125–400 m. `My Level` không có vật nào (có từ trước).

## OccluderFader: các tầng một toà nhà mờ cùng nhau

- Trước đây tầng mái nhỏ nên hố "ăn được" và giữ đặc, còn tầng dưới bị mờ. Giờ còn tầng nào hố chưa ăn được thì làm mờ cả toà (`GroupTooBig`).

## Mục tiêu "ăn theo loại" như bản gốc (level Classic)

Bản gốc (xem phân tích `Assets/HoleIO_Levels_Models~/`): phần lớn level là "eat 60 City_Apartments_Red, 10 Police…" — mỗi món trên map có tag, nhiều prefab chung 1 tag.

- **Loại** (`Core/EatGoals.cs`, `EatKind`): People, Cars, Trees, Plants (bụi/hoa), Buildings (khối nhà = từng tầng đã cắt), Lamps, Benches, Bins, Cones. Phân loại theo model Neon đang hiện (`Neon_oak_tree`…), người = có `ToyRig`, nhà = `Edible.IsBuilding`; map không phải Neon thì theo tên object.
- **Chọn mục tiêu** (cố định theo số level): 1 loại nhỏ + 1 loại vừa (xe/cây) + khối nhà nếu map có ≥ 8; mỗi loại đòi một phần những gì map đang có: `share = 1.4/(bot+1) + 0.12` (0.25–0.6), tăng 1.5%/level tới level 21; > 20 thì làm tròn 5.
- **Bot ăn mất đồ mục tiêu**: mỗi giây, mục tiêu không bao giờ đòi nhiều hơn số còn trên map (bản gốc thì respawn đồ đó) → level luôn thắng được.
- **HUD**: hàng ô dưới thanh điểm: icon + "đếm/mục tiêu", nảy khi ăn, dấu tick + chữ xanh khi xong; thanh điểm = tổng tiến độ. Icon chụp từ chính model 3D lúc vào level (`Core/IconRenderer.cs`, layer 30, camera tạm, không cần ảnh asset). Câu hint đầu ván: "Eat 70 Bins, 15 Trees, 65 Building blocks!".
- **Thắng / sao**: xong hết mục tiêu = thắng, vẫn chơi tiếp đến hết giờ. Sao theo lúc xong: còn ≥ 40% thời gian = 3 sao, ≥ 15% = 2 sao, còn lại 1 sao. Thua: "Goals done: x/3".
- Level muốn đòi điểm như cũ: tick `ScoreGoal` trong `Levels.asset`. Battle / Solo không đổi.

## Chơi lâu: nhà sụp từng tầng, map dày, ván 5 phút (theo video `Assets/Templates/Demo_Trải nghiệm khi chơi lâu.mp4`)

- **Nhà cắt thành tầng** (`Map/BuildingSlicer.cs`, chạy lúc load map, bước 11 trong `MapRuntime.Build`): mỗi toà nhà cao ≥ 2 tầng (`FloorHeight` = 2.2 m, tối đa 7 tầng) được cắt thành từng lát tầng. Tam giác bị cắt đúng tại mặt phẳng tầng (không bị hở tường), mặt cắt được bịt bằng nắp màu mái. Mỗi tầng là 1 edible riêng, chung 1 group: ăn tầng dưới là cả chồng sụp, các tầng lắc/lăn lộn (`EdibleGroup.WakeAll` thêm xoay ngẫu nhiên). Mỗi tầng +1 điểm, XP của cả toà chia đều cho các tầng (`Edible.SetRewards`). Mesh tầng được cache theo (mesh, số tầng) nên các toà cùng mẫu dùng chung.
- **Thêm nhà vào chỗ trống** (`MapRuntime.FillWithBuildings`, trước khi rải đồ nhỏ): copy nhà có sẵn của map vào bãi trống, cách nhau ≥ 2 m, tránh đường xe / lối đi bộ, phủ tối đa `ExtraBuildingCoverage` = 45% đất trống. Level 1: +22 nhà; map Diego City lớn: +42–47 nhà, khoảng 260–280 tầng.
- **Ván dài 5 phút**: `GameManager.LongRoundSeconds` = 300 (level nào có TimeLimit dài hơn thì giữ). Mục tiêu nhân theo tỉ lệ thời gian dài thêm (vẫn bị giới hạn theo phần chia đều với bot).
- **Hole lớn chậm hơn**: `Hole.GrowthCost` 1.5 → 3, nhưng phần tuyến tính chỉ tính một nửa nên mấy size đầu vẫn nhanh. Autopilot Level 1: Size 8 sau ~1.5 phút, 10–11 ở phút 3, 14 lúc hết giờ, 335/350 điểm, map còn đồ đến cuối (trước khi chỉnh: size 29, ăn hết map trong 1.5 phút).
- Hiệu năng (Editor): Level 1 khoảng 100k tris, map lớn 160–175k tris, 60 FPS.
- Menu thử: `Tools/Hole Dev/Capture Burst` (6 ảnh liên tiếp `Temp/burst_0..5.png`), `Test Push Small` với `Temp/dev_push_key.txt` = `_f0` để lao vào một toà đã cắt tầng.

## Đi trên biển: vệt nước + "GOT LOST? COME BACK!" (theo video `Assets/Templates/Demo_khi đi trên map biển.mp4`)

- **Vệt nước** (`Hole/HoleWake.cs`, gắn cho mọi hole): 2 TrailRenderer nằm phẳng ở hai bên hole, hẹp ở hole rồi toả rộng và mờ dần trong 1.6 s (shader mới `Resources/Shaders/HoleWake.shader`: mép mềm, stencil để không vẽ đè lên hole). Thêm vòng bọt xanh nhạt sát vành (quad additive `Hole/Light Pool`). Chỉ bật khi hole ở trên biển (cách bờ > 0.6 bán kính) và đang chạy.
- **Khoảng cách tới bờ** (`WaterShore.DistanceToLand / DirectionToLand / Sea`): dùng lại distance field của bờ biển đã tính cho shader nước, ra ngoài lưới thì cộng thêm khoảng cách thẳng.
- **"GOT LOST? COME BACK!"** (`WorldOverlay.UpdateLost`): khi mép hole cách bờ hơn `LostDistance` = 14 m. Dải đen mờ ngang màn hình dưới bảng xếp hạng, chữ vàng/trắng viền đậm, nhấp nháy (2.2 s hiện, 1 s tắt), vẽ đè lên HUD. Về gần bờ 3 m là tắt.
- **Mũi tên vàng**: 5 tam giác vàng có quầng sáng, chạy liên tục từ hole về phía bờ gần nhất (vẽ theo phối cảnh mặt nước).
- Thử trong Editor: menu `Tools/Hole Dev/Sail Out To Sea`, file `Temp/dev_sea.txt` = "khoảng_cách [out]" (vd `5` = chạy dọc bờ cách 5 m, `30 out` = ra xa 30 m).

## Hiệu ứng lên size (theo video `Assets/Templates/Demo_khi nâng cấp.mp4`)

- **Chữ "Size N"**: to (1.7× chữ +điểm), màu vàng→cam (vertex gradient), viền nâu đậm; nảy to 1.25× rồi về 1×, đặt ngay trên vành xa, trôi lên nhẹ và mờ dần trong 1.3 s. `WorldOverlay.SizeUp()`.
- **Mũi tên bay lên**: 5 mũi tên mờ (xanh chanh / xanh nhạt xen kẽ) mọc sau hole, bay lên lệch thời gian nhau. Sprite mũi tên vẽ bằng code (`WorldOverlay.ArrowSprite`).
- **Vầng sáng mặt đất**: `Hole/SizeUpGlow.cs`, một quad additive (shader `Hole/Light Pool`, thêm tham số `_Inner` để sáng nhất sát vành rồi nhạt ra ngoài), loé lên rồi lan rộng 1.5→2.6× bán kính và tắt trong 0.8 s. Hole vẫn đen (stencil).
- **Lấp lánh**: 10 hạt sparkle quanh vành + vòng hạt màu kem.
- Vành hole bỏ kiểu phình to 35% + chớp trắng (làm lộ đất giữa vành và lòng hole), giờ chỉ phình 8%, chớp trắng 40%.
- Xem nhanh trong Editor: menu `Tools/Hole Dev/Size Up Preview` (lên 1 size và chụp 4 khung `Temp/sizeup_0..3.png`).

## Bugfix: item mờ / item bị đẩy kẹt ở mép hole

- **Item ăn được mà vẫn mờ**: `OccluderFader` làm mờ cả cụm (toà nhà + đồ dính trên/cạnh nó). Giờ những mảnh trong cụm mà hole đã ăn được (`SwallowSize <= Capacity`) hoặc đang rơi thì giữ nguyên, không mờ.
- **Bụi cây/đồ nhỏ bám mãi ngoài vành hole khi có Nam châm** (ảnh `Assets/Templates/Bug_dính_viền_hiện tại.jpg`): nam châm hút đồ từ 1.6× bán kính, nhưng `HoleManager.ResolveFalling` lại coi đồ ở ngoài 1× bán kính là "hole đã đi mất" → trả về mặt đất → frame sau hút lại → lặp vô hạn, đồ nằm trên vành không bao giờ rơi. Giờ kiểm tra theo đúng tầm hút (có nam châm thì 1.6×). Dựng lại lỗi bằng menu `Tools/Hole Dev/Test Push Small` (file `Temp/dev_push_magnet.txt` bật nam châm).
- **Item bị đẩy ra mép rồi mới ăn**: vật đang rơi (layer InHole) va chạm với vật còn trên đất (OnGround), đẩy vật lỏng ra mép hoặc bị vật bên cạnh chặn lại. `GameLayers`: InHole bỏ va chạm với OnGround, vật rơi đi xuyên qua đồ còn trên đất.

## 0000. Map đêm: Level 2 "Back Alley" (cập nhật mới nhất)

- **Bật/tắt:** cờ mới `LevelDef.Night` trong `Levels.asset`. Hiện chỉ Level 2 có `Night: 1`; muốn level nào thành map đêm thì đổi cờ đó thành 1.
- **Không dùng đèn realtime**, để tối ưu cho mobile. Mọi hiệu ứng đều là giả lập (`Scripts/Map/NightMode.cs`):
  1. **Shader Master** (cả 2 file `Hole_Master Shader*.shader`): thêm 2 biến global `_NightAmount` và `_NightTint`, không tạo thêm variant shader nào.
     - Ban đêm mọi thứ nhân với màu đêm xanh `(0.30, 0.34, 0.62)`.
     - Màu **rực và sáng** (viền neon hồng/xanh ngọc, cửa sổ vàng, đầu đèn, ghế cam) giữ nguyên độ sáng, trông như tự phát sáng.
     - Màu xanh lá và vàng chanh (cỏ, cây) không phát sáng.
     - Ban ngày `_NightAmount = 0` nên không đổi gì.
  2. **Shader nước:** cũng tối theo màu đêm, riêng bọt giữ một chút ánh trăng.
  3. **Vũng đèn:**
     - Mỗi cột đèn (tên có streetlight/lightpost/lamp, hoặc có con tên `street_lamp`) có một quad 2 tam giác dán trên mặt đất, bán kính 4m.
     - Dùng shader `Hole/Light Pool`: additive, độ sáng giảm dần mượt ra mép, không dùng texture, có stencil để hole khoét xuyên được.
     - Shader đặt ở `_Game/Resources/Shaders/` để chắc chắn được đóng vào bản build.
     - Đèn bắt đầu rơi vào hole thì vũng sáng mất theo (qua `Edible.FallingStarted`).
  4. **Trời:**
     - Camera clear màu navy.
     - Nắng giảm còn 0.25 và đổi sang màu trăng xanh; ambient chuyển sang Flat tối.
     - Bước này cần cho tấm cỏ nền 5km dùng shader URP/Lit gốc. Tấm này tên là "WaterPlane" nhưng thực ra là cỏ.
     - Tất cả được trả lại như cũ khi đổi map.
- **Chi phí:** vài phép tính trong shader, một biến global, và một quad trong suốt cho mỗi đèn (L2 có 16 đèn, dùng chung một material). Không có point light, không thêm lượt render, không thêm variant.
- **Test (Editor):**
  - Chụp so sánh ngày/đêm cùng góc: nhà và đường tối xanh, cửa sổ vàng sáng, neon rực, vũng đèn vàng ấm, nền trời đen xanh.
  - Menu `Tools/Hole Dev/Toggle Night` bật/tắt đêm ngay trong trận để so sánh; `Tools/Hole Dev/Dump Big Renderers` liệt kê các mặt phẳng lớn.
- **Chỉnh nhanh** trong `NightMode.cs`: `Tint`, `Sky`, `LampColor`, `PoolRadius`, `Moon`, `Ambient`. Độ sáng vũng đèn là `_Intensity` trong `HoleLightPool.shader`.

## 000. Viền đảo / bờ biển (cập nhật mới nhất)

- **Vấn đề:**
  - Mặt đất của map là những tấm phẳng, chỉ cao hơn mặt nước khoảng 0.3m. Map gốc che mép bằng tường biên, nhưng bản Neon đã xoá tường biên (riêng L19 là 132 cái), nên mép đảo mỏng như tờ giấy.
  - Viền bọt và vùng nước nông rộng làm thành một quầng sáng đều quanh đảo.
- **Bờ kè** (`WaterShore.BuildQuay`): mọi map có biển đều được dựng một bờ kè chạy dọc mọi mép đất giáp nước.
  - Bờ kè tạo từ lưới mặt đất, gộp thành từng đoạn theo hàng và cột.
  - Nhô cao 0.3m trên mặt đất, mặt trên rộng 0.5m, chìm 4m xuống nước.
  - Màu: mép trên trắng nhạt `QuayLip`, thân tím pastel `QuayBody`, giống đế nhà Neon.
  - Nằm ở layer Ground để hole khoét xuyên được. Không đổ bóng, không có collider.
  - Dùng 2 material màu trơn chứ không dùng vertex color, vì keyword `_MS_USE_VERTEX_COLOR` có thể bị strip khỏi bản build.
- **Bọt** (`Hole_Water.shader`): viền bọt mỏng còn khoảng một nửa, lượn theo noise và nhấp nhô theo thời gian. Sóng bọt phía ngoài nhạt đi (x0.6). Vùng nước nông chỉ rộng khoảng 4m (trước khoảng 7.5m).
- **Debug:** `MapRuntime` ghi log lý do khi không dựng được lưới mặt đất (`walk grid: ...`). `WaterShore` ghi log số ô đất và có biển hay không.
- **Tool:** menu `Tools/Hole Dev/Capture View From File` đọc `Temp/dev_view.txt` (`px py pz tx ty tz [fov]`) rồi xuất ảnh `Temp/view.png`. Không cần MCP.
- **Kênh lệnh qua file** có thêm lệnh `open <scene>`. Sau khi sửa code, dùng `menu Assets/Refresh` để ép compile; đưa cửa sổ Unity lên trước không đủ để kích compile.

## 00. Độ khó: chơi đủ giờ (cập nhật mới nhất)

| | Bản cũ | Bản mới |
|---|---|---|
| Đạt goal | Trận kết thúc ngay | Hiện "GOAL! KEEP EATING!" (đã thắng), **chơi tiếp tới hết giờ**. Trận chỉ kết thúc sớm nếu map đã bị ăn 97% |
| Sao (Classic/Solo) | Theo thời gian còn lại lúc đạt goal | Theo điểm cuối trận so với goal: x1.25 được 2 sao, x1.6 được 3 sao (Classic cần thêm #1 mới được 3 sao). Màn kết quả ghi số điểm cần để có 3 sao |
| Goal tối thiểu | 30 | **210** (`GameManager.MinGoal`). Nếu map quá nhỏ thì goal tối đa bằng 1.6 lần phần chia đều; Solo tối đa 80% map |
| Tốc độ lớn của hole | XP theo công thức gốc | Cần **x1.5 XP** cho mỗi size (`Hole.GrowthCost`). Ở mức x1, autopilot lên size 32 và ăn sạch map L1 trong khoảng 80 giây |

Đo bằng autopilot ở tốc độ x3:

| Level | Thời gian trận | Đạt goal | Điểm cuối trận |
|---|---|---|---|
| L1 | 160s | 210 khi còn ~35s | 320 (2 sao) |
| L11 | 240s | 380 khi còn ~100s | 564, xếp #1 (bot mạnh nhất 433) |

Cả hai trận đều chơi đủ giờ.

Muốn chỉnh nhanh: đổi `MinGoal`, `TwoStarGoal`/`ThreeStarGoal` trong `GameManager.cs` và `GrowthCost` trong `Hole.cs`.

## 0. TẤT CẢ 22 level đang chạy bản Neon

| | Bản cũ | Bản mới |
|---|---|---|
| `Levels.asset` → `SceneName` của mọi level | `<map>` | `<map>_Neon` (ví dụ `S_Adria_Alley3_Neon`) |
| Scene gốc của 22 map | | **Không đụng tới**, vẫn còn trong project |
| Scene Neon | | Nằm **cùng thư mục** với map gốc: `<map>_Neon.unity`. Riêng MyLevel phải ở `_Game/Levels/` vì game nhận diện level tự thiết kế qua đường dẫn |
| Build Settings | game scene + 22 map gốc (+ bản test Kenney) | game scene + **22 map Neon**. Map gốc và bản Kenney đã bị bỏ, nên bản build **không còn mang model cũ** |
| `FreeRoam` | 0 | 1 cho mọi level. Chỉ có tác dụng với map có biển; map không có biển giữ nguyên vùng chơi |

- **Kết quả:** 15.967 object được thay, toà nhà nhiều tầng được gộp thành 1 model, tường biên `boundarie`/`boundary` bị xoá. 21/22 map không còn object cũ nào.
  - L19 còn 4 object không có hình (renderer), không ảnh hưởng gì.
  - MyLevel chỉ có mặt đất, không có đồ vật.
- **Mặt đất, đường, vỉa hè, bãi cát** vẫn là của map gốc, vì bộ Neon không có model cho phần này.
- **File asset gốc không bị xoá.** Chúng chỉ không còn được đóng vào bản build, vì mặt đất của map Neon vẫn dùng một phần trong số đó.
- **Menu (`Tools/Hole Game/Model Test/`):**
  - `Build ALL Levels With Neon Models`: dựng lại 22 map. Mỗi lần chạy sẽ copy lại từ map gốc nên chỉnh tay trong scene Neon sẽ mất. Mất khoảng 3 phút; kết quả ghi ở `Temp/neon_all.txt`.
  - `Restore ALL Levels Original`: trả mọi level về map gốc và đưa map gốc trở lại Build Settings.
  - `Prune Unused Maps From Build`: bỏ khỏi Build Settings những map không level nào dùng.
- **Đã test:**
  - L1, L2 (hẻm), L11 (bãi biển: hàng chục người giơ tay bỏ chạy), L20 (kaiju: chơi hết trận, 59 FPS, 1.528/1.601 đồ bị ăn) và L19 (quần đảo).
  - Không có lỗi nào từ game.
  - Map lớn như kaiju có lúc lên tới ~486k tam giác. Cần đo lại trên điện thoại.
- **Khảo sát toàn bộ map:** menu `Tools/Hole Dev/Survey All Level Models` → `Temp/survey.txt`. Kết quả: 16.496 object, thuộc 1.765 loại, gồm 1.053 người.

### Nhận diện model theo từ khoá (áp dụng cho mọi map)

Tên object được tách thành từ. Ví dụ `City_Props_S_TrafficLIght` → city, props, s, traffic, light. Rule được xét theo thứ tự, gặp rule đầu tiên khớp thì dừng:

| Thứ tự | Từ khoá | Model Neon |
|---|---|---|
| 1 | `Character_*` có "police"/"cop" | police_officer (đã rig) |
| 2 | `Character_*` còn lại | boy (đã rig) |
| 3 | appartment, building, skycraper, hospital, market, shop, cafe, hall, bld, house, office, kèm điều kiện nền ≥ 4m | 6 loại nhà. Gộp mọi mảnh lớn (≥ 40% nền) đặt trên nó |
| 4 | fire+truck / bus / taxi / police, ambulance / van, truck, pickup / car, vehicle | fire_truck / bus / taxi / police / van / sedan |
| 5 | tree, palm, pine | oak / pine, co theo chiều cao |
| 6 | hedge, bush / flower, plant, pot | bush / flower_planter |
| 7 | light, lamp, traffic | street_lamp ×0.7 |
| 8 | bench, chair, table, picnic, seat | bench |
| 9 | garbage, bag, bin, trash, dumpster, can, barrel, bucket, basket, crate, box | trash_can |
| 10 | cone, barrier, fence, sign, billboard, construction, banner, parking | cone_barrier |
| 11 | pole, hydrant, meter, sewer, electric, mail, pillar | hydrant |
| 12 | hotdog, cart, stand, food, umbrella, cabin, vending, machine, phone, kiosk | hotdog_cart |
| — | boundarie, boundary | xoá |
| — | không khớp gì | thay theo cỡ (bảng ở dưới) |

Thứ tự xử lý là từ thấp lên cao, để nền nhà được thay trước rồi mới gộp các tầng phía trên. Component Animator và Animation cũ của object bị thay (kể cả animation legacy của vịt) cũng bị xoá.

## 1. Level 1 (lần đầu thử Neon)

| | Bản cũ | Bản mới |
|---|---|---|
| `Levels.asset` → Level 1 `SceneName` | `S_Diego_City001` | `S_Diego_City001_Neon` |
| Scene gốc `Assets/Scenes/Maps/S_Diego_City001.unity` | | **Không đụng tới**, còn nguyên |
| Scene test | | `S_Diego_City001_Neon.unity` (Neon), `S_Diego_City001_Kenney.unity` (Kenney; đã bỏ khỏi Build Settings) |

**Trả Level 1 về map gốc:** `Tools/Hole Game/Model Test/Restore Level 1 Original`.
**Dựng lại riêng Level 1:** `Tools/Hole Game/Model Test/Build Level 1 With Neon Models` (hoặc `... Kenney Models`).

### Cách swap hoạt động (`Assets/_Game/Editor/ModelSwap.cs`, trước đây tên là `KenneySwap.cs`)
- Swap theo tên object (Rigidbody) trong map gốc: bộ Kenney dùng tiền tố tên, bộ Neon dùng từ khoá như bảng ở trên. Mỗi object **giữ nguyên GameObject, Rigidbody và vị trí**. Chỉ phần hình bị thay, rồi collider được dựng lại thành một BoxCollider bao quanh mesh mới.
- Kích thước: model được fit vào khung cũ.
  - Mặc định co theo nền. Cột, cây thì co theo chiều cao (`FitHeight`). Hàng rào thì kéo giãn từng trục (`Stretch`).
  - Mỗi rule có thêm hệ số `Scale` (cột đèn Neon = 0.7).
  - Nhà: gộp cả tầng và mái chồng lên nhau thành **một** model. Chiều cao không vượt quá chồng tầng cũ (lần đầu nhà bị cao gấp ~2.5 lần nên phải thêm giới hạn này; giới hạn áp dụng cho cả Kenney).
- **Bản hiện tại (lần 2):** map Level 1 **không còn model cũ nào**. Đã thay 403 object, xoá 18 object, giữ lại 0 object. Mặt đất, đường và vỉa hè vẫn là của map gốc, vì bộ Neon không có model cho phần này.

| Neon | Thay cho |
|---|---|
| 5 loại nhà | 10 toà nhà, gộp 27 mảnh tầng/mái |
| xe cảnh sát, sedan, taxi, van | 23 xe |
| **police_officer** | 15 nhân vật cảnh sát (`Character_*_Police*`) |
| **boy** | 13 nhân vật còn lại (`Character_*`) |
| ghế, đèn, cọc chắn, thùng rác, trụ cứu hoả, xe hotdog, cây, bụi, chậu hoa | các đồ có tên tương ứng |
| **Thay theo cỡ** (`SizeFallback`) | Mọi đồ không có model tương ứng: thùng giấy, ghế gấp, hàng rào, bờ giậu, xích đu, cầu trượt, đài phun nước, biển quảng cáo, thùng rác lớn, bàn picnic, ô, sỏi, biển báo, tủ điện... |
| *(xoá)* | 18 tường gạch biên `Boundarie_*`, vì hole giờ đi tự do |

- **Quy tắc thay theo cỡ.** Cỡ được tính theo nền: (cạnh dài + cạnh ngắn)/2.
  - Dưới 1m: trụ cứu hoả, thùng rác hoặc cọc chắn.
  - Dưới 2.5m: ghế, bụi cây, chậu hoa hoặc xe hotdog.
  - Dưới 6m: cây sồi, cây thông hoặc bụi cây.
  - Lớn hơn: shop, cafe hoặc house.
- **Nhân vật Neon (tự rig, tự làm animation):**
  - Phần người cũ bị xoá hẳn: SkinnedMesh, Animator, armature.
  - **Auto-rig** (`Editor/NeonAutoRig.cs`, menu `Tools/Hole Game/Model Test/Rig Neon Characters`; `Build Level 1 With Neon Models` cũng tự chạy bước này):
    - Mesh low-poly được chia theo vị trí thành 7 xương: Hips, Spine, Head, ArmL, ArmR, LegL, LegR.
    - Đầu ở trên 58% chiều cao. Chân ở dưới 30%, tách trái/phải theo x = 0. Tay là phần nằm ngoài thân, trong khoảng 26–58% chiều cao.
    - Ở các khớp có vùng blend khoảng 3.5% chiều cao để mesh không bị rách.
    - Độ rộng thân đọc từ silhouette: boy 0.19, police 0.215. Tay của police dính vào thân khi nhìn từ phía trước nên không đo tự động được.
    - Kết quả lưu ở `Assets/Art/NeonToytown/Rigged/<tên>.prefab` (SkinnedMeshRenderer, 2 bone/vertex) và `<tên>_rigged.asset`.
    - Silhouette dùng để đo: menu `Dump Neon Character Vertices` → `Temp/rig_*.csv`.
  - **Animation procedural** (`Scripts/Map/ToyRig.cs`), không cần clip hay Animator. Mọi cử động được tính từ tốc độ di chuyển của nhân vật:
    - Đi: chân và tay vung ngược chiều nhau, người nhún, hông lắc.
    - Chạy hoảng (tốc độ trên 1.6 m/s, khi bỏ chạy khỏi hole): người chúi về trước, hai tay giơ lên đầu và run.
    - Đứng: thở, quay đầu nhìn quanh, thỉnh thoảng vẫy tay phải (mỗi 5–11 giây).
    - Rơi vào hole: tay chân giãy.
    - Tay chữ T của boy được hạ xuống, lệch khoảng 25° so với thân (`ArmLRest`/`ArmRRest`).
  - `MapRuntime` coi nhân vật có `ToyRig` là người: biết **bỏ chạy** khi thấy hole (50 người) và **đi theo đường** (đi thẳng theo trục +Z, không đi ngang).
  - Đã kiểm tra cận cảnh trong game: boy đứng tay xuôi tự nhiên, mesh không rách. Nhân vật đi trên đường có bước chân và vung tay.
- Lần 1 (đã thay bằng lần 2): chỉ thay 224 object, còn giữ đồ cũ và nhân vật cũ.

## 2. Bộ model Neon Toytown

- **Vị trí:** `Assets/Art/NeonToytown/`. Ban đầu nằm trong `Assets/Resources/NeonToytown_Unity` và đã được chuyển ra, vì mọi thứ trong Resources đều bị đóng vào build (+22MB).
- **Import settings** (`Assets/_Game/Editor/NeonImportSettings.cs`, menu `Tools/Hole Game/Model Test/Optimize Neon Imports`):
  - Không import material, animation, camera hay đèn. Mesh nén mức Medium.
  - Texture tối đa 512px, nén ASTC 6x6 trên Android.
  - Settings này được áp riêng từng file, không dùng AssetPostprocessor (dùng AssetPostprocessor sẽ reimport toàn bộ model của project).
- **Material:** mỗi model có một material trong `Assets/Art/NeonToytown/Materials/`. Material dùng shader `Hole/Master Shader` với texture `<tên>_albedo.png`, nên vẫn có bóng đổ, có fade khi che hole và toon shading giống phần còn lại.
- **Giảm poly** (`Assets/_Game/Editor/NeonOptimizeMeshes.cs`, menu `Tools/Hole Game/Model Test/Optimize Neon Meshes`):
  - Dùng package **UnityMeshSimplifier v3.1.1** (MIT), đã thêm vào `Packages/manifest.json` dưới tên `com.whinarn.unitymeshsimplifier`. Package chỉ dùng trong Editor.
  - Mesh low-poly lưu ở `Assets/Art/NeonToytown/Optimized/<model>.asset`. ModelSwap dùng các mesh này thay cho mesh trong FBX (`UseOptimized`).
  - Không giữ đường nối UV: model AI-gen có UV cắt rất vụn, nếu giữ thì chỉ giảm được khoảng 25%.

| Nhóm | Gốc | Sau giảm |
|---|---|---|
| Nhà | 8000 | 2000 |
| Xe | 5000–6000 | 1200–1544 |
| Nhân vật | 15.7k–16.3k | 900 |
| Đồ nhỏ | 2000–3000 | 500–700 |
| Cây, bụi, chậu hoa | 2500–3000 | 600–992 |

- **Tam giác trên màn hình** ở Level 1, đo lúc chơi bằng autopilot:

| | Tam giác |
|---|---|
| Map gốc | ~114k |
| Neon trước khi giảm poly | 250–417k |
| Neon sau khi giảm poly, đầu trận | ~34–59k |
| Neon sau khi giảm poly, giữa trận | 80–130k |
| Neon sau khi giảm poly, đỉnh lúc nhiều đồ rơi | ~260–340k |

- **Chưa xử lý:** dải neon chưa phát sáng (mới chỉ là màu trong texture).

## 2b. Di chuyển tự do, ra được biển (Level 1)

- **Bản cũ:** hole bị giới hạn trong vùng sáng `MapBounds` của map gốc, ngoài vùng đó bị phủ tối.
- **Bản mới:** `LevelDef.FreeRoam` là cờ mới trong `Levels.asset`. Level 1 bật cờ này; ModelSwap tự bật khi build bản Neon và tự tắt khi Restore. Khi load map, `MapRuntime.EnableFreeRoam()` sẽ:
  - Mở rộng vùng chơi ra cả mặt nước, tối đa 80m quanh đất liền để hole không trôi ra biển trống quá lâu. Ở Level 1, vùng chơi tăng từ 96×81m lên 250×235m.
  - Tắt lớp phủ tối ngoài vùng chơi (renderer trong `MapBounds`). Mặt nước cũng nằm trong `MapBounds` nhưng được giữ lại.
  - Đưa mặt nước vào layer Ground để hole **khoét xuyên mặt nước** giống như khoét đất.
- Tường gạch biên bị xoá khỏi map Neon.
- Bot và người vẫn chỉ chạy trên đất, vì điểm hồi sinh, chỗ bỏ chạy và power-up đều kiểm tra mặt đất.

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
- **`DevPlayTools`:** thêm menu `Dump Overlay` và `Dump Scene Models`. `Dump Scene Models` liệt kê mọi model trong scene ghi ở `Temp/dev_scene.txt`, gồm loại, có Rigidbody không và số tam giác; dùng để kiểm tra còn model cũ hay không.

## Danh sách file

- **Mới:**
  - `Scripts/Map/WaterShore.cs`, `Scripts/Map/ToyRig.cs`, `Scripts/Hole/RenderCuller.cs`, `Scripts/Core/PerfMonitor.cs`
  - `Editor/ModelSwap.cs`, `Editor/ModelSwapAutoRun.cs`, `Editor/NeonImportSettings.cs`, `Editor/NeonOptimizeMeshes.cs`, `Editor/NeonAutoRig.cs`, `Editor/DevCommandFile.cs`
  - `Assets/Art/NeonToytown/**` (gồm cả `Materials/`, `Optimized/`, `Rigged/`)
  - `Assets/Scenes/Maps/S_Diego_City001_Neon.unity`
- **Sửa:**
  - `Assets/Shader/Hole_Water.shader`
  - `Scripts/Map/MapRuntime.cs` (FreeRoam, LandCells, nhận ToyRig là người), `Scripts/Core/GameManager.cs`, `Scripts/Core/LevelDatabase.cs` (`FreeRoam`), `Scripts/Core/FollowCamera.cs`, `Scripts/UI/WorldOverlay.cs`
  - `Editor/DevPlayTools.cs`
  - `Data/Levels.asset` (Level 1 → Neon, `FreeRoam: 1`)
  - `Packages/manifest.json` (thêm UnityMeshSimplifier)
  - `ProjectSettings` (`enableFrameTimingStats: 1`)
- **Không xoá file asset gốc nào.** Cả 22 level đã dùng bản Neon; file gốc chỉ được giữ để có thể Restore, và không còn được đóng vào bản build.
- Thêm 22 file `<map>_Neon.unity` cạnh các map gốc. `ProjectSettings/EditorBuildSettings.asset` giờ chỉ gồm game scene và 22 map Neon.
- **Đổi tên:** `Editor/KenneySwap*.cs` → `Editor/ModelSwap*.cs`. Menu cũ `Kenney Test/...` giờ là `Model Test/...`.
