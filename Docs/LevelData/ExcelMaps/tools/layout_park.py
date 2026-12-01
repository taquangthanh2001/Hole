# -*- coding: utf-8 -*-
"""Themed layout of the amusement park (Map 10 islands), asked 2026-11-30: "the items look thrown about, lay them out
with a plan". Same counts and levels as the workbook (LEVEL_XLSX, default the page-5 sheet workbook); the island, its
walls and zones stay as layout_auto.py found them (ZONES_OUT dump). The plan, in this order:

  1. The walkways stay open: big things only stand in the lots (the blocks between walkways).
  2. Ferris wheels (L15): shared out over the lots by area, spread inside each lot (k-means of its free ground),
     turned along the lot's axis. One landmark in every part of the island.
  3. Carousels (L12): by area too, in the lot ground left, each a small plaza; 2-3 carousel horses (L9) stand round
     each one like statues, facing it.
  4. Bumper cars (L7): in rinks of 2 rows x 4 cars, spread over the lots.
  5. Game booths (L10): midway rows of 4 along the walkway edges, facing the walkway.
  6. Food carts (L4): in pairs along the walkway edges (lot side and shore side), spread evenly along them.
  7. Small things: popcorn (L2) by the food carts, children (L1.2) queueing at the ride entrances, tickets (L1.1)
     at the booths and ride entrances; the rest in small groups crowding the middle, fewer at the edge (as
     small_items_centre.py). Small things may stand on the walkway (the hole eats them on its way).
  8. Start: on the walkway with the most small things around and nothing big near; bots spread out from it.

  ZONES_OUT=Temp/park_zones.npz LEVEL_XLSX=... python layout_auto.py <map>     (zones of the island)
  python layout_park.py <map> [--zones Temp/park_zones.npz] [--check-only out.png]

Writes LayoutDemo/<map>/A_Natural/unity_level.json (walls, island and settings kept from the file there) and
layout_park.png (the plan: lots, walkways, every item coloured by level).
"""
import argparse, json, math, os, random, sys
from collections import Counter
import cv2, numpy as np

ap = argparse.ArgumentParser()
ap.add_argument('map')
ap.add_argument('--zones', default='Temp/park_zones.npz')
ap.add_argument('--check-only', default='')
ap.add_argument('--seed', type=int, default=20261130)
a = ap.parse_args()
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import level_config as lc

CFG = lc.load(a.map)
OUT = f'Docs/LevelData/LayoutDemo/{a.map}/A_Natural'
F = os.path.join(OUT, 'unity_level.json')
base = json.load(open(F, encoding='utf-8'))
rng = random.Random(a.seed)
nrng = np.random.default_rng(a.seed)

# ------------------------------------------------------------------ items: count, real level, footprint (in-game, metres)
# Footprints measured in play (Dump Item Points, 2026-11-30): the ThemeFix FBX models, not the old .glb.
FOOT = {'ticket_10': (1.4, 1.4), 'children_10': (1.4, 1.24), 'popcorn_bucket_10': (1.8, 1.8), 'food_cart_10': (2.4, 1.52),
        'bumper_car_10': (3.2, 2.24), 'carousel_horse_10': (4.5, 4.2), 'game_booth_10': (6.5, 3.5), 'carousel_10': (10.0, 10.0),
        'ferris_wheel_10': (24.0, 13.7)}
ITEMS = {it['name']: it for it in CFG['items']}
COUNT = {n: it['count'] for n, it in ITEMS.items()}
LEVEL = {n: it['level'] for n, it in ITEMS.items()}
SIZE = {o['prefabId']: o['length'] for o in base['items']}          # the size the importer scales to (kept)
TYPE = {o['prefabId']: o['type'] for o in base['items']}
for n in ITEMS:
    assert n in FOOT, f'no footprint for {n}'
FERRIS, CAROUSEL, HORSE, BUMPER, BOOTH, FOOD, POPCORN, CHILD, TICKET = (
    'ferris_wheel_10', 'carousel_10', 'carousel_horse_10', 'bumper_car_10', 'game_booth_10', 'food_cart_10',
    'popcorn_bucket_10', 'children_10', 'ticket_10')

