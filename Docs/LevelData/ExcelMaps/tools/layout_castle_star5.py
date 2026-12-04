# -*- coding: utf-8 -*-
"""Map 9 (fairy-tale castle) level 1 laid out on its star ground (make_ground_star5.py), asked 2026-12-03:

  - the star is cut into 5 zones by 5 roads from the middle to the tips; every item's count split evenly over the 5;
  - magic potions piled with potions only, treasure chests (level 1) piled with chests only;
  - the fast food carts round the edge of the map, on the rim outside the ring road;
  - ferris wheel 1: each cabin 1 point, the wheel itself 2 (item points 2);
  - the 50 royal carriages drive the roads: each zone its loop (out along one spoke, round the ring, back the next),
    10 on each, on the right of the dashes;
  - watchtowers 1 and 2: 3 floors of 3 points (item points 9);
  - the fence: 200 long pieces on the shore (level 3, 1 point).

Counts and levels from the user's sheet row (2026-12-03), including "Tòa nhà chính tuyết 2" (Map 8's town hall) at
level 13. Sizes as Map 10: each level's widest thing narrower than anything of a higher level. Reads Temp/ground_top.png,
Temp/ground_land.png (make_ground_top.py + detect_ground.py on the new ground) and LayoutDemo/<map>/star5.json.

  python layout_castle_star5.py [map09_lau_dai_co_tich] [--seed 1]
"""
import argparse, json, math, os, random
from collections import Counter
import cv2, numpy as np

ap = argparse.ArgumentParser()
ap.add_argument('map', nargs='?', default='map09_lau_dai_co_tich')
ap.add_argument('--seed', type=int, default=1)
a = ap.parse_args()
OUT = f'Docs/LevelData/LayoutDemo/{a.map}/A_Natural'
F = os.path.join(OUT, 'unity_level.json')
base = json.load(open(os.path.join(OUT, 'base_before_star5.json'), encoding='utf-8'))
G = json.load(open(f'Docs/LevelData/LayoutDemo/{a.map}/star5.json', encoding='utf-8'))
rng = random.Random(a.seed)
nrng = np.random.default_rng(a.seed)

# ------------------------------------------------------------------ items
def foot(L, ratio): return (L, round(L * ratio, 2))
ITEMS = {
    'coin':      ('gold_coin_09',          1, 270, 1.4,  foot(1.4, .647),   'Đồ vật', .97),
    'witch':     ('witch_09',              1, 270, 1.4,  foot(1.4, .959),   'người', 2.57),
    'potion':    ('magic_potion_09',       1, 330, 1.4,  foot(1.4, .943),   'Đồ vật', 1.78),
    'chest1':    ('treasure_chest_09',     1, 330, 1.4,  foot(1.4, .971),   'Đồ vật', 1.5),
    'knight':    ('knight_statue_09',      2, 80,  2.4,  foot(2.4, .637),   'Đồ vật', 3.5),
    'cart':      ('food_cart_10',          2, 80,  2.4,  (2.4, 1.52),       'Xe', 2.0),
    'carriage':  ('royal_carriage_09',     3, 50,  3.2,  foot(3.2, .975),   'Xe', 3.6),
    'ferris1':   ('ferris_wheel_10',       5, 45,  5.5,  (5.44, 2.69),      'Nhà', 6.0),
    'chest2':    ('treasure_chest_09',     7, 10,  6.5,  foot(6.5, .971),   'Đồ vật', 7.0),
    'fountain1': ('stone_fountain_09',     7, 10,  5.5,  foot(5.5, .887),   'Đồ vật', 5.5),
    'tower1':    ('castle_watchtower_09',  9, 20,  8.0,  foot(8.0, .962),   'Nhà', 27.7),
    'fountain2': ('stone_fountain_09',     10, 20, 10.0, foot(10.0, .887),  'Đồ vật', 10.0),
    'tower2':    ('castle_watchtower_09',  12, 10, 14.0, foot(14.0, .962),  'Nhà', 48.5),
    'castle2':   ('fairytale_castle_09',   13, 10, 20.0, foot(20.0, .849),  'Nhà', 23.7),
    'hall2':     ('winter_town_hall_08',   13, 10, 20.0, foot(20.0, .704),  'Nhà', 23.6),
}
POINTS = {'ferris1': 2, 'tower1': 9, 'tower2': 9}       # the wheel 2 (its cabins +1 each), the towers 3 floors x 3
PREFAB, LEVEL, COUNT, SIZE, FOOT, TYPE, HEIGHT = ({k: v[i] for k, v in ITEMS.items()} for i in range(7))
CAR_SPEED, LANE = 3.0, 2.0
DRIVE_YAW = 90.0                                         # the carriage drove sideways at 0 (seen in play): its front is the model's z side
NZ = 5

