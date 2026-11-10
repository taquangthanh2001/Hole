# Báo cáo kiểm tra Map 1–10 (số lượng Excel được khóa)

Mỗi map được thử đúng diện tích trong Excel trước, sau đó tìm diện tích nhỏ nhất xếp vừa đúng số item. Diện tích tìm được chỉ là đề xuất, không thay đổi Excel. Vị trí item nằm trong `placements.json` và `placements.csv` của từng biến thể. Chưa dựng scene Unity nào.

**Ghi chú dữ liệu:** Map 1: có nhiều dòng trong Maps, dùng dòng 6

## Tổng hợp

| Map | Theme | Diện tích Excel (m²) | Nhỏ nhất xếp vừa (m²) | So với map lớn nhất hiện có | Tổng item | Tam giác nếu dùng ngân sách model | Kết quả | Lý do |
|---|---|---|---|---|---|---|---|---|
| Map 1 | Khu công nghiệp | 22,500 | 1,310,985 | 7.9 lần | 800 | 2.6 triệu | KHÔNG ĐẠT | item không xếp vừa diện tích trong Excel; mục tiêu vượt số item; hố kẹt cỡ khi ăn 60% mỗi loại |
| Map 2 | Bãi biển nghỉ dưỡng | 14,364 | 873,567 | 5.3 lần | 800 | 2.5 triệu | KHÔNG ĐẠT | item không xếp vừa diện tích trong Excel; mục tiêu vượt số item; hố kẹt cỡ khi ăn 60% mỗi loại |
| Map 3 | Đảo núi lửa | 0 | 735,794 | 4.5 lần | 800 | 2.4 triệu | KHÔNG ĐẠT | Excel chưa có khu vực cho map này; hố kẹt cỡ khi ăn 60% mỗi loại; dữ liệu item cần sửa |
| Map 4 | Thung lũng nấm | 0 | 517,591 | 3.1 lần | 800 | 2.4 triệu | KHÔNG ĐẠT | Excel chưa có khu vực cho map này; mục tiêu vượt số item; hố kẹt cỡ khi ăn 60% mỗi loại |
| Map 5 | Vườn thú | 0 | 463,346 | 2.8 lần | 800 | 2.2 triệu | KHÔNG ĐẠT | Excel chưa có khu vực cho map này; mục tiêu vượt số item; hố kẹt cỡ khi ăn 60% mỗi loại; dữ liệu item cần sửa |
| Map 6 | Sân bay | 0 | 720,796 | 4.4 lần | 800 | 2.3 triệu | KHÔNG ĐẠT | Excel chưa có khu vực cho map này; mục tiêu vượt số item; hố kẹt cỡ khi ăn 60% mỗi loại |
| Map 7 | Nông trại | 0 | 387,438 | 2.3 lần | 800 | 2.4 triệu | KHÔNG ĐẠT | Excel chưa có khu vực cho map này; hố kẹt cỡ khi ăn 60% mỗi loại |
| Map 8 | Thị trấn mùa đông | 0 | 550,983 | 3.3 lần | 800 | 2.4 triệu | KHÔNG ĐẠT | Excel chưa có khu vực cho map này; hố kẹt cỡ khi ăn 60% mỗi loại |
| Map 9 | Lâu đài cổ tích | 0 | 598,092 | 3.6 lần | 800 | 2.5 triệu | KHÔNG ĐẠT | Excel chưa có khu vực cho map này; hố kẹt cỡ khi ăn 60% mỗi loại |
| Map 10 | Công viên giải trí | 0 | 529,292 | 3.2 lần | 800 | 2.5 triệu | KHÔNG ĐẠT | Excel chưa có khu vực cho map này; mục tiêu vượt số item; hố kẹt cỡ khi ăn 60% mỗi loại; dữ liệu item cần sửa |

## Map 1 · Khu công nghiệp