# ------------------------------------------------------------------ zones (picture space, as layout_auto.py)
Z = np.load(a.zones)
land, walk, shore, edge_far = Z['land'], Z['walk'], Z['shore'], Z['edge_far']
mpp, map_w, map_d = float(Z['mpp']), float(Z['map_w']), float(Z['map_d'])
H, W = land.shape
lots = [dict(cx=l[0], cy=l[1], w=l[2], h=l[3], ang=l[4], area=l[5], mask=m) for l, m in zip(Z['lots'], Z['lot_masks'])]
edge_m = edge_far * mpp                                    # metres from the island's edge
walk_d = cv2.distanceTransform((~walk).astype(np.uint8), cv2.DIST_L2, 5) * mpp   # metres from the walkway
def world(px, py): return -(px / W - .5) * map_w, -(.5 - py / H) * map_d
def pic(x, z): return (-x / map_w + .5) * W, (.5 + z / map_d) * H
def inner(mask, metres): return cv2.erode(mask.astype(np.uint8), np.ones((int(2 * metres / mpp) | 1,) * 2, np.uint8)) > 0
lot_id = np.full((H, W), -1, np.int16)
for i, l in enumerate(lots): lot_id[l['mask']] = i
in_lots = lot_id >= 0

# ------------------------------------------------------------------ placing (same conventions as layout_auto.py)
placed = []
taken = np.zeros((H, W), np.uint8)
def footprint(px, py, model, yaw, grow=0.0):
    L, Wd = FOOT[model]
    return cv2.boxPoints(((float(px), float(py)), (L / mpp + 2 * grow / mpp, Wd / mpp + 2 * grow / mpp), -float(yaw))).astype(np.int32)
def fits(px, py, model, yaw, area=None, gap=.4):
    if not (0 <= px < W and 0 <= py < H) or taken[int(py), int(px)]: return False
    poly = footprint(px, py, model, yaw, gap)
    x0, y0 = poly.min(0); x1, y1 = poly.max(0) + 1
    if x0 < 0 or y0 < 0 or x1 > W or y1 > H: return False
    m = np.zeros((y1 - y0, x1 - x0), np.uint8); cv2.fillPoly(m, [poly - (x0, y0)], 1); sel = m > 0
    if not sel.any() or taken[y0:y1, x0:x1][sel].any(): return False
    if not land[y0:y1, x0:x1][sel].all() or edge_m[y0:y1, x0:x1][sel].min() < 2.2: return False   # off the edge wall
    if area is not None and not area[y0:y1, x0:x1][sel].all(): return False
    return True
def put(px, py, model, yaw, role=''):
    px, py, yaw = float(px), float(py), float(yaw)          # numpy float32 would not go into the json
    cv2.fillPoly(taken, [footprint(px, py, model, yaw)], 1)
    x, z = world(px, py)
    placed.append(dict(model=model, px=float(px), py=float(py), x=round(x, 2), z=round(z, 2), yaw=round((yaw + 180) % 360, 1), pyaw=float(yaw), role=role))
    return placed[-1]
def count(model): return sum(1 for p in placed if p['model'] == model)
def left(model): return COUNT[model] - count(model)
def share(total, weights):
    """Largest-remainder split of total by weights."""
    w = np.array(weights, float); raw = total * w / w.sum(); base_ = np.floor(raw).astype(int)
    for i in np.argsort(-(raw - base_))[:total - base_.sum()]: base_[i] += 1
    return base_.tolist()
def unit(deg): r = math.radians(deg); return math.cos(r), math.sin(r)
def along(deg):
    """Yaw that lays a model's long side along the picture direction deg (footprint() turns by -yaw, as the game does)."""
    return -deg
