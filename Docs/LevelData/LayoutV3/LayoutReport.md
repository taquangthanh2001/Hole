# Bố cục V3: khu chức năng cho Map 1–10

Nguồn: `Docs/LevelData/LevelConfig_800item.xlsx` (số lượng và kích thước đã duyệt, không đổi). Ảnh AI chỉ để minh họa; số lượng và vị trí chính xác nằm trong `placements.json` và scene Unity.

## Tổng hợp

| Map | Theme | Biến thể | Hình | Diện tích (m²) | Nới đất | Dày / vừa / thoáng | Item | Va chạm | Đường nối | Spawn | Chạy lại giống hệt |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Map 1 | Khu công nghiệp | A_Natural | L | 52,900 | không | 40% / 34% / 26% | 800/800 | 0 | đạt | đạt | có |
| Map 1 | Khu công nghiệp | B_Clustered | rounded_rect | 52,900 | không | 44% / 27% / 30% | 800/800 | 0 | đạt | đạt | có |
| Map 1 | Khu công nghiệp | C_Organic | poly | 52,900 | không | 41% / 33% / 26% | 800/800 | 0 | đạt | đạt | có |
| Map 2 | Bãi biển nghỉ dưỡng | A_Natural | crescent | 22,100 | không | 42% / 37% / 20% | 800/800 | 0 | đạt | đạt | có |
| Map 2 | Bãi biển nghỉ dưỡng | B_Clustered | crescent | 24,310 | x1.10 | 49% / 24% / 27% | 800/800 | 0 | đạt | đạt | có |
| Map 2 | Bãi biển nghỉ dưỡng | C_Organic | organic | 24,310 | x1.10 | 47% / 36% / 17% | 800/800 | 0 | đạt | đạt | có |
| Map 3 | Đảo núi lửa | A_Natural | organic | 39,900 | không | 47% / 32% / 22% | 800/800 | 0 | đạt | đạt | có |
| Map 3 | Đảo núi lửa | B_Clustered | lobed | 43,890 | x1.10 | 42% / 28% / 31% | 800/800 | 0 | đạt | đạt | có |
| Map 3 | Đảo núi lửa | C_Organic | poly | 43,890 | x1.10 | 41% / 27% / 32% | 800/800 | 0 | đạt | đạt | có |
| Map 4 | Thung lũng nấm | A_Natural | lobed | 24,750 | x1.10 | 50% / 34% / 16% | 800/800 | 0 | đạt | đạt | có |
| Map 4 | Thung lũng nấm | B_Clustered | organic | 24,750 | x1.10 | 48% / 33% / 19% | 800/800 | 0 | đạt | đạt | có |
| Map 4 | Thung lũng nấm | C_Organic | lobed | 27,225 | x1.21 | 46% / 29% / 25% | 800/800 | 0 | đạt | đạt | có |
| Map 5 | Vườn thú | A_Natural | oval | 21,000 | không | 20% / 40% / 40% | 800/800 | 0 | đạt | đạt | có |
| Map 5 | Vườn thú | B_Clustered | rounded_rect | 21,000 | không | 25% / 25% / 50% | 800/800 | 0 | đạt | đạt | có |
| Map 5 | Vườn thú | C_Organic | lobed | 21,000 | không | 21% / 39% / 40% | 800/800 | 0 | đạt | đạt | có |
| Map 6 | Sân bay | A_Natural | rounded_rect | 56,000 | không | 41% / 13% / 46% | 800/800 | 0 | đạt | đạt | có |
| Map 6 | Sân bay | B_Clustered | L | 56,000 | không | 40% / 14% / 45% | 800/800 | 0 | đạt | đạt | có |
| Map 6 | Sân bay | C_Organic | U | 61,600 | x1.10 | 38% / 15% / 48% | 800/800 | 0 | đạt | đạt | có |
| Map 7 | Nông trại | A_Natural | poly | 37,800 | không | 43% / 30% / 28% | 800/800 | 0 | đạt | đạt | có |
| Map 7 | Nông trại | B_Clustered | rounded_rect | 37,800 | không | 43% / 24% / 33% | 800/800 | 0 | đạt | đạt | có |
| Map 7 | Nông trại | C_Organic | organic | 41,580 | x1.10 | 39% / 29% / 32% | 800/800 | 0 | đạt | đạt | có |
| Map 8 | Thị trấn mùa đông | A_Natural | circle | 27,200 | không | 45% / 27% / 28% | 800/800 | 0 | đạt | đạt | có |
| Map 8 | Thị trấn mùa đông | B_Clustered | oval | 27,200 | không | 46% / 24% / 31% | 800/800 | 0 | đạt | đạt | có |
| Map 8 | Thị trấn mùa đông | C_Organic | lobed | 27,200 | không | 47% / 25% / 28% | 800/800 | 0 | đạt | đạt | có |
| Map 9 | Lâu đài cổ tích | A_Natural | U | 43,700 | không | 37% / 33% / 30% | 800/800 | 0 | đạt | đạt | có |
| Map 9 | Lâu đài cổ tích | B_Clustered | circle | 43,700 | không | 36% / 34% / 30% | 800/800 | 0 | đạt | đạt | có |
| Map 9 | Lâu đài cổ tích | C_Organic | organic | 43,700 | không | 36% / 34% / 30% | 800/800 | 0 | đạt | đạt | có |
| Map 10 | Công viên giải trí | A_Natural | lobed | 22,100 | không | 19% / 24% / 57% | 800/800 | 0 | đạt | đạt | có |
| Map 10 | Công viên giải trí | B_Clustered | U | 22,100 | không | 19% / 21% / 60% | 800/800 | 0 | đạt | đạt | có |
| Map 10 | Công viên giải trí | C_Organic | poly | 22,100 | không | 16% / 28% / 55% | 800/800 | 0 | đạt | đạt | có |