- **Scene:** `L_Map1`; **tổng chân đế:** 516,328 m²; **số lượng L1–L8:** 20, 20, 20, 10, 20, 10, 200, 500
- **Mục tiêu:** `factory_worker_01` cần 30, có 20 (THIẾU 10); `speed_bump_01` cần 30, có 20 (THIẾU 10)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì kẹt ở cỡ 6 trước `shipping_container_01`, còn 730 item chưa nuốt được; ăn hết thì kẹt ở cỡ 8 trước `shipping_container_01`

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | rounded_rect | 1,845,657 | 1471 x 1332 | 800/800 | 0 | 0 | 0 | đạt | đạt | 69% | có | đạt |
| B_Dense | rounded_rect | 1,310,985 | 1290 x 1076 | 800/800 | 0 | 0 | 0 | đạt | đạt | 57% | chưa thử | đạt |
| C_Organic | L | 2,320,813 | 1774 x 1804 | 800/800 | 0 | 0 | 0 | đạt | đạt | 68% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `factory_worker_01` | 1 | 20 | 20 | 0 |
| `speed_bump_01` | 2 | 20 | 20 | 0 |
| `roadside_tree_01` | 3 | 20 | 20 | 0 |
| `forklift_01` | 4 | 10 | 10 | 0 |
| `shipping_container_01` | 5 | 20 | 20 | 0 |
| `semi_truck_01` | 6 | 10 | 10 | 0 |
| `warehouse_01` | 7 | 200 | 200 | 0 |
| `factory_building_01` | 8 | 500 | 500 | 0 |

## Map 2 · Bãi biển nghỉ dưỡng

- **Scene:** `L_Map2`; **tổng chân đế:** 333,207 m²; **số lượng L1–L8:** 25, 25, 25, 25, 25, 55, 120, 500
- **Mục tiêu:** `seashell_02` cần 30, có 25 (THIẾU 5); `beach_ball_02` cần 30, có 25 (THIẾU 5)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì kẹt ở cỡ 6 trước `speedboat_02`, còn 700 item chưa nuốt được; ăn hết thì kẹt ở cỡ 11 trước `lifeguard_tower_02`

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | crescent | 1,252,851 | 2141 x 1002 | 800/800 | 0 | 0 | 0 | đạt | đạt | 71% | có | đạt |
| B_Dense | oval | 873,567 | 1211 x 919 | 800/800 | 0 | 0 | 0 | đạt | đạt | 60% | chưa thử | đạt |
| C_Organic | crescent | 1,588,960 | 2341 x 1190 | 800/800 | 0 | 0 | 0 | đạt | đạt | 71% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `seashell_02` | 1 | 25 | 25 | 0 |
| `beach_ball_02` | 2 | 25 | 25 | 0 |
| `beach_chair_02` | 3 | 25 | 25 | 0 |
| `banana_boat_02` | 4 | 25 | 25 | 0 |
| `speedboat_02` | 5 | 25 | 25 | 0 |
| `lifeguard_tower_02` | 6 | 55 | 55 | 0 |
| `beach_cafe_02` | 7 | 120 | 120 | 0 |
| `resort_hotel_02` | 8 | 500 | 500 | 0 |

## Map 3 · Đảo núi lửa

