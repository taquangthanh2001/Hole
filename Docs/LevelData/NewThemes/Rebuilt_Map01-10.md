# Dựng lại Map 1–10 theo master prompt

Giữ theme và 8 item trong `LevelConfig_đầy đủ.xlsx`, mỗi map là một hình chữ nhật. Kích thước và số lượng là đề xuất cân bằng. Chưa có model hay scene Unity nào được tạo. Kích thước là chân đế, vì game so chân đế với hố. Chưa kiểm tra va chạm từng vị trí, chỉ tính tổng diện tích chân đế. Số lượng chính xác nằm ở bảng và `Rebuilt_Map01-10.xlsx`; ảnh chỉ minh họa.

## Map 1 · Khu công nghiệp (Industrial Zone)

### A. Nhận diện

- **ID:** `theme_01_khu_cong_nghiep`, scene `L_Map1`
- **Ý tưởng:** Một khu công nghiệp đồ chơi tươi sáng, xe tải chạy giữa các nhà kho.
- **Điểm nhấn:** Nhà máy mái răng cưa có ống khói
- **Bảng màu:** Xám nhựa đường, vàng an toàn, cam, xanh ngọc
- **Đặc trưng:** Đường kẻ vạch, bãi container, ống khói

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `factory_worker_01` | công nhân, bảo vệ | 1.7 | Người | Có | 226 | Cổng khu | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small round worker in bright overalls and a hard hat |
| 2 | `speed_bump_01` | gờ giảm tốc | 2 | Đồ vật | Không | 158 | Cổng khu | Mồi nhỏ giúp lên cỡ sớm | chunky yellow and black road bump |
| 3 | `roadside_tree_01` | cây | 3 | Cây | Không | 94 | Bãi hàng | Cột mốc nhỏ đầu tiên | round green tree on a short trunk |
| 4 | `forklift_01` | Xe nâng | 3.1 | Xe | Có | 53 | Bãi hàng | Cần lên vài cỡ, dẫn hố đi xa hơn | chunky yellow forklift with a small crate |
| 5 | `shipping_container_01` | Thùng container | 4.7 | Đồ vật | Không | 32 | Bãi hàng | Vật trung bình cho nhiều XP | rounded red, blue or green container with no writing |
| 6 | `semi_truck_01` | container, xe đầu kéo | 7.1 | Xe | Có | 15 | Bãi hàng | Mục tiêu lớn giữa ván | stubby truck with a container trailer |
| 7 | `warehouse_01` | nhà kho | 9.1 | Nhà | Không | 6 | Bãi hàng | Công trình lớn, thưởng XP cao | arched-roof warehouse with roller doors |
| 8 | `factory_building_01` | nhà máy, nhà xưởng | 12.5 | Nhà | Không | 1 | Khu nhà xưởng | Điểm nhấn cuối ván của map | sawtooth factory with chimneys and pipes, tall but compact |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Cổng khu | Chữ nhật | 150 | 50 | Bãi hàng (150 m) | 52% | 304 | workers, speed bumps and trees along wide roads |
| Bãi hàng | Chữ nhật | 150 | 50 | Cổng khu (150 m), Khu nhà xưởng (150 m) | 39% | 229 | forklifts, containers and trucks |
| Khu nhà xưởng | Chữ nhật | 150 | 50 | Bãi hàng (150 m) | 9% | 52 | warehouses and the big factory |

Hố người chơi xuất phát ở giữa **Cổng khu**. Bot xuất phát rải ở Bãi hàng, Khu nhà xưởng. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 585; **diện tích:** 22,500 m²; **mật độ:** 2.6 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 19, chưa nuốt được item level 8; cần GrowthCost 2.6 để nuốt được
- **Mục tiêu:** 30 `factory_worker_01` (có 226), 30 `speed_bump_01` (có 158), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Industrial Zone", an original continuous miniature world. Mid-grey asphalt yards and pale concrete pads with wide lane-marked roads and small green strips. Architecture: rounded warehouses with roller doors and sawtooth factory roofs. Details: yellow bay lines and tidy hedges. Main landmark: a big sawtooth-roof factory with striped chimneys and soft white steam.

LAYOUT: the whole map is one single flat rectangle, 150 by 150 m, with straight edges and no notches, divided into connected regions. Entry Gate (150 by 50 m rectangle): workers, speed bumps and trees along wide roads; Cargo Yard (150 by 50 m rectangle): forklifts, containers and trucks; Factory Row (150 by 50 m rectangle): warehouses and the big factory. Cargo Yard lies behind Entry Gate, joined by a wide open connection; Factory Row lies behind Cargo Yard, joined by a wide open connection. The player start is a clear open area in Entry Gate near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. factory worker, 1.7 m: small round worker in bright overalls and a hard hat.
2. speed bump, 2 m: chunky yellow and black road bump.
3. roadside tree, 3 m: round green tree on a short trunk.
4. forklift, 3.1 m: chunky yellow forklift with a small crate.
5. shipping container, 4.7 m: rounded red, blue or green container with no writing.
6. semi truck, 7.1 m: stubby truck with a container trailer.
7. warehouse, 9.1 m: arched-roof warehouse with roller doors.
8. factory building, 12.5 m: sawtooth factory with chimneys and pipes, tall but compact.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Factory Row.

COLOUR: asphalt grey, safety yellow, orange and teal. LIGHT: soft bright daylight and soft shadows. MOOD: sunny, busy and friendly.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Industrial Zone". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. factory worker (1.7 m): small round worker in bright overalls and a hard hat.
2. speed bump (2 m): chunky yellow and black road bump.
3. roadside tree (3 m): round green tree on a short trunk.
4. forklift (3.1 m): chunky yellow forklift with a small crate.
5. shipping container (4.7 m): rounded red, blue or green container with no writing.
6. semi truck (7.1 m): stubby truck with a container trailer.
7. warehouse (9.1 m): arched-roof warehouse with roller doors.
8. factory building (12.5 m): sawtooth factory with chimneys and pipes, tall but compact.

