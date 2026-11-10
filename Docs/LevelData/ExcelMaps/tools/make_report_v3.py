# -*- coding: utf-8 -*-
"""LayoutReport.md, the three image prompts per map and an overview sheet, from report.json of generate_v3.py."""
import json, os, sys
from PIL import Image, ImageDraw, ImageFont

out = sys.argv[1]
data = json.load(open(os.path.join(out, 'report.json'), encoding='utf-8'))
themes = {t['n']: t for t in json.load(open('Docs/LevelData/NewThemes/themes_rebuilt_map01-10.json', encoding='utf-8'))}
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from generate_v3 import MAPS
STYLE = ('GLOSSY TOY CASUAL 3D: stylized low-to-mid-poly models, rounded beveled shapes, soft plastic-like materials, smooth gradients, bright cohesive palette, clear silhouettes, toy-like proportions, '
         'soft ambient light and subtle ambient occlusion, clean mobile rendering, no heavy specular or noise.')
SHAPES = {'L': 'an L shape', 'U': 'a U shape', 'crescent': 'a crescent', 'organic': 'an organic island', 'lobed': 'a multi-lobed landmass', 'oval': 'an oval', 'circle': 'a near circle',
          'rounded_rect': 'an asymmetric rounded platform', 'poly': 'an irregular polygon'}
os.makedirs(os.path.join(out, 'prompts'), exist_ok=True)
md = ['# Bố cục V3: khu chức năng cho Map 1–10', '', f"Nguồn: `{data['source']}` (số lượng và kích thước đã duyệt, không đổi). Ảnh AI chỉ để minh họa; số lượng và vị trí chính xác nằm trong `placements.json` và scene Unity.", '',
      '## Tổng hợp', '', '| Map | Theme | Biến thể | Hình | Diện tích (m²) | Nới đất | Dày / vừa / thoáng | Item | Va chạm | Đường nối | Spawn | Chạy lại giống hệt |', '|---|---|---|---|---|---|---|---|---|---|---|---|']
for m in data['maps']:
    for v in m['variants']:
        if not v['ok']: md.append(f"| {m['id']} | {m['theme']} | {v['variant']} | {v['shape']} | | | | KHÔNG XẾP ĐƯỢC: {v['reason']} | | | | |"); continue
        r = v['validation']; z = v['zones']
        md.append(f"| {m['id']} | {m['theme']} | {v['variant']} | {v['shape']} | {v['area']:,} | {'không' if not v['grew'] else f'x{1.1 ** v['grew']:.2f}'} | {z['dense']:.0%} / {z['moderate']:.0%} / {z['open']:.0%} | {r['total_actual']}/{r['total_required']} | {r['collisions']} | {'đạt' if r['route_ok'] else 'KHÔNG'} | {'đạt' if r['spawn_ok'] else 'KHÔNG'} | {'có' if v['reproducible'] else 'KHÔNG'} |")
