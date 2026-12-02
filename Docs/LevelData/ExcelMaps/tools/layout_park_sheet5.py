# -*- coding: utf-8 -*-
"""Map 10 (amusement park) laid out from page 5 of the RC85 sheet, second version (asked 2026-12-02):

  item level 1   (1400): plant pot 350, children 350, popcorn 350, gift box 350 (Map 8's model)
  item level 2   (160) : food cart "1" 80, rocking horse 80
  item level 3   (230) : bumper car 30, fence 200 (the edge wall, 1 point)
  item level 5   (45)  : Ferris wheel "1"
  item level 7   (20)  : food cart "2" 10, carousel "1" 10
  item level 9   (20)  : game booth
  item level 10  (20)  : carousel "2" (falls in one piece: carousel_whole_10)
  item level 12  (10)  : fairy-tale castle "1" (Map 9's model)
  item level 13  (20)  : Ferris wheel "2" 10, fairy-tale castle "2" 10
"1" and "2" are the same model, small and big. The sheet's notes:
  - the edge of the map has only the fence and a few items;
  - the fence is laid out lengthwise (200 long pieces round the edge, not 650 short ones);
  - popcorn and gift boxes are heaped up together, in piles (one layer, a few more pieces lying on top);
  - bumper cars and small food carts stand side by side in groups of 5;
  - the carousel "1" drops horse by horse, the Ferris wheels cabin by cabin (each +1): that is in the models.

  ZONES_OUT=Temp/park_zones.npz LEVEL_XLSX=Docs/LevelData/LevelConfig_trang5.xlsx python layout_auto.py <map>   (zones)
  python layout_park_sheet5.py <map> [--zones Temp/park_zones.npz] [--base <unity_level.json with the walls>]

Writes LayoutDemo/<map>/A_Natural/unity_level.json (walls rebuilt as the 200 fence pieces, island and settings kept from
--base, default the file there) and layout_park_sheet5.png.
"""
import argparse, json, math, os, random, sys
from collections import Counter
import cv2, numpy as np

ap = argparse.ArgumentParser()
ap.add_argument('map')
ap.add_argument('--zones', default='Temp/park_zones.npz')
ap.add_argument('--base', default='')
ap.add_argument('--seed', type=int, default=20261202)
a = ap.parse_args()

OUT = f'Docs/LevelData/LayoutDemo/{a.map}/A_Natural'
F = os.path.join(OUT, 'unity_level.json')
base = json.load(open(a.base or F, encoding='utf-8'))
rng = random.Random(a.seed)
nrng = np.random.default_rng(a.seed)

# ------------------------------------------------------------------ items (sheet page 5, v2)
# key: (prefab, item level, count, longest side m, footprint (L, W) m, type, height m). Each level's widest thing is
# narrower than every thing of a higher level (LevelGrowth caps a size under the next level's smallest thing). Footprints scale with the length
# from the in-game measurements of 2026-11-30 (Dump Item Points); gift box and castle from their .glb proportions.
def scaled(foot_at, at_len, new_len): return (round(foot_at[0] * new_len / at_len, 2), round(foot_at[1] * new_len / at_len, 2))
ITEMS = {
    'pot':       ('ticket_10',           1, 350, 1.4,  (1.4, 1.4),                         'Đồ vật', 1.4),
    'child':     ('children_10',         1, 350, 1.4,  (1.4, 1.24),                        'người', 1.6),
    'popcorn':   ('popcorn_bucket_10',   1, 350, 1.5,  (1.5, 1.5),                         'Đồ vật', 2.0),
    'gift':      ('gift_box_08',         1, 350, 1.4,  (1.4, 1.4),                         'Đồ vật', 1.74),
    'cart1':     ('food_cart_10',        2, 80,  2.4,  (2.4, 1.52),                        'Xe', 2.0),
    'horse':     ('carousel_horse_10',   2, 80,  2.4,  scaled((4.5, 4.2), 4.5, 2.4),       'Đồ vật', 2.0),
    'bumper':    ('bumper_car_10',       3, 30,  3.2,  (3.2, 2.24),                        'Xe', 2.0),
    'ferris1':   ('ferris_wheel_10',     5, 45,  5.5,  scaled((24.0, 13.7), 28.0, 5.5),    'Nhà', 6.0),
    'cart2':     ('food_cart_10',        7, 10,  6.5,  scaled((2.4, 1.52), 2.4, 6.5),      'Xe', 5.2),
    'carousel1': ('carousel_10',         7, 10,  5.5,  (5.5, 5.5),                         'Nhà', 6.2),
    'booth':     ('game_booth_10',       9, 20,  8.0,  scaled((6.5, 3.5), 6.5, 8.0),       'Nhà', 6.2),
    'carousel2': ('carousel_whole_10',   10, 20, 10.0, (10.0, 10.0),                       'Nhà', 11.0),
    'castle1':   ('fairytale_castle_09', 12, 10, 14.0, (14.0, 11.9),                       'Nhà', 16.0),
    'ferris2':   ('ferris_wheel_10',     13, 10, 28.0, (24.0, 13.7),                       'Nhà', 28.0),
    'castle2':   ('fairytale_castle_09', 13, 10, 20.0, (20.0, 17.0),                       'Nhà', 23.0),
}
FENCES, FENCE_LEVEL = 200, 3
PREFAB = {k: v[0] for k, v in ITEMS.items()}
LEVEL = {k: v[1] for k, v in ITEMS.items()}
COUNT = {k: v[2] for k, v in ITEMS.items()}
SIZE = {k: v[3] for k, v in ITEMS.items()}
FOOT = {k: v[4] for k, v in ITEMS.items()}
TYPE = {k: v[5] for k, v in ITEMS.items()}
HEIGHT = {k: v[6] for k, v in ITEMS.items()}

