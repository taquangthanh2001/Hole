# Bố cục V3: khu chức năng cho Map 1–10

Nguồn: `Docs/LevelData/LevelConfig_800item_v2.xlsx` (số lượng và kích thước đã duyệt, không đổi). Ảnh AI chỉ để minh họa; số lượng và vị trí chính xác nằm trong `placements.json` và scene Unity.

## Tổng hợp

| Map | Theme | Biến thể | Hình | Diện tích (m²) | Nới đất | Dày / vừa / thoáng | Item | Va chạm | Đường nối | Spawn | Chạy lại giống hệt |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Map 1 | Khu công nghiệp | A_Natural | L | 52,900 | không | 40% / 29% / 31% | 800/800 | 0 | đạt | đạt | có |
| Map 1 | Khu công nghiệp | B_Clustered | rounded_rect | 52,900 | không | 43% / 26% / 31% | 800/800 | 0 | đạt | đạt | có |
| Map 1 | Khu công nghiệp | C_Organic | poly | 52,900 | không | 41% / 30% / 29% | 800/800 | 0 | đạt | đạt | có |
| Map 2 | Bãi biển nghỉ dưỡng | A_Natural | crescent | 22,100 | không | 46% / 32% / 23% | 800/800 | 0 | đạt | đạt | có |
| Map 2 | Bãi biển nghỉ dưỡng | B_Clustered | crescent | 22,100 | không | 43% / 36% / 21% | 800/800 | 0 | đạt | đạt | có |
| Map 2 | Bãi biển nghỉ dưỡng | C_Organic | organic | 22,100 | không | 42% / 33% / 24% | 800/800 | 0 | đạt | đạt | có |
| Map 3 | Đảo núi lửa | A_Natural | organic | 39,900 | không | 46% / 30% / 24% | 800/800 | 0 | đạt | đạt | có |
| Map 3 | Đảo núi lửa | B_Clustered | lobed | 39,900 | không | 47% / 23% / 30% | 800/800 | 0 | đạt | đạt | có |
| Map 3 | Đảo núi lửa | C_Organic | poly | 39,900 | không | 44% / 32% / 24% | 800/800 | 0 | đạt | đạt | có |
| Map 4 | Thung lũng nấm | A_Natural | lobed | 24,750 | x1.10 | 47% / 35% / 18% | 800/800 | 0 | đạt | đạt | có |
| Map 4 | Thung lũng nấm | B_Clustered | organic | 22,500 | không | 57% / 24% / 19% | 800/800 | 0 | đạt | đạt | có |
| Map 4 | Thung lũng nấm | C_Organic | lobed | 24,750 | x1.10 | 54% / 28% / 18% | 800/800 | 0 | đạt | đạt | có |
| Map 5 | Vườn thú | A_Natural | oval | 21,000 | không | 31% / 18% / 52% | 800/800 | 0 | đạt | đạt | có |
| Map 5 | Vườn thú | B_Clustered | rounded_rect | 21,000 | không | 22% / 31% / 47% | 800/800 | 0 | đạt | đạt | có |
| Map 5 | Vườn thú | C_Organic | lobed | 21,000 | không | 24% / 33% / 43% | 800/800 | 0 | đạt | đạt | có |
| Map 6 | Sân bay | A_Natural | rounded_rect | 56,000 | không | 42% / 13% / 45% | 800/800 | 0 | đạt | đạt | có |
| Map 6 | Sân bay | B_Clustered | L | 56,000 | không | 40% / 16% / 45% | 800/800 | 0 | đạt | đạt | có |
| Map 6 | Sân bay | C_Organic | U | 56,000 | không | 39% / 14% / 46% | 800/800 | 0 | đạt | đạt | có |
| Map 7 | Nông trại | A_Natural | poly | 37,800 | không | 38% / 29% / 32% | 800/800 | 0 | đạt | đạt | có |
| Map 7 | Nông trại | B_Clustered | rounded_rect | 37,800 | không | 42% / 25% / 33% | 800/800 | 0 | đạt | đạt | có |
| Map 7 | Nông trại | C_Organic | organic | 37,800 | không | 38% / 33% / 29% | 800/800 | 0 | đạt | đạt | có |
| Map 8 | Thị trấn mùa đông | A_Natural | circle | 27,200 | không | 41% / 31% / 28% | 800/800 | 0 | đạt | đạt | có |
| Map 8 | Thị trấn mùa đông | B_Clustered | oval | 27,200 | không | 39% / 26% / 35% | 800/800 | 0 | đạt | đạt | có |
| Map 8 | Thị trấn mùa đông | C_Organic | lobed | 27,200 | không | 40% / 27% / 32% | 800/800 | 0 | đạt | đạt | có |
| Map 9 | Lâu đài cổ tích | A_Natural | U | 43,700 | không | 31% / 30% / 39% | 800/800 | 0 | đạt | đạt | có |
| Map 9 | Lâu đài cổ tích | B_Clustered | circle | 43,700 | không | 33% / 28% / 40% | 800/800 | 0 | đạt | đạt | có |
| Map 9 | Lâu đài cổ tích | C_Organic | organic | 43,700 | không | 32% / 34% / 34% | 800/800 | 0 | đạt | đạt | có |
| Map 10 | Công viên giải trí | A_Natural | lobed | 22,100 | không | 20% / 23% / 57% | 800/800 | 0 | đạt | đạt | có |
| Map 10 | Công viên giải trí | B_Clustered | U | 22,100 | không | 25% / 17% / 57% | 800/800 | 0 | đạt | đạt | có |
| Map 10 | Công viên giải trí | C_Organic | poly | 22,100 | không | 19% / 22% / 60% | 800/800 | 0 | đạt | đạt | có |

