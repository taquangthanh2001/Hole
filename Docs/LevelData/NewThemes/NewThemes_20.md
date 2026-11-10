# 20 theme mới cho Map 11–30

Toàn bộ là đề xuất, chưa có model hay scene Unity nào được tạo. Kích thước là chân đế (footprint), vì game so chân đế với hố. Chưa kiểm tra va chạm từng vị trí, chỉ tính tổng diện tích chân đế. Số lượng chính xác nằm ở bảng và `NewThemes_20.xlsx`; ảnh chỉ minh họa.

## Map 11 · Thuộc địa Mặt Trăng (Moon Colony)

### A. Nhận diện

- **ID:** `theme_11_moon_colony`, scene `L_Map11`
- **Ý tưởng:** Một khu định cư đồ chơi trên Mặt Trăng, nơi xe tự hành chạy giữa các vòm kính.
- **Điểm nhấn:** Tháp phóng tên lửa trắng cam
- **Bảng màu:** Xám bạc, trắng, cam, xanh ngọc
- **Đặc trưng:** Mặt đất có miệng hố nông, vòm kính, trái đất nhỏ trên nền trời

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `moon_rock_11` | Đá Mặt Trăng | 0.4 | Đá | Không | 238 | Bãi đáp | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small rounded pale grey rock with tiny craters |
| 2 | `oxygen_tank_11` | Bình oxy | 0.9 | Đồ vật | Không | 164 | Bãi đáp | Mồi nhỏ giúp lên cỡ sớm | chunky teal canister with an orange valve, lying on its side |
| 3 | `space_rover_small_11` | Robot thăm dò | 1.6 | Xe | Có | 97 | Khu nhà vòm | Cột mốc nhỏ đầu tiên | small round white robot on six fat wheels with a dish on top |
| 4 | `supply_pod_11` | Khoang tiếp tế | 2.6 | Đồ vật | Không | 55 | Khu nhà vòm | Cần lên vài cỡ, dẫn hố đi xa hơn | rounded orange capsule on stubby legs |
| 5 | `moon_buggy_11` | Xe địa hình | 4 | Xe | Có | 33 | Khu nhà vòm | Vật trung bình cho nhiều XP | open two-seat buggy with big soft tyres and a bright frame |
| 6 | `habitat_dome_11` | Nhà vòm | 6 | Nhà | Không | 15 | Khu nhà vòm | Mục tiêu lớn giữa ván | small white base with a teal glass dome and a round door |
| 7 | `research_station_11` | Trạm nghiên cứu | 8.5 | Nhà | Không | 5 | Bệ phóng | Công trình lớn, thưởng XP cao | stacked rounded white modules with a big dish on the roof |
| 8 | `launch_tower_11` | Tháp phóng tên lửa | 12.5 | Công trình | Không | 1 | Bệ phóng | Điểm nhấn cuối ván của map | slim rocket and gantry on a compact pad, about 35 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Bãi đáp | Chữ nhật | 90 | 90 | Khu nhà vòm (90 m) | 52% | 319 | small cargo and rover tracks around the spawn pad |
| Khu nhà vòm | Chữ nhật | 90 | 90 | Bãi đáp (90 m), Bệ phóng (90 m) | 39% | 239 | glass domes and habitat modules along wide plates |
| Bệ phóng | Chữ nhật | 90 | 80 | Khu nhà vòm (90 m) | 8% | 50 | open launch pad with the rocket at the back |

Hố người chơi xuất phát ở giữa **Bãi đáp**. Bot xuất phát rải ở Khu nhà vòm, Bệ phóng. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 608; **diện tích:** 23,400 m²; **mật độ:** 2.6 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 15, chưa nuốt được item level 8; cần GrowthCost 1.6 để nuốt được
- **Mục tiêu:** 30 `moon_rock_11` (có 238), 20 `space_rover_small_11` (có 97), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Moon Colony", an original continuous miniature world. Smooth pale grey moon dust with shallow round craters and pale metal walkway plates. Architecture: rounded white modules with teal glass domes and orange trim. Details: antennas and low solar panels lying flat beside the paths. Main landmark: a tall white and orange rocket standing in its launch tower.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Landing Field (90 by 90 m rectangle): small cargo and rover tracks around the spawn pad; Dome Quarter (90 by 90 m rectangle): glass domes and habitat modules along wide plates; Launch Site (90 by 80 m rectangle): open launch pad with the rocket at the back. Dome Quarter lies to the right of Landing Field, joined by a wide open connection; Launch Site lies behind Dome Quarter, joined by a wide open connection. The player start is a clear open area in Landing Field near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. moon rock, 0.4 m: small rounded pale grey rock with tiny craters.
2. oxygen tank, 0.9 m: chunky teal canister with an orange valve, lying on its side.
3. space rover small, 1.6 m: small round white robot on six fat wheels with a dish on top.
4. supply pod, 2.6 m: rounded orange capsule on stubby legs.
5. moon buggy, 4 m: open two-seat buggy with big soft tyres and a bright frame.
6. habitat dome, 6 m: small white base with a teal glass dome and a round door.
7. research station, 8.5 m: stacked rounded white modules with a big dish on the roof.
8. launch tower, 12.5 m: slim rocket and gantry on a compact pad, about 35 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Launch Site.

COLOUR: silver-grey, clean white, safety orange and teal. LIGHT: soft bright daylight and soft shadows. MOOD: calm, clean and curious, under a soft bright sky.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Moon Colony". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. moon rock (0.4 m): small rounded pale grey rock with tiny craters.
2. oxygen tank (0.9 m): chunky teal canister with an orange valve, lying on its side.
3. space rover small (1.6 m): small round white robot on six fat wheels with a dish on top.
4. supply pod (2.6 m): rounded orange capsule on stubby legs.
5. moon buggy (4 m): open two-seat buggy with big soft tyres and a bright frame.
6. habitat dome (6 m): small white base with a teal glass dome and a round door.
7. research station (8.5 m): stacked rounded white modules with a big dish on the roof.
8. launch tower (12.5 m): slim rocket and gantry on a compact pad, about 35 m tall.

Consistent materials and palette: silver-grey, clean white, safety orange and teal. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 11` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 12 · Thành phố San Hô (Coral Reef City)

### A. Nhận diện

- **ID:** `theme_12_coral_reef_city`, scene `L_Map12`
- **Ý tưởng:** Một thành phố dưới đáy biển sáng rực, nhà làm từ vỏ sò và san hô.
- **Điểm nhấn:** Cung điện vỏ sò khổng lồ
- **Bảng màu:** Xanh ngọc, hồng san hô, vàng cát, tím
- **Đặc trưng:** Bong bóng, rong biển mềm, ánh sáng gợn sóng trên nền cát

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `pearl_12` | Ngọc trai | 0.4 | Đồ vật | Không | 212 | Bãi cát | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small glossy white pearl on a tiny open shell |
| 2 | `starfish_12` | Sao biển | 0.8 | Động vật | Không | 148 | Bãi cát | Mồi nhỏ giúp lên cỡ sớm | plump orange five-armed starfish with soft dots |
| 3 | `clownfish_12` | Cá vui nhộn | 1.4 | Động vật | Có | 88 | Bãi cát | Cột mốc nhỏ đầu tiên | round striped orange fish hovering on a little stand of bubbles |
| 4 | `sea_turtle_12` | Rùa biển | 2.5 | Động vật | Có | 49 | Bãi cát | Cần lên vài cỡ, dẫn hố đi xa hơn | chunky green turtle with a patterned rounded shell |
| 5 | `coral_cluster_12` | Cụm san hô | 4 | Cây | Không | 30 | Khu cung điện | Vật trung bình cho nhiều XP | branching pink and violet coral clump |
| 6 | `shell_shop_12` | Cửa hàng vỏ sò | 6 | Nhà | Không | 14 | Khu cung điện | Mục tiêu lớn giữa ván | small spiral-shell shop with a round door and striped awning |
| 7 | `coral_tower_12` | Tháp san hô | 8.5 | Nhà | Không | 6 | Khu cung điện | Công trình lớn, thưởng XP cao | stacked coral house tower with round windows |
| 8 | `shell_palace_12` | Cung điện vỏ sò | 12.5 | Công trình | Không | 2 | Khu cung điện | Điểm nhấn cuối ván của map | fan-shaped palace holding a big pearl, about 28 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Bãi cát | Chữ nhật | 70 | 110 | Đại lộ san hô (60 m) | 62% | 341 | open sand with shells and small fish |
| Đại lộ san hô | Chữ nhật | 70 | 60 | Bãi cát (60 m), Khu cung điện (60 m) | 26% | 143 | colourful coral shops along a wide shell avenue |
| Khu cung điện | Chữ nhật | 70 | 110 | Đại lộ san hô (60 m) | 12% | 65 | kelp gardens around the shell palace |

Hố người chơi xuất phát ở giữa **Bãi cát**. Bot xuất phát rải ở Đại lộ san hô, Khu cung điện. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 549; **diện tích:** 19,600 m²; **mật độ:** 2.8 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 13, chưa nuốt được item level 8; cần GrowthCost 1.3 để nuốt được
- **Mục tiêu:** 30 `pearl_12` (có 212), 20 `clownfish_12` (có 88), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Coral Reef City", an original continuous miniature world. Smooth golden sea sand with pale shell-paved avenues and soft light ripples. Architecture: rounded coral towers, shell roofs and pearl details. Details: soft kelp and bubbles rising in small trails. Main landmark: a giant pearl-pink scallop-shell palace with a glowing pearl.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Sand Flats (70 by 110 m rectangle): open sand with shells and small fish; Coral Avenue (70 by 60 m rectangle): colourful coral shops along a wide shell avenue; Palace Garden (70 by 110 m rectangle): kelp gardens around the shell palace. Coral Avenue lies to the right of Sand Flats, joined by a wide open connection; Palace Garden lies to the right of Coral Avenue, joined by a wide open connection. The player start is a clear open area in Sand Flats near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. pearl, 0.4 m: small glossy white pearl on a tiny open shell.
2. starfish, 0.8 m: plump orange five-armed starfish with soft dots.
3. clownfish, 1.4 m: round striped orange fish hovering on a little stand of bubbles.
4. sea turtle, 2.5 m: chunky green turtle with a patterned rounded shell.
5. coral cluster, 4 m: branching pink and violet coral clump.
6. shell shop, 6 m: small spiral-shell shop with a round door and striped awning.
7. coral tower, 8.5 m: stacked coral house tower with round windows.
8. shell palace, 12.5 m: fan-shaped palace holding a big pearl, about 28 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Palace Garden.

COLOUR: turquoise, coral pink, golden sand and soft violet. LIGHT: soft bright daylight and soft shadows. MOOD: bright, dreamy and playful, like sunlight through shallow water.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Coral Reef City". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. pearl (0.4 m): small glossy white pearl on a tiny open shell.
2. starfish (0.8 m): plump orange five-armed starfish with soft dots.
3. clownfish (1.4 m): round striped orange fish hovering on a little stand of bubbles.
4. sea turtle (2.5 m): chunky green turtle with a patterned rounded shell.
5. coral cluster (4 m): branching pink and violet coral clump.
6. shell shop (6 m): small spiral-shell shop with a round door and striped awning.
7. coral tower (8.5 m): stacked coral house tower with round windows.
8. shell palace (12.5 m): fan-shaped palace holding a big pearl, about 28 m tall.

Consistent materials and palette: turquoise, coral pink, golden sand and soft violet. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 12` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 13 · Thị trấn Bánh Kẹo (Candy Bakery Town)

### A. Nhận diện

- **ID:** `theme_13_candy_bakery_town`, scene `L_Map13`
- **Ý tưởng:** Một thị trấn làm bằng bánh và kẹo, nơi mọi con phố đều thơm mùi đường.
- **Điểm nhấn:** Tháp bánh kem nhiều tầng
- **Bảng màu:** Hồng pastel, kem, nâu socola, bạc hà
- **Đặc trưng:** Đường bánh quy, hồ siro, hàng rào kẹo gậy

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `gumdrop_13` | Kẹo dẻo | 0.4 | Đồ vật | Không | 241 | Quảng trường kẹo | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small sugary dome in a bright fruit colour |
| 2 | `donut_13` | Bánh donut | 1 | Đồ vật | Không | 168 | Quảng trường kẹo | Mồi nhỏ giúp lên cỡ sớm | plump pink glazed ring with sprinkles |
| 3 | `lollipop_tree_13` | Cây kẹo mút | 1.7 | Cây | Không | 99 | Phố bánh quy | Cột mốc nhỏ đầu tiên | swirled lollipop on a striped stick |
| 4 | `cupcake_cart_13` | Xe bánh cupcake | 2.8 | Xe | Có | 56 | Phố bánh quy | Cần lên vài cỡ, dẫn hố đi xa hơn | little cart shaped like a cupcake on round wheels |
| 5 | `jelly_block_13` | Khối thạch | 4.2 | Đồ vật | Không | 34 | Phố bánh quy | Vật trung bình cho nhiều XP | wobbly translucent red jelly cube on a plate |
| 6 | `gingerbread_house_13` | Nhà bánh gừng | 6.2 | Nhà | Không | 16 | Phố bánh quy | Mục tiêu lớn giữa ván | small biscuit house with thick white icing |
| 7 | `chocolate_shop_13` | Tiệm socola | 8.8 | Nhà | Không | 6 | Phố bánh quy | Công trình lớn, thưởng XP cao | two-storey chocolate-bar shop with a wafer roof |
| 8 | `cake_tower_13` | Tháp bánh kem | 13 | Công trình | Không | 1 | Đồi bánh kem | Điểm nhấn cuối ván của map | five-tier cake with dripping icing, about 26 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Quảng trường kẹo | Chữ nhật | 90 | 80 | Phố bánh quy (40 m) | 52% | 325 | candy scattered across a biscuit plaza |
| Phố bánh quy | Chữ nhật | 90 | 80 | Quảng trường kẹo (40 m), Đồi bánh kem (40 m) | 40% | 246 | gingerbread shops along frosted streets |
| Đồi bánh kem | Chữ nhật | 90 | 70 | Phố bánh quy (40 m) | 8% | 50 | wide plaza around the cake tower |