# ------------------------------------------------------------------ zones (picture space, as layout_auto.py)
Z = np.load(a.zones)
land, walk = Z['land'], Z['walk']
mpp, map_w, map_d = float(Z['mpp']), float(Z['map_w']), float(Z['map_d'])
H, W = land.shape
lots = [dict(cx=l[0], cy=l[1], w=l[2], h=l[3], ang=l[4], area=l[5], mask=m) for l, m in zip(Z['lots'], Z['lot_masks'])]
edge_m = Z['edge_far'] * mpp                               # metres from the island's edge
walk_d = cv2.distanceTransform((~walk).astype(np.uint8), cv2.DIST_L2, 5) * mpp
def world(px, py): return -(px / W - .5) * map_w, -(.5 - py / H) * map_d
def pic(x, z): return (-x / map_w + .5) * W, (.5 + z / map_d) * H
def inner(mask, metres): return cv2.erode(mask.astype(np.uint8), np.ones((int(2 * metres / mpp) | 1,) * 2, np.uint8)) > 0
lot_id = np.full((H, W), -1, np.int16)
for i, l in enumerate(lots): lot_id[l['mask']] = i
in_lots = lot_id >= 0
# The edge band: only the fence and a few items (sheet note).
EDGE_KEEP = 9.0
EDGE_FEW = .02                                             # share of the small things allowed in the band

# ------------------------------------------------------------------ placing
placed = []
taken = np.zeros((H, W), np.uint8)
def footprint(px, py, key, yaw, grow=0.0):
    L, Wd = FOOT[key]
    return cv2.boxPoints(((float(px), float(py)), (L / mpp + 2 * grow / mpp, Wd / mpp + 2 * grow / mpp), -float(yaw))).astype(np.int32)
def fits(px, py, key, yaw, area=None, gap=.4, edge=EDGE_KEEP):
    if not (0 <= px < W and 0 <= py < H) or taken[int(py), int(px)]: return False
    poly = footprint(px, py, key, yaw, gap)
    x0, y0 = poly.min(0); x1, y1 = poly.max(0) + 1
    if x0 < 0 or y0 < 0 or x1 > W or y1 > H: return False
    m = np.zeros((y1 - y0, x1 - x0), np.uint8); cv2.fillPoly(m, [poly - (x0, y0)], 1); sel = m > 0
    if not sel.any() or taken[y0:y1, x0:x1][sel].any(): return False
    if not land[y0:y1, x0:x1][sel].all() or edge_m[y0:y1, x0:x1][sel].min() < edge: return False
    if area is not None and not area[y0:y1, x0:x1][sel].all(): return False
    return True
def put(px, py, key, yaw, role='', y=0.0, pile=0, mark=True):
    px, py, yaw = float(px), float(py), float(yaw)
    if mark: cv2.fillPoly(taken, [footprint(px, py, key, yaw)], 1)
    x, z = world(px, py)
    placed.append(dict(key=key, px=px, py=py, x=round(x, 2), z=round(z, 2), yaw=round((yaw + 180) % 360, 1), pyaw=yaw, role=role,
                       y=round(float(y), 3), pile=pile))
    return placed[-1]
def count(key): return sum(1 for p in placed if p['key'] == key)
def left(key): return COUNT[key] - count(key)
def share(total, weights):
    w = np.array(weights, float); raw = total * w / w.sum(); b = np.floor(raw).astype(int)
    for i in np.argsort(-(raw - b))[:total - b.sum()]: b[i] += 1
    return b.tolist()
def unit(deg): r = math.radians(deg); return math.cos(r), math.sin(r)
def along(deg): return -deg
def camera_yaw(pyaw):
    return min((pyaw + 90 * q for q in range(4)), key=lambda y: abs((-(y + 180) - 220 + 180) % 360 - 180))
def put_row(key, cells, yaw, role, gap=.15, edge=EDGE_KEEP):
    n = 0
    for qx, qy in cells:
        if left(key) <= 0: break
        if fits(qx, qy, key, yaw, None, gap, edge): put(qx, qy, key, yaw, role); n += 1
    return n

# ------------------------------------------------------------------ 1) landmarks: k-means spots over the lots
def spots_in_lot(l, k, key, gap, avoid_m):
    free = inner(l['mask'], .8) & (taken == 0) & (edge_m > EDGE_KEEP)
    ys, xs = np.nonzero(free)
    if len(xs) < 50 or k <= 0: return 0
    pts = np.stack([xs, ys], 1).astype(np.float32)
    sub = pts[nrng.choice(len(pts), min(len(pts), 6000), replace=False)]
    _, _, cen = cv2.kmeans(sub, min(k, len(sub)), None, (cv2.TERM_CRITERIA_EPS + cv2.TERM_CRITERIA_MAX_ITER, 40, .5), 6, cv2.KMEANS_PP_CENTERS)
    got = 0
    step = max(1, int(1.0 / mpp))
    grid = pts[(pts[:, 0] % step == 0) & (pts[:, 1] % step == 0)]
    for cx, cy in sorted(cen.tolist(), key=lambda c: math.dist(c, (l['cx'], l['cy']))):
        if left(key) <= 0: break
        d2 = (grid[:, 0] - cx) ** 2 + (grid[:, 1] - cy) ** 2
        for j in np.argsort(d2)[:3000]:
            if d2[j] * mpp * mpp > 900: break
            px, py = grid[j]
            if any(math.dist((px, py), (p['px'], p['py'])) * mpp < avoid_m for p in placed if p['role'] == 'landmark'): continue
            turns = (-l['ang'], -l['ang'] + 90)
            if PREFAB[key] == 'ferris_wheel_10':
                f = camera_yaw(-l['ang']); turns = (f, f + 90)
            yaw = next((y for y in turns if fits(px, py, key, y, l['mask'], gap)), None)
            if yaw is not None: put(px, py, key, yaw, 'landmark'); got += 1; break
    return got
def roomiest():
    return sorted(lots, key=lambda l: -((l['mask'] & (taken == 0)).sum() / (1 + sum(1 for p in placed if p['role'] == 'landmark' and lot_id[int(p['py']), int(p['px'])] == lots.index(l)))))
areas = [l['area'] for l in lots]
# Biggest first; each kind shared over the lots by area, so every part of the island has its landmarks.
for key, gap, avoid in (('ferris2', 3.0, 30), ('castle2', 3.0, 26), ('castle1', 3.0, 22), ('carousel2', 4.0, 14),
                        ('carousel1', 4.0, 12), ('ferris1', 2.5, 10)):
    for l, k in sorted(zip(lots, share(COUNT[key], areas)), key=lambda t: -t[0]['area']): spots_in_lot(l, k, key, gap, avoid)
    for _ in range(COUNT[key]):
        if left(key) <= 0: break
        for l in roomiest():
            if spots_in_lot(l, 1, key, gap * .7, avoid * .7): break

# Rocking horses round the carousels (2 each), facing them; the rest in little rows of 4.
carousels = [p for p in placed if p['key'] in ('carousel1', 'carousel2')]
for rnd in range(2):
    for c in carousels:
        if left('horse') <= 0: break
        R = (FOOT[c['key']][0] / 2 + FOOT['horse'][1] / 2 + 1.2) / mpp
        start = rng.uniform(0, 360)
        for k in range(12):
            ang = start + rnd * 160 + k * 30; ux, uy = unit(ang)
            px, py = c['px'] + ux * R, c['py'] + uy * R
            if fits(px, py, 'horse', along(ang + 90), in_lots, .4): put(px, py, 'horse', along(ang + 90), 'statue'); break

# ------------------------------------------------------------------ 2) along the walkway edges: booths, carts
edge_lot = in_lots & (walk_d > .6) & (walk_d < 1.6) & (edge_m > EDGE_KEEP)
edge_any = land & ~walk & (walk_d > .6) & (walk_d < 1.6) & (edge_m > EDGE_KEEP)
def edge_dir(px, py):
    r = int(4 / mpp); y0, y1, x0, x1 = max(0, int(py) - r), min(H, int(py) + r), max(0, int(px) - r), min(W, int(px) + r)
    gy, gx = np.gradient(walk_d[y0:y1, x0:x1])
    nx, ny = float(gx.mean()), float(gy.mean()); n = math.hypot(nx, ny) or 1
    nx, ny = nx / n, ny / n
    return math.degrees(math.atan2(nx, -ny)), (nx, ny)
def row_along(px, py, key, n, gap_m, back_m, area):
    t, (nx, ny) = edge_dir(px, py); tx, ty = unit(t)
    L, Wd = FOOT[key]
    yaw = along(t)
    if PREFAB[key] == 'game_booth_10':
        yaw = camera_yaw(yaw)
        if round((yaw - along(t)) / 90) % 2: L, Wd = Wd, L
    cx, cy = px + nx * (Wd / 2 + back_m) / mpp, py + ny * (Wd / 2 + back_m) / mpp
    cells = [(cx + tx * (i - (n - 1) / 2) * (L + gap_m) / mpp, cy + ty * (i - (n - 1) / 2) * (L + gap_m) / mpp) for i in range(n)]
    return [(qx, qy, yaw) for qx, qy in cells if fits(qx, qy, key, yaw, area, .3)]
def rows_on_edges(key, n_row, gap_m, back_m, mask, role, min_row=2):
    """Rows of n_row along the walkway edges, each as far from the other rows of this kind as it can be."""
    rows = []
    ys, xs = np.nonzero(mask)
    cand = nrng.choice(len(xs), min(len(xs), 4000), replace=False)
    n_ = n_row
    while left(key) > 0 and n_ >= min_row:
        want = min(n_, left(key))
        best = None
        for j in cand:
            px, py = xs[j], ys[j]
            far = min([math.dist((px, py), r) for r in rows] + [1e9]) * mpp
            if best is not None and far <= best[0]: continue
            cells = row_along(px, py, key, want, gap_m, back_m, in_lots if mask is edge_lot else None)
            if len(cells) == want: best = (far, px, py, cells)
        if not best: n_ -= 1; continue
        rows.append((best[1], best[2]))
        for qx, qy, t in best[3]: put(qx, qy, key, t, role)
    return rows
rows_on_edges('booth', 4, .4, .3, edge_lot, 'midway')
cart2_rows = rows_on_edges('cart2', 2, 1.2, .2, edge_any, 'street')
cart1_rows = rows_on_edges('cart1', 5, .5, .2, edge_any, 'street', min_row=5)      # groups of 5, side by side

# Bumper cars: groups of 5 side by side in the lots (a little row each), spread apart.
def group_cells(px, py, ang, key, n, gap_m):
    L, Wd = FOOT[key]; ux, uy = unit(ang); vx, vy = -uy, ux
    return [(px + (i - (n - 1) / 2) * (Wd + gap_m) / mpp * vx, py + (i - (n - 1) / 2) * (Wd + gap_m) / mpp * vy) for i in range(n)]
groups5 = []
while left('bumper') > 0:
    n = min(5, left('bumper'))
    ys, xs = np.nonzero(inner(in_lots, 1.5) & (taken == 0) & (edge_m > EDGE_KEEP))
    if not len(xs): break
    best = None
    for j in nrng.choice(len(xs), min(len(xs), 600), replace=False):
        px, py = xs[j], ys[j]; l = lots[lot_id[py, px]]
        cells = group_cells(px, py, l['ang'], 'bumper', n, .5)
        if all(fits(qx, qy, 'bumper', along(l['ang']), in_lots, .3) for qx, qy in cells):
            far = min([math.dist((px, py), g) for g in groups5] + [1e9])
            if best is None or far > best[0]: best = (far, px, py, cells, along(l['ang']))
    if not best: break
    groups5.append(best[1:3])
    for qx, qy in best[3]: put(qx, qy, 'bumper', best[4] + rng.uniform(-6, 6), 'group5')

# ------------------------------------------------------------------ 3) piles of popcorn and gift boxes
# One layer of 7 (a ring of 6 round one) touching each other, 3 more lying in the hollows on top; popcorn and gift
# boxes mixed in every pile, a little askew. 70 piles of 10 = 350 + 350.
PILE_R = 2.6                                               # metres, the footprint kept for a pile
pile_no = 0
def pile_at(px, py):
    global pile_no
    pile_no += 1
    kinds = ['popcorn'] * 5 + ['gift'] * 5
    rng.shuffle(kinds)
    pitch = 1.55 / mpp
    turn = rng.uniform(0, 60)
    bottom = [(px, py)] + [(px + math.cos(math.radians(turn + 60 * k)) * pitch, py + math.sin(math.radians(turn + 60 * k)) * pitch) for k in range(6)]
    heights = []
    for k, (qx, qy) in enumerate(bottom):
        jx, jy = rng.uniform(-.12, .12) / mpp, rng.uniform(-.12, .12) / mpp
        put(qx + jx, qy + jy, kinds[k], rng.uniform(0, 360), 'pile', 0.0, pile_no, mark=False)
        heights.append(HEIGHT[kinds[k]])
    # On top: in the hollow between the middle one and two neighbours, resting on the tallest of the three.
    for t, k in enumerate(rng.sample(range(6), 3)):
        a_, b_ = bottom[1 + k], bottom[1 + (k + 1) % 6]
        qx, qy = (px + a_[0] + b_[0]) / 3, (py + a_[1] + b_[1]) / 3
        y = max(heights[0], heights[1 + k], heights[1 + (k + 1) % 6]) - .15
        put(qx, qy, kinds[7 + t], rng.uniform(0, 360), 'pile', y, pile_no, mark=False)
    cv2.circle(taken, (int(px), int(py)), int(PILE_R / mpp), 1, -1)
def pile_fits(px, py, edge=EDGE_KEEP):
    r = int((PILE_R + .3) / mpp)
    y0, y1, x0, x1 = int(py) - r, int(py) + r + 1, int(px) - r, int(px) + r + 1
    if y0 < 0 or x0 < 0 or y1 > H or x1 > W: return False
    m = np.zeros((y1 - y0, x1 - x0), np.uint8); cv2.circle(m, (r, r), r, 1, -1); sel = m > 0
    return not taken[y0:y1, x0:x1][sel].any() and land[y0:y1, x0:x1][sel].all() and edge_m[y0:y1, x0:x1][sel].min() >= edge
piles = []
mx = edge_m.max()
n_piles = min(COUNT['popcorn'], COUNT['gift']) // 5
for _ in range(n_piles):
    ys, xs = np.nonzero(land & (taken == 0) & (edge_m > EDGE_KEEP + PILE_R) & ~walk)
    if not len(xs): break
    best = None
    for j in nrng.choice(len(xs), min(len(xs), 1200), replace=False):
        px, py = xs[j], ys[j]
        if not pile_fits(px, py): continue
        far = min([math.dist((px, py), p) for p in piles] + [1e9]) * mpp
        score = edge_m[py, px] / mx * 30 + min(far, 30)          # the middle first, the piles spread out
        if best is None or score > best[0]: best = (score, px, py)
    if not best: break
    piles.append(best[1:]); pile_at(*best[1:])

# ------------------------------------------------------------------ 4) plant pots and children
# a. Plant pots: dashes of 3 down the middle of the walkways (the size-1 hole's trail).
def thin(mask):
    img = mask.astype(np.uint8).copy()
    while True:
        changed = False
        for step in (0, 1):
            P = np.pad(img, 1)
            n = [P[:-2, 1:-1], P[:-2, 2:], P[1:-1, 2:], P[2:, 2:], P[2:, 1:-1], P[2:, :-2], P[1:-1, :-2], P[:-2, :-2]]
            B = sum(x.astype(np.int16) for x in n)
            A = sum(((n[i] == 0) & (n[(i + 1) % 8] == 1)).astype(np.int16) for i in range(8))
            c = (n[0] * n[2] * n[4] == 0) & (n[2] * n[4] * n[6] == 0) if step == 0 else (n[0] * n[2] * n[6] == 0) & (n[0] * n[4] * n[6] == 0)
            kill = (img == 1) & (B >= 2) & (B <= 6) & (A == 1) & c
            if kill.any(): img[kill] = 0; changed = True
        if not changed: return img > 0
import heapq
q = 4
small_walk = cv2.resize((walk & (edge_m > EDGE_KEEP)).astype(np.uint8), (W // q, H // q), interpolation=cv2.INTER_NEAREST) > 0
mid = thin(cv2.erode(small_walk.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0)
sy_, sx_ = np.nonzero(mid)
line_m = len(sx_) * q * mpp
DASH, PITCH = 3, 2.4
n_trail = int(COUNT['pot'] * .9)
period = max(DASH * PITCH * 1.5, line_m / (n_trail / DASH))
idx = {(x, y): i for i, (x, y) in enumerate(zip(sx_, sy_))}
geo = np.full(len(sx_), np.inf)
cx0, cy0 = W / 2 / q, H / 2 / q
for start in sorted(range(len(sx_)), key=lambda i: (sx_[i] - cx0) ** 2 + (sy_[i] - cy0) ** 2):
    if np.isfinite(geo[start]): continue
    geo[start] = 0; heap = [(0.0, start)]
    while heap:
        g, i = heapq.heappop(heap)
        if g > geo[i]: continue
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                j = idx.get((sx_[i] + dx, sy_[i] + dy))
                if j is not None:
                    ng = g + math.hypot(dx, dy) * q * mpp
                    if ng < geo[j]: geo[j] = ng; heapq.heappush(heap, (ng, j))
trail = []
for i in np.argsort(geo):
    if left('pot') <= COUNT['pot'] - n_trail: break
    if geo[i] % period > (DASH - .5) * PITCH: continue
    px, py = (sx_[i] + .5) * q, (sy_[i] + .5) * q
    if any(math.dist((px, py), t) * mpp < PITCH * .95 for t in trail[-400:]): continue
    near = np.hypot(sx_ - sx_[i], sy_ - sy_[i]) * q * mpp < 3
    pts = np.stack([sx_[near], sy_[near]], 1).astype(np.float32)
    t_ = math.degrees(math.atan2(*cv2.PCACompute(pts, mean=None)[1][0][::-1])) if len(pts) >= 3 else 0.0
    if fits(px, py, 'pot', along(t_), None, .3): put(px, py, 'pot', along(t_), 'trail'); trail.append((px, py))

# b. Children: queues at the ride entrances (5 at a small wheel, 8 at a big one, 4 at a carousel), one in front of
#    every booth.
def entrance(p):
    L, Wd = FOOT[p['key']]; r = max(L, Wd) / 2 + 2.0
    best = None
    for k in range(16):
        ux, uy = unit(k * 22.5); qx, qy = p['px'] + ux * r / mpp, p['py'] + uy * r / mpp
        if 0 <= qx < W and 0 <= qy < H and land[int(qy), int(qx)]:
            d = walk_d[int(qy), int(qx)]
            if best is None or d < best[0]: best = (d, qx, qy)
    return best[1:] if best else (p['px'], p['py'])
def queue_at(p, n):
    ex, ey = entrance(p)
    t, _ = edge_dir(ex, ey); tx, ty = unit(t)
    pitch_ = (FOOT['child'][0] + .35) / mpp
    for side in (1, -1):
        cells = [(ex + side * tx * k * pitch_, ey + side * ty * k * pitch_) for k in range(n)]
        if all(fits(qx, qy, 'child', along(t), None, .1) for qx, qy in cells): return put_row('child', cells, along(t), 'queue')
    return put_row('child', [(ex + tx * k * pitch_, ey + ty * k * pitch_) for k in range(n)], along(t), 'queue')
for key, n in (('ferris2', 8), ('ferris1', 5), ('carousel1', 4), ('carousel2', 4)):
    for p in [p for p in placed if p['key'] == key]: queue_at(p, n)
for p in [p for p in placed if p['key'] == 'booth']:
    t, (nx, ny) = edge_dir(p['px'], p['py'])
    d = (min(FOOT['booth']) / 2 + 1.6) / mpp
    put_row('child', [(p['px'] - nx * d, p['py'] - ny * d)], p['pyaw'] + 180, 'player')

# c. A few in the edge band (the sheet: "only the fence and a few items"), scattered one by one.
for key in ('pot', 'child'):
    few = int(COUNT[key] * EDGE_FEW)
    ys, xs = np.nonzero(land & (taken == 0) & (edge_m > 3.5) & (edge_m < EDGE_KEEP - 1))
    for j in nrng.permutation(len(xs))[:20000]:
        if few <= 0 or left(key) <= 0: break
        if any(math.dist((xs[j], ys[j]), (p['px'], p['py'])) * mpp < 12 for p in placed if p['role'] == 'edge'): continue
        if put_row(key, [(xs[j], ys[j])], rng.uniform(0, 360), 'edge', .8, edge=3.5): few -= 1

# d. What is left of each kind: tidy blocks square to their lot, the middle first, spread apart.
def block_cells(px, py, ang, key, rows, cols):
    L = max(FOOT[key]) + .9
    ux, uy = unit(ang); vx, vy = -uy, ux
    return [(px + ((i - (cols - 1) / 2) * ux + (j - (rows - 1) / 2) * vx) * L / mpp,
             py + ((i - (cols - 1) / 2) * uy + (j - (rows - 1) / 2) * vy) * L / mpp) for j in range(rows) for i in range(cols)]
blocks = []
for key, rows, cols in (('horse', 1, 4), ('child', 3, 4), ('pot', 2, 4), ('cart1', 1, 5), ('horse', 1, 2), ('child', 2, 3), ('pot', 2, 2)):
    while left(key) > 0:
        n = min(rows * cols, left(key))
        r_, c_ = (rows, cols) if n == rows * cols else (max(1, math.ceil(n / cols)), min(cols, n))
        ys, xs = np.nonzero(in_lots & (edge_m > EDGE_KEEP + 1) & (taken == 0))
        if not len(xs): break
        best = None
        for j in nrng.choice(len(xs), min(len(xs), 1500), replace=False):
            px, py = xs[j], ys[j]; l = lots[lot_id[py, px]]
            cells = block_cells(px, py, l['ang'], key, r_, c_)[:n]
            if not all(fits(qx, qy, key, along(l['ang']), None, .25) for qx, qy in cells): continue
            far = min([math.dist((px, py), b_) for b_ in blocks] + [1e9]) * mpp
            score = edge_m[py, px] / mx * 40 + min(far, 25)
            if best is None or score > best[0]: best = (score, px, py, cells, along(l['ang']))
        if not best: break
        blocks.append(best[1:3])
        put_row(key, best[3], best[4], 'block')

# e. Anything still left, wherever it fits.
for key in ITEMS:
    if left(key) <= 0: continue
    ys, xs = np.nonzero(land & (taken == 0) & (edge_m > EDGE_KEEP))
    for j in nrng.permutation(len(xs)):
        if left(key) <= 0: break
        put_row(key, [(xs[j], ys[j])], 0, 'spare', .3)

got = Counter(p['key'] for p in placed)
print(a.map, 'placed', {k: f'{got[k]}/{COUNT[k]}' for k in COUNT})
short = {k: COUNT[k] - got[k] for k in COUNT if got[k] < COUNT[k]}
if short: print('SHORT', short)

# ------------------------------------------------------------------ 5) the fence: the edge wall as 200 long pieces
walls = [o for o in base['items'] if o['prefabId'].startswith('wall_')]
def ends(o):
    ux, uz = math.cos(math.radians(o['yaw'])), math.sin(math.radians(o['yaw']))
    h = o['length'] / 2
    return (o['x'] - ux * h, o['z'] - uz * h), (o['x'] + ux * h, o['z'] + uz * h)
# Chains of touching pieces in file order (one per shore line), each piece turned to run on from the last.
chains, cur = [], []
for o in walls:
    a_, b_ = ends(o)
    if cur:
        last = cur[-1][1]
        if math.dist(last, a_) > 2.5 and math.dist(last, b_) <= 2.5: a_, b_ = b_, a_
        elif math.dist(last, a_) > 2.5: chains.append(cur); cur = []
    cur.append((a_, b_))
if cur: chains.append(cur)
lengths = [sum(math.dist(p, q) for p, q in c) for c in chains]
n_by_chain = share(FENCES, lengths)
fences = []
for c, n, Lc in zip(chains, n_by_chain, lengths):
    if n <= 0: continue
    pts = [c[0][0]] + [q for _, q in c]
    closed = math.dist(pts[0], pts[-1]) < 2.5
    cum = np.concatenate([[0], np.cumsum([math.dist(pts[i], pts[i + 1]) for i in range(len(pts) - 1)])])
    def at(s):
        s = min(max(s, 0), cum[-1]); i = min(int(np.searchsorted(cum, s, 'right')) - 1, len(pts) - 2)
        t = (s - cum[i]) / max(1e-6, cum[i + 1] - cum[i])
        return pts[i][0] + (pts[i + 1][0] - pts[i][0]) * t, pts[i][1] + (pts[i + 1][1] - pts[i][1]) * t
    for k in range(n):
        p0, p1 = at(Lc * k / n), at(Lc * (k + 1) / n)
        L = math.dist(p0, p1)
        # Centred on the shore line itself (the middle of its stretch), not on the chord: on an inward bend the chord
        # runs over the water and the game hides the piece.
        mid = at(Lc * (k + .5) / n)
        # Half a metre further onto the land: the game's ground grid is coarse, a centre right on the shore can read as water.
        ux, uz = (p1[0] - p0[0]) / max(L, 1e-6), (p1[1] - p0[1]) / max(L, 1e-6)
        def depth(x, z):
            px, py = pic(x, z); px, py = min(W - 1, max(0, int(px))), min(H - 1, max(0, int(py)))
            return edge_m[py, px] if land[py, px] else -1.0
        nx, nz = max(((-uz, ux), (uz, -ux)), key=lambda d: depth(mid[0] + d[0] * 1.5, mid[1] + d[1] * 1.5))
        mid = (mid[0] + nx * .5, mid[1] + nz * .5)
        fences.append(dict(walls[0], x=round(mid[0], 2), z=round(mid[1], 2),
                           yaw=round(math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0])) % 360, 1), length=round(L + .15, 2),
                           level=FENCE_LEVEL))
print(f'fence: {len(walls)} wall pieces in {len(chains)} chains -> {len(fences)} pieces of {np.mean([f["length"] for f in fences]):.2f} m')

# ------------------------------------------------------------------ 6) start and bots
small =np.array([(p['px'], p['py']) for p in placed if LEVEL[p['key']] == 1])
big = np.array([(p['px'], p['py']) for p in placed if LEVEL[p['key']] >= 5])
fd = cv2.distanceTransform(((taken == 0) & land).astype(np.uint8), cv2.DIST_L2, 5) * mpp
ys, xs = np.nonzero(walk & (fd > 4) & (edge_m > EDGE_KEEP + 3))
sel = nrng.choice(len(xs), min(len(xs), 3000), replace=False)
def score(px, py):
    n_small = int((np.hypot(small[:, 0] - px, small[:, 1] - py) * mpp < 14).sum())
    near_big = float((np.hypot(big[:, 0] - px, big[:, 1] - py) * mpp).min())
    return n_small - (30 if near_big < 10 else 0)
k = max(sel, key=lambda j: score(xs[j], ys[j]))
sx, sy = xs[k], ys[k]
spawn = tuple(float(v) for v in world(sx, sy))
ys2, xs2 = np.nonzero(land & (fd > 3.5) & (edge_m > EDGE_KEEP))
bots = []
for _ in range(base['bots'] + 1):
    far = np.full(len(xs2), 1e9)
    for q_ in [(sx, sy)] + bots: far = np.minimum(far, np.hypot(xs2 - q_[0], ys2 - q_[1]))
    j = int(far.argmax()); bots.append((xs2[j], ys2[j]))
print('start', tuple(round(v, 1) for v in spawn), 'small things within 14 m:', score(sx, sy))

# ------------------------------------------------------------------ checks
in_band = Counter(p['key'] for p in placed if edge_m[int(p['py']), int(p['px'])] < EDGE_KEEP)
print('in the edge band (<%.0f m):' % EDGE_KEEP, dict(in_band))
pts_ = {1: 1, 2: 2, 3: 3, 5: 1, 7: 7, 9: 9, 10: 10, 12: 12, 13: 14}
total = sum(pts_[LEVEL[p['key']]] for p in placed) + len(fences)
print('points: items + fence', total, '(+1 per cabin/horse that drops off)')
print('roles', dict(Counter((p['key'], p['role']) for p in placed)))

# ------------------------------------------------------------------ picture and file
COL = {'pot': (60, 200, 60), 'child': (0, 220, 255), 'popcorn': (0, 255, 255), 'gift': (230, 80, 230), 'cart1': (0, 140, 255),
       'horse': (255, 0, 255), 'bumper': (0, 200, 0), 'ferris1': (200, 120, 200), 'cart2': (0, 90, 200), 'carousel1': (255, 160, 0),
       'booth': (0, 0, 255), 'carousel2': (255, 110, 0), 'castle1': (160, 160, 255), 'ferris2': (140, 0, 140), 'castle2': (90, 90, 230)}
img = np.zeros((H, W, 3), np.uint8); img[land] = (110, 110, 110); img[in_lots] = (130, 120, 150); img[walk] = (170, 150, 120)
img[land & (edge_m < EDGE_KEEP)] = (90, 90, 90)
for p in sorted(placed, key=lambda p: (-LEVEL[p['key']], p['y'])):
    poly = footprint(p['px'], p['py'], p['key'], p['pyaw'])
    cv2.fillPoly(img, [poly], COL[p['key']]); cv2.polylines(img, [poly], True, (20, 20, 20), 1)
for f in fences:
    ux, uz = math.cos(math.radians(f['yaw'])), math.sin(math.radians(f['yaw']))
    p0 = pic(f['x'] - ux * f['length'] / 2, f['z'] - uz * f['length'] / 2); p1 = pic(f['x'] + ux * f['length'] / 2, f['z'] + uz * f['length'] / 2)
    cv2.line(img, tuple(int(v) for v in p0), tuple(int(v) for v in p1), (180, 180, 255), 3)
cv2.circle(img, (int(sx), int(sy)), int(4 / mpp), (0, 0, 255), 3)
for b in bots[1:]: cv2.circle(img, (int(b[0]), int(b[1])), int(3 / mpp), (255, 255, 0), 3)
cv2.imwrite(os.path.join(OUT, 'layout_park_sheet5.png'), cv2.resize(img, (1400, 1400), interpolation=cv2.INTER_AREA))
items = []
for n_, p in enumerate(sorted(placed, key=lambda p: (LEVEL[p['key']], p['pile'], p['x'], p['z'])), 1):
    items.append(dict(id=f'item_{n_:05d}', prefabId=PREFAB[p['key']], type=TYPE[p['key']], level=LEVEL[p['key']], x=p['x'], z=p['z'],
                      yaw=p['yaw'], kind='rect', radius=0.0, length=SIZE[p['key']], width=SIZE[p['key']], route=0, routeStart=0, routeYaw=0.0,
                      y=p['y'], pile=p['pile']))
for k, f in enumerate(fences, len(items) + 1): items.append(dict(f, id=f'item_{k:05d}'))
base.update(items=items, spawnX=spawn[0], spawnZ=spawn[1],
            botX=[float(world(*b)[0]) for b in bots[:base['bots'] + 1]], botZ=[float(world(*b)[1]) for b in bots[:base['bots'] + 1]])
json.dump(base, open(F, 'w', encoding='utf-8'), ensure_ascii=False)
print('written', F)
