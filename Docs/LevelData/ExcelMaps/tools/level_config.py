# -*- coding: utf-8 -*-
"""One map's row of LevelConfig_800item_v2.xlsx (v3 layout, 2026-11-12), read by column titles, not positions.

Map folders: map02_beach_resort is "Map 2"; map02a_beach_resort is "Map 2a", a second island of the same theme that
uses the models of map02_beach_resort (only its ground is its own).

Item levels are hole sizes (1, 2, 3, 4, 6, 8, 10, 15 ...); "1.1" and "1.2" are two kinds of level-1 item. The layout
places items by tier: the rank of the level (1..8), so its rules (L8 landmarks, L7 rows...) keep working whatever
numbers the Excel uses. The 1.2 kind (people) is tier 1 too and is placed by its own rule.

    import level_config as lc; cfg = lc.load('map02a_beach_resort')
"""
import os
import re
import openpyxl

# LEVEL_XLSX picks another workbook (the Sheet-5 test level: Docs/LevelData/Test_Sheet5/LevelConfig_sheet5_test.xlsx).
XLSX = os.environ.get('LEVEL_XLSX', 'Docs/LevelData/LevelConfig_800item_v2.xlsx')
# Smallest shown size per tier (the size-1 hole must see what it eats); bigger items keep their Excel size.
MIN_SIZE = {1: 1.4, 2: 1.8, 3: 2.4, 4: 3.2, 5: 4.5, 6: 6.5, 7: 10.0, 8: 12.0}


def parse(folder):
    m = re.match(r'map(\d\d)([a-z]?)_(.+)$', folder)
    nn, suf, rest = m.group(1), m.group(2), m.group(3)
    return dict(folder=folder, nn=nn, suffix=suf, base=f'map{nn}_{rest}', map_id=f'Map {int(nn)}{suf}', tag=f'{nn}{suf}')


def label(v):
    """1.1 / '1,1' / 2 / 2.0 -> '1.1' / '2'."""
    if v is None: return ''
    s = str(v).strip().replace(',', '.')
    try:
        f = float(s); return str(int(f)) if f == int(f) else f'{f:g}'
    except ValueError:
        return s


def load(folder, xlsx=XLSX):
    p = parse(folder)
    wb = openpyxl.load_workbook(xlsx, data_only=True)
    ws = wb['Maps']
    head = [c.value for c in ws[4]]
    col = {str(h).strip(): i for i, h in enumerate(head) if h}
    level_cols = {label(re.sub(r'(?i)^item level\s*', '', str(h))): i for i, h in enumerate(head) if h and re.match(r'(?i)^item level', str(h))}
    row = next((r for r in ws.iter_rows(min_row=5, values_only=True) if r[0] and str(r[0]).strip().lower() == p['map_id'].lower()), None)
    if row is None: raise SystemExit(f'{p["map_id"]} is not in the Maps sheet')
    def val(title, default=None):
        i = next((i for t, i in col.items() if t.lower().startswith(title.lower())), None)
        return row[i] if i is not None and row[i] is not None else default
    items = []
    for r in wb['Items'].iter_rows(min_row=5, values_only=True):
        if not r[0] or not str(r[0]).endswith('_' + p['nn']): continue
        lab = label(r[2]); cnt = row[level_cols[lab]] if lab in level_cols else None
        items.append(dict(name=str(r[0]).strip(), label=lab, level=int(float(lab)), size=float(str(r[3]).replace(',', '.')),
                          type=r[4], moves=str(r[5] or '').strip().lower() in ('có', 'co', 'yes'), count=int(cnt or 0)))
    # Tier: rank of the level among this map's levels; the people (x.2) share their level's tier.
    levels = sorted({it['level'] for it in items})
    for it in items:
        it['tier'] = levels.index(it['level']) + 1
        it['extra'] = it['label'] != str(it['level']) and not it['label'].endswith('.1')   # 1.2: the second kind of a level
    items.sort(key=lambda it: (it['level'], it['label']))
    cfg = dict(p, theme=row[1], scene=row[2] or ('L_' + p['map_id'].replace(' ', '')), time=float(val('Thời gian', 120)),
               bots=int(val('Số bot', 4)), skill=float(val('Độ khó', .3)), coins=int(val('Xu', 50)), items=items,
               area=val('Diện tích'), shape=None)
    kv = wb['Khu vực']
    for r in kv.iter_rows(min_row=5, values_only=True):
        if r[0] and str(r[0]).strip().lower() == p['map_id'].lower():
            cfg.update(shape=r[2], roads=r[3], zones=[z for z in r[4:8] if z], landmark=r[8], prompt=r[10]); break
    return cfg


def shown_sizes(items):
    """Excel size raised to the tier's minimum and at least 15% over the tier below (as the layouts have always done)."""
    out, prev = {}, 0.0
    for it in sorted(items, key=lambda it: (it['tier'], it['extra'], it['size'])):
        base_prev = prev
        s = max(it['size'], MIN_SIZE[min(it['tier'], 8)], base_prev * 1.15 if not it['extra'] else 0)
        out[it['name']] = s
        if not it['extra']: prev = s
    return out


if __name__ == '__main__':
    import sys, json
    sys.stdout.reconfigure(encoding='utf-8')
    c = load(sys.argv[1]); s = shown_sizes(c['items'])
    print(json.dumps({k: v for k, v in c.items() if k != 'items'}, ensure_ascii=False))
    for it in c['items']: print(f"  {it['label']:>4} L{it['level']:<2} tier {it['tier']} {it['name']:<24} x{it['count']:<4} {it['size']} m -> {s[it['name']]:.2f} m {'(moves)' if it['moves'] else ''}")
