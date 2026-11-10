# -*- coding: utf-8 -*-
"""Functional-district layouts (master prompt V3). Item counts and sizes come from the workbook and are never changed.

Each map has its own districts, road network, landmarks and placement style per item level; every placement is checked and saved with its seed.

    python generate_v3.py --source Docs/LevelData/LevelConfig_800item.xlsx --out Docs/LevelData/LayoutV3
"""
import argparse, hashlib, importlib.util, json, math, os, random, sys, time
import numpy as np
from PIL import Image, ImageDraw, ImageFont

spec = importlib.util.spec_from_file_location('gen', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'generate_maps.py'))
gen = importlib.util.module_from_spec(spec); spec.loader.exec_module(gen)

# District: (name, role, weight per item level 1-8). The first is where the player starts, the last holds the main landmark.
# Styles per level: cluster, scatter, road (lined along a road), grid (aligned blocks), ring (around the district centre).
MAPS = {
    1: dict(shapes=['L', 'rounded_rect', 'poly'], road=(95, 95, 102), base=(150, 152, 158), surface='asphalt roads with lane markings',
            styles=['cluster', 'road', 'road', 'cluster', 'grid', 'road', 'grid', 'landmark'],
            districts=[('Đường logistics', 'cổng vào, đường vận chuyển', [4, 5, 3, 1, 0, 2, 0, 0]), ('Khu bốc dỡ', 'xe nâng và xe tải chờ hàng', [3, 1, 1, 5, 1, 3, 0, 0]), ('Bãi container', 'container xếp theo khối', [1, 1, 0, 2, 8, 2, 0, 0]),
                       ('Khu nhà kho', 'nhà kho xếp thành dãy', [1, 1, 2, 1, 1, 1, 8, 0]), ('Tổ hợp nhà máy', 'nhà máy chính', [1, 1, 2, 1, 0, 1, 2, 2])]),
    2: dict(shapes=['crescent', 'crescent', 'organic'], road=(226, 205, 160), base=(240, 222, 170), surface='pale sandy paths',
            styles=['cluster', 'cluster', 'cluster', 'cluster', 'road', 'scatter', 'road', 'landmark'],
            districts=[('Bãi tắm', 'ghế nằm, vỏ sò, bóng', [5, 5, 5, 1, 0, 1, 0, 0]), ('Khu đồ chơi biển', 'thuyền chuối và trò nước', [3, 3, 2, 4, 1, 1, 0, 0]), ('Bến thuyền', 'ca nô ven đường bến', [2, 1, 1, 4, 8, 1, 0, 0]),
                       ('Phố ven biển', 'quán cà phê dọc đường', [1, 2, 2, 1, 1, 2, 8, 0]), ('Khu khách sạn', 'khách sạn nghỉ dưỡng', [1, 1, 1, 0, 0, 1, 2, 2])]),
    3: dict(shapes=['organic', 'lobed', 'poly'], road=(186, 170, 190), base=(150, 135, 165), surface='pale volcanic stone paths',
            styles=['cluster', 'cluster', 'scatter', 'scatter', 'cluster', 'ring', 'ring', 'landmark'],
            districts=[('Bãi tro', 'tinh thể, gỗ cháy', [5, 4, 5, 1, 1, 0, 0, 0]), ('Mỏ pha lê', 'cụm tinh thể và đá', [4, 3, 1, 3, 0, 1, 0, 0]), ('Đá dung nham', 'tảng đá lớn', [1, 4, 2, 6, 1, 1, 0, 0]),
                       ('Làng bộ lạc', 'tháp canh quây thành làng', [1, 1, 2, 1, 6, 6, 1, 0]), ('Đền tế lửa', 'đền quây quanh sân', [1, 1, 1, 1, 2, 2, 7, 1]), ('Pháo đài', 'pháo đài chính', [1, 0, 1, 1, 1, 3, 2, 1])]),
    4: dict(shapes=['lobed', 'organic', 'lobed'], road=(226, 205, 150), base=(165, 215, 110), surface='winding forest trails',
            styles=['cluster', 'cluster', 'scatter', 'scatter', 'scatter', 'cluster', 'cluster', 'landmark'],
            districts=[('Đồng nấm', 'nấm nhỏ, hoa', [6, 4, 3, 1, 0, 0, 0, 0]), ('Rừng phép', 'cây cổ tích, bò sát', [2, 2, 3, 8, 3, 1, 0, 0]), ('Làng nấm', 'nhà nấm thành xóm', [1, 1, 1, 1, 1, 8, 2, 0]),
                       ('Lùm nấm lớn', 'nhà gỗ và lùm nấm', [2, 1, 1, 2, 4, 2, 6, 1]), ('Khu lâu đài', 'lâu đài nấm', [1, 1, 1, 1, 1, 1, 3, 1])]),
    5: dict(shapes=['oval', 'rounded_rect', 'lobed'], road=(235, 216, 170), base=(165, 215, 110), surface='pale visitor walkways',
            styles=['cluster', 'cluster', 'cluster', 'cluster', 'cluster', 'road', 'cluster', 'landmark'],
            districts=[('Cổng vườn', 'cổng và xe bán đồ ăn', [6, 4, 0, 0, 0, 3, 1, 0]), ('Chuồng thú nhỏ', 'rùa và xô thức ăn', [3, 8, 1, 0, 0, 2, 2, 0]), ('Đầm chim', 'hồng hạc', [1, 1, 9, 0, 0, 1, 1, 0]),
                       ('Thảo nguyên', 'ngựa vằn và voi', [1, 1, 0, 8, 8, 1, 3, 0]), ('Trung tâm vườn', 'nhà điều hành', [1, 1, 1, 1, 1, 3, 2, 2])]),
    6: dict(shapes=['rounded_rect', 'L', 'U'], road=(95, 95, 102), base=(160, 160, 168), surface='service roads with yellow lines',
            styles=['cluster', 'cluster', 'road', 'road', 'road', 'grid', 'grid', 'landmark'],
            districts=[('Bãi hành lý', 'vali, xe đẩy', [5, 6, 5, 1, 0, 0, 0, 0]), ('Khu xe mặt đất', 'xe kéo, xe buýt', [3, 1, 1, 7, 3, 2, 0, 0]), ('Sân đỗ dịch vụ', 'thang và xe phục vụ', [1, 1, 1, 2, 7, 7, 1, 0]),
                       ('Hạ tầng tháp', 'tháp kiểm soát', [1, 0, 0, 1, 1, 1, 8, 0]), ('Nhà ga', 'nhà ga chính', [1, 1, 1, 1, 2, 2, 1, 1])]),
    7: dict(shapes=['poly', 'rounded_rect', 'organic'], road=(214, 178, 120), base=(170, 215, 110), surface='farm dirt roads',
            styles=['cluster', 'cluster', 'grid', 'cluster', 'road', 'grid', 'grid', 'landmark'],
            districts=[('Vườn táo', 'táo, xô sữa', [7, 2, 0, 0, 0, 0, 0, 0]), ('Đồng ruộng', 'kiện rơm, máy kéo', [2, 1, 6, 0, 6, 1, 0, 0]), ('Bãi chăn', 'bò sữa', [1, 5, 3, 8, 1, 1, 1, 0]),
                       ('Kho máy', 'silo và máy móc', [1, 1, 1, 1, 6, 7, 3, 0]), ('Sân trại', 'chuồng và nhà trại', [1, 2, 1, 1, 1, 3, 7, 2])]),
    8: dict(shapes=['circle', 'oval', 'lobed'], road=(214, 214, 226), base=(236, 240, 247), surface='cleared snowy streets',
            styles=['cluster', 'cluster', 'cluster', 'road', 'scatter', 'road', 'grid', 'landmark'],
            districts=[('Công viên tuyết', 'người tuyết, xe trượt, thông', [6, 2, 6, 4, 6, 0, 0, 0]), ('Chợ đông', 'quầy chợ dọc phố', [2, 6, 1, 1, 1, 8, 1, 0]), ('Phố dân cư', 'nhà gỗ theo dãy', [1, 1, 1, 1, 2, 1, 7, 0]),
                       ('Khu nhà gỗ', 'nhà gỗ quanh công viên', [1, 1, 1, 1, 3, 1, 6, 0]), ('Quảng trường', 'tòa thị chính', [1, 2, 2, 1, 1, 3, 2, 1])]),
    9: dict(shapes=['U', 'circle', 'organic'], road=(226, 208, 205), base=(186, 224, 150), surface='cobblestone paths',
            styles=['cluster', 'cluster', 'cluster', 'road', 'road', 'ring', 'ring', 'landmark'],
            districts=[('Vườn hoàng gia', 'xu, bình phép, tượng', [6, 4, 2, 3, 0, 0, 0, 0]), ('Quảng trường đài phun', 'đài phun quây vòng', [2, 2, 2, 3, 2, 1, 8, 0]), ('Làng', 'rương, xe ngựa', [2, 3, 3, 1, 3, 2, 1, 0]),
                       ('Tường thành', 'tháp canh quây vòng', [1, 1, 1, 2, 1, 9, 1, 0]), ('Lâu đài', 'lâu đài chính', [1, 1, 3, 2, 2, 2, 2, 1])]),
    10: dict(shapes=['lobed', 'U', 'poly'], road=(238, 225, 205), base=(240, 210, 215), surface='paved walkways',
             styles=['cluster', 'cluster', 'road', 'cluster', 'cluster', 'road', 'ring', 'landmark'],
             districts=[('Cổng vào', 'vé, bỏng ngô', [6, 3, 1, 0, 0, 1, 0, 0]), ('Phố quầy', 'xe đồ ăn và quầy dọc đường', [3, 6, 6, 0, 0, 8, 0, 0]), ('Trò trẻ em', 'xe điện đụng, ngựa gỗ', [1, 1, 1, 8, 8, 1, 2, 0]),
                        ('Khu trò lớn', 'đu quay quây vòng', [1, 1, 1, 2, 2, 1, 6, 1]), ('Sân vòng quay', 'vòng quay lớn', [1, 1, 1, 1, 1, 1, 1, 1])]),
}
VARIANT = {'A_Natural': dict(clear=1.0, open=.10, winding=.12, noise=8), 'B_Clustered': dict(clear=.75, open=.16, winding=.08, noise=5), 'C_Organic': dict(clear=1.1, open=.10, winding=.3, noise=16)}
MIN_OPEN, GROWTH, MAX_GROWTH, ATTEMPTS = .15, 1.1, 12, 3
CLUSTERS = False          # --clusters: level 6-8 packed into reward zones, one level 8 at the heart of each
CHAIN_SECONDS = 1.0       # longest move between two large targets that still counts as one swallowing chain
CLUSTER_CLEARANCE = .6    # share of the normal clearance kept between buildings inside a zone
DENSE = False             # --dense: README_GenMap 2.2, square aligned blocks like Level 1 and the smallest land that still passes
DENSE_CLEARANCE = .3
DENSE_AREA_STEPS = (.45, .5, .55, .6, .7, .85, 1.0)