def camera_yaw(pyaw):
    """The quarter turn the importer gives a game booth (GeneratedLevelImporter.FacingYaw: front to the camera)."""
    return min((pyaw + 90 * q for q in range(4)), key=lambda y: abs((-(y + 180) - 220 + 180) % 360 - 180))

# Room to start in: kept free of big things (re-checked when the start is chosen at the end).
for x, z in [(base['spawnX'], base['spawnZ'])] + list(zip(base['botX'], base['botZ'])):
    pass   # the start is chosen after the layout (step 8); nothing reserved here

# ------------------------------------------------------------------ 2) ferris wheels, 3) carousels: k-means spots in each lot
def spots_in_lot(l, k, model, gap, avoid_m):
    """k spots spread over the lot's free ground: k-means of it, each centre moved to the nearest place the model fits
    (turned along the lot or across it), away from the other landmarks by avoid_m."""
    free = inner(l['mask'], .8) & (taken == 0)
    ys, xs = np.nonzero(free)
    if len(xs) < 50 or k <= 0: return 0
    pts = np.stack([xs, ys], 1).astype(np.float32)
    sub = pts[nrng.choice(len(pts), min(len(pts), 6000), replace=False)]
    _, _, cen = cv2.kmeans(sub, k, None, (cv2.TERM_CRITERIA_EPS + cv2.TERM_CRITERIA_MAX_ITER, 40, .5), 6, cv2.KMEANS_PP_CENTERS)
    got = 0
    step = max(1, int(1.0 / mpp))
    grid = pts[(pts[:, 0] % step == 0) & (pts[:, 1] % step == 0)]          # 1 m grid over the free ground
    for cx, cy in sorted(cen.tolist(), key=lambda c: math.dist(c, (l['cx'], l['cy']))):
        # Candidates round the centre, nearest first (up to 30 m away); both turns along the lot's axes.
        d2 = (grid[:, 0] - cx) ** 2 + (grid[:, 1] - cy) ** 2
        for j in np.argsort(d2)[:3000]:
            if d2[j] * mpp * mpp > 900: break
            px, py = grid[j]
            if any(math.dist((px, py), (p['px'], p['py'])) * mpp < avoid_m for p in placed if p['role'] == 'landmark'): continue
            turns = (-l['ang'], -l['ang'] + 90)
            if model == FERRIS:                            # the wheel's face to the camera, still square to the lot
                f = camera_yaw(-l['ang']); turns = (f, f + 90)
            yaw = next((y for y in turns if fits(px, py, model, y, l['mask'], gap)), None)
            if yaw is not None: put(px, py, model, yaw, 'landmark'); got += 1; break
    return got

areas = [l['area'] for l in lots]
fer = share(COUNT[FERRIS], areas)
for l, k in sorted(zip(lots, fer), key=lambda t: -t[0]['area']): spots_in_lot(l, k, FERRIS, 3.0, 26)
def roomiest():
    # The lot with the most free ground per landmark already in it: leftovers go where the island is emptiest.
    return sorted(lots, key=lambda l: -((l['mask'] & (taken == 0)).sum() / (1 + sum(1 for p in placed if p['role'] == 'landmark' and lot_id[int(p['py']), int(p['px'])] == lots.index(l)))))
for _ in range(3):                                         # any left: one at a time in the emptiest lot it fits
    for l in roomiest():
        if left(FERRIS) <= 0: break
        if spots_in_lot(l, 1, FERRIS, 2.0, 20): break
car = share(COUNT[CAROUSEL], areas)
for l, k in sorted(zip(lots, car), key=lambda t: -t[0]['area']): spots_in_lot(l, k, CAROUSEL, 5.0, 14)   # room for the horses round it
for _ in range(COUNT[CAROUSEL]):
    if left(CAROUSEL) <= 0: break
    for l in roomiest():
        if spots_in_lot(l, 1, CAROUSEL, 3.0, 11): break