Consistent materials and palette: asphalt grey, safety yellow, orange and teal. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 1` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `Rebuilt_Map01-10.xlsx`.

## Map 2 · Bãi biển nghỉ dưỡng (Beach Resort)

### A. Nhận diện

- **ID:** `theme_02_beach_resort`, scene `L_Map2`
- **Ý tưởng:** Một khu nghỉ dưỡng biển rực nắng với ghế nằm, ca nô và khách sạn cong.
- **Điểm nhấn:** Khách sạn nghỉ dưỡng cong
- **Bảng màu:** Vàng cát, san hô, vàng nắng, xanh ngọc
- **Đặc trưng:** Bãi cát, cọ, đầm nước nông

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `seashell_02` | Vỏ sò | 0.3 | Đồ vật | Không | 208 | Bãi tắm | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small pink spiral shell |
| 2 | `beach_ball_02` | Bóng bãi biển | 0.6 | Đồ vật | Có | 146 | Bãi tắm | Mồi nhỏ giúp lên cỡ sớm | striped glossy beach ball |
| 3 | `beach_chair_02` | Ghế nằm tắm nắng | 2 | Đồ vật | Không | 87 | Bến thuyền | Cột mốc nhỏ đầu tiên | striped folding sun lounger |
| 4 | `banana_boat_02` | thuyền chuối | 2.8 | Đồ vật | Không | 49 | Bến thuyền | Cần lên vài cỡ, dẫn hố đi xa hơn | plump yellow inflatable boat |
| 5 | `speedboat_02` | xe ca nô | 4.2 | Xe | Có | 30 | Bến thuyền | Vật trung bình cho nhiều XP | white and red rounded speedboat on sand |
| 6 | `lifeguard_tower_02` | Chòi cứu hộ | 5.3 | Nhà | Không | 14 | Khu khách sạn | Mục tiêu lớn giữa ván | small hut on yellow stilts with a ladder |
| 7 | `beach_cafe_02` | Quán cà phê ven biển | 7.6 | Nhà | Không | 6 | Khu khách sạn | Công trình lớn, thưởng XP cao | small cafe with a striped awning |
| 8 | `resort_hotel_02` | Khách sạn nghỉ dưỡng | 12.5 | Nhà | Không | 1 | Khu khách sạn | Điểm nhấn cuối ván của map | curved multi-storey hotel, tall but compact |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Bãi tắm | Chữ nhật | 50 | 130 | Bến thuyền (130 m) | 51% | 276 | shells, balls and sun loungers |
| Bến thuyền | Chữ nhật | 50 | 130 | Bãi tắm (130 m), Khu khách sạn (130 m) | 38% | 208 | banana boats, speedboats and lifeguard huts |
| Khu khách sạn | Chữ nhật | 60 | 130 | Bến thuyền (130 m) | 11% | 57 | cafes and the resort hotel |

Hố người chơi xuất phát ở giữa **Bãi tắm**. Bot xuất phát rải ở Bến thuyền, Khu khách sạn. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 541; **diện tích:** 20,800 m²; **mật độ:** 2.6 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 14, chưa nuốt được item level 8; cần GrowthCost 1.45 để nuốt được
- **Mục tiêu:** 30 `seashell_02` (có 208), 30 `beach_ball_02` (có 146), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Beach Resort", an original continuous miniature world. Warm pale sand with pebble paths, palm patches and a decorative shallow turquoise lagoon strip along one edge. Architecture: rounded beach buildings with striped awnings. Details: palm trees and small wooden jetties. Main landmark: a curved coral-roof resort hotel with teal glass.

LAYOUT: the whole map is one single flat rectangle, 160 by 130 m, with straight edges and no notches, divided into connected regions. Sunny Beach (50 by 130 m rectangle): shells, balls and sun loungers; Boat Landing (50 by 130 m rectangle): banana boats, speedboats and lifeguard huts; Resort Garden (60 by 130 m rectangle): cafes and the resort hotel. Boat Landing lies to the right of Sunny Beach, joined by a wide open connection; Resort Garden lies to the right of Boat Landing, joined by a wide open connection. The player start is a clear open area in Sunny Beach near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. seashell, 0.3 m: small pink spiral shell.
2. beach ball, 0.6 m: striped glossy beach ball.
3. beach chair, 2 m: striped folding sun lounger.
4. banana boat, 2.8 m: plump yellow inflatable boat.
5. speedboat, 4.2 m: white and red rounded speedboat on sand.
6. lifeguard tower, 5.3 m: small hut on yellow stilts with a ladder.
7. beach cafe, 7.6 m: small cafe with a striped awning.
8. resort hotel, 12.5 m: curved multi-storey hotel, tall but compact.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Resort Garden.

COLOUR: warm sand, coral, sunny yellow and turquoise. LIGHT: soft bright daylight and soft shadows. MOOD: sunny, relaxed and playful.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Beach Resort". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. seashell (0.3 m): small pink spiral shell.
2. beach ball (0.6 m): striped glossy beach ball.
3. beach chair (2 m): striped folding sun lounger.
4. banana boat (2.8 m): plump yellow inflatable boat.
5. speedboat (4.2 m): white and red rounded speedboat on sand.
6. lifeguard tower (5.3 m): small hut on yellow stilts with a ladder.
7. beach cafe (7.6 m): small cafe with a striped awning.
8. resort hotel (12.5 m): curved multi-storey hotel, tall but compact.

Consistent materials and palette: warm sand, coral, sunny yellow and turquoise. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 2` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `Rebuilt_Map01-10.xlsx`.

## Map 3 · Đảo núi lửa (Volcano Land)

### A. Nhận diện

- **ID:** `theme_03_dao_nui_lua`, scene `L_Map3`
- **Ý tưởng:** Một vùng đất núi lửa thân thiện với dòng dung nham trang trí và pháo đài đá.
- **Điểm nhấn:** Pháo đài núi lửa
- **Bảng màu:** Cam dung nham, tím xám, đỏ, vàng
- **Đặc trưng:** Khe dung nham viền đá, đá phát sáng, tháp canh gỗ

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `volcanic_crystal_03` | Tinh thể núi lửa | 0.4 | Đồ vật | Không | 231 | Bãi tro | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small glowing orange crystal cluster |
| 2 | `lava_rock_03` | Đá dung nham nhỏ | 0.9 | Đá | Không | 161 | Bãi tro | Mồi nhỏ giúp lên cỡ sớm | dark rock with glowing cracks |
| 3 | `charred_log_03` | Khúc gỗ cháy | 1.8 | Đồ vật | Không | 95 | Đá nóng | Cột mốc nhỏ đầu tiên | burnt log with ember cracks |
| 4 | `volcanic_boulder_03` | Tảng đá núi lửa | 3 | Đá | Không | 54 | Đá nóng | Cần lên vài cỡ, dẫn hố đi xa hơn | big rounded purple boulder |
| 5 | `wooden_coffin_03` | quan tài gỗ | 4.2 | Đồ vật | Không | 33 | Đá nóng | Vật trung bình cho nhiều XP | toy-like wooden casket with brass studs |
| 6 | `tribal_watchtower_03` | Tháp canh bộ lạc | 5.6 | Nhà | Không | 15 | Đá nóng | Mục tiêu lớn giữa ván | wooden tower with a red peaked roof and a ladder |
| 7 | `volcano_shrine_03` | Đền tế lửa | 8 | Nhà | Không | 5 | Sân pháo đài | Công trình lớn, thưởng XP cao | stepped stone shrine with a lava bowl |
| 8 | `volcano_fortress_03` | Pháo đài núi lửa | 12.5 | Nhà | Không | 1 | Sân pháo đài | Điểm nhấn cuối ván của map | round-towered purple fortress with lava glow |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Bãi tro | Chữ nhật | 170 | 45 | Đá nóng (170 m) | 52% | 307 | crystals, small rocks and logs |
| Đá nóng | Chữ nhật | 170 | 45 | Bãi tro (170 m), Sân pháo đài (170 m) | 39% | 230 | boulders, coffins and watchtowers |
| Sân pháo đài | Chữ nhật | 170 | 50 | Đá nóng (170 m) | 10% | 58 | fire shrines and the fortress |