## Map 1 · Khu công nghiệp

**Bố cục (A_Natural):** L shape, khung 267 x 270 m. Người chơi bắt đầu ở **Đường logistics**; điểm nhấn chính ở **Tổ hợp nhà máy**. Đường: asphalt roads with lane markings, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** phụ: `factory_building_01` ở Khu nhà kho; chính: `factory_building_01` ở Tổ hợp nhà máy

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Đường logistics | cổng vào, đường vận chuyển | 80 | 70 | 33 | 15 | 11 | 7 | 6 | 0 | 222 |
| Khu bốc dỡ | xe nâng và xe tải chờ hàng | 51 | 28 | 27 | 49 | 10 | 12 | 6 | 0 | 183 |
| Bãi container | container xếp theo khối | 28 | 43 | 31 | 21 | 21 | 18 | 3 | 0 | 165 |
| Khu nhà kho | nhà kho xếp thành dãy | 24 | 12 | 10 | 13 | 28 | 12 | 3 | 1 | 103 |
| Tổ hợp nhà máy | nhà máy chính | 17 | 27 | 39 | 12 | 10 | 11 | 10 | 1 | 127 |
| **Tổng** | | 200 | 180 | 140 | 110 | 80 | 60 | 28 | 2 | 800 |

**Seed:** MapSeed 2991488785, ShapeSeed 2991488786, RegionSeed 2991488787, ItemPlacementSeed 2991488788, DecorationSeed 2991488789

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 2 · Bãi biển nghỉ dưỡng

**Bố cục (A_Natural):** crescent, khung 280 x 135 m. Người chơi bắt đầu ở **Bãi tắm**; điểm nhấn chính ở **Khu khách sạn**. Đường: pale sandy paths, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** phụ: `resort_hotel_02` ở Phố ven biển; chính: `resort_hotel_02` ở Khu khách sạn

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Bãi tắm | ghế nằm, vỏ sò, bóng | 95 | 82 | 63 | 28 | 15 | 8 | 1 | 0 | 292 |
| Khu đồ chơi biển | thuyền chuối và trò nước | 55 | 42 | 24 | 26 | 6 | 6 | 4 | 0 | 163 |
| Bến thuyền | ca nô ven đường bến | 45 | 26 | 15 | 21 | 21 | 7 | 3 | 0 | 138 |
| Phố ven biển | quán cà phê dọc đường | 24 | 33 | 25 | 20 | 12 | 11 | 4 | 1 | 130 |
| Khu khách sạn | khách sạn nghỉ dưỡng | 21 | 17 | 13 | 5 | 6 | 8 | 6 | 1 | 77 |
| **Tổng** | | 240 | 200 | 140 | 100 | 60 | 40 | 18 | 2 | 800 |

