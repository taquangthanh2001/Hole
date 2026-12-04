# -*- coding: utf-8 -*-
"""Map 8 (winter town) level 1 laid out on its three-round ground (make_ground_winter3.py), asked 2026-12-03:

  - 4 zones: the 3 round islands (inside their ring road, plus the rim of land outside it) and the middle (the
    triangle between them, plus the land outside the joining roads); every item's count split evenly over the 4,
    what does not divide goes to the middle;
  - snowballs in piles of snowballs only (7 touching, 3 on top), gift boxes in tiered pyramids of gift boxes only;
  - the 50 wooden sleds drive the roads: a loop round each round island, and a loop round the triangle over the
    joining roads (the other lane on the rings, so they never meet);
  - the snowy pine trees (both kinds) round the rim of the map, outside the roads;
  - the winter market stalls in groups of 3 (5 a zone: a group of 3 and one of 2);
  - 2026-12-04: "nhà gỗ tuyết 1" (level 5) is the 5-floor cabin, 2 points a floor (winter_cabin5_08, points 10);
    "nhà gỗ tuyết 2" (level 13, 20) is one floor eaten whole (winter_cabin1_08, 14 points);
  - the fence: 200 long pieces on the shore (level 3, 1 point), as on Map 10.

Counts and levels from the user's sheet row (2026-12-03; level 1 changed the same day to snowballs 330, Santas 270,
gift boxes 330, coins 270 = 1200); level 13 = 10 + 10 (their answer). Sizes as Map 10:
each level's widest thing narrower than anything of a higher level. Reads Temp/ground_top.png, Temp/ground_land.png
(make_ground_top.py + detect_ground.py on the new ground) and LayoutDemo/<map>/winter3.json.

  python layout_winter3.py [map08_thi_tran_mua_dong] [--seed 1]
"""
import argparse, json, math, os, random
from collections import Counter
import cv2, numpy as np

ap = argparse.ArgumentParser()
ap.add_argument('map', nargs='?', default='map08_thi_tran_mua_dong')
ap.add_argument('--seed', type=int, default=1)
a = ap.parse_args()
OUT = f'Docs/LevelData/LayoutDemo/{a.map}/A_Natural'
F = os.path.join(OUT, 'unity_level.json')
base = json.load(open(os.path.join(OUT, 'base_before_winter3.json'), encoding='utf-8'))
G = json.load(open(f'Docs/LevelData/LayoutDemo/{a.map}/winter3.json', encoding='utf-8'))
rng = random.Random(a.seed)
nrng = np.random.default_rng(a.seed)

# ------------------------------------------------------------------ items
# key: (prefab, item level, count, longest side m, footprint (L, W) m, type, height m). Footprint ratios measured on the
# built prefabs (Tools/Hole Dev/Dump Prefab Bounds From File): x is the long side.
def foot(L, ratio): return (L, round(L * ratio, 2))
ITEMS = {
    'snowball':  ('snowball_08',            1, 330, 1.4,  foot(1.4, .999),  'Đồ vật', 1.4),
    'santa':     ('santa_claus_08',         1, 270, 1.4,  foot(1.4, .921),  'người', 2.4),
    'gift':      ('gift_box_08',            1, 330, 1.4,  foot(1.4, .997),  'Đồ vật', 1.74),
    'coin':      ('gold_coin_09',           1, 270, 1.4,  foot(1.4, .647),  'Đồ vật', .97),
    'pine1':     ('snow_pine_tree_08',      2, 80,  2.4,  foot(2.4, .994),  'Cây', 3.5),
    'snowman':   ('snowman_08',             2, 80,  2.4,  foot(2.4, .799),  'Đồ vật', 3.0),
    'sled':      ('santa_sled_08',          3, 50,  3.2,  foot(3.2, .467),  'Xe', 1.05),
    'cabin1':    ('winter_cabin5_08',       5, 45,  5.5,  foot(5.5, .898),  'Nhà', 18.0),
    'pine2':     ('snow_pine_tree_08',      7, 10,  6.5,  foot(6.5, .994),  'Cây', 9.5),
    'fountain1': ('stone_fountain_09',      7, 10,  5.5,  foot(5.5, .887),  'Đồ vật', 5.5),
    'stall':     ('winter_market_stall_08', 9, 20,  8.0,  foot(8.0, .756),  'Nhà', 9.0),
    'fountain2': ('stone_fountain_09',      10, 30, 10.0, foot(10.0, .887), 'Đồ vật', 10.0),
    'hall1':     ('winter_town_hall_08',    12, 15, 14.0, foot(14.0, .704), 'Nhà', 16.5),
    'hall2':     ('winter_town_hall_08',    13, 10, 20.0, foot(20.0, .704), 'Nhà', 23.6),
    'cabin2':    ('winter_cabin1_08',       13, 20, 16.0, foot(16.0, .898), 'Nhà', 18.0),
}
# 2026-12-04: cabin 1 has the 5 floors of 2 points; cabin 2 is one floor eaten whole (its level's 14 points).
POINTS = {'cabin1': 10}
PREFAB, LEVEL, COUNT, SIZE, FOOT, TYPE, HEIGHT = ({k: v[i] for k, v in ITEMS.items()} for i in range(7))
CAR_SPEED, LANE = 3.5, 2.0
DRIVE_YAW = 0.0                                            # the sled's nose along +x of the model (checked in play)