# ------------------------------------------------------------------ the ground
im = cv2.imread('Temp/ground_top.png'); H, W = im.shape[:2]
shot = json.load(open('Temp/ground_top.json'))
map_w, map_d = shot['metresX'], shot['metresZ']; mpp = map_w / W
def world(px, py): return -(px / W - .5) * map_w, -(.5 - py / H) * map_d
def hexbgr(h): return np.array([int(h[5:7], 16), int(h[3:5], 16), int(h[1:3], 16)], float)
pal = [hexbgr(h) for h in G['zones']] + [hexbgr(G['rim']), hexbgr(G['road']), hexbgr(G['dash'])]
dist = np.stack([np.linalg.norm(im.astype(float) - c, axis=2) for c in pal], 2)
label = dist.argmin(2); near = dist.min(2) < 25
land = cv2.imread('Temp/ground_land.png', 0) > 0
road = land & near & (label >= 6)
road = cv2.morphologyEx(road.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8)) > 0
inside = cv2.distanceTransform(land.astype(np.uint8), cv2.DIST_L2, 5) * mpp
road_d = cv2.distanceTransform((~road).astype(np.uint8), cv2.DIST_L2, 5) * mpp
cx, cy = G['centre']
yy, xx = np.mgrid[0:H, 0:W]
SP = [math.radians(s) for s in G['spokes']]
def sector(t): return ((t - SP[0]) % (2 * math.pi) // (2 * math.pi / NZ)).astype(int)
zone_of = sector(np.arctan2(yy - cy, xx - cx))
inner = [(label == k) & near & land & ~road for k in range(NZ)]
rim = [(label == 5) & near & land & ~road & (zone_of == k) for k in range(NZ)]
print('zones m2 (inner, rim)', [(round(inner[k].sum() * mpp * mpp), round(rim[k].sum() * mpp * mpp)) for k in range(NZ)],
      'road m2', round(road.sum() * mpp * mpp))

# ------------------------------------------------------------------ placing (as layout_park_zones5.py)
placed = []
taken = np.zeros((H, W), np.uint8)
def footprint(px, py, key, yaw, grow=0.0):
    L, Wd = FOOT[key]
    return cv2.boxPoints(((float(px), float(py)), (L / mpp + 2 * grow / mpp, Wd / mpp + 2 * grow / mpp), -float(yaw))).astype(np.int32)
def fits(px, py, key, yaw, area, gap=.4):
    if not (0 <= px < W and 0 <= py < H) or taken[int(py), int(px)]: return False
    poly = footprint(px, py, key, yaw, gap)
    x0, y0 = poly.min(0); x1, y1 = poly.max(0) + 1
    if x0 < 0 or y0 < 0 or x1 > W or y1 > H: return False
    m = np.zeros((y1 - y0, x1 - x0), np.uint8); cv2.fillPoly(m, [poly - (x0, y0)], 1); sel = m > 0
    if not sel.any() or taken[y0:y1, x0:x1][sel].any(): return False
    return bool(area[y0:y1, x0:x1][sel].all())
def put(px, py, key, yaw, role='', y=0.0, pile=0, mark=True, zone=-1):
    px, py, yaw = float(px), float(py), float(yaw)
    if mark: cv2.fillPoly(taken, [footprint(px, py, key, yaw)], 1)
    x, z = world(px, py)
    placed.append(dict(key=key, px=px, py=py, x=round(x, 2), z=round(z, 2), yaw=round((yaw + 180) % 360, 1), pyaw=yaw, role=role,
                       y=round(float(y), 3), pile=pile, zone=zone))
    return placed[-1]
def along(deg): return -deg
def camera_yaw(pyaw):
    return min((pyaw + 90 * q for q in range(4)), key=lambda y: abs((-(y + 180) - 220 + 180) % 360 - 180))
def facing(): return camera_yaw(rng.uniform(0, 360))

assert all(COUNT[k] % NZ == 0 for k in ITEMS)
PER = {k: [COUNT[k] // NZ] * NZ for k in ITEMS}
usable_in = [inner[k] & (road_d >= 1.2) for k in range(NZ)]
usable_rim = [rim[k] & (road_d >= .8) & (inside >= 1.8) for k in range(NZ)]   # the fence's inner face is 0.3 m in
usable = [usable_in[k] | usable_rim[k] for k in range(NZ)]

def free_dt(area):
    return cv2.distanceTransform((area & (taken == 0)).astype(np.uint8), cv2.DIST_L2, 5) * mpp
def three_wheels(zk, area, tries=2500):
    """Ferris wheels 1 in a group of 3 (asked 2026-12-04, as Map 10): two side by side and one in front, all facing the
    same way. All or nothing; the tightest spot that takes them first."""
    global taken
    f = facing(); t = math.radians(-f); ux, uy = math.cos(t), math.sin(t); vx, vy = -uy, ux
    L_, W_ = FOOT['ferris1']; dx, dy = (L_ + 1.2) / 2, (W_ + 1.2) / 2
    spots = [(a_ * ux + b_ * vx, a_ * uy + b_ * vy) for a_, b_ in ((-dx, -dy), (dx, -dy), (0.0, dy))]
    dt = free_dt(area)
    ys_, xs_ = np.nonzero(dt > 4.5)
    if not len(xs_): return 0
    for j in np.argsort(dt[ys_, xs_] + nrng.uniform(0, 1.0, len(xs_)))[:tries]:
        px, py = xs_[j], ys_[j]
        pts = [(px + ox / mpp, py + oy / mpp) for ox, oy in spots]
        keep, n0 = taken.copy(), len(placed)
        ok = True
        for qx, qy in pts:
            if fits(qx, qy, 'ferris1', f, area, .5): put(qx, qy, 'ferris1', f, 'cluster of 3', zone=zk)
            else: ok = False; break
        if ok: return 3
        taken = keep; del placed[n0:]
    return 0
def single(zk, key, turns, area, pack=False, gap=.8, role='single'):
    dt = free_dt(area)
    ys_, xs_ = np.nonzero(dt > min(FOOT[key]) / 2 + gap)
    if not len(xs_): return False
    order = np.argsort(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))) if pack else np.argsort(-(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))))
    for j in order[:4000:2]:
        for yaw in turns:
            if fits(xs_[j], ys_[j], key, yaw, area, gap): put(xs_[j], ys_[j], key, yaw, role, zone=zk); return True
    return False