Hố người chơi xuất phát ở giữa **Bãi tro**. Bot xuất phát rải ở Đá nóng, Sân pháo đài. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 595; **diện tích:** 23,800 m²; **mật độ:** 2.5 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 15, chưa nuốt được item level 8; cần GrowthCost 1.65 để nuốt được
- **Mục tiêu:** 30 `volcanic_crystal_03` (có 231), 30 `lava_rock_03` (có 161), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Volcano Land", an original continuous miniature world. Flat purple-grey ash ground with pale stone paths and thin decorative glowing lava streams with stone rims. Architecture: carved stone shrines and timber watchtowers. Details: a low rounded volcano cone at one back corner as distant scenery. Main landmark: a purple stone fortress with glowing lava windows, a small volcano behind it.

LAYOUT: the whole map is one single flat rectangle, 170 by 140 m, with straight edges and no notches, divided into connected regions. Ash Flats (170 by 45 m rectangle): crystals, small rocks and logs; Ember Rocks (170 by 45 m rectangle): boulders, coffins and watchtowers; Fortress Court (170 by 50 m rectangle): fire shrines and the fortress. Ember Rocks lies behind Ash Flats, joined by a wide open connection; Fortress Court lies behind Ember Rocks, joined by a wide open connection. The player start is a clear open area in Ash Flats near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. volcanic crystal, 0.4 m: small glowing orange crystal cluster.
2. lava rock, 0.9 m: dark rock with glowing cracks.
3. charred log, 1.8 m: burnt log with ember cracks.
4. volcanic boulder, 3 m: big rounded purple boulder.
5. wooden coffin, 4.2 m: toy-like wooden casket with brass studs.
6. tribal watchtower, 5.6 m: wooden tower with a red peaked roof and a ladder.
7. volcano shrine, 8 m: stepped stone shrine with a lava bowl.
8. volcano fortress, 12.5 m: round-towered purple fortress with lava glow.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Fortress Court.

COLOUR: lava orange and yellow against cool purple-grey rock. LIGHT: soft bright daylight and soft shadows. MOOD: warm, adventurous and never scary.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Volcano Land". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. volcanic crystal (0.4 m): small glowing orange crystal cluster.
2. lava rock (0.9 m): dark rock with glowing cracks.
3. charred log (1.8 m): burnt log with ember cracks.
4. volcanic boulder (3 m): big rounded purple boulder.
5. wooden coffin (4.2 m): toy-like wooden casket with brass studs.
6. tribal watchtower (5.6 m): wooden tower with a red peaked roof and a ladder.
7. volcano shrine (8 m): stepped stone shrine with a lava bowl.
8. volcano fortress (12.5 m): round-towered purple fortress with lava glow.

Consistent materials and palette: lava orange and yellow against cool purple-grey rock. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 3` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `Rebuilt_Map01-10.xlsx`.

## Map 4 · Thung lũng nấm (Mushroom Valley)

### A. Nhận diện

- **ID:** `theme_04_thung_lung_nam`, scene `L_Map4`
- **Ý tưởng:** Một thung lũng cổ tích với nấm khổng lồ và bò sát dễ thương.
- **Điểm nhấn:** Lâu đài nấm
- **Bảng màu:** Xanh lá, hồng, tím, kem
- **Đặc trưng:** Nấm đốm, suối nhỏ, cây hoa

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `small_mushroom_04` | Nấm nhỏ | 0.4 | Cây | Không | 213 | Đồng hoa | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small red-spotted mushroom |
| 2 | `flower_cluster_04` | Cụm hoa rừng | 0.8 | Cây | Không | 148 | Đồng hoa | Mồi nhỏ giúp lên cỡ sớm | bunch of pink wildflowers |
| 3 | `small_reptile_04` | con bò sát | 1.7 | Động vật | Có | 88 | Đồng hoa | Cột mốc nhỏ đầu tiên | cute small pink lizard |
| 4 | `fantasy_tree_04` | Cây cổ tích | 3 | Cây | Không | 49 | Đồng hoa | Cần lên vài cỡ, dẫn hố đi xa hơn | pink fluffy round tree |
| 5 | `large_reptile_04` | con bò sát to hơn | 4.3 | Động vật | Có | 30 | Làng nấm | Vật trung bình cho nhiều XP | friendly chubby violet reptile with yellow spikes |
| 6 | `mushroom_hut_04` | Nhà nấm | 5.4 | Nhà | Không | 14 | Làng nấm | Mục tiêu lớn giữa ván | small spotted mushroom house |
| 7 | `forest_cottage_04` | Nhà gỗ trong rừng | 7.9 | Nhà | Không | 6 | Làng nấm | Công trình lớn, thưởng XP cao | cream cottage with a violet roof |
| 8 | `mushroom_castle_04` | Lâu đài nấm | 12.5 | Nhà | Không | 1 | Làng nấm | Điểm nhấn cuối ván của map | mushroom-roof castle, tall but compact |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Đồng hoa | Chữ nhật | 70 | 140 | Làng nấm (140 m) | 83% | 457 | small mushrooms, flowers and lizards |
| Làng nấm | Chữ nhật | 70 | 140 | Đồng hoa (140 m) | 17% | 92 | huts, cottages and the castle |

Hố người chơi xuất phát ở giữa **Đồng hoa**. Bot xuất phát rải ở Làng nấm. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 549; **diện tích:** 19,600 m²; **mật độ:** 2.8 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 15, chưa nuốt được item level 8; cần GrowthCost 1.5 để nuốt được
- **Mục tiêu:** 30 `small_mushroom_04` (có 213), 30 `flower_cluster_04` (có 148), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Mushroom Valley", an original continuous miniature world. Soft bright green grass with winding pale dirt paths and little decorative streams. Architecture: mushroom-cap roofs and cream walls. Details: moss clumps and flower patches. Main landmark: a castle with pink spotted mushroom roofs.

LAYOUT: the whole map is one single flat rectangle, 140 by 140 m, with straight edges and no notches, divided into connected regions. Flower Meadow (70 by 140 m rectangle): small mushrooms, flowers and lizards; Mushroom Hamlet (70 by 140 m rectangle): huts, cottages and the castle. Mushroom Hamlet lies to the right of Flower Meadow, joined by a wide open connection. The player start is a clear open area in Flower Meadow near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. small mushroom, 0.4 m: small red-spotted mushroom.
2. flower cluster, 0.8 m: bunch of pink wildflowers.
3. small reptile, 1.7 m: cute small pink lizard.
4. fantasy tree, 3 m: pink fluffy round tree.
5. large reptile, 4.3 m: friendly chubby violet reptile with yellow spikes.
6. mushroom hut, 5.4 m: small spotted mushroom house.
7. forest cottage, 7.9 m: cream cottage with a violet roof.
8. mushroom castle, 12.5 m: mushroom-roof castle, tall but compact.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Mushroom Hamlet.

COLOUR: fresh green, pink, violet and cream. LIGHT: soft bright daylight and soft shadows. MOOD: magical, gentle and bright.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Mushroom Valley". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. small mushroom (0.4 m): small red-spotted mushroom.
2. flower cluster (0.8 m): bunch of pink wildflowers.
3. small reptile (1.7 m): cute small pink lizard.
4. fantasy tree (3 m): pink fluffy round tree.
5. large reptile (4.3 m): friendly chubby violet reptile with yellow spikes.
6. mushroom hut (5.4 m): small spotted mushroom house.
7. forest cottage (7.9 m): cream cottage with a violet roof.
8. mushroom castle (12.5 m): mushroom-roof castle, tall but compact.

Consistent materials and palette: fresh green, pink, violet and cream. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 4` trong sheet Maps, 2 dòng trong Khu vực, 8 dòng trong Items của `Rebuilt_Map01-10.xlsx`.