# ------------------------------------------------------------------ the ground
im = cv2.imread('Temp/ground_top.png'); H, W = im.shape[:2]
shot = json.load(open('Temp/ground_top.json'))
map_w, map_d = shot['metresX'], shot['metresZ']; mpp = map_w / W
def world(px, py): return -(px / W - .5) * map_w, -(.5 - py / H) * map_d
def hexbgr(h): return np.array([int(h[5:7], 16), int(h[3:5], 16), int(h[1:3], 16)], float)
# Colours: the rounds (one blue since 2026-12-04, told apart by where they are), the middle, the rim, the road, the dashes.
pal = [hexbgr(G['rounds'][0]), hexbgr(G['middle']), hexbgr(G.get('rim', G['middle'])), hexbgr(G['road']), hexbgr(G['dash'])]
dist = np.stack([np.linalg.norm(im.astype(float) - c, axis=2) for c in pal], 2)
label = dist.argmin(2); near = dist.min(2) < 40
land = cv2.imread('Temp/ground_land.png', 0) > 0
road = land & near & (label >= 3)
road = cv2.morphologyEx(road.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8)) > 0
inside = cv2.distanceTransform(land.astype(np.uint8), cv2.DIST_L2, 5) * mpp
road_d = cv2.distanceTransform((~road).astype(np.uint8), cv2.DIST_L2, 5) * mpp
C = [np.array(c, float) for c in G['centres']]
tri_c = np.mean(C, 0)
yy, xx = np.mgrid[0:H, 0:W]
dc = np.stack([np.hypot(xx - c[0], yy - c[1]) for c in C], 0)
nearest = dc.argmin(0); dnear = dc.min(0)
discs = [(label == 0) & near & land & ~road & (nearest == k) for k in range(3)]
mid_col = (label == 1) & near & land & ~road
n_, lab_, st_, _ = cv2.connectedComponentsWithStats(mid_col.astype(np.uint8), 8)
tri_comp = lab_ == lab_[int(tri_c[1]), int(tri_c[0])]
rim = ((label == 2) & near & land & ~road) | (mid_col & ~tri_comp)
LAND_R = G['land_r']
rim_round = [rim & (nearest == k) & (dnear <= LAND_R) for k in range(3)]
rim_neck = rim & (dnear > LAND_R)
inner = discs + [tri_comp]                                 # where the town goes
rims = rim_round + [rim_neck]                              # where the pine trees go
zone_m = [inner[k] | rims[k] for k in range(4)]
print('zones m2 (inner + rim)', [(round(inner[k].sum() * mpp * mpp), round(rims[k].sum() * mpp * mpp)) for k in range(4)],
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

# Every count split over the 4 zones, what does not divide to the middle (zone 3).
def per_zone(n): b = n // 4; return [b, b, b, n - 3 * b]
PER = {k: per_zone(COUNT[k]) for k in ITEMS}
OFF_ROAD = 1.2                                             # keep this clear of the road's edge
usable_in = [inner[k] & (road_d >= OFF_ROAD) & (inside >= 2.5) for k in range(4)]
usable_rim = [rims[k] & (road_d >= .8) & (inside >= 1.8) for k in range(4)]   # the fence's inner face is 0.3 m in
usable = [usable_in[k] | usable_rim[k] for k in range(4)]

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
            if fits(qx, qy, key, yaw, area, .5): put(qx, qy, key, yaw, role, zone=zk)
            else: ok = False; break
        if ok: return True
        taken = keep; del placed[n0:]
    return False

# 1) The pine trees round the rim: one line along the middle of the rim, the big ones spaced among the small ones.
def rim_line(zk):
    """The middle of zone zk's rim (half way between road and shore), in order round it: one point per 0.5 m of
    angle round the zone's anchor (the round's middle; the triangle's middle for the necks), runs apart where there
    is no rim."""
    band = usable_rim[zk] & (np.abs(road_d - inside) < 1.0)
    ys_, xs_ = np.nonzero(band)
    anchor = C[zk] if zk < 3 else tri_c
    t = np.arctan2(ys_ - anchor[1], xs_ - anchor[0]); r = np.hypot(xs_ - anchor[0], ys_ - anchor[1])
    nb = int(2 * math.pi * r.mean() * mpp / .5)
    b_ = ((t + math.pi) / (2 * math.pi) * nb).astype(int) % nb
    pts = []
    for i in range(nb):
        sel = b_ == i
        if sel.any(): pts.append((xs_[sel].mean(), ys_[sel].mean()))
    pts = np.array(pts, float)
    step = np.hypot(*np.diff(pts, axis=0).T) * mpp
    step[step > 3.0] = 0.0                                 # a jump between two runs is not ground
    return pts, np.concatenate([[0], np.cumsum(step)])
for zk in range(4):
    pts, cum = rim_line(zk)
    n1, n2 = PER['pine1'][zk], PER['pine2'][zk]
    n = n1 + n2
    big = set(int(round((i + .5) * n / n2)) for i in range(n2))
    got = Counter()
    for s in range(n):
        key = 'pine2' if s in big else 'pine1'
        want = cum[-1] * (s + .5) / n
        i0 = int(np.searchsorted(cum, want))
        for off in sorted(range(-len(pts) // 2, len(pts) // 2), key=abs):
            i = (i0 + off) % len(pts)
            # square to the rim (a big tree's corner would reach the road or the shore turned 45 degrees)
            p0, p1 = pts[max(0, i - 2)], pts[min(len(pts) - 1, i + 2)]
            yaw = along(math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0])))
            if fits(pts[i][0], pts[i][1], key, yaw, usable_rim[zk], .15):
                put(pts[i][0], pts[i][1], key, yaw, 'rim', zone=zk); got[key] += 1; break
    print(f'zone {zk}: rim {cum[-1]:.0f} m, pines {dict(got)}')

