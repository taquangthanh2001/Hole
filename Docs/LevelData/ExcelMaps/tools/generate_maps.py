# -*- coding: utf-8 -*-
"""Seed-based map generator for the maps in a LevelConfig workbook.

Item quantities from the workbook are locked: they are never changed, and a map that cannot hold them is reported as failed.
First tries the area in the workbook; if that cannot work it searches for the smallest area that can, as a proposal.

    python generate_maps.py --source "Docs/LevelData/LevelConfig_đầy đủ.xlsx" --out Docs/LevelData/ExcelMaps
"""
import argparse, hashlib, heapq, json, math, os, random, sys, time
import numpy as np
from openpyxl import load_workbook
from PIL import Image, ImageDraw

GROUND_COLOUR = {1: (150, 150, 155), 2: (240, 222, 170), 3: (150, 135, 165), 4: (165, 215, 110), 5: (165, 215, 110),
                 6: (160, 160, 168), 7: (170, 215, 110), 8: (235, 238, 245), 9: (235, 205, 205), 10: (240, 210, 215)}
LEVEL_COLOUR = [(255, 255, 255), (255, 225, 60), (120, 220, 90), (60, 200, 200), (70, 130, 240), (160, 90, 230), (240, 110, 170), (225, 50, 50)]
THEME = {
    1: ('khu_cong_nghiep', ['Cổng khu', 'Bãi hàng', 'Khu nhà xưởng'], ['rounded_rect', 'rounded_rect', 'L']),
    2: ('beach_resort', ['Bãi tắm', 'Bến thuyền', 'Khu khách sạn'], ['crescent', 'oval', 'crescent']),
    3: ('dao_nui_lua', ['Bãi tro', 'Đá nóng', 'Sân pháo đài'], ['organic', 'circle', 'lobed']),
    4: ('thung_lung_nam', ['Đồng hoa', 'Làng nấm'], ['lobed', 'oval', 'organic']),
    5: ('vuon_thu', ['Cổng vườn', 'Hồ chim', 'Đồng thảo nguyên', 'Khu safari'], ['oval', 'rounded_rect', 'lobed']),
    6: ('san_bay', ['Bãi hành lý', 'Sân đỗ', 'Khu nhà ga'], ['rounded_rect', 'L', 'U']),
    7: ('nong_trai', ['Đồng táo', 'Đồng cỏ', 'Sân trại'], ['rounded_rect', 'oval', 'organic']),
    8: ('thi_tran_mua_dong', ['Phố tuyết', 'Quảng trường đông'], ['circle', 'oval', 'lobed']),
    9: ('lau_dai_co_tich', ['Sân kho báu', 'Vườn hoàng gia', 'Sân lâu đài'], ['circle', 'rounded_rect', 'U']),
    10: ('cong_vien_giai_tri', ['Cổng công viên', 'Phố ăn uống', 'Khu trò chơi', 'Sân vòng quay'], ['lobed', 'circle', 'U']),
}
VARIANTS = {
    'A_Balanced': dict(packing=.36, clearance=1.0, cluster=.45, sigma=.20, noise=.04),
    'B_Dense': dict(packing=.46, clearance=.6, cluster=.70, sigma=.13, noise=.02),
    'C_Organic': dict(packing=.30, clearance=1.2, cluster=.55, sigma=.24, noise=.09),
}
CLEARANCE = [.1, .15, .3, .5, 1, 1.5, 2.5, 4]
TRIS = {'Nhà': 3500, 'Công trình': 3500, 'Xe': 2500, 'Đồ vật': 1000, 'Cây': 1500, 'Đá': 800, 'Người': 900, 'Động vật': 900}
MISSING_SIZE = 6.0
BUILDING_EXTRA = .65
SEEDS_PER_AREA, MAX_GROWTH, GROWTH = 3, 14, 1.12
BIGGEST_EXISTING = 165071  # City_CityExtended_Neon, 406 x 406 m


def stream(seed, name): return random.Random(f'{seed}:{name}')


# ------------------------------------------------------------------ workbook
def read_config(path):
    wb = load_workbook(path, data_only=True)
    maps, ws, notes = {}, wb['Maps'], []
    for r in range(5, ws.max_row + 1):
        mid = ws.cell(r, 1).value
        total = [ws.cell(r, c).value for c in range(8, 16)]
        if not mid or not any(v not in (None, '') for v in total): continue
        if mid in maps: notes.append(f'{mid}: có nhiều dòng trong Maps, dùng dòng {r}')
        maps[mid] = dict(id=mid, theme=str(ws.cell(r, 2).value).strip(), scene=ws.cell(r, 3).value, time=ws.cell(r, 4).value, bots=int(ws.cell(r, 5).value or 0),
                         qty=[int(v or 0) for v in total], goals=[(str(ws.cell(r, 16).value or '').strip(), ws.cell(r, 17).value), (str(ws.cell(r, 18).value or '').strip(), ws.cell(r, 19).value)], row=r)
    ws = wb['Khu vực']
    for m in maps.values(): m['area'] = 0.0; m['zones'] = []
    for r in range(5, ws.max_row + 1):
        mid = ws.cell(r, 1).value
        if mid in maps:
            shape, w, d, f, rad, ang = [ws.cell(r, c).value for c in (3, 4, 5, 6, 7, 8)]
            area = w * d if shape == 'Chữ nhật' else f * (w + d - f) if shape == 'Chữ L' else math.pi * (rad ** 2 - (rad - f) ** 2) * ang / 360 if shape == 'Hình cung' else 0
            maps[mid]['area'] += area; maps[mid]['zones'].append(dict(name=ws.cell(r, 2).value, shape=shape, area=area))
    ws = wb['Items']; rows = []
    for r in range(5, ws.max_row + 1):
        name = ws.cell(r, 1).value
        if name: rows.append(dict(model=str(name).strip(), vi=ws.cell(r, 2).value, level=int(ws.cell(r, 3).value), size=ws.cell(r, 4).value, type=str(ws.cell(r, 5).value or '').strip().capitalize(), moving=str(ws.cell(r, 6).value or ''), raw=name))
    for i, mid in enumerate(sorted(maps, key=lambda m: int(m.split()[1]))):
        items = [dict(x) for x in rows[i * 8:i * 8 + 8]]
        issues = []
        for it in items:
            if it['size'] in (None, ''):
                it['size'] = MISSING_SIZE; issues.append(f"`{it['model']}` không có kích thước, tạm dùng {MISSING_SIZE:g} m để tính")
            it['size'] = float(str(it['size']).replace(',', '.'))
            it['qty'] = maps[mid]['qty'][it['level'] - 1]
            if it['raw'] != it['model']: issues.append(f"`{it['model']}` có dấu cách thừa trong tên")
            suffix = mid.split()[1].zfill(2)
            if not it['model'].endswith('_' + suffix): issues.append(f"`{it['model']}` có hậu tố khác với map {suffix}")
        maps[mid]['items'] = items; maps[mid]['issues'] = issues
    return [maps[m] for m in sorted(maps, key=lambda m: int(m.split()[1]))], notes


