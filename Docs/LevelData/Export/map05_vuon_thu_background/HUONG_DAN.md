# Nền Map 05: file để vẽ lại

Nền của map là **một tấm ảnh nhìn từ trên xuống**, phủ lên mặt đảo hình vành khuyên (vòng tròn có hồ ở giữa), cả tấm ảnh rộng khoảng 299 m × 299 m.

## Các file

| File | Dùng để |
|---|---|
| `nen_map05_2048.png` | **Ảnh cần vẽ lại**, đúng như game đang dùng (2048×2048) |
| `huong_dan_luoi_met.png` | Ảnh tham khảo, không sửa file này. Lưới 10 m (đường đậm mỗi 50 m), viền đảo màu đỏ, tên và mã màu từng khu |
| `nen_map05_vung_dao.png` | Vùng đảo: trắng là phần hiện trong game. Phần đen là nước (cả hồ ở giữa), không hiện, vẽ gì ở đó cũng được |
| `background_no_wall_05.glb` | Model mặt đất có sẵn ảnh, mở bằng Blender để xem trong 3D. Chỉ dùng khi cần sửa hình dạng đảo |

## Quy tắc khi vẽ

1. **Giữ nguyên kích thước 2048×2048. Không dời, không xoay, không đổi tỉ lệ ảnh.** 1 px = 0.146 m trên map.
2. **Không dời đường, viền đảo hay vạch kẻ.** Rùa đi trên đường, hàng rào quanh bờ và quanh hồ, và toàn bộ đồ vật được xếp theo đúng vị trí đường. Muốn dời thì báo trước để bên game xếp lại.
3. **Giữ mã màu của các khu và của đường.** Công cụ xếp đồ tìm khu và đường bằng đúng các màu này. Muốn đổi màu thì ghi lại mã màu mới, gửi kèm.

| Phần | Mã màu |
|---|---|
| Khu 1 | `#e6ddf5` |
| Khu 2 | `#cbb5e8` |
| Khu 3 | `#b99fe0` |
| Khu 4 | `#a688d4` |
| Khu 5 | `#9068c0` |
| Viền (ngoài và quanh hồ) | `#f2edfa` |
| Đường | `#5a2d6e` |
| Vạch kẻ trắng | `#fbf8fd` |

   Có thể thêm hoa văn hoặc chi tiết nhỏ (cỏ, gạch, bóng, hoa) lên trên. Chỉ cần màu chủ đạo của mỗi khu và của đường vẫn là màu trong bảng.
4. Hướng của ảnh trong file có thể khác hướng nhìn trong game (trong file, đường chia khu đầu tiên chĩa lên trên). Hoa văn thì vẽ bình thường. Nếu có **chữ, logo hoặc mũi tên** thì báo bên game kiểm tra hướng trước.
5. Lưu lại thành **PNG 2048×2048**, giữ tên `nen_map05_2048.png`, rồi gửi về.

## Để nét sắc và chuẩn trong game

Game không hiện ảnh này nguyên trạng. Nó chia ảnh thành các **mảng màu phẳng**, rồi vẽ lại mép giữa các mảng ở độ nét cao gấp 4 lần. Vì vậy:

- **Tô màu phẳng, mép gọn.** Mỗi phần (khu, đường, mép đường, vạch kẻ, hoa) chỉ dùng một màu. Không dùng gradient, không vẽ bóng mờ, không để nhiễu màu. Mép càng thẳng và gọn thì trong game càng sắc.
- **Các màu phải khác hẳn nhau.** Hai màu gần giống nhau sẽ bị gộp làm một, và đường ranh giữa chúng mất đi.
- **Nét mảnh rộng ít nhất 3 px (khoảng 0,44 m).** Nét 1–2 px sẽ bị đứt hoặc mất.
- **Vạch kẻ trắng hiện rộng 0,9 m (khoảng 6 px), dài 3,5 m, cách nhau 2,6 m.** Muốn đổi thì giữ đều cho cả đường.
- **Không thêm chi tiết nhỏ** như cỏ, sỏi, vân gạch. Game tự phủ vân hạt nhẹ lên trên.
- **Nên vẽ bằng vector** (Illustrator, Figma, Inkscape) rồi xuất PNG, không khử răng cưa quá mạnh. Gửi kèm file vector (`.svg` / `.ai`) nếu có. Bên game có thể xuất lại ở độ phân giải cao hơn khi cần.

## Bên game nhận lại thế nào

Ghép ảnh vào model mặt đất, dựng lại lớp nền sắc nét, kiểm tra trong game. Nếu đường, bờ hoặc màu khu đã đổi thì chạy lại bố cục.