# 2) The town: each zone's big things (town halls, 5-floor cabins, market stalls in groups, fountains) tried 30
# times, biggest first, each on the widest free ground left; the try that places them all and leaves the most open
# ground for the piles and the small things is kept.
def stalls(n):
    """Market stalls side by side, facing the same way (groups of 3; what is left a group of 2)."""
    def members(px, py):
        f = facing(); t = math.radians(-f); ux, uy = math.cos(t), math.sin(t)
        L_ = FOOT['stall'][0] + 1.0
        return [('stall', px + (i - (n - 1) / 2) * L_ * ux / mpp, py + (i - (n - 1) / 2) * L_ * uy / mpp, f, f'group of {n}') for i in range(n)]
    return members
def town(zk):
    got = 0
    keys = ['hall2'] * PER['hall2'][zk] + ['cabin2'] * PER['cabin2'][zk]; rng.shuffle(keys)     # the two level 13 kinds mixed
    for key in keys:
        f = facing(); got += single(zk, key, [f, f + 90, f + 180, f + 270], usable_in[zk], gap=rng.choice((.6, 1.0)))
    left = PER['stall'][zk]
    while left > 0:
        g = 3 if left >= 3 else left
        got += g * cluster(zk, (FOOT['stall'][0] * g / 2) * .8, stalls(g), usable_in[zk], tries=600)
        left -= g
    for key in ('hall1', 'fountain2'):
        for _ in range(PER[key][zk]):
            f = facing()
            got += single(zk, key, [f, f + 90, f + 180, f + 270], usable_in[zk], gap=.8) or                 single(zk, key, [f, f + 90, f + 180, f + 270], usable_in[zk], pack=True, gap=.5)
    return got