# 1) The fast food carts round the edge of the map: evenly along the middle of the rim, each zone its share.
for zk in range(NZ):
    band = usable_rim[zk] & (np.abs(inside - G['rim_w'] * mpp / 2) < .6)
    ys_, xs_ = np.nonzero(band)
    t = (np.arctan2(ys_ - cy, xs_ - cx) - SP[zk]) % (2 * math.pi)
    o = np.argsort(t); pts = np.c_[xs_[o], ys_[o]].astype(float)
    keep = [0]
    for i in range(1, len(pts)):
        if np.hypot(*(pts[i] - pts[keep[-1]])) * mpp >= .5: keep.append(i)
    pts = pts[keep]
    cum = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(pts, axis=0).T) * mpp)])
    n = PER['cart'][zk]; got = 0
    for s in range(n):
        i0 = int(np.searchsorted(cum, cum[-1] * (s + .5) / n))
        for off in sorted(range(-len(pts) // 2, len(pts) // 2), key=abs):
            i = min(len(pts) - 1, max(0, i0 + off))
            p0, p1 = pts[max(0, i - 3)], pts[min(len(pts) - 1, i + 3)]
            yaw = along(math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0])))
            if fits(pts[i][0], pts[i][1], 'cart', yaw, usable_rim[zk], .3): put(pts[i][0], pts[i][1], 'cart', yaw, 'rim', zone=zk); got += 1; break
    print(f'zone {zk}: rim {cum[-1]:.0f} m, carts {got}/{n}')

# 2) The big things of each zone, tried 30 times; the try that places them all and leaves the most open ground is kept.
BIG = ('castle2', 'hall2', 'tower2', 'fountain2', 'tower1', 'chest2', 'fountain1', 'ferris1')
def town(zk):
    got = 0
    keys = ['castle2'] * PER['castle2'][zk] + ['hall2'] * PER['hall2'][zk]; rng.shuffle(keys)
    for key in keys + ['tower2'] * PER['tower2'][zk]:
        f = facing(); got += single(zk, key, [f, f + 90, f + 180, f + 270], usable_in[zk], gap=rng.choice((.6, 1.0)))
    for key in ('fountain2', 'tower1', 'chest2', 'fountain1'):
        for _ in range(PER[key][zk]):
            f = facing(); turns = [f, f + 180] if key.startswith('ferris') else [f, f + 90, f + 180, f + 270]
            got += single(zk, key, turns, usable_in[zk], gap=.8) or single(zk, key, turns, usable_in[zk], pack=True, gap=.5)
    # Ferris wheels 1 in groups of 3 (a single one only for what a group cannot take).
    left = PER['ferris1'][zk]
    while left >= 3:
        n = three_wheels(zk, usable_in[zk]) or three_wheels(zk, usable[zk])
        if not n: break
        got += n; left -= 3
    for _ in range(left):
        f = facing(); got += single(zk, 'ferris1', [f, f + 180], usable_in[zk], gap=.8) or single(zk, 'ferris1', [f, f + 180], usable_in[zk], pack=True, gap=.5)
    return got
for zk in range(NZ):
    want = sum(PER[k][zk] for k in BIG)
    best = None
    for trial in range(30):
        keep, n0 = taken.copy(), len(placed)
        got = town(zk)
        room = int((free_dt(usable_in[zk]) > 2.5).sum())
        if best is None or (got, room) > best[0]: best = ((got, room), taken.copy(), placed[n0:])
        taken = keep; del placed[n0:]
        if got == want and trial >= 9: break
    taken = best[1]; placed.extend(best[2])

# 3) Piles: potions only and treasure chests only, 7 touching, 3 on top (smaller piles for what is left).
pile_no = 0
def pile(key, px, py, zk, ring_n, top_n):
    global pile_no
    pile_no += 1
    pitch = FOOT[key][0] / mpp; turn = rng.uniform(0, 60)
    bottom = [(px, py)] + [(px + math.cos(math.radians(turn + 360 / ring_n * k)) * pitch, py + math.sin(math.radians(turn + 360 / ring_n * k)) * pitch) for k in range(ring_n)]
    for qx, qy in bottom:
        put(qx, qy, key, rng.uniform(0, 360), 'pile', 0.0, pile_no, False, zk)
    for k in rng.sample(range(ring_n), top_n):
        a_, b_ = bottom[1 + k], bottom[1 + (k + 1) % ring_n]
        put((px + a_[0] + b_[0]) / 3, (py + a_[1] + b_[1]) / 3, key, rng.uniform(0, 360), 'pile', HEIGHT[key] * .85, pile_no, False, zk)
    cv2.circle(taken, (int(px), int(py)), int(2.3 / mpp), 1, -1)