## Map 1 · Khu công nghiệp

**Bố cục (A_Natural):** L shape, khung 267 x 270 m. Người chơi bắt đầu ở **Đường logistics**; điểm nhấn chính ở **Tổ hợp nhà máy**. Đường: asphalt roads with lane markings, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** chính: `factory_building_01` ở Khu nhà kho; phụ: `factory_building_01` ở Tổ hợp nhà máy; phụ: `factory_building_01` ở Khu nhà kho; phụ: `factory_building_01` ở Bãi container

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Đường logistics | cổng vào, đường vận chuyển | 83 | 70 | 50 | 16 | 24 | 0 | 0 | 0 | 243 |
| Khu bốc dỡ | xe nâng và xe tải chờ hàng | 60 | 33 | 23 | 52 | 32 | 1 | 0 | 0 | 201 |
| Bãi container | container xếp theo khối | 13 | 42 | 22 | 18 | 3 | 16 | 6 | 1 | 121 |
| Khu nhà kho | nhà kho xếp thành dãy | 24 | 10 | 6 | 10 | 0 | 20 | 12 | 2 | 84 |
| Tổ hợp nhà máy | nhà máy chính | 22 | 26 | 40 | 15 | 22 | 15 | 10 | 1 | 151 |
| **Tổng** | | 202 | 181 | 141 | 111 | 81 | 52 | 28 | 4 | 800 |

**Seed:** MapSeed 2991488785, ShapeSeed 2991488786, RegionSeed 2991488787, ItemPlacementSeed 2991488788, DecorationSeed 2991488789

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 2 · Bãi biển nghỉ dưỡng

**Bố cục (A_Natural):** crescent, khung 280 x 135 m. Người chơi bắt đầu ở **Bãi tắm**; điểm nhấn chính ở **Khu khách sạn**. Đường: pale sandy paths, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** chính: `resort_hotel_02` ở Khu khách sạn; phụ: `resort_hotel_02` ở Phố ven biển

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Bãi tắm | ghế nằm, vỏ sò, bóng | 99 | 83 | 64 | 21 | 13 | 0 | 0 | 0 | 280 |
| Khu đồ chơi biển | thuyền chuối và trò nước | 65 | 43 | 21 | 53 | 19 | 0 | 0 | 0 | 201 |
| Bến thuyền | ca nô ven đường bến | 39 | 25 | 17 | 14 | 16 | 9 | 4 | 0 | 124 |
| Phố ven biển | quán cà phê dọc đường | 20 | 29 | 24 | 12 | 9 | 16 | 5 | 1 | 116 |
| Khu khách sạn | khách sạn nghỉ dưỡng | 20 | 23 | 16 | 1 | 4 | 7 | 7 | 1 | 79 |
| **Tổng** | | 243 | 203 | 142 | 101 | 61 | 32 | 16 | 2 | 800 |

