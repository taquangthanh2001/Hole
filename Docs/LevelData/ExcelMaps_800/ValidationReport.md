# Báo cáo kiểm tra Map 1–10 (số lượng Excel được khóa)

Mỗi map được thử đúng diện tích trong Excel trước, sau đó tìm diện tích nhỏ nhất xếp vừa đúng số item. Diện tích tìm được chỉ là đề xuất, không thay đổi Excel. Vị trí item nằm trong `placements.json` và `placements.csv` của từng biến thể. Chưa dựng scene Unity nào.

## Tổng hợp

| Map | Theme | Diện tích Excel (m²) | Nhỏ nhất xếp vừa (m²) | So với map lớn nhất hiện có | Tổng item | Tam giác nếu dùng ngân sách model | Kết quả | Lý do |
|---|---|---|---|---|---|---|---|---|
| Map 1 | Khu công nghiệp | 52,900 | 52,900 | 0.3 lần | 800 | 1.2 triệu | ĐẠT |  |
| Map 2 | Bãi biển nghỉ dưỡng | 22,100 | 22,100 | 0.1 lần | 800 | 1.0 triệu | ĐẠT |  |
| Map 3 | Đảo núi lửa | 39,900 | 39,900 | 0.2 lần | 800 | 1.0 triệu | ĐẠT |  |
| Map 4 | Thung lũng nấm | 22,500 | 21,789 | 0.1 lần | 800 | 1.2 triệu | ĐẠT |  |
| Map 5 | Vườn thú | 21,000 | 21,000 | 0.1 lần | 800 | 0.8 triệu | ĐẠT |  |
| Map 6 | Sân bay | 56,000 | 56,000 | 0.3 lần | 800 | 1.5 triệu | ĐẠT |  |
| Map 7 | Nông trại | 37,800 | 37,800 | 0.2 lần | 800 | 1.1 triệu | ĐẠT |  |
| Map 8 | Thị trấn mùa đông | 27,200 | 27,200 | 0.2 lần | 800 | 1.1 triệu | ĐẠT |  |
| Map 9 | Lâu đài cổ tích | 43,700 | 43,700 | 0.3 lần | 800 | 1.4 triệu | ĐẠT |  |
| Map 10 | Công viên giải trí | 22,100 | 22,100 | 0.1 lần | 800 | 1.2 triệu | ĐẠT |  |

## Map 1 · Khu công nghiệp

- **Scene:** `L_Map1`; **tổng chân đế:** 18,736 m²; **số lượng L1–L8:** 200, 180, 140, 110, 80, 60, 28, 2
- **Mục tiêu:** `factory_worker_01` cần 30, có 200 (đủ); `speed_bump_01` cần 30, có 180 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì đạt cỡ 37; ăn hết thì đạt cỡ 48
- **GrowthCost cần để nuốt hết khi ăn 60%:** 3

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | rounded_rect | 52,900 | 246 x 228 | 800/800 | 0 | 0 | 0 | đạt | đạt | 57% | có | đạt |
| B_Dense | rounded_rect | 52,900 | 254 x 220 | 800/800 | 0 | 0 | 0 | đạt | đạt | 58% | chưa thử | đạt |
| C_Organic | L | 52,900 | 267 x 270 | 800/800 | 0 | 0 | 0 | đạt | đạt | 57% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `factory_worker_01` | 1 | 200 | 200 | 0 |
| `speed_bump_01` | 2 | 180 | 180 | 0 |
| `roadside_tree_01` | 3 | 140 | 140 | 0 |
| `forklift_01` | 4 | 110 | 110 | 0 |
| `shipping_container_01` | 5 | 80 | 80 | 0 |
| `semi_truck_01` | 6 | 60 | 60 | 0 |
| `warehouse_01` | 7 | 28 | 28 | 0 |
| `factory_building_01` | 8 | 2 | 2 | 0 |

## Map 2 · Bãi biển nghỉ dưỡng

- **Scene:** `L_Map2`; **tổng chân đế:** 6,748 m²; **số lượng L1–L8:** 240, 200, 140, 100, 60, 40, 18, 2
- **Mục tiêu:** `seashell_02` cần 30, có 240 (đủ); `beach_ball_02` cần 30, có 200 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì đạt cỡ 24; ăn hết thì đạt cỡ 30
- **GrowthCost cần để nuốt hết khi ăn 60%:** 3

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | crescent | 29,092 | 326 x 153 | 800/800 | 0 | 0 | 0 | đạt | đạt | 66% | có | đạt |
| B_Dense | oval | 22,100 | 193 x 146 | 800/800 | 0 | 0 | 0 | đạt | đạt | 56% | chưa thử | đạt |
| C_Organic | crescent | 37,459 | 359 x 183 | 800/800 | 0 | 0 | 0 | đạt | đạt | 73% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `seashell_02` | 1 | 240 | 240 | 0 |
| `beach_ball_02` | 2 | 200 | 200 | 0 |
| `beach_chair_02` | 3 | 140 | 140 | 0 |
| `banana_boat_02` | 4 | 100 | 100 | 0 |
| `speedboat_02` | 5 | 60 | 60 | 0 |
| `lifeguard_tower_02` | 6 | 40 | 40 | 0 |
| `beach_cafe_02` | 7 | 18 | 18 | 0 |
| `resort_hotel_02` | 8 | 2 | 2 | 0 |

## Map 3 · Đảo núi lửa

- **Scene:** `L_Map3`; **tổng chân đế:** 12,783 m²; **số lượng L1–L8:** 200, 180, 140, 110, 80, 60, 28, 2
- **Mục tiêu:** `volcanic_crystal_03` cần 30, có 200 (đủ); `lava_rock_03` cần 30, có 180 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì đạt cỡ 29; ăn hết thì đạt cỡ 37
- **GrowthCost cần để nuốt hết khi ăn 60%:** 3

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | organic | 39,900 | 222 x 246 | 800/800 | 0 | 0 | 0 | đạt | đạt | 54% | có | đạt |
| B_Dense | circle | 39,900 | 229 x 222 | 800/800 | 0 | 0 | 0 | đạt | đạt | 54% | chưa thử | đạt |
| C_Organic | lobed | 39,900 | 249 x 241 | 800/800 | 0 | 0 | 0 | đạt | đạt | 53% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `volcanic_crystal_03` | 1 | 200 | 200 | 0 |
| `lava_rock_03` | 2 | 180 | 180 | 0 |
| `charred_log_03` | 3 | 140 | 140 | 0 |
| `volcanic_boulder_03` | 4 | 110 | 110 | 0 |
| `wooden_coffin_03` | 5 | 80 | 80 | 0 |
| `tribal_watchtower_03` | 6 | 60 | 60 | 0 |
| `volcano_shrine_03` | 7 | 28 | 28 | 0 |
| `volcano_fortress_03` | 8 | 2 | 2 | 0 |

## Map 4 · Thung lũng nấm

- **Scene:** `L_Map4`; **tổng chân đế:** 7,305 m²; **số lượng L1–L8:** 240, 200, 140, 100, 60, 40, 18, 2
- **Mục tiêu:** `small_mushroom_04` cần 30, có 240 (đủ); `flower_cluster_04` cần 30, có 200 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì đạt cỡ 24; ăn hết thì đạt cỡ 31
- **GrowthCost cần để nuốt hết khi ăn 60%:** 3

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | lobed | 22,500 | 166 x 206 | 800/800 | 0 | 0 | 0 | đạt | đạt | 53% | có | đạt |
| B_Dense | oval | 21,789 | 177 x 157 | 800/800 | 0 | 0 | 0 | đạt | đạt | 53% | chưa thử | đạt |
| C_Organic | organic | 22,500 | 195 x 183 | 800/800 | 0 | 0 | 0 | đạt | đạt | 53% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `small_mushroom_04` | 1 | 240 | 240 | 0 |
| `flower_cluster_04` | 2 | 200 | 200 | 0 |
| `small_reptile_04` | 3 | 140 | 140 | 0 |
| `fantasy_tree_04` | 4 | 100 | 100 | 0 |
| `large_reptile_04` | 5 | 60 | 60 | 0 |
| `mushroom_hut_04` | 6 | 40 | 40 | 0 |
| `forest_cottage_04` | 7 | 18 | 18 | 0 |
| `mushroom_castle_04` | 8 | 2 | 2 | 0 |

## Map 5 · Vườn thú