- **Scene:** `L_Map3`; **tổng chân đế:** 284,819 m²; **số lượng L1–L8:** 30, 30, 20, 50, 20, 150, 200, 300
- **Mục tiêu:** `volcanic_crystal_03` cần 30, có 30 (đủ); `lava_rock_03` cần 30, có 30 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì kẹt ở cỡ 10 trước `tribal_watchtower_03`, còn 650 item chưa nuốt được; ăn hết thì kẹt ở cỡ 12 trước `tribal_watchtower_03`
- **Dữ liệu cần sửa:** `volcano_fortress_04` có hậu tố khác với map 03

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | organic | 1,046,247 | 1303 x 1164 | 800/800 | 0 | 0 | 0 | đạt | đạt | 65% | có | đạt |
| B_Dense | circle | 735,794 | 981 x 955 | 800/800 | 0 | 0 | 0 | đạt | đạt | 55% | chưa thử | đạt |
| C_Organic | lobed | 1,321,704 | 1528 x 1552 | 800/800 | 0 | 0 | 0 | đạt | đạt | 72% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `volcanic_crystal_03` | 1 | 30 | 30 | 0 |
| `lava_rock_03` | 2 | 30 | 30 | 0 |
| `charred_log_03` | 3 | 20 | 20 | 0 |
| `volcanic_boulder_03` | 4 | 50 | 50 | 0 |
| `wooden_coffin_03` | 5 | 20 | 20 | 0 |
| `tribal_watchtower_03` | 6 | 150 | 150 | 0 |
| `volcano_shrine_03` | 7 | 200 | 200 | 0 |
| `volcano_fortress_04` | 8 | 300 | 300 | 0 |

## Map 4 · Thung lũng nấm

- **Scene:** `L_Map4`; **tổng chân đế:** 193,579 m²; **số lượng L1–L8:** 20, 50, 30, 70, 30, 100, 200, 300
- **Mục tiêu:** `small_mushroom_04` cần 30, có 20 (THIẾU 10); `flower_cluster_04` cần 30, có 50 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì kẹt ở cỡ 11 trước `mushroom_hut_04`, còn 600 item chưa nuốt được; ăn hết thì đạt cỡ 115

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | lobed | 750,230 | 1134 x 1116 | 800/800 | 0 | 0 | 0 | đạt | đạt | 72% | có | đạt |
| B_Dense | oval | 517,591 | 916 x 720 | 800/800 | 0 | 0 | 0 | đạt | đạt | 55% | chưa thử | đạt |
| C_Organic | organic | 956,124 | 1156 x 1252 | 800/800 | 0 | 0 | 0 | đạt | đạt | 72% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `small_mushroom_04` | 1 | 20 | 20 | 0 |
| `flower_cluster_04` | 2 | 50 | 50 | 0 |
| `small_reptile_04` | 3 | 30 | 30 | 0 |
| `fantasy_tree_04` | 4 | 70 | 70 | 0 |
| `large_reptile_04` | 5 | 30 | 30 | 0 |
| `mushroom_hut_04` | 6 | 100 | 100 | 0 |
| `forest_cottage_04` | 7 | 200 | 200 | 0 |
| `mushroom_castle_04` | 8 | 300 | 300 | 0 |

## Map 5 · Vườn thú

- **Scene:** `L_Map5`; **tổng chân đế:** 171,784 m²; **số lượng L1–L8:** 20, 30, 40, 40, 70, 100, 200, 300
- **Mục tiêu:** `feed_bucket_05` cần 30, có 20 (THIẾU 10); `tortoise_05` cần 30, có 30 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì kẹt ở cỡ 6 trước `elephant_05`, còn 670 item chưa nuốt được; ăn hết thì đạt cỡ 108
- **Dữ liệu cần sửa:** `animal_feed_cart_05` không có kích thước, tạm dùng 6 m để tính

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | oval | 674,861 | 1080 x 796 | 800/800 | 0 | 0 | 0 | đạt | đạt | 68% | có | đạt |
| B_Dense | rounded_rect | 463,346 | 689 x 712 | 800/800 | 0 | 0 | 0 | đạt | đạt | 60% | chưa thử | đạt |
| C_Organic | lobed | 862,061 | 1283 x 1127 | 800/800 | 0 | 0 | 0 | đạt | đạt | 76% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `feed_bucket_05` | 1 | 20 | 20 | 0 |
| `tortoise_05` | 2 | 30 | 30 | 0 |
| `flamingo_05` | 3 | 40 | 40 | 0 |
| `zebra_05` | 4 | 40 | 40 | 0 |
| `elephant_05` | 5 | 70 | 70 | 0 |
| `animal_feed_cart_05` | 6 | 100 | 100 | 0 |
| `animal_shelter_05` | 7 | 200 | 200 | 0 |
| `zoo_safari_center_05` | 8 | 300 | 300 | 0 |