def pile_shapes(n):
    sizes = {10: (6, 3), 9: (6, 2), 8: (6, 1), 7: (6, 0), 6: (4, 1)}
    out = []
    while n > 0:
        s = 10 if (n >= 16 or n == 10) else (n - 6 if n > 10 else n)
        out.append(sizes[s]); n -= s
    return out
def group_spot(area, radius):
    dt = free_dt(area)
    ys_, xs_ = np.nonzero(dt > radius + .7)
    if not len(xs_): return None
    j = int(np.argmax(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))))
    return xs_[j], ys_[j]
for zk in range(NZ):
    jobs = [('potion', s) for s in pile_shapes(PER['potion'][zk])] + [('chest1', s) for s in pile_shapes(PER['chest1'][zk])]
    rng.shuffle(jobs)
    for key, shape in jobs:
        s = group_spot(usable_in[zk], 2.0) or group_spot(usable[zk], 2.0)
        if s: pile(key, *s, zk, *shape)

# 4) Knight statues, witches and gold coins, one here one there.
def spread_one(key, zk, gap):
    for area in (usable_in[zk], usable[zk]):
        dt = free_dt(area)
        ys_, xs_ = np.nonzero(dt > max(FOOT[key]) / 2 + gap)
        for j in np.argsort(-(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))))[:300]:
            y0 = rng.uniform(0, 360)
            for yaw in (y0, y0 + 90):
                if fits(xs_[j], ys_[j], key, yaw, area, gap): put(xs_[j], ys_[j], key, yaw, 'single', zone=zk); return True
    return False
for zk in range(NZ):
    for key in ('knight', 'witch', 'coin'):
        for _ in range(PER[key][zk]): spread_one(key, zk, .7)

# 5) Royal carriages: each zone's loop, out along spoke k, round the ring to spoke k+1, back to the middle.
def resample(pts, step_px, closed):
    pts = np.asarray(pts, float)
    if closed: pts = np.vstack([pts, pts[:1]])
    seg = np.hypot(*np.diff(pts, axis=0).T); cum = np.concatenate([[0], np.cumsum(seg)])
    t = np.arange(0, cum[-1], step_px)
    return np.stack([np.interp(t, cum, pts[:, 0]), np.interp(t, cum, pts[:, 1])], 1), cum[-1]
def smooth(pts, k):
    pad = np.vstack([pts[-2 * k:], pts, pts[:2 * k]]); g = np.exp(-.5 * (np.arange(-2 * k, 2 * k + 1) / k) ** 2); g /= g.sum()
    return np.stack([np.convolve(pad[:, i], g, 'valid') for i in range(2)], 1)
def lane(pts):
    pts = np.asarray(pts, float)
    d = np.roll(pts, -1, 0) - np.roll(pts, 1, 0)
    n = np.stack([-d[:, 1], d[:, 0]], 1); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-6)
    return pts + n * (LANE / mpp)
