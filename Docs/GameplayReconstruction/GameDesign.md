# Game Design: hố nuốt thành phố (kiểu Hole.io)

Cập nhật 2026-11-02, theo đúng code hiện tại. Lịch sử thay đổi từng bước và cách hoàn tác nằm ở `Docs/README_MapChanges.md`. Tài liệu này chỉ mô tả game đang được thiết kế như thế nào.

Nguồn tham khảo: video gốc `Assets/-----.mp4` (phân tích ở `VideoAnalysis.md`) và các video demo trong `Assets/Templates/`.

## 1. Trụ cột

1. **Một ngón tay:** joystick nổi điều khiển một hố đen chạy khắp thành phố.
2. **Nuốt mọi thứ nhỏ hơn hố:** hố lớn dần, vật to hơn lần lượt nuốt được. Nhà sụp từng tầng, cây đổ vào hố, người bỏ chạy.
3. **Đua với thời gian và đối thủ:** hoàn thành mục tiêu trong 5 phút. Các hố bot cùng ăn chung một thành phố, và hố to có thể nuốt hố nhỏ.

## 2. Vòng chơi

Home → chọn level → vào trận 5 phút → màn kết quả (sao, xu) → level tiếp theo hoặc chơi lại → Home.

- Đạt mục tiêu không kết thúc trận. Game hiện "GOAL! KEEP EATING!" và người chơi ăn tiếp tới hết giờ để lấy thêm sao.
- Trận chỉ kết thúc sớm khi thành phố đã bị ăn 97%.

## 3. Chế độ chơi

Ba chế độ xoay vòng theo thứ tự level: Classic, Classic, Solo, Classic, Battle.

| Chế độ | Có bot | Thắng khi | Sao |
|---|---|---|---|
| **Classic** | Có | Hoàn thành mục tiêu "ăn theo loại", ví dụ "Eat 70 Bins, 15 Trees, 65 Building blocks" | Theo thời gian còn lại lúc xong: ≥ 40% được 3 sao, ≥ 15% được 2 sao, còn lại 1 sao |
| **Classic tính điểm** (level có cờ `ScoreGoal`) | Có | Đạt điểm mục tiêu | Điểm cuối ×1,25 được 2 sao, ×1,6 được 3 sao. Muốn 3 sao còn phải đứng #1 |
| **Solo** | Không | Ăn 60% thành phố (tối đa 80%, ít nhất 210 điểm) | Như Classic tính điểm |
| **Battle** | Có | Đứng #1 lúc hết giờ | Theo thứ hạng |

### Mục tiêu "ăn theo loại" (Classic)

- Các loại: People, Cars, Trees, Plants (bụi, chậu hoa), Buildings (từng tầng nhà), Lamps, Benches, Bins, Cones.
- Mỗi level chọn 1 loại nhỏ, 1 loại vừa (xe hoặc cây) và tầng nhà nếu map có ít nhất 8 tầng.
- Số lượng đòi là một phần những gì map đang có, chia theo số bot: `share = 1,4/(bot+1) + 0,12`, nằm trong khoảng 0,25–0,6. Tỉ lệ này tăng 1,5% mỗi level tới level 21.
- Level 1–4 đòi ít hơn (×0,6 / 0,7 / 0,8 / 0,9). Có trần theo level:
  - tầng nhà: 40 + 6×level, tối đa 200;
  - xe hoặc cây: 10 + 2×level, tối đa 60;
  - đồ nhỏ: 30 + 4×level, tối đa 150.
- Bot ăn mất đồ mục tiêu thì mục tiêu tự giảm theo số còn trên map, nên level luôn thắng được.
- HUD hiện hàng ô dưới thanh điểm, mỗi ô gồm icon chụp từ chính model 3D và "đếm/mục tiêu". Ô nảy lên khi ăn và hiện dấu tick khi xong.

### Mục tiêu tính điểm