## Map 5 · Vườn thú (Zoo)

### A. Nhận diện

- **ID:** `theme_05_vuon_thu`, scene `L_Map5`
- **Ý tưởng:** Một vườn thú rực rỡ với chuồng thoáng và lối đi rộng.
- **Điểm nhấn:** Nhà điều hành safari
- **Bảng màu:** Xanh cỏ, gỗ ấm, vàng, cam safari
- **Đặc trưng:** Chuồng hàng rào thấp, ao nhỏ, lối đi cong

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `feed_bucket_05` | Xô thức ăn | 0.5 | Đồ vật | Không | 239 | Cổng vườn | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | orange bucket with feed |
| 2 | `tortoise_05` | Rùa cạn | 0.9 | Động vật | Có | 165 | Cổng vườn | Mồi nhỏ giúp lên cỡ sớm | small round tortoise |
| 3 | `flamingo_05` | Chim hồng hạc | 1.5 | Động vật | Có | 98 | Hồ chim | Cột mốc nhỏ đầu tiên | plump pink flamingo |
| 4 | `zebra_05` | Ngựa vằn | 2.5 | Động vật | Không | 55 | Hồ chim | Cần lên vài cỡ, dẫn hố đi xa hơn | stocky cartoon zebra |
| 5 | `elephant_05` | Voi | 4.3 | Động vật | Không | 34 | Đồng thảo nguyên | Vật trung bình cho nhiều XP | chubby grey elephant |
| 6 | `animal_feed_cart_05` | xe đẩy bán đồ ăn cho thú | 4.9 | Xe | Có | 15 | Đồng thảo nguyên | Mục tiêu lớn giữa ván | small orange cart with hay and vegetables |
| 7 | `animal_shelter_05` | Nhà trú động vật | 5.4 | Nhà | Không | 5 | Đồng thảo nguyên | Công trình lớn, thưởng XP cao | curved roof wooden shelter |
| 8 | `zoo_safari_center_05` | Nhà điều hành safari | 12.5 | Nhà | Không | 1 | Khu safari | Điểm nhấn cuối ván của map | broad curved-roof visitor centre |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Cổng vườn | Chữ nhật | 75 | 85 | Hồ chim (85 m), Đồng thảo nguyên (75 m) | 38% | 234 | feed buckets and tortoises |
| Hồ chim | Chữ nhật | 75 | 85 | Cổng vườn (85 m), Khu safari (75 m) | 36% | 222 | flamingos and feed carts |
| Đồng thảo nguyên | Chữ nhật | 75 | 85 | Cổng vườn (75 m), Khu safari (85 m) | 19% | 118 | zebras and elephants |
| Khu safari | Chữ nhật | 75 | 85 | Hồ chim (75 m), Đồng thảo nguyên (85 m) | 6% | 38 | shelters and the safari centre |

Hố người chơi xuất phát ở giữa **Cổng vườn**. Bot xuất phát rải ở Hồ chim, Đồng thảo nguyên, Khu safari. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 612; **diện tích:** 25,500 m²; **mật độ:** 2.4 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 14, chưa nuốt được item level 8; cần GrowthCost 1.4 để nuốt được
- **Mục tiêu:** 30 `feed_bucket_05` (có 239), 30 `tortoise_05` (có 165), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Zoo", an original continuous miniature world. Green lawns and pale paved visitor paths with low wooden fences and small ponds. Architecture: rounded wooden shelters with curved roofs. Details: hay piles and shade trees. Main landmark: a large safari centre with bright curved orange and yellow roofs.

LAYOUT: the whole map is one single flat rectangle, 150 by 170 m, with straight edges and no notches, divided into connected regions. Zoo Gate (75 by 85 m rectangle): feed buckets and tortoises; Bird Lagoon (75 by 85 m rectangle): flamingos and feed carts; Savanna (75 by 85 m rectangle): zebras and elephants; Safari Centre (75 by 85 m rectangle): shelters and the safari centre. Bird Lagoon lies to the right of Zoo Gate, joined by a wide open connection; Savanna lies behind Zoo Gate, joined by a wide open connection; Safari Centre lies behind Bird Lagoon, joined by a wide open connection; Safari Centre lies to the right of Savanna, joined by a wide open connection. The player start is a clear open area in Zoo Gate near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. feed bucket, 0.5 m: orange bucket with feed.
2. tortoise, 0.9 m: small round tortoise.
3. flamingo, 1.5 m: plump pink flamingo.
4. zebra, 2.5 m: stocky cartoon zebra.
5. elephant, 4.3 m: chubby grey elephant.
6. animal feed cart, 4.9 m: small orange cart with hay and vegetables.
7. animal shelter, 5.4 m: curved roof wooden shelter.
8. zoo safari center, 12.5 m: broad curved-roof visitor centre.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Safari Centre.

