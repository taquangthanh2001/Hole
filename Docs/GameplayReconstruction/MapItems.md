# Danh sách item trong map

Mọi map đều dùng bộ model **Neon Toytown**, đặt tại `Assets/Art/NeonToytown`. Bộ này có 27 model, mỗi model một texture albedo. Bản low-poly nằm trong `Optimized/`.

Map gốc được thay model bằng `Assets/_Game/Editor/ModelSwap.cs`: mỗi item cũ được đổi theo từ khoá trong tên, nếu không khớp thì đổi theo kích thước. Kết quả lưu vào các scene `Assets/Scenes/Levels/Original/*_Neon.unity` (18 scene).

Cột **Số lượng** là tổng số bản đặt trong 18 scene Neon. Số này đếm trong file scene, chưa tính item rải thêm hay item bị ẩn lúc chạy.

## 1. Người (EatKind: People)

| Model | Thư mục | Số lượng | Thay cho | Ghi chú |
|---|---|---|---|---|
| `boy` | Characters/boy | 4007 | `Character_*` | Người đi bộ, có rig tự động (NeonAutoRig), đi theo đường (PathMover) |
| `police_officer` | Characters/police_officer | 220 | character + police/cop | Cảnh sát đi bộ |

## 2. Xe (EatKind: Cars)

| Model | Thư mục | Số lượng | Thay cho |
|---|---|---|---|
| `taxi` | Vehicles/taxi | 364 | taxi, car/sedan/suv |
| `sedan` | Vehicles/sedan | 288 | car, vehicle, sedan, suv |
| `van` | Vehicles/van | 276 | van, truck, pickup, delivery, ambulance |
| `bus` | Vehicles/bus | 77 | bus |
| `police` | Vehicles/police | 30 | police, ambulance |
| `fire_truck` | Vehicles/fire_truck | 0 | fire truck (các map hiện tại không có) |

Xe đỗ mà rơi vào vỉa hè, bãi cỏ hoặc sân thể thao sẽ bị ẩn lúc chạy (`MapRuntime.HideStrayProps`). Xe đang chạy thì giữ nguyên.

## 3. Cây và cây bụi

| Model | Thư mục | Số lượng | Loại | Thay cho |
|---|---|---|---|---|
| `bush` | Nature/bush | 1748 | Plants | hedge, bush, shrub |
| `oak_tree` | Nature/oak_tree | 778 | Trees | tree, palm |
| `pine_tree` | Nature/pine_tree | 755 | Trees | tree, pine |
| `flower_planter` | Nature/flower_planter | 531 | Plants | flower, plant, pot, vine |

Cỡ nuốt của cây bị giới hạn ở **3.4** (`Edible.TreeSwallowSize`), nên hố **size 4** là nuốt được mọi cây.

## 4. Đồ đường phố (props)

| Model | Thư mục | Số lượng | Loại | Thay cho | Khoảng cách tối thiểu |
|---|---|---|---|---|---|
| `bench` | Props/bench | 2250 | Benches | bench, chair, table, seat, sofa | — |
| `hotdog_cart` | Props/hotdog_cart | 591 | — | cart, stand, kiosk, vending, umbrella | — |
| `trash_can` | Props/trash_can | 526 | Bins | bin, trash, barrel, crate, box | 8 m |
| `hydrant` | Props/hydrant | 349 | — | pole, hydrant, meter, mailbox | 15 m |
| `street_lamp` | Props/street_lamp | 228 | Lamps | light, lamp, traffic | 10 m |
| `cone_barrier` | Props/cone_barrier | 152 | Cones | cone, barrier, fence, sign | 12 m |

Đồ đường phố đứng giữa đường, trên sân thể thao hoặc trong bãi đỗ xe sẽ bị ẩn lúc chạy.

Khoảng cách tối thiểu giữa hai bản của cùng một model: bush 3 m, oak/pine 4 m, flower_planter 6 m, cùng các con số trong bảng trên.

## 5. Nhà (EatKind: Buildings)

| Model | Thư mục | Số lượng | Ghi chú |
|---|---|---|---|
| `apartment_floor` | Buildings/apartment_floor | 620 | Tầng chung cư, xếp chồng thành tháp (thường 7–8 tầng) |
| `office_floor` | Buildings/office_floor | 211 | Tầng văn phòng, xếp chồng thành tháp |
| `house` | Buildings/house | 88 | Nhà thấp |
| `shop` | Buildings/shop | 80 | Cửa hàng |
| `cafe` | Buildings/cafe | 76 | Quán cafe |
| `apartment`, `office` | Buildings/… | 0 | Bản nguyên khối cũ, đã thay bằng tháp xếp tầng |
| `gas_station` | Buildings/gas_station | 0 | Cây xăng (các map hiện tại không có) |

- Mỗi block nhà chỉ có một loại:
  - nhà thấp;
  - chung cư (loại hay gặp nhất);
  - phố shop và cafe;
  - văn phòng.
- Tháp bị cắt theo từng tầng khi nuốt (`BuildingSlicer`).
- Cỡ nuốt của nhà là `Metric + 0.65` (`Edible.BuildingExtraSize`).

## 6. Khác

| Model | Ghi chú |
|---|---|
| `seawall` | Tường chắn sóng ven biển, dựng lúc chạy (`WaterShore`). Luôn một màu, không bao giờ thành item vàng |
| Item rải thêm (`*_Extra`) | Chỉ đặt trên bãi cỏ, thành hàng 2–3 cái: bush, flower_planter, oak/pine tree, bench (`MapRuntime.FillEmptyGround`) |

Coin, gem và tường biên của map gốc đã bị xoá (`RemoveKeys`).

## 7. Đổi theo kích thước (khi tên không khớp từ khoá)

| Kích thước item cũ | Đổi thành |
|---|---|
| ≤ 1.0 m | hydrant, trash_can, cone_barrier |
| ≤ 2.5 m | bench, bush, flower_planter, hotdog_cart |
| ≤ 6 m | oak_tree, pine_tree, bush |
| lớn hơn | shop, cafe, house (theo block) |

## 8. Điểm và cỡ nuốt

- **Cỡ item:** `Metric` = trung bình cạnh lớn nhất và cạnh nhỏ nhất của bounds theo mặt đất.
- **Score** (số "+N" hiện lên và tính vào mục tiêu level):
  - +1 nếu Metric < 4;
  - +2 nếu Metric < 9;
  - +3 nếu lớn hơn.
- **Points** (dùng để lớn hố): `max(1, round(Metric^1.6 × 0.8))`.
- **Item vàng:** khoảng 5% item nhỏ đứng yên được nhân điểm. Sea wall không bao giờ thành item vàng.
- **Hố nuốt được** khi `SwallowSize` ≤ sức chứa, với:
  - bán kính hố = 0.9 + 0.31 × (size − 1);
  - sức chứa = 2 × bán kính × 0.95.

| Size hố | Sức chứa (m) |
|---|---|
| 1 | 1.71 |
| 2 | 2.30 |
| 3 | 2.89 |
| 4 | 3.48 |
| 5 | 4.07 |
| 6 | 4.66 |