- Ít nhất 210 điểm (`MinGoal`). Map quá nhỏ thì tối đa bằng 1,6 lần phần chia đều với bot.
- Không vượt quá 1,4 lần phần chia đều, và không quá 70% tổng điểm map.
- Level sau đòi nhiều hơn: từ ×1 ở level 1 lên ×1,25 từ level 21.
- Mốc thông báo: 50% "Halfway there!", 85% "Almost there!".

## 4. Hố và việc lớn lên

| Thông số | Giá trị |
|---|---|
| Bán kính ở size N | 0,9 + 0,31 × (N − 1) m |
| Sức chứa (vật lớn nhất nuốt được) | 2 × bán kính × 0,95 |
| XP để lên size N | 3 × (1,2 × (N−1)² + 1,75 × (N−1)) |
| XP mỗi vật | (bề ngang vật)^1,6 × 0,8 |
| Tốc độ chạy | 5,8 + 1,3 × bán kính (m/s). Tăng tốc 0,1 s, dừng 0,07 s |

Mốc tham khảo:

| Size | Sức chứa | XP cần |
|---|---|---|
| 1 | 1,7 m | 0 |
| 2 | 2,3 m | 9 |
| 4 | 3,5 m | 48 |
| 8 | 5,8 m | 213 |
| 10 | 7,0 m | 339 |

- Nhịp lớn được chỉnh cho ván 5 phút. Autopilot Level 1 đạt size 8 sau khoảng 1,5 phút, size 10–11 ở phút thứ 3, khoảng size 14 lúc hết giờ, và map vẫn còn đồ tới cuối trận.
- Điều kiện nuốt: vật có bề ngang ≤ sức chứa, và tâm vật nằm trong hố (trừ đi 30% bề ngang vật). Vật nằm trên cao hơn 1,5 m (tầng trên của nhà) phải đợi tầng dưới bị ăn.
- Vật đã rơi: lắc trên miệng hố một chút rồi bị kéo thẳng xuống, nên không bao giờ kẹt ở vành.
- Hiệu ứng lên size gồm:
  - chữ "Size N" vàng cam nảy lên trên hố;
  - 5 mũi tên bay lên;
  - vầng sáng lan trên mặt đất;
  - hạt lấp lánh quanh vành hố.

### Ai nuốt được gì

Bề ngang của một vật = trung bình hai cạnh đáy của nó. Riêng một số nhóm có luật riêng:

| Vật | Luật | Nuốt từ |
|---|---|---|
| Người, ghế, thùng rác, trụ cứu hỏa, chậu hoa, bụi cây | Theo bề ngang (khoảng 1 m) | Size 1 |
| Đoạn tường biển | Theo bề ngang (dài 2 m, dày 0,5 m) | Size 1 |
| Xe | Theo bề ngang | Khoảng size 3–5 tùy loại xe |
| **Cây** (sồi, thông) | Tán rộng 5–7 m nhưng chỉ tính tối đa **3,4 m** (`Edible.TreeSwallowSize`), vì tán cây không nên chặn người chơi tới tận size 9 | **Size 4** |
| **Tầng nhà** | Bề ngang + 0,65 m (cần thêm một size so với vật thường). Mọi tầng của một tòa dùng chung bề ngang của tầng nhỏ nhất | Tầng 6,5 m: khoảng size 10 |

## 5. Điểm và thưởng trong trận

| Luật | Giá trị |
|---|---|
| Điểm mỗi vật | +1 (bề ngang < 4 m), +2 (< 9 m), +3 (lớn hơn). Mỗi tầng nhà +1 |
| Combo | Nuốt liên tiếp, mỗi vật cách nhau ≤ 0,75 s. Cứ mỗi 10 vật được thưởng +5 × (số lần 10), hiện "COMBO xN" |
| Đồ vàng | Khoảng 5% vật nhỏ (bề ngang < 4 m) được nhuộm vàng, nuốt được ×5 điểm. Không bao giờ là tầng nhà hay đoạn tường biển, để nhà và tường luôn đồng màu |
| Nuốt hố khác | +10, hoặc +20 nếu hố bị nuốt từ size 8 trở lên. Thông báo theo số lần nuốt: 1 KILL!, DOUBLE KILL!, TRIPLE KILL!… UNSTOPPABLE! |
| Hố vs hố | Hố lớn phải hơn size và bán kính lớn hơn ít nhất 8%, đồng thời phủ được hố nhỏ. Hố bị nuốt hồi sinh sau 3 s, giữ điểm nhưng chỉ còn 1/3 XP |

### Vật phẩm tăng sức mạnh

Có 3–8 vật phẩm nổi trên map tùy diện tích. Chạy qua là nhận.

| Vật phẩm | Tác dụng |
|---|---|
| Speed | Chạy nhanh ×1,45 trong 7 s |
| Magnet | Hút đồ từ 1,6 lần bán kính trong 8 s |
| Grow | Lên ngay 1 size |
| Time | +10 s (chỉ có ở level cho phép) |

## 6. Đối thủ (bot)

- Số bot và độ khôn tăng theo level: bot 2 → 8, độ khôn 0,25 → 0,85.
- Bot đi tìm đồ vừa sức, đuổi hố nhỏ hơn và tránh hố to hơn. Bot nương tay với người chơi khi người chơi còn dưới size 5.
- Bảng xếp hạng trực tiếp ở góc màn hình. Trên đầu mỗi hố có tên và size.

## 7. Thành phố

### Bản đồ

- 53 level dùng lại bố cục các thành phố của bản gốc: thành phố khoảng 250 × 310 m, vài map lớn 250–400 m, và các map nhỏ.
- Toàn bộ vật trên map được thay bằng bộ model **Neon Toytown**. Đường, vỉa hè và mặt đất giữ của map gốc.
- Level 2 "Back Alley" là map đêm, làm hoàn toàn bằng shader, không có đèn realtime:
  - mọi thứ ngả xanh đêm;
  - neon và cửa sổ giữ độ sáng;
  - mỗi cột đèn có một vũng sáng dưới chân.

### Nhà

- Mỗi khu 30 × 30 m chỉ có một loại nhà: nhà thấp, chung cư, cửa hàng + cafe, hoặc văn phòng.
- **Chung cư và văn phòng** là một chồng tầng 7 × 7 × 2,5 m:
  - từ 2 đến 8 tầng, số tầng tính theo chiều cao tòa gốc;
  - mỗi tầng xoay ngẫu nhiên một góc 90°;
  - mỗi tầng là một vật ăn được: ăn tầng dưới thì cả chồng sụp và các tầng đổ lộn xuống.
- Nhà thấp, cafe, cửa hàng, cây xăng bị nuốt nguyên căn.
- Nhà được rải thêm vào đất trống (tối đa 45% đất trống) để thành phố dày. Mẫu nhà lấy theo căn gần nhất cho hợp khu.
- Đang cân nhắc: tòa mới cao gấp 2,5–3 lần tòa một khối trước đây và tầng trông dẹt. Hướng sửa là giảm còn 3–5 tầng như ảnh concept `Docs/ArtDirection/neon/kit_apartment.png`, hoặc chờ họa sĩ làm bộ tầng trệt, tầng giữa, mái.

### Đồ vật: đồng bộ, hợp lí, không rắc linh tinh

- Đồ đúng chỗ, dựa vào loại nền đọc từ tên tile:
  - không có đồ đường phố giữa đường, trên bãi đỗ hay sân thể thao;
  - không có xe đậu trên vỉa hè, cỏ hay sân.
- Đồ rắc thêm chỉ đặt trong công viên, thành hàng ngắn 2–3 bụi cây, chậu hoa hoặc cây cùng loại.
- Khoảng cách tối thiểu giữa hai vật cùng loại:

  | Vật | Khoảng cách |
  |---|---|
  | Trụ cứu hỏa | 15 m |
  | Cọc chắn | 12 m |
  | Đèn | 10 m |
  | Thùng rác | 8 m |
  | Chậu hoa | 6 m |
  | Cây | 4 m |
  | Bụi cây | 3 m |

- Đồ trang trí bị thu nhỏ dưới 0,55 lần bị bỏ, để không có ghế hay chậu bé như đồ chơi búp bê.

### Biển và bờ

- Hố đi ra được biển. Trên biển hố để lại vệt nước hai bên.
- Ra xa bờ hơn 14 m thì hiện "GOT LOST? COME BACK!" kèm mũi tên vàng chỉ về bờ.
- **Bờ kè:** chạy dọc mọi mép đất giáp nước, nhô 0,3 m, một màu tím nhạt từ mặt trên xuống dưới nước, không có dải viền trắng. Hố khoét xuyên được như mặt đất.
- **Tường biển:** các đoạn lan can đá dài 2 m đứng trên bờ kè, dọc mọi đoạn bờ thẳng từ 1,5 m trở lên.
  - Mỗi đoạn ăn được ngay từ size 1, ăn xong vẫn ra biển như thường.
  - Tường không chạy xuyên qua nhà. Đồ nhỏ nằm trên đường tường thì bị dọn đi.
  - Mọi đoạn luôn cùng một màu.
- Nước có viền bọt mỏng lượn theo bờ và vùng nước nông rộng khoảng 4 m.

## 8. Ngoài trận (meta)

- **Xu cuối trận:** xu gốc của level (40 → 200) × (0,2 + 0,4 × số sao), cộng 10 xu cho mỗi hố nuốt được.
- **Thưởng hằng ngày:** 100, 150, 200, 250, 300, 400, 600 xu theo chuỗi 7 ngày. Bỏ một ngày là chuỗi về đầu.
- **Skin hố:** 11 màu, từ Ocean (miễn phí) tới Rainbow (5.000 xu).
- **Nâng cấp vĩnh viễn:**

  | Nâng cấp | Tác dụng mỗi cấp | Số cấp | Giá |
  |---|---|---|---|
  | Start Size | Bắt đầu trận lớn hơn 1 size | 3 | 400 / 900 / 1.800 |
  | Speed | +4% tốc độ | 5 | 150 + 150 × cấp hiện tại |
  | Extra Time | +10 s mỗi trận | 5 | 150 + 150 × cấp hiện tại |

- Rung (haptics) khi nuốt, mạnh hơn khi nuốt vật lớn. Có thể tắt.

## 9. Mục tiêu kỹ thuật (mobile)

- Nhắm 60 FPS (`targetFrameRate = 60`).
- Đo trên Redmi Note 12 (Snapdragon 685): CPU khoảng 9 ms mỗi frame, game bị nghẽn ở GPU.
- Cài đặt URP cho máy tầm trung:
  - độ phân giải vẽ 0,75;
  - không dùng bóng đổ mềm;
  - bóng đổ 1024;
  - khử răng cưa MSAA 2x;
  - không dùng HDR, không hậu kỳ.
- Một cảnh Level 1 khoảng 137 nghìn tam giác và 110 lệnh vẽ.
- Model mới vẫn nặng hơn mục tiêu: một tầng nhà nên khoảng 800 tam giác, một đoạn tường khoảng 300.
- Đo lại trên máy: build Development, cắm USB, rồi trong Editor chạy menu `Tools/Hole Dev/Connect Profiler To Device`, sau đó `Dump Profiler Frames` (kết quả ở `Temp/dev_profile.txt`).

## 10. Ngoài phạm vi

Quảng cáo, tiền tệ phụ (nấm), rương, online thật (bot thay cho người chơi khác).