ring = np.array(G['ring'])
ring_t = np.arctan2(ring[:, 1] - cy, ring[:, 0] - cx)
HUB = 4.5 / mpp
routes = []
for zk in range(NZ):
    a0, a1 = SP[zk], SP[zk] + 2 * math.pi / NZ
    e0, e1 = np.array(G['spoke_ends'][zk]), np.array(G['spoke_ends'][(zk + 1) % NZ])
    c = np.array([cx, cy]); u0 = (e0 - c) / np.linalg.norm(e0 - c); u1 = (e1 - c) / np.linalg.norm(e1 - c)
    rel = (ring_t - a0) % (2 * math.pi)
    sel = np.argsort(rel[rel <= (a1 - a0)]); arc = ring[rel <= (a1 - a0)][sel]
    out = [c + u0 * HUB + (e0 - c - u0 * HUB) * t for t in np.linspace(0, 1, 40)]
    back = [e1 + (c + u1 * HUB - e1) * t for t in np.linspace(0, 1, 40)]
    loop = np.vstack([out, arc[1:-1], back])
    loop, L = resample(loop, 1.0 / mpp, True)
    loop = lane(smooth(loop, 3))
    on_road = np.mean([road[int(y), int(x)] for x, y in loop])
    routes.append(dict(px=loop, zone=zk, len_m=L * mpp, on_road=on_road))
    n = PER['carriage'][zk]
    for s in range(n):
        i = int((s + .5) * len(loop) / n)
        p0, p1 = loop[i], loop[(i + 1) % len(loop)]
        put(loop[i][0], loop[i][1], 'carriage', along(math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0]))), 'driving', mark=False, zone=zk)
        placed[-1].update(route=len(routes), routeStart=i)
print('carriage loops', [(r['zone'], round(r['len_m']), f"{r['on_road']:.0%} on the road") for r in routes])

got = Counter(p['key'] for p in placed)
print(a.map, 'placed', {k: f'{got[k]}/{COUNT[k]}' for k in COUNT})
short = {k: COUNT[k] - got[k] for k in COUNT if got[k] < COUNT[k]}
if short: print('SHORT', short)
for zk in range(NZ):
    gz = Counter(p['key'] for p in placed if p['zone'] == zk)
    miss = {k: PER[k][zk] - gz[k] for k in ITEMS if gz[k] < PER[k][zk]}
    if miss: print(f'zone {zk} short', miss)

# ------------------------------------------------------------------ start (a spoke near the middle) and bots (the ring)
e = np.array(G['spoke_ends'][0]); spawn = world(*(np.array([cx, cy]) + (e - [cx, cy]) * .25))
bots = [world(*ring[int(len(ring) * (k + .5) / 7)]) for k in range(7)]

# ------------------------------------------------------------------ picture and file
COL = {'coin': (0, 215, 255), 'witch': (120, 0, 120), 'potion': (255, 0, 200), 'chest1': (0, 90, 160), 'knight': (160, 160, 160),
       'cart': (0, 140, 255), 'carriage': (0, 0, 0), 'ferris1': (200, 120, 200), 'chest2': (0, 60, 120), 'fountain1': (200, 200, 120),
       'tower1': (90, 90, 160), 'fountain2': (170, 170, 90), 'tower2': (60, 60, 120), 'castle2': (90, 90, 230), 'hall2': (60, 160, 230)}
img = im.copy()
for r in routes: cv2.polylines(img, [np.round(r['px']).astype(np.int32)], True, (0, 0, 255), 2)
for p in sorted(placed, key=lambda p: (-LEVEL[p['key']], p['y'])):
    poly = footprint(p['px'], p['py'], p['key'], p['pyaw'])
    cv2.fillPoly(img, [poly], COL[p['key']]); cv2.polylines(img, [poly], True, (20, 20, 20), 1)
cv2.imwrite(os.path.join(OUT, 'layout_castle_star5.png'), cv2.resize(img, (1400, 1400), interpolation=cv2.INTER_AREA))
items = []
for n_, p in enumerate(sorted(placed, key=lambda p: (LEVEL[p['key']], p['pile'], p['x'], p['z'])), 1):
    items.append(dict(id=f'item_{n_:05d}', prefabId=PREFAB[p['key']], type=TYPE[p['key']], level=LEVEL[p['key']], x=p['x'], z=p['z'],
                      yaw=p['yaw'], kind='rect', radius=0.0, length=SIZE[p['key']], width=SIZE[p['key']], route=p.get('route', 0),
                      routeStart=p.get('routeStart', 0), routeYaw=DRIVE_YAW if p.get('route') else 0.0, y=p['y'], pile=p['pile'],
                      points=POINTS.get(p['key'], 0)))