def swallow_radius(it):
    """Radius of the smallest hole that can swallow this item (Hole.CapacityForLevel, Edible.SwallowSize)."""
    need = it['size'] + (gen.BUILDING_EXTRA if it['type'] in ('Nhà', 'Công trình') else 0)
    level = max(1, math.ceil((need / 1.9 - .9) / .31) + 1)
    return .9 + .31 * (level - 1)


def hole_speed(r): return (5.8 + 1.8 * r) * .85  # Hole.MoveSpeed with SpeedScale 0.85


def chain_metrics(objs):
    """objs: (item, x, z) of every level 6+ instance. Two targets are linked when the hole that can eat both reaches one from the other in CHAIN_SECONDS."""
    n = len(objs)
    if n == 0: return {}
    rad = [swallow_radius(o[0]) for o in objs]
    def secs(i, j):
        r = max(rad[i], rad[j]); d = math.dist((objs[i][1], objs[i][2]), (objs[j][1], objs[j][2]))
        return max(0.0, d - r) / hole_speed(r)
    T = [[secs(i, j) if i != j else 0 for j in range(n)] for i in range(n)]
    nn = [min(T[i][j] for j in range(n) if j != i) for i in range(n)] if n > 1 else [0]
    seen, comps = set(), []
    for s in range(n):
        if s in seen: continue
        comp, stack = [], [s]; seen.add(s)
        while stack:
            c = stack.pop(); comp.append(c)
            for j in range(n):
                if j not in seen and T[c][j] <= CHAIN_SECONDS: seen.add(j); stack.append(j)
        comps.append(comp)
    # Longest run a player could swallow by always heading to the nearest uneaten target in reach.
    best = 0
    for s in range(n):
        cur, done, run = s, {s}, 1
        while True:
            nxt = min((j for j in range(n) if j not in done and T[cur][j] <= CHAIN_SECONDS), key=lambda j: T[cur][j], default=None)
            if nxt is None: break
            done.add(nxt); cur = nxt; run += 1
        best = max(best, run)
    sizes = sorted((len(c) for c in comps), reverse=True)
    l7 = [i for i in range(n) if objs[i][0]['level'] == 7]
    mixed = sum(1 for i in l7 if any(objs[j][0]['level'] == 6 and T[i][j] <= CHAIN_SECONDS for j in range(n)))
    return dict(large=n, l6=sum(1 for o in objs if o[0]['level'] == 6), l7=len(l7), l8=sum(1 for o in objs if o[0]['level'] == 8),
                clusters=sum(1 for c in sizes if c >= 3), cluster_sizes=[c for c in sizes if c >= 3], in_clusters=round(sum(c for c in sizes if c >= 3) / n, 3),
                isolated=sum(1 for c in sizes if c == 1), chains_of_5=sum(1 for c in sizes if c >= 5), longest_chain=best,
                avg_next_seconds=round(sum(nn) / n, 2), avg_next_metres=round(sum(nn[i] * hole_speed(rad[i]) for i in range(n)) / n, 1), l7_next_to_l6=round(mixed / max(1, len(l7)), 3))