for zk in range(4):
    best = None
    for trial in range(60 if zk == 3 else 30):       # the middle holds what does not divide: more tries
        keep, n0 = taken.copy(), len(placed)
        got = town(zk)
        room = int((free_dt(usable_in[zk]) > 3.2).sum())       # where a gift pyramid still fits
        if best is None or (got, room) > best[0]: best = ((got, room), taken.copy(), placed[n0:])
        taken = keep; del placed[n0:]
        if got == sum(PER[k][zk] for k in ('hall2', 'cabin2', 'stall', 'hall1', 'fountain2')) and trial >= 9: break
    taken = best[1]; placed.extend(best[2])
# 3) Piles: snowballs only (7 touching, 3 on top; smaller ones for what is left), gift boxes only (3x3, 2x2, 1).
pile_no = 0
def snow_pile(px, py, zk, ring_n, top_n):
    global pile_no
    pile_no += 1
    pitch = 1.42 / mpp; turn = rng.uniform(0, 60)
    bottom = [(px, py)] + [(px + math.cos(math.radians(turn + 360 / ring_n * k)) * pitch, py + math.sin(math.radians(turn + 360 / ring_n * k)) * pitch) for k in range(ring_n)]
    for qx, qy in bottom:
        put(qx, qy, 'snowball', rng.uniform(0, 360), 'pile', 0.0, pile_no, False, zk)
    for k in rng.sample(range(ring_n), top_n):
        a_, b_ = bottom[1 + k], bottom[1 + (k + 1) % ring_n]
        put((px + a_[0] + b_[0]) / 3, (py + a_[1] + b_[1]) / 3, 'snowball', rng.uniform(0, 360), 'pile', HEIGHT['snowball'] * .8, pile_no, False, zk)
    cv2.circle(taken, (int(px), int(py)), int(2.4 / mpp), 1, -1)
def gift_pyramid(px, py, zk, tiers):
    global pile_no
    pile_no += 1
    pitch = 1.42 / mpp; t = rng.uniform(0, 90); ux, uy = math.cos(math.radians(t)), math.sin(math.radians(t)); vx, vy = -uy, ux
    for tier, n in enumerate(tiers):
        for i in range(n):
            for j in range(n):
                a_, b_ = (i - (n - 1) / 2) * pitch, (j - (n - 1) / 2) * pitch
                put(px + a_ * ux + b_ * vx, py + a_ * uy + b_ * vy, 'gift', along(t) + rng.uniform(-6, 6), 'pyramid', tier * HEIGHT['gift'], pile_no, False, zk)
    cv2.circle(taken, (int(px), int(py)), int(3.0 / mpp), 1, -1)
def snow_shapes(n):
    """Snowball piles adding up to n: 10s (1 + 6 + 3), the rest in piles of 6..9 (1 + 6 or 1 + 4 + top)."""
    sizes = {10: (6, 3), 9: (6, 2), 8: (6, 1), 7: (6, 0), 6: (4, 1)}
    out = []
    while n > 0:
        if n >= 16 or n == 10: s = 10
        elif n > 10: s = n - 6 if n - 6 <= 10 and n - 6 >= 6 else 10
        else: s = n
        if s < 6: s = n                                  # never happens with these counts
        out.append(sizes.get(s, (max(1, s - 1), 0))); n -= s
    return out
def gift_shapes(n):
    """Gift pyramids adding up to n with as few as can be: 14 (3,2,1), 13 (3,2), 9 (3), 5 (2,1), 4 (2), 1 (1)."""
    opts = {14: (3, 2, 1), 13: (3, 2), 9: (3,), 5: (2, 1), 4: (2,), 1: (1,)}
    best = {0: []}
    for v in range(1, n + 1):
        cands = [best[v - s] + [s] for s in opts if s <= v and v - s in best]
        if cands: best[v] = min(cands, key=len)
    return [opts[s] for s in best[n]]
def group_spot(area, radius):
    dt = free_dt(area)
    ys_, xs_ = np.nonzero(dt > radius + .7)
    if not len(xs_): return None
    j = int(np.argmax(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))))
    return xs_[j], ys_[j]