# The fence on the shore, its middle 1.6 m out over the sea (as Map 10), the ground strips and the boundary.
# 2026-12-04: 0.5 m out (1.6 left a strip of water between the shore and these thinner fences; the user wants them on the edge)
FENCES, FENCE_OUT = 200, 0.5
template = next(o for o in base['items'] if o['prefabId'].startswith('wall_'))
shore = max(cv2.findContours((inside >= 1.8).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=cv2.contourArea)[:, 0, :].astype(float)
outside = cv2.distanceTransform((~land).astype(np.uint8), cv2.DIST_L2, 5) * mpp
fence_line = max(cv2.findContours((land | (outside <= FENCE_OUT)).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=cv2.contourArea)[:, 0, :].astype(float)
shore_w = np.array([world(*q) for q in fence_line]); shore_w = np.vstack([shore_w, shore_w[:1]])
cum = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(shore_w, axis=0).T))])
def at(s_): return np.interp(s_, cum, shore_w[:, 0]), np.interp(s_, cum, shore_w[:, 1])
fences = []
for k in range(FENCES):
    p0, p1, m = at(cum[-1] * k / FENCES), at(cum[-1] * (k + 1) / FENCES), at(cum[-1] * (k + .5) / FENCES)
    fences.append(dict(template, x=round(m[0], 2), z=round(m[1], 2), level=3, length=round(math.dist(p0, p1) + .15, 2),
                       yaw=round(math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0])) % 360, 1), y=0.0, pile=0, points=0))
print(f'fence {FENCES} pieces of {cum[-1] / FENCES:.2f} m')
cell = 2.5; strips = dict(z=[], x0=[], x1=[]); st_ = cell / mpp
for row in np.arange(0, H, st_):
    ln = land[int(min(H - 1, row + st_ / 2))]; run = None
    for col in np.arange(0, W + st_, st_):
        on = col < W and ln[int(min(W - 1, col + st_ / 2))]
        if on and run is None: run = col
        if not on and run is not None:
            x0, z0 = world(run, row + st_ / 2); x1, _ = world(col, row + st_ / 2)
            lo, hi = min(x0, x1), max(x0, x1); pieces = max(1, math.ceil((hi - lo) / 60.0))
            for k in range(pieces):
                strips['z'].append(round(z0, 2)); strips['x0'].append(round(lo + (hi - lo) * k / pieces, 2)); strips['x1'].append(round(lo + (hi - lo) * (k + 1) / pieces, 2))
            run = None
base.update(tileZ=strips['z'], tileX0=strips['x0'], tileX1=strips['x1'], tileKind=[0] * len(strips['z']),
            boundaryX=[round(float(world(*q)[0]), 2) for q in shore[::8]], boundaryZ=[round(float(world(*q)[1]), 2) for q in shore[::8]])
for k, f in enumerate(fences, len(items) + 1): items.append(dict(f, id=f'item_{k:05d}'))
base.update(items=items, time=240.0, bots=6, groundSize=round(map_w, 2), groundSurface=round(1.0 / map_w, 5),
            spawnX=spawn[0], spawnZ=spawn[1], botX=[float(b[0]) for b in bots], botZ=[float(b[1]) for b in bots],
            routes=[dict(x=[round(world(*q)[0], 2) for q in r['px']], z=[round(world(*q)[1], 2) for q in r['px']], speed=CAR_SPEED, loop=True) for r in routes])
base.pop('finaleTrain', None)
json.dump(base, open(F, 'w', encoding='utf-8'), ensure_ascii=False)
print('written', F, len(items), 'items')
