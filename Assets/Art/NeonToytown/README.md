# Neon Toytown — 3D asset pack (24 models)

Mỗi model: `<Group>/<name>/<name>.fbx` + `<name>_albedo.png` (base color duy nhất, 1 material/model).

## Export settings
- FBX, Y-up, -Z forward, 1 unit = 1 m (Unity: Scale Factor 1, bật *Convert Units*)
- Pivot: giữa đáy (bottom-center), đặt thẳng xuống mặt đất y = 0
- Mesh tam giác, đã giảm poly cho mobile; texture chỉ có albedo (không normal/metallic)
- Dải neon trên mỗi vật chỉ là màu trong texture — muốn phát sáng thì thêm emissive mask/bloom trong Unity
- Nhân vật (boy, police_officer): mesh tĩnh, **chưa rig**, dáng gần A-pose

## Import vào Unity
1. Kéo nguyên thư mục vào `Assets/`.
2. Nếu material trắng: Model tab → Materials → *Extract Textures* hoặc gán `<name>_albedo.png` vào Base Map.
3. Kiểm tra hướng: mặt trước model hướng theo +Z của Rodin; xoay 180° Y nếu cần.

## Danh sách
| Group | Asset | Tris | Rộng x Dài x Cao (m) | Texture px |
|---|---|---|---|---|
| Vehicles | sedan | 5,000 | 2.37 x 4.20 x 2.06 | 1024 |
| Vehicles | police | 5,000 | 2.77 x 4.40 x 2.62 | 1024 |
| Vehicles | taxi | 5,000 | 2.70 x 4.30 x 2.85 | 1024 |
| Vehicles | van | 5,000 | 2.91 x 5.00 x 3.16 | 1024 |
| Vehicles | bus | 6,000 | 5.01 x 9.00 x 5.65 | 1024 |
| Vehicles | fire_truck | 6,000 | 4.25 x 8.00 x 6.17 | 1024 |
| Buildings | apartment | 8,000 | 9.39 x 9.20 x 10.00 | 1024 |
| Buildings | cafe | 8,000 | 8.00 x 7.62 x 7.66 | 1024 |
| Buildings | house | 8,000 | 7.85 x 7.51 x 8.00 | 1024 |
| Buildings | shop | 8,000 | 8.00 x 7.26 x 6.45 | 1024 |
| Buildings | office | 8,000 | 8.84 x 8.89 x 14.00 | 1024 |
| Buildings | gas_station | 8,000 | 9.94 x 10.00 x 6.17 | 1024 |
| Props | street_lamp | 2,000 | 1.72 x 2.88 x 4.00 | 512 |
| Props | bench | 2,500 | 1.80 x 0.81 x 1.06 | 512 |
| Props | cone_barrier | 2,500 | 1.39 x 1.60 x 1.00 | 512 |
| Props | hydrant | 2,000 | 0.68 x 0.73 x 0.90 | 512 |
| Props | trash_can | 2,000 | 0.70 x 0.69 x 1.00 | 512 |
| Props | hotdog_cart | 2,998 | 1.61 x 1.80 x 2.20 | 512 |
| Nature | oak_tree | 2,998 | 3.50 x 3.35 x 4.00 | 512 |
| Nature | pine_tree | 3,000 | 3.92 x 3.83 x 5.00 | 512 |
| Nature | bush | 2,500 | 1.48 x 1.50 x 1.18 | 512 |
| Nature | flower_planter | 2,998 | 1.20 x 1.20 x 1.05 | 512 |
| Characters | boy | 15,734 | 1.01 x 0.54 x 1.20 | 1024 |
| Characters | police_officer | 16,324 | 0.85 x 0.69 x 1.20 | 1024 |