## Map 6 · Sân bay

- **Scene:** `L_Map6`; **tổng chân đế:** 284,648 m²; **số lượng L1–L8:** 20, 50, 50, 30, 50, 200, 200, 200
- **Mục tiêu:** `traffic_cone_06` cần 30, có 20 (THIẾU 10); `suitcase_06` cần 30, có 50 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì kẹt ở cỡ 7 trước `airport_shuttle_06`, còn 650 item chưa nuốt được; ăn hết thì kẹt ở cỡ 9 trước `airport_shuttle_06`

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | rounded_rect | 1,013,398 | 1124 x 958 | 800/800 | 0 | 0 | 0 | đạt | đạt | 65% | có | đạt |
| B_Dense | L | 720,796 | 959 x 960 | 800/800 | 0 | 0 | 0 | đạt | đạt | 56% | chưa thử | đạt |
| C_Organic | U | 1,273,491 | 1281 x 1317 | 800/800 | 0 | 0 | 0 | đạt | đạt | 71% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `traffic_cone_06` | 1 | 20 | 20 | 0 |
| `suitcase_06` | 2 | 50 | 50 | 0 |
| `luggage_cart_06` | 3 | 50 | 50 | 0 |
| `airport_tug_06` | 4 | 30 | 30 | 0 |
| `airport_shuttle_06` | 5 | 50 | 50 | 0 |
| `boarding_stairs_06` | 6 | 200 | 200 | 0 |
| `control_tower_06` | 7 | 200 | 200 | 0 |
| `airport_terminal_06` | 8 | 200 | 200 | 0 |

## Map 7 · Nông trại

- **Scene:** `L_Map7`; **tổng chân đế:** 144,236 m²; **số lượng L1–L8:** 40, 30, 30, 30, 70, 200, 200, 200
- **Mục tiêu:** `apple_07` cần 30, có 40 (đủ); `milk_bucket_07` cần 30, có 30 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì kẹt ở cỡ 12 trước `grain_silo_07`, còn 600 item chưa nuốt được; ăn hết thì đạt cỡ 101

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | rounded_rect | 563,429 | 770 x 778 | 800/800 | 0 | 0 | 0 | đạt | đạt | 71% | có | đạt |
| B_Dense | oval | 387,438 | 806 x 612 | 800/800 | 0 | 0 | 0 | đạt | đạt | 55% | chưa thử | đạt |
| C_Organic | organic | 719,130 | 1179 x 893 | 800/800 | 0 | 0 | 0 | đạt | đạt | 78% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `apple_07` | 1 | 40 | 40 | 0 |
| `milk_bucket_07` | 2 | 30 | 30 | 0 |
| `hay_bale_07` | 3 | 30 | 30 | 0 |
| `dairy_cow_07` | 4 | 30 | 30 | 0 |
| `tractor_07` | 5 | 70 | 70 | 0 |
| `grain_silo_07` | 6 | 200 | 200 | 0 |
| `barn_07` | 7 | 200 | 200 | 0 |
| `farmhouse_07` | 8 | 200 | 200 | 0 |

## Map 8 · Thị trấn mùa đông

