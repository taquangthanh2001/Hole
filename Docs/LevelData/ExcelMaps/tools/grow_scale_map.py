"""Grow some items in place and scale the whole map just enough that nothing overlaps (asked 2026-12-07).

The user's list (below, GROW by model): those items get bigger where they stand. Nothing is laid out again: every
position, route, shore point, spawn and ground strip is multiplied by one factor K (the map keeps its shape and look,
it only gets bigger: groundSize x K too), the smallest K (step 0.01) for which a grown item

  - stays as clear of every other item as before (scaled by K), at least up to GAP metres,
  - stays as clear of the car / sled / boat / train lanes as before, at least up to LANE metres,
  - stays as clear of the shore as before, at least up to GAP metres.

Kept together: the pieces of a pile and of a stack (their offsets do not change), and a row of grown items of one
model standing side by side (the row grows by the item's factor round its middle, so it stays a row).

Usage: python grow_scale_map.py <map folder> [--k K]   (reads unity_level_before_grow.json, made from
unity_level.json on the first run; writes unity_level.json and Temp/grow_<map>.png)
"""
import argparse, json, math, os, re, shutil, sys
import numpy as np
from shapely.geometry import Polygon, LineString, Point
from shapely.strtree import STRtree
from shapely import affinity

GROW = {
    'bumper_car_10': 1.2,            # Xe điện đụng
    'game_booth_10': 1.3,            # Quầy trò chơi
    'carousel_10': 1.5,              # Đu quay ngựa gỗ (level 7)
    'carousel_whole_10': 1.5,        # Đu quay ngựa gỗ (the big one)
    'ferris_wheel_10': 1.3,          # Vòng quay khổng lồ
    'lifeguard_tower_02': 1.2,       # Chòi cứu hộ
    'resort_hotel_02': 1.3,          # Khách sạn nghỉ dưỡng
    'zebra_05': 1.3,                 # Ngựa vằn
    'elephant_05': 2.0,              # Voi
    'animal_feed_cart_05': 1.5,      # Xe đẩy bán đồ ăn cho thú
    'zoo_safari_center_05': 1.3,        # Nhà điều hành safari
    'snowman_08': 1.3,               # Người tuyết
    'santa_sled_08': 1.2,            # Xe trượt tuyết gỗ
    'snow_pine_tree_08': 1.2,        # Cây thông phủ tuyết
    'winter_market_stall_08': 1.3,   # Quầy chợ mùa đông
    'knight_statue_09': 1.2,         # Tượng hiệp sĩ
    'castle_watchtower_09': 1.4,     # Tháp canh lâu đài
    'stone_fountain_09': 1.4,        # Bồn phun nước
    'fairytale_castle_09': 1.3,      # Lâu đài cổ tích
    'winter_town_hall_08': 1.2,      # Tòa nhà chính tuyết
}
GAP, LANE, SHORE = .3, 2.0, .3
GROUND_CELL = 2.5                    # GeneratedLevelImporter.GroundCell
MAX_STRIP = 200.0                # MapRuntime.BuildWalkGrid skips renderers 300 m or more across
LAYOUTS = {'map10_cong_vien_giai_tri': 'layout_park_zones5.py', 'map02_beach_resort': 'layout_beach_leaf5.py',
           'map05_vuon_thu': 'layout_zoo_ring5.py', 'map08_thi_tran_mua_dong': 'layout_winter3.py',
           'map09_lau_dai_co_tich': 'layout_castle_star5.py'}
HERE = os.path.dirname(os.path.abspath(__file__))


def layout_items(map_name):
    """ITEMS of the map's layout script: (prefab, SIZE) -> FOOT (length, width in metres)."""
    src = open(os.path.join(HERE, LAYOUTS[map_name]), encoding='utf-8').read()
    block = re.search(r'^ITEMS = \{.*?^\}', src, re.S | re.M).group(0)
    env = {}
    exec('def foot(L, ratio): return (L, round(L * ratio, 2))\n'
         'def scaled(foot_at, at_len, new_len): return (round(foot_at[0] * new_len / at_len, 2), round(foot_at[1] * new_len / at_len, 2))\n'
         + block, env)
    return {(v[0], round(v[3], 2)): v[4] for v in env['ITEMS'].values()}