**Seed:** MapSeed 2611720165, ShapeSeed 2611720166, RegionSeed 2611720167, ItemPlacementSeed 2611720168, DecorationSeed 2611720169

**Còn lại:** phải nới đất so với Excel ở ít nhất một biến thể; chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 3 · Đảo núi lửa

**Bố cục (A_Natural):** organic island, khung 242 x 256 m. Người chơi bắt đầu ở **Bãi tro**; điểm nhấn chính ở **Pháo đài**. Đường: pale volcanic stone paths, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** phụ: `volcano_fortress_03` ở Đền tế lửa; chính: `volcano_fortress_03` ở Pháo đài

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Bãi tro | tinh thể, gỗ cháy | 73 | 51 | 62 | 12 | 12 | 14 | 5 | 0 | 229 |
| Mỏ pha lê | cụm tinh thể và đá | 68 | 49 | 13 | 28 | 11 | 10 | 5 | 0 | 184 |
| Đá dung nham | tảng đá lớn | 17 | 44 | 20 | 43 | 16 | 9 | 2 | 0 | 151 |
| Làng bộ lạc | tháp canh quây thành làng | 15 | 20 | 23 | 9 | 15 | 13 | 4 | 0 | 99 |
| Đền tế lửa | đền quây quanh sân | 13 | 13 | 11 | 9 | 15 | 9 | 8 | 1 | 79 |
| Pháo đài | pháo đài chính | 14 | 3 | 11 | 9 | 11 | 5 | 4 | 1 | 58 |
| **Tổng** | | 200 | 180 | 140 | 110 | 80 | 60 | 28 | 2 | 800 |

**Seed:** MapSeed 3339442961, ShapeSeed 3339442962, RegionSeed 3339442963, ItemPlacementSeed 3339442964, DecorationSeed 3339442965

**Còn lại:** phải nới đất so với Excel ở ít nhất một biến thể; chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 4 · Thung lũng nấm

**Bố cục (A_Natural):** multi-lobed landmass, khung 192 x 217 m. Người chơi bắt đầu ở **Đồng nấm**; điểm nhấn chính ở **Khu lâu đài**. Đường: winding forest trails, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** phụ: `mushroom_castle_04` ở Lùm nấm lớn; chính: `mushroom_castle_04` ở Khu lâu đài

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Đồng nấm | nấm nhỏ, hoa | 120 | 89 | 46 | 15 | 9 | 7 | 2 | 0 | 288 |
| Rừng phép | cây cổ tích, bò sát | 40 | 40 | 46 | 39 | 18 | 8 | 2 | 0 | 193 |
| Làng nấm | nhà nấm thành xóm | 25 | 31 | 17 | 11 | 7 | 17 | 4 | 0 | 112 |
| Lùm nấm lớn | nhà gỗ và lùm nấm | 32 | 24 | 15 | 17 | 12 | 5 | 3 | 1 | 109 |
| Khu lâu đài | lâu đài nấm | 23 | 16 | 16 | 18 | 14 | 3 | 7 | 1 | 98 |
| **Tổng** | | 240 | 200 | 140 | 100 | 60 | 40 | 18 | 2 | 800 |

**Seed:** MapSeed 2557686174, ShapeSeed 2557686175, RegionSeed 2557686176, ItemPlacementSeed 2557686177, DecorationSeed 2557686178

**Còn lại:** phải nới đất so với Excel ở ít nhất một biến thể; chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 5 · Vườn thú