COLOUR: fresh green, warm wood, sunny yellow and safari orange. LIGHT: soft bright daylight and soft shadows. MOOD: lively, sunny and family-friendly.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Zoo". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. feed bucket (0.5 m): orange bucket with feed.
2. tortoise (0.9 m): small round tortoise.
3. flamingo (1.5 m): plump pink flamingo.
4. zebra (2.5 m): stocky cartoon zebra.
5. elephant (4.3 m): chubby grey elephant.
6. animal feed cart (4.9 m): small orange cart with hay and vegetables.
7. animal shelter (5.4 m): curved roof wooden shelter.
8. zoo safari center (12.5 m): broad curved-roof visitor centre.

Consistent materials and palette: fresh green, warm wood, sunny yellow and safari orange. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 5` trong sheet Maps, 4 dòng trong Khu vực, 8 dòng trong Items của `Rebuilt_Map01-10.xlsx`.

## Map 6 · Sân bay (Airport)

### A. Nhận diện

- **ID:** `theme_06_san_bay`, scene `L_Map6`
- **Ý tưởng:** Một sân bay đồ chơi sạch sẽ, xe phục vụ chạy khắp sân đỗ.
- **Điểm nhấn:** Nhà ga cong
- **Bảng màu:** Trắng, xanh ngọc, cam an toàn, xám
- **Đặc trưng:** Sân đỗ kẻ vạch, cọc tiêu, xe kéo

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `traffic_cone_06` | Cọc tiêu | 0.6 | Đồ vật | Không | 218 | Bãi hành lý | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small orange and white cone |
| 2 | `suitcase_06` | Vali hành lý | 0.9 | Đồ vật | Có | 152 | Bãi hành lý | Mồi nhỏ giúp lên cỡ sớm | bright hard-shell suitcase |
| 3 | `luggage_cart_06` | Xe đẩy hành lý | 2 | Xe | Có | 90 | Sân đỗ | Cột mốc nhỏ đầu tiên | open yellow baggage cart |
| 4 | `airport_tug_06` | Xe kéo hành lý | 3.1 | Xe | Có | 51 | Sân đỗ | Cần lên vài cỡ, dẫn hố đi xa hơn | white tug with an orange beacon |
| 5 | `airport_shuttle_06` | Xe buýt sân bay | 5.8 | Xe | Có | 31 | Sân đỗ | Vật trung bình cho nhiều XP | rounded white and teal bus |
| 6 | `boarding_stairs_06` | Thang lên máy bay | 6.9 | Xe | Có | 14 | Sân đỗ | Mục tiêu lớn giữa ván | white truck with stairs |
| 7 | `control_tower_06` | Tháp kiểm soát | 8.8 | Công trình | Không | 5 | Khu nhà ga | Công trình lớn, thưởng XP cao | slim white tower with a teal cab |
| 8 | `airport_terminal_06` | Nhà ga sân bay | 12.5 | Nhà | Không | 1 | Khu nhà ga | Điểm nhấn cuối ván của map | curved glass terminal, compact |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Bãi hành lý | Chữ nhật | 60 | 130 | Sân đỗ (130 m) | 52% | 293 | cones, suitcases and carts |
| Sân đỗ | Chữ nhật | 60 | 130 | Bãi hành lý (130 m), Khu nhà ga (130 m) | 39% | 219 | tugs, shuttles and boarding stairs |
| Khu nhà ga | Chữ nhật | 60 | 130 | Sân đỗ (130 m) | 9% | 50 | control tower and terminal |

Hố người chơi xuất phát ở giữa **Bãi hành lý**. Bot xuất phát rải ở Sân đỗ, Khu nhà ga. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 562; **diện tích:** 23,400 m²; **mật độ:** 2.4 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 16, chưa nuốt được item level 8; cần GrowthCost 1.85 để nuốt được
- **Mục tiêu:** 30 `traffic_cone_06` (có 218), 30 `suitcase_06` (có 152), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Airport", an original continuous miniature world. Mid-grey apron and taxiway with simple white and yellow markings and small green strips. Architecture: rounded white buildings with teal glass. Details: yellow guide lines. Main landmark: a curved glass airport terminal beside a control tower.

LAYOUT: the whole map is one single flat rectangle, 180 by 130 m, with straight edges and no notches, divided into connected regions. Baggage Apron (60 by 130 m rectangle): cones, suitcases and carts; Service Apron (60 by 130 m rectangle): tugs, shuttles and boarding stairs; Terminal Front (60 by 130 m rectangle): control tower and terminal. Service Apron lies to the right of Baggage Apron, joined by a wide open connection; Terminal Front lies to the right of Service Apron, joined by a wide open connection. The player start is a clear open area in Baggage Apron near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. traffic cone, 0.6 m: small orange and white cone.
2. suitcase, 0.9 m: bright hard-shell suitcase.
3. luggage cart, 2 m: open yellow baggage cart.
4. airport tug, 3.1 m: white tug with an orange beacon.
5. airport shuttle, 5.8 m: rounded white and teal bus.
6. boarding stairs, 6.9 m: white truck with stairs.
7. control tower, 8.8 m: slim white tower with a teal cab.
8. airport terminal, 12.5 m: curved glass terminal, compact.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Terminal Front.

COLOUR: clean white, teal, safety orange and neutral grey. LIGHT: soft bright daylight and soft shadows. MOOD: clean, busy and cheerful.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Airport". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. traffic cone (0.6 m): small orange and white cone.
2. suitcase (0.9 m): bright hard-shell suitcase.
3. luggage cart (2 m): open yellow baggage cart.
4. airport tug (3.1 m): white tug with an orange beacon.
5. airport shuttle (5.8 m): rounded white and teal bus.
6. boarding stairs (6.9 m): white truck with stairs.
7. control tower (8.8 m): slim white tower with a teal cab.
8. airport terminal (12.5 m): curved glass terminal, compact.

Consistent materials and palette: clean white, teal, safety orange and neutral grey. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 6` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `Rebuilt_Map01-10.xlsx`.

## Map 7 · Nông trại (Farm)

### A. Nhận diện