Hố người chơi xuất phát ở giữa **Quảng trường kẹo**. Bot xuất phát rải ở Phố bánh quy, Đồi bánh kem. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 621; **diện tích:** 20,700 m²; **mật độ:** 3.0 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 16, chưa nuốt được item level 8; cần GrowthCost 1.6 để nuốt được
- **Mục tiêu:** 30 `gumdrop_13` (có 241), 20 `lollipop_tree_13` (có 99), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Candy Bakery Town", an original continuous miniature world. Soft mint frosting ground with biscuit-tile streets and small glossy syrup ponds. Architecture: gingerbread walls, icing trims and wafer roofs. Details: candy-cane fences and lollipop lamps. Main landmark: a towering multi-layer strawberry cake with a cherry on top.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Sweet Square (90 by 80 m rectangle): candy scattered across a biscuit plaza; Cookie Row (90 by 80 m rectangle): gingerbread shops along frosted streets; Cake Hill Plaza (90 by 70 m rectangle): wide plaza around the cake tower. Cookie Row lies behind Sweet Square, joined by a wide open connection; Cake Hill Plaza lies behind Cookie Row, joined by a wide open connection. The player start is a clear open area in Sweet Square near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. gumdrop, 0.4 m: small sugary dome in a bright fruit colour.
2. donut, 1 m: plump pink glazed ring with sprinkles.
3. lollipop tree, 1.7 m: swirled lollipop on a striped stick.
4. cupcake cart, 2.8 m: little cart shaped like a cupcake on round wheels.
5. jelly block, 4.2 m: wobbly translucent red jelly cube on a plate.
6. gingerbread house, 6.2 m: small biscuit house with thick white icing.
7. chocolate shop, 8.8 m: two-storey chocolate-bar shop with a wafer roof.
8. cake tower, 13 m: five-tier cake with dripping icing, about 26 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Cake Hill Plaza.

COLOUR: pastel pink, cream, chocolate brown and mint. LIGHT: soft bright daylight and soft shadows. MOOD: sweet, cheerful and silly.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Candy Bakery Town". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. gumdrop (0.4 m): small sugary dome in a bright fruit colour.
2. donut (1 m): plump pink glazed ring with sprinkles.
3. lollipop tree (1.7 m): swirled lollipop on a striped stick.
4. cupcake cart (2.8 m): little cart shaped like a cupcake on round wheels.
5. jelly block (4.2 m): wobbly translucent red jelly cube on a plate.
6. gingerbread house (6.2 m): small biscuit house with thick white icing.
7. chocolate shop (8.8 m): two-storey chocolate-bar shop with a wafer roof.
8. cake tower (13 m): five-tier cake with dripping icing, about 26 m tall.

Consistent materials and palette: pastel pink, cream, chocolate brown and mint. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 13` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 14 · Làng Hoa Anh Đào (Cherry Blossom Village)

### A. Nhận diện

- **ID:** `theme_14_cherry_blossom_village`, scene `L_Map14`
- **Ý tưởng:** Một ngôi làng phương Đông yên bình giữa mùa hoa anh đào.
- **Điểm nhấn:** Tháp năm tầng mái cong
- **Bảng màu:** Hồng phấn, đỏ son, trắng, xanh rêu
- **Đặc trưng:** Cổng gỗ đỏ, cầu vòm, ao cá, cánh hoa rơi

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `paper_lantern_14` | Đèn giấy | 0.4 | Đồ vật | Không | 230 | Làng ven ao | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small round red paper lantern on a low stand |
| 2 | `koi_fish_14` | Cá chép | 0.9 | Động vật | Có | 159 | Làng ven ao | Mồi nhỏ giúp lên cỡ sớm | chubby white and orange koi on a small water disc |
| 3 | `stone_lantern_14` | Đèn đá | 1.5 | Đồ vật | Không | 94 | Làng ven ao | Cột mốc nhỏ đầu tiên | stout grey stone lantern with a little roof |
| 4 | `cherry_tree_14` | Cây anh đào | 3 | Cây | Không | 53 | Làng ven ao | Cần lên vài cỡ, dẫn hố đi xa hơn | round fluffy pink tree on a curved dark trunk |
| 5 | `red_gate_14` | Cổng gỗ đỏ | 4.5 | Công trình | Không | 32 | Làng ven ao | Vật trung bình cho nhiều XP | simple vermilion wooden gate with two posts and a curved beam |
| 6 | `tea_house_14` | Nhà trà | 6.2 | Nhà | Không | 15 | Vườn anh đào | Mục tiêu lớn giữa ván | small wooden house with curved roof and paper screens |
| 7 | `village_hall_14` | Nhà làng | 8.8 | Nhà | Không | 6 | Sân tháp | Công trình lớn, thưởng XP cao | wide two-tier wooden hall with a veranda |
| 8 | `five_tier_pagoda_14` | Tháp năm tầng | 12.5 | Công trình | Không | 1 | Sân tháp | Điểm nhấn cuối ván của map | compact five-tier pagoda, about 30 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Làng ven ao | Chữ nhật | 190 | 70 | Vườn anh đào (70 m) | 72% | 424 | long open lane of lanterns and petals |
| Vườn anh đào | Chữ nhật | 70 | 70 | Làng ven ao (70 m), Sân tháp (70 m) | 22% | 127 | cherry trees and tea houses |
| Sân tháp | Chữ nhật | 90 | 60 | Vườn anh đào (70 m) | 7% | 39 | gravel courtyard around the pagoda |

Hố người chơi xuất phát ở giữa **Làng ven ao**. Bot xuất phát rải ở Vườn anh đào, Sân tháp. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 590; **diện tích:** 23,600 m²; **mật độ:** 2.5 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 16, chưa nuốt được item level 8; cần GrowthCost 1.75 để nuốt được
- **Mục tiêu:** 30 `paper_lantern_14` (có 230), 20 `stone_lantern_14` (có 94), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Cherry Blossom Village", an original continuous miniature world. Soft moss-green grass with pale raked gravel paths, koi ponds and scattered pink petals. Architecture: wooden houses with curved tile roofs and paper screens. Details: stone lanterns and round trimmed bushes. Main landmark: a five-tier curved-roof pagoda in red and dark teal.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Pond Lane (190 by 70 m rectangle): long open lane of lanterns and petals; Blossom Garden (70 by 70 m rectangle): cherry trees and tea houses; Pagoda Court (90 by 60 m rectangle): gravel courtyard around the pagoda. Blossom Garden lies behind Pond Lane, joined by a wide open connection; Pagoda Court lies behind Blossom Garden, joined by a wide open connection. The player start is a clear open area in Pond Lane near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. paper lantern, 0.4 m: small round red paper lantern on a low stand.
2. koi fish, 0.9 m: chubby white and orange koi on a small water disc.
3. stone lantern, 1.5 m: stout grey stone lantern with a little roof.
4. cherry tree, 3 m: round fluffy pink tree on a curved dark trunk.
5. red gate, 4.5 m: simple vermilion wooden gate with two posts and a curved beam.
6. tea house, 6.2 m: small wooden house with curved roof and paper screens.
7. village hall, 8.8 m: wide two-tier wooden hall with a veranda.
8. five tier pagoda, 12.5 m: compact five-tier pagoda, about 30 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Pagoda Court.

COLOUR: blossom pink, vermilion red, white and moss green. LIGHT: soft bright daylight and soft shadows. MOOD: peaceful, delicate and warm.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Cherry Blossom Village". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. paper lantern (0.4 m): small round red paper lantern on a low stand.
2. koi fish (0.9 m): chubby white and orange koi on a small water disc.
3. stone lantern (1.5 m): stout grey stone lantern with a little roof.
4. cherry tree (3 m): round fluffy pink tree on a curved dark trunk.
5. red gate (4.5 m): simple vermilion wooden gate with two posts and a curved beam.
6. tea house (6.2 m): small wooden house with curved roof and paper screens.
7. village hall (8.8 m): wide two-tier wooden hall with a veranda.
8. five tier pagoda (12.5 m): compact five-tier pagoda, about 30 m tall.

Consistent materials and palette: blossom pink, vermilion red, white and moss green. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 14` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 15 · Thị trấn Miền Tây (Wild West Town)

### A. Nhận diện

- **ID:** `theme_15_wild_west_town`, scene `L_Map15`
- **Ý tưởng:** Một thị trấn cao bồi giữa sa mạc đá đỏ, có tàu hơi nước chạy ngang.
- **Điểm nhấn:** Tháp nước gỗ khổng lồ
- **Bảng màu:** Cam đất, nâu gỗ, vàng cát, xanh xương rồng
- **Đặc trưng:** Vách đá đỏ thấp, phố gỗ, đường ray nhỏ

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `horseshoe_15` | Móng ngựa | 0.4 | Đồ vật | Không | 220 | Phố chính | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small chunky golden horseshoe |
| 2 | `wooden_barrel_15` | Thùng gỗ | 1 | Đồ vật | Không | 153 | Phố chính | Mồi nhỏ giúp lên cỡ sớm | round barrel with dark metal hoops |
| 3 | `cactus_15` | Cây xương rồng | 1.6 | Cây | Không | 90 | Phố chính | Cột mốc nhỏ đầu tiên | plump green cactus with two raised arms |
| 4 | `tumble_horse_15` | Ngựa | 2.6 | Động vật | Có | 51 | Phố chính | Cần lên vài cỡ, dẫn hố đi xa hơn | friendly stocky brown horse with a saddle |
| 5 | `covered_wagon_15` | Xe ngựa mui bạt | 4.2 | Xe | Có | 31 | Thung lũng đá đỏ | Vật trung bình cho nhiều XP | wagon with a cream cloth canopy and big wheels |
| 6 | `saloon_15` | Quán rượu gỗ | 6.5 | Nhà | Không | 14 | Thung lũng đá đỏ | Mục tiêu lớn giữa ván | small false-front wooden bar with swing doors and no signage |
| 7 | `train_depot_15` | Nhà ga miền Tây | 9 | Nhà | Không | 5 | Thung lũng đá đỏ | Công trình lớn, thưởng XP cao | long wooden station with a deep porch |
| 8 | `water_tower_15` | Tháp nước gỗ | 12 | Công trình | Không | 1 | Thung lũng đá đỏ | Điểm nhấn cuối ván của map | round wooden tank on tall timber legs, about 24 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Phố chính | Chữ nhật | 150 | 90 | Thung lũng đá đỏ (90 m) | 87% | 492 | wide dirt street with wooden shops |
| Thung lũng đá đỏ | Chữ nhật | 70 | 130 | Phố chính (90 m) | 13% | 73 | open desert with cacti, the water tower and low mesa rocks |

Hố người chơi xuất phát ở giữa **Phố chính**. Bot xuất phát rải ở Thung lũng đá đỏ. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 565; **diện tích:** 22,600 m²; **mật độ:** 2.5 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 14, chưa nuốt được item level 8; cần GrowthCost 1.75 để nuốt được
- **Mục tiêu:** 30 `horseshoe_15` (có 220), 20 `cactus_15` (có 90), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Wild West Town", an original continuous miniature world. Warm orange desert sand with pale dirt streets and small tufts of dry grass. Architecture: false-front wooden buildings with porches and shingle roofs. Details: wagon wheels and short wooden fences. Main landmark: a giant wooden water tower beside a big red mesa rock.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Main Street (150 by 90 m rectangle): wide dirt street with wooden shops; Red Mesa Yard (70 by 130 m rectangle): open desert with cacti, the water tower and low mesa rocks. Red Mesa Yard lies to the right of Main Street, joined by a wide open connection. The player start is a clear open area in Main Street near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. horseshoe, 0.4 m: small chunky golden horseshoe.
2. wooden barrel, 1 m: round barrel with dark metal hoops.
3. cactus, 1.6 m: plump green cactus with two raised arms.
4. tumble horse, 2.6 m: friendly stocky brown horse with a saddle.
5. covered wagon, 4.2 m: wagon with a cream cloth canopy and big wheels.
6. saloon, 6.5 m: small false-front wooden bar with swing doors and no signage.
7. train depot, 9 m: long wooden station with a deep porch.
8. water tower, 12 m: round wooden tank on tall timber legs, about 24 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Red Mesa Yard.

COLOUR: terracotta, warm wood, golden sand and cactus green. LIGHT: soft bright daylight and soft shadows. MOOD: sunny, adventurous and goofy.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Wild West Town". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. horseshoe (0.4 m): small chunky golden horseshoe.
2. wooden barrel (1 m): round barrel with dark metal hoops.
3. cactus (1.6 m): plump green cactus with two raised arms.
4. tumble horse (2.6 m): friendly stocky brown horse with a saddle.
5. covered wagon (4.2 m): wagon with a cream cloth canopy and big wheels.
6. saloon (6.5 m): small false-front wooden bar with swing doors and no signage.
7. train depot (9 m): long wooden station with a deep porch.
8. water tower (12 m): round wooden tank on tall timber legs, about 24 m tall.

