# Vùng thưởng level 6–8 (dữ liệu v2)

Nguồn: `Docs/LevelData/LevelConfig_800item_v2.xlsx`. Bản đã duyệt `LevelConfig_800item.xlsx` không đổi. Tổng mỗi map vẫn 800; level 6–8 tăng, phần chênh lấy từ level 1–5.

Chuỗi nuốt: hai vật lớn được tính là liền nhau khi hố vừa đủ cỡ nuốt cả hai đi từ vật này sang vật kia hết không quá 1 giây, theo `Hole.MoveSpeed` thật (bán kính hố trừ đi, tốc độ 0,85).

## Số lượng mới

| Map | L6 cũ → mới | L7 cũ → mới | L8 cũ → mới | Số vùng thưởng |
|---|---|---|---|---|
| Map 1 | 60 → 52 | 28 → 28 | 2 → 4 | 4 |
| Map 2 | 40 → 32 | 18 → 16 | 2 → 2 | 2 |
| Map 3 | 60 → 52 | 28 → 32 | 2 → 4 | 4 |
| Map 4 | 40 → 36 | 18 → 21 | 2 → 3 | 3 |
| Map 5 | 20 → 24 | 8 → 12 | 2 → 2 | 2 |
| Map 6 | 60 → 48 | 28 → 32 | 2 → 4 | 4 |
| Map 7 | 60 → 52 | 28 → 32 | 2 → 4 | 4 |
| Map 8 | 40 → 32 | 18 → 16 | 2 → 2 | 2 |
| Map 9 | 60 → 52 | 28 → 28 | 2 → 4 | 4 |
| Map 10 | 20 → 24 | 8 → 12 | 2 → 2 | 2 |

## Trước (bố cục V3, số cũ) và sau (vùng thưởng, biến thể A)

| Map | Vật lớn | Trong cụm | Lẻ | Chuỗi dài nhất | Sang vật kế tiếp (giây) | Sang vật kế tiếp (m) | L7 cạnh L6 |
|---|---|---|---|---|---|---|---|
| Map 1 | 90 → 84 | 99% → 100% | 1 → 0 | 25 → 29 | 0.44 → 0.22 | 7.4 → 3.9 | 96% |
| Map 2 | 60 → 50 | 98% → 100% | 1 → 0 | 34 → 20 | 0.49 → 0.4 | 6.3 → 5.2 | 69% |
| Map 3 | 90 → 88 | 98% → 100% | 2 → 0 | 19 → 31 | 0.5 → 0.38 | 6.8 → 5.3 | 91% |
| Map 4 | 60 → 60 | 95% → 100% | 1 → 0 | 15 → 22 | 0.5 → 0.4 | 6.4 → 5.3 | 76% |
| Map 5 | 30 → 38 | 47% → 100% | 8 → 0 | 6 → 18 | 0.91 → 0.26 | 9.7 → 2.8 | 83% |
| Map 6 | 90 → 84 | 98% → 98% | 2 → 0 | 23 → 48 | 0.44 → 0.25 | 7.3 → 4.5 | 84% |
| Map 7 | 90 → 88 | 98% → 100% | 2 → 0 | 26 → 44 | 0.52 → 0.34 | 7.0 → 4.8 | 91% |
| Map 8 | 60 → 50 | 97% → 94% | 2 → 1 | 19 → 21 | 0.61 → 0.41 | 7.8 → 5.3 | 75% |
| Map 9 | 90 → 84 | 91% → 100% | 4 → 0 | 20 → 30 | 0.55 → 0.39 | 7.4 → 5.5 | 86% |
| Map 10 | 30 → 38 | 70% → 97% | 5 → 1 | 5 → 10 | 0.74 → 0.39 | 8.4 → 4.5 | 92% |

## Cả 3 biến thể

| Map | Biến thể | Cỡ các cụm | Lẻ | Chuỗi dài nhất | Giây sang vật kế | Diện tích (m²) |
|---|---|---|---|---|---|---|
| Map 1 | A_Natural | 42, 21, 21 | 0 | 29 | 0.22 | 52,900 |
| Map 1 | B_Clustered | 59, 25 | 0 | 42 | 0.22 | 52,900 |
| Map 1 | C_Organic | 62, 21 | 1 | 29 | 0.23 | 52,900 |
| Map 2 | A_Natural | 31, 19 | 0 | 20 | 0.4 | 22,100 |
| Map 2 | B_Clustered | 31, 10, 7 | 0 | 16 | 0.34 | 22,100 |
| Map 2 | C_Organic | 15, 13, 9, 7, 6 | 0 | 12 | 0.42 | 22,100 |
| Map 3 | A_Natural | 58, 23, 4, 3 | 0 | 31 | 0.38 | 39,900 |
| Map 3 | B_Clustered | 40, 20, 18, 7, 3 | 0 | 35 | 0.32 | 39,900 |
| Map 3 | C_Organic | 84, 4 | 0 | 41 | 0.38 | 39,900 |
| Map 4 | A_Natural | 26, 15, 13, 6 | 0 | 22 | 0.4 | 24,750 |
| Map 4 | B_Clustered | 19, 18, 15, 7 | 1 | 18 | 0.33 | 22,500 |
| Map 4 | C_Organic | 28, 20, 4, 4, 4 | 0 | 25 | 0.38 | 24,750 |
| Map 5 | A_Natural | 19, 16, 3 | 0 | 18 | 0.26 | 21,000 |
| Map 5 | B_Clustered | 19, 18 | 1 | 19 | 0.22 | 21,000 |
| Map 5 | C_Organic | 13, 10, 6, 4, 3 | 0 | 12 | 0.31 | 21,000 |
| Map 6 | A_Natural | 64, 18 | 0 | 48 | 0.25 | 56,000 |
| Map 6 | B_Clustered | 31, 29, 13, 9 | 2 | 29 | 0.28 | 56,000 |
| Map 6 | C_Organic | 42, 33, 6 | 1 | 29 | 0.27 | 56,000 |
| Map 7 | A_Natural | 78, 10 | 0 | 44 | 0.34 | 37,800 |
| Map 7 | B_Clustered | 44, 43 | 1 | 34 | 0.36 | 37,800 |
| Map 7 | C_Organic | 38, 26, 19, 4 | 1 | 31 | 0.36 | 37,800 |
| Map 8 | A_Natural | 25, 22 | 1 | 21 | 0.41 | 27,200 |
| Map 8 | B_Clustered | 17, 9, 8, 5, 4, 4, 3 | 0 | 13 | 0.31 | 27,200 |
| Map 8 | C_Organic | 19, 7, 6, 6, 5, 3, 3 | 1 | 19 | 0.46 | 27,200 |
| Map 9 | A_Natural | 34, 16, 11, 8, 8, 7 | 0 | 30 | 0.39 | 43,700 |
| Map 9 | B_Clustered | 34, 25, 21, 4 | 0 | 27 | 0.33 | 43,700 |
| Map 9 | C_Organic | 34, 18, 15, 14 | 1 | 29 | 0.41 | 43,700 |
| Map 10 | A_Natural | 10, 9, 8, 7, 3 | 1 | 10 | 0.39 | 22,100 |
| Map 10 | B_Clustered | 11, 10, 8, 6, 3 | 0 | 11 | 0.36 | 22,100 |
| Map 10 | C_Organic | 11, 7, 6, 4, 3, 3 | 2 | 9 | 0.41 | 22,100 |

## Đo trong Unity (biến thể A)

Hố được đặt cỡ vừa nuốt mọi level 7, dịch chuyển tới cạnh vùng thưởng chính, rồi autopilot 20 giây. Số dưới đây là tổng vật lớn đã bị nuốt trên cả map, gồm cả bot.

| Map | Cỡ hố | L6 đã nuốt | L7 đã nuốt |
|---|---|---|---|
| Map 1 | 30 | 15 | 4 |
| Map 2 | 20 | 13 | 6 |
| Map 3 | 23 | 5 | 7 |
| Map 4 | 20 | 10 | 9 |
| Map 5 | 12 | 5 | 1 |
| Map 6 | 30 | 1 | 3 |
| Map 7 | 22 | 9.7 | 8 |
| Map 8 | 20 | 3 | 2 |
| Map 9 | 23 | 6.9 | 6.9 |
| Map 10 | 15 | 5 | 6 |

Autopilot tự chọn mục tiêu nên có lúc rời vùng thưởng (Map 6, 8), con số này chỉ cho thấy chuỗi nuốt chạy được, không đo tốc độ người chơi.