# Carousel horses round each carousel, facing it (2 each, a third where there is room until the count is met).
carousels = [p for p in placed if p['model'] == CAROUSEL]
for rnd in range(4):
    for c in carousels:
        if left(HORSE) <= 0: break
        R = (FOOT[CAROUSEL][0] / 2 + FOOT[HORSE][1] / 2 + 1.0) / mpp
        start = rng.uniform(0, 360)
        for k in range(12):
            ang = start + rnd * 97 + k * 30
            ux, uy = unit(ang)
            px, py = c['px'] + ux * R, c['py'] + uy * R
            if fits(px, py, HORSE, along(ang + 90), in_lots, .5): put(px, py, HORSE, along(ang + 90), 'statue'); break
# Horses still left: near any carousel, farther out.
for c in carousels * 3:
    if left(HORSE) <= 0: break
    R = (FOOT[CAROUSEL][0] / 2 + FOOT[HORSE][1] + 2.5) / mpp
    for k in range(12):
        ang = rng.uniform(0, 360); ux, uy = unit(ang)
        if fits(c['px'] + ux * R, c['py'] + uy * R, HORSE, along(ang + 90), in_lots, .5): put(c['px'] + ux * R, c['py'] + uy * R, HORSE, along(ang + 90), 'statue'); break

# ------------------------------------------------------------------ 4) bumper car rinks: 2 rows x 4 cars
def rink_cells(px, py, ang):
    L, Wd = FOOT[BUMPER]; ux, uy = unit(ang); vx, vy = -uy, ux
    out = []
    for i in range(4):
        for j in range(2):
            a_, b_ = (i - 1.5) * (L + .7) / mpp, (j - .5) * (Wd + 1.2) / mpp
            out.append((px + a_ * ux + b_ * vx, py + a_ * uy + b_ * vy, along(ang) + (0 if j == 0 else 180)))
    return out
rinks = []
n_rinks = math.ceil(COUNT[BUMPER] / 8)
free_lot_area = [(l['mask'] & (taken == 0)).sum() for l in lots]
for l, k in sorted(zip(lots, share(n_rinks, free_lot_area)), key=lambda t: -t[0]['area']):
    for _ in range(k):
        ys, xs = np.nonzero(inner(l['mask'], 2) & (taken == 0))
        if not len(xs): break
        best = None
        for j in nrng.choice(len(xs), min(len(xs), 400), replace=False):
            px, py = xs[j], ys[j]
            cells = rink_cells(px, py, l['ang'])
            if all(fits(qx, qy, BUMPER, y, l['mask'], .3) for qx, qy, y in cells):
                far = min([math.dist((px, py), r) for r in rinks] + [1e9])
                if best is None or far > best[0]: best = (far, px, py, cells)
        if best:
            rinks.append((best[1], best[2]))
            for qx, qy, y in best[3]:
                if left(BUMPER) > 0: put(qx, qy, BUMPER, y + rng.uniform(-12, 12), 'rink')

# ------------------------------------------------------------------ edges of the walkway: where booths and carts line up
# Lot side: lot ground 0.6-1.6 m from the walkway; shore side: open land by the walkway outside the lots.
edge_lot = in_lots & (walk_d > .6) & (walk_d < 1.6)
edge_any = land & ~walk & (walk_d > .6) & (walk_d < 1.6)
def edge_dir(px, py):
    """Tangent of the walkway edge at a point (degrees) and the normal pointing away from the walkway."""
    r = int(4 / mpp); y0, y1, x0, x1 = max(0, int(py) - r), min(H, int(py) + r), max(0, int(px) - r), min(W, int(px) + r)
    gy, gx = np.gradient(walk_d[y0:y1, x0:x1])
    nx, ny = float(gx.mean()), float(gy.mean()); n = math.hypot(nx, ny) or 1
    nx, ny = nx / n, ny / n
    return math.degrees(math.atan2(nx, -ny)), (nx, ny)