Consistent materials and palette: terracotta, warm wood, golden sand and cactus green. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 15` trong sheet Maps, 2 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 16 · Công trường Hóa Thạch (Dino Dig Site)

### A. Nhận diện

- **ID:** `theme_16_dino_dig_site`, scene `L_Map16`
- **Ý tưởng:** Một khu khai quật vui nhộn, nơi xương khủng long nhô lên giữa đất đá.
- **Điểm nhấn:** Bộ xương khủng long khổng lồ
- **Bảng màu:** Vàng đất, kem xương, xanh lá, cam
- **Đặc trưng:** Hố đào có viền đá, cây dương xỉ, lều nghiên cứu

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `fossil_shell_16` | Vỏ ốc hóa thạch | 0.4 | Đồ vật | Không | 200 | Trại thám hiểm | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small spiral stone shell |
| 2 | `dig_bucket_16` | Xô đào | 0.9 | Đồ vật | Không | 140 | Trại thám hiểm | Mồi nhỏ giúp lên cỡ sớm | bright orange bucket with a tiny shovel |
| 3 | `dino_egg_16` | Trứng khủng long | 1.5 | Đồ vật | Không | 83 | Bãi đào | Cột mốc nhỏ đầu tiên | big speckled egg in a nest of pebbles |
| 4 | `giant_fern_16` | Cây dương xỉ lớn | 2.6 | Cây | Không | 47 | Bãi đào | Cần lên vài cỡ, dẫn hố đi xa hơn | fan of broad green fronds on a short trunk |
| 5 | `dig_truck_16` | Xe khai quật | 4.2 | Xe | Có | 28 | Rừng dương xỉ | Vật trung bình cho nhiều XP | stubby yellow truck with a small crane |
| 6 | `camp_lab_16` | Lều nghiên cứu | 6 | Nhà | Không | 13 | Rừng dương xỉ | Mục tiêu lớn giữa ván | large canvas tent with a wooden deck and crates |
| 7 | `fossil_museum_16` | Nhà bảo tàng nhỏ | 8.8 | Nhà | Không | 6 | Rừng dương xỉ | Công trình lớn, thưởng XP cao | rounded sand-coloured hall with big arched windows |
| 8 | `dino_skeleton_16` | Bộ xương khủng long | 12.5 | Công trình | Không | 1 | Quảng trường xương | Điểm nhấn cuối ván của map | long-necked cartoon skeleton, compact base, about 22 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Trại thám hiểm | Chữ nhật | 80 | 70 | Bãi đào (70 m) | 38% | 199 | tents, tools and crates around the spawn |
| Bãi đào | Chữ nhật | 70 | 80 | Trại thám hiểm (70 m), Rừng dương xỉ (70 m) | 36% | 188 | open dig patches with fossils |
| Rừng dương xỉ | Chữ nhật | 80 | 70 | Bãi đào (70 m), Quảng trường xương (70 m) | 19% | 101 | fern trees and rocks |
| Quảng trường xương | Chữ nhật | 60 | 80 | Rừng dương xỉ (70 m) | 6% | 30 | stone plaza with the skeleton and museum |

Hố người chơi xuất phát ở giữa **Trại thám hiểm**. Bot xuất phát rải ở Bãi đào, Rừng dương xỉ, Quảng trường xương. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 518; **diện tích:** 21,600 m²; **mật độ:** 2.4 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 13, chưa nuốt được item level 8; cần GrowthCost 1.45 để nuốt được
- **Mục tiêu:** 30 `fossil_shell_16` (có 200), 20 `dino_egg_16` (có 83), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Dino Dig Site", an original continuous miniature world. Warm yellow-brown earth with terraced shallow dig patches and pale gravel tracks. Architecture: canvas tents, wooden scaffolds and rounded museum buildings. Details: giant ferns and rope barriers. Main landmark: a giant cream dinosaur skeleton standing on a rock base.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Base Camp (80 by 70 m rectangle): tents, tools and crates around the spawn; Fossil Field (70 by 80 m rectangle): open dig patches with fossils; Fern Grove (80 by 70 m rectangle): fern trees and rocks; Skeleton Plaza (60 by 80 m rectangle): stone plaza with the skeleton and museum. Fossil Field lies to the right of Base Camp, joined by a wide open connection; Fern Grove lies behind Fossil Field, joined by a wide open connection; Skeleton Plaza lies to the right of Fern Grove, joined by a wide open connection. The player start is a clear open area in Base Camp near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. fossil shell, 0.4 m: small spiral stone shell.
2. dig bucket, 0.9 m: bright orange bucket with a tiny shovel.
3. dino egg, 1.5 m: big speckled egg in a nest of pebbles.
4. giant fern, 2.6 m: fan of broad green fronds on a short trunk.
5. dig truck, 4.2 m: stubby yellow truck with a small crane.
6. camp lab, 6 m: large canvas tent with a wooden deck and crates.
7. fossil museum, 8.8 m: rounded sand-coloured hall with big arched windows.
8. dino skeleton, 12.5 m: long-necked cartoon skeleton, compact base, about 22 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Skeleton Plaza.

COLOUR: sandy yellow, bone cream, leaf green and safety orange. LIGHT: soft bright daylight and soft shadows. MOOD: adventurous, sunny and educational.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Dino Dig Site". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. fossil shell (0.4 m): small spiral stone shell.
2. dig bucket (0.9 m): bright orange bucket with a tiny shovel.
3. dino egg (1.5 m): big speckled egg in a nest of pebbles.
4. giant fern (2.6 m): fan of broad green fronds on a short trunk.
5. dig truck (4.2 m): stubby yellow truck with a small crane.
6. camp lab (6 m): large canvas tent with a wooden deck and crates.
7. fossil museum (8.8 m): rounded sand-coloured hall with big arched windows.
8. dino skeleton (12.5 m): long-necked cartoon skeleton, compact base, about 22 m tall.

Consistent materials and palette: sandy yellow, bone cream, leaf green and safety orange. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 16` trong sheet Maps, 4 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 17 · Căn Bếp Khổng Lồ (Giant Kitchen)

### A. Nhận diện

- **ID:** `theme_17_giant_kitchen`, scene `L_Map17`
- **Ý tưởng:** Hố chạy trên mặt bàn bếp khổng lồ giữa bát đĩa và đồ ăn.
- **Điểm nhấn:** Máy trộn bột khổng lồ
- **Bảng màu:** Trắng men, đỏ cà chua, gỗ sáng, vàng bơ
- **Đặc trưng:** Mặt bàn ô gạch, thớt gỗ làm đường, đồ dùng phóng to

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `sugar_cube_17` | Viên đường | 0.4 | Đồ vật | Không | 249 | Mặt bàn trước | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small rounded white sugar cube |
| 2 | `cherry_tomato_17` | Cà chua bi | 0.9 | Đồ vật | Không | 173 | Mặt bàn trước | Mồi nhỏ giúp lên cỡ sớm | glossy red tomato with a green stem |
| 3 | `teacup_17` | Tách trà | 1.6 | Đồ vật | Không | 102 | Mặt bàn trước | Cột mốc nhỏ đầu tiên | round white cup on a saucer |
| 4 | `salt_shaker_17` | Lọ muối | 2.6 | Đồ vật | Không | 58 | Mặt bàn trước | Cần lên vài cỡ, dẫn hố đi xa hơn | stout glass shaker with a metal cap |
| 5 | `cooking_pot_17` | Nồi nấu | 4.2 | Đồ vật | Không | 35 | Góc bếp | Vật trung bình cho nhiều XP | round red pot with a lid and two handles |
| 6 | `toaster_17` | Máy nướng bánh | 6.2 | Công trình | Không | 16 | Góc bếp | Mục tiêu lớn giữa ván | chunky chrome toaster with two toast slices |
| 7 | `kettle_17` | Ấm đun nước | 8.5 | Công trình | Không | 6 | Góc bếp | Công trình lớn, thưởng XP cao | big round teal kettle with a curved spout |
| 8 | `stand_mixer_17` | Máy trộn bột | 12.5 | Công trình | Không | 1 | Góc bếp | Điểm nhấn cuối ván của map | tall stand mixer with bowl, about 22 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Mặt bàn trước | Chữ nhật | 120 | 100 | Góc bếp (80 m) | 87% | 557 | fruit, cutlery and crumbs around the spawn |
| Góc bếp | Chữ nhật | 80 | 100 | Mặt bàn trước (80 m) | 13% | 83 | pots, toaster and the stand mixer |

Hố người chơi xuất phát ở giữa **Mặt bàn trước**. Bot xuất phát rải ở Góc bếp. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 640; **diện tích:** 20,000 m²; **mật độ:** 3.2 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 16, chưa nuốt được item level 8; cần GrowthCost 1.8 để nuốt được
- **Mục tiêu:** 30 `sugar_cube_17` (có 249), 20 `teacup_17` (có 102), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Giant Kitchen", an original continuous miniature world. One huge checker-tiled kitchen counter with wide light-wood chopping boards as pathways. Architecture: oversized kitchen appliances, jars and pots treated as buildings. Details: crumbs, little herb pots and folded towels. Main landmark: a huge glossy red stand mixer with a steel bowl.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Front Counter (120 by 100 m rectangle): fruit, cutlery and crumbs around the spawn; Stove Corner (80 by 100 m rectangle): pots, toaster and the stand mixer. Stove Corner lies behind Front Counter, joined by a wide open connection. The player start is a clear open area in Front Counter near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. sugar cube, 0.4 m: small rounded white sugar cube.
2. cherry tomato, 0.9 m: glossy red tomato with a green stem.
3. teacup, 1.6 m: round white cup on a saucer.
4. salt shaker, 2.6 m: stout glass shaker with a metal cap.
5. cooking pot, 4.2 m: round red pot with a lid and two handles.
6. toaster, 6.2 m: chunky chrome toaster with two toast slices.
7. kettle, 8.5 m: big round teal kettle with a curved spout.
8. stand mixer, 12.5 m: tall stand mixer with bowl, about 22 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Stove Corner.

COLOUR: enamel white, tomato red, light wood and butter yellow. LIGHT: soft bright daylight and soft shadows. MOOD: funny, bright and homely.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Giant Kitchen". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. sugar cube (0.4 m): small rounded white sugar cube.
2. cherry tomato (0.9 m): glossy red tomato with a green stem.
3. teacup (1.6 m): round white cup on a saucer.
4. salt shaker (2.6 m): stout glass shaker with a metal cap.
5. cooking pot (4.2 m): round red pot with a lid and two handles.
6. toaster (6.2 m): chunky chrome toaster with two toast slices.
7. kettle (8.5 m): big round teal kettle with a curved spout.
8. stand mixer (12.5 m): tall stand mixer with bowl, about 22 m tall.

Consistent materials and palette: enamel white, tomato red, light wood and butter yellow. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 17` trong sheet Maps, 2 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 18 · Đô Thị Tương Lai (Sky Metropolis)

### A. Nhận diện

- **ID:** `theme_18_sky_metropolis`, scene `L_Map18`
- **Ý tưởng:** Một thành phố tương lai sạch sẽ với xe bay và tháp kính tròn.
- **Điểm nhấn:** Tháp xoắn pha lê
- **Bảng màu:** Trắng, xanh dương, tím nhạt, xanh mint
- **Đặc trưng:** Đường phát sáng nhẹ, xe bay thấp, công viên trên mái

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `energy_cell_18` | Pin năng lượng | 0.4 | Đồ vật | Không | 213 | Bến xe bay | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small glowing mint capsule |
| 2 | `mini_drone_18` | Drone nhỏ | 0.9 | Xe | Có | 148 | Bến xe bay | Mồi nhỏ giúp lên cỡ sớm | round white drone with four little rotors |
| 3 | `helper_robot_18` | Robot trợ lý | 1.6 | Người | Có | 88 | Công viên | Cột mốc nhỏ đầu tiên | friendly egg-shaped robot with a screen face |
| 4 | `hover_bench_18` | Ghế bay | 2.6 | Đồ vật | Không | 49 | Công viên | Cần lên vài cỡ, dẫn hố đi xa hơn | curved white bench hovering over a blue ring |
| 5 | `hover_car_18` | Xe bay | 4.2 | Xe | Có | 30 | Trung tâm | Vật trung bình cho nhiều XP | rounded bubble-top car hovering with no wheels |
| 6 | `capsule_house_18` | Nhà viên nang | 6 | Nhà | Không | 14 | Trung tâm | Mục tiêu lớn giữa ván | white capsule home with a big round window |
| 7 | `glass_tower_18` | Tháp kính | 9 | Nhà | Không | 6 | Khu tháp | Công trình lớn, thưởng XP cao | rounded blue glass tower with white rings |
| 8 | `crystal_spire_18` | Tháp xoắn pha lê | 12.5 | Công trình | Không | 1 | Khu tháp | Điểm nhấn cuối ván của map | twisting crystal tower, about 40 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Bến xe bay | Chữ nhật | 70 | 70 | Trung tâm (70 m) | 38% | 210 | wide plaza of small drones and pods |
| Công viên | Chữ nhật | 70 | 70 | Trung tâm (70 m) | 36% | 197 | round parks and bots |
| Trung tâm | Chữ nhật | 70 | 70 | Bến xe bay (70 m), Công viên (70 m), Khu tháp (70 m) | 19% | 106 | capsule towers around a wide ring road |
| Khu tháp | Chữ nhật | 70 | 70 | Trung tâm (70 m) | 7% | 36 | open court with the crystal spire |

Hố người chơi xuất phát ở giữa **Bến xe bay**. Bot xuất phát rải ở Công viên, Trung tâm, Khu tháp. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 549; **diện tích:** 19,600 m²; **mật độ:** 2.8 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 14, chưa nuốt được item level 8; cần GrowthCost 1.55 để nuốt được
- **Mục tiêu:** 30 `energy_cell_18` (có 213), 20 `helper_robot_18` (có 88), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Sky Metropolis", an original continuous miniature world. Pale polished ground with wide mint-lit avenues and small round grass parks. Architecture: smooth white capsule towers with blue glass and rounded corners. Details: hover benches and floating round planters. Main landmark: a slender twisting crystal spire with a glowing ring.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Hover Stop (70 by 70 m rectangle): wide plaza of small drones and pods; Green Loop (70 by 70 m rectangle): round parks and bots; Central Ring (70 by 70 m rectangle): capsule towers around a wide ring road; Spire Court (70 by 70 m rectangle): open court with the crystal spire. Central Ring lies behind Hover Stop, joined by a wide open connection; Central Ring lies to the right of Green Loop, joined by a wide open connection; Spire Court lies to the right of Central Ring, joined by a wide open connection. The player start is a clear open area in Hover Stop near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. energy cell, 0.4 m: small glowing mint capsule.
2. mini drone, 0.9 m: round white drone with four little rotors.
3. helper robot, 1.6 m: friendly egg-shaped robot with a screen face.
4. hover bench, 2.6 m: curved white bench hovering over a blue ring.
5. hover car, 4.2 m: rounded bubble-top car hovering with no wheels.
6. capsule house, 6 m: white capsule home with a big round window.
7. glass tower, 9 m: rounded blue glass tower with white rings.
8. crystal spire, 12.5 m: twisting crystal tower, about 40 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Spire Court.

COLOUR: white, sky blue, soft violet and mint. LIGHT: soft bright daylight and soft shadows. MOOD: optimistic, clean and futuristic.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Sky Metropolis". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. energy cell (0.4 m): small glowing mint capsule.
2. mini drone (0.9 m): round white drone with four little rotors.
3. helper robot (1.6 m): friendly egg-shaped robot with a screen face.
4. hover bench (2.6 m): curved white bench hovering over a blue ring.
5. hover car (4.2 m): rounded bubble-top car hovering with no wheels.
6. capsule house (6 m): white capsule home with a big round window.
7. glass tower (9 m): rounded blue glass tower with white rings.
8. crystal spire (12.5 m): twisting crystal tower, about 40 m tall.

Consistent materials and palette: white, sky blue, soft violet and mint. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 18` trong sheet Maps, 4 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 19 · Đền Sông Nile (Nile Temple)