for zk in range(4):
    jobs = [('snow', s) for s in snow_shapes(PER['snowball'][zk])] + [('gift', s) for s in gift_shapes(PER['gift'][zk])]
    rng.shuffle(jobs)
    for kind, shape in jobs:
        s = group_spot(usable_in[zk], 2.4 if kind == 'gift' else 2.0) or group_spot(usable[zk], 2.4 if kind == 'gift' else 2.0)
        if not s: continue
        if kind == 'gift': gift_pyramid(*s, zk, shape)
        else: snow_pile(*s, zk, *shape)

# The cabins, small fountains and snowmen fill the gaps left (after the piles, which need round open spots).
for key in ('cabin1', 'fountain1', 'snowman'):
    for zk in range(4):
        for _ in range(PER[key][zk]):
            f = facing()
            if not single(zk, key, [f, f + 90, f + 180, f + 270], usable_in[zk], pack=key != 'snowman', gap=.7):
                single(zk, key, [f, f + 90, f + 180, f + 270], usable[zk], pack=True, gap=.5)

# 4) Santas and coins, one here one there.
def spread_one(key, zk, gap):
    for area in (usable_in[zk], usable[zk]):
        dt = free_dt(area)
        ys_, xs_ = np.nonzero(dt > max(FOOT[key]) / 2 + gap)
        for j in np.argsort(-(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))))[:300]:
            y0 = rng.uniform(0, 360)
            for yaw in (y0, y0 + 90):
                if fits(xs_[j], ys_[j], key, yaw, area, gap): put(xs_[j], ys_[j], key, yaw, 'single', zone=zk); return True
    return False
for zk in range(4):
    for _ in range(PER['santa'][zk]): spread_one('santa', zk, .8)
    for _ in range(PER['coin'][zk]): spread_one('coin', zk, .8)

# 5) Sleds on the roads: a loop round each ring road, and one round the triangle over the joining roads.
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
RR = G['ring_r']
def ring_pts(k, t0, t1, n=None):
    """The ring road's middle line of round k from angle t0 to t1 (increasing)."""
    n = n or max(8, int(abs(t1 - t0) * RR / (.5 / mpp)))
    t = np.linspace(t0, t1, n)
    return np.c_[C[k][0] + np.cos(t) * RR, C[k][1] + np.sin(t) * RR]
routes = []
def add_route(loop, n_cars, zk):
    loop, L = resample(loop, 1.0 / mpp, True)
    loop = lane(smooth(loop, 3))
    on_road = np.mean([road[int(y), int(x)] for x, y in loop])
    routes.append(dict(px=loop, zone=zk, len_m=L * mpp, on_road=on_road))
    for s in range(n_cars):
        i = int((s + .5) * len(loop) / n_cars)
        p0, p1 = loop[i], loop[(i + 1) % len(loop)]
        put(loop[i][0], loop[i][1], 'sled', along(math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0]))), 'driving', mark=False, zone=zk)
        placed[-1].update(route=len(routes), routeStart=i)
for k in range(3):                                         # round each ring, angle increasing
    add_route(ring_pts(k, 0, 2 * math.pi, 900)[:-1], PER['sled'][k], k)
# The triangle: ring A's join to B, along B's inner arc to its join to C, ... The rings' inner arcs are run the other
# way round from the ring loops, so the two lanes are used.
def ang(k, p): return math.atan2(p[1] - C[k][1], p[0] - C[k][0])
def inner_arc(k, t_in, t_out, increasing):
    d = (t_out - t_in) % (2 * math.pi) if increasing else -((t_in - t_out) % (2 * math.pi))
    return ring_pts(k, t_in, t_in + d)
def tri_loop(order):
    pts = []
    for i in range(3):
        a_, b_, c_ = order[i], order[(i + 1) % 3], order[(i + 2) % 3]
        t_in, t_out = ang(b_, C[a_]), ang(b_, C[c_])
        pts.append(np.array([C[a_] + (C[b_] - C[a_]) / np.linalg.norm(C[b_] - C[a_]) * RR, C[b_] + (C[a_] - C[b_]) / np.linalg.norm(C[a_] - C[b_]) * RR]))
        # the short arc between the two joins (the one facing the middle)
        short_inc = (t_out - t_in) % (2 * math.pi) < math.pi
        pts.append(inner_arc(b_, t_in, t_out, short_inc))
    return np.vstack(pts), short_inc