- **ID:** `theme_07_nong_trai`, scene `L_Map7`
- **Ý tưởng:** Một nông trại xanh mát với ruộng kẻ sọc và bò sữa.
- **Điểm nhấn:** Nhà nông trại
- **Bảng màu:** Xanh đồng cỏ, vàng lúa, đỏ chuồng, gỗ
- **Đặc trưng:** Ruộng sọc, hàng rào gỗ, ao nhỏ

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `apple_07` | Quả táo | 0.2 | Đồ vật | Không | 243 | Đồng táo | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small glossy red apple |
| 2 | `milk_bucket_07` | Xô sữa | 0.6 | Đồ vật | Không | 168 | Đồng táo | Mồi nhỏ giúp lên cỡ sớm | silver pail with milk |
| 3 | `hay_bale_07` | Kiện rơm | 1.5 | Đồ vật | Không | 100 | Đồng cỏ | Cột mốc nhỏ đầu tiên | round golden bale |
| 4 | `dairy_cow_07` | Bò sữa | 2.4 | Động vật | Có | 56 | Đồng cỏ | Cần lên vài cỡ, dẫn hố đi xa hơn | chubby black and white cow |
| 5 | `tractor_07` | Máy kéo | 4 | Xe | Có | 34 | Đồng cỏ | Vật trung bình cho nhiều XP | red tractor with big wheels |
| 6 | `grain_silo_07` | Tháp chứa ngũ cốc | 6.1 | Công trình | Không | 16 | Đồng cỏ | Mục tiêu lớn giữa ván | metal silo with a yellow band |
| 7 | `barn_07` | Chuồng gia súc | 8.6 | Nhà | Không | 6 | Đồng cỏ | Công trình lớn, thưởng XP cao | red barn with a grey roof |
| 8 | `farmhouse_07` | Nhà nông trại | 12.5 | Nhà | Không | 1 | Sân trại | Điểm nhấn cuối ván của map | cream farmhouse with orange roof |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Đồng táo | Chữ nhật | 160 | 50 | Đồng cỏ (160 m) | 52% | 324 | apples and milk buckets |
| Đồng cỏ | Chữ nhật | 160 | 50 | Đồng táo (160 m), Sân trại (160 m) | 39% | 244 | hay bales, cows and tractors |
| Sân trại | Chữ nhật | 160 | 50 | Đồng cỏ (160 m) | 9% | 56 | silos, barns and farmhouse |

Hố người chơi xuất phát ở giữa **Đồng táo**. Bot xuất phát rải ở Đồng cỏ, Sân trại. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 624; **diện tích:** 24,000 m²; **mật độ:** 2.6 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 15, chưa nuốt được item level 8; cần GrowthCost 1.6 để nuốt được
- **Mục tiêu:** 30 `apple_07` (có 243), 30 `milk_bucket_07` (có 168), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Farm", an original continuous miniature world. Green pasture with neat striped crop fields, pale dirt tracks and low wooden fences. Architecture: red barns and white-trim farmhouses. Details: small pond and hedges. Main landmark: a large farmhouse with orange roof, beside red barns.

LAYOUT: the whole map is one single flat rectangle, 160 by 150 m, with straight edges and no notches, divided into connected regions. Orchard Field (160 by 50 m rectangle): apples and milk buckets; Pasture (160 by 50 m rectangle): hay bales, cows and tractors; Farmstead (160 by 50 m rectangle): silos, barns and farmhouse. Pasture lies behind Orchard Field, joined by a wide open connection; Farmstead lies behind Pasture, joined by a wide open connection. The player start is a clear open area in Orchard Field near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. apple, 0.2 m: small glossy red apple.
2. milk bucket, 0.6 m: silver pail with milk.
3. hay bale, 1.5 m: round golden bale.
4. dairy cow, 2.4 m: chubby black and white cow.
5. tractor, 4 m: red tractor with big wheels.
6. grain silo, 6.1 m: metal silo with a yellow band.
7. barn, 8.6 m: red barn with a grey roof.
8. farmhouse, 12.5 m: cream farmhouse with orange roof.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Farmstead.

COLOUR: fresh green, golden wheat, barn red and warm wood. LIGHT: soft bright daylight and soft shadows. MOOD: warm, rural and cheerful.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Farm". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. apple (0.2 m): small glossy red apple.
2. milk bucket (0.6 m): silver pail with milk.
3. hay bale (1.5 m): round golden bale.
4. dairy cow (2.4 m): chubby black and white cow.
5. tractor (4 m): red tractor with big wheels.
6. grain silo (6.1 m): metal silo with a yellow band.
7. barn (8.6 m): red barn with a grey roof.
8. farmhouse (12.5 m): cream farmhouse with orange roof.

Consistent materials and palette: fresh green, golden wheat, barn red and warm wood. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 7` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `Rebuilt_Map01-10.xlsx`.

## Map 8 · Thị trấn mùa đông (Winter Town)

### A. Nhận diện

- **ID:** `theme_08_thi_tran_mua_dong`, scene `L_Map8`
- **Ý tưởng:** Một thị trấn tuyết ấm áp với chợ mùa đông và quà khắp phố.
- **Điểm nhấn:** Tòa thị chính tuyết
- **Bảng màu:** Trắng tuyết, xanh băng, gỗ ấm, đỏ, vàng
- **Đặc trưng:** Tuyết phủ mái, hồ băng, chợ sọc

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `snowball_08` | Quả cầu tuyết | 0.3 | Đồ vật | Không | 195 | Phố tuyết | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small round white snowball |
| 2 | `gift_box_08` | Hộp quà | 0.7 | Đồ vật | Không | 137 | Phố tuyết | Mồi nhỏ giúp lên cỡ sớm | red gift box with a gold ribbon |
| 3 | `snowman_08` | Người tuyết | 1.8 | Đồ vật | Không | 81 | Phố tuyết | Cột mốc nhỏ đầu tiên | round snowman with a red hat |
| 4 | `wooden_sled_08` | Xe trượt tuyết gỗ | 2.6 | Xe | Có | 46 | Phố tuyết | Cần lên vài cỡ, dẫn hố đi xa hơn | small wooden sled with red runners |
| 5 | `snow_pine_tree_08` | Cây thông phủ tuyết | 4.3 | Cây | Không | 28 | Quảng trường đông | Vật trung bình cho nhiều XP | layered pine with thick snow |
| 6 | `winter_market_stall_08` | Quầy chợ mùa đông | 5.4 | Nhà | Không | 13 | Quảng trường đông | Mục tiêu lớn giữa ván | striped snowy stall |
| 7 | `winter_cabin_08` | Nhà gỗ tuyết | 7.8 | Nhà | Không | 6 | Quảng trường đông | Công trình lớn, thưởng XP cao | timber cabin with a thick snow roof |
| 8 | `winter_town_hall_08` | Tòa thị chính tuyết | 12.5 | Nhà | Không | 1 | Quảng trường đông | Điểm nhấn cuối ván của map | domed snowy hall, compact |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Phố tuyết | Chữ nhật | 65 | 130 | Quảng trường đông (130 m) | 83% | 421 | snowballs, gifts, snowmen and sleds |
| Quảng trường đông | Chữ nhật | 65 | 130 | Phố tuyết (130 m) | 17% | 86 | market stalls, cabins and the town hall |

Hố người chơi xuất phát ở giữa **Phố tuyết**. Bot xuất phát rải ở Quảng trường đông. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 507; **diện tích:** 16,900 m²; **mật độ:** 3.0 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 14, chưa nuốt được item level 8; cần GrowthCost 1.4 để nuốt được
- **Mục tiêu:** 30 `snowball_08` (có 195), 30 `gift_box_08` (có 137), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Winter Town", an original continuous miniature world. Clean white snow with cleared pale stone streets, a small frozen pond and soft drifts. Architecture: snow-roofed timber houses with warm windows. Details: lanterns and snowy hedges. Main landmark: a red and white snowy town hall with a golden dome.

LAYOUT: the whole map is one single flat rectangle, 130 by 130 m, with straight edges and no notches, divided into connected regions. Snow Street (65 by 130 m rectangle): snowballs, gifts, snowmen and sleds; Winter Square (65 by 130 m rectangle): market stalls, cabins and the town hall. Winter Square lies to the right of Snow Street, joined by a wide open connection. The player start is a clear open area in Snow Street near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. snowball, 0.3 m: small round white snowball.
2. gift box, 0.7 m: red gift box with a gold ribbon.
3. snowman, 1.8 m: round snowman with a red hat.
4. wooden sled, 2.6 m: small wooden sled with red runners.
5. snow pine tree, 4.3 m: layered pine with thick snow.
6. winter market stall, 5.4 m: striped snowy stall.
7. winter cabin, 7.8 m: timber cabin with a thick snow roof.
8. winter town hall, 12.5 m: domed snowy hall, compact.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Winter Square.

COLOUR: white snow, icy blue, warm wood, festive red and gold. LIGHT: soft bright daylight and soft shadows. MOOD: cosy, festive and bright.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Winter Town". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. snowball (0.3 m): small round white snowball.
2. gift box (0.7 m): red gift box with a gold ribbon.
3. snowman (1.8 m): round snowman with a red hat.
4. wooden sled (2.6 m): small wooden sled with red runners.
5. snow pine tree (4.3 m): layered pine with thick snow.
6. winter market stall (5.4 m): striped snowy stall.
7. winter cabin (7.8 m): timber cabin with a thick snow roof.
8. winter town hall (12.5 m): domed snowy hall, compact.

Consistent materials and palette: white snow, icy blue, warm wood, festive red and gold. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 8` trong sheet Maps, 2 dòng trong Khu vực, 8 dòng trong Items của `Rebuilt_Map01-10.xlsx`.