### A. Nhận diện

- **ID:** `theme_19_nile_temple`, scene `L_Map19`
- **Ý tưởng:** Một vùng đất Ai Cập cổ đại với đền đá, cột lớn và dòng sông xanh.
- **Điểm nhấn:** Kim tự tháp vàng
- **Bảng màu:** Vàng cát, xanh ngọc, trắng đá, vàng kim
- **Đặc trưng:** Sông xanh có cầu đá, cột khắc hình đơn giản, cây chà là

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `scarab_19` | Bọ hung vàng | 0.4 | Đồ vật | Không | 200 | Bến sông | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small golden beetle charm |
| 2 | `clay_jar_19` | Vò đất | 0.9 | Đồ vật | Không | 140 | Bến sông | Mồi nhỏ giúp lên cỡ sớm | round terracotta jar with a turquoise band |
| 3 | `date_palm_19` | Cây chà là | 1.6 | Cây | Không | 83 | Đại lộ tượng | Cột mốc nhỏ đầu tiên | short palm with fat fronds |
| 4 | `camel_19` | Lạc đà | 2.7 | Động vật | Có | 47 | Đại lộ tượng | Cần lên vài cỡ, dẫn hố đi xa hơn | chubby one-hump camel with a bright blanket |
| 5 | `reed_boat_19` | Thuyền sậy | 4.2 | Xe | Có | 28 | Đại lộ tượng | Vật trung bình cho nhiều XP | curved reed boat with a small sail |
| 6 | `stone_column_19` | Cột đền | 5.8 | Công trình | Không | 13 | Đại lộ tượng | Mục tiêu lớn giữa ván | cluster of thick columns with lotus tops, no writing |
| 7 | `sand_temple_19` | Đền đá | 8.8 | Nhà | Không | 6 | Đại lộ tượng | Công trình lớn, thưởng XP cao | small flat-roof temple with a wide doorway |
| 8 | `step_pyramid_19` | Kim tự tháp | 12.5 | Công trình | Không | 1 | Sân kim tự tháp | Điểm nhấn cuối ván của map | compact stepped pyramid with gold cap, about 20 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Bến sông | Chữ nhật | 90 | 80 | Đại lộ tượng (40 m) | 52% | 269 | jars and boats beside the canal |
| Đại lộ tượng | Chữ nhật | 90 | 80 | Bến sông (40 m), Sân kim tự tháp (40 m) | 40% | 205 | wide road between small statues and columns |
| Sân kim tự tháp | Chữ nhật | 90 | 70 | Đại lộ tượng (40 m) | 8% | 44 | open sand court with the pyramid |

Hố người chơi xuất phát ở giữa **Bến sông**. Bot xuất phát rải ở Đại lộ tượng, Sân kim tự tháp. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 518; **diện tích:** 20,700 m²; **mật độ:** 2.5 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 13, chưa nuốt được item level 8; cần GrowthCost 1.45 để nuốt được
- **Mục tiêu:** 30 `scarab_19` (có 200), 20 `date_palm_19` (có 83), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Nile Temple", an original continuous miniature world. Warm golden sand with pale limestone roads and a shallow turquoise canal crossed by wide stone bridges. Architecture: thick stone columns, flat temples and gold trims. Details: date palms and papyrus clumps. Main landmark: a golden-capped stepped pyramid.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. River Dock (90 by 80 m rectangle): jars and boats beside the canal; Statue Avenue (90 by 80 m rectangle): wide road between small statues and columns; Pyramid Court (90 by 70 m rectangle): open sand court with the pyramid. Statue Avenue lies behind River Dock, joined by a wide open connection; Pyramid Court lies behind Statue Avenue, joined by a wide open connection. The player start is a clear open area in River Dock near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. scarab, 0.4 m: small golden beetle charm.
2. clay jar, 0.9 m: round terracotta jar with a turquoise band.
3. date palm, 1.6 m: short palm with fat fronds.
4. camel, 2.7 m: chubby one-hump camel with a bright blanket.
5. reed boat, 4.2 m: curved reed boat with a small sail.
6. stone column, 5.8 m: cluster of thick columns with lotus tops, no writing.
7. sand temple, 8.8 m: small flat-roof temple with a wide doorway.
8. step pyramid, 12.5 m: compact stepped pyramid with gold cap, about 20 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Pyramid Court.

COLOUR: sand gold, lapis turquoise, pale stone and bright gold. LIGHT: soft bright daylight and soft shadows. MOOD: sunny, majestic and playful.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Nile Temple". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. scarab (0.4 m): small golden beetle charm.
2. clay jar (0.9 m): round terracotta jar with a turquoise band.
3. date palm (1.6 m): short palm with fat fronds.
4. camel (2.7 m): chubby one-hump camel with a bright blanket.
5. reed boat (4.2 m): curved reed boat with a small sail.
6. stone column (5.8 m): cluster of thick columns with lotus tops, no writing.
7. sand temple (8.8 m): small flat-roof temple with a wide doorway.
8. step pyramid (12.5 m): compact stepped pyramid with gold cap, about 20 m tall.

Consistent materials and palette: sand gold, lapis turquoise, pale stone and bright gold. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 19` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 20 · Đền Rừng Rậm (Jungle Temple)

### A. Nhận diện

- **ID:** `theme_20_jungle_temple`, scene `L_Map20`
- **Ý tưởng:** Một phế tích đá nằm giữa rừng nhiệt đới, thác nước và chim sặc sỡ.
- **Điểm nhấn:** Đền bậc thang đá
- **Bảng màu:** Xanh lá đậm, xám rêu, vàng, đỏ vẹt
- **Đặc trưng:** Dây leo, thác nhỏ, tượng đá tròn

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `jungle_fruit_20` | Quả rừng | 0.4 | Đồ vật | Không | 208 | Cửa rừng | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small round orange and yellow fruit |
| 2 | `toucan_20` | Chim mỏ lớn | 0.9 | Động vật | Có | 144 | Lối dây leo | Mồi nhỏ giúp lên cỡ sớm | tiny plump black bird with a giant rainbow beak |
| 3 | `monkey_20` | Khỉ con | 1.5 | Động vật | Có | 86 | Lối dây leo | Cột mốc nhỏ đầu tiên | small friendly brown monkey with a long curly tail |
| 4 | `stone_idol_20` | Tượng đá tròn | 2.6 | Đá | Không | 48 | Lối dây leo | Cần lên vài cỡ, dẫn hố đi xa hơn | round friendly stone head with simple carved face |
| 5 | `broadleaf_tree_20` | Cây lá to | 4 | Cây | Không | 29 | Sân thờ | Vật trung bình cho nhiều XP | short thick trunk with giant glossy leaves |
| 6 | `thatched_hut_20` | Nhà lá | 6 | Nhà | Không | 13 | Sân thờ | Mục tiêu lớn giữa ván | round hut on low stilts with a thatch roof |
| 7 | `stone_shrine_20` | Điện đá nhỏ | 8.8 | Nhà | Không | 6 | Sân thờ | Công trình lớn, thưởng XP cao | mossy stone shrine with a stair |
| 8 | `jungle_pyramid_20` | Đền bậc thang | 12.5 | Công trình | Không | 1 | Đền chính | Điểm nhấn cuối ván của map | stepped temple with a stair and a shrine top, about 22 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Cửa rừng | Chữ nhật | 70 | 70 | Lối dây leo (70 m) | 35% | 185 | fruit, flowers and huts |
| Lối dây leo | Chữ nhật | 70 | 80 | Cửa rừng (70 m), Sân thờ (80 m) | 37% | 197 | wide path through broad-leaf trees |
| Sân thờ | Chữ nhật | 80 | 80 | Lối dây leo (80 m), Đền chính (80 m) | 22% | 120 | flagstone square with stone idols |
| Đền chính | Chữ nhật | 60 | 90 | Sân thờ (80 m) | 6% | 33 | open clearing around the temple |

Hố người chơi xuất phát ở giữa **Cửa rừng**. Bot xuất phát rải ở Lối dây leo, Sân thờ, Đền chính. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 535; **diện tích:** 22,300 m²; **mật độ:** 2.4 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 13, chưa nuốt được item level 8; cần GrowthCost 1.45 để nuốt được
- **Mục tiêu:** 30 `jungle_fruit_20` (có 208), 20 `monkey_20` (có 86), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Jungle Temple", an original continuous miniature world. Lush green jungle floor with pale flagstone paths and small clear streams. Architecture: mossy carved stone blocks and thatched huts. Details: giant leaves, vines on structures and bright flowers. Main landmark: a mossy stepped stone temple with a waterfall running beside it.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Jungle Gate (70 by 70 m rectangle): fruit, flowers and huts; Vine Trail (70 by 80 m rectangle): wide path through broad-leaf trees; Idol Plaza (80 by 80 m rectangle): flagstone square with stone idols; Grand Temple (60 by 90 m rectangle): open clearing around the temple. Vine Trail lies behind Jungle Gate, joined by a wide open connection; Idol Plaza lies to the right of Vine Trail, joined by a wide open connection; Grand Temple lies to the right of Idol Plaza, joined by a wide open connection. The player start is a clear open area in Jungle Gate near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. jungle fruit, 0.4 m: small round orange and yellow fruit.
2. toucan, 0.9 m: tiny plump black bird with a giant rainbow beak.
3. monkey, 1.5 m: small friendly brown monkey with a long curly tail.
4. stone idol, 2.6 m: round friendly stone head with simple carved face.
5. broadleaf tree, 4 m: short thick trunk with giant glossy leaves.
6. thatched hut, 6 m: round hut on low stilts with a thatch roof.
7. stone shrine, 8.8 m: mossy stone shrine with a stair.
8. jungle pyramid, 12.5 m: stepped temple with a stair and a shrine top, about 22 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Grand Temple.

COLOUR: deep green, mossy grey, gold and parrot red. LIGHT: soft bright daylight and soft shadows. MOOD: lively, adventurous and tropical.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Jungle Temple". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. jungle fruit (0.4 m): small round orange and yellow fruit.
2. toucan (0.9 m): tiny plump black bird with a giant rainbow beak.
3. monkey (1.5 m): small friendly brown monkey with a long curly tail.
4. stone idol (2.6 m): round friendly stone head with simple carved face.
5. broadleaf tree (4 m): short thick trunk with giant glossy leaves.
6. thatched hut (6 m): round hut on low stilts with a thatch roof.
7. stone shrine (8.8 m): mossy stone shrine with a stair.
8. jungle pyramid (12.5 m): stepped temple with a stair and a shrine top, about 22 m tall.

Consistent materials and palette: deep green, mossy grey, gold and parrot red. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 20` trong sheet Maps, 4 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 21 · Làng Viking Vịnh Hẹp (Viking Fjord)

### A. Nhận diện

- **ID:** `theme_21_viking_fjord`, scene `L_Map21`
- **Ý tưởng:** Một làng Viking bên vịnh nước xanh, có thuyền rồng và nhà dài mái cỏ.
- **Điểm nhấn:** Thuyền rồng lớn trên bệ gỗ
- **Bảng màu:** Xanh băng, nâu gỗ, đỏ sọc, xanh cỏ
- **Đặc trưng:** Mái nhà phủ cỏ, cầu cảng gỗ, cánh buồm sọc

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `fish_catch_21` | Cá tươi | 0.4 | Đồ vật | Không | 227 | Cầu cảng | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small silver fish on a tiny plank |
| 2 | `round_shield_21` | Khiên tròn | 1 | Đồ vật | Không | 158 | Cầu cảng | Mồi nhỏ giúp lên cỡ sớm | bright striped wooden shield on a peg |
| 3 | `mead_barrel_21` | Thùng gỗ | 1.6 | Đồ vật | Không | 94 | Làng nhà dài | Cột mốc nhỏ đầu tiên | squat barrel with iron hoops |
| 4 | `sheep_21` | Cừu | 2.5 | Động vật | Có | 53 | Làng nhà dài | Cần lên vài cỡ, dẫn hố đi xa hơn | round fluffy white sheep with a little bell |
| 5 | `fishing_boat_21` | Thuyền đánh cá | 4.2 | Xe | Có | 32 | Làng nhà dài | Vật trung bình cho nhiều XP | small curved wooden boat with a sail |
| 6 | `grass_hut_21` | Nhà mái cỏ | 6.2 | Nhà | Không | 15 | Làng nhà dài | Mục tiêu lớn giữa ván | small timber home with a thick grass roof |
| 7 | `long_house_21` | Nhà dài | 9 | Nhà | Không | 5 | Bến thuyền rồng | Công trình lớn, thưởng XP cao | long timber hall with a curved grass roof |
| 8 | `dragon_longship_21` | Thuyền rồng | 12.5 | Xe | Không | 1 | Bến thuyền rồng | Điểm nhấn cuối ván của map | carved longship with big striped sail on a dock |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Cầu cảng | Chữ nhật | 90 | 90 | Làng nhà dài (90 m) | 52% | 307 | fish, barrels and small boats |
| Làng nhà dài | Chữ nhật | 90 | 90 | Cầu cảng (90 m), Bến thuyền rồng (90 m) | 39% | 229 | grass-roof houses and market |
| Bến thuyền rồng | Chữ nhật | 90 | 80 | Làng nhà dài (90 m) | 8% | 49 | open timber platform with the longship |

Hố người chơi xuất phát ở giữa **Cầu cảng**. Bot xuất phát rải ở Làng nhà dài, Bến thuyền rồng. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 585; **diện tích:** 23,400 m²; **mật độ:** 2.5 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 14, chưa nuốt được item level 8; cần GrowthCost 1.7 để nuốt được
- **Mục tiêu:** 30 `fish_catch_21` (có 227), 20 `mead_barrel_21` (có 94), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Viking Fjord", an original continuous miniature world. Fresh green hillside grass with pale stone tracks and a calm blue fjord inlet with timber docks. Architecture: long timber houses with grass roofs and carved round ends. Details: round shields on posts and small pines. Main landmark: a huge dragon-prow longship on a timber dock.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Harbour (90 by 90 m rectangle): fish, barrels and small boats; Longhouse Green (90 by 90 m rectangle): grass-roof houses and market; Dragon Dock (90 by 80 m rectangle): open timber platform with the longship. Longhouse Green lies to the right of Harbour, joined by a wide open connection; Dragon Dock lies behind Longhouse Green, joined by a wide open connection. The player start is a clear open area in Harbour near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. fish catch, 0.4 m: small silver fish on a tiny plank.
2. round shield, 1 m: bright striped wooden shield on a peg.
3. mead barrel, 1.6 m: squat barrel with iron hoops.
4. sheep, 2.5 m: round fluffy white sheep with a little bell.
5. fishing boat, 4.2 m: small curved wooden boat with a sail.
6. grass hut, 6.2 m: small timber home with a thick grass roof.
7. long house, 9 m: long timber hall with a curved grass roof.
8. dragon longship, 12.5 m: carved longship with big striped sail on a dock.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Dragon Dock.

COLOUR: glacier blue, dark wood, striped red and grass green. LIGHT: soft bright daylight and soft shadows. MOOD: brave, fresh and cheerful.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Viking Fjord". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. fish catch (0.4 m): small silver fish on a tiny plank.
2. round shield (1 m): bright striped wooden shield on a peg.
3. mead barrel (1.6 m): squat barrel with iron hoops.
4. sheep (2.5 m): round fluffy white sheep with a little bell.
5. fishing boat (4.2 m): small curved wooden boat with a sail.
6. grass hut (6.2 m): small timber home with a thick grass roof.
7. long house (9 m): long timber hall with a curved grass roof.
8. dragon longship (12.5 m): carved longship with big striped sail on a dock.

Consistent materials and palette: glacier blue, dark wood, striped red and grass green. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 21` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 22 · Thị trấn Đồng Hồ (Clockwork Town)

### A. Nhận diện

- **ID:** `theme_22_clockwork_town`, scene `L_Map22`
- **Ý tưởng:** Một thị trấn cơ khí bằng đồng, mọi thứ đều chạy bằng bánh răng và hơi nước.
- **Điểm nhấn:** Tháp đồng hồ bánh răng
- **Bảng màu:** Đồng thau, xanh lục cổ, kem, đỏ gạch
- **Đặc trưng:** Bánh răng lớn, đường ống đồng, khí cầu buộc thấp

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `brass_gear_22` | Bánh răng nhỏ | 0.4 | Đồ vật | Không | 239 | Phố bánh răng | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small shiny brass cog |
| 2 | `oil_can_22` | Bình dầu | 0.9 | Đồ vật | Không | 166 | Phố bánh răng | Mồi nhỏ giúp lên cỡ sớm | tiny copper oil can with a long spout |
| 3 | `wind_up_bot_22` | Robot lên dây cót | 1.6 | Người | Có | 98 | Phố bánh răng | Cột mốc nhỏ đầu tiên | round brass toy robot with a big wind-up key |
| 4 | `steam_vent_22` | Ống hơi | 2.6 | Đồ vật | Không | 55 | Phố bánh răng | Cần lên vài cỡ, dẫn hố đi xa hơn | copper pipe stack with a puff of steam |
| 5 | `steam_car_22` | Xe hơi nước | 4.2 | Xe | Có | 34 | Phố bánh răng | Vật trung bình cho nhiều XP | brass open car with a little boiler |
| 6 | `gear_workshop_22` | Xưởng bánh răng | 6.2 | Nhà | Không | 15 | Xưởng đồng | Mục tiêu lớn giữa ván | small brick workshop with a gear on the wall |
| 7 | `airship_dock_22` | Trạm khí cầu | 9 | Công trình | Không | 6 | Quảng trường đồng hồ | Công trình lớn, thưởng XP cao | copper mast with a small tethered round airship |
| 8 | `clock_tower_22` | Tháp đồng hồ | 12.5 | Công trình | Không | 1 | Quảng trường đồng hồ | Điểm nhấn cuối ván của map | tall brass clock tower, about 34 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Phố bánh răng | Chữ nhật | 190 | 70 | Xưởng đồng (70 m) | 72% | 442 | long street of gears and little machines |
| Xưởng đồng | Chữ nhật | 70 | 70 | Phố bánh răng (70 m), Quảng trường đồng hồ (70 m) | 22% | 133 | workshop yard and steam carts |
| Quảng trường đồng hồ | Chữ nhật | 90 | 60 | Xưởng đồng (70 m) | 6% | 39 | open square around the clock tower |

Hố người chơi xuất phát ở giữa **Phố bánh răng**. Bot xuất phát rải ở Xưởng đồng, Quảng trường đồng hồ. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 614; **diện tích:** 23,600 m²; **mật độ:** 2.6 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 16, chưa nuốt được item level 8; cần GrowthCost 1.7 để nuốt được
- **Mục tiêu:** 30 `brass_gear_22` (có 239), 20 `wind_up_bot_22` (có 98), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Clockwork Town", an original continuous miniature world. Warm brick-red and cream cobblestones with brass rail inlays and clean wide streets. Architecture: rounded brick buildings with copper pipes and exposed gears. Details: puffing brass vents and small round steam clouds. Main landmark: a brass clock tower covered in turning gears, with a clock face without numerals.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Gear Street (190 by 70 m rectangle): long street of gears and little machines; Brass Yard (70 by 70 m rectangle): workshop yard and steam carts; Clock Square (90 by 60 m rectangle): open square around the clock tower. Brass Yard lies behind Gear Street, joined by a wide open connection; Clock Square lies behind Brass Yard, joined by a wide open connection. The player start is a clear open area in Gear Street near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. brass gear, 0.4 m: small shiny brass cog.
2. oil can, 0.9 m: tiny copper oil can with a long spout.
3. wind up bot, 1.6 m: round brass toy robot with a big wind-up key.
4. steam vent, 2.6 m: copper pipe stack with a puff of steam.
5. steam car, 4.2 m: brass open car with a little boiler.
6. gear workshop, 6.2 m: small brick workshop with a gear on the wall.
7. airship dock, 9 m: copper mast with a small tethered round airship.
8. clock tower, 12.5 m: tall brass clock tower, about 34 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Clock Square.

COLOUR: brass, verdigris green, cream and brick red. LIGHT: soft bright daylight and soft shadows. MOOD: inventive, warm and whimsical.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Clockwork Town". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. brass gear (0.4 m): small shiny brass cog.
2. oil can (0.9 m): tiny copper oil can with a long spout.
3. wind up bot (1.6 m): round brass toy robot with a big wind-up key.
4. steam vent (2.6 m): copper pipe stack with a puff of steam.
5. steam car (4.2 m): brass open car with a little boiler.
6. gear workshop (6.2 m): small brick workshop with a gear on the wall.
7. airship dock (9 m): copper mast with a small tethered round airship.
8. clock tower (12.5 m): tall brass clock tower, about 34 m tall.

Consistent materials and palette: brass, verdigris green, cream and brick red. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 22` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 23 · Phim Trường (Movie Studio)

### A. Nhận diện

- **ID:** `theme_23_movie_studio`, scene `L_Map23`
- **Ý tưởng:** Một phim trường nhộn nhịp với nhiều bối cảnh giả xếp cạnh nhau.
- **Điểm nhấn:** Tượng ngôi sao vàng khổng lồ
- **Bảng màu:** Đỏ thảm, vàng kim, trắng, xanh đêm
- **Đặc trưng:** Thảm đỏ, nhà xưởng mái vòm, xe quay phim

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `film_reel_23` | Cuộn phim | 0.4 | Đồ vật | Không | 227 | Thảm đỏ | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small round silver film reel |
| 2 | `clapperboard_23` | Bảng clap | 0.9 | Đồ vật | Không | 157 | Thảm đỏ | Mồi nhỏ giúp lên cỡ sớm | black and white striped clapperboard with no writing |
| 3 | `director_chair_23` | Ghế đạo diễn | 1.6 | Đồ vật | Không | 93 | Bãi phim trường | Cột mốc nhỏ đầu tiên | folding canvas chair in bright red |
| 4 | `stage_light_23` | Đèn sân khấu | 2.6 | Đồ vật | Không | 52 | Bãi phim trường | Cần lên vài cỡ, dẫn hố đi xa hơn | chunky spotlight on a tripod |
| 5 | `camera_crane_23` | Xe máy quay | 4.2 | Xe | Có | 32 | Khu xưởng quay | Vật trung bình cho nhiều XP | small dolly car with a camera on a boom |
| 6 | `star_trailer_23` | Xe nhà di động | 6.2 | Xe | Không | 15 | Khu xưởng quay | Mục tiêu lớn giữa ván | rounded silver trailer with a gold star on the door |
| 7 | `sound_stage_23` | Xưởng quay | 9 | Nhà | Không | 6 | Khu xưởng quay | Công trình lớn, thưởng XP cao | arched white hangar with a large sliding door |
| 8 | `star_monument_23` | Tượng ngôi sao | 12.5 | Công trình | Không | 1 | Quảng trường sao | Điểm nhấn cuối ván của map | huge five-point gold star on a plinth, about 24 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Thảm đỏ | Chữ nhật | 80 | 70 | Bãi phim trường (70 m) | 38% | 224 | chairs, reels and small props |
| Bãi phim trường | Chữ nhật | 70 | 80 | Thảm đỏ (70 m), Khu xưởng quay (70 m) | 36% | 210 | equipment and trailers |
| Khu xưởng quay | Chữ nhật | 80 | 70 | Bãi phim trường (70 m), Quảng trường sao (70 m) | 20% | 115 | soundstage hangars |
| Quảng trường sao | Chữ nhật | 60 | 80 | Khu xưởng quay (70 m) | 6% | 34 | wide plaza with the star monument |

Hố người chơi xuất phát ở giữa **Thảm đỏ**. Bot xuất phát rải ở Bãi phim trường, Khu xưởng quay, Quảng trường sao. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 583; **diện tích:** 21,600 m²; **mật độ:** 2.7 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 14, chưa nuốt được item level 8; cần GrowthCost 1.65 để nuốt được
- **Mục tiêu:** 30 `film_reel_23` (có 227), 20 `director_chair_23` (có 93), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Movie Studio", an original continuous miniature world. Clean pale asphalt lots with red-carpet walkways and painted set marks. Architecture: rounded soundstage hangars and painted plywood sets. Details: spotlights and folding chairs. Main landmark: a giant golden star monument on a round red plinth.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Red Carpet (80 by 70 m rectangle): chairs, reels and small props; Backlot (70 by 80 m rectangle): equipment and trailers; Stage Row (80 by 70 m rectangle): soundstage hangars; Star Plaza (60 by 80 m rectangle): wide plaza with the star monument. Backlot lies to the right of Red Carpet, joined by a wide open connection; Stage Row lies behind Backlot, joined by a wide open connection; Star Plaza lies to the right of Stage Row, joined by a wide open connection. The player start is a clear open area in Red Carpet near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. film reel, 0.4 m: small round silver film reel.
2. clapperboard, 0.9 m: black and white striped clapperboard with no writing.
3. director chair, 1.6 m: folding canvas chair in bright red.
4. stage light, 2.6 m: chunky spotlight on a tripod.
5. camera crane, 4.2 m: small dolly car with a camera on a boom.
6. star trailer, 6.2 m: rounded silver trailer with a gold star on the door.
7. sound stage, 9 m: arched white hangar with a large sliding door.
8. star monument, 12.5 m: huge five-point gold star on a plinth, about 24 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Star Plaza.

COLOUR: carpet red, gold, white and midnight blue accents. LIGHT: soft bright daylight and soft shadows. MOOD: glamorous, busy and fun.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Movie Studio". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. film reel (0.4 m): small round silver film reel.
2. clapperboard (0.9 m): black and white striped clapperboard with no writing.
3. director chair (1.6 m): folding canvas chair in bright red.
4. stage light (2.6 m): chunky spotlight on a tripod.
5. camera crane (4.2 m): small dolly car with a camera on a boom.
6. star trailer (6.2 m): rounded silver trailer with a gold star on the door.
7. sound stage (9 m): arched white hangar with a large sliding door.
8. star monument (12.5 m): huge five-point gold star on a plinth, about 24 m tall.

Consistent materials and palette: carpet red, gold, white and midnight blue accents. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 23` trong sheet Maps, 4 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 24 · Khuôn Viên Trường Học (School Campus)

### A. Nhận diện

- **ID:** `theme_24_school_campus`, scene `L_Map24`
- **Ý tưởng:** Một ngôi trường đồ chơi với sân chơi, xe buýt vàng và tháp chuông.
- **Điểm nhấn:** Tháp chuông trường
- **Bảng màu:** Đỏ gạch, vàng xe buýt, xanh sân cỏ, trắng
- **Đặc trưng:** Sân thể thao, tủ đồ, hàng cây cắt gọn

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `pencil_24` | Bút chì | 0.4 | Đồ vật | Không | 205 | Sân trước | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | stubby yellow pencil lying flat |
| 2 | `backpack_24` | Ba lô | 0.9 | Đồ vật | Không | 143 | Sân trước | Mồi nhỏ giúp lên cỡ sớm | plump blue school backpack |
| 3 | `student_24` | Học sinh | 1.5 | Người | Có | 85 | Sân trước | Cột mốc nhỏ đầu tiên | small round cartoon child in a bright sweater |
| 4 | `playground_slide_24` | Cầu trượt | 2.7 | Đồ vật | Không | 48 | Sân trước | Cần lên vài cỡ, dẫn hố đi xa hơn | small bright red slide with a stair |
| 5 | `school_bus_24` | Xe buýt trường | 4.5 | Xe | Có | 29 | Sân chơi | Vật trung bình cho nhiều XP | short rounded yellow bus with no writing |
| 6 | `classroom_block_24` | Dãy lớp học | 6.5 | Nhà | Không | 13 | Khu nhà chính | Mục tiêu lớn giữa ván | small brick classroom block |
| 7 | `gym_hall_24` | Nhà thể chất | 9 | Nhà | Không | 5 | Khu nhà chính | Công trình lớn, thưởng XP cao | wide arched-roof sports hall |
| 8 | `bell_tower_24` | Tháp chuông | 12 | Công trình | Không | 1 | Khu nhà chính | Điểm nhấn cuối ván của map | square brick tower with a bell, about 26 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Sân trước | Chữ nhật | 70 | 110 | Sân chơi (60 m) | 63% | 331 | school supplies and benches |
| Sân chơi | Chữ nhật | 70 | 60 | Sân trước (60 m), Khu nhà chính (60 m) | 26% | 137 | swings, slides and sports |
| Khu nhà chính | Chữ nhật | 70 | 110 | Sân chơi (60 m) | 12% | 61 | school buildings and bell tower |

Hố người chơi xuất phát ở giữa **Sân trước**. Bot xuất phát rải ở Sân chơi, Khu nhà chính. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 529; **diện tích:** 19,600 m²; **mật độ:** 2.7 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 14, chưa nuốt được item level 8; cần GrowthCost 1.65 để nuốt được
- **Mục tiêu:** 30 `pencil_24` (có 205), 20 `student_24` (có 85), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "School Campus", an original continuous miniature world. Bright green lawns, a clay running track and pale paved courtyards. Architecture: red-brick buildings with white trims and tidy pitched roofs. Details: round hedges and bicycle racks. Main landmark: a red-brick bell tower with a green roof.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Front Yard (70 by 110 m rectangle): school supplies and benches; Playground (70 by 60 m rectangle): swings, slides and sports; Main Hall Yard (70 by 110 m rectangle): school buildings and bell tower. Playground lies to the right of Front Yard, joined by a wide open connection; Main Hall Yard lies to the right of Playground, joined by a wide open connection. The player start is a clear open area in Front Yard near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. pencil, 0.4 m: stubby yellow pencil lying flat.
2. backpack, 0.9 m: plump blue school backpack.
3. student, 1.5 m: small round cartoon child in a bright sweater.
4. playground slide, 2.7 m: small bright red slide with a stair.
5. school bus, 4.5 m: short rounded yellow bus with no writing.
6. classroom block, 6.5 m: small brick classroom block.
7. gym hall, 9 m: wide arched-roof sports hall.
8. bell tower, 12 m: square brick tower with a bell, about 26 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Main Hall Yard.

COLOUR: brick red, school-bus yellow, field green and white. LIGHT: soft bright daylight and soft shadows. MOOD: youthful, sunny and tidy.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "School Campus". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. pencil (0.4 m): stubby yellow pencil lying flat.
2. backpack (0.9 m): plump blue school backpack.
3. student (1.5 m): small round cartoon child in a bright sweater.
4. playground slide (2.7 m): small bright red slide with a stair.
5. school bus (4.5 m): short rounded yellow bus with no writing.
6. classroom block (6.5 m): small brick classroom block.
7. gym hall (9 m): wide arched-roof sports hall.
8. bell tower (12 m): square brick tower with a bell, about 26 m tall.

Consistent materials and palette: brick red, school-bus yellow, field green and white. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 24` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 25 · Vương Quốc Mây (Cloud Kingdom)

### A. Nhận diện

- **ID:** `theme_25_cloud_kingdom`, scene `L_Map25`
- **Ý tưởng:** Một vương quốc trên trời, mặt đất là mây mềm nối bằng cầu vồng.
- **Điểm nhấn:** Đền thiên thần trên vòm cầu vồng
- **Bảng màu:** Trắng mây, xanh trời, vàng, cầu vồng pastel
- **Đặc trưng:** Mặt đất mây liền khối, đường cầu vồng, cột trắng

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `star_shard_25` | Mảnh sao | 0.4 | Đồ vật | Không | 181 | Bãi mây | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small rounded golden star |
| 2 | `white_feather_25` | Lông vũ | 0.9 | Đồ vật | Không | 127 | Bãi mây | Mồi nhỏ giúp lên cỡ sớm | soft curled white feather on a tiny cloud |
| 3 | `cloud_sheep_25` | Cừu mây | 1.6 | Động vật | Có | 75 | Vườn gió | Cột mốc nhỏ đầu tiên | round cloud-wool sheep with tiny gold legs |
| 4 | `kite_25` | Con diều | 2.6 | Đồ vật | Không | 42 | Vườn gió | Cần lên vài cỡ, dẫn hố đi xa hơn | bright rainbow kite on a short post |
| 5 | `balloon_gondola_25` | Khinh khí cầu nhỏ | 4.2 | Xe | Có | 26 | Quảng trường cầu vồng | Vật trung bình cho nhiều XP | small balloon with a basket, moored low |
| 6 | `wind_mill_25` | Cối xay gió trắng | 6 | Công trình | Không | 12 | Quảng trường cầu vồng | Mục tiêu lớn giữa ván | round white mill with gold sails |
| 7 | `dome_house_25` | Nhà vòm mây | 9 | Nhà | Không | 6 | Sân đền | Công trình lớn, thưởng XP cao | white hall with a gold dome |
| 8 | `sky_temple_25` | Đền trời | 12.5 | Công trình | Không | 1 | Sân đền | Điểm nhấn cuối ván của map | tall round columned temple with rainbow arch, about 26 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Bãi mây | Chữ nhật | 70 | 70 | Quảng trường cầu vồng (70 m) | 38% | 178 | stars, feathers and small clouds |
| Vườn gió | Chữ nhật | 70 | 70 | Quảng trường cầu vồng (70 m) | 36% | 169 | kites and windmills |
| Quảng trường cầu vồng | Chữ nhật | 70 | 70 | Bãi mây (70 m), Vườn gió (70 m), Sân đền (70 m) | 19% | 91 | wide rainbow plaza at the centre |
| Sân đền | Chữ nhật | 70 | 70 | Quảng trường cầu vồng (70 m) | 7% | 32 | open court with the sky temple |

Hố người chơi xuất phát ở giữa **Bãi mây**. Bot xuất phát rải ở Vườn gió, Quảng trường cầu vồng, Sân đền. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 470; **diện tích:** 19,600 m²; **mật độ:** 2.4 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 13, chưa nuốt được item level 8; cần GrowthCost 1.35 để nuốt được
- **Mục tiêu:** 30 `star_shard_25` (có 181), 20 `cloud_sheep_25` (có 75), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Cloud Kingdom", an original continuous miniature world. One continuous puffy white cloud surface with wide pastel rainbow roads. Architecture: white rounded temples with gold domes. Details: small sun-coloured balloons and fluffy cloud puffs. Main landmark: a white and gold sky temple under a broad rainbow arch.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Cloud Meadow (70 by 70 m rectangle): stars, feathers and small clouds; Wind Garden (70 by 70 m rectangle): kites and windmills; Rainbow Plaza (70 by 70 m rectangle): wide rainbow plaza at the centre; Sky Court (70 by 70 m rectangle): open court with the sky temple. Rainbow Plaza lies behind Cloud Meadow, joined by a wide open connection; Rainbow Plaza lies to the right of Wind Garden, joined by a wide open connection; Sky Court lies to the right of Rainbow Plaza, joined by a wide open connection. The player start is a clear open area in Cloud Meadow near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. star shard, 0.4 m: small rounded golden star.
2. white feather, 0.9 m: soft curled white feather on a tiny cloud.
3. cloud sheep, 1.6 m: round cloud-wool sheep with tiny gold legs.
4. kite, 2.6 m: bright rainbow kite on a short post.
5. balloon gondola, 4.2 m: small balloon with a basket, moored low.
6. wind mill, 6 m: round white mill with gold sails.
7. dome house, 9 m: white hall with a gold dome.
8. sky temple, 12.5 m: tall round columned temple with rainbow arch, about 26 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Sky Court.

COLOUR: cloud white, sky blue, gold and pastel rainbow. LIGHT: soft bright daylight and soft shadows. MOOD: light, dreamy and joyful.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Cloud Kingdom". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. star shard (0.4 m): small rounded golden star.
2. white feather (0.9 m): soft curled white feather on a tiny cloud.
3. cloud sheep (1.6 m): round cloud-wool sheep with tiny gold legs.
4. kite (2.6 m): bright rainbow kite on a short post.
5. balloon gondola (4.2 m): small balloon with a basket, moored low.
6. wind mill (6 m): round white mill with gold sails.
7. dome house (9 m): white hall with a gold dome.
8. sky temple (12.5 m): tall round columned temple with rainbow arch, about 26 m tall.

Consistent materials and palette: cloud white, sky blue, gold and pastel rainbow. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 25` trong sheet Maps, 4 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 26 · Thị trấn Bí Ngô (Pumpkin Town)

### A. Nhận diện

- **ID:** `theme_26_pumpkin_town`, scene `L_Map26`
- **Ý tưởng:** Một thị trấn mùa thu đáng yêu, nhà cửa làm từ bí ngô và lá vàng rơi đầy phố.
- **Điểm nhấn:** Nhà bí ngô khổng lồ
- **Bảng màu:** Cam bí ngô, tím nhạt, vàng lá, xanh rêu
- **Đặc trưng:** Lá vàng, đèn bí, hàng rào gỗ cong, không đáng sợ

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `wrapped_candy_26` | Kẹo bọc giấy | 0.4 | Đồ vật | Không | 225 | Phố lá vàng | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small colourful wrapped candy |
| 2 | `mini_pumpkin_26` | Bí ngô nhỏ | 0.9 | Đồ vật | Không | 157 | Chợ mùa thu | Mồi nhỏ giúp lên cỡ sớm | tiny round orange pumpkin |
| 3 | `friendly_cat_26` | Mèo tím | 1.5 | Động vật | Có | 93 | Chợ mùa thu | Cột mốc nhỏ đầu tiên | chubby smiling purple cat |
| 4 | `hay_stack_26` | Đống rơm | 2.6 | Đồ vật | Không | 52 | Chợ mùa thu | Cần lên vài cỡ, dẫn hố đi xa hơn | round golden hay pile with a small pumpkin |
| 5 | `harvest_cart_26` | Xe thu hoạch | 4.2 | Xe | Có | 32 | Vườn bí | Vật trung bình cho nhiều XP | little wooden cart loaded with pumpkins |
| 6 | `crooked_cottage_26` | Nhà gỗ cong | 6.2 | Nhà | Không | 14 | Vườn bí | Mục tiêu lớn giữa ván | small crooked cottage with a violet roof |
| 7 | `witch_hat_hall_26` | Nhà mái nón | 9 | Nhà | Không | 6 | Vườn bí | Công trình lớn, thưởng XP cao | round hall with a tall pointed violet roof |
| 8 | `pumpkin_house_26` | Nhà bí ngô | 12.5 | Nhà | Không | 1 | Quảng trường bí ngô | Điểm nhấn cuối ván của map | huge smiling pumpkin house, about 18 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Phố lá vàng | Chữ nhật | 70 | 70 | Chợ mùa thu (70 m) | 34% | 199 | candies and little pumpkins |
| Chợ mùa thu | Chữ nhật | 70 | 80 | Phố lá vàng (70 m), Vườn bí (80 m) | 37% | 215 | stalls and carts |
| Vườn bí | Chữ nhật | 80 | 80 | Chợ mùa thu (80 m), Quảng trường bí ngô (80 m) | 22% | 130 | rows of big pumpkins |
| Quảng trường bí ngô | Chữ nhật | 60 | 90 | Vườn bí (80 m) | 6% | 36 | plaza with the giant pumpkin house |

Hố người chơi xuất phát ở giữa **Phố lá vàng**. Bot xuất phát rải ở Chợ mùa thu, Vườn bí, Quảng trường bí ngô. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 580; **diện tích:** 22,300 m²; **mật độ:** 2.6 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 14, chưa nuốt được item level 8; cần GrowthCost 1.6 để nuốt được
- **Mục tiêu:** 30 `wrapped_candy_26` (có 225), 20 `friendly_cat_26` (có 93), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Pumpkin Town", an original continuous miniature world. Warm golden-leaf ground with soft violet cobble lanes and low wavy wooden fences. Architecture: crooked but cute wooden houses and pumpkin houses. Details: small orange lanterns and leaf piles. Main landmark: a giant smiling pumpkin house with a curled stem chimney.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Leaf Lane (70 by 70 m rectangle): candies and little pumpkins; Harvest Market (70 by 80 m rectangle): stalls and carts; Pumpkin Patch (80 by 80 m rectangle): rows of big pumpkins; Great Pumpkin Square (60 by 90 m rectangle): plaza with the giant pumpkin house. Harvest Market lies behind Leaf Lane, joined by a wide open connection; Pumpkin Patch lies to the right of Harvest Market, joined by a wide open connection; Great Pumpkin Square lies to the right of Pumpkin Patch, joined by a wide open connection. The player start is a clear open area in Leaf Lane near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. wrapped candy, 0.4 m: small colourful wrapped candy.
2. mini pumpkin, 0.9 m: tiny round orange pumpkin.
3. friendly cat, 1.5 m: chubby smiling purple cat.
4. hay stack, 2.6 m: round golden hay pile with a small pumpkin.
5. harvest cart, 4.2 m: little wooden cart loaded with pumpkins.
6. crooked cottage, 6.2 m: small crooked cottage with a violet roof.
7. witch hat hall, 9 m: round hall with a tall pointed violet roof.
8. pumpkin house, 12.5 m: huge smiling pumpkin house, about 18 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Great Pumpkin Square.

COLOUR: pumpkin orange, soft purple, golden leaf and moss green. LIGHT: soft bright daylight and soft shadows. MOOD: cosy, cute and never scary, in soft afternoon daylight.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Pumpkin Town". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. wrapped candy (0.4 m): small colourful wrapped candy.
2. mini pumpkin (0.9 m): tiny round orange pumpkin.
3. friendly cat (1.5 m): chubby smiling purple cat.
4. hay stack (2.6 m): round golden hay pile with a small pumpkin.
5. harvest cart (4.2 m): little wooden cart loaded with pumpkins.
6. crooked cottage (6.2 m): small crooked cottage with a violet roof.
7. witch hat hall (9 m): round hall with a tall pointed violet roof.
8. pumpkin house (12.5 m): huge smiling pumpkin house, about 18 m tall.

Consistent materials and palette: pumpkin orange, soft purple, golden leaf and moss green. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 26` trong sheet Maps, 4 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 27 · Lễ Hội Âm Nhạc (Music Festival)

### A. Nhận diện

- **ID:** `theme_27_music_festival`, scene `L_Map27`
- **Ý tưởng:** Một lễ hội âm nhạc ngoài trời với sân khấu lớn, loa và lều màu sắc.
- **Điểm nhấn:** Sân khấu vòm ánh sáng
- **Bảng màu:** Tím, hồng, vàng chanh, xanh cỏ
- **Đặc trưng:** Cờ dây, loa khổng lồ, lều sọc

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `music_note_27` | Nốt nhạc | 0.4 | Đồ vật | Không | 237 | Khu lều | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small glossy purple music note on a base |
| 2 | `soda_cup_27` | Ly nước | 0.9 | Đồ vật | Không | 165 | Khu lều | Mồi nhỏ giúp lên cỡ sớm | bright cup with a straw |
| 3 | `fan_person_27` | Khán giả | 1.5 | Người | Có | 98 | Khu lều | Cột mốc nhỏ đầu tiên | small round cartoon fan in a bright T-shirt |
| 4 | `electric_guitar_27` | Đàn guitar | 2.6 | Đồ vật | Không | 55 | Khu lều | Cần lên vài cỡ, dẫn hố đi xa hơn | chunky pink guitar on a stand |
| 5 | `drum_kit_27` | Bộ trống | 4 | Đồ vật | Không | 34 | Sân khấu chính | Vật trung bình cho nhiều XP | rounded yellow drum set |
| 6 | `festival_tent_27` | Lều lễ hội | 6.2 | Nhà | Không | 15 | Sân khấu chính | Mục tiêu lớn giữa ván | striped peaked tent with an open front |
| 7 | `speaker_tower_27` | Tháp loa | 9 | Công trình | Không | 5 | Sân khấu chính | Công trình lớn, thưởng XP cao | tall truss with stacked round speakers |
| 8 | `main_stage_27` | Sân khấu lớn | 13 | Công trình | Không | 1 | Sân khấu chính | Điểm nhấn cuối ván của map | arched stage shell with rainbow panels, about 22 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Khu lều | Chữ nhật | 150 | 90 | Sân khấu chính (90 m) | 87% | 530 | tents, drinks and instruments |
| Sân khấu chính | Chữ nhật | 70 | 130 | Khu lều (90 m) | 13% | 80 | stage, speakers and open field |

Hố người chơi xuất phát ở giữa **Khu lều**. Bot xuất phát rải ở Sân khấu chính. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 610; **diện tích:** 22,600 m²; **mật độ:** 2.7 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 14, chưa nuốt được item level 8; cần GrowthCost 1.45 để nuốt được
- **Mục tiêu:** 30 `music_note_27` (có 237), 20 `fan_person_27` (có 98), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Music Festival", an original continuous miniature world. Bright green festival lawn with wide pale walkways and painted colourful floor panels. Architecture: striped tents, truss towers and rounded stage shells. Details: bunting strings with no writing and balloon clusters. Main landmark: a huge arched festival stage with rainbow light panels.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Camp Lawn (150 by 90 m rectangle): tents, drinks and instruments; Main Stage Field (70 by 130 m rectangle): stage, speakers and open field. Main Stage Field lies to the right of Camp Lawn, joined by a wide open connection. The player start is a clear open area in Camp Lawn near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. music note, 0.4 m: small glossy purple music note on a base.
2. soda cup, 0.9 m: bright cup with a straw.
3. fan person, 1.5 m: small round cartoon fan in a bright T-shirt.
4. electric guitar, 2.6 m: chunky pink guitar on a stand.
5. drum kit, 4 m: rounded yellow drum set.
6. festival tent, 6.2 m: striped peaked tent with an open front.
7. speaker tower, 9 m: tall truss with stacked round speakers.
8. main stage, 13 m: arched stage shell with rainbow panels, about 22 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Main Stage Field.

COLOUR: violet, hot pink, lemon yellow and grass green. LIGHT: soft bright daylight and soft shadows. MOOD: loud-looking, happy and energetic in daylight.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Music Festival". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. music note (0.4 m): small glossy purple music note on a base.
2. soda cup (0.9 m): bright cup with a straw.
3. fan person (1.5 m): small round cartoon fan in a bright T-shirt.
4. electric guitar (2.6 m): chunky pink guitar on a stand.
5. drum kit (4 m): rounded yellow drum set.
6. festival tent (6.2 m): striped peaked tent with an open front.
7. speaker tower (9 m): tall truss with stacked round speakers.
8. main stage (13 m): arched stage shell with rainbow panels, about 22 m tall.

Consistent materials and palette: violet, hot pink, lemon yellow and grass green. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 27` trong sheet Maps, 2 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 28 · Làng Sông Nước (Mekong River Village)

### A. Nhận diện

- **ID:** `theme_28_mekong_village`, scene `L_Map28`
- **Ý tưởng:** Một làng quê Việt Nam ven sông, có chợ nổi, nhà sàn và rặng dừa.
- **Điểm nhấn:** Đình làng mái cong
- **Bảng màu:** Xanh dừa, vàng lúa, đỏ ngói, nâu sông
- **Đặc trưng:** Kênh nhỏ có cầu rộng, ruộng lúa, nón lá

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `non_la_28` | Nón lá | 0.5 | Đồ vật | Không | 200 | Bến sông | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small pale conical straw hat |
| 2 | `fruit_basket_28` | Rổ trái cây | 1 | Đồ vật | Không | 140 | Bến sông | Mồi nhỏ giúp lên cỡ sớm | woven basket of bright tropical fruit |
| 3 | `water_buffalo_calf_28` | Nghé con | 1.7 | Động vật | Có | 83 | Chợ làng | Cột mốc nhỏ đầu tiên | chubby grey calf with small horns |
| 4 | `coconut_palm_28` | Cây dừa | 2.8 | Cây | Không | 47 | Chợ làng | Cần lên vài cỡ, dẫn hố đi xa hơn | curved palm with a fat green crown |
| 5 | `sampan_28` | Xuồng ba lá | 4.5 | Xe | Có | 28 | Chợ làng | Vật trung bình cho nhiều XP | slim wooden boat with an arched woven shelter |
| 6 | `stilt_house_28` | Nhà sàn | 6.5 | Nhà | Không | 13 | Chợ làng | Mục tiêu lớn giữa ván | small wooden house on stilts with thatch roof |
| 7 | `market_hall_28` | Nhà lồng chợ | 9 | Nhà | Không | 6 | Chợ làng | Công trình lớn, thưởng XP cao | open-sided hall with a red-tile roof |
| 8 | `communal_house_28` | Đình làng | 12.5 | Nhà | Không | 1 | Sân đình | Điểm nhấn cuối ván của map | wide red-tile communal house with curled roof corners |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Bến sông | Chữ nhật | 90 | 80 | Chợ làng (40 m) | 52% | 269 | conical hats, baskets and fruit |
| Chợ làng | Chữ nhật | 90 | 80 | Bến sông (40 m), Sân đình (40 m) | 40% | 205 | stalls and small boats |
| Sân đình | Chữ nhật | 90 | 70 | Chợ làng (40 m) | 8% | 44 | rice fields and the communal house |

Hố người chơi xuất phát ở giữa **Bến sông**. Bot xuất phát rải ở Chợ làng, Sân đình. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 518; **diện tích:** 20,700 m²; **mật độ:** 2.5 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 14, chưa nuốt được item level 8; cần GrowthCost 1.55 để nuốt được
- **Mục tiêu:** 30 `non_la_28` (có 200), 20 `water_buffalo_calf_28` (có 83), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Mekong River Village", an original continuous miniature world. Lush green grass with pale earthen paths, golden rice patches and a calm teal canal crossed by wide bridges. Architecture: stilt houses, thatched and red-tile roofs. Details: coconut palms, lotus ponds and bamboo clumps. Main landmark: a large red-tiled communal house with curved roof corners beside a big banyan tree.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. River Landing (90 by 80 m rectangle): conical hats, baskets and fruit; Village Market (90 by 80 m rectangle): stalls and small boats; Communal Yard (90 by 70 m rectangle): rice fields and the communal house. Village Market lies behind River Landing, joined by a wide open connection; Communal Yard lies behind Village Market, joined by a wide open connection. The player start is a clear open area in River Landing near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. non la, 0.5 m: small pale conical straw hat.
2. fruit basket, 1 m: woven basket of bright tropical fruit.
3. water buffalo calf, 1.7 m: chubby grey calf with small horns.
4. coconut palm, 2.8 m: curved palm with a fat green crown.
5. sampan, 4.5 m: slim wooden boat with an arched woven shelter.
6. stilt house, 6.5 m: small wooden house on stilts with thatch roof.
7. market hall, 9 m: open-sided hall with a red-tile roof.
8. communal house, 12.5 m: wide red-tile communal house with curled roof corners.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Communal Yard.

COLOUR: coconut green, rice gold, roof-tile red and warm river teal. LIGHT: soft bright daylight and soft shadows. MOOD: warm, friendly and rural.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Mekong River Village". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. non la (0.5 m): small pale conical straw hat.
2. fruit basket (1 m): woven basket of bright tropical fruit.
3. water buffalo calf (1.7 m): chubby grey calf with small horns.
4. coconut palm (2.8 m): curved palm with a fat green crown.
5. sampan (4.5 m): slim wooden boat with an arched woven shelter.
6. stilt house (6.5 m): small wooden house on stilts with thatch roof.
7. market hall (9 m): open-sided hall with a red-tile roof.
8. communal house (12.5 m): wide red-tile communal house with curled roof corners.

Consistent materials and palette: coconut green, rice gold, roof-tile red and warm river teal. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 28` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 29 · Thành Cổ Hy Lạp (Greek Acropolis)