**Bố cục (A_Natural):** oval, khung 190 x 141 m. Người chơi bắt đầu ở **Cổng vườn**; điểm nhấn chính ở **Trung tâm vườn**. Đường: pale visitor walkways, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** phụ: `zoo_safari_center_05` ở Thảo nguyên; chính: `zoo_safari_center_05` ở Trung tâm vườn

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Cổng vườn | cổng và xe bán đồ ăn | 138 | 61 | 4 | 16 | 3 | 3 | 1 | 0 | 226 |
| Chuồng thú nhỏ | rùa và xô thức ăn | 80 | 113 | 33 | 0 | 4 | 3 | 2 | 0 | 235 |
| Đầm chim | hồng hạc | 28 | 17 | 78 | 18 | 6 | 5 | 1 | 0 | 153 |
| Thảo nguyên | ngựa vằn và voi | 19 | 13 | 3 | 25 | 22 | 5 | 2 | 1 | 90 |
| Trung tâm vườn | nhà điều hành | 35 | 16 | 12 | 21 | 5 | 4 | 2 | 1 | 96 |
| **Tổng** | | 300 | 220 | 130 | 80 | 40 | 20 | 8 | 2 | 800 |

**Seed:** MapSeed 1319982703, ShapeSeed 1319982704, RegionSeed 1319982705, ItemPlacementSeed 1319982706, DecorationSeed 1319982707

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 6 · Sân bay

**Bố cục (A_Natural):** asymmetric rounded platform, khung 225 x 264 m. Người chơi bắt đầu ở **Bãi hành lý**; điểm nhấn chính ở **Nhà ga**. Đường: service roads with yellow lines, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** phụ: `airport_terminal_06` ở Hạ tầng tháp; chính: `airport_terminal_06` ở Nhà ga

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Bãi hành lý | vali, xe đẩy | 81 | 116 | 35 | 20 | 15 | 11 | 4 | 0 | 282 |
| Khu xe mặt đất | xe kéo, xe buýt | 58 | 18 | 23 | 21 | 5 | 8 | 8 | 0 | 141 |
| Sân đỗ dịch vụ | thang và xe phục vụ | 18 | 19 | 32 | 17 | 23 | 17 | 3 | 0 | 129 |
| Hạ tầng tháp | tháp kiểm soát | 21 | 1 | 23 | 25 | 14 | 10 | 8 | 1 | 103 |
| Nhà ga | nhà ga chính | 22 | 26 | 27 | 27 | 23 | 14 | 5 | 1 | 145 |
| **Tổng** | | 200 | 180 | 140 | 110 | 80 | 60 | 28 | 2 | 800 |

**Seed:** MapSeed 3039172662, ShapeSeed 3039172663, RegionSeed 3039172664, ItemPlacementSeed 3039172665, DecorationSeed 3039172666

**Còn lại:** phải nới đất so với Excel ở ít nhất một biến thể; chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 7 · Nông trại

**Bố cục (A_Natural):** irregular polygon, khung 222 x 234 m. Người chơi bắt đầu ở **Vườn táo**; điểm nhấn chính ở **Sân trại**. Đường: farm dirt roads, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** phụ: `farmhouse_07` ở Kho máy; chính: `farmhouse_07` ở Sân trại

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Vườn táo | táo, xô sữa | 113 | 34 | 0 | 0 | 13 | 10 | 5 | 0 | 175 |
| Đồng ruộng | kiện rơm, máy kéo | 38 | 26 | 75 | 22 | 13 | 9 | 2 | 0 | 185 |
| Bãi chăn | bò sữa | 13 | 68 | 38 | 57 | 17 | 10 | 5 | 0 | 208 |
| Kho máy | silo và máy móc | 15 | 19 | 13 | 8 | 28 | 17 | 5 | 1 | 106 |
| Sân trại | chuồng và nhà trại | 21 | 33 | 14 | 23 | 9 | 14 | 11 | 1 | 126 |
| **Tổng** | | 200 | 180 | 140 | 110 | 80 | 60 | 28 | 2 | 800 |

**Seed:** MapSeed 3047442476, ShapeSeed 3047442477, RegionSeed 3047442478, ItemPlacementSeed 3047442479, DecorationSeed 3047442480

**Còn lại:** phải nới đất so với Excel ở ít nhất một biến thể; chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 8 · Thị trấn mùa đông