## Map 9 · Lâu đài cổ tích (Fairytale Castle)

### A. Nhận diện

- **ID:** `theme_09_lau_dai_co_tich`, scene `L_Map9`
- **Ý tưởng:** Một vương quốc cổ tích hồng rực với kho báu và đài phun nước.
- **Điểm nhấn:** Lâu đài cổ tích
- **Bảng màu:** Hồng pastel, xanh hoàng gia, vàng, xanh lá
- **Đặc trưng:** Đường đá, đài phun nước, tháp mái xanh

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `gold_coin_09` | Đồng xu vàng | 0.3 | Đồ vật | Không | 233 | Sân kho báu | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small stack of gold coins |
| 2 | `magic_potion_09` | Bình thuốc phép | 0.6 | Đồ vật | Không | 162 | Sân kho báu | Mồi nhỏ giúp lên cỡ sớm | round pink potion flask |
| 3 | `treasure_chest_09` | Rương kho báu | 1.5 | Đồ vật | Không | 96 | Sân kho báu | Cột mốc nhỏ đầu tiên | red and gold chest |
| 4 | `knight_statue_09` | Tượng hiệp sĩ | 2.8 | Công trình | Không | 54 | Sân kho báu | Cần lên vài cỡ, dẫn hố đi xa hơn | silver knight on a plinth |
| 5 | `royal_carriage_09` | Xe ngựa hoàng gia | 4.1 | Xe | Có | 33 | Vườn hoàng gia | Vật trung bình cho nhiều XP | pink and gold carriage |
| 6 | `castle_watchtower_09` | Tháp canh lâu đài | 5.5 | Công trình | Không | 15 | Vườn hoàng gia | Mục tiêu lớn giữa ván | stone tower with a blue cone |
| 7 | `stone_fountain_09` | bồn phun nước | 7.8 | Công trình | Không | 6 | Sân lâu đài | Công trình lớn, thưởng XP cao | gold-topped tiered fountain |
| 8 | `fairytale_castle_09` | Lâu đài cổ tích | 12.5 | Nhà | Không | 1 | Sân lâu đài | Điểm nhấn cuối ván của map | pink castle, tall but compact |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Sân kho báu | Chữ nhật | 150 | 80 | Vườn hoàng gia (75 m), Sân lâu đài (75 m) | 66% | 399 | coins, potions and chests |
| Vườn hoàng gia | Chữ nhật | 75 | 80 | Sân kho báu (75 m), Sân lâu đài (80 m) | 26% | 159 | statues, carriages and watchtowers |
| Sân lâu đài | Chữ nhật | 75 | 80 | Sân kho báu (75 m), Vườn hoàng gia (80 m) | 7% | 42 | fountains and the castle |

Hố người chơi xuất phát ở giữa **Sân kho báu**. Bot xuất phát rải ở Vườn hoàng gia, Sân lâu đài. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 600; **diện tích:** 24,000 m²; **mật độ:** 2.5 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 15, chưa nuốt được item level 8; cần GrowthCost 1.6 để nuốt được
- **Mục tiêu:** 30 `gold_coin_09` (có 233), 30 `magic_potion_09` (có 162), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Fairytale Castle", an original continuous miniature world. Bright green lawns and pale cobblestone paths with flower beds and a decorative moat with wide stone bridges. Architecture: pink stone towers with blue cones and gold trims. Details: flower beds and low hedges. Main landmark: a pink fairytale castle with blue cone towers.

LAYOUT: the whole map is one single flat rectangle, 150 by 160 m, with straight edges and no notches, divided into connected regions. Treasure Court (150 by 80 m rectangle): coins, potions and chests; Royal Garden (75 by 80 m rectangle): statues, carriages and watchtowers; Castle Yard (75 by 80 m rectangle): fountains and the castle. Royal Garden lies behind Treasure Court, joined by a wide open connection; Castle Yard lies behind Treasure Court, joined by a wide open connection; Castle Yard lies to the right of Royal Garden, joined by a wide open connection. The player start is a clear open area in Treasure Court near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. gold coin, 0.3 m: small stack of gold coins.
2. magic potion, 0.6 m: round pink potion flask.
3. treasure chest, 1.5 m: red and gold chest.
4. knight statue, 2.8 m: silver knight on a plinth.
5. royal carriage, 4.1 m: pink and gold carriage.
6. castle watchtower, 5.5 m: stone tower with a blue cone.
7. stone fountain, 7.8 m: gold-topped tiered fountain.
8. fairytale castle, 12.5 m: pink castle, tall but compact.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Castle Yard.

