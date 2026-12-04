# -*- coding: utf-8 -*-
"""Map 2 (beach resort) level 1 laid out on its leaf ground (make_ground_leaf5.py), asked 2026-12-03:

  - the leaf is cut into 5 zones by water channels (not roads), every item's count the same in each zone;
  - seashells piled with seashells only, beach balls piled with beach balls only;
  - the sun loungers spread evenly round the edge of each zone (its shore);
  - the 50 speedboats run round each piece of the leaf, down the channels and round the coast (2026-12-04), 10 a
    piece;
  - ferris wheels 1 and 2: each cabin 1 point, the wheel itself 2 (item points 2; the cabins drop off at +1);
  - beach cafes 1 and 2: 3 floors of 3 points (item points 9);
  - no fence ("không có tường").

Counts and levels from the user's sheet row (2026-12-03); the pot ("chậu cây") is Map 10's ticket_10, the ferris
wheel Map 10's. Sizes as Map 10: each level's widest thing narrower than anything of a higher level. Reads
Temp/ground_top.png, Temp/ground_land.png (make_ground_top.py + detect_ground.py on the new ground) and
LayoutDemo/<map>/leaf5.json.

  python layout_beach_leaf5.py [map02_beach_resort] [--seed 1]
"""
import argparse, json, math, os, random
from collections import Counter
import cv2, numpy as np

ap = argparse.ArgumentParser()
ap.add_argument('map', nargs='?', default='map02_beach_resort')
ap.add_argument('--seed', type=int, default=2)    # 2026-12-03: the first seed where everything fits
a = ap.parse_args()
OUT = f'Docs/LevelData/LayoutDemo/{a.map}/A_Natural'
F = os.path.join(OUT, 'unity_level.json')
base = json.load(open(os.path.join(OUT, 'base_before_leaf5.json'), encoding='utf-8'))
G = json.load(open(f'Docs/LevelData/LayoutDemo/{a.map}/leaf5.json', encoding='utf-8'))
rng = random.Random(a.seed)
nrng = np.random.default_rng(a.seed)

# ------------------------------------------------------------------ items
def foot(L, ratio): return (L, round(L * ratio, 2))
ITEMS = {
    'shell':     ('seashell_02',          1, 330, 1.4,  foot(1.4, .700),   'Đồ vật', .93),
    'bather':    ('beachgoer_02',         1, 270, 1.4,  foot(1.4, .912),   'người', 2.3),
    'ball':      ('beach_ball_02',        1, 330, 1.4,  foot(1.4, 1.0),    'Đồ vật', 1.4),
    'pot':       ('ticket_10',            1, 270, 1.4,  foot(1.4, 1.0),    'Đồ vật', 1.2),
    'lounger':   ('beach_chair_02',       2, 80,  2.4,  foot(2.4, .834),   'Đồ vật', 2.2),
    'banana':    ('banana_boat_02',       2, 80,  2.4,  foot(2.4, .425),   'Đồ vật', 1.0),
    'speedboat': ('speedboat_02',         3, 50,  3.2,  foot(3.2, .714),   'Xe', 2.1),
    'ferris1':   ('ferris_wheel_10',      5, 90,  5.5,  (5.44, 2.69),      'Nhà', 6.0),
    'cafe1':     ('beach_cafe_02',        7, 10,  6.5,  foot(6.5, .995),   'Nhà', 19.7),
    'guard1':    ('lifeguard_tower_02',   7, 10,  6.0,  foot(6.0, .790),   'Nhà', 9.8),
    'guard2':    ('lifeguard_tower_02',   9, 20,  8.0,  foot(8.0, .790),   'Nhà', 13.1),
    'hotel1':    ('resort_hotel_02',      10, 20, 10.0, foot(10.0, .760),  'Nhà', 10.8),
    'cafe2':     ('beach_cafe_02',        12, 10, 14.0, foot(14.0, .995),  'Nhà', 42.4),
    'ferris2':   ('ferris_wheel_10',      13, 10, 28.0, (27.7, 13.7),      'Nhà', 28.0),
    'hotel2':    ('resort_hotel_02',      13, 10, 20.0, foot(20.0, .760),  'Nhà', 21.6),
}
POINTS = {'ferris1': 2, 'ferris2': 2, 'cafe1': 9, 'cafe2': 9}   # the wheel 2 (its cabins +1 each), the cafe 3 floors x 3
PREFAB, LEVEL, COUNT, SIZE, FOOT, TYPE, HEIGHT = ({k: v[i] for k, v in ITEMS.items()} for i in range(7))
BOAT_SPEED, BOAT_LANE = 3.5, 2.0                         # metres right of the channel's middle
DRIVE_YAW = 180.0                                        # the speedboat's nose is at -x of the model (it ran backwards at 0, user 2026-12-04)
NZ = 5