- **Scene:** `L_Map5`; **tổng chân đế:** 2,564 m²; **số lượng L1–L8:** 300, 220, 130, 80, 40, 20, 8, 2
- **Mục tiêu:** `feed_bucket_05` cần 30, có 300 (đủ); `tortoise_05` cần 30, có 220 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì đạt cỡ 18; ăn hết thì đạt cỡ 23
- **GrowthCost cần để nuốt hết khi ăn 60%:** 3

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | oval | 21,000 | 196 x 137 | 800/800 | 0 | 0 | 0 | đạt | đạt | 80% | có | đạt |
| B_Dense | rounded_rect | 21,000 | 141 x 157 | 800/800 | 0 | 0 | 0 | đạt | đạt | 80% | chưa thử | đạt |
| C_Organic | lobed | 21,000 | 190 x 197 | 800/800 | 0 | 0 | 0 | đạt | đạt | 80% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `feed_bucket_05` | 1 | 300 | 300 | 0 |
| `tortoise_05` | 2 | 220 | 220 | 0 |
| `flamingo_05` | 3 | 130 | 130 | 0 |
| `zebra_05` | 4 | 80 | 80 | 0 |
| `elephant_05` | 5 | 40 | 40 | 0 |
| `animal_feed_cart_05` | 6 | 20 | 20 | 0 |
| `animal_shelter_05` | 7 | 8 | 8 | 0 |
| `zoo_safari_center_05` | 8 | 2 | 2 | 0 |

## Map 6 · Sân bay

- **Scene:** `L_Map6`; **tổng chân đế:** 17,774 m²; **số lượng L1–L8:** 200, 180, 140, 110, 80, 60, 28, 2
- **Mục tiêu:** `traffic_cone_06` cần 30, có 200 (đủ); `suitcase_06` cần 30, có 180 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì đạt cỡ 37; ăn hết thì đạt cỡ 48
- **GrowthCost cần để nuốt hết khi ăn 60%:** 3

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | rounded_rect | 56,000 | 268 x 222 | 800/800 | 0 | 0 | 0 | đạt | đạt | 56% | có | đạt |
| B_Dense | L | 56,000 | 272 x 269 | 800/800 | 0 | 0 | 0 | đạt | đạt | 56% | chưa thử | đạt |
| C_Organic | U | 56,000 | 274 x 275 | 800/800 | 0 | 0 | 0 | đạt | đạt | 55% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `traffic_cone_06` | 1 | 200 | 200 | 0 |
| `suitcase_06` | 2 | 180 | 180 | 0 |
| `luggage_cart_06` | 3 | 140 | 140 | 0 |
| `airport_tug_06` | 4 | 110 | 110 | 0 |
| `airport_shuttle_06` | 5 | 80 | 80 | 0 |
| `boarding_stairs_06` | 6 | 60 | 60 | 0 |
| `control_tower_06` | 7 | 28 | 28 | 0 |
| `airport_terminal_06` | 8 | 2 | 2 | 0 |

## Map 7 · Nông trại

- **Scene:** `L_Map7`; **tổng chân đế:** 10,615 m²; **số lượng L1–L8:** 200, 180, 140, 110, 80, 60, 28, 2
- **Mục tiêu:** `apple_07` cần 30, có 200 (đủ); `milk_bucket_07` cần 30, có 180 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì đạt cỡ 27; ăn hết thì đạt cỡ 35
- **GrowthCost cần để nuốt hết khi ăn 60%:** 3

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | rounded_rect | 37,800 | 185 x 217 | 800/800 | 0 | 0 | 0 | đạt | đạt | 58% | có | đạt |
| B_Dense | oval | 37,800 | 253 x 191 | 800/800 | 0 | 0 | 0 | đạt | đạt | 59% | chưa thử | đạt |
| C_Organic | organic | 37,800 | 239 x 226 | 800/800 | 0 | 0 | 0 | đạt | đạt | 58% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `apple_07` | 1 | 200 | 200 | 0 |
| `milk_bucket_07` | 2 | 180 | 180 | 0 |
| `hay_bale_07` | 3 | 140 | 140 | 0 |
| `dairy_cow_07` | 4 | 110 | 110 | 0 |
| `tractor_07` | 5 | 80 | 80 | 0 |
| `grain_silo_07` | 6 | 60 | 60 | 0 |
| `barn_07` | 7 | 28 | 28 | 0 |
| `farmhouse_07` | 8 | 2 | 2 | 0 |

## Map 8 · Thị trấn mùa đông

- **Scene:** `L_Map8`; **tổng chân đế:** 6,876 m²; **số lượng L1–L8:** 240, 200, 140, 100, 60, 40, 18, 2
- **Mục tiêu:** `snowball_08` cần 30, có 240 (đủ); `gift_box_08` cần 30, có 200 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì đạt cỡ 24; ăn hết thì đạt cỡ 30
- **GrowthCost cần để nuốt hết khi ăn 60%:** 3

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | circle | 27,200 | 193 x 179 | 800/800 | 0 | 0 | 0 | đạt | đạt | 64% | có | đạt |
| B_Dense | oval | 27,200 | 205 x 169 | 800/800 | 0 | 0 | 0 | đạt | đạt | 65% | chưa thử | đạt |
| C_Organic | lobed | 27,200 | 224 x 220 | 800/800 | 0 | 0 | 0 | đạt | đạt | 64% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `snowball_08` | 1 | 240 | 240 | 0 |
| `gift_box_08` | 2 | 200 | 200 | 0 |
| `snowman_08` | 3 | 140 | 140 | 0 |
| `wooden_sled_08` | 4 | 100 | 100 | 0 |
| `snow_pine_tree_08` | 5 | 60 | 60 | 0 |
| `winter_market_stall_08` | 6 | 40 | 40 | 0 |
| `winter_cabin_08` | 7 | 18 | 18 | 0 |
| `winter_town_hall_08` | 8 | 2 | 2 | 0 |

## Map 9 · Lâu đài cổ tích

- **Scene:** `L_Map9`; **tổng chân đế:** 11,947 m²; **số lượng L1–L8:** 200, 180, 140, 110, 80, 60, 28, 2
- **Mục tiêu:** `gold_coin_09` cần 30, có 200 (đủ); `magic_potion_09` cần 30, có 180 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì đạt cỡ 29; ăn hết thì đạt cỡ 37
- **GrowthCost cần để nuốt hết khi ăn 60%:** 3

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | circle | 43,700 | 236 x 237 | 800/800 | 0 | 0 | 0 | đạt | đạt | 60% | có | đạt |
| B_Dense | rounded_rect | 43,700 | 213 x 217 | 800/800 | 0 | 0 | 0 | đạt | đạt | 61% | chưa thử | đạt |
| C_Organic | U | 43,700 | 236 x 237 | 800/800 | 0 | 0 | 0 | đạt | đạt | 60% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `gold_coin_09` | 1 | 200 | 200 | 0 |
| `magic_potion_09` | 2 | 180 | 180 | 0 |
| `treasure_chest_09` | 3 | 140 | 140 | 0 |
| `knight_statue_09` | 4 | 110 | 110 | 0 |
| `royal_carriage_09` | 5 | 80 | 80 | 0 |
| `castle_watchtower_09` | 6 | 60 | 60 | 0 |
| `stone_fountain_09` | 7 | 28 | 28 | 0 |
| `fairytale_castle_09` | 8 | 2 | 2 | 0 |

## Map 10 · Công viên giải trí

- **Scene:** `L_Map10`; **tổng chân đế:** 2,299 m²; **số lượng L1–L8:** 300, 220, 130, 80, 40, 20, 8, 2
- **Mục tiêu:** `ticket_10` cần 30, có 300 (đủ); `popcorn_bucket_10` cần 30, có 220 (đủ)
- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì đạt cỡ 17; ăn hết thì đạt cỡ 22
- **GrowthCost cần để nuốt hết khi ăn 60%:** 3

| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| A_Balanced | lobed | 22,100 | 214 x 172 | 800/800 | 0 | 0 | 0 | đạt | đạt | 81% | có | đạt |
| B_Dense | circle | 22,100 | 171 x 165 | 800/800 | 0 | 0 | 0 | đạt | đạt | 82% | chưa thử | đạt |
| C_Organic | U | 22,100 | 166 x 164 | 800/800 | 0 | 0 | 0 | đạt | đạt | 81% | chưa thử | đạt |

| Item | Level | Yêu cầu | Đã đặt | Chênh |
|---|---|---|---|---|
| `ticket_10` | 1 | 300 | 300 | 0 |
| `popcorn_bucket_10` | 2 | 220 | 220 | 0 |
| `food_cart_10` | 3 | 130 | 130 | 0 |
| `bumper_car_10` | 4 | 80 | 80 | 0 |
| `carousel_horse_10` | 5 | 40 | 40 | 0 |
| `game_booth_10` | 6 | 20 | 20 | 0 |
| `carousel_10` | 7 | 8 | 8 | 0 |
| `ferris_wheel_10` | 8 | 2 | 2 | 0 |