**Seed:** MapSeed 2611720165, ShapeSeed 2611720166, RegionSeed 2611720167, ItemPlacementSeed 2611720168, DecorationSeed 2611720169

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 3 · Đảo núi lửa

**Bố cục (A_Natural):** organic island, khung 231 x 252 m. Người chơi bắt đầu ở **Bãi tro**; điểm nhấn chính ở **Pháo đài**. Đường: pale volcanic stone paths, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** chính: `volcano_fortress_03` ở Đền tế lửa; phụ: `volcano_fortress_03` ở Đền tế lửa; phụ: `volcano_fortress_03` ở Pháo đài; phụ: `volcano_fortress_03` ở Làng bộ lạc

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Bãi tro | tinh thể, gỗ cháy | 85 | 56 | 60 | 23 | 30 | 3 | 1 | 0 | 258 |
| Mỏ pha lê | cụm tinh thể và đá | 56 | 41 | 12 | 31 | 16 | 4 | 3 | 0 | 163 |
| Đá dung nham | tảng đá lớn | 12 | 46 | 22 | 28 | 10 | 7 | 6 | 0 | 131 |
| Làng bộ lạc | tháp canh quây thành làng | 12 | 14 | 22 | 8 | 6 | 9 | 6 | 1 | 78 |
| Đền tế lửa | đền quây quanh sân | 20 | 18 | 12 | 10 | 12 | 15 | 8 | 2 | 97 |
| Pháo đài | pháo đài chính | 16 | 6 | 12 | 10 | 6 | 14 | 8 | 1 | 73 |
| **Tổng** | | 201 | 181 | 140 | 110 | 80 | 52 | 32 | 4 | 800 |

**Seed:** MapSeed 3158251574, ShapeSeed 3158251575, RegionSeed 3158251576, ItemPlacementSeed 3158251577, DecorationSeed 3158251578

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 4 · Thung lũng nấm

**Bố cục (A_Natural):** multi-lobed landmass, khung 192 x 217 m. Người chơi bắt đầu ở **Đồng nấm**; điểm nhấn chính ở **Khu lâu đài**. Đường: winding forest trails, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** chính: `mushroom_castle_04` ở Làng nấm; phụ: `mushroom_castle_04` ở Làng nấm; phụ: `mushroom_castle_04` ở Lùm nấm lớn

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Đồng nấm | nấm nhỏ, hoa | 123 | 89 | 46 | 16 | 14 | 0 | 0 | 0 | 288 |
| Rừng phép | cây cổ tích, bò sát | 36 | 44 | 46 | 53 | 22 | 5 | 1 | 0 | 207 |
| Làng nấm | nhà nấm thành xóm | 23 | 24 | 17 | 8 | 3 | 9 | 9 | 2 | 95 |
| Lùm nấm lớn | nhà gỗ và lùm nấm | 37 | 17 | 15 | 15 | 11 | 9 | 3 | 1 | 108 |
| Khu lâu đài | lâu đài nấm | 21 | 26 | 16 | 8 | 10 | 13 | 8 | 0 | 102 |
| **Tổng** | | 240 | 200 | 140 | 100 | 60 | 36 | 21 | 3 | 800 |

**Seed:** MapSeed 2557686174, ShapeSeed 2557686175, RegionSeed 2557686176, ItemPlacementSeed 2557686177, DecorationSeed 2557686178

**Còn lại:** phải nới đất so với Excel ở ít nhất một biến thể; chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 5 · Vườn thú