def row_along(px, py, model, n, gap_m, back_m, area):
    """n of model side by side along the walkway edge at (px, py), set back back_m from the edge, facing the walkway."""
    t, (nx, ny) = edge_dir(px, py); tx, ty = unit(t)
    L, Wd = FOOT[model]
    yaw = along(t)                                         # long side along the walkway
    if model == BOOTH:                                     # the importer turns booths to the camera: lay out what it will show
        yaw = camera_yaw(yaw)
        if round((yaw - along(t)) / 90) % 2: L, Wd = Wd, L   # turned a quarter: the short side runs along the walkway
    cx, cy = px + nx * (Wd / 2 + back_m) / mpp, py + ny * (Wd / 2 + back_m) / mpp
    cells = [(cx + tx * (i - (n - 1) / 2) * (L + gap_m) / mpp, cy + ty * (i - (n - 1) / 2) * (L + gap_m) / mpp) for i in range(n)]
    return [(qx, qy, yaw) for qx, qy in cells if fits(qx, qy, model, yaw, area, .3)]

# 5) booth rows of 4, spread over the walkway edges of the lots (farthest from the other rows first).
booth_rows = []
ys, xs = np.nonzero(edge_lot)
cand = nrng.choice(len(xs), min(len(xs), 3000), replace=False)
row_n = 4
while left(BOOTH) > 0 and row_n >= 2:
    best = None
    for j in cand:
        px, py = xs[j], ys[j]
        far = min([math.dist((px, py), r) for r in booth_rows] + [1e9]) * mpp
        if best is not None and far <= best[0]: continue
        cells = row_along(px, py, BOOTH, min(row_n, left(BOOTH)), .4, .3, in_lots)
        if len(cells) == min(row_n, left(BOOTH)): best = (far, px, py, cells)
    if not best: row_n -= 1; continue                      # no room for a row this long: shorter rows
    booth_rows.append((best[1], best[2]))
    for qx, qy, t in best[3]: put(qx, qy, BOOTH, t, 'midway')

# 6) food carts in pairs along every walkway edge, evenly (farthest from the other pairs first).
ys, xs = np.nonzero(edge_any & (edge_m > 3))
cand = nrng.choice(len(xs), min(len(xs), 5000), replace=False)
pairs = []; pair_rows = []
pair_d = np.full(len(cand), 1e9)
while left(FOOD) > 0:
    order = np.argsort(-pair_d)
    done = False
    for j in order[:200]:
        px, py = xs[cand[j]], ys[cand[j]]
        cells = row_along(px, py, FOOD, min(2, left(FOOD)), 1.2, .2, None)
        if len(cells) == min(2, left(FOOD)):
            for qx, qy, t in cells: put(qx, qy, FOOD, t, 'street')
            pairs.append((px, py)); pair_rows.append(cells); pair_d = np.minimum(pair_d, np.hypot(xs[cand] - px, ys[cand] - py) * mpp); done = True; break
        pair_d[j] = -1
    if not done: break

# ------------------------------------------------------------------ 7) small things, in patterns (asked 2026-12-01)
# Levels 1.1 / 1.2 / 2 were small random clumps with random turns ("thrown about"). Now every small thing belongs to
# a pattern the player can read and follow, all things of one pattern turned the same way:
#   a. tickets (1.1): a dotted line down the middle of every walkway, even pitch: the trail the size-1 hole eats along;
#   b. children (1.2): straight queues at the ride entrances (ferris 8, carousel 5), one player in front of each booth;
#   c. popcorn (2): one at each end of every food-cart pair (popcorn - cart - cart - popcorn);
#   d. what is left of each kind: tidy blocks (rows x columns, square to the lot) in the open ground of the lots,
#      the middle of the island first, the blocks spread apart.
def thin(mask):
    """Zhang-Suen thinning: the one-pixel middle line of a mask."""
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

def put_row(model, cells, yaw, role, gap=.15):
    n = 0
    for qx, qy in cells:
        if left(model) <= 0: break
        if fits(qx, qy, model, yaw, None, gap): put(qx, qy, model, yaw, role); n += 1
    return n