**Bố cục (A_Natural):** near circle, khung 188 x 185 m. Người chơi bắt đầu ở **Công viên tuyết**; điểm nhấn chính ở **Quảng trường**. Đường: cleared snowy streets, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** phụ: `winter_town_hall_08` ở Khu nhà gỗ; chính: `winter_town_hall_08` ở Quảng trường

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Công viên tuyết | người tuyết, xe trượt, thông | 136 | 41 | 69 | 16 | 30 | 7 | 1 | 0 | 300 |
| Chợ đông | quầy chợ dọc phố | 35 | 61 | 17 | 29 | 4 | 5 | 1 | 0 | 152 |
| Phố dân cư | nhà gỗ theo dãy | 21 | 25 | 12 | 23 | 10 | 7 | 8 | 0 | 106 |
| Khu nhà gỗ | nhà gỗ quanh công viên | 29 | 17 | 11 | 17 | 11 | 7 | 5 | 1 | 98 |
| Quảng trường | tòa thị chính | 19 | 56 | 31 | 15 | 5 | 14 | 3 | 1 | 144 |
| **Tổng** | | 240 | 200 | 140 | 100 | 60 | 40 | 18 | 2 | 800 |

**Seed:** MapSeed 3640221888, ShapeSeed 3640221889, RegionSeed 3640221890, ItemPlacementSeed 3640221891, DecorationSeed 3640221892

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 9 · Lâu đài cổ tích

**Bố cục (A_Natural):** U shape, khung 234 x 232 m. Người chơi bắt đầu ở **Vườn hoàng gia**; điểm nhấn chính ở **Lâu đài**. Đường: cobblestone paths, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** phụ: `fairytale_castle_09` ở Tường thành; chính: `fairytale_castle_09` ở Lâu đài

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Vườn hoàng gia | xu, bình phép, tượng | 94 | 59 | 27 | 17 | 14 | 6 | 6 | 0 | 223 |
| Quảng trường đài phun | đài phun quây vòng | 35 | 40 | 28 | 36 | 18 | 5 | 7 | 0 | 169 |
| Làng | rương, xe ngựa | 32 | 46 | 36 | 14 | 15 | 16 | 2 | 0 | 161 |
| Tường thành | tháp canh quây vòng | 19 | 17 | 14 | 21 | 9 | 23 | 5 | 1 | 109 |
| Lâu đài | lâu đài chính | 20 | 18 | 35 | 22 | 24 | 10 | 8 | 1 | 138 |
| **Tổng** | | 200 | 180 | 140 | 110 | 80 | 60 | 28 | 2 | 800 |

**Seed:** MapSeed 1130616659, ShapeSeed 1130616660, RegionSeed 1130616661, ItemPlacementSeed 1130616662, DecorationSeed 1130616663

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel

## Map 10 · Công viên giải trí

**Bố cục (A_Natural):** multi-lobed landmass, khung 175 x 171 m. Người chơi bắt đầu ở **Cổng vào**; điểm nhấn chính ở **Sân vòng quay**. Đường: paved walkways, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.

**Điểm nhấn:** phụ: `ferris_wheel_10` ở Khu trò lớn; chính: `ferris_wheel_10` ở Sân vòng quay

| Khu | Vai trò | L1 | L2 | L3 | L4 | L5 | L6 | L7 | L8 | Tổng |
|---|---|---|---|---|---|---|---|---|---|---|
| Cổng vào | vé, bỏng ngô | 146 | 71 | 21 | 1 | 1 | 5 | 1 | 0 | 246 |
| Phố quầy | xe đồ ăn và quầy dọc đường | 63 | 87 | 63 | 0 | 1 | 4 | 1 | 0 | 219 |
| Trò trẻ em | xe điện đụng, ngựa gỗ | 22 | 20 | 13 | 57 | 27 | 2 | 2 | 0 | 143 |
| Khu trò lớn | đu quay quây vòng | 36 | 22 | 10 | 15 | 8 | 3 | 3 | 1 | 98 |
| Sân vòng quay | vòng quay lớn | 33 | 20 | 23 | 7 | 3 | 6 | 1 | 1 | 94 |
| **Tổng** | | 300 | 220 | 130 | 80 | 40 | 20 | 8 | 2 | 800 |

**Seed:** MapSeed 2481474680, ShapeSeed 2481474681, RegionSeed 2481474682, ItemPlacementSeed 2481474683, DecorationSeed 2481474684

**Còn lại:** chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel
