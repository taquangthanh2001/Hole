# -*- coding: utf-8 -*-
"""Map 5 (zoo) level 1 laid out on its ring ground (make_ground_ring5.py), asked 2026-12-03:

  - the ring ("vành khuyên") is cut into 5 zones by 5 roads; every item's count split evenly over the 5;
  - feed buckets stacked in piles of buckets only;
  - the pine trees round the edge of the map, on the rim outside the outer road;
  - zebras ("ngựa") and animal shelters in groups of 3;
  - the 50 tortoises walk the roads, slowly: each zone has its loop (inner road, a spoke, outer road, the other
    spoke), 10 on each; next zones run a shared spoke the other way, so the two lanes are used;
  - the animal shelter has 2 floors worth 5 points each (animal_shelter2_05, points 10);
  - the fence: 200 long pieces on the shore, round the outside and round the lake (level 3, 1 point).

Counts and levels from the user's sheet row (2026-12-03; on 2026-12-04 fountain 2 = 30, castle 1 = 15, safari centre 2 = 15). Sizes as Map 10: each level's widest thing narrower than
anything of a higher level. Reads Temp/ground_top.png, Temp/ground_land.png (make_ground_top.py + detect_ground.py
on the new ground) and LayoutDemo/<map>/ring5.json.

  python layout_zoo_ring5.py [map05_vuon_thu] [--seed 1]
"""
import argparse, json, math, os, random
from collections import Counter
import cv2, numpy as np

ap = argparse.ArgumentParser()
ap.add_argument('map', nargs='?', default='map05_vuon_thu')
ap.add_argument('--seed', type=int, default=1)
a = ap.parse_args()
OUT = f'Docs/LevelData/LayoutDemo/{a.map}/A_Natural'
F = os.path.join(OUT, 'unity_level.json')
base = json.load(open(os.path.join(OUT, 'base_before_ring5.json'), encoding='utf-8'))
G = json.load(open(f'Docs/LevelData/LayoutDemo/{a.map}/ring5.json', encoding='utf-8'))
rng = random.Random(a.seed)
nrng = np.random.default_rng(a.seed)

# ------------------------------------------------------------------ items
# key: (prefab, item level, count, longest side m, footprint (L, W) m, type, height m). Footprint ratios measured on the
# built prefabs (Tools/Hole Dev/Dump Prefab Bounds From File): x is the long side.
def foot(L, ratio): return (L, round(L * ratio, 2))
ITEMS = {
    'bucket':    ('feed_bucket_05',         1, 330, 1.4,  foot(1.4, .941),  'Đồ vật', 1.33),
    'human':     ('human_05',               1, 270, 1.4,  foot(1.4, .976),  'người', 2.5),
    'zebra':     ('zebra_05',               1, 270, 1.4,  foot(1.4, .406),  'Động vật', 1.3),
    'pine':      ('snow_pine_tree_08',      1, 330, 1.4,  foot(1.4, .994),  'Cây', 2.0),
    'flamingo':  ('flamingo_05',            2, 160, 2.4,  foot(2.4, .619),  'Động vật', 3.5),
    'tortoise':  ('tortoise_05',            3, 50,  3.2,  foot(3.2, .794),  'Động vật', 2.2),
    'shelter':   ('animal_shelter2_05',     5, 45,  5.5,  foot(5.5, .972),  'Nhà', 9.0),
    'cart':      ('animal_feed_cart_05',    7, 10,  6.5,  foot(6.5, .741),  'Xe', 5.8),
    'elephant':  ('elephant_05',            7, 10,  5.5,  foot(5.5, .855),  'Động vật', 3.8),
    'safari1':   ('zoo_safari_center_05',   9, 20,  8.0,  foot(8.0, .636),  'Nhà', 4.7),
    'fountain2': ('stone_fountain_09',      10, 30, 10.0, foot(10.0, .887), 'Đồ vật', 10.0),
    'castle1':   ('fairytale_castle_09',    12, 15, 14.0, foot(14.0, .849), 'Nhà', 16.6),
    'safari2':   ('zoo_safari_center_05',   13, 15, 20.0, foot(20.0, .636), 'Nhà', 11.8),
    'castle2':   ('fairytale_castle_09',    13, 10, 20.0, foot(20.0, .849), 'Nhà', 23.7),
}
POINTS = {'shelter': 10}                                  # 2 floors x 5 points (the rest: the level's points)
PREFAB, LEVEL, COUNT, SIZE, FOOT, TYPE, HEIGHT = ({k: v[i] for k, v in ITEMS.items()} for i in range(7))
WALK_SPEED, LANE = 1.0, 2.0                               # the tortoises: slow (asked), metres right of the dashes
DRIVE_YAW = 180.0                                         # the tortoise's head is at -x of the model (seen in play: it walked backwards at 0)
NZ = 5

# ------------------------------------------------------------------ the ground
im = cv2.imread('Temp/ground_top.png'); H, W = im.shape[:2]
shot = json.load(open('Temp/ground_top.json'))
map_w, map_d = shot['metresX'], shot['metresZ']; mpp = map_w / W
def world(px, py): return -(px / W - .5) * map_w, -(.5 - py / H) * map_d
def hexbgr(h): return np.array([int(h[5:7], 16), int(h[3:5], 16), int(h[1:3], 16)], float)
pal = [hexbgr(h) for h in G['zones']] + [hexbgr(G['rim']), hexbgr(G['road']), hexbgr(G['dash'])]
dist = np.stack([np.linalg.norm(im.astype(float) - c, axis=2) for c in pal], 2)
label = dist.argmin(2); near = dist.min(2) < 30
land = cv2.imread('Temp/ground_land.png', 0) > 0
road = land & near & (label >= 6)
road = cv2.morphologyEx(road.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8)) > 0
inside = cv2.distanceTransform(land.astype(np.uint8), cv2.DIST_L2, 5) * mpp
road_d = cv2.distanceTransform((~road).astype(np.uint8), cv2.DIST_L2, 5) * mpp
cx, cy = G['centre']
yy, xx = np.mgrid[0:H, 0:W]
rr = np.hypot(xx - cx, yy - cy)
SP = [math.radians(s) for s in G['spokes']]
def sector(t):
    """Zone of a picture angle: between spoke k and k+1."""
    return ((t - SP[0]) % (2 * math.pi) // (2 * math.pi / NZ)).astype(int)
zone_of = sector(np.arctan2(yy - cy, xx - cx))
inner = [(label == k) & near & land & ~road for k in range(NZ)]
rim_all = (label == 5) & near & land & ~road
rim_out = [rim_all & (rr > G['out_road']) & (zone_of == k) for k in range(NZ)]
rim_in = [rim_all & (rr < G['in_road']) & (zone_of == k) for k in range(NZ)]
print('zones m2 (inner, outer rim)', [(round(inner[k].sum() * mpp * mpp), round(rim_out[k].sum() * mpp * mpp)) for k in range(NZ)],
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

PER = {k: [COUNT[k] // NZ] * NZ for k in ITEMS}           # every count here divides by 5
assert all(COUNT[k] % NZ == 0 for k in ITEMS)
OFF_ROAD = 1.2
usable_in = [inner[k] & (road_d >= OFF_ROAD) for k in range(NZ)]
usable_rim = [(rim_out[k] | rim_in[k]) & (road_d >= .8) & (inside >= 1.8) for k in range(NZ)]   # the fence's inner face is 0.3 m in
usable = [usable_in[k] | usable_rim[k] for k in range(NZ)]

def free_dt(area):
    return cv2.distanceTransform((area & (taken == 0)).astype(np.uint8), cv2.DIST_L2, 5) * mpp
def single(zk, key, turns, area, pack=False, gap=.8, role='single'):
    dt = free_dt(area)
    ys_, xs_ = np.nonzero(dt > min(FOOT[key]) / 2 + gap)
    if not len(xs_): return False
    order = np.argsort(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))) if pack else np.argsort(-(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))))
    for j in order[:4000:2]:
        for yaw in turns:
            if fits(xs_[j], ys_[j], key, yaw, area, gap): put(xs_[j], ys_[j], key, yaw, role, zone=zk); return True
    return False
def cluster(zk, radius, members, area, tries=2500, pack=False):
    """A group at once: members(px, py) -> [(key, px, py, yaw, role)]. All or nothing."""
    global taken
    dt = free_dt(area)
    ys_, xs_ = np.nonzero(dt > radius)
    if not len(xs_): return False
    order = np.argsort(dt[ys_, xs_] + nrng.uniform(0, 1.0, len(xs_))) if pack else np.argsort(-(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))))
    for j in order[:tries]:
        px, py = xs_[j], ys_[j]
        keep, n0 = taken.copy(), len(placed)
        ok = True
        for key, qx, qy, yaw, role in members(px, py):
            if fits(qx, qy, key, yaw, area, .4): put(qx, qy, key, yaw, role, zone=zk)
            else: ok = False; break
        if ok: return True
        taken = keep; del placed[n0:]
    return False

# 1) The pine trees round the edge of the map: evenly along the middle of the outer rim, each zone its share.
r_line = (G['out_road'] + G['road_w'] / 2 + G['out_r']) / 2
for zk in range(NZ):
    n = PER['pine'][zk]; got = 0
    a0 = SP[zk]
    for s in range(n):
        for off in sorted(range(-20, 21), key=abs):
            t = a0 + 2 * math.pi / NZ * (s + .5 + off * .05) / n
            if sector(np.array([t]))[0] != zk: continue
            p = (cx + math.cos(t) * r_line, cy + math.sin(t) * r_line)
            yaw = along(math.degrees(t) + 90)
            if fits(p[0], p[1], 'pine', yaw, usable_rim[zk], .1): put(p[0], p[1], 'pine', yaw, 'rim', zone=zk); got += 1; break
    print(f'zone {zk}: pines {got}/{n}')

# 2) The big things of each zone (castles, safari centres, fountains, carts, elephants) and the animal shelters in
# groups of 3, tried 30 times; the try that places them all and leaves the most open ground is kept.
def row_of(key, n):
    """n of key side by side, facing the same way."""
    def members(px, py):
        f = facing(); t = math.radians(-f); ux, uy = math.cos(t), math.sin(t)
        L_ = FOOT[key][0] + .9
        return [(key, px + (i - (n - 1) / 2) * L_ * ux / mpp, py + (i - (n - 1) / 2) * L_ * uy / mpp, f, f'group of {n}') for i in range(n)]
    return members
BIG = ('castle2', 'safari2', 'castle1', 'safari1', 'fountain2', 'cart', 'elephant')
def town(zk):
    got = 0
    keys = ['castle2'] * PER['castle2'][zk] + ['safari2'] * PER['safari2'][zk]; rng.shuffle(keys)
    for key in keys + ['castle1'] * PER['castle1'][zk]:
        f = facing(); got += single(zk, key, [f, f + 90, f + 180, f + 270], usable_in[zk], gap=rng.choice((.6, 1.0)))
    for _ in range(PER['shelter'][zk] // 3):
        got += 3 * cluster(zk, FOOT['shelter'][0] * 1.4, row_of('shelter', 3), usable_in[zk], tries=600)
    for key in ('safari1', 'fountain2', 'cart', 'elephant'):
        for _ in range(PER[key][zk]):
            f = facing()
            got += single(zk, key, [f, f + 90, f + 180, f + 270], usable_in[zk], gap=.8) or \
                single(zk, key, [f, f + 90, f + 180, f + 270], usable_in[zk], pack=True, gap=.5)
    return got
for zk in range(NZ):
    want = sum(PER[k][zk] for k in BIG + ('shelter',))
    best = None
    for trial in range(30):
        keep, n0 = taken.copy(), len(placed)
        got = town(zk)
        room = int((free_dt(usable_in[zk]) > 2.5).sum())
        if best is None or (got, room) > best[0]: best = ((got, room), taken.copy(), placed[n0:])
        taken = keep; del placed[n0:]
        if got == want and trial >= 9: break
    taken = best[1]; placed.extend(best[2])

# 3) Feed buckets in piles of buckets only: 7 touching, 3 on top (smaller piles for what is left).
pile_no = 0
def bucket_pile(px, py, zk, ring_n, top_n):
    global pile_no
    pile_no += 1
    pitch = 1.4 / mpp; turn = rng.uniform(0, 60)
    bottom = [(px, py)] + [(px + math.cos(math.radians(turn + 360 / ring_n * k)) * pitch, py + math.sin(math.radians(turn + 360 / ring_n * k)) * pitch) for k in range(ring_n)]
    for qx, qy in bottom:
        put(qx, qy, 'bucket', rng.uniform(0, 360), 'pile', 0.0, pile_no, False, zk)
    for k in rng.sample(range(ring_n), top_n):
        a_, b_ = bottom[1 + k], bottom[1 + (k + 1) % ring_n]
        put((px + a_[0] + b_[0]) / 3, (py + a_[1] + b_[1]) / 3, 'bucket', rng.uniform(0, 360), 'pile', HEIGHT['bucket'] - .1, pile_no, False, zk)
    cv2.circle(taken, (int(px), int(py)), int(2.3 / mpp), 1, -1)
def pile_shapes(n):
    """Piles adding up to n: 10s (1 + 6 + 3), the rest one pile of 6..9, or two when that does not divide."""
    sizes = {10: (6, 3), 9: (6, 2), 8: (6, 1), 7: (6, 0), 6: (4, 1)}
    out = []
    while n > 0:
        if n >= 16 or n == 10: s = 10
        elif n > 10: s = n - 6
        else: s = n
        out.append(sizes[s]); n -= s
    return out
def group_spot(area, radius):
    dt = free_dt(area)
    ys_, xs_ = np.nonzero(dt > radius + .7)
    if not len(xs_): return None
    j = int(np.argmax(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))))
    return xs_[j], ys_[j]
for zk in range(NZ):
    for shape in pile_shapes(PER['bucket'][zk]):
        s = group_spot(usable_in[zk], 2.0) or group_spot(usable[zk], 2.0)
        if s: bucket_pile(*s, zk, *shape)

# 4) Zebras in groups of 3 (side by side), then flamingos and people one here one there.
for zk in range(NZ):
    for _ in range(PER['zebra'][zk] // 3):
        cluster(zk, 1.5, row_of('zebra', 3), usable_in[zk], tries=800) or cluster(zk, 1.2, row_of('zebra', 3), usable[zk], tries=800, pack=True)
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
    for _ in range(PER['flamingo'][zk]): spread_one('flamingo', zk, .7)
    for _ in range(PER['human'][zk]): spread_one('human', zk, .7)

# 5) Tortoises walking each zone's loop: inner road, the next spoke out, the outer road back, the spoke in.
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
routes = []
for zk in range(NZ):
    a0, a1 = SP[zk], SP[zk] + 2 * math.pi / NZ
    ri, ro = G['in_road'], G['out_road']
    t_in = np.linspace(a0, a1, 200); t_out = np.linspace(a1, a0, 400)
    loop = np.vstack([np.c_[cx + np.cos(t_in) * ri, cy + np.sin(t_in) * ri],
                      [(cx + math.cos(a1) * r, cy + math.sin(a1) * r) for r in np.linspace(ri, ro, 60)[1:-1]],
                      np.c_[cx + np.cos(t_out) * ro, cy + np.sin(t_out) * ro],
                      [(cx + math.cos(a0) * r, cy + math.sin(a0) * r) for r in np.linspace(ro, ri, 60)[1:-1]]])
    loop, L = resample(loop, 1.0 / mpp, True)
    loop = lane(smooth(loop, 3))
    on_road = np.mean([road[int(y), int(x)] for x, y in loop])
    routes.append(dict(px=loop, zone=zk, len_m=L * mpp, on_road=on_road))
    n = PER['tortoise'][zk]
    for s in range(n):
        i = int((s + .5) * len(loop) / n)
        p0, p1 = loop[i], loop[(i + 1) % len(loop)]
        put(loop[i][0], loop[i][1], 'tortoise', along(math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0]))), 'walking', mark=False, zone=zk)
        placed[-1].update(route=len(routes), routeStart=i)
print('tortoise loops', [(r['zone'], round(r['len_m']), f"{r['on_road']:.0%} on the road") for r in routes])

got = Counter(p['key'] for p in placed)
print(a.map, 'placed', {k: f'{got[k]}/{COUNT[k]}' for k in COUNT})
short = {k: COUNT[k] - got[k] for k in COUNT if got[k] < COUNT[k]}
if short: print('SHORT', short)
for zk in range(NZ):
    gz = Counter(p['key'] for p in placed if p['zone'] == zk)
    miss = {k: PER[k][zk] - gz[k] for k in ITEMS if gz[k] < PER[k][zk]}
    if miss: print(f'zone {zk} short', miss)

# ------------------------------------------------------------------ start (on the inner road) and bots (on the outer one)
t0 = SP[0] + math.pi / NZ
spawn = world(cx + math.cos(t0) * G['in_road'], cy + math.sin(t0) * G['in_road'])
bots = [world(cx + math.cos(t0 + 2 * math.pi * k / 7) * G['out_road'], cy + math.sin(t0 + 2 * math.pi * k / 7) * G['out_road']) for k in range(7)]

# ------------------------------------------------------------------ picture and file
COL = {'bucket': (60, 160, 230), 'human': (0, 0, 220), 'zebra': (255, 255, 255), 'pine': (40, 140, 40), 'flamingo': (180, 120, 255),
       'tortoise': (0, 0, 0), 'shelter': (40, 90, 150), 'cart': (0, 140, 255), 'elephant': (150, 150, 150), 'safari1': (0, 200, 200),
       'fountain2': (200, 200, 120), 'castle1': (160, 160, 255), 'safari2': (0, 120, 160), 'castle2': (90, 90, 230)}
