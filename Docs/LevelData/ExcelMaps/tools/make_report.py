# -*- coding: utf-8 -*-
"""Turns report.json of generate_maps.py into ValidationReport.md and an overview sheet of the top-down layouts."""
import json, os, sys
from PIL import Image, ImageDraw, ImageFont

out = sys.argv[1]
data = json.load(open(os.path.join(out, 'report.json'), encoding='utf-8'))
BIGGEST = 165071
md = ['# Báo cáo kiểm tra Map 1–10 (số lượng Excel được khóa)', '',
      'Mỗi map được thử đúng diện tích trong Excel trước, sau đó tìm diện tích nhỏ nhất xếp vừa đúng số item. '
      'Diện tích tìm được chỉ là đề xuất, không thay đổi Excel. Vị trí item nằm trong `placements.json` và `placements.csv` của từng biến thể. Chưa dựng scene Unity nào.', '']
if data['notes']: md += ['**Ghi chú dữ liệu:** ' + '; '.join(data['notes']), '']
md += ['## Tổng hợp', '', '| Map | Theme | Diện tích Excel (m²) | Nhỏ nhất xếp vừa (m²) | So với map lớn nhất hiện có | Tổng item | Tam giác nếu dùng ngân sách model | Kết quả | Lý do |', '|---|---|---|---|---|---|---|---|---|']
for m in data['maps']:
    areas = [v['area'] for v in m['variants'] if v['area']]
    low = min(areas) if areas else None
    md.append(f"| {m['id']} | {m['theme']} | {m['excel_area']:,} | {low:,} | {low / BIGGEST:.1f} lần | {m['total']} | {m['tris'] / 1e6:.1f} triệu | {'ĐẠT' if m['pass'] else 'KHÔNG ĐẠT'} | {'; '.join(m['reasons'])} |" if low else f"| {m['id']} | {m['theme']} | {m['excel_area']:,} | không tìm được | | {m['total']} | | KHÔNG ĐẠT | {'; '.join(m['reasons'])} |")
for m in data['maps']:
    md += ['', f"## {m['id']} · {m['theme']}", '', f"- **Scene:** `{m['scene']}`; **tổng chân đế:** {m['footprint_m2']:,} m²; **số lượng L1–L8:** {', '.join(str(q) for q in m['qty'])}"]
    md.append('- **Mục tiêu:** ' + '; '.join(f"`{g['model']}` cần {g['required']}, có {g['available']} ({'đủ' if g['ok'] else 'THIẾU ' + str(g['required'] - (g['available'] or 0))})" for g in m['goals']))
    g60, ga = m['growth_60'], m['growth_all']
    md.append(f"- **Tiến trình, GrowthCost 3:** ăn 60% mỗi loại thì {'kẹt ở cỡ ' + str(g60['level']) + ' trước `' + g60['stuck_at'] + '`, còn ' + str(g60['uneatable']) + ' item chưa nuốt được' if g60['stuck_at'] else 'đạt cỡ ' + str(g60['level'])}; ăn hết thì {'kẹt ở cỡ ' + str(ga['level']) + ' trước `' + ga['stuck_at'] + '`' if ga['stuck_at'] else 'đạt cỡ ' + str(ga['level'])}")
    if m.get('cost_needed') is not None: md.append(f"- **GrowthCost cần để nuốt hết khi ăn 60%:** {m['cost_needed']:g}")
    if m['issues']: md.append('- **Dữ liệu cần sửa:** ' + '; '.join(m['issues']))
    md += ['', '| Biến thể | Hình | Diện tích (m²) | Khung (m) | Item đặt/yêu cầu | Va chạm | Ngoài biên | Vật lớn trên đường | Đường nối | Spawn | Đi được | Chạy lại giống hệt | Vị trí |', '|---|---|---|---|---|---|---|---|---|---|---|---|---|']
    for v in m['variants']:
        r = v['validation']
        if not r:
            md.append(f"| {v['variant']} | {v['shape']} | | | | | | | | | | | không xếp được: {v['excel_area_reason']} |"); continue
        md.append(f"| {v['variant']} | {v['shape']} | {v['area']:,} | {v['width']} x {v['depth']} | {r['total_actual']}/{r['total_required']} | {r['collisions']} | {r['outside']} | {r['on_road_big']} | {'đạt' if r['route_ok'] else 'không'} | {'đạt' if r['spawn_ok'] else 'không'} | {r['walkable_ratio']:.0%} | {'có' if v['reproducible'] else ('chưa thử' if v['reproducible'] is None else 'KHÔNG')} | {'đạt' if r['geometry_ok'] else 'không'} |")
    md += ['', '| Item | Level | Yêu cầu | Đã đặt | Chênh |', '|---|---|---|---|---|']
    md += [f"| `{c['model']}` | {c['level']} | {c['required']} | {c['actual']} | {c['diff']} |" for c in (m['variants'][0]['validation'] or {'counts': []})['counts']]
with open(os.path.join(out, 'ValidationReport.md'), 'w', encoding='utf-8') as f: f.write('\n'.join(md) + '\n')

# Overview: one row per map, one column per variant.
T = 420; variants = ['A_Balanced', 'B_Dense', 'C_Organic']
maps = data['maps']
sheet = Image.new('RGB', (T * 3, T * len(maps)), (30, 30, 30)); d = ImageDraw.Draw(sheet)
try: font = ImageFont.truetype('arial.ttf', 18)
except OSError: font = ImageFont.load_default()
for r, m in enumerate(maps):
    for c, v in enumerate(variants):
        path = os.path.join(out, f"map{int(m['id'].split()[1]):02d}_{m['slug']}", v, 'topdown.png')
        if not os.path.exists(path): continue
        sheet.paste(Image.open(path).resize((T, T), Image.LANCZOS), (c * T, r * T))
        info = next(x for x in m['variants'] if x['variant'] == v)
        label = f"{m['id']} {v[0]} {info['shape']} {info['area'] or 0:,} m2"
        d.rectangle((c * T + 3, r * T + 3, c * T + 330, r * T + 27), fill=(0, 0, 0)); d.text((c * T + 7, r * T + 5), label, fill=(255, 255, 255), font=font)
sheet.save(os.path.join(out, 'overview_topdown.png'))
print('report written')