def polygon(shape, area, rng, noise):
    if shape == 'poly':
        n = rng.randint(7, 9); pts = []
        for i in range(n):
            t = (i + rng.uniform(-.25, .25)) / n * 2 * math.pi; r = rng.uniform(.72, 1.15)
            pts.append((math.cos(t) * r, math.sin(t) * r * rng.uniform(.85, 1.1)))
        pts = gen.chaikin(pts, 2)
        s = math.sqrt(area / gen.poly_area(pts))
        return [(x * s, z * s) for x, z in pts]
    return gen.make_polygon(shape, area, noise, rng)


def road_network(grid, centres, widths, params, rng):
    # Minimum tree over the district centres, plus one loop so there are always two ways round.
    k = len(centres); used = {0}; edges = []
    while len(used) < k:
        a, b = min(((i, j) for i in used for j in range(k) if j not in used), key=lambda e: math.dist(centres[e[0]], centres[e[1]]))
        edges.append((a, b)); used.add(b)
    extra = [(i, j) for i in range(k) for j in range(i + 1, k) if (i, j) not in edges and (j, i) not in edges]
    if extra: edges.append(min(extra, key=lambda e: math.dist(centres[e[0]], centres[e[1]])))
    roads = []
    for n, (a, b) in enumerate(edges):
        p, q = centres[a], centres[b]; d = math.dist(p, q); chain = [p]
        for _ in range(10):
            m = ((p[0] + q[0]) / 2 + rng.uniform(-1, 1) * params['winding'] * d, (p[1] + q[1]) / 2 + rng.uniform(-1, 1) * params['winding'] * d)
            if grid.ok(grid.inner, *m): chain.append(m); break
        chain.append(q); path = []
        for u, v in zip(chain, chain[1:]):
            part = gen.route(grid, u, v)
            if part is None: return None
            path += part
        # Smooth the corners of the grid route without leaving the land.
        smooth = [path[0]]
        for u, v in zip(path, path[1:]): smooth += [(u[0] * .75 + v[0] * .25, u[1] * .75 + v[1] * .25), (u[0] * .25 + v[0] * .75, u[1] * .25 + v[1] * .75)]
        path = [s for s in smooth if grid.ok(grid.mask, *s)] + [path[-1]]
        w = widths[0] if n < k - 1 else widths[1]
        roads.append(dict(a=a, b=b, width=w, path=path))
        for u, v in zip(path, path[1:]):
            m = max(1, int(math.dist(u, v) / (grid.g * 1.5)))
            for t in range(m + 1): grid.stamp(u[0] + (v[0] - u[0]) * t / m, u[1] + (v[1] - u[1]) * t / m, w / 2)
    return roads