- **Scene:** `L_Map8`; **tổng chân đế:** 207,641 m²; **số lượng L1–L8:** 50, 50, 30, 50, 20, 100, 200, 300
- **Mục tiêu:** `snowball_08` cần 30, có 50 (đủ); `gift_box_08` cần 30, có 50 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì kẹt ở cỡ 6 trước `snow_pine_tree_08`, còn 650 item chưa nuốt được; ăn hết thì đạt cỡ 117

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | circle | 795,334 | 970 x 1043 | 800/800 | 0 | 0 | 0 | đạt | đạt | 72% | có | đạt |
| B_Dense | oval | 550,983 | 977 x 719 | 800/800 | 0 | 0 | 0 | đạt | đạt | 55% | chưa thử | đạt |
| C_Organic | lobed | 1,011,705 | 1429 x 1262 | 800/800 | 0 | 0 | 0 | đạt | đạt | 72% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `snowball_08` | 1 | 50 | 50 | 0 |
| `gift_box_08` | 2 | 50 | 50 | 0 |
| `snowman_08` | 3 | 30 | 30 | 0 |
| `snow_pine_tree_08` | 4 | 50 | 50 | 0 |
| `wooden_sled_08` | 5 | 20 | 20 | 0 |
| `winter_market_stall_08` | 6 | 100 | 100 | 0 |
| `winter_cabin_08` | 7 | 200 | 200 | 0 |
| `winter_town_hall_08` | 8 | 300 | 300 | 0 |

## Map 9 · Lâu đài cổ tích

- **Scene:** `L_Map9`; **tổng chân đế:** 232,941 m²; **số lượng L1–L8:** 30, 30, 50, 50, 40, 200, 200, 200
- **Mục tiêu:** `gold_coin_09` cần 30, có 30 (đủ); `magic_potion_09` cần 30, có 30 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì kẹt ở cỡ 11 trước `castle_watchtower_09`, còn 600 item chưa nuốt được; ăn hết thì đạt cỡ 121

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | circle | 847,800 | 1077 x 1002 | 800/800 | 0 | 0 | 0 | đạt | đạt | 68% | có | đạt |
| B_Dense | rounded_rect | 598,092 | 826 x 767 | 800/800 | 0 | 0 | 0 | đạt | đạt | 54% | chưa thử | đạt |
| C_Organic | U | 1,069,487 | 1154 x 1160 | 800/800 | 0 | 0 | 0 | đạt | đạt | 73% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `gold_coin_09` | 1 | 30 | 30 | 0 |
| `magic_potion_09` | 2 | 30 | 30 | 0 |
| `treasure_chest_09` | 3 | 50 | 50 | 0 |
| `knight_statue_09` | 4 | 50 | 50 | 0 |
| `royal_carriage_09` | 5 | 40 | 40 | 0 |
| `castle_watchtower_09` | 6 | 200 | 200 | 0 |
| `stone_fountain_09` | 7 | 200 | 200 | 0 |
| `fairytale_castle_09` | 8 | 200 | 200 | 0 |

## Map 10 · Công viên giải trí

- **Scene:** `L_Map10`; **tổng chân đế:** 203,835 m²; **số lượng L1–L8:** 20, 30, 50, 50, 50, 200, 200, 200
- **Mục tiêu:** `ticket_10` cần 30, có 20 (THIẾU 10); `popcorn_bucket_10` cần 30, có 30 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì kẹt ở cỡ 9 trước `game_booth_10`, còn 600 item chưa nuốt được; ăn hết thì đạt cỡ 114
- **Dữ liệu cần sửa:** `carousel_10` có dấu cách thừa trong tên

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | lobed | 754,997 | 1040 x 1220 | 800/800 | 0 | 0 | 0 | đạt | đạt | 67% | có | đạt |
| B_Dense | circle | 529,292 | 826 x 816 | 800/800 | 0 | 0 | 0 | đạt | đạt | 51% | chưa thử | đạt |
| C_Organic | U | 955,191 | 1104 x 1093 | 800/800 | 0 | 0 | 0 | đạt | đạt | 75% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `ticket_10` | 1 | 20 | 20 | 0 |
| `popcorn_bucket_10` | 2 | 30 | 30 | 0 |
| `food_cart_10` | 3 | 50 | 50 | 0 |
| `bumper_car_10` | 4 | 50 | 50 | 0 |
| `carousel_horse_10` | 5 | 50 | 50 | 0 |
| `game_booth_10` | 6 | 200 | 200 | 0 |
| `carousel_10` | 7 | 200 | 200 | 0 |
| `ferris_wheel_10` | 8 | 200 | 200 | 0 |