for m in data['maps']:
    n = int(m['id'].split()[1]); conf = MAPS[n]; t = themes[n]; slug = m['slug']
    v = next((x for x in m['variants'] if x['ok']), None)
    md += ['', f"## {m['id']} · {m['theme']}", '']
    if not v: md.append('Không xếp được biến thể nào.'); continue
    lay = json.load(open(os.path.join(out, f'map{n:02d}_{slug}', v['variant'], 'layout.json'), encoding='utf-8'))
    md.append(f"**Bố cục ({v['variant']}):** {SHAPES[v['shape']].replace('an ', '').replace('a ', '')}, khung {v['width']} x {v['depth']} m. Người chơi bắt đầu ở **{lay['regions'][0]['name']}**; điểm nhấn chính ở **{lay['regions'][-1]['name']}**. Đường: {conf['surface']}, đường chính 14 m, nhánh 10 m, có một vòng để không có ngõ cụt.")
    md += ['', '**Điểm nhấn:** ' + '; '.join(f"{l['rank']}: `{l['model']}` ở {l['district']}" for l in lay['landmarks']), '',
           '| Khu | Vai trò | ' + ' | '.join(f'L{i}' for i in range(1, 9)) + ' | Tổng |', '|---|---|' + '---|' * 9]
    models = [c['model'] for c in sorted(v['validation']['counts'], key=lambda c: c['level'])]
    for reg in lay['regions']:
        row = [reg['items'].get(mm, 0) for mm in models]
        md.append(f"| {reg['name']} | {reg['role']} | " + ' | '.join(str(x) for x in row) + f" | {sum(row)} |")
    md.append('| **Tổng** | | ' + ' | '.join(str(c['actual']) for c in sorted(v['validation']['counts'], key=lambda c: c['level'])) + f" | {v['validation']['total_actual']} |")
    md += ['', '**Seed:** ' + ', '.join(f"{k} {s}" for k, s in v['seeds'].items()), '']
    issues = []
    if m['issues']: issues += m['issues']
    if any(x['ok'] and x['grew'] for x in m['variants']): issues.append('phải nới đất so với Excel ở ít nhất một biến thể')
    issues.append('chưa có model thật, scene dùng khối giữ chỗ; vật di chuyển đang đứng yên; thời gian và mục tiêu trong game chưa đọc từ Excel')
    md.append('**Còn lại:** ' + '; '.join(issues))
    regs = '; '.join(f"{r['name']} ({r['role']})" for r in lay['regions'])
    items = '\n'.join(f"{c['level']}. {c['model'].rsplit('_', 1)[0].replace('_', ' ')}: {c['actual']}" for c in sorted(v['validation']['counts'], key=lambda c: c['level']))
    common = f"Theme \"{t['en']}\". Ground: {t['ground']}. Paths: {conf['surface']}. Architecture: {t['arch']}. Palette: {t['palette_en']}."
    prompts = {
        'overview': f"$imagegen Create one wide 16:9 concept illustration of a full level for a casual mobile 3D hole-swallowing game. The first attached image is the exact top-down plan: keep its silhouette ({SHAPES[v['shape']]}), its district colours, its road network and the positions of its large blocks. The second attached image is the exact look of the eight objects: use those designs, do not redesign them. The third image shows the rendering style. {STYLE}\n\n{common}\n\nDISTRICTS: {regs}. Landmark: {t['landmark_en']} in the last district, a smaller twin in the district beside it. Objects form purposeful groups (rows along roads, aligned blocks, clusters), with open plazas and dense reward clusters alternating.\n\nOBJECT COUNTS in the plan (an illustration need not match exactly):\n{items}\n\nCAMERA: high aerial three-quarter view, 60 to 70 degrees down, entire map visible.\n\nDo NOT include: HUD, UI, text, labels, logos, a player character, an oversized hole, disconnected land, unrelated objects, photorealism.\n",
        'topdown': f"$imagegen Create one true orthographic top-down (90 degrees) layout render of a casual mobile game level, matching the attached top-down plan exactly in shape, district colours, roads and block positions. Show terrain footprint, district organisation, the path network and the clusters of objects as small toy models seen from directly above. {STYLE} {common} No text, labels or UI.\n",
        'gameplay': f"$imagegen Create one portrait 9:16 gameplay-camera view of a casual mobile 3D hole-swallowing game: camera about 49 degrees down, close behind a small round black hole with a bright rim at the start area of {lay['regions'][0]['name']}. Use the attached object sheet for the exact object designs and correct relative scale. {STYLE} {common} The start area has many small objects nearby, a road, and medium objects further away. No HUD, text or UI.\n",
    }
    for key, text in prompts.items(): open(os.path.join(out, 'prompts', f'{key}{n:02d}_{slug}.txt'), 'w', encoding='utf-8').write(text)
with open(os.path.join(out, 'LayoutReport.md'), 'w', encoding='utf-8') as f: f.write('\n'.join(md) + '\n')

T = 420; variants = ['A_Natural', 'B_Clustered', 'C_Organic']; maps = data['maps']
sheet = Image.new('RGB', (T * 3, T * len(maps)), (30, 30, 30)); d = ImageDraw.Draw(sheet)
try: font = ImageFont.truetype('arial.ttf', 18)
except OSError: font = ImageFont.load_default()
for r, m in enumerate(maps):
    for c, vn in enumerate(variants):
        p = os.path.join(out, f"map{int(m['id'].split()[1]):02d}_{m['slug']}", vn, 'topdown.png')
        if not os.path.exists(p): continue
        sheet.paste(Image.open(p).resize((T, T), Image.LANCZOS), (c * T, r * T))
        d.rectangle((c * T + 3, r * T + 3, c * T + 300, r * T + 27), fill=(0, 0, 0)); d.text((c * T + 7, r * T + 5), f"{m['id']} {vn}", fill=(255, 255, 255), font=font)
sheet.save(os.path.join(out, 'overview_topdown.png'))
print('report written')