### A. Nhận diện

- **ID:** `theme_29_greek_acropolis`, scene `L_Map29`
- **Ý tưởng:** Một thành cổ đá cẩm thạch trắng bên biển Địa Trung Hải.
- **Điểm nhấn:** Đền cột cẩm thạch lớn
- **Bảng màu:** Trắng cẩm thạch, xanh Aegean, vàng ô liu
- **Đặc trưng:** Cột đá, nhà tường trắng mái xanh, cây ô liu

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `olive_branch_29` | Cành ô liu | 0.4 | Đồ vật | Không | 226 | Chợ cổ | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small stylised green branch with little fruit |
| 2 | `amphora_29` | Bình gốm | 0.9 | Đồ vật | Không | 158 | Chợ cổ | Mồi nhỏ giúp lên cỡ sớm | two-handled terracotta vase with a simple pattern band |
| 3 | `marble_bust_29` | Tượng bán thân | 1.6 | Công trình | Không | 94 | Khu đá trắng | Cột mốc nhỏ đầu tiên | small friendly white marble bust on a plinth |
| 4 | `olive_tree_29` | Cây ô liu | 2.6 | Cây | Không | 53 | Khu đá trắng | Cần lên vài cỡ, dẫn hố đi xa hơn | short twisted tree with round silvery canopy |
| 5 | `horse_chariot_29` | Xe ngựa chiến | 4.2 | Xe | Có | 32 | Khu đá trắng | Vật trung bình cho nhiều XP | small gold chariot with a stocky white horse |
| 6 | `white_house_29` | Nhà trắng mái xanh | 6 | Nhà | Không | 15 | Khu đá trắng | Mục tiêu lớn giữa ván | whitewashed home with a round blue dome |
| 7 | `marble_colonnade_29` | Dãy cột | 9 | Công trình | Không | 6 | Khu đá trắng | Công trình lớn, thưởng XP cao | short roofed colonnade of white columns |
| 8 | `grand_temple_29` | Đền lớn | 12.5 | Công trình | Không | 1 | Sân đền | Điểm nhấn cuối ván của map | compact columned temple with blue pediment, about 18 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Chợ cổ | Chữ nhật | 90 | 90 | Khu đá trắng (90 m) | 52% | 307 | amphorae, olives and stalls |
| Khu đá trắng | Chữ nhật | 90 | 90 | Chợ cổ (90 m), Sân đền (90 m) | 39% | 229 | whitewashed houses with blue domes |
| Sân đền | Chữ nhật | 90 | 80 | Khu đá trắng (90 m) | 8% | 49 | wide marble plateau with the grand temple |

Hố người chơi xuất phát ở giữa **Chợ cổ**. Bot xuất phát rải ở Khu đá trắng, Sân đền. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 585; **diện tích:** 23,400 m²; **mật độ:** 2.5 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 14, chưa nuốt được item level 8; cần GrowthCost 1.65 để nuốt được
- **Mục tiêu:** 30 `olive_branch_29` (có 226), 20 `marble_bust_29` (có 94), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Greek Acropolis", an original continuous miniature world. Pale cream stone terraces with wide marble roads and small olive-green lawns. Architecture: white marble colonnades and whitewashed houses with round blue domes. Details: olive trees and terracotta planters. Main landmark: a grand white marble temple with blue-painted pediment and gold tips.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Agora (90 by 90 m rectangle): amphorae, olives and stalls; White Terraces (90 by 90 m rectangle): whitewashed houses with blue domes; Temple Plateau (90 by 80 m rectangle): wide marble plateau with the grand temple. White Terraces lies to the right of Agora, joined by a wide open connection; Temple Plateau lies behind White Terraces, joined by a wide open connection. The player start is a clear open area in Agora near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. olive branch, 0.4 m: small stylised green branch with little fruit.
2. amphora, 0.9 m: two-handled terracotta vase with a simple pattern band.
3. marble bust, 1.6 m: small friendly white marble bust on a plinth.
4. olive tree, 2.6 m: short twisted tree with round silvery canopy.
5. horse chariot, 4.2 m: small gold chariot with a stocky white horse.
6. white house, 6 m: whitewashed home with a round blue dome.
7. marble colonnade, 9 m: short roofed colonnade of white columns.
8. grand temple, 12.5 m: compact columned temple with blue pediment, about 18 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Temple Plateau.

COLOUR: marble white, aegean blue, olive green and gold. LIGHT: soft bright daylight and soft shadows. MOOD: bright, classical and elegant.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Greek Acropolis". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. olive branch (0.4 m): small stylised green branch with little fruit.
2. amphora (0.9 m): two-handled terracotta vase with a simple pattern band.
3. marble bust (1.6 m): small friendly white marble bust on a plinth.
4. olive tree (2.6 m): short twisted tree with round silvery canopy.
5. horse chariot (4.2 m): small gold chariot with a stocky white horse.
6. white house (6 m): whitewashed home with a round blue dome.
7. marble colonnade (9 m): short roofed colonnade of white columns.
8. grand temple (12.5 m): compact columned temple with blue pediment, about 18 m tall.

Consistent materials and palette: marble white, aegean blue, olive green and gold. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 29` trong sheet Maps, 3 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.

## Map 30 · Khu Vườn Sau Nhà (Backyard Bug Garden)

### A. Nhận diện

- **ID:** `theme_30_backyard_garden`, scene `L_Map30`
- **Ý tưởng:** Một khu vườn nhìn từ tầm con bọ, nơi đồ làm vườn trở thành công trình lớn.
- **Điểm nhấn:** Ngôi nhà trên cây
- **Bảng màu:** Xanh cỏ, đỏ bọ rùa, nâu gỗ, xanh bình tưới
- **Đặc trưng:** Bãi cỏ cắt ngắn, đá lát, luống hoa, đồ làm vườn phóng to

### B. 8 item

| Level | Model | Tên | Kích thước (m) | Kiểu | Di chuyển | Số lượng | Khu chính | Vai trò | Mô tả |
|---|---|---|---|---|---|---|---|---|---|
| 1 | `ladybug_30` | Bọ rùa | 0.4 | Động vật | Có | 243 | Bãi cỏ | Mồi đầu ván, nuốt được ngay, tăng điểm nhanh | small round red and black ladybug |
| 2 | `snail_30` | Ốc sên | 0.9 | Động vật | Có | 168 | Luống hoa | Mồi nhỏ giúp lên cỡ sớm | friendly snail with a spiral shell |
| 3 | `tulip_pot_30` | Chậu hoa | 1.6 | Cây | Không | 100 | Luống hoa | Cột mốc nhỏ đầu tiên | terracotta pot with bright tulips |
| 4 | `garden_gnome_30` | Tượng lùn vườn | 2.6 | Đồ vật | Không | 56 | Luống hoa | Cần lên vài cỡ, dẫn hố đi xa hơn | plump gnome statue in a red pointed hat |
| 5 | `watering_can_30` | Bình tưới | 4.2 | Đồ vật | Không | 34 | Góc làm vườn | Vật trung bình cho nhiều XP | round blue watering can with a long spout |
| 6 | `wheelbarrow_30` | Xe cút kít | 6.2 | Xe | Không | 16 | Góc làm vườn | Mục tiêu lớn giữa ván | big red wheelbarrow with soil and one fat wheel |
| 7 | `garden_shed_30` | Nhà kho vườn | 9 | Nhà | Không | 6 | Góc làm vườn | Công trình lớn, thưởng XP cao | small painted wooden shed |
| 8 | `tree_house_30` | Nhà trên cây | 12.5 | Nhà | Không | 1 | Gốc cây | Điểm nhấn cuối ván của map | wooden house around a thick trunk, about 20 m tall |

### C. Bố cục

| Khu | Hình | Rộng | Dài | Nối với (độ rộng) | Tỉ lệ item | Số item | Vật chính |
|---|---|---|---|---|---|---|---|
| Bãi cỏ | Chữ nhật | 70 | 70 | Luống hoa (70 m) | 35% | 216 | bugs and flower heads |
| Luống hoa | Chữ nhật | 70 | 80 | Bãi cỏ (70 m), Góc làm vườn (80 m) | 37% | 230 | pots and flowers |
| Góc làm vườn | Chữ nhật | 80 | 80 | Luống hoa (80 m), Gốc cây (80 m) | 22% | 140 | watering cans and wheelbarrow |
| Gốc cây | Chữ nhật | 60 | 90 | Góc làm vườn (80 m) | 6% | 38 | open clearing with the treehouse |

Hố người chơi xuất phát ở giữa **Bãi cỏ**. Bot xuất phát rải ở Luống hoa, Góc làm vườn, Gốc cây. Đường đi trong khu rộng tối thiểu 15 m.

### D. Kiểm tra

- **Tổng item:** 624; **diện tích:** 22,300 m²; **mật độ:** 2.8 item/100 m²
- **Tiến trình (ăn 60% mỗi loại, chưa tính ăn bot):** GrowthCost hiện tại (3) đạt cỡ 16, chưa nuốt được item level 8; cần GrowthCost 1.75 để nuốt được
- **Mục tiêu:** 30 `ladybug_30` (có 243), 20 `tulip_pot_30` (có 100), đều đạt được
- **Rủi ro:** thời gian thật cần chơi thử; số vị trí chưa kiểm tra va chạm; mô hình cao cần giữ chân đế đúng kích thước

### E. Prompt ảnh map

```text
$imagegen Create one concept image of a full playable level map for a casual mobile 3D game where a growing round hole swallows objects. Use the attached reference image only for rendering style and finish, not its subject or camera. GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

SUBJECT: "Backyard Bug Garden", an original continuous miniature world. Short bright lawn with pale round stepping-stone roads and rich flower beds. Architecture: oversized garden tools and wooden garden furniture treated as buildings. Details: tulips, daisies and terracotta pots. Main landmark: a big wooden treehouse with a ladder on a round trunk.

LAYOUT: one continuous map made of connected rectangular regions with straight edges. Lawn Patch (70 by 70 m rectangle): bugs and flower heads; Flower Bed (70 by 80 m rectangle): pots and flowers; Tool Corner (80 by 80 m rectangle): watering cans and wheelbarrow; Treehouse Base (60 by 90 m rectangle): open clearing with the treehouse. Flower Bed lies behind Lawn Patch, joined by a wide open connection; Tool Corner lies to the right of Flower Bed, joined by a wide open connection; Treehouse Base lies to the right of Tool Corner, joined by a wide open connection. The player start is a clear open area in Lawn Patch near the front. Wide walkable routes at least 15 m wide run through every region, with open space between clusters.

OBJECTS, only these eight kinds, each with true relative sizes (footprint in metres), smallest to largest:
1. ladybug, 0.4 m: small round red and black ladybug.
2. snail, 0.9 m: friendly snail with a spiral shell.
3. tulip pot, 1.6 m: terracotta pot with bright tulips.
4. garden gnome, 2.6 m: plump gnome statue in a red pointed hat.
5. watering can, 4.2 m: round blue watering can with a long spout.
6. wheelbarrow, 6.2 m: big red wheelbarrow with soil and one fat wheel.
7. garden shed, 9 m: small painted wooden shed.
8. tree house, 12.5 m: wooden house around a thick trunk, about 20 m tall.
Small objects are numerous and in many clusters near the start, medium ones are spread through the middle, and the largest are rare, with free space around them. The biggest landmark stands in Treehouse Base.

COLOUR: lawn green, ladybug red, warm wood and watering-can blue. LIGHT: soft bright daylight and soft shadows. MOOD: cheerful, summery and funny.

CAMERA: very wide high aerial three-quarter view, about 60 to 70 degrees downward from horizontal, wide 16:9 landscape, the entire map visible with a little plain background around it.

Do NOT include: HUD, UI, text, letters, numbers, labels, logos, watermarks, any player character, an oversized hole, disconnected regions, unrelated assets, photorealism, horror, gritty surfaces or clutter.
```

### F. Prompt bảng 8 item

```text
$imagegen Create one model concept sheet for a casual mobile 3D game, theme "Backyard Bug Garden". GLOSSY TOY CASUAL 3D: premium stylized casual mobile game environment, toy-like miniature world, soft low-to-mid-poly geometry, rounded beveled edges, smooth materials, simplified textures, soft directional daylight, subtle ambient occlusion, clear silhouettes, friendly and playful, clean and readable. 

Show exactly eight distinct objects in one clean row or two rows, ordered from level 1 to level 8, left to right, in three-quarter view on a clean neutral light-grey background, clearly separated with no overlap and no environment, and with relative size differences clearly visible:
1. ladybug (0.4 m): small round red and black ladybug.
2. snail (0.9 m): friendly snail with a spiral shell.
3. tulip pot (1.6 m): terracotta pot with bright tulips.
4. garden gnome (2.6 m): plump gnome statue in a red pointed hat.
5. watering can (4.2 m): round blue watering can with a long spout.
6. wheelbarrow (6.2 m): big red wheelbarrow with soil and one fat wheel.
7. garden shed (9 m): small painted wooden shed.
8. tree house (12.5 m): wooden house around a thick trunk, about 20 m tall.

Consistent materials and palette: lawn green, ladybug red, warm wood and watering-can blue. Suitable as references for 3D modelling.

Do NOT include: text, numbers, labels, logos, grids, shadows from other objects, photorealism.
```

### G. Excel / Unity

Dòng `Map 30` trong sheet Maps, 4 dòng trong Khu vực, 8 dòng trong Items của `NewThemes_20.xlsx`.
