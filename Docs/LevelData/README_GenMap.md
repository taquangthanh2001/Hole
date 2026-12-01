# Quy trình tạo map (gen map)

> Dựng map từ **model nền và model item thật** (như Map 1): đọc `README_MapFromModels.md`, file này gom mọi yêu cầu đã duyệt và thứ tự các bước.

Áp dụng cho **mọi map mới** và mọi lần tạo lại map. Đọc hết mục 2 trước khi chạy.

## 1. Nguồn dữ liệu

| File | Vai trò |
|---|---|
| `LevelConfig_800item_v2.xlsx` | Bản số lượng đang dùng: mỗi map 800 item, level 6–8 gom thành vùng thưởng |
| `LevelConfig_800item.xlsx` | Bản đã duyệt trước v2, giữ để đối chiếu |
| `LevelConfig_đầy đủ.xlsx` | File gốc của người thiết kế, không sửa |

Excel là nguồn sự thật: không tự đổi số lượng, kích thước hay cấp của item. Muốn đổi thì tạo bản sao mới, ghi rõ lý do trong sheet `Hướng dẫn`, và hỏi trước khi dùng.

## 2. Yêu cầu bắt buộc

> Bố cục item (từ 2026-12-01): xếp theo kế hoạch, không rải ngẫu nhiên. Xem mục **2c** của `README_MapFromModels.md` (mẫu: Map 10, `layout_park.py`).

### 2.1 Số lượng và vị trí
- Số item đặt ra **bằng đúng** Excel, theo từng loại và tổng.
- Không va chạm, không vật nào ra ngoài đất, vật level 4 trở lên không đứng trên đường.
- Mọi khu nối liền; chỗ xuất phát của người chơi và bot dùng được.
- Cùng seed phải ra cùng bố cục.
- Kích thước trong Excel là **chân đế**; mô hình có thể cao hơn.

### 2.2 Độ dày level 6–7: giống Level 1 hiện tại (Big City)
Đây là yêu cầu của người thiết kế, lấy Level 1 (`City_Rebalanced_00_Neon`) làm chuẩn. Ảnh mẫu: `Compare/level01_big_city_top.png`, `Compare/level01_big_city_angle.png`, và demo đã duyệt hướng `Compare/map01_dense_l6_l7_demo.png`.

- **Xếp thành khối dày, không rải đều:** level 6–7 đứng sát nhau thành dãy, chữ L hoặc khối vuông, mỗi khối khoảng 6–12 vật level 7 hoặc 10–20 vật level 6.
- **Khe giữa các vật trong khối hẹp:** chỉ vừa đủ khoảng cách tối thiểu không va chạm.
- **Giữa các khối là đường rộng:** khối không chắn đường chính, mỗi khối có đường bao quanh.
- **Nhiều khối, nhiều vùng:** ít nhất 2 vùng thưởng mỗi map (theo số level 8 trong Excel), mỗi vùng có 1 công trình level 8 nằm **trong hoặc ở góc khối**, không đứng lẻ giữa sân trống.
- **Xe level 6** đỗ sát thành bãi hoặc xếp hàng dọc đường; **nhà** thẳng hàng theo khối, cùng hướng.
- **Không còn vật level 6–7 nằm lẻ**, trừ khi số lượng không đủ tạo khối.
- **Đồ nhỏ (level 1–3):** đi dọc đường và lấp khe quanh khối; có một sân trống nhỏ gần chỗ xuất phát.
- Nếu đất quá rộng làm các khối bị thưa: **thu nhỏ đất** hoặc đề xuất tăng số level 6–7. Không được tự đổi số lượng.

### 2.2b Mép đảo và biển (từ 2026-11-10)
- Mọi map là đảo giữa biển như các level cũ: tool dựng scene tự đặt mặt nước `Water_CityRevised` dưới mặt đất.
- Tường quanh mép là **từng đoạn tường rời** (mảnh `wall_straight` dài 6 m, cao như model tường, item level 1, không tính vào kích thước hố cỡ 1), đặt sát mép trong của đảo, hố cỡ 1 nuốt được. Gạch không tính vào số lượng trong Excel.
- Model nền không phẳng: mặt đất game đặt ngang độ cao phổ biến của mặt nền, mặt biển thấp hơn chỗ thấp nhất của mặt nền (script tự tính).

### 2.2c Xe chạy trên đường (từ 2026-11-10)
- Loại có cột "Di chuyển = Có" trong Excel (xe tải, xe nâng) có một số chiếc chạy trên đường. Xe chạy **lấy từ chính số lượng Excel**, bãi đỗ và cửa kho bớt đi đúng số đó, nên tổng không đổi.
- Xe tải rộng gần bằng đường nên **chạy một chiều quanh vòng đường khép kín**, theo đường tim. Mỗi nhánh cụt có một xe nâng chạy tới cuối rồi quay lại, dừng cách ngã ba 14 m.
- Xe chạy chỉ dừng nhường xe khác và hố ăn được nó, không dừng vì vật bên lề. Xe đỗ phải cách mép đường ít nhất 1,5 m.
- Tuyến lưu trong `unity_level.json` (`routes`; mỗi item có `route`, `routeStart`, `routeYaw`). Importer gắn `RouteRider` cho item, game gắn `PathMover` khi vào màn.

### 2.3 Ngưỡng kiểm tra (đọc trong `report.json` và `ClusterReport.md`)
| Chỉ số | Ngưỡng |
|---|---|
| Vật level 6–8 nằm trong cụm | ≥ 95% |
| Vật level 6–8 nằm lẻ | 0–1 |
| Thời gian đi tới vật lớn kế tiếp, trung bình | ≤ 0,4 giây |
| Chuỗi nuốt liền dài nhất | ≥ 10 |
| Level 7 có level 6 ngay cạnh | ≥ 80% |