img = im.copy()
for r in routes: cv2.polylines(img, [np.round(r['px']).astype(np.int32)], True, (0, 0, 255), 2)
for p in sorted(placed, key=lambda p: (-LEVEL[p['key']], p['y'])):
    poly = footprint(p['px'], p['py'], p['key'], p['pyaw'])
    cv2.fillPoly(img, [poly], COL[p['key']]); cv2.polylines(img, [poly], True, (20, 20, 20), 1)
cv2.imwrite(os.path.join(OUT, 'layout_zoo_ring5.png'), cv2.resize(img, (1400, 1400), interpolation=cv2.INTER_AREA))
items = []
for n_, p in enumerate(sorted(placed, key=lambda p: (LEVEL[p['key']], p['pile'], p['x'], p['z'])), 1):
    items.append(dict(id=f'item_{n_:05d}', prefabId=PREFAB[p['key']], type=TYPE[p['key']], level=LEVEL[p['key']], x=p['x'], z=p['z'],
                      yaw=p['yaw'], kind='rect', radius=0.0, length=SIZE[p['key']], width=SIZE[p['key']], route=p.get('route', 0),
                      routeStart=p.get('routeStart', 0), routeYaw=DRIVE_YAW if p.get('route') else 0.0, y=p['y'], pile=p['pile'],
                      points=POINTS.get(p['key'], 0)))
# The fence on both shores (the outside and the lake), shared by length, its middle 1.6 m out over the water (as Map 10).
# 2026-12-04: 0.5 m out (1.6 left a strip of water between the shore and these thinner fences; the user wants them on the edge)
FENCES, FENCE_OUT = 200, 0.5
template = next(o for o in base['items'] if o['prefabId'].startswith('wall_'))
outside = cv2.distanceTransform((~land).astype(np.uint8), cv2.DIST_L2, 5) * mpp
grown = (land | (outside <= FENCE_OUT)).astype(np.uint8)
cs, hier = cv2.findContours(grown, cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE)
outer_i = max((i for i in range(len(cs)) if hier[0][i][3] < 0), key=lambda i: cv2.contourArea(cs[i]))
loops = [cs[outer_i][:, 0, :].astype(float)] + [cs[i][:, 0, :].astype(float) for i in range(len(cs))
                                                 if hier[0][i][3] == outer_i and cv2.contourArea(cs[i]) > 1000]
def length(c): return float(np.sum(np.hypot(*np.diff(np.vstack([c, c[:1]]), axis=0).T))) * mpp
lens = [length(c) for c in loops]
counts = [int(round(FENCES * L / sum(lens))) for L in lens]; counts[0] += FENCES - sum(counts)
fences = []
for c, n in zip(loops, counts):
    w_ = np.array([world(*q) for q in c]); w_ = np.vstack([w_, w_[:1]])
    cum = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(w_, axis=0).T))])
    at = lambda s_: (np.interp(s_, cum, w_[:, 0]), np.interp(s_, cum, w_[:, 1]))
    for k in range(n):
        p0, p1, m = at(cum[-1] * k / n), at(cum[-1] * (k + 1) / n), at(cum[-1] * (k + .5) / n)
        fences.append(dict(template, x=round(m[0], 2), z=round(m[1], 2), level=3, length=round(math.dist(p0, p1) + .15, 2),
                           yaw=round(math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0])) % 360, 1), y=0.0, pile=0, points=0))
print('fence', counts, 'pieces, about', [round(L / n, 2) for L, n in zip(lens, counts)], 'm each')
shore = max(cv2.findContours((inside >= 1.8).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=cv2.contourArea)[:, 0, :].astype(float)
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
# The new ground is a 1 m slab on the 299.3 m picture square (make_ground_glb.py), as Map 10's.
base.update(items=items, time=240.0, bots=6, groundSize=round(map_w, 2), groundSurface=round(1.0 / map_w, 5),
            spawnX=spawn[0], spawnZ=spawn[1], botX=[float(b[0]) for b in bots], botZ=[float(b[1]) for b in bots],
            routes=[dict(x=[round(world(*q)[0], 2) for q in r['px']], z=[round(world(*q)[1], 2) for q in r['px']], speed=WALK_SPEED, loop=True) for r in routes])
base.pop('finaleTrain', None)
json.dump(base, open(F, 'w', encoding='utf-8'), ensure_ascii=False)
print('written', F, len(items), 'items')