loop, inc = tri_loop([0, 1, 2])
if inc: loop, inc = tri_loop([0, 2, 1])                    # the ring loops run angle increasing: this one the other way
add_route(loop, PER['sled'][3], 3)
print('sled loops', [(r['zone'], round(r['len_m']), f"{r['on_road']:.0%} on the road") for r in routes])

got = Counter(p['key'] for p in placed)
print(a.map, 'placed', {k: f'{got[k]}/{COUNT[k]}' for k in COUNT})
short = {k: COUNT[k] - got[k] for k in COUNT if got[k] < COUNT[k]}
if short: print('SHORT', short)
print('per zone', {zk: sum(1 for p in placed if p['zone'] == zk) for zk in range(4)})
for zk in range(4):
    gz = Counter(p['key'] for p in placed if p['zone'] == zk)
    miss = {k: PER[k][zk] - gz[k] for k in ITEMS if gz[k] < PER[k][zk]}
    if miss: print(f'zone {zk} short', miss)

# ------------------------------------------------------------------ start (the middle) and bots (on the rings)
spawn = world(*tri_c)
bots = []
for k in range(7):                                         # 6 bots and one spare spot, as Map 10
    c = C[k % 3]; t = math.radians(90 + 120 * k + 40 * (k // 3))
    bots.append(world(c[0] + math.cos(t) * RR, c[1] + math.sin(t) * RR))

# ------------------------------------------------------------------ picture and file
COL = {'snowball': (255, 255, 255), 'santa': (0, 0, 220), 'gift': (230, 80, 230), 'coin': (0, 215, 255), 'pine1': (40, 140, 40),
       'snowman': (240, 240, 200), 'sled': (0, 0, 0), 'cabin1': (40, 90, 150), 'pine2': (20, 90, 20), 'fountain1': (200, 200, 120),
       'stall': (0, 80, 255), 'fountain2': (170, 170, 90), 'hall1': (160, 160, 255), 'hall2': (90, 90, 230), 'cabin2': (20, 50, 110)}
img = im.copy()
for r in routes: cv2.polylines(img, [np.round(r['px']).astype(np.int32)], True, (0, 0, 255), 2)
for p in sorted(placed, key=lambda p: (-LEVEL[p['key']], p['y'])):
    poly = footprint(p['px'], p['py'], p['key'], p['pyaw'])
    cv2.fillPoly(img, [poly], COL[p['key']]); cv2.polylines(img, [poly], True, (20, 20, 20), 1)
cv2.imwrite(os.path.join(OUT, 'layout_winter3.png'), cv2.resize(img, (1400, 1400), interpolation=cv2.INTER_AREA))
items = []
for n_, p in enumerate(sorted(placed, key=lambda p: (LEVEL[p['key']], p['pile'], p['x'], p['z'])), 1):
    items.append(dict(id=f'item_{n_:05d}', prefabId=PREFAB[p['key']], type=TYPE[p['key']], level=LEVEL[p['key']], x=p['x'], z=p['z'],
                      yaw=p['yaw'], kind='rect', radius=0.0, length=SIZE[p['key']], width=SIZE[p['key']], route=p.get('route', 0),
                      routeStart=p.get('routeStart', 0), routeYaw=DRIVE_YAW if p.get('route') else 0.0, y=p['y'], pile=p['pile'],
                      points=POINTS.get(p['key'], 0)))
# The fence on the shore (its middle 1.6 m out over the sea, as Map 10), the ground strips and the boundary.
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
print(f'fence {FENCES} pieces of {cum[-1] / FENCES:.2f} m, {len(strips["z"])} ground strips')
for k, f in enumerate(fences, len(items) + 1): items.append(dict(f, id=f'item_{k:05d}'))
# The new ground is a 1 m slab on the 299.3 m picture square (make_ground_glb.py), as Map 10's.
base.update(items=items, time=240.0, bots=6, groundSize=round(map_w, 2), groundSurface=round(1.0 / map_w, 5),
            spawnX=spawn[0], spawnZ=spawn[1], botX=[float(b[0]) for b in bots], botZ=[float(b[1]) for b in bots],
            routes=[dict(x=[round(world(*q)[0], 2) for q in r['px']], z=[round(world(*q)[1], 2) for q in r['px']], speed=CAR_SPEED, loop=True) for r in routes])
base.pop('finaleTrain', None)
json.dump(base, open(F, 'w', encoding='utf-8'), ensure_ascii=False)
print('written', F, len(items), 'items')