# ------------------------------------------------------------------ the ground: 5 pieces of land, water between them
im = cv2.imread('Temp/ground_top.png'); H, W = im.shape[:2]
shot = json.load(open('Temp/ground_top.json'))
map_w, map_d = shot['metresX'], shot['metresZ']; mpp = map_w / W
def world(px, py): return -(px / W - .5) * map_w, -(.5 - py / H) * map_d
land = cv2.imread('Temp/ground_land.png', 0) > 0
n_, lab_, st_, cen_ = cv2.connectedComponentsWithStats(land.astype(np.uint8), 8)
comps = [i for i in range(1, n_) if st_[i, cv2.CC_STAT_AREA] * mpp * mpp > 500]
assert len(comps) == NZ, f'{len(comps)} pieces of land'
# The same order as make_ground_leaf5.py: from the leaf's top down, left before right.
comps = sorted(comps, key=lambda i: (round(cen_[i][1] / 150), cen_[i][0]))
zone_m = [lab_ == i for i in comps]
inside = cv2.distanceTransform(land.astype(np.uint8), cv2.DIST_L2, 5) * mpp
print('zones m2', [round(m.sum() * mpp * mpp) for m in zone_m])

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
usable = [m & (inside >= 1.2) for m in zone_m]           # off the very edge
usable_in = [m & (inside >= 4.5) for m in zone_m]        # inside the ring of sun loungers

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

# 1) Sun loungers evenly round each zone's shore, 3.2 m in (their middle), facing the water.
for zk in range(NZ):
    band = (zone_m[zk] & (np.abs(inside - 3.2) < .5)).astype(np.uint8)
    c = max(cv2.findContours(band, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=len)[:, 0, :].astype(float)
    seg = np.hypot(*np.diff(np.vstack([c, c[:1]]), axis=0).T); cum = np.concatenate([[0], np.cumsum(seg)])
    n = PER['lounger'][zk]; got = 0
    for s in range(n):
        i0 = int(np.searchsorted(cum, cum[-1] * (s + .5) / n)) % len(c)
        done = False
        for off in sorted(range(-len(c) // 2, len(c) // 2, 2), key=abs):     # the nearest free spot along the shore
            i = (i0 + off) % len(c)
            p0, p1 = c[(i - 4) % len(c)], c[(i + 4) % len(c)]
            t_ = math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0]))
            for yaw in (along(t_ + 90), along(t_)):            # the long side across the shore, else along it
                if fits(c[i][0], c[i][1], 'lounger', yaw, usable[zk], .3):
                    put(c[i][0], c[i][1], 'lounger', yaw, 'shore', zone=zk); got += 1; done = True; break
            if done: break
    print(f'zone {zk}: shore {cum[-1] * mpp:.0f} m, loungers {got}/{n}')

# 2) The big things of each zone, tried 30 times; the try that places them all and leaves the most open ground is kept.
BIG = ('ferris2', 'hotel2', 'cafe2', 'hotel1', 'guard2', 'cafe1', 'guard1', 'ferris1')
def town(zk):
    got = 0
    keys = ['ferris2'] * PER['ferris2'][zk] + ['hotel2'] * PER['hotel2'][zk]; rng.shuffle(keys)
    for key in keys + ['cafe2'] * PER['cafe2'][zk]:
        f = facing(); turns = [f, f + 180] if key.startswith('ferris') else [f, f + 90, f + 180, f + 270]
        got += single(zk, key, turns, usable_in[zk], gap=rng.choice((.6, 1.0)))
    for key in ('hotel1', 'guard2', 'cafe1', 'guard1'):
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
        # The biggest things first (90 wheels 1 since 2026-12-04 crowd a zone): a try that drops a giant wheel or a
        # hotel never wins over one that places them all.
        bigs = sum(1 for q in placed[n0:] if q['key'] in ('ferris2', 'hotel2', 'cafe2'))
        if best is None or (bigs, got, room) > best[0]: best = ((bigs, got, room), taken.copy(), placed[n0:])
        taken = keep; del placed[n0:]
        if got == want and trial >= 9: break
    taken = best[1]; placed.extend(best[2])