Thời gian tính bằng tốc độ hố thật (`Hole.MoveSpeed`, SpeedScale 0,85) với hố vừa đủ cỡ nuốt cả hai vật; quá 1 giây thì không tính là liền.

### 2.4 Kiểm tra bằng mắt
Một map chỉ coi là xong khi đã chụp trong Unity và so với Level 1:
- Ảnh toàn cảnh nhìn từ trên xuống và nhìn chéo (`Tools/Hole Dev/Capture Map Overview`).
- Ảnh góc camera trong game ở chỗ xuất phát và ở vùng thưởng.

Khu nhà lớn phải dày tương đương ảnh Level 1. Số liệu đạt mà ảnh vẫn thưa là **chưa đạt**.

## 3. Các bước

```bash
# 1. Tạo bố cục theo mục 2.2: --dense xếp level 6-8 thành khối vuông thẳng hàng, khe hẹp, và thử thu nhỏ đất tới mức nhỏ nhất còn đạt
#    (--maps chọn map, --variants chọn A/B/C, --area-steps các tỉ lệ đất thử theo thứ tự)
python Docs/LevelData/ExcelMaps/tools/generate_v3.py --source Docs/LevelData/LevelConfig_800item_v2.xlsx --out Docs/LevelData/LayoutV5_Dense --dense
#    Chạy cả 10 map x 3 biến thể mất khá lâu (khoảng 2-6 phút mỗi biến thể); thử một map: --maps 1 --variants A

# 2. Báo cáo, sơ đồ và prompt ảnh
python Docs/LevelData/ExcelMaps/tools/make_report_v3.py Docs/LevelData/LayoutV4_Clusters

# 3. So chuỗi nuốt với một bố cục cũ (tuỳ chọn)
python Docs/LevelData/ExcelMaps/tools/chain_compare.py --source <excel> --layouts <thư mục bố cục cũ>
```

4. Trong Unity: `Tools/Hole Game/Generated Levels/Import All (Variant A)` dựng scene vào `Assets/_Game/Levels/Generated/`. Thư mục dữ liệu đọc từ hằng `DataRoot` trong `Assets/_Game/Editor/GeneratedLevelImporter.cs`.
5. Chơi thử: `Tools/Hole Dev/Generated Levels/Register All For Test`, rồi `Tools/Hole Dev/Play From Loading`. Xong luôn gỡ bằng `Unregister All` để danh sách level và Build Settings trở lại như cũ.
6. Chụp kiểm tra theo mục 2.4.
7. Ảnh demo AI (chỉ minh hoạ, không đúng số lượng): dùng prompt trong `prompts/overview*.txt` và đính kèm theo thứ tự:
   1. ảnh toàn cảnh Level 1 (`Compare/level01_big_city_angle.png`) làm mẫu **độ dày**,
   2. bảng 8 item của map (`ExcelMaps_800/concepts/items<NN>_*.png`),
   3. ảnh phong cách đã duyệt (`Docs/ArtDirection/maps/map01_khu_cong_nghiep.png`).

   Prompt phải có đoạn quy tắc độ dày ở mục 4.

## 4. Đoạn prompt độ dày (chép vào mọi prompt ảnh map)

```text
DENSITY RULES: copy the density and block structure of reference 1 (an existing in-game city level), not its subject.
The largest objects stand shoulder to shoulder in compact blocks (rows, L shapes and squares of 6 to 12, with only
narrow gaps), several blocks across the map, separated by wide roads. Large vehicles are parked tightly in lots and
lined along roads. Each landmark stands inside or at the corner of a dense block, never alone in an empty field.
Small objects line the roads and fill the gaps around the blocks, with a small open plaza where the player starts.
```

## 5. Thư mục kết quả

| Thư mục | Nội dung |
|---|---|
| `LayoutV4_Clusters/` | Bố cục đang dùng: `placements.json/csv`, `layout.json`, `unity_level.json`, `topdown.png` cho từng map và biến thể |
| `LayoutV4_Clusters/ClusterReport.md` | Chỉ số chuỗi nuốt trước và sau |
| `LayoutV4_Clusters/LayoutReport.md` | Khu, điểm nhấn, số item theo khu, seed |
| `Compare/` | Ảnh Level 1 và demo độ dày dùng làm chuẩn |
| `ExcelMaps/tools/` | Bộ sinh và các script đi kèm |

## 6. Việc còn mở (cập nhật khi đổi)

- `LayoutV4_Clusters` (10 map) **chưa đạt mục 2.2**: khối nhà lớn còn thưa hơn Level 1.
- `LayoutV5_Dense` (2026-11-09): mới có Map 1 biến thể A để thử. Đạt mọi ngưỡng mục 2.3; đất chỉ thu được còn 85% (44.965 m²), nhỏ hơn thì vùng thưởng hết chỗ cho nhà kho. Mật độ trong game 2,04 vật/100 m², gần Level 1 (2,12). Nhìn vẫn thô hơn Level 1 vì nhà kho 18 m to và ít hơn các toà chung cư; muốn giống hẳn cần nhiều vật level 6–7 nhỏ hơn (cần người thiết kế duyệt số).
- Game chưa đọc thời gian 2 phút và mục tiêu từ Excel; ván vẫn 5 phút, mục tiêu do game tự chọn.
- Scene dùng khối màu giữ chỗ; vật có cột "Di chuyển = Có" đang đứng yên.
- Khi làm model: nhà level 6–7 cao quá sẽ che hố ở góc camera trong game.