def rect(x, z, L, W, yaw):
    t = math.radians(yaw); ux, uz = math.cos(t), math.sin(t); vx, vz = -uz, ux
    return Polygon([(x + sx * ux * L / 2 + sy * vx * W / 2, z + sx * uz * L / 2 + sy * vz * W / 2)
                    for sx, sy in ((1, 1), (1, -1), (-1, -1), (-1, 1))])


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('map'); ap.add_argument('--k', type=float, default=0.0)
    a = ap.parse_args()
    folder = os.path.join('Docs/LevelData/LayoutDemo', a.map, 'A_Natural')
    out_path = os.path.join(folder, 'unity_level.json')
    base_path = os.path.join(folder, 'unity_level_before_grow.json')
    if not os.path.exists(base_path): shutil.copy(out_path, base_path)
    d = json.load(open(base_path, encoding='utf-8'))
    feet = layout_items(a.map)
    items = d['items']
    n = len(items)
    xy = np.array([[it['x'], it['z']] for it in items])
    g = np.array([GROW.get(it['prefabId'], 1.0) for it in items])
    fence = np.array([it['prefabId'].startswith('wall_') for it in items])
    rider = np.array([it.get('route', 0) > 0 for it in items])

    # Footprints before (metres).
    fdir = {}
    fidx = np.where(fence)[0]
    for i in fidx:            # a fence piece lies along the line through its two nearest fence neighbours
        dd = np.hypot(*(xy[fidx] - xy[i]).T); nb = fidx[np.argsort(dd)[1:3]]
        v = xy[nb[1]] - xy[nb[0]] if len(nb) == 2 else np.array([1.0, 0.0])
        fdir[i] = math.degrees(math.atan2(v[1], v[0]))
    dims = []
    for i, it in enumerate(items):
        if fence[i]: dims.append((it['length'], max(it['width'], .3), fdir[i])); continue
        if it.get('kind') == 'round' and it.get('radius', 0) > 0: dims.append((it['radius'] * 2, it['radius'] * 2, None)); continue
        f = feet.get((it['prefabId'], round(it['length'], 2)))
        L, W = f if f else (it['length'], it['width'])
        dims.append((L, W, it['yaw']))
    def shape(i, x, z, s):
        L, W, yaw = dims[i]
        if yaw is None: return Point(x, z).buffer(L * s / 2, 16)
        return rect(x, z, L * s, W * s, yaw)
    before = [shape(i, *xy[i], 1.0) for i in range(n)]

    # Groups that move as one: piles, stacks (same spot), rows of one grown model standing side by side.
    parent = list(range(n))
    def find(i):
        while parent[i] != i: parent[i] = parent[parent[i]]; i = parent[i]
        return i
    def union(i, j): parent[find(i)] = find(j)
    piles = {}
    for i, it in enumerate(items):
        if it.get('pile', 0) > 0: piles.setdefault(it['pile'], []).append(i)
    for m in piles.values():
        for j in m[1:]: union(m[0], j)
    spot = {}
    for i in range(n):
        if fence[i] or rider[i]: continue
        spot.setdefault((round(xy[i][0], 1), round(xy[i][1], 1)), []).append(i)
    for m in spot.values():
        for j in m[1:]: union(m[0], j)
    tree0 = STRtree(before)
    for i in np.where((g > 1) & ~rider)[0]:
        for j in tree0.query(before[i].buffer(.8)):
            if j != i and not rider[j] and items[j]['prefabId'] == items[i]['prefabId'] and before[i].distance(before[j]) < .8:
                union(i, j)
    groups = {}
    for i in range(n): groups.setdefault(find(i), []).append(i)
    gid = np.array([find(i) for i in range(n)])
    gcen = {r: xy[m].mean(0) for r, m in groups.items()}
    gs = {r: max(g[m]) if all(g[j] > 1 for j in m) else 1.0 for r, m in groups.items()}   # rows of grown items spread with them

    lanes = [np.c_[r['x'], r['z']] for r in d.get('routes', [])]
    if d.get('finaleTrain') and d['finaleTrain'].get('x'): lanes.append(np.c_[d['finaleTrain']['x'], d['finaleTrain']['z']])
    lane_lines = [LineString(np.vstack([p, p[:1]])) for p in lanes if len(p) > 1]
    shore = Polygon(np.c_[d['boundaryX'], d['boundaryZ']]).buffer(0)
    grown = [i for i in range(n) if g[i] > 1]

    def place(k):
        new = np.empty_like(xy)
        for i in range(n):
            r = gid[i]
            new[i] = gcen[r] * k + (xy[i] - gcen[r]) * (gs[r] if len(groups[r]) > 1 else 1.0)
            if fence[i] or rider[i]: new[i] = xy[i] * k
        return new

    def check(k, report=False):
        new = place(k)
        after = [shape(i, *new[i], (k if fence[i] else g[i])) for i in range(n)]
        tree = STRtree(after)
        bad = []
        for i in grown:
            for j in tree.query(after[i].buffer(GAP + .01)):
                if j == i or gid[j] == gid[i] or (rider[i] and rider[j]): continue
                d0 = before[i].distance(before[j])
                if d0 <= 0: continue
                if after[i].distance(after[j]) < min(d0 * k, GAP) - 1e-3: bad.append(('item', i, j)); break
            if not rider[i]:
                for L0 in lane_lines:
                    d0 = L0.distance(before[i])
                    if d0 <= 0: continue
                    if affinity.scale(L0, k, k, origin=(0, 0)).distance(after[i]) < min(d0 * k, LANE) - 1e-3: bad.append(('lane', i, None)); break
            if shore.contains(before[i]):
                d0 = shore.exterior.distance(before[i])
                sk = affinity.scale(shore, k, k, origin=(0, 0))
                if not sk.contains(after[i]) or sk.exterior.distance(after[i]) < min(d0 * k, SHORE) - 1e-3: bad.append(('shore', i, None))
            if bad and not report: return bad
        return bad

    if a.k: K = a.k
    else:
        K = 1.0
        while K < 3.0:
            if not check(K): break
            K = round(K + .01, 2)
    bad = check(K, report=True)
    print(f'{a.map}: K {K:.2f}, grown items {len(grown)}, problems left {len(bad)}')
    for b in bad[:10]:
        it = items[b[1]]; o = items[b[2]]['prefabId'] if b[2] is not None else ''
        print('  ', b[0], it['prefabId'], it['x'], it['z'], o)

    # Write: every world position x K, the grown items' sizes x their factor, fences x K along the shore.
    new = place(K)
    out = json.loads(json.dumps(d))
    for i, it in enumerate(out['items']):
        it['x'], it['z'] = round(float(new[i][0]), 2), round(float(new[i][1]), 2)
        if fence[i]: it['length'] = round(it['length'] * K, 2)
        elif g[i] > 1:
            it['length'] = round(it['length'] * g[i], 2); it['width'] = round(it['width'] * g[i], 2)
            if it.get('radius'): it['radius'] = round(it['radius'] * g[i], 2)
    for key in ('boundaryX', 'boundaryZ', 'botX', 'botZ'):
        out[key] = [round(v * K, 2) for v in d[key]]
    out['spawnX'], out['spawnZ'] = d['spawnX'] * K, d['spawnZ'] * K
    for r in out.get('routes', []): r['x'] = [round(v * K, 2) for v in r['x']]; r['z'] = [round(v * K, 2) for v in r['z']]
    if out.get('finaleTrain') and out['finaleTrain'].get('x'):
        out['finaleTrain']['x'] = [round(v * K, 2) for v in d['finaleTrain']['x']]
        out['finaleTrain']['z'] = [round(v * K, 2) for v in d['finaleTrain']['z']]
    for key in ('wallX', 'wallZ'): out[key] = [round(v * K, 2) for v in d.get(key, [])]
    out['wallLength'] = [round(v * K, 2) for v in d.get('wallLength', [])]
    out['groundSize'] = round(d['groundSize'] * K, 3)
    # Ground strips: rows GROUND_CELL apart again, each a copy of the nearest old row, stretched by K.
    rows = {}
    for z, x0, x1, kd in zip(d['tileZ'], d['tileX0'], d['tileX1'], d['tileKind']): rows.setdefault(z, []).append((x0, x1, kd))
    zs = np.array(sorted(rows))
    tz, t0, t1, tk = [], [], [], []
    z = zs[0] * K
    while z <= zs[-1] * K + 1e-6:
        src = zs[np.argmin(abs(zs - z / K))]
        for x0, x1, kd in rows[src]:
            # MapRuntime's walk grid skips ground pieces 300 m or more across: long runs go in shorter pieces.
            parts = max(1, math.ceil((x1 - x0) * K / MAX_STRIP))
            for p in range(parts):
                a0, a1 = x0 * K + (x1 - x0) * K * p / parts, x0 * K + (x1 - x0) * K * (p + 1) / parts
                tz.append(round(z, 3)); t0.append(round(a0, 3)); t1.append(round(a1, 3)); tk.append(kd)
        z += GROUND_CELL
    out['tileZ'], out['tileX0'], out['tileX1'], out['tileKind'] = tz, t0, t1, tk
    json.dump(out, open(out_path, 'w', encoding='utf-8'), ensure_ascii=False)
    print(f'written {out_path}: groundSize {d["groundSize"]} -> {out["groundSize"]}, strips {len(d["tileZ"])} -> {len(tz)}')


if __name__ == '__main__':
    main()