**Bố cục (A_Natural):** oval, khung 190 x 141 m. Người chơi bắt đầu ở **Cổng vườn**; điểm nhấn chính ở **Trung tâm vườn**. Đường: pale visitor walkways, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** chính: `zoo_safari_center_05` ở Trung tâm vườn; phụ: `zoo_safari_center_05` ở Chuồng thú nhỏ

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Cổng vườn | cổng và xe bán đồ ăn | 135 | 54 | 7 | 2 | 2 | 0 | 0 | 0 | 200 |
| Chuồng thú nhỏ | rùa và xô thức ăn | 78 | 109 | 14 | 0 | 0 | 10 | 5 | 1 | 217 |
| Đầm chim | hồng hạc | 28 | 19 | 88 | 0 | 3 | 2 | 1 | 0 | 141 |
| Thảo nguyên | ngựa vằn và voi | 22 | 14 | 8 | 62 | 23 | 0 | 0 | 0 | 129 |
| Trung tâm vườn | nhà điều hành | 34 | 22 | 12 | 15 | 11 | 12 | 6 | 1 | 113 |
| **Tổng** | | 297 | 218 | 129 | 79 | 39 | 24 | 12 | 2 | 800 |

**Seed:** MapSeed 1319982703, ShapeSeed 1319982704, RegionSeed 1319982705, ItemPlacementSeed 1319982706, DecorationSeed 1319982707

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 6 · Sân bay

**Bố cục (A_Natural):** asymmetric rounded platform, khung 225 x 264 m. Người chơi bắt đầu ở **Bãi hành lý**; điểm nhấn chính ở **Nhà ga**. Đường: service roads with yellow lines, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** chính: `airport_terminal_06` ở Hạ tầng tháp; phụ: `airport_terminal_06` ở Sân đỗ dịch vụ; phụ: `airport_terminal_06` ở Hạ tầng tháp; phụ: `airport_terminal_06` ở Sân đỗ dịch vụ

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Bãi hành lý | vali, xe đẩy | 94 | 114 | 52 | 24 | 24 | 0 | 0 | 0 | 308 |
| Khu xe mặt đất | xe kéo, xe buýt | 34 | 25 | 23 | 21 | 11 | 5 | 10 | 0 | 129 |
| Sân đỗ dịch vụ | thang và xe phục vụ | 24 | 18 | 27 | 16 | 6 | 15 | 7 | 2 | 115 |
| Hạ tầng tháp | tháp kiểm soát | 20 | 2 | 15 | 20 | 4 | 24 | 12 | 2 | 99 |
| Nhà ga | nhà ga chính | 30 | 22 | 24 | 30 | 36 | 4 | 3 | 0 | 149 |
| **Tổng** | | 202 | 181 | 141 | 111 | 81 | 48 | 32 | 4 | 800 |

**Seed:** MapSeed 3039172662, ShapeSeed 3039172663, RegionSeed 3039172664, ItemPlacementSeed 3039172665, DecorationSeed 3039172666

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 7 · Nông trại

**Bố cục (A_Natural):** irregular polygon, khung 222 x 234 m. Người chơi bắt đầu ở **Vườn táo**; điểm nhấn chính ở **Sân trại**. Đường: farm dirt roads, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** chính: `farmhouse_07` ở Sân trại; phụ: `farmhouse_07` ở Bãi chăn; phụ: `farmhouse_07` ở Kho máy; phụ: `farmhouse_07` ở Sân trại

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Vườn táo | táo, xô sữa | 110 | 28 | 0 | 3 | 6 | 11 | 7 | 0 | 165 |
| Đồng ruộng | kiện rơm, máy kéo | 38 | 25 | 75 | 19 | 22 | 0 | 0 | 0 | 179 |
| Bãi chăn | bò sữa | 15 | 71 | 38 | 72 | 11 | 7 | 4 | 1 | 219 |
| Kho máy | silo và máy móc | 15 | 25 | 13 | 3 | 31 | 13 | 10 | 1 | 111 |
| Sân trại | chuồng và nhà trại | 23 | 32 | 14 | 13 | 10 | 21 | 11 | 2 | 126 |
| **Tổng** | | 201 | 181 | 140 | 110 | 80 | 52 | 32 | 4 | 800 |

**Seed:** MapSeed 3047442476, ShapeSeed 3047442477, RegionSeed 3047442478, ItemPlacementSeed 3047442479, DecorationSeed 3047442480

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 8 · Thị trấn mùa đông