COLOUR: pastel pink, royal blue, gold and fresh green. LIGHT: soft bright daylight and soft shadows. MOOD: magical, royal and joyful.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Fairytale Castle". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. gold coin (0.3 m): small stack of gold coins.
2. magic potion (0.6 m): round pink potion flask.
3. treasure chest (1.5 m): red and gold chest.
4. knight statue (2.8 m): silver knight on a plinth.
5. royal carriage (4.1 m): pink and gold carriage.
6. castle watchtower (5.5 m): stone tower with a blue cone.
7. stone fountain (7.8 m): gold-topped tiered fountain.
8. fairytale castle (12.5 m): pink castle, tall but compact.

Consistent materials and palette: pastel pink, royal blue, gold and fresh green. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 9` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `Rebuilt_Map01-10.xlsx`.

## Map 10 · Công viên giải trí (Amusement Park)

### A. Nhận diện

- **ID:** `theme_10_cong_vien_giai_tri`, scene `L_Map10`
- **Ý tưởng:** Một công viên giải trí sặc sỡ với đu quay và vòng quay khổng lồ.
- **Điểm nhấn:** Vòng quay khổng lồ
- **Bảng màu:** Hồng kẹo, xanh ngọc, vàng, đỏ
- **Đặc trưng:** Cờ dây, quảng trường hồng, gian trò chơi

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `ticket_10` | Vé trò chơi | 0.2 | Đồ vật | Không | 275 | Cổng công viên | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small bright ride ticket with no writing |
| 2 | `popcorn_bucket_10` | Hộp bỏng ngô | 0.5 | Đồ vật | Không | 191 | Cổng công viên | Mồi nhỏ giúp lên cỡ sớm | striped popcorn bucket |
| 3 | `food_cart_10` | xe bán đồ ăn nhanh | 1.6 | Xe | Có | 113 | Phố ăn uống | Cột mốc nhỏ đầu tiên | small cart with an awning |
| 4 | `bumper_car_10` | Xe điện đụng | 2 | Xe | Có | 64 | Phố ăn uống | Cần lên vài cỡ, dẫn hố đi xa hơn | rounded bumper car |
| 5 | `carousel_horse_10` | Ngựa đu quay | 3.3 | Đồ vật | Không | 39 | Khu trò chơi | Vật trung bình cho nhiều XP | white horse on a small round base |
| 6 | `game_booth_10` | Quầy trò chơi | 4.7 | Nhà | Không | 18 | Khu trò chơi | Mục tiêu lớn giữa ván | striped game stall |
| 7 | `carousel_10` | Đu quay ngựa gỗ | 8 | Công trình | Không | 5 | Khu trò chơi | Công trình lớn, thưởng XP cao | striped carousel with horses |
| 8 | `ferris_wheel_10` | Vòng quay khổng lồ | 12.5 | Công trình | Không | 1 | Sân vòng quay | Điểm nhấn cuối ván của map | colourful wheel on a compact base, about 28 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Cổng công viên | Chữ nhật | 90 | 70 | Phố ăn uống (70 m), Khu trò chơi (90 m) | 38% | 271 | tickets and popcorn |
| Phố ăn uống | Chữ nhật | 90 | 70 | Cổng công viên (70 m), Sân vòng quay (90 m) | 36% | 254 | food carts and bumper cars |
| Khu trò chơi | Chữ nhật | 90 | 70 | Cổng công viên (90 m), Sân vòng quay (70 m) | 19% | 136 | carousel horses and game booths |
| Sân vòng quay | Chữ nhật | 90 | 70 | Phố ăn uống (90 m), Khu trò chơi (70 m) | 6% | 45 | carousels and the ferris wheel |

Hố người chơi xuất phát ở giữa **Cổng công viên**. Bot xuất phát rải ở Phố ăn uống, Khu trò chơi, Sân vòng quay. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 706; **diện tích:** 25,200 m²; **mật độ:** 2.8 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 15, chưa nuốt được item level 8; cần GrowthCost 1.5 để nuốt được
- **Mục tiêu:** 30 `ticket_10` (có 275), 30 `popcorn_bucket_10` (có 191), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Amusement Park", an original continuous miniature world. Pale paved plazas in soft colours with wide walkways and small green planters. Architecture: candy-striped booths and rides. Details: bunting strings with no writing. Main landmark: a giant colourful ferris wheel.

LAYOUT: the whole map is one single flat rectangle, 180 by 140 m, with straight edges and no notches, divided into connected regions. Park Gate (90 by 70 m rectangle): tickets and popcorn; Snack Alley (90 by 70 m rectangle): food carts and bumper cars; Games Corner (90 by 70 m rectangle): carousel horses and game booths; Wheel Plaza (90 by 70 m rectangle): carousels and the ferris wheel. Snack Alley lies to the right of Park Gate, joined by a wide open connection; Games Corner lies behind Park Gate, joined by a wide open connection; Wheel Plaza lies behind Snack Alley, joined by a wide open connection; Wheel Plaza lies to the right of Games Corner, joined by a wide open connection. The player start is a clear open area in Park Gate near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. ticket, 0.2 m: small bright ride ticket with no writing.
2. popcorn bucket, 0.5 m: striped popcorn bucket.
3. food cart, 1.6 m: small cart with an awning.
4. bumper car, 2 m: rounded bumper car.
5. carousel horse, 3.3 m: white horse on a small round base.
6. game booth, 4.7 m: striped game stall.
7. carousel, 8 m: striped carousel with horses.
8. ferris wheel, 12.5 m: colourful wheel on a compact base, about 28 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Wheel Plaza.

COLOUR: candy pink, turquoise, sunny yellow and red. LIGHT: soft bright daylight and soft shadows. MOOD: festive, bright and fun.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Amusement Park". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. ticket (0.2 m): small bright ride ticket with no writing.
2. popcorn bucket (0.5 m): striped popcorn bucket.
3. food cart (1.6 m): small cart with an awning.
4. bumper car (2 m): rounded bumper car.
5. carousel horse (3.3 m): white horse on a small round base.
6. game booth (4.7 m): striped game stall.
7. carousel (8 m): striped carousel with horses.
8. ferris wheel (12.5 m): colourful wheel on a compact base, about 28 m tall.

Consistent materials and palette: candy pink, turquoise, sunny yellow and red. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 10` trong sheet Maps, 4 dòng trong Khu vực, 8 dòng trong Items của `Rebuilt_Map01-10.xlsx`.