# a. Ticket trail: middle line of the walkway (thinned at 1/4 scale), walked from the island's middle outwards so the
#    pitch along every branch is even; turned along the walkway.
TRAIL_SHARE = .87                                          # the rest of the tickets go to the booths and blocks
q = 4
small_walk = cv2.resize(walk.astype(np.uint8), (W // q, H // q), interpolation=cv2.INTER_NEAREST) > 0
mid = thin(cv2.erode(small_walk.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0)
sy_, sx_ = np.nonzero(mid)
line_m = len(sx_) * q * mpp
# Dashes of DASH tickets PITCH m apart along every walkway, the gaps sized so the trail covers the whole network evenly.
DASH, PITCH = 3, 2.4
n_trail = int(COUNT[TICKET] * TRAIL_SHARE)
period = max(DASH * PITCH * 1.5, line_m / (n_trail / DASH))
print(f'walkway middle line {line_m:.0f} m: dashes of {DASH} tickets every {period:.1f} m')
# Distance along the line from the point nearest the island's middle (Dijkstra over 8-neighbours).
import heapq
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
    if left(TICKET) <= COUNT[TICKET] - n_trail: break
    if geo[i] % period > (DASH - .5) * PITCH: continue          # in a gap
    px, py = (sx_[i] + .5) * q, (sy_[i] + .5) * q
    if any(abs(px - t[0]) * mpp < PITCH * .95 and math.dist((px, py), t) * mpp < PITCH * .95 for t in trail[-400:]): continue
    near = np.hypot(sx_ - sx_[i], sy_ - sy_[i]) * q * mpp < 3
    pts = np.stack([sx_[near], sy_[near]], 1).astype(np.float32)
    if len(pts) >= 3:
        _, ev = cv2.PCACompute(pts, mean=None)[:2]; t_ = math.degrees(math.atan2(ev[0][1], ev[0][0]))
    else: t_ = 0.0
    if fits(px, py, TICKET, along(t_), None, .3): put(px, py, TICKET, along(t_), 'trail'); trail.append((px, py))

def entrance(p):
    """The point in front of a ride, on the side nearest the walkway."""
    L, Wd = FOOT[p['model']]; r = max(L, Wd) / 2 + 2.0
    best = None
    for k in range(16):
        ux, uy = unit(k * 22.5); qx, qy = p['px'] + ux * r / mpp, p['py'] + uy * r / mpp
        if 0 <= qx < W and 0 <= qy < H and land[int(qy), int(qx)]:
            d = walk_d[int(qy), int(qx)]
            if best is None or d < best[0]: best = (d, qx, qy)
    return best[1:] if best else (p['px'], p['py'])

# b. Queues of children at the ride entrances: a straight line along the walkway edge, from the entrance.
def queue_at(p, n):
    ex, ey = entrance(p)
    t, (nx, ny) = edge_dir(ex, ey); tx, ty = unit(t)
    pitch_ = (FOOT[CHILD][0] + .35) / mpp
    for side in (1, -1):                                   # the side of the entrance that has room for the whole line
        cells = [(ex + side * tx * k * pitch_, ey + side * ty * k * pitch_) for k in range(n)]
        if all(fits(qx, qy, CHILD, along(t), None, .1) for qx, qy in cells):
            return put_row(CHILD, cells, along(t), 'queue')
    return put_row(CHILD, [(ex + tx * k * pitch_, ey + ty * k * pitch_) for k in range(n)], along(t), 'queue')
for p in [p for p in placed if p['model'] == FERRIS]: queue_at(p, 8)
for p in [p for p in placed if p['model'] == CAROUSEL]: queue_at(p, 5)
# One player in front of each booth, on the walkway side, and a ticket on the counter side of every other booth.
for k, p in enumerate([p for p in placed if p['model'] == BOOTH]):
    t, (nx, ny) = edge_dir(p['px'], p['py'])
    d = (min(FOOT[BOOTH]) / 2 + 1.6) / mpp
    put_row(CHILD, [(p['px'] - nx * d, p['py'] - ny * d)], p['pyaw'] + 180, 'player')
    if k % 2 == 0: put_row(TICKET, [(p['px'] - nx * (d + 1.7 / mpp), p['py'] - ny * (d + 1.7 / mpp))], p['pyaw'], 'prize')

# c. Popcorn at both ends of every food-cart pair: popcorn - cart - cart - popcorn.
for cells in pair_rows:
    if left(POPCORN) <= 0: break
    (ax, ay, t), (bx, by, _) = cells[0], cells[-1]
    ux, uy = bx - ax, by - ay; n_ = math.hypot(ux, uy) or 1; ux, uy = ux / n_, uy / n_
    off = (FOOT[FOOD][0] / 2 + .5 + FOOT[POPCORN][0] / 2) / mpp
    put_row(POPCORN, [(ax - ux * off, ay - uy * off), (bx + ux * off, by + uy * off)], t, 'snack')

# d. The rest: blocks square to their lot, the middle of the island first, spread apart.
def block_cells(px, py, ang, model, rows, cols):
    L = max(FOOT[model]) + .9
    ux, uy = unit(ang); vx, vy = -uy, ux
    return [(px + ((i - (cols - 1) / 2) * ux + (j - (rows - 1) / 2) * vx) * L / mpp,
             py + ((i - (cols - 1) / 2) * uy + (j - (rows - 1) / 2) * vy) * L / mpp) for j in range(rows) for i in range(cols)]
blocks = []
mx = edge_m.max()
open_ground = in_lots & (edge_m > 4)
for model, rows, cols in ((POPCORN, 3, 4), (CHILD, 3, 4), (TICKET, 2, 4), (POPCORN, 2, 3), (CHILD, 2, 3), (TICKET, 2, 2)):
    while left(model) > 0:
        n = min(rows * cols, left(model))
        r_, c_ = (rows, cols) if n == rows * cols else (max(1, math.ceil(n / cols)), min(cols, n))
        free = open_ground & (taken == 0)
        ys, xs = np.nonzero(free)
        if not len(xs): break
        best = None
        for j in nrng.choice(len(xs), min(len(xs), 1500), replace=False):
            px, py = xs[j], ys[j]
            l = lots[lot_id[py, px]]
            cells = block_cells(px, py, l['ang'], model, r_, c_)[:n]
            if not all(fits(qx, qy, model, along(l['ang']), None, .25) for qx, qy in cells): continue
            far = min([math.dist((px, py), b_) for b_ in blocks] + [1e9]) * mpp
            score = edge_m[py, px] / mx * 40 + min(far, 25)          # middle first, but not crowded onto one spot
            if best is None or score > best[0]: best = (score, px, py, cells, along(l['ang']))
        if not best: break
        blocks.append(best[1:3])
        put_row(model, best[3], best[4], 'block')
for model in (CHILD, POPCORN, TICKET):                     # last resort: anywhere it fits, one by one
    ys, xs = np.nonzero(land & (taken == 0) & (edge_m > 3))
    for j in nrng.permutation(len(xs)):
        if left(model) <= 0: break
        put_row(model, [(xs[j], ys[j])], 0, 'spare', .3)

got = Counter(p['model'] for p in placed)
print(a.map, 'placed', {m: f'{got[m]}/{COUNT[m]}' for m in COUNT})
short = {m: COUNT[m] - got[m] for m in COUNT if got[m] < COUNT[m]}
if short: print('SHORT', short)

# ------------------------------------------------------------------ 8) start and bots
small = np.array([(p['px'], p['py']) for p in placed if LEVEL[p['model']] <= 2])
big = np.array([(p['px'], p['py']) for p in placed if LEVEL[p['model']] >= 7])
fd = cv2.distanceTransform(((taken == 0) & land).astype(np.uint8), cv2.DIST_L2, 5) * mpp
ys, xs = np.nonzero(walk & (fd > 4) & (edge_m > 8))
sel = nrng.choice(len(xs), min(len(xs), 3000), replace=False)
def score(px, py):
    n_small = int((np.hypot(small[:, 0] - px, small[:, 1] - py) * mpp < 14).sum())
    near_big = float((np.hypot(big[:, 0] - px, big[:, 1] - py) * mpp).min())
    return n_small - (30 if near_big < 10 else 0)
k = max(sel, key=lambda j: score(xs[j], ys[j]))
sx, sy = xs[k], ys[k]
spawn = tuple(float(v) for v in world(sx, sy))
ys2, xs2 = np.nonzero(land & (fd > 3.5) & (edge_m > 6))
bots = []
for _ in range(base['bots'] + 1):
    far = np.full(len(xs2), 1e9)
    for q in [(sx, sy)] + bots: far = np.minimum(far, np.hypot(xs2 - q[0], ys2 - q[1]))
    j = int(far.argmax()); bots.append((xs2[j], ys2[j]))
print('start', tuple(round(v, 1) for v in spawn), 'small things within 14 m:', score(sx, sy))

# ------------------------------------------------------------------ checks
def band_share(models):
    v = [edge_m[int(p['py']), int(p['px'])] / mx for p in placed if p['model'] in models]
    return np.histogram(v, [0, .2, .4, .6, .8, 1.01])[0] * 100 // max(1, len(v))
print('small things by band edge->middle %', band_share({CHILD, TICKET, POPCORN}).tolist())
on_walk = Counter(p['model'] for p in placed if walk[int(p['py']), int(p['px'])])
print('on the walkway', dict(on_walk))
print('roles', dict(Counter((p['model'], p['role']) for p in placed)))

# ------------------------------------------------------------------ picture and file
COL = {TICKET: (255, 255, 255), CHILD: (0, 220, 255), POPCORN: (0, 255, 255), FOOD: (0, 140, 255), BUMPER: (0, 200, 0),
       HORSE: (255, 0, 255), BOOTH: (0, 0, 255), CAROUSEL: (255, 160, 0), FERRIS: (140, 0, 140)}
img = np.zeros((H, W, 3), np.uint8); img[land] = (110, 110, 110); img[in_lots] = (130, 120, 150); img[walk] = (170, 150, 120)
for p in sorted(placed, key=lambda p: -LEVEL[p['model']]):
    poly = footprint(p['px'], p['py'], p['model'], p['pyaw'])
    cv2.fillPoly(img, [poly], COL[p['model']]); cv2.polylines(img, [poly], True, (20, 20, 20), 1)
cv2.circle(img, (int(sx), int(sy)), int(4 / mpp), (0, 0, 255), 3)
for b in bots[1:]: cv2.circle(img, (int(b[0]), int(b[1])), int(3 / mpp), (255, 255, 0), 3)
pic_ = cv2.resize(img, (1400, 1400), interpolation=cv2.INTER_AREA)
if a.check_only:
    cv2.imwrite(a.check_only, pic_); sys.exit(0)
cv2.imwrite(os.path.join(OUT, 'layout_park.png'), pic_)
walls = [o for o in base['items'] if o['prefabId'].startswith('wall_')]
items = []
for n_, p in enumerate(sorted(placed, key=lambda p: (LEVEL[p['model']], p['x'], p['z'])), 1):
    items.append(dict(id=f'item_{n_:05d}', prefabId=p['model'], type=TYPE.get(p['model'], 'Đồ vật'), level=LEVEL[p['model']], x=p['x'], z=p['z'],
                      yaw=p['yaw'], kind='rect', radius=0.0, length=SIZE[p['model']], width=SIZE[p['model']], route=0, routeStart=0, routeYaw=0.0))
for k, w in enumerate(walls, len(items) + 1): items.append(dict(w, id=f'item_{k:05d}'))
base.update(items=items, spawnX=spawn[0], spawnZ=spawn[1],
            botX=[float(world(*b)[0]) for b in bots[:base['bots'] + 1]], botZ=[float(world(*b)[1]) for b in bots[:base['bots'] + 1]])
json.dump(base, open(F, 'w', encoding='utf-8'), ensure_ascii=False)
print('written', F)