# 3) Piles: seashells only and beach balls only, 7 touching, 3 on top (smaller piles for what is left).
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
        put((px + a_[0] + b_[0]) / 3, (py + a_[1] + b_[1]) / 3, key, rng.uniform(0, 360), 'pile', HEIGHT[key] * .75, pile_no, False, zk)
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
    jobs = [('shell', s) for s in pile_shapes(PER['shell'][zk])] + [('ball', s) for s in pile_shapes(PER['ball'][zk])]
    rng.shuffle(jobs)
    for key, shape in jobs:
        s = group_spot(usable_in[zk], 2.0) or group_spot(usable[zk], 2.0)
        if s: pile(key, *s, zk, *shape)

# 4) Banana boats, people and plant pots, one here one there.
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
    for key in ('banana', 'bather', 'pot'):
        for _ in range(PER[key][zk]): spread_one(key, zk, .7)

# 5) Speedboats round each piece of the leaf (asked 2026-12-04: "through the channels and round the map"): a loop
# BOAT_OFF metres off its shore, so it runs down the channels on its sides and round the open coast. Every loop turns
# the same way round its island: in a channel the two islands' boats pass on either side, the other way.
def resample(pts, step_px, closed):
    pts = np.asarray(pts, float)
    if closed: pts = np.vstack([pts, pts[:1]])
    seg = np.hypot(*np.diff(pts, axis=0).T); cum = np.concatenate([[0], np.cumsum(seg)])
    t = np.arange(0, cum[-1], step_px)
    return np.stack([np.interp(t, cum, pts[:, 0]), np.interp(t, cum, pts[:, 1])], 1), cum[-1]
def smooth(pts, k):
    pad = np.vstack([pts[-2 * k:], pts, pts[:2 * k]]); g = np.exp(-.5 * (np.arange(-2 * k, 2 * k + 1) / k) ** 2); g /= g.sum()
    return np.stack([np.convolve(pad[:, i], g, 'valid') for i in range(2)], 1)
def signed_area(p): return .5 * float(np.sum(p[:, 0] * np.roll(p[:, 1], -1) - np.roll(p[:, 0], -1) * p[:, 1]))
BOAT_OFF = 2.8                                            # channels are 10 m: two loops 4.4 m apart in the middle
water = ~land
routes = []
for zk in range(NZ):
    off_shore = cv2.distanceTransform((~zone_m[zk]).astype(np.uint8), cv2.DIST_L2, 5) * mpp
    c = max(cv2.findContours((off_shore <= BOAT_OFF).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=len)[:, 0, :].astype(float)
    loop, L = resample(c, 1.0 / mpp, True)
    loop = smooth(loop, 4)
    if signed_area(loop) < 0: loop = loop[::-1].copy()    # the same way round for every island
    on_water = np.mean([water[int(y), int(x)] for x, y in loop])
    routes.append(dict(px=loop, len_m=L * mpp, on_water=on_water))
    n = COUNT['speedboat'] // NZ
    for s in range(n):
        i = int((s + .5) * len(loop) / n)
        p0, p1 = loop[i], loop[(i + 1) % len(loop)]
        put(loop[i][0], loop[i][1], 'speedboat', along(math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0]))), 'boating', mark=False, zone=zk)
        placed[-1].update(route=len(routes), routeStart=i)
print('boat loops', [(round(r['len_m']), f"{r['on_water']:.0%} on water") for r in routes])