**Bố cục (A_Natural):** near circle, khung 188 x 185 m. Người chơi bắt đầu ở **Công viên tuyết**; điểm nhấn chính ở **Quảng trường**. Đường: cleared snowy streets, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** chính: `winter_town_hall_08` ở Chợ đông; phụ: `winter_town_hall_08` ở Phố dân cư

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Công viên tuyết | người tuyết, xe trượt, thông | 135 | 36 | 68 | 20 | 29 | 9 | 2 | 0 | 299 |
| Chợ đông | quầy chợ dọc phố | 35 | 80 | 15 | 21 | 4 | 3 | 1 | 1 | 160 |
| Phố dân cư | nhà gỗ theo dãy | 24 | 30 | 13 | 18 | 10 | 11 | 8 | 1 | 115 |
| Khu nhà gỗ | nhà gỗ quanh công viên | 24 | 24 | 18 | 29 | 14 | 0 | 1 | 0 | 110 |
| Quảng trường | tòa thị chính | 25 | 33 | 28 | 13 | 4 | 9 | 4 | 0 | 116 |
| **Tổng** | | 243 | 203 | 142 | 101 | 61 | 32 | 16 | 2 | 800 |

**Seed:** MapSeed 3640221888, ShapeSeed 3640221889, RegionSeed 3640221890, ItemPlacementSeed 3640221891, DecorationSeed 3640221892

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 9 · Lâu đài cổ tích

**Bố cục (A_Natural):** U shape, khung 232 x 233 m. Người chơi bắt đầu ở **Vườn hoàng gia**; điểm nhấn chính ở **Lâu đài**. Đường: cobblestone paths, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** chính: `fairytale_castle_09` ở Lâu đài; phụ: `fairytale_castle_09` ở Quảng trường đài phun; phụ: `fairytale_castle_09` ở Tường thành; phụ: `fairytale_castle_09` ở Quảng trường đài phun

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Vườn hoàng gia | xu, bình phép, tượng | 99 | 73 | 28 | 19 | 16 | 4 | 2 | 0 | 241 |
| Quảng trường đài phun | đài phun quây vòng | 31 | 25 | 25 | 29 | 5 | 14 | 8 | 2 | 139 |
| Làng | rương, xe ngựa | 36 | 51 | 39 | 12 | 20 | 8 | 4 | 0 | 170 |
| Tường thành | tháp canh quây vòng | 17 | 17 | 13 | 27 | 12 | 20 | 8 | 1 | 115 |
| Lâu đài | lâu đài chính | 19 | 15 | 36 | 24 | 28 | 6 | 6 | 1 | 135 |
| **Tổng** | | 202 | 181 | 141 | 111 | 81 | 52 | 28 | 4 | 800 |

**Seed:** MapSeed 1704019987, ShapeSeed 1704019988, RegionSeed 1704019989, ItemPlacementSeed 1704019990, DecorationSeed 1704019991

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 10 · Công viên giải trí

**Bố cục (A_Natural):** multi-lobed landmass, khung 175 x 171 m. Người chơi bắt đầu ở **Cổng vào**; điểm nhấn chính ở **Sân vòng quay**. Đường: paved walkways, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** chính: `ferris_wheel_10` ở Phố quầy; phụ: `ferris_wheel_10` ở Khu trò lớn

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Cổng vào | vé, bỏng ngô | 148 | 54 | 14 | 1 | 0 | 4 | 1 | 0 | 222 |
| Phố quầy | xe đồ ăn và quầy dọc đường | 61 | 97 | 57 | 2 | 6 | 1 | 3 | 1 | 228 |
| Trò trẻ em | xe điện đụng, ngựa gỗ | 26 | 27 | 14 | 55 | 26 | 0 | 0 | 0 | 148 |
| Khu trò lớn | đu quay quây vòng | 28 | 17 | 14 | 16 | 3 | 12 | 6 | 1 | 97 |
| Sân vòng quay | vòng quay lớn | 34 | 23 | 30 | 5 | 4 | 7 | 2 | 0 | 105 |
| **Tổng** | | 297 | 218 | 129 | 79 | 39 | 24 | 12 | 2 | 800 |

**Seed:** MapSeed 2481474680, ShapeSeed 2481474681, RegionSeed 2481474682, ItemPlacementSeed 2481474683, DecorationSeed 2481474684

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel
