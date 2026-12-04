# -*- coding: utf-8 -*-
"""Packs a map's ground for an artist to repaint (asked 2026-12-03): the ground picture exactly as the model uses it,
a guide with a metre grid, the island outline and the roads, the island mask, the .glb, and a short guide in
Vietnamese, in Docs/LevelData/Export/<map>_background/ and as a .zip next to it.

  python export_ground_for_edit.py [map10_cong_vien_giai_tri]
"""
import json, os, shutil, struct, sys, zipfile
import cv2, numpy as np

MAP = sys.argv[1] if len(sys.argv) > 1 else 'map10_cong_vien_giai_tri'
NN = MAP[3:5]
GLB = f'Assets/Art/{MAP}/background/background_no_wall_{NN}.glb'
OUT = f'Docs/LevelData/Export/{MAP}_background'

# Each map (2026-12-04, all five level maps): the json its ground script wrote, the island's shape, the colours the
# layout looks for and what stands along the roads.
def rows(d, names):
    return [(label, d[key] if isinstance(key, str) else d[key[0]][key[1]]) for label, key in names]
MAPS = {
    'map10_cong_vien_giai_tri': ('zones5.json', 'hình ngôi sao', 'trong file, một đỉnh sao chĩa xuống dưới',
        lambda d: [(f'Khu {k + 1}', h) for k, h in enumerate(d['zones'])] + rows(d, [('Đường', 'road'), ('Mép đường', 'edge'), ('Vạch kẻ trắng', 'dash')]),
        'Chậu cây, xe điện đụng, hàng rào, đường ray tàu và toàn bộ đồ vật'),
    'map09_lau_dai_co_tich': ('star5.json', 'hình ngôi sao 5 cánh', 'trong file, một cánh sao chĩa lên trên',
        lambda d: [(f'Khu {k + 1}', h) for k, h in enumerate(d['zones'])] + rows(d, [('Viền ngoài', 'rim'), ('Đường', 'road'), ('Vạch kẻ trắng', 'dash')]),
        'Xe ngựa, hàng rào và toàn bộ đồ vật'),
    'map05_vuon_thu': ('ring5.json', 'hình vành khuyên (vòng tròn có hồ ở giữa)', 'trong file, đường chia khu đầu tiên chĩa lên trên',
        lambda d: [(f'Khu {k + 1}', h) for k, h in enumerate(d['zones'])] + rows(d, [('Viền (ngoài và quanh hồ)', 'rim'), ('Đường', 'road'), ('Vạch kẻ trắng', 'dash')]),
        'Rùa đi trên đường, hàng rào quanh bờ và quanh hồ, và toàn bộ đồ vật'),
    'map08_thi_tran_mua_dong': ('winter3.json', 'gồm 3 đảo tròn nối với khu giữa', 'trong file, một đảo tròn nằm ở dưới',
        lambda d: [('3 đảo tròn', d['rounds'][0])] + rows(d, [('Khu giữa', 'middle'), ('Viền ngoài', 'rim'), ('Đường', 'road'), ('Vạch kẻ trắng', 'dash')]),
        'Xe trượt tuyết đi trên đường, hàng rào và toàn bộ đồ vật'),
    'map02_beach_resort': ('leaf5.json', 'hình chiếc lá, chia 5 đảo bởi các kênh nước', 'trong file, cuống lá ở dưới bên trái',
        lambda d: [(f'Đảo {k + 1}', h) for k, h in enumerate(d['zones'])],
        'Cano chạy quanh từng đảo theo kênh nước, và toàn bộ đồ vật'),
}
JSON, SHAPE, FACING, COLOURS, ALONG = MAPS[MAP]
Z5 = f'Docs/LevelData/LayoutDemo/{MAP}/{JSON}'

raw = open(GLB, 'rb').read()
jl = struct.unpack('<I', raw[12:16])[0]
g = json.loads(raw[20:20 + jl]); b0 = 20 + jl + 8
def view(i):
    v = g['bufferViews'][i]; o = b0 + v.get('byteOffset', 0); return raw[o:o + v['byteLength']]
def acc(i):
    a = g['accessors'][i]; n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}[a['type']]
    dt = {5126: np.float32, 5125: np.uint32, 5123: np.uint16}[a['componentType']]
    v = g['bufferViews'][a['bufferView']]; o = b0 + v.get('byteOffset', 0) + a.get('byteOffset', 0)
    return np.frombuffer(raw[o:o + a['count'] * n * np.dtype(dt).itemsize], dt).reshape(-1, n) if n > 1 else \
        np.frombuffer(raw[o:o + a['count'] * np.dtype(dt).itemsize], dt)
tex = cv2.imdecode(np.frombuffer(view(g['images'][0]['bufferView']), np.uint8), cv2.IMREAD_COLOR)
H, W = tex.shape[:2]

# The island in the picture: the model's top faces drawn in texture space.
mask = np.zeros((H, W), np.uint8)
for mesh in g['meshes']:                                  # every island (a map may have several)
    for p in mesh['primitives']:
        pos, uv, idx = acc(p['attributes']['POSITION']), acc(p['attributes']['TEXCOORD_0']), acc(p['indices']).reshape(-1, 3)
        for t in idx:
            if (pos[t, 1] > -.01).all():                   # the top (y = 0), not the sides
                cv2.fillPoly(mask, [np.round(uv[t] * (W, H) * 8).astype(np.int32)], 255, cv2.LINE_8, 3)
z5 = json.load(open(Z5, encoding='utf-8'))
mpp = z5.get('mpp_texture', z5.get('mpp'))
table = COLOURS(z5)
# Parts sharing one colour (the beach's islands 2 and 3) are one row: "Đảo 2, 3".
merged = {}
for label, h in table:
    if h in merged:
        word, nums = merged[h].rsplit(' ', 1)
        merged[h] = f'{word} {nums}, {label.rsplit(" ", 1)[1]}' if label.rsplit(' ', 1)[0] == word else merged[h] + ', ' + label
    else: merged[h] = label
table = [(label, h) for h, label in merged.items()]

os.makedirs(OUT, exist_ok=True)
cv2.imwrite(f'{OUT}/nen_map{NN}_2048.png', tex)
cv2.imwrite(f'{OUT}/nen_map{NN}_vung_dao.png', mask)
shutil.copy(GLB, f'{OUT}/background_no_wall_{NN}.glb')

# Guide: the picture faded, a grid every 10 m (stronger every 50 m), the island outline, zone names and colours.
guide = cv2.addWeighted(tex, .55, np.full_like(tex, 255), .45, 0)
cxp, cyp = W / 2, H / 2
for k in range(-30, 31):
    for horiz in (0, 1):
        q = int(round((cyp if horiz else cxp) + k * 10 / mpp))
        if not 0 <= q < W: continue
        col, th = ((90, 90, 90), 2) if k % 5 == 0 else ((170, 170, 170), 1)
        if horiz: cv2.line(guide, (0, q), (W, q), col, th)
        else: cv2.line(guide, (q, 0), (q, H), col, th)
cs = cv2.findContours(mask, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0]
cv2.drawContours(guide, cs, -1, (0, 0, 220), 3)
def hexbgr(h): return np.array([int(h[5:7], 16), int(h[3:5], 16), int(h[1:3], 16)], float)
def ascii_(t):                                            # OpenCV draws no Vietnamese letters
    import unicodedata
    return ''.join(c for c in unicodedata.normalize('NFD', t.replace('Đ', 'D').replace('đ', 'd')) if not unicodedata.combining(c)).upper()
seen = set()
for label, h in table:
    if h in seen or label.startswith(('Đường', 'Mép', 'Vạch', 'Viền')): continue
    seen.add(h)
    m = ((np.linalg.norm(tex.astype(float) - hexbgr(h), axis=2) < 30) & (mask > 0)).astype(np.uint8)
    n, lab, st, _ = cv2.connectedComponentsWithStats(m, 8)
    for c in range(1, n):
        if st[c, cv2.CC_STAT_AREA] < 4000: continue
        dt = cv2.distanceTransform((lab == c).astype(np.uint8), cv2.DIST_L2, 5); y, x = np.unravel_index(int(dt.argmax()), dt.shape)
        txt = f'{ascii_(label)}  {h}'
        cv2.putText(guide, txt, (int(x) - 150, int(y)), cv2.FONT_HERSHEY_SIMPLEX, 1.1, (0, 0, 0), 5, cv2.LINE_AA)
        cv2.putText(guide, txt, (int(x) - 150, int(y)), cv2.FONT_HERSHEY_SIMPLEX, 1.1, (255, 255, 255), 2, cv2.LINE_AA)
x0, y0 = 60, H - 60
cv2.line(guide, (x0, y0), (x0 + int(50 / mpp), y0), (0, 0, 0), 8)
cv2.putText(guide, '50 m', (x0, y0 - 20), cv2.FONT_HERSHEY_SIMPLEX, 1.5, (0, 0, 0), 4, cv2.LINE_AA)
cv2.putText(guide, f'1 px = {mpp:.3f} m   luoi 10 m', (x0, 70), cv2.FONT_HERSHEY_SIMPLEX, 1.5, (0, 0, 0), 4, cv2.LINE_AA)
cv2.imwrite(f'{OUT}/huong_dan_luoi_met.png', guide)

colours = '\n'.join(f'| {label} | `{h}` |' for label, h in table)
roads = any(label == 'Đường' for label, _ in table)
thin = f"{3 * mpp:.2f}".replace(".", ",")
readme = f"""# Nền Map {NN}: file để vẽ lại

Nền của map là **một tấm ảnh nhìn từ trên xuống**, phủ lên mặt đảo {SHAPE}, cả tấm ảnh rộng khoảng {W * mpp:.0f} m × {H * mpp:.0f} m.

## Các file

| File | Dùng để |
|---|---|
| `nen_map{NN}_2048.png` | **Ảnh cần vẽ lại**, đúng như game đang dùng ({W}×{H}) |
| `huong_dan_luoi_met.png` | Ảnh tham khảo, không sửa file này. Lưới 10 m (đường đậm mỗi 50 m), viền đảo màu đỏ, tên và mã màu từng khu |
| `nen_map{NN}_vung_dao.png` | Vùng đảo: trắng là phần hiện trong game. Phần đen là nước{' (cả hồ ở giữa)' if MAP == 'map05_vuon_thu' else ' (cả các kênh giữa các đảo)' if MAP == 'map02_beach_resort' else ''}, không hiện, vẽ gì ở đó cũng được |
| `background_no_wall_{NN}.glb` | Model mặt đất có sẵn ảnh, mở bằng Blender để xem trong 3D. Chỉ dùng khi cần sửa hình dạng đảo |

## Quy tắc khi vẽ

1. **Giữ nguyên kích thước {W}×{H}. Không dời, không xoay, không đổi tỉ lệ ảnh.** 1 px = {mpp:.3f} m trên map.
2. **Không dời {'đường, viền đảo hay vạch kẻ' if roads else 'bờ đảo hay kênh nước'}.** {ALONG} được xếp theo đúng {'vị trí đường' if roads else 'bờ và kênh'}. Muốn dời thì báo trước để bên game xếp lại.
3. **Giữ mã màu {'của các khu và của đường' if roads else 'của các đảo'}.** Công cụ xếp đồ tìm khu và đường bằng đúng các màu này. Muốn đổi màu thì ghi lại mã màu mới, gửi kèm.

| Phần | Mã màu |
|---|---|
{colours}

   Có thể thêm hoa văn hoặc chi tiết nhỏ (cỏ, gạch, bóng, hoa) lên trên. Chỉ cần màu chủ đạo của {'mỗi khu và của đường' if roads else 'mỗi đảo'} vẫn là màu trong bảng.
4. Hướng của ảnh trong file có thể khác hướng nhìn trong game ({FACING}). Hoa văn thì vẽ bình thường. Nếu có **chữ, logo hoặc mũi tên** thì báo bên game kiểm tra hướng trước.
5. Lưu lại thành **PNG {W}×{H}**, giữ tên `nen_map{NN}_2048.png`, rồi gửi về.

## Để nét sắc và chuẩn trong game

Game không hiện ảnh này nguyên trạng. Nó chia ảnh thành các **mảng màu phẳng**, rồi vẽ lại mép giữa các mảng ở độ nét cao gấp 4 lần. Vì vậy:

- **Tô màu phẳng, mép gọn.** Mỗi phần ({'khu, đường, mép đường, vạch kẻ, hoa' if roads else 'đảo, hoa, bãi cát'}) chỉ dùng một màu. Không dùng gradient, không vẽ bóng mờ, không để nhiễu màu. Mép càng thẳng và gọn thì trong game càng sắc.
- **Các màu phải khác hẳn nhau.** Hai màu gần giống nhau sẽ bị gộp làm một, và đường ranh giữa chúng mất đi.
- **Nét mảnh rộng ít nhất 3 px (khoảng {thin} m).** Nét 1–2 px sẽ bị đứt hoặc mất.
{'- **Vạch kẻ trắng hiện rộng 0,9 m (khoảng 6 px), dài 3,5 m, cách nhau 2,6 m.** Muốn đổi thì giữ đều cho cả đường.' + chr(10) if roads else ''}- **Không thêm chi tiết nhỏ** như cỏ, sỏi, vân gạch. Game tự phủ vân hạt nhẹ lên trên.
- **Nên vẽ bằng vector** (Illustrator, Figma, Inkscape) rồi xuất PNG, không khử răng cưa quá mạnh. Gửi kèm file vector (`.svg` / `.ai`) nếu có. Bên game có thể xuất lại ở độ phân giải cao hơn khi cần.

## Bên game nhận lại thế nào

Ghép ảnh vào model mặt đất, dựng lại lớp nền sắc nét, kiểm tra trong game. Nếu đường, bờ hoặc màu khu đã đổi thì chạy lại bố cục.
"""
open(f'{OUT}/HUONG_DAN.md', 'w', encoding='utf-8').write(readme)
zp = OUT + '.zip'
with zipfile.ZipFile(zp, 'w', zipfile.ZIP_DEFLATED) as z:
    for fn in sorted(os.listdir(OUT)): z.write(os.path.join(OUT, fn), os.path.join(os.path.basename(OUT), fn))
print('written', OUT, 'and', zp, f'({os.path.getsize(zp) / 1e6:.1f} MB)')