def build(cfg, conf, variant, shape, area, seeds):
    p_ = VARIANT[variant]
    rng_shape, rng_region, rng_item, rng_deco = (gen.stream(seeds[k], k) for k in ('ShapeSeed', 'RegionSeed', 'ItemPlacementSeed', 'DecorationSeed'))
    poly = polygon(shape, area, rng_shape, .04)
    grid = gen.Grid(poly)
    cells = np.argwhere(grid.inner)
    if len(cells) < 100: return None, 'map quá nhỏ'
    dist = conf['districts']; k = len(dist)
    pts = [(float(grid.X[i, j]), float(grid.Z[i, j])) for i, j in cells[::max(1, len(cells) // 2000)]]
    centres = [min(pts, key=lambda p: p[1])]
    while len(centres) < k: centres.append(max(pts, key=lambda p: min(math.dist(p, c) for c in centres)))
    for _ in range(6):
        groups = [[] for _ in centres]
        for p in pts: groups[min(range(k), key=lambda i: math.dist(p, centres[i]))].append(p)
        centres = [min(g, key=lambda p: math.dist(p, (sum(q[0] for q in g) / len(g), sum(q[1] for q in g) / len(g)))) if g else centres[i] for i, g in enumerate(groups)]
    order = [min(range(k), key=lambda i: centres[i][1])]
    while len(order) < k: order.append(min((i for i in range(k) if i not in order), key=lambda i: math.dist(centres[i], centres[order[-1]])))
    centres = [centres[i] for i in order]
    C = np.array(centres)
    # Irregular district edges: distance plus a soft wave.
    a1, a2, f = rng_region.uniform(0, 6.28), rng_region.uniform(0, 6.28), 2 * math.pi / max(40.0, math.sqrt(area) / 2.5)
    wave = p_['noise'] * (np.sin(grid.X * f + a1)[..., None] * np.cos(grid.Z * f * .8 + a2)[..., None]) * np.array([1 if i % 2 else -1 for i in range(k)])
    rid = np.argmin(np.sqrt((grid.X[..., None] - C[:, 0]) ** 2 + (grid.Z[..., None] - C[:, 1]) ** 2) + wave, axis=2)
    region_cells = [np.argwhere(grid.inner & (rid == i)) for i in range(k)]
    if any(len(c) == 0 for c in region_cells): return None, 'khu rỗng'
    items = sorted(cfg['items'], key=lambda i: -i['size'])
    roads = road_network(grid, centres, (14.0, 10.0), p_, rng_region)
    if roads is None: return None, 'các khu không có đường nối'
    paths = [r['path'] for r in roads]
    spawn = centres[0]
    bots, tries, pool = [], 0, list(range(1, k))
    min_gap = max(25.0, math.sqrt(area) / 6)
    while len(bots) < cfg['bots'] and tries < 4000:
        tries += 1
        cell = region_cells[pool[len(bots) % len(pool)]][rng_region.randrange(len(region_cells[pool[len(bots) % len(pool)]]))]
        q = (float(grid.X[tuple(cell)]), float(grid.Z[tuple(cell)]))
        if all(math.dist(q, o) >= min_gap for o in bots + [spawn]): bots.append(q)
    if len(bots) < cfg['bots']: return None, 'không đủ chỗ đặt bot'
    keep_big = [(spawn, 14.0)] + [(b, 12.0) for b in bots]; keep_small = [(spawn, 3.0)] + [(b, 3.0) for b in bots]
    # Open plazas: only small things may stand here.
    plaza = np.zeros_like(grid.mask); grid_area = grid.g ** 2
    target = p_['open'] * poly_area_of(poly)
    for r in rng_region.sample(range(k), k):
        rad = math.sqrt(target / k / math.pi); c = region_cells[r][rng_region.randrange(len(region_cells[r]))]
        grid.stamp(float(grid.X[tuple(c)]), float(grid.Z[tuple(c)]), rad, grid=plaza)
    # Landmarks: the main one in the last district, then one in the district before it for each further item.
    placed, h, seq = [], gen.Hash(), 0
    landmark_info = []

    def valid(p):
        extent = p['r'] if p['kind'] == 'circle' else math.hypot(p['hl'], p['hw'])
        pts_ = gen.sample_points(p, grid.g)
        if not all(grid.ok(grid.inner, *q) for q in pts_): return False
        lv = p['it']['level']
        if lv >= 4 and any(grid.ok(grid.road, *q) for q in pts_): return False
        if lv >= 3 and any(grid.ok(plaza, *q) for q in pts_): return False
        keep = keep_big if lv >= 4 else keep_small
        if any(math.dist((p['x'], p['z']), s) < rr + extent for s, rr in keep): return False
        return next(h.hits(p), None) is None

    if CLUSTERS:
        # Reward zones first: every level 6-8 item goes into a zone, nothing large is left scattered.
        big = sorted([i for i in cfg['items'] if i['level'] >= 6], key=lambda i: -i['level'])
        zones_n = next(i['qty'] for i in big if i['level'] == 8)
        score = [sum(dist[r][2][5:8]) for r in range(k)]
        free = [tuple(c) for c in cells[::max(1, len(cells) // 4000)] if rid[tuple(c)] != 0 and not grid.road[tuple(c)] and not plaza[tuple(c)]]
        pts_free = [(float(grid.X[c]), float(grid.Z[c]), score[int(rid[c])]) for c in free]
        span_all = math.sqrt(poly_area_of(poly))
        far = [p for p in pts_free if math.dist(p[:2], spawn) > span_all * .3] or pts_free
        hearts = [max(far, key=lambda p: p[2] * 1000 - math.dist(p[:2], centres[k - 1]))]
        while len(hearts) < zones_n:
            hearts.append(max(far, key=lambda p: (p[2] + 1) * min(math.dist(p[:2], h[:2]) for h in hearts)))
        shares = {it['model']: gen.allocate([1] * zones_n, it['qty']) for it in big}
        taken = np.zeros_like(grid.mask)  # cells under a placed building: a centre there can never fit
        for zi, (hx, hz, _) in enumerate(hearts):
            members = [it for it in big for _ in range(shares[it['model']][zi])]
            ddx, ddz = gen.nearest_road(paths, hx, hz); zone_yaw = round(math.atan2(ddz, ddx) / (math.pi / 2)) * (math.pi / 2)
            share = DENSE_CLEARANCE if DENSE else CLUSTER_CLEARANCE
            need_area = sum(gen.area_of(gen.footprint(it, p_['clear'] * share)) for it in members)
            radius = math.sqrt(need_area * 2.2 / math.pi) + max(it['size'] for it in members)
            for it in members:
                fp = gen.footprint(it, p_['clear'] * share)
                done = False
                for grow in (1.0, 1.5, 2.2, 3.2):
                    step = max(1.0, grid.g * .75); rr = radius * grow; m = int(rr / step)
                    # Dense: nearest by square distance, so a zone fills as an aligned block rather than a round blob.
                    cand = sorted(((max(abs(i), abs(j)) * step) ** 2 + rng_item.uniform(0, step * step * .3) if DENSE else (i * step) ** 2 + (j * step) ** 2 + rng_item.uniform(0, step * step), hx + i * step, hz + j * step) for i in range(-m, m + 1) for j in range(-m, m + 1) if (i * i + j * j) * step * step <= rr * rr)
                    for _, x, z in cand:
                        if not grid.ok(grid.inner, x, z) or grid.ok(taken, x, z) or grid.ok(grid.road, x, z): continue
                        yaws = (zone_yaw,) if DENSE and grow < 3.2 else (zone_yaw, zone_yaw + math.pi / 2)
                        for yaw in (yaws if fp['kind'] == 'rect' else (rng_item.uniform(0, 6.283),)):
                            p = dict(fp, x=x, z=z, yaw=yaw, it=it, seq=seq)
                            if valid(p):
                                h.add(p); placed.append(p); seq += 1; done = True
                                for q in gen.sample_points(p, grid.g):
                                    if grid.ok(grid.mask, *q): taken[grid.ij(*q)] = True
                                if it['level'] == 8: landmark_info.append(dict(model=it['model'], rank='chính' if zi == 0 else 'phụ', district=dist[int(rid[grid.ij(x, z)])][0], position=[round(x, 2), 0.0, round(z, 2)], zone=zi + 1))
                                break
                        if done: break
                    if done: break
                if not done: return None, f"vùng thưởng {zi + 1} hết chỗ cho {it['model']} ({seq} item)"
        items = [i for i in items if i['level'] < 6]
    for it in items:
        fp = gen.footprint(it, p_['clear']); lv = it['level']; style = conf['styles'][lv - 1]
        ext = fp.get('r', max(fp.get('hl', 0), fp.get('hw', 0)))
        weights = [dist[r][2][lv - 1] * len(region_cells[r]) ** .5 for r in range(k)]
        if style == 'landmark': weights = [0.0] * k; weights[k - 1] = 1.0
        alloc = gen.allocate(weights, it['qty'])
        if style == 'landmark' and it['qty'] > 1 and k > 1: alloc[k - 1] = 1; alloc[k - 2] = it['qty'] - 1
        for r in range(k):
            need = alloc[r]
            if not need: continue
            cl = [region_cells[r][rng_item.randrange(len(region_cells[r]))] for _ in range(max(1, int(math.sqrt(need) * .7)))]
            cl = [(float(grid.X[tuple(c)]), float(grid.Z[tuple(c)])) for c in cl]
            if lv <= 2 and r == 0: cl = [spawn] * 2 + cl
            span = math.sqrt(len(region_cells[r])) * grid.g
            sigma = max(ext * 2.5, span * (.11 if variant == 'B_Clustered' else .17))
            ca, cz = centres[r]
            # Lattice for aligned blocks: every third row and column leaves a lane.
            dx, dz = gen.nearest_road(paths, ca, cz); ang = round(math.atan2(dz, dx) / (math.pi / 2)) * (math.pi / 2)
            gap = fp['c'] + (2.5 if lv >= 6 else 1.2)
            sx = fp.get('hl', ext) * 2 + gap; sz = fp.get('hw', ext) * 2 + gap
            lattice = []
            for i in range(-30, 31):
                for j in range(-30, 31):
                    lane = (abs(i) // 3) * 6 + (abs(j) // 3) * 6
                    lx = i * sx + math.copysign(lane * .5, i); lz = j * sz + math.copysign(lane * .5, j)
                    lattice.append((lx * lx + lz * lz + rng_item.uniform(0, 4), ca + lx * math.cos(ang) - lz * math.sin(ang), cz + lx * math.sin(ang) + lz * math.cos(ang)))
            lattice.sort(); li = 0
            ring_step, ring_r = 0, max(ext * 3, span * .14)
            base_yaw = rng_item.uniform(0, 6.28)
            for idx in range(need):
                done = False
                starter = lv <= 2 and r == 0 and idx < max(10, need * .35)
                for tr in range(1000):
                    u = rng_item.random(); stylenow = style if tr < 500 else 'scatter'
                    if style == 'landmark' and tr < 80:
                        x, z = rng_item.gauss(ca, span * .08), rng_item.gauss(cz, span * .08)
                    elif starter and tr < 300:
                        x, z = rng_item.gauss(spawn[0], 18), rng_item.gauss(spawn[1], 18)
                    elif stylenow == 'grid' and li < len(lattice):
                        _, x, z = lattice[li]; li += 1
                    elif stylenow == 'road':
                        path = paths[rng_item.randrange(len(paths))]; a = rng_item.randrange(max(1, len(path) - 1)); b = min(a + 1, len(path) - 1); m = rng_item.random()
                        px, pz = path[a][0] + (path[b][0] - path[a][0]) * m, path[a][1] + (path[b][1] - path[a][1]) * m
                        ddx, ddz = path[b][0] - path[a][0], path[b][1] - path[a][1]; ln = math.hypot(ddx, ddz) or 1
                        off = (0 if lv <= 2 and u < .5 else rng_item.choice((-1, 1)) * (9 + ext + rng_item.uniform(.3, 3)))
                        x, z = px - ddz / ln * off, pz + ddx / ln * off
                    elif stylenow == 'ring':
                        t = ring_step * 2.399963; rr = ring_r + ext * .6 * (ring_step // 7) * 2.2; ring_step += 1
                        x, z = ca + math.cos(t) * rr, cz + math.sin(t) * rr
                    elif stylenow == 'cluster' and u < .8:
                        c = cl[rng_item.randrange(len(cl))]
                        x, z = rng_item.gauss(c[0], sigma), rng_item.gauss(c[1], sigma)
                    else:
                        pool_ = region_cells[r] if tr < 800 else cells
                        c = pool_[rng_item.randrange(len(pool_))]
                        x, z = float(grid.X[tuple(c)]) + rng_item.uniform(-grid.g / 2, grid.g / 2), float(grid.Z[tuple(c)]) + rng_item.uniform(-grid.g / 2, grid.g / 2)
                    t = it['type']
                    if t == 'Xe' or (lv <= 2 and style == 'road'):
                        ddx, ddz = gen.nearest_road(paths, x, z); yaw = math.atan2(ddz, ddx)
                    elif t in ('Nhà', 'Công trình'):
                        if stylenow == 'grid': yaw = ang
                        else: ddx, ddz = gen.nearest_road(paths, x, z); yaw = round(math.atan2(ddz, ddx) / (math.pi / 2)) * (math.pi / 2)
                    elif t in ('Đồ vật',): yaw = base_yaw + rng_item.uniform(-.5, .5)
                    else: yaw = rng_item.uniform(0, 6.283)
                    p = dict(fp, x=x, z=z, yaw=yaw, it=it, seq=seq)
                    if valid(p):
                        h.add(p); placed.append(p); seq += 1; done = True
                        if style == 'landmark': landmark_info.append(dict(model=it['model'], rank='chính' if r == k - 1 else 'phụ', district=dist[r][0], position=[round(x, 2), 0.0, round(z, 2)]))
                        break
                if not done: return None, f"hết chỗ khi đặt {it['model']} ({seq} item)"
    deco, kinds = [], ('patch', 'pebble', 'tuft')
    for _ in range(80):
        c = cells[rng_deco.randrange(len(cells))]; q = (float(grid.X[tuple(c)]), float(grid.Z[tuple(c)]))
        if not grid.ok(grid.road, *q): deco.append(dict(kind=rng_deco.choice(kinds), position=[round(q[0], 2), 0.0, round(q[1], 2)]))
    return dict(polygon=poly, grid=grid, placed=placed, centres=centres, paths=paths, roads=roads, road_w=14.0, spawn=spawn, bots=bots, rid=rid, names=[d[0] for d in dist], landmarks=landmark_info, decorations=deco, plaza=plaza), None


def poly_area_of(poly): return gen.poly_area(poly)


def zones(layout):
    """Share of the land that is dense, moderate or open, from how much of each 15 m square is covered by footprints."""
    grid, placed = layout['grid'], layout['placed']
    size = 15.0; scale = int(size / grid.g) or 1
    cover = np.zeros((grid.h // scale + 1, grid.w // scale + 1)); land = np.zeros_like(cover)
    for i, j in np.argwhere(grid.mask): land[i // scale, j // scale] += 1
    for p in placed:
        i, j = grid.ij(p['x'], p['z'])
        cover[i // scale, j // scale] += (p['hl'] * p['hw'] * 4) if p['kind'] == 'rect' else math.pi * p['r'] ** 2
    used = land > land.max() * .3
    fill = cover[used] / (land[used] * grid.g ** 2)
    return dict(dense=round(float((fill >= .2).mean()), 3), moderate=round(float(((fill >= .04) & (fill < .2)).mean()), 3), open=round(float((fill < .04).mean()), 3))


def tint(c, k, n):
    d = (k - (n - 1) / 2) * 7
    return tuple(int(max(0, min(255, v + d * (1 if i != 1 else -.4)))) for i, v in enumerate(c))


def draw(cfg, conf, layout, path, size=1500):
    poly = layout['polygon']; grid = layout['grid']
    xs = [p[0] for p in poly]; zs = [p[1] for p in poly]
    span = max(max(xs) - min(xs), max(zs) - min(zs)) * 1.08; s = size / span
    cx, cz = (max(xs) + min(xs)) / 2, (max(zs) + min(zs)) / 2
    tx = lambda x, z: (size / 2 + (x - cx) * s, size / 2 - (z - cz) * s)
    k = len(layout['names'])
    arr = np.zeros((grid.h, grid.w, 3), np.uint8); arr[...] = (120, 170, 225)
    for r in range(k): arr[grid.mask & (layout['rid'] == r)] = tint(conf['base'], r, k)
    arr[grid.mask & layout['plaza']] = tuple(min(255, v + 14) for v in conf['base'])
    arr[grid.mask & grid.road] = conf['road']
    base = Image.fromarray(arr[::-1]).resize((int(grid.w * grid.g * s), int(grid.h * grid.g * s)), Image.NEAREST)
    img = Image.new('RGB', (size, size), (120, 170, 225))
    img.paste(base, (int(size / 2 + (grid.x0 - cx) * s), int(size / 2 - (grid.z0 + grid.h * grid.g - cz) * s)))
    d = ImageDraw.Draw(img)
    for p in sorted(layout['placed'], key=lambda p: p['it']['level']):
        col = gen.LEVEL_COLOUR[p['it']['level'] - 1]
        if p['kind'] == 'rect': d.polygon([tx(*c) for c in gen.corners(p)], fill=col, outline=(40, 40, 40))
        else:
            x, y = tx(p['x'], p['z']); r = max(1.5, p['r'] * s)
            d.ellipse((x - r, y - r, x + r, y + r), fill=col, outline=(40, 40, 40))
    for lm in layout['landmarks']:
        x, y = tx(lm['position'][0], lm['position'][2]); r = 16 if lm['rank'] == 'chính' else 11
        d.line([(x - r, y), (x + r, y)], fill=(0, 0, 0), width=2); d.line([(x, y - r), (x, y + r)], fill=(0, 0, 0), width=2)
    for b in layout['bots']:
        x, y = tx(*b); d.ellipse((x - 7, y - 7, x + 7, y + 7), fill=(255, 140, 0), outline=(0, 0, 0))
    x, y = tx(*layout['spawn']); d.ellipse((x - 10, y - 10, x + 10, y + 10), fill=(0, 0, 0), outline=(70, 170, 255), width=3)
    try: font = ImageFont.truetype('arial.ttf', 22)
    except OSError: font = ImageFont.load_default()
    for n, c in zip(layout['names'], layout['centres']):
        x, y = tx(*c); w = d.textlength(n, font=font)
        d.rectangle((x - w / 2 - 4, y - 14, x + w / 2 + 4, y + 14), fill=(255, 255, 255)); d.text((x - w / 2, y - 12), n, fill=(0, 0, 0), font=font)
    img.save(path)


def tile_runs(layout, conf):
    """Ground as straight strips of one kind each, for the Unity scene."""
    grid = layout['grid']; poly = layout['polygon']; cell = 2.5
    xs = [p[0] for p in poly]; zs = [p[1] for p in poly]
    k = len(layout['names']); runs = dict(z=[], x0=[], x1=[], kind=[])
    z = min(zs)
    while z < max(zs):
        x = min(xs); cur = None; start = 0.0
        while x <= max(xs) + cell:
            cx, cz = x + cell / 2, z + cell / 2
            kind = None
            if grid.ok(grid.mask, cx, cz):
                i, j = grid.ij(cx, cz); kind = k if grid.road[i, j] else int(layout['rid'][i, j])
            if kind != cur:
                if cur is not None:
                    runs['z'].append(round(z + cell / 2, 2)); runs['x0'].append(round(start, 2)); runs['x1'].append(round(x, 2)); runs['kind'].append(cur)
                cur, start = kind, x
            x += cell
        z += cell
    palette = []
    for r in range(k): palette += [v / 255 for v in tint(conf['base'], r, k)]
    palette += [v / 255 for v in conf['road']]
    return runs, palette


def write_out(cfg, conf, variant, shape, layout, seeds, res, zone, folder):
    os.makedirs(folder, exist_ok=True)
    grid = layout['grid']; rows = []
    for n, p in enumerate(sorted(layout['placed'], key=lambda p: (p['it']['level'], p['x'], p['z'])), 1):
        i, j = grid.ij(p['x'], p['z'])
        f = dict(kind='circle', radius=round(p['r'], 3)) if p['kind'] == 'circle' else dict(kind='rect', length=round(p['hl'] * 2, 3), width=round(p['hw'] * 2, 3))
        rows.append(dict(instanceId=f'item_{n:05d}', mapId=cfg['id'], prefabId=p['it']['model'], itemLevel=p['it']['level'], regionId='ABCDEFG'[int(layout['rid'][i, j])], position=[round(p['x'], 2), 0.0, round(p['z'], 2)],
                         rotationY=round(math.degrees(p['yaw']) % 360, 1), scale=[1.0, 1.0, 1.0], footprint=f, seed=seeds['ItemPlacementSeed'], status='valid'))
    counts = {}
    for r in rows: counts.setdefault(r['regionId'], {}).setdefault(r['prefabId'], 0); counts[r['regionId']][r['prefabId']] += 1
    data = dict(mapId=cfg['id'], theme=cfg['theme'], scene=cfg['scene'], variant=variant, shape=shape, seeds=seeds, boundary=[[round(x, 2), round(z, 2)] for x, z in layout['polygon']],
                regions=[dict(id='ABCDEFG'[i], name=conf['districts'][i][0], role=conf['districts'][i][1], centre=[round(c, 2) for c in layout['centres'][i]], items=counts.get('ABCDEFG'[i], {})) for i in range(len(layout['names']))],
                roads=[dict(between=['ABCDEFG'[r['a']], 'ABCDEFG'[r['b']]], width=r['width'], path=[[round(x, 2), round(z, 2)] for x, z in r['path']]) for r in layout['roads']], landmarks=layout['landmarks'],
                playerSpawn=[round(layout['spawn'][0], 2), 0.0, round(layout['spawn'][1], 2)], botSpawns=[[round(b[0], 2), 0.0, round(b[1], 2)] for b in layout['bots']], decorations=layout['decorations'], zones=zone, validation=res)
    json.dump(data, open(os.path.join(folder, 'layout.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    json.dump(rows, open(os.path.join(folder, 'placements.json'), 'w', encoding='utf-8'), ensure_ascii=False)
    with open(os.path.join(folder, 'placements.csv'), 'w', encoding='utf-8-sig') as f:
        f.write('instanceId,mapId,prefabId,itemLevel,regionId,x,y,z,rotationY,scale,seed,status\n')
        for r in rows: f.write(f"{r['instanceId']},{r['mapId']},{r['prefabId']},{r['itemLevel']},{r['regionId']},{r['position'][0]},0,{r['position'][2]},{r['rotationY']},1,{r['seed']},{r['status']}\n")
    types = {i['model']: i['type'] for i in cfg['items']}
    runs, palette = tile_runs(layout, conf)
    u = dict(mapId=cfg['id'], theme=cfg['theme'], scene=cfg['scene'], variant=variant[0], time=float(cfg['time'] or 120), bots=cfg['bots'], skill=cfg['skill'], coins=cfg['coins'], groundColor=[v / 255 for v in conf['base']],
             boundaryX=[p[0] for p in layout['polygon']], boundaryZ=[p[1] for p in layout['polygon']], spawnX=layout['spawn'][0], spawnZ=layout['spawn'][1], botX=[b[0] for b in layout['bots']], botZ=[b[1] for b in layout['bots']],
             tileZ=runs['z'], tileX0=runs['x0'], tileX1=runs['x1'], tileKind=runs['kind'], palette=palette,
             items=[dict(id=r['instanceId'], prefabId=r['prefabId'], type=types[r['prefabId']], level=r['itemLevel'], x=r['position'][0], z=r['position'][2], yaw=r['rotationY'], kind=r['footprint']['kind'], radius=r['footprint'].get('radius', 0.0), length=r['footprint'].get('length', 0.0), width=r['footprint'].get('width', 0.0)) for r in rows])
    json.dump(u, open(os.path.join(folder, 'unity_level.json'), 'w', encoding='utf-8'), ensure_ascii=False)
    draw(cfg, conf, layout, os.path.join(folder, 'topdown.png'))


def seeds_for(mid, variant, tag):
    base = int(hashlib.sha256(f'v3|{mid}|{variant}|{tag}'.encode()).hexdigest()[:8], 16)
    return dict(MapSeed=base, ShapeSeed=base + 1, RegionSeed=base + 2, ItemPlacementSeed=base + 3, DecorationSeed=base + 4)


def search(cfg, conf, variant, shape, start_area, max_growth=None):
    area, last = start_area, None
    for g in range(MAX_GROWTH if max_growth is None else max_growth):
        for a in range(ATTEMPTS):
            seeds = seeds_for(cfg['id'], variant, f'{g}.{a}')
            layout, err = build(cfg, conf, variant, shape, area, seeds)
            if layout:
                res = gen.validate(cfg, layout, seeds); z = zones(layout)
                if res['geometry_ok'] and z['open'] >= MIN_OPEN: return layout, res, z, seeds, area, g
                err = f"kiểm tra: ok={res['geometry_ok']} va chạm {res['collisions']} đường {res['route_ok']} spawn {res['spawn_ok']} gần spawn {res['start_ok']} thoáng {z['open']}"
            last = err
        area *= GROWTH
    return None, last, None, None, area, MAX_GROWTH


def main():
    ap = argparse.ArgumentParser(); ap.add_argument('--source', required=True); ap.add_argument('--out', required=True); ap.add_argument('--maps', default='')
    ap.add_argument('--clusters', action='store_true'); ap.add_argument('--dense', action='store_true')
    ap.add_argument('--variants', default='', help='e.g. A or A,C'); ap.add_argument('--area-steps', default='', help='e.g. 0.85,1.0')
    args = ap.parse_args(); os.makedirs(args.out, exist_ok=True)
    global CLUSTERS, DENSE, DENSE_AREA_STEPS
    if args.area_steps: DENSE_AREA_STEPS = tuple(float(x) for x in args.area_steps.split(','))
    only = {x.strip() for x in args.variants.split(',') if x.strip()}
    CLUSTERS = args.clusters or args.dense; DENSE = args.dense
    cfgs, notes = gen.read_config(args.source)
    from openpyxl import load_workbook
    ws = load_workbook(args.source, data_only=True)['Maps']
    wanted = {int(x) for x in args.maps.split(',') if x}
    report = []
    for cfg in cfgs:
        n = int(cfg['id'].split()[1])
        if wanted and n not in wanted: continue
        conf = MAPS[n]; cfg['skill'] = float(str(ws.cell(cfg['row'], 6).value or 0).replace(',', '.')); cfg['coins'] = int(ws.cell(cfg['row'], 7).value or 0)
        slug = gen.THEME[n][0]
        out = dict(id=cfg['id'], theme=cfg['theme'], scene=cfg['scene'], slug=slug, excel_area=round(cfg['area']), qty=cfg['qty'], total=sum(cfg['qty']), goals=gen.goal_check(cfg), growth_60=gen.growth(cfg, .6), issues=cfg['issues'], variants=[])
        for variant, shape in zip(VARIANT, conf['shapes']):
            if only and variant[0] not in only: continue
            t0 = time.time(); start = cfg['area'] or 30000.0
            if DENSE:
                # Smallest land that still passes every check: the blocks then stand as close as the README asks.
                for f in DENSE_AREA_STEPS:
                    layout, res, z, seeds, area, grew = search(cfg, conf, variant, shape, start * f, max_growth=1)
                    if layout: print(cfg['id'], variant, f'land x{f}', flush=True); break
                    print(cfg['id'], variant, f'land x{f} failed: {res}', flush=True)
                if layout: grew = 0
            else:
                layout, res, z, seeds, area, grew = search(cfg, conf, variant, shape, start)
            if not layout:
                out['variants'].append(dict(variant=variant, shape=shape, ok=False, reason=res)); print(cfg['id'], variant, 'FAILED', res, flush=True); continue
            folder = os.path.join(args.out, f'map{n:02d}_{slug}', variant)
            write_out(cfg, conf, variant, shape, layout, seeds, res, z, folder)
            again, _ = build(cfg, conf, variant, shape, area, seeds)
            sig = lambda L: [(p['it']['model'], round(p['x'], 4), round(p['z'], 4), round(p['yaw'], 5)) for p in L['placed']]
            same = bool(again) and sig(again) == sig(layout)
            xs = [p[0] for p in layout['polygon']]; zs = [p[1] for p in layout['polygon']]
            chain = chain_metrics([(p['it'], p['x'], p['z']) for p in layout['placed'] if p['it']['level'] >= 6])
            out['variants'].append(dict(variant=variant, shape=shape, ok=True, chain=chain, area=round(area), real_area=round(gen.poly_area(layout['polygon'])), grew=grew, width=round(max(xs) - min(xs)), depth=round(max(zs) - min(zs)), zones=z, seeds=seeds, reproducible=same, validation=res, landmarks=layout['landmarks'], regions=[d[0] for d in conf['districts']], seconds=round(time.time() - t0, 1)))
            print(cfg['id'], variant, shape, f'{area:,.0f} m2 (x{GROWTH ** grew:.2f}) ok={res["geometry_ok"]} same={same} zones={z} {time.time() - t0:.0f}s', flush=True)
        report.append(out)
        json.dump(dict(notes=notes, source=args.source, maps=report), open(os.path.join(args.out, 'report.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    print('finished', flush=True)


if __name__ == '__main__':
    sys.exit(main())