# ------------------------------------------------------------------ geometry
def footprint(it, clearance_scale):
    t, s = it['type'], it['size']
    c = CLEARANCE[it['level'] - 1] * clearance_scale
    if t == 'Xe': return dict(kind='rect', hl=s / 2, hw=s * .225, c=c)
    if t in ('Nhà', 'Công trình'): return dict(kind='rect', hl=s / 2, hw=s / 2, c=c)
    return dict(kind='circle', r=s / 2, c=c)


def area_of(fp): return (fp['hl'] * 2 + fp['c']) * (fp['hw'] * 2 + fp['c']) if fp['kind'] == 'rect' else (fp['r'] * 2 + fp['c']) ** 2


def corners(p):
    c, s = math.cos(p['yaw']), math.sin(p['yaw'])
    return [(p['x'] + a * p['hl'] * c - b * p['hw'] * s, p['z'] + a * p['hl'] * s + b * p['hw'] * c) for a, b in ((1, 1), (1, -1), (-1, -1), (-1, 1))]


def sample_points(p, step):
    if p['kind'] == 'circle':
        r = p['r']
        return [(p['x'], p['z'])] + [(p['x'] + r * math.cos(k * math.pi / 4), p['z'] + r * math.sin(k * math.pi / 4)) for k in range(8)]
    n = max(1, int(max(p['hl'], p['hw']) * 2 / step))
    c, s = math.cos(p['yaw']), math.sin(p['yaw'])
    out = []
    for i in range(n + 1):
        a = (i / n * 2 - 1) * p['hl']
        for j in range(n + 1):
            b = (j / n * 2 - 1) * p['hw']
            out.append((p['x'] + a * c - b * s, p['z'] + a * s + b * c))
    return out


def overlaps(a, b, gap):
    if a['kind'] == 'circle' and b['kind'] == 'circle':
        return (a['x'] - b['x']) ** 2 + (a['z'] - b['z']) ** 2 < (a['r'] + b['r'] + gap) ** 2
    if a['kind'] == 'rect' and b['kind'] == 'rect':
        ca, cb = corners(a), corners(b)
        for yaw in (a['yaw'], a['yaw'] + math.pi / 2, b['yaw'], b['yaw'] + math.pi / 2):
            ax, az = math.cos(yaw), math.sin(yaw)
            pa = [x * ax + z * az for x, z in ca]; pb = [x * ax + z * az for x, z in cb]
            if max(pa) + gap <= min(pb) or max(pb) + gap <= min(pa): return False
        return True
    circle, rect = (a, b) if a['kind'] == 'circle' else (b, a)
    c, s = math.cos(rect['yaw']), math.sin(rect['yaw'])
    dx, dz = circle['x'] - rect['x'], circle['z'] - rect['z']
    lx, lz = dx * c + dz * s, -dx * s + dz * c
    ex, ez = max(abs(lx) - rect['hl'], 0), max(abs(lz) - rect['hw'], 0)
    return ex * ex + ez * ez < (circle['r'] + gap) ** 2