got = Counter(p['key'] for p in placed)
print(a.map, 'placed', {k: f'{got[k]}/{COUNT[k]}' for k in COUNT})
short = {k: COUNT[k] - got[k] for k in COUNT if got[k] < COUNT[k]}
if short: print('SHORT', short)
for zk in range(NZ):
    gz = Counter(p['key'] for p in placed if p['zone'] == zk)
    miss = {k: PER[k][zk] - gz[k] for k in ITEMS if k != 'speedboat' and gz[k] < PER[k][zk]}
    if miss: print(f'zone {zk} short', miss)

# ------------------------------------------------------------------ start and bots: on land, spread over the zones
def open_spot(zk):
    dt = free_dt(usable[zk]); y_, x_ = np.unravel_index(int(np.argmax(dt)), dt.shape); return world(x_, y_)
spawn = open_spot(1)
bots = [open_spot(k % NZ) for k in range(7)]

# ------------------------------------------------------------------ picture and file
COL = {'shell': (200, 220, 255), 'bather': (0, 0, 220), 'ball': (0, 120, 255), 'pot': (40, 140, 40), 'lounger': (255, 255, 255),
       'banana': (0, 230, 255), 'speedboat': (0, 0, 0), 'ferris1': (200, 120, 200), 'cafe1': (40, 90, 150), 'guard1': (0, 60, 200),
       'guard2': (0, 40, 160), 'hotel1': (160, 160, 255), 'cafe2': (20, 50, 110), 'ferris2': (140, 0, 140), 'hotel2': (90, 90, 230)}
img = im.copy()
for r in routes: cv2.polylines(img, [np.round(r['px']).astype(np.int32)], True, (0, 0, 255), 2)
for p in sorted(placed, key=lambda p: (-LEVEL[p['key']], p['y'])):
    poly = footprint(p['px'], p['py'], p['key'], p['pyaw'])
    cv2.fillPoly(img, [poly], COL[p['key']]); cv2.polylines(img, [poly], True, (20, 20, 20), 1)
cv2.imwrite(os.path.join(OUT, 'layout_beach_leaf5.png'), cv2.resize(img, (1400, 1400), interpolation=cv2.INTER_AREA))
items = []
for n_, p in enumerate(sorted(placed, key=lambda p: (LEVEL[p['key']], p['pile'], p['x'], p['z'])), 1):
    items.append(dict(id=f'item_{n_:05d}', prefabId=PREFAB[p['key']], type=TYPE[p['key']], level=LEVEL[p['key']], x=p['x'], z=p['z'],
                      yaw=p['yaw'], kind='rect', radius=0.0, length=SIZE[p['key']], width=SIZE[p['key']], route=p.get('route', 0),
                      routeStart=p.get('routeStart', 0), routeYaw=DRIVE_YAW if p.get('route') else 0.0, y=p['y'], pile=p['pile'],
                      points=POINTS.get(p['key'], 0), loop=True))
# No fence (asked). The ground strips and the boundary (the largest piece's shore is enough for the importer's checks).
shore = max(cv2.findContours((inside >= 1.8).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=cv2.contourArea)[:, 0, :].astype(float)
leaf_all = cv2.morphologyEx(land.astype(np.uint8), cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (81, 81)))
outline = max(cv2.findContours(leaf_all, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=cv2.contourArea)[:, 0, :].astype(float)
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
# The boundary: the whole leaf (channels included), so the boats and the cross-channel spots count as on the island.
base.update(tileZ=strips['z'], tileX0=strips['x0'], tileX1=strips['x1'], tileKind=[0] * len(strips['z']),
            boundaryX=[round(float(world(*q)[0]), 2) for q in outline[::8]], boundaryZ=[round(float(world(*q)[1]), 2) for q in outline[::8]])
base.update(items=items, time=240.0, bots=6, groundSize=round(map_w, 2), groundSurface=round(1.0 / map_w, 5),
            spawnX=spawn[0], spawnZ=spawn[1], botX=[float(b[0]) for b in bots], botZ=[float(b[1]) for b in bots],
            routes=[dict(x=[round(world(*q)[0], 2) for q in r['px']], z=[round(world(*q)[1], 2) for q in r['px']], speed=BOAT_SPEED, loop=True) for r in routes])
base.pop('finaleTrain', None)
json.dump(base, open(F, 'w', encoding='utf-8'), ensure_ascii=False)
print('written', F, len(items), 'items')