class Hash:
    def __init__(self, size=10.0): self.size, self.cells = size, {}
    def _keys(self, p, pad):
        r = p['r'] if p['kind'] == 'circle' else math.hypot(p['hl'], p['hw'])
        r += pad
        k = self.size
        for x in range(int((p['x'] - r) // k), int((p['x'] + r) // k) + 1):
            for z in range(int((p['z'] - r) // k), int((p['z'] + r) // k) + 1):
                yield x, z
    def add(self, p):
        for key in self._keys(p, p['c']): self.cells.setdefault(key, []).append(p)
    def hits(self, p, pad=0.0):
        seen = set()
        for key in self._keys(p, p['c'] + pad):
            for o in self.cells.get(key, ()):
                if id(o) in seen: continue
                seen.add(id(o))
                if overlaps(p, o, (p['c'] + o['c']) / 2): yield o


def chaikin(pts, n=2):
    for _ in range(n):
        out = []
        for i, (x, z) in enumerate(pts):
            nx, nz = pts[(i + 1) % len(pts)]
            out += [(x * .75 + nx * .25, z * .75 + nz * .25), (x * .25 + nx * .75, z * .25 + nz * .75)]
        pts = out
    return pts


def poly_area(p): return abs(sum(p[i][0] * p[(i + 1) % len(p)][1] - p[(i + 1) % len(p)][0] * p[i][1] for i in range(len(p)))) / 2


def make_polygon(shape, target, noise, rng):
    n = 96
    if shape in ('circle', 'oval', 'organic', 'lobed', 'rounded_rect'):
        asp = 1 if shape == 'circle' else rng.uniform(1.15, 1.45) if shape == 'oval' else rng.uniform(.85, 1.25)
        k = rng.randint(3, 5); phases = [rng.uniform(0, 6.28) for _ in range(5)]
        pts = []
        for i in range(n):
            t = i / n * 2 * math.pi
            if shape == 'rounded_rect':
                e = .42
                x, z = math.copysign(abs(math.cos(t)) ** e, math.cos(t)) * asp, math.copysign(abs(math.sin(t)) ** e, math.sin(t))
                r = 1 + noise * .5 * math.sin(3 * t + phases[0])
            else:
                x, z = math.cos(t) * asp, math.sin(t)
                r = 1 + noise * math.sin(2 * t + phases[0])
                if shape == 'organic': r += .16 * math.sin(3 * t + phases[1]) + .09 * math.sin(5 * t + phases[2]) + .05 * math.sin(7 * t + phases[3])
                if shape == 'lobed': r += .23 * math.cos(k * t + phases[1]) + .05 * math.sin((k + 2) * t + phases[2])
            pts.append((x * r, z * r))
    else:
        if shape == 'L':
            a, b = rng.uniform(.5, .58), rng.uniform(.5, .58)
            base = [(0, 0), (1, 0), (1, b), (a, b), (a, 1), (0, 1)]
        elif shape == 'U':
            a, b = rng.uniform(.36, .42), rng.uniform(.36, .44)
            base = [(0, 0), (1, 0), (1, 1), (1 - a, 1), (1 - a, b), (a, b), (a, 1), (0, 1)]
        else:  # crescent
            span = rng.uniform(2.6, 3.0) * 1.0; off = -math.pi / 2 - span / 2 + math.pi
            outer = [(math.cos(off + span * i / 24), math.sin(off + span * i / 24)) for i in range(25)]
            inner = [(.48 * math.cos(off + span - span * i / 24), .48 * math.sin(off + span - span * i / 24)) for i in range(25)]
            base = outer + inner
        pts = []
        for i, p in enumerate(base):
            q = base[(i + 1) % len(base)]
            for s in range(4):
                u = s / 4
                pts.append((p[0] + (q[0] - p[0]) * u + rng.uniform(-noise, noise) * .5, p[1] + (q[1] - p[1]) * u + rng.uniform(-noise, noise) * .5))
    pts = chaikin(pts, 2 if shape in ('L', 'U', 'crescent') else 1)
    scale = math.sqrt(target / poly_area(pts))
    cx, cz = sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts)
    return [((x - cx) * scale, (z - cz) * scale) for x, z in pts]


def rectangle_polygon(area):
    side = math.sqrt(area) / 2
    return [(-side, -side), (side, -side), (side, side), (-side, side)]


def contains(poly, x, z):
    inside = False; n = len(poly)
    for i in range(n):
        ax, az = poly[i]; bx, bz = poly[(i + 1) % n]
        if (az > z) != (bz > z) and x < (bx - ax) * (z - az) / (bz - az) + ax: inside = not inside
    return inside


def clip_half(poly, a, b, c):
    """Keeps a*x + b*z <= c."""
    out = []
    for i in range(len(poly)):
        p, q = poly[i], poly[(i + 1) % len(poly)]
        dp, dq = a * p[0] + b * p[1] - c, a * q[0] + b * q[1] - c
        if dp <= 0: out.append(p)
        if dp * dq < 0:
            t = dp / (dp - dq); out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return out


class Grid:
    def __init__(self, poly):
        area = poly_area(poly)
        self.g = max(2.0, math.sqrt(area) / 260)
        xs = [p[0] for p in poly]; zs = [p[1] for p in poly]
        self.x0, self.z0 = min(xs) - self.g, min(zs) - self.g
        self.w, self.h = int((max(xs) - self.x0) / self.g) + 3, int((max(zs) - self.z0) / self.g) + 3
        X = self.x0 + (np.arange(self.w) + .5) * self.g; Z = self.z0 + (np.arange(self.h) + .5) * self.g
        self.X, self.Z = np.meshgrid(X, Z)
        mask = np.zeros((self.h, self.w), bool)
        for i in range(len(poly)):
            ax, az = poly[i]; bx, bz = poly[(i + 1) % len(poly)]
            if az == bz: continue
            cross = ((az > self.Z) != (bz > self.Z)) & (self.X < (bx - ax) * (self.Z - az) / (bz - az) + ax)
            mask ^= cross
        self.mask = mask
        inner = mask.copy()
        for axis, shift in ((0, 1), (0, -1), (1, 1), (1, -1)): inner &= np.roll(mask, shift, axis)
        self.inner = inner
        self.road = np.zeros_like(mask)
    def ij(self, x, z): return int((z - self.z0) / self.g), int((x - self.x0) / self.g)
    def ok(self, grid, x, z):
        i, j = self.ij(x, z)
        return 0 <= i < self.h and 0 <= j < self.w and bool(grid[i, j])
    def stamp(self, x, z, r, value=True, grid=None):
        grid = self.road if grid is None else grid
        i0, j0 = self.ij(x - r, z - r); i1, j1 = self.ij(x + r, z + r)
        i0, j0 = max(i0, 0), max(j0, 0); i1, j1 = min(i1 + 1, self.h), min(j1 + 1, self.w)
        grid[i0:i1, j0:j1] |= ((self.X[i0:i1, j0:j1] - x) ** 2 + (self.Z[i0:i1, j0:j1] - z) ** 2) <= r * r


def route(grid, start, goal):
    h, w = grid.h, grid.w; si, sj = grid.ij(*start); gi, gj = grid.ij(*goal)
    dist = {(si, sj): 0.0}; prev = {}; heap = [(0.0, si, sj)]
    while heap:
        d, i, j = heapq.heappop(heap)
        if (i, j) == (gi, gj): break
        if d > dist[(i, j)]: continue
        for di, dj, c in ((1, 0, 1), (-1, 0, 1), (0, 1, 1), (0, -1, 1), (1, 1, 1.41), (1, -1, 1.41), (-1, 1, 1.41), (-1, -1, 1.41)):
            a, b = i + di, j + dj
            if 0 <= a < h and 0 <= b < w and grid.inner[a, b]:
                nd = d + c
                if nd < dist.get((a, b), 1e18):
                    dist[(a, b)] = nd; prev[(a, b)] = (i, j); heapq.heappush(heap, (nd, a, b))
    if (gi, gj) not in prev and (gi, gj) != (si, sj): return None
    path = [(gi, gj)]
    while path[-1] != (si, sj): path.append(prev[path[-1]])
    path.reverse()
    step = max(1, len(path) // 24)
    keep = path[::step] + [path[-1]]
    return [(float(grid.X[i, j]), float(grid.Z[i, j])) for i, j in keep]


def nearest_road(paths, x, z):
    best, seg = 1e18, (1.0, 0.0)
    for path in paths:
        for a, b in zip(path, path[1:]):
            dx, dz = b[0] - a[0], b[1] - a[1]; l = dx * dx + dz * dz or 1
            t = max(0, min(1, ((x - a[0]) * dx + (z - a[1]) * dz) / l))
            d = (a[0] + t * dx - x) ** 2 + (a[1] + t * dz - z) ** 2
            if d < best: best, seg = d, (dx, dz)
    return seg


def allocate(weights, total):
    s = sum(weights) or 1
    raw = [w / s * total for w in weights]; out = [int(v) for v in raw]
    for i in sorted(range(len(raw)), key=lambda i: raw[i] - out[i], reverse=True)[:total - sum(out)]: out[i] += 1
    return out


# ------------------------------------------------------------------ one layout attempt
def attempt(cfg, variant, shape, area, seeds, fixed_rect=False):
    params = VARIANTS[variant]
    rng_shape, rng_region, rng_item, rng_deco = (stream(seeds[k], k) for k in ('ShapeSeed', 'RegionSeed', 'ItemPlacementSeed', 'DecorationSeed'))
    poly = rectangle_polygon(area) if fixed_rect else make_polygon(shape, area, params['noise'], rng_shape)
    grid = Grid(poly)
    cells = np.argwhere(grid.inner)
    if len(cells) < 50: return None, 'map quá nhỏ'
    names = THEME[int(cfg['id'].split()[1])][1]
    k = len(names)
    pts = [(float(grid.X[i, j]), float(grid.Z[i, j])) for i, j in cells[:: max(1, len(cells) // 2500)]]
    # Spread the region centres, then start from the lowest one on screen and chain them.
    centres = [min(pts, key=lambda p: p[1])]
    while len(centres) < k: centres.append(max(pts, key=lambda p: min((p[0] - c[0]) ** 2 + (p[1] - c[1]) ** 2 for c in centres)))
    for _ in range(6):
        groups = [[] for _ in centres]
        for p in pts: groups[min(range(k), key=lambda i: (p[0] - centres[i][0]) ** 2 + (p[1] - centres[i][1]) ** 2)].append(p)
        centres = [min(g, key=lambda p: (p[0] - sum(q[0] for q in g) / len(g)) ** 2 + (p[1] - sum(q[1] for q in g) / len(g)) ** 2) if g else centres[i] for i, g in enumerate(groups)]
    order = [min(range(k), key=lambda i: centres[i][1])]
    while len(order) < k: order.append(min((i for i in range(k) if i not in order), key=lambda i: (centres[i][0] - centres[order[-1]][0]) ** 2 + (centres[i][1] - centres[order[-1]][1]) ** 2))
    centres = [centres[i] for i in order]
    C = np.array(centres)
    rid = np.argmin(((grid.X[..., None] - C[:, 0]) ** 2 + (grid.Z[..., None] - C[:, 1]) ** 2), axis=2)
    region_polys = []
    for i in range(k):
        cut = list(poly)
        for j in range(k):
            if i != j and cut:
                a, b = 2 * (C[j, 0] - C[i, 0]), 2 * (C[j, 1] - C[i, 1]); c = C[j, 0] ** 2 + C[j, 1] ** 2 - C[i, 0] ** 2 - C[i, 1] ** 2
                cut = clip_half(cut, a, b, c)
        region_polys.append([[round(x, 2), round(z, 2)] for x, z in cut])
    region_cells = [np.argwhere(grid.inner & (rid == i)) for i in range(k)]
    if any(len(c) == 0 for c in region_cells): return None, 'khu rỗng'

    items = cfg['items']; top = max(i['size'] for i in items)
    # Sized for the second tier: one or two landmarks should not turn every road into a wide empty band.
    second = sorted((i['size'] for i in items), reverse=True)[1]
    road_w = min(22.0, max(12.0, second))
    # Roads: main chain through the regions, winding through a side point on the organic variant.
    paths = []
    for a, b in zip(centres, centres[1:]):
        via = None
        if variant == 'C_Organic':
            mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2); d = math.hypot(b[0] - a[0], b[1] - a[1])
            for _ in range(8):
                p = (mid[0] + rng_region.uniform(-.3, .3) * d, mid[1] + rng_region.uniform(-.3, .3) * d)
                if grid.ok(grid.inner, *p): via = p; break
        chain = [a] + ([via] if via else []) + [b]
        full = []
        for p, q in zip(chain, chain[1:]):
            part = route(grid, p, q)
            if part is None: return None, 'các khu không có đường nối'
            full += part
        paths.append(full)
        for p, q in zip(full, full[1:]):
            n = max(1, int(math.hypot(q[0] - p[0], q[1] - p[1]) / (grid.g * 1.5)))
            for t in range(n + 1): grid.stamp(p[0] + (q[0] - p[0]) * t / n, p[1] + (q[1] - p[1]) * t / n, road_w / 2)

    # Spawns: the player in the first region, bots spread over the others, none on top of each other.
    spawn = centres[0]
    bots, tries = [], 0
    pool = [i for i in range(k) if i] or [0]
    min_gap = max(25.0, math.sqrt(area) / 5)
    while len(bots) < cfg['bots'] and tries < 4000:
        tries += 1
        r = pool[len(bots) % len(pool)]
        cell = region_cells[r][rng_region.randrange(len(region_cells[r]))]
        p = (float(grid.X[tuple(cell)]), float(grid.Z[tuple(cell)]))
        if all(math.hypot(p[0] - o[0], p[1] - o[1]) >= min_gap for o in bots + [spawn]): bots.append(p)
    if len(bots) < cfg['bots']: return None, 'không đủ chỗ đặt bot'
    keep_big = [(spawn, 12.0)] + [(b, 12.0) for b in bots]
    keep_small = [(spawn, 3.0)] + [(b, 3.0) for b in bots]

    placed, hash_ = [], Hash()
    sc = params['clearance']; seq = 0
    for it in sorted(items, key=lambda i: -i['size']):
        fp = footprint(it, sc)
        t_ = (it['level'] - 1) / 7
        weights = [math.exp(-((t_ - (r / max(1, k - 1))) / .6) ** 2) * len(region_cells[r]) for r in range(k)]
        alloc = allocate(weights, it['qty'])
        typ = it['type']
        for r in range(k):
            need = alloc[r]
            if not need: continue
            cl_count = max(1, int(math.sqrt(need) * (1.2 - params['cluster'])))
            cl = [region_cells[r][rng_item.randrange(len(region_cells[r]))] for _ in range(cl_count)]
            cl = [(float(grid.X[tuple(c)]), float(grid.Z[tuple(c)])) for c in cl]
            if it['level'] <= 2 and r == 0: cl = [spawn] * max(1, cl_count) + cl
            sigma = max(fp.get('r', fp.get('hl', 1)) * 3, math.sqrt(len(region_cells[r])) * grid.g * params['sigma'])
            for idx in range(need):
                done = False
                # Part of the smallest items waits around the player's start, so a new hole has food right away.
                starter = it['level'] <= 2 and r == 0 and idx < max(10, need * .4)
                for tr in range(900):
                    u = rng_item.random()
                    if starter and tr < 300:
                        x, z = rng_item.gauss(spawn[0], 16), rng_item.gauss(spawn[1], 16)
                    elif tr < 260 and typ == 'Xe' and paths and u < .9:
                        path = paths[rng_item.randrange(len(paths))]; a = rng_item.randrange(max(1, len(path) - 1)); b = min(a + 1, len(path) - 1)
                        m = rng_item.random(); px = path[a][0] + (path[b][0] - path[a][0]) * m; pz = path[a][1] + (path[b][1] - path[a][1]) * m
                        dx, dz = path[b][0] - path[a][0], path[b][1] - path[a][1]; l = math.hypot(dx, dz) or 1
                        o = rng_item.choice((-1, 1)) * (road_w / 2 + fp['hw'] + rng_item.uniform(.5, 3))
                        x, z = px - dz / l * o, pz + dx / l * o
                    elif tr < 500 and u < params['cluster'] + .25:
                        c = cl[rng_item.randrange(len(cl))]
                        x, z = rng_item.gauss(c[0], sigma), rng_item.gauss(c[1], sigma)
                    else:
                        cells_r = region_cells[r] if tr < 700 else cells
                        c = cells_r[rng_item.randrange(len(cells_r))]
                        x, z = float(grid.X[tuple(c)]) + rng_item.uniform(-grid.g / 2, grid.g / 2), float(grid.Z[tuple(c)]) + rng_item.uniform(-grid.g / 2, grid.g / 2)
                    if typ == 'Xe':
                        dx, dz = nearest_road(paths, x, z) if paths else (1, 0); yaw = math.atan2(dz, dx)
                    elif typ in ('Nhà', 'Công trình'):
                        dx, dz = nearest_road(paths, x, z) if paths else (1, 0)
                        yaw = round(math.atan2(dz, dx) / (math.pi / 2)) * (math.pi / 2)
                    else: yaw = rng_item.uniform(0, 2 * math.pi)
                    p = dict(fp, x=x, z=z, yaw=yaw, it=it)
                    pts_ = sample_points(p, grid.g)
                    if not all(grid.ok(grid.inner, *q) for q in pts_): continue
                    if it['level'] >= 4 and any(grid.ok(grid.road, *q) for q in pts_): continue
                    keep = keep_big if it['level'] >= 4 else keep_small
                    extent = p['r'] if p['kind'] == 'circle' else math.hypot(p['hl'], p['hw'])
                    if any(math.hypot(x - s[0], z - s[1]) < rr + extent for s, rr in keep): continue
                    if next(hash_.hits(p), None) is not None: continue
                    hash_.add(p); placed.append(p); seq += 1; done = True
                    break
                if not done:
                    return None, f"hết chỗ khi đặt {it['model']} (đã đặt {seq} item)"

    # Decoration: its own stream, never counted, and placed last so it cannot move a gameplay item.
    deco = []
    for _ in range(60):
        c = cells[rng_deco.randrange(len(cells))]
        x, z = float(grid.X[tuple(c)]), float(grid.Z[tuple(c)])
        if not grid.ok(grid.road, x, z): deco.append(dict(kind=rng_deco.choice(('grass', 'pebble', 'puddle')), position=[round(x, 2), 0.0, round(z, 2)]))
    return dict(polygon=poly, grid=grid, placed=placed, centres=centres, paths=paths, road_w=road_w, spawn=spawn, bots=bots, rid=rid, region_polys=region_polys, names=names, decorations=deco), None


# ------------------------------------------------------------------ validation (independent of the placement code path)
def validate(cfg, layout, seeds):
    grid, placed, poly = layout['grid'], layout['placed'], layout['polygon']
    res = {}
    actual = {}
    for p in placed: actual[p['it']['model']] = actual.get(p['it']['model'], 0) + 1
    res['counts'] = [dict(model=i['model'], level=i['level'], required=i['qty'], actual=actual.get(i['model'], 0), diff=actual.get(i['model'], 0) - i['qty']) for i in cfg['items']]
    res['total_required'] = sum(i['qty'] for i in cfg['items']); res['total_actual'] = len(placed)
    res['count_ok'] = all(c['diff'] == 0 for c in res['counts']) and res['total_required'] == res['total_actual']
    outside = 0
    for p in placed:
        pts = corners(p) if p['kind'] == 'rect' else [(p['x'] + p['r'] * math.cos(a * math.pi / 4), p['z'] + p['r'] * math.sin(a * math.pi / 4)) for a in range(8)]
        if not all(contains(poly, x, z) for x, z in pts): outside += 1
    res['outside'] = outside
    h = Hash(); collisions = 0
    for p in placed:
        collisions += sum(1 for _ in h.hits(p)); h.add(p)
    res['collisions'] = collisions
    res['on_road_big'] = sum(1 for p in placed if p['it']['level'] >= 4 and any(grid.ok(grid.road, *q) for q in sample_points(p, grid.g)))
    # Walkable ground: everything except footprints of level 4 and up.
    blocked = np.zeros_like(grid.mask); occupied = 0.0
    for p in placed:
        occupied += (p['hl'] * 2 * p['hw'] * 2) if p['kind'] == 'rect' else math.pi * p['r'] ** 2
        if p['it']['level'] >= 4:
            for q in sample_points(p, grid.g):
                i, j = grid.ij(*q)
                if 0 <= i < grid.h and 0 <= j < grid.w: blocked[i, j] = True
    free = grid.mask & ~blocked
    res['occupied_m2'] = round(occupied); res['map_area_m2'] = round(poly_area(poly)); res['walkable_ratio'] = round(float(free.sum()) / float(grid.mask.sum()), 3)
    si, sj = grid.ij(*layout['spawn'])
    seen = np.zeros_like(free); stack = [(si, sj)]
    if free[si, sj]: seen[si, sj] = True
    while stack:
        i, j = stack.pop()
        for a, b in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)):
            if 0 <= a < grid.h and 0 <= b < grid.w and free[a, b] and not seen[a, b]: seen[a, b] = True; stack.append((a, b))
    res['route_ok'] = all(grid.ok(seen, *c) for c in layout['centres'])
    res['spawn_ok'] = bool(seen[si, sj]) and all(grid.ok(seen, *b) for b in layout['bots'])
    res['free_reachable_ratio'] = round(float(seen.sum()) / max(1.0, float(free.sum())), 3)
    near = sum(1 for p in placed if p['it']['level'] == 1 and math.hypot(p['x'] - layout['spawn'][0], p['z'] - layout['spawn'][1]) < 45)
    res['level1_near_spawn'] = near
    res['start_ok'] = near >= min(8, next(i['qty'] for i in cfg['items'] if i['level'] == 1))
    res['geometry_ok'] = all((res['count_ok'], outside == 0, collisions == 0, res['on_road_big'] == 0, res['route_ok'], res['spawn_ok'], res['start_ok']))
    return res


def goal_check(cfg):
    out = []
    models = {i['model']: i for i in cfg['items']}
    for model, need in cfg['goals']:
        if not model: continue
        it = models.get(model)
        out.append(dict(model=model, required=need, available=it['qty'] if it else None, ok=bool(it) and it['qty'] >= (need or 0)))
    return out


def growth(cfg, share=1.0, cost=3.0):
    def xp_for(l): return round(cost * (1.2 * (l - 1) ** 2 + 1.75 * (l - 1)))
    def cap(l): return (.9 + .31 * (l - 1)) * 1.9
    level, xp = 1, xp_for(1); stuck = None
    for it in sorted(cfg['items'], key=lambda i: i['size']):
        need = it['size'] + (BUILDING_EXTRA if it['type'] in ('Nhà', 'Công trình') else 0)
        if cap(level) < need: stuck = it; break
        pts = max(1, round(.8 * it['size'] ** 1.6))
        for _ in range(round(it['qty'] * share)):
            xp += pts
            while xp >= xp_for(level + 1): level += 1
    uneaten = sum(i['qty'] for i in cfg['items'] if stuck and i['size'] >= stuck['size'])
    return dict(level=level, capacity=round(cap(level), 1), stuck_at=stuck['model'] if stuck else None, stuck_needs=round(stuck['size'] + (BUILDING_EXTRA if stuck['type'] in ('Nhà', 'Công trình') else 0), 2) if stuck else None, uneatable=uneaten)


# ------------------------------------------------------------------ output
def draw(cfg, layout, path, size=1400):
    poly = layout['polygon']; xs = [p[0] for p in poly]; zs = [p[1] for p in poly]
    span = max(max(xs) - min(xs), max(zs) - min(zs)) * 1.06; s = size / span
    cx, cz = (max(xs) + min(xs)) / 2, (max(zs) + min(zs)) / 2
    tx = lambda x, z: (size / 2 + (x - cx) * s, size / 2 - (z - cz) * s)
    img = Image.new('RGB', (size, size), (120, 170, 225)); d = ImageDraw.Draw(img)
    d.polygon([tx(*p) for p in poly], fill=GROUND_COLOUR[int(cfg['id'].split()[1])], outline=(255, 255, 255))
    for rp in layout['region_polys']:
        if len(rp) > 2: d.line([tx(*p) for p in rp] + [tx(*rp[0])], fill=(90, 90, 95), width=1)
    for path_ in layout['paths']: d.line([tx(*p) for p in path_], fill=(245, 240, 225), width=max(2, int(layout['road_w'] * s)), joint='curve')
    for p in sorted(layout['placed'], key=lambda p: p['it']['level']):
        col = LEVEL_COLOUR[p['it']['level'] - 1]
        if p['kind'] == 'rect': d.polygon([tx(*c) for c in corners(p)], fill=col, outline=(40, 40, 40))
        else:
            x, y = tx(p['x'], p['z']); r = max(1.5, p['r'] * s)
            d.ellipse((x - r, y - r, x + r, y + r), fill=col, outline=(40, 40, 40))
    for b in layout['bots']:
        x, y = tx(*b); d.ellipse((x - 7, y - 7, x + 7, y + 7), fill=(255, 140, 0), outline=(0, 0, 0))
    x, y = tx(*layout['spawn']); d.ellipse((x - 10, y - 10, x + 10, y + 10), fill=(0, 0, 0), outline=(70, 170, 255), width=3)
    img.save(path)


def write_variant(cfg, variant, shape, layout, seeds, res, folder, base_seed):
    os.makedirs(folder, exist_ok=True)
    grid, rows = layout['grid'], []
    for n, p in enumerate(sorted(layout['placed'], key=lambda p: (p['it']['level'], p['x'], p['z'])), 1):
        i, j = grid.ij(p['x'], p['z'])
        rows.append(dict(instanceId=f'item_{n:05d}', prefabId=p['it']['model'], itemLevel=p['it']['level'], regionId='ABCDEFG'[int(layout['rid'][i, j])],
                         position=[round(p['x'], 2), 0.0, round(p['z'], 2)], rotationY=round(math.degrees(p['yaw']) % 360, 1), scale=[1.0, 1.0, 1.0], seed=seeds['ItemPlacementSeed'],
                         footprint=dict(kind='circle', radius=round(p['r'], 3)) if p['kind'] == 'circle' else dict(kind='rect', length=round(p['hl'] * 2, 3), width=round(p['hw'] * 2, 3)), status='valid'))
    region_counts = {}
    for r in rows: region_counts.setdefault(r['regionId'], {}).setdefault(r['prefabId'], 0); region_counts[r['regionId']][r['prefabId']] += 1
    data = dict(mapId=cfg['id'], theme=cfg['theme'], scene=cfg['scene'], variant=variant, shape=shape, seeds=seeds,
                boundary=[[round(x, 2), round(z, 2)] for x, z in layout['polygon']],
                regions=[dict(id='ABCDEFG'[i], name=layout['names'][i], centre=[round(layout['centres'][i][0], 2), round(layout['centres'][i][1], 2)], polygon=layout['region_polys'][i], items=region_counts.get('ABCDEFG'[i], {})) for i in range(len(layout['names']))],
                roads=[dict(width=round(layout['road_w'], 1), path=[[round(x, 2), round(z, 2)] for x, z in p]) for p in layout['paths']],
                playerSpawn=[round(layout['spawn'][0], 2), 0.0, round(layout['spawn'][1], 2)], botSpawns=[[round(b[0], 2), 0.0, round(b[1], 2)] for b in layout['bots']], decorations=layout['decorations'], validation=res)
    with open(os.path.join(folder, 'layout.json'), 'w', encoding='utf-8') as f: json.dump(data, f, ensure_ascii=False, indent=1)
    with open(os.path.join(folder, 'placements.json'), 'w', encoding='utf-8') as f: json.dump(rows, f, ensure_ascii=False, indent=0)
    with open(os.path.join(folder, 'placements.csv'), 'w', encoding='utf-8-sig') as f:
        f.write('instanceId,prefabId,itemLevel,regionId,x,y,z,rotationY,scaleX,scaleY,scaleZ,seed,status\n')
        for r in rows: f.write(f"{r['instanceId']},{r['prefabId']},{r['itemLevel']},{r['regionId']},{r['position'][0]},{r['position'][1]},{r['position'][2]},{r['rotationY']},1,1,1,{r['seed']},{r['status']}\n")
    draw(cfg, layout, os.path.join(folder, 'topdown.png'))
    return hashlib.sha256(json.dumps(rows, sort_keys=True).encode()).hexdigest()


def seeds_for(map_id, variant, attempt_no):
    base = int(hashlib.sha256(f'{map_id}|{variant}|{attempt_no}'.encode()).hexdigest()[:8], 16)
    return dict(MapSeed=base, ShapeSeed=base + 1, RegionSeed=base + 2, ItemPlacementSeed=base + 3, DecorationSeed=base + 4)


def build_variant(cfg, variant, shape, excel_area, log):
    params = VARIANTS[variant]
    inflated = sum(area_of(footprint(i, params['clearance'])) * i['qty'] for i in cfg['items'])
    tried_excel = None
    if excel_area > 0:
        # The workbook's own area, only worth trying when the footprints fit at all.
        if inflated < excel_area * .7:
            for a in range(SEEDS_PER_AREA):
                seeds = seeds_for(cfg['id'], variant, f'excel{a}')
                layout, err = attempt(cfg, variant, shape, excel_area, seeds, fixed_rect=len(cfg['zones']) == 1 and cfg['zones'][0]['shape'] == 'Chữ nhật')
                if layout:
                    res = validate(cfg, layout, seeds)
                    if res['geometry_ok']: return layout, res, seeds, excel_area, True, None
                    err = 'không đạt kiểm tra vị trí'
                tried_excel = err
        else:
            tried_excel = f'chân đế cần {inflated:,.0f} m², lớn hơn 70% của {excel_area:,.0f} m²'
    area = max(inflated / params['packing'], 6000.0)
    last = None
    for g in range(MAX_GROWTH):
        for a in range(SEEDS_PER_AREA):
            seeds = seeds_for(cfg['id'], variant, f'{g}.{a}')
            layout, err = attempt(cfg, variant, shape, area, seeds)
            if layout:
                res = validate(cfg, layout, seeds)
                if res['geometry_ok']: return layout, res, seeds, area, False, tried_excel
                err = f"kiểm tra vị trí: va chạm {res['collisions']}, ngoài biên {res['outside']}, đường {res['route_ok']}, spawn {res['spawn_ok']}, gần spawn {res['start_ok']}"
            last = err
        log(f'   {cfg["id"]} {variant}: {area:,.0f} m² chưa được ({last}), nới rộng')
        area *= GROWTH
    return None, None, None, area, False, tried_excel or last


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--source', required=True); ap.add_argument('--out', required=True); ap.add_argument('--maps', default='')
    args = ap.parse_args()
    os.makedirs(args.out, exist_ok=True)
    cfgs, notes = read_config(args.source)
    wanted = {int(x) for x in args.maps.split(',') if x}
    summary = []
    for cfg in cfgs:
        n = int(cfg['id'].split()[1])
        if wanted and n not in wanted: continue
        slug, _, shapes = THEME[n]
        out = dict(id=cfg['id'], theme=cfg['theme'], scene=cfg['scene'], excel_area=round(cfg['area']), zones=len(cfg['zones']), qty=cfg['qty'], total=sum(cfg['qty']), issues=cfg['issues'], goals=goal_check(cfg), variants=[],
                   growth_all=growth(cfg, 1.0), growth_60=growth(cfg, .6), footprint_m2=round(sum((i['size'] ** 2 if i['type'] in ('Nhà', 'Công trình') else (i['size'] ** 2 * .45 if i['type'] == 'Xe' else i['size'] ** 2 * .785)) * i['qty'] for i in cfg['items'])),
                   tris=sum(TRIS.get(i['type'], 1000) * i['qty'] for i in cfg['items']), slug=slug)
        cost = 3.0
        while cost > .2 and growth(cfg, .6, round(cost, 2))['stuck_at']: cost -= .05
        out['cost_needed'] = round(cost, 2) if cost > .2 else None
        for (variant, shape) in zip(VARIANTS, shapes):
            t0 = time.time()
            layout, res, seeds, area, in_excel, why = build_variant(cfg, variant, shape, cfg['area'], lambda s: print(s, flush=True))
            folder = os.path.join(args.out, f'map{n:02d}_{slug}', variant)
            if layout:
                digest = write_variant(cfg, variant, shape, layout, seeds, res, folder, 0)
                again, res2, _, _, _, _ = build_variant(cfg, variant, shape, cfg['area'], lambda s: None) if variant == 'A_Balanced' else (None, None, None, None, None, None)
                same = None
                if again:
                    tmp = dict(cfg)
                    rows = [(p['it']['model'], round(p['x'], 4), round(p['z'], 4), round(p['yaw'], 5)) for p in sorted(again['placed'], key=lambda p: (p['it']['level'], p['x'], p['z']))]
                    rows0 = [(p['it']['model'], round(p['x'], 4), round(p['z'], 4), round(p['yaw'], 5)) for p in sorted(layout['placed'], key=lambda p: (p['it']['level'], p['x'], p['z']))]
                    same = rows == rows0
                out['variants'].append(dict(variant=variant, shape=shape, area=round(area), fits_excel_area=in_excel, excel_area_reason=why, seeds=seeds, digest=digest[:16], reproducible=same, validation=res, width=round(max(p[0] for p in layout['polygon']) - min(p[0] for p in layout['polygon'])), depth=round(max(p[1] for p in layout['polygon']) - min(p[1] for p in layout['polygon'])), seconds=round(time.time() - t0, 1)))
                print(f"{cfg['id']} {variant} {shape}: {area:,.0f} m2 excel={in_excel} ok={res['geometry_ok']} {out['variants'][-1]['seconds']}s", flush=True)
            else:
                out['variants'].append(dict(variant=variant, shape=shape, area=None, fits_excel_area=False, excel_area_reason=why, validation=None))
                print(f"{cfg['id']} {variant} {shape}: FAILED {why}", flush=True)
        area_ok = bool(out['variants']) and any(v['fits_excel_area'] for v in out['variants'])
        goals_ok = all(g['ok'] for g in out['goals'])
        out['reasons'] = []
        if not cfg['zones']: out['reasons'].append('Excel chưa có khu vực cho map này')
        elif not area_ok: out['reasons'].append('item không xếp vừa diện tích trong Excel')
        if not goals_ok: out['reasons'].append('mục tiêu vượt số item')
        if out['growth_60']['stuck_at']: out['reasons'].append('hố kẹt cỡ khi ăn 60% mỗi loại')
        if cfg['issues']: out['reasons'].append('dữ liệu item cần sửa')
        out['pass'] = not out['reasons']
        summary.append(out)
        with open(os.path.join(args.out, 'report.json'), 'w', encoding='utf-8') as f: json.dump(dict(notes=notes, maps=summary), f, ensure_ascii=False, indent=1)
    print('finished', flush=True)


if __name__ == '__main__':
    sys.exit(main())
