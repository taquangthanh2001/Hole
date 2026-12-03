# -*- coding: utf-8 -*-
"""Map 10 laid out in the five zones of its new ground (make_ground_zones5.py), asked 2026-12-02:

  - the island is cut into 5 wedge zones by roads (a ring road round the edge, five roads from the middle to the tips),
    the white dashed lines are the middle of the roads;
  - everything stands inside the 5 zones, shared out by their area;
  - each item's count split evenly over the zones (2026-12-03); in each zone from the road inwards a ring of plant
    pots, a ring of small food carts, a ring of game booths; in the middle 2 giant ferris wheels and 2 big castles;
    small ferris wheels in clusters of 3; rocking horses round the big carousels;
  - popcorn in piles of popcorn only (7 touching, 3 lying on top), gift boxes in pyramids of gift boxes only
    (3x3, 2x2 and 1 on top);
  - every other item stands on its own, one here one there, spread evenly (no rows, groups or queues);
  - the 50 bumper cars drive the roads, on the right of the dashed line: each zone has its loop (out along one road,
    round the ring, back along the next), 10 cars on each;
  - the fence (200 long pieces, level 3) stays along the shore as it was.

Counts and levels: page 5 of the RC85 sheet with the user's data of 2026-12-03: level 1 = 1200 (pots 270, children 270,
popcorn 330, gift boxes 330), level 3 = 250 (bumper cars 50, fence 200). 330 gift boxes = 20 pyramids of 14 and
10 small ones of 5 (2x2 + 1). Reads Temp/ground_top.png (+ .json) from make_ground_top.py and the fence and settings from the
level's unity_level.json (or --base).

  python layout_park_zones5.py map10_cong_vien_giai_tri [--base file.json]
"""
import argparse, json, math, os, random, sys
from collections import Counter
import cv2, numpy as np

ap = argparse.ArgumentParser()
ap.add_argument('map')
ap.add_argument('--base', default='')
ap.add_argument('--seed', type=int, default=2)   # 2026-12-03: the first seed where every item fits the ring layout
a = ap.parse_args()
OUT = f'Docs/LevelData/LayoutDemo/{a.map}/A_Natural'
F = os.path.join(OUT, 'unity_level.json')
base = json.load(open(a.base or F, encoding='utf-8'))
Z5 = json.load(open(f'Docs/LevelData/LayoutDemo/{a.map}/zones5.json', encoding='utf-8'))
rng = random.Random(a.seed)
nrng = np.random.default_rng(a.seed)

# ------------------------------------------------------------------ items
def scaled(foot_at, at_len, new_len): return (round(foot_at[0] * new_len / at_len, 2), round(foot_at[1] * new_len / at_len, 2))
# key: (prefab, item level, count, longest side m, footprint (L, W) m, type, height m). The ferris wheel's footprint
# includes its cabins (27.7 m across at 28 m; seen in play 2026-12-03, they reached into a castle). Each level's widest thing is
# narrower than every thing of a higher level (LevelGrowth caps a size under the next level's smallest thing).
ITEMS = {
    'pot':       ('ticket_10',           1, 270, 1.4,  (1.4, 1.4),                         'Đồ vật', 1.2),
    'child':     ('children_10',         1, 270, 1.4,  (1.4, 1.24),                        'người', 1.6),
    'popcorn':   ('popcorn_bucket_10',   1, 330, 1.5,  (1.5, 1.5),                         'Đồ vật', 1.92),
    'gift':      ('gift_box_08',         1, 330, 1.4,  (1.4, 1.4),                         'Đồ vật', 1.74),
    'cart1':     ('food_cart_10',        2, 80,  2.4,  (2.4, 1.52),                        'Xe', 2.0),
    'horse':     ('carousel_horse_10',   2, 80,  2.4,  scaled((4.5, 4.2), 4.5, 2.4),       'Đồ vật', 2.0),
    'bumper':    ('bumper_car_10',       3, 50,  3.2,  (3.2, 2.24),                        'Xe', 1.4),
    'ferris1':   ('ferris_wheel_10',     5, 45,  5.5,  scaled((27.7, 13.7), 28.0, 5.5),    'Nhà', 6.0),
    'cart2':     ('food_cart_10',        7, 10,  6.5,  scaled((2.4, 1.52), 2.4, 6.5),      'Xe', 5.2),
    'carousel1': ('carousel_10',         7, 10,  5.5,  (5.5, 5.5),                         'Nhà', 6.2),
    'booth':     ('game_booth_10',       9, 20,  8.0,  scaled((6.5, 3.5), 6.5, 8.0),       'Nhà', 6.2),
    'carousel2': ('carousel_whole_10',   10, 20, 10.0, (10.0, 10.0),                       'Nhà', 11.0),
    'castle1':   ('fairytale_castle_09', 12, 10, 14.0, (14.0, 11.9),                       'Nhà', 16.0),
    'ferris2':   ('ferris_wheel_10',     13, 10, 28.0, (27.7, 13.7),                       'Nhà', 28.0),
    'castle2':   ('fairytale_castle_09', 13, 10, 20.0, (20.0, 17.0),                       'Nhà', 23.0),
}
PREFAB, LEVEL, COUNT, SIZE, FOOT, TYPE, HEIGHT = ({k: v[i] for k, v in ITEMS.items()} for i in range(7))
CARS_PER_ZONE, CAR_SPEED, LANE = 10, 3.5, 2.0               # m/s, metres right of the dashed line
DRIVE_YAW = 180.0                                          # the bumper car's nose is at the far end of its long side (seen in play)

# ------------------------------------------------------------------ the ground: zones and roads by colour
im = cv2.imread('Temp/ground_top.png'); H, W = im.shape[:2]
shot = json.load(open('Temp/ground_top.json'))
map_w, map_d = shot['metresX'], shot['metresZ']; mpp = map_w / W
def world(px, py): return -(px / W - .5) * map_w, -(.5 - py / H) * map_d
def hexbgr(h): return np.array([int(h[5:7], 16), int(h[3:5], 16), int(h[1:3], 16)], float)
pal = [hexbgr(h) for h in Z5['zones']] + [hexbgr(Z5['road']), hexbgr(Z5['edge']), hexbgr(Z5['dash'])]
dist = np.stack([np.linalg.norm(im.astype(float) - c, axis=2) for c in pal], 2)
label = dist.argmin(2); near = dist.min(2) < 40
land = cv2.imread('Temp/ground_land.png', 0) > 0
zone_m = [(label == k) & near & land for k in range(5)]
road = land & near & (label >= 5)
road = cv2.morphologyEx(road.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8)) > 0
inside = cv2.distanceTransform(land.astype(np.uint8), cv2.DIST_L2, 5) * mpp
road_d = cv2.distanceTransform((~road).astype(np.uint8), cv2.DIST_L2, 5) * mpp      # metres from the road
for k in range(5):                                       # a zone = its colour, cleaned, off the road
    m = cv2.morphologyEx(zone_m[k].astype(np.uint8), cv2.MORPH_OPEN, np.ones((5, 5), np.uint8)) > 0
    n_, lab_, st_, _ = cv2.connectedComponentsWithStats(m.astype(np.uint8), 8)
    zone_m[k] = lab_ == 1 + int(np.argmax(st_[1:, cv2.CC_STAT_AREA]))
zone_area = [m.sum() * mpp * mpp for m in zone_m]
print('zones m2', [round(x) for x in zone_area], 'road m2', round(road.sum() * mpp * mpp))

# The road network, as make_ground_zones5.py drew it: middle, five spoke ends on the ring's middle line, the ring.
ys, xs = np.nonzero(land); cx, cy = xs.mean(), ys.mean()
mid_r = Z5['ring_in'] + Z5['road_w'] / 2
cnt = max(cv2.findContours(land.astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=cv2.contourArea)[:, 0, :]
rad = np.hypot(cnt[:, 0] - cx, cnt[:, 1] - cy); ang = np.degrees(np.arctan2(cnt[:, 1] - cy, cnt[:, 0] - cx))
tips = []
for i in np.argsort(-rad):
    if all(abs((ang[i] - ang[j] + 180) % 360 - 180) > 50 for j in tips): tips.append(i)
    if len(tips) == 5: break
def tip_middle(i):
    """The middle of a rounded tip: the mean direction of the outline points within 1 m of its farthest point."""
    near = (np.abs((ang - ang[i] + 180) % 360 - 180) < 25) & (rad > rad[i] - 1.0 / mpp)
    d = np.radians(ang[near]); return math.degrees(math.atan2(np.sin(d).mean(), np.cos(d).mean()))
tip_ang = sorted(math.radians(tip_middle(i)) for i in tips)
def out_to(t, depth):
    for s in np.arange(0, W, .5):
        x, y = cx + math.cos(t) * s, cy + math.sin(t) * s
        if not (0 <= x < W and 0 <= y < H) or inside[int(y), int(x)] < depth: return x, y
ends = [out_to(t, mid_r) for t in tip_ang]
ring_mid = max(cv2.findContours((land & (inside >= mid_r)).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=cv2.contourArea)[:, 0, :].astype(float)

# ------------------------------------------------------------------ placing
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
def count(key): return sum(1 for p in placed if p['key'] == key)
def share(total, weights):
    w = np.array(weights, float); raw = total * w / w.sum(); b = np.floor(raw).astype(int)
    for i in np.argsort(-(raw - b))[:total - b.sum()]: b[i] += 1
    return b.tolist()
def along(deg): return -deg
def camera_yaw(pyaw):
    return min((pyaw + 90 * q for q in range(4)), key=lambda y: abs((-(y + 180) - 220 + 180) % 360 - 180))

# ------------------------------------------------------------------ 1-2) each zone, from its edge inwards (asked 2026-12-03)
# Every item's count is split evenly over the 5 zones (all counts are multiples of 5). In each zone, from the road
# inwards: a ring of plant pots, a ring of small food carts, a ring of game booths; in the middle 2 giant ferris wheels
# (level 13) and 2 big castles; the small ferris wheels in clusters of 3; the rocking horses round the big carousels;
# the rest spread evenly over the free ground.
PER = {k: COUNT[k] // 5 for k in ITEMS}
POT_OFF, CART_OFF, BOOTH_OFF = 1.5, 3.9, 8.0               # metres from the road to the middle of each ring
usable = [m & (road_d >= POT_OFF + 1.0) for m in zone_m]

def resample(pts, step_px, closed):
    pts = np.asarray(pts, float)
    if closed: pts = np.vstack([pts, pts[:1]])
    seg = np.hypot(*np.diff(pts, axis=0).T); cum = np.concatenate([[0], np.cumsum(seg)])
    t = np.arange(0, cum[-1], step_px)
    return np.stack([np.interp(t, cum, pts[:, 0]), np.interp(t, cum, pts[:, 1])], 1), cum[-1]
def ring_line(zk, d):
    """The closed line d metres off the road all round zone zk."""
    band = (zone_m[zk] & (road_d >= d)).astype(np.uint8)      # its outline runs d metres off the road
    c = max(cv2.findContours(band, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=len)[:, 0, :].astype(float)
    return c
def ring(key, zk, d, n, gap, role, area=None):
    """n of key evenly round zone zk, d metres off the road, the long side along the road. A spot where it does not
    fit (a crossing, a corner) slides along the line to the nearest one that does."""
    line = ring_line(zk, d)
    dense, L = resample(line, 1, True)
    step = len(dense) / n; phase = rng.uniform(0, step)
    got = 0
    for s in range(n):
        i0 = int(phase + s * step)
        for off in sorted(range(-len(dense) // 2, len(dense) // 2), key=abs):   # nearest free spot on the line
            i = (i0 + off) % len(dense)
            p0, p1 = dense[i - 3], dense[(i + 3) % len(dense)]
            yaw = along(math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0])))
            if key == 'pot' or fits(dense[i][0], dense[i][1], key, yaw, area if area is not None else usable[zk], gap):
                put(dense[i][0], dense[i][1], key, yaw, role, zone=zk); got += 1; break
    return L * mpp, got

# The rest may use the ground between the rings too (beyond 11 m from the road there are only ~2500 m2 a zone).

def free_dt(zk):
    free = (usable[zk] & (taken == 0)).astype(np.uint8)
    return cv2.distanceTransform(free, cv2.DIST_L2, 5) * mpp
def cluster(zk, radius, members, near=None, tries=300, pack=False):
    """Place a group at once: members(px, py) -> [(key, px, py, yaw, role, y, pile)]. Spots where a circle of radius
    fits, nearest to `near` (picture point) first, else where the free ground is widest. All or nothing."""
    global taken
    dt = free_dt(zk)
    ys_, xs_ = np.nonzero(dt > radius)
    if not len(xs_): return False
    if near is not None: order = np.argsort(np.hypot(xs_ - near[0], ys_ - near[1]) + nrng.uniform(0, 3, len(xs_)))
    elif pack: order = np.argsort(dt[ys_, xs_] + nrng.uniform(0, 1.0, len(xs_)))
    else: order = np.argsort(-(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))))
    for j in order[:tries]:
        px, py = xs_[j], ys_[j]
        keep, n0 = taken.copy(), len(placed)
        ok = True
        for key, qx, qy, yaw, role, y, pile in members(px, py):
            if pile or fits(qx, qy, key, yaw, usable[zk], .5): put(qx, qy, key, yaw, role, y, pile, not pile, zk)
            else: ok = False; break
        if ok: return True
        taken = keep; del placed[n0:]
    return False
def facing(): return camera_yaw(rng.uniform(0, 360))
def single(zk, key, turns, near=None, pack=False, gap=.8):
    """One big thing, trying each of its turns at each spot: nearest `near` first, else (pack) the tightest spot it
    fits, else where the free ground is widest."""
    dt = free_dt(zk)
    ys_, xs_ = np.nonzero(dt > min(FOOT[key]) / 2 + gap)
    if not len(xs_): return False
    if near is not None: order = np.argsort(np.hypot(xs_ - near[0], ys_ - near[1]))
    elif pack: order = np.argsort(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_)))
    else: order = np.argsort(-(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))))
    for j in order[:4000:2]:
        for yaw in turns:
            if fits(xs_[j], ys_[j], key, yaw, usable[zk], gap): put(xs_[j], ys_[j], key, yaw, 'middle' if near is not None else 'single', zone=zk); return True
    return False

for zk in range(5):
    # The zone's middle: the point farthest from its roads.
    dt0 = cv2.distanceTransform(usable[zk].astype(np.uint8), cv2.DIST_L2, 5)
    my, mx = np.unravel_index(int(np.argmax(dt0)), dt0.shape)
    # The 4 must all fit round the middle: tries orders and middles near it, keeps the one holding all 4 that
    # leaves the most open ground for the rest.
    best = None
    for trial in range(60):
        keep, n0 = taken.copy(), len(placed)
        keys = ['ferris2', 'castle2', 'ferris2', 'castle2']; rng.shuffle(keys)
        nx, ny = mx + rng.uniform(-8, 8) / mpp * (trial > 0), my + rng.uniform(-8, 8) / mpp * (trial > 0)
        f = facing()
        got = sum(single(zk, key, [f, f + 180] if key == 'ferris2' else [f, f + 90, f + 180, f + 270], near=(nx, ny), gap=.5) for key in keys)
        room = int((free_dt(zk) > 8.5).sum())              # ground left where a carousel with its horses still fits
        if best is None or (got, room) > best[0]: best = ((got, room), taken.copy(), placed[n0:])
        taken = keep; del placed[n0:]
    taken = best[1]; placed.extend(best[2])
for zk in range(5):
    lp, gp = ring('pot', zk, POT_OFF, PER['pot'], 0, 'road edge', zone_m[zk])
    lc, gc = ring('cart1', zk, CART_OFF, PER['cart1'], .4, 'cart ring')
    print(f'zone {zk}: pots {gp} every {lp / PER["pot"]:.1f} m, carts {gc} every {lc / PER["cart1"]:.1f} m')
for zk in range(5):
    for _ in range(PER['castle1']):                        # the castles first: they need the widest gaps
        f = facing(); single(zk, 'castle1', [f, f + 90, f + 180, f + 270], pack=True, gap=.5)
    # Big carousels, each with its rocking horses round it, facing along the circle.
    nh = PER['horse'] // PER['carousel2']
    r_h = (FOOT['carousel2'][0] / 2 + .6 + FOOT['horse'][1] / 2) / mpp   # the horse's narrow side faces the carousel
    def carousel_horses(px, py):
        a0 = rng.uniform(0, 360)
        out = [('carousel2', px, py, along(a0), 'carousel', 0.0, 0)]     # its square's sides face the horses
        for h in range(nh):
            a = math.radians(a0 + 360 * h / nh)
            out.append(('horse', px + math.cos(a) * r_h, py + math.sin(a) * r_h, along(math.degrees(a) + 90), 'round carousel', 0.0, 0))
        return out
    for _ in range(PER['carousel2']):
        cluster(zk, r_h * mpp + .6, carousel_horses, tries=2500, pack=True)   # room to the horses' middles; their own fit decides
    # The other big single things after the carousels (they fit smaller gaps).
    # The booth ring after the carousels (a booth slides along its line round them; the carousels need the room).
    lb, gb = ring('booth', zk, BOOTH_OFF, PER['booth'], 1.6, 'booth ring')   # its awning reaches past the frame
    print(f'zone {zk}: booths {gb} every {lb / PER["booth"]:.1f} m')
    for key in ('carousel1', 'cart2'):
        for _ in range(PER[key]):
            f = facing(); single(zk, key, [f, f + 90, f + 180, f + 270], pack=True, gap=.5)
    # Small ferris wheels in clusters of 3 (a triangle, all facing the same way).
    def three_wheels(px, py):
        # Two side by side and one in front, all facing the same way (wheel-local metres, x along the wheel).
        f = facing(); t = math.radians(-f); ux, uy = math.cos(t), math.sin(t); vx, vy = -uy, ux
        L_, W_ = FOOT['ferris1']; dx, dy = (L_ + 1.2) / 2, (W_ + 1.2) / 2
        return [('ferris1', px + (a_ * ux + b_ * vx) / mpp, py + (a_ * uy + b_ * vy) / mpp, f, 'cluster of 3', 0.0, 0)
                for a_, b_ in ((-dx, -dy), (dx, -dy), (0.0, dy))]
    for _ in range(PER['ferris1'] // 3):
        cluster(zk, 4.5, three_wheels, tries=2500, pack=True)

# Popcorn piles (popcorn only): 7 touching, 3 lying in the hollows on top; a smaller one (5 + 1) takes what is left.
pile_no = 0
def popcorn_pile(px, py, zk, ring_n=6, top_n=3):
    global pile_no
    pile_no += 1
    pitch = 1.55 / mpp; turn = rng.uniform(0, 60)
    bottom = [(px, py)] + [(px + math.cos(math.radians(turn + 60 * k)) * pitch, py + math.sin(math.radians(turn + 60 * k)) * pitch) for k in range(ring_n)]
    for qx, qy in bottom:
        put(qx + rng.uniform(-.1, .1) / mpp, qy + rng.uniform(-.1, .1) / mpp, 'popcorn', rng.uniform(0, 360), 'pile', 0.0, pile_no, False, zk)
    pairs = [k for k in range(ring_n if ring_n == 6 else ring_n - 1)]
    for k in rng.sample(pairs, top_n):
        a_, b_ = bottom[1 + k], bottom[1 + (k + 1) % ring_n]
        put((px + a_[0] + b_[0]) / 3, (py + a_[1] + b_[1]) / 3, 'popcorn', rng.uniform(0, 360), 'pile', HEIGHT['popcorn'] - .15, pile_no, False, zk)
    cv2.circle(taken, (int(px), int(py)), int(2.6 / mpp), 1, -1)
# Gift box pyramids (gift boxes only): 3x3, 2x2 on the gaps, 1 on top, square and a little askew; small ones 2x2 + 1.
def gift_pyramid(px, py, zk, tiers=(3, 2, 1)):
    global pile_no
    pile_no += 1
    pitch = 1.42 / mpp; t = rng.uniform(0, 90); ux, uy = math.cos(math.radians(t)), math.sin(math.radians(t)); vx, vy = -uy, ux
    for tier, n in enumerate(tiers):
        for i in range(n):
            for j in range(n):
                a_, b_ = (i - (n - 1) / 2) * pitch, (j - (n - 1) / 2) * pitch
                put(px + a_ * ux + b_ * vx + rng.uniform(-.05, .05) / mpp, py + a_ * uy + b_ * vy + rng.uniform(-.05, .05) / mpp, 'gift',
                    along(t) + rng.uniform(-6, 6), 'pyramid', tier * HEIGHT['gift'], pile_no, False, zk)
    cv2.circle(taken, (int(px), int(py)), int(3.0 / mpp), 1, -1)
def group_spot(zk, radius):
    dt = free_dt(zk)
    ys_, xs_ = np.nonzero(dt > radius + .7)
    if not len(xs_): return None
    j = int(np.argmax(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))))
    return xs_[j], ys_[j]
def split(n, big, small):
    """n = a*big + b*small with as many big ones as possible (66 popcorn = 6 x 10 + 1 x 6, 66 gifts = 4 x 14 + 2 x 5)."""
    for a_ in range(n // big, -1, -1):
        if (n - a_ * big) % small == 0: return a_, (n - a_ * big) // small
    return n // big, 0
for zk in range(5):
    pb, ps = split(PER['popcorn'], 10, 6); gb_, gs = split(PER['gift'], 14, 5)
    jobs = [('gift', (3, 2, 1))] * gb_ + [('gift', (2, 1))] * gs + [('pop', (6, 3))] * pb + [('pop', (4, 1))] * ps
    rng.shuffle(jobs)
    for kind, shape in jobs:
        s = group_spot(zk, 2.4 if kind == 'gift' else 2.0)   # + .7: the pyramid's corners reach 3.0 m, the pile's 2.3 m
        if not s: continue
        if kind == 'gift': gift_pyramid(*s, zk, shape)
        else: popcorn_pile(*s, zk, *shape)

# Then the children, one here one there.
def spread_one(key, zk, gap, role):
    dt = free_dt(zk)
    ys_, xs_ = np.nonzero(dt > max(FOOT[key]) / 2 + gap)
    for j in np.argsort(-(dt[ys_, xs_] + nrng.uniform(0, 1.5, len(xs_))))[:300]:
        y0 = rng.uniform(0, 360)
        for yaw in (y0, y0 + 90):
            if fits(xs_[j], ys_[j], key, yaw, usable[zk], gap): put(xs_[j], ys_[j], key, yaw, role, zone=zk); return True
    return False
for zk in range(5):
    for _ in range(PER['child']): spread_one('child', zk, .9, 'single')

# ------------------------------------------------------------------ 3) bumper cars driving each zone's loop
def lane(pts, closed=True):
    """The line LANE metres to the right of travel (picture space)."""
    pts = np.asarray(pts, float)
    d = np.roll(pts, -1, 0) - np.roll(pts, 1, 0)
    n = np.stack([-d[:, 1], d[:, 0]], 1); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-6)
    return pts + n * (LANE / mpp)
def smooth(pts, k):
    pad = np.vstack([pts[-2 * k:], pts, pts[:2 * k]]); g = np.exp(-.5 * (np.arange(-2 * k, 2 * k + 1) / k) ** 2); g /= g.sum()
    return np.stack([np.convolve(pad[:, i], g, 'valid') for i in range(2)], 1)
def arc(p_from, p_to, a0, a1):
    """The ring's middle line from one spoke end to the next, the way that passes the zone between them (angles a0 -> a1)."""
    i0 = int(np.argmin(np.hypot(*(ring_mid - p_from).T))); i1 = int(np.argmin(np.hypot(*(ring_mid - p_to).T)))
    n = len(ring_mid)
    fwd = [ring_mid[(i0 + s) % n] for s in range((i1 - i0) % n + 1)]
    bwd = [ring_mid[(i0 - s) % n] for s in range((i0 - i1) % n + 1)]
    m = fwd[len(fwd) // 2]; t = math.atan2(m[1] - cy, m[0] - cx)
    return fwd if (t - a0) % (2 * math.pi) < (a1 - a0) % (2 * math.pi) else bwd
routes = []
HUB = 4.5 / mpp                                            # turn this far from the middle (inside the crossing)
for k in range(5):
    e0, e1 = np.array(ends[k]), np.array(ends[(k + 1) % 5])
    # Which zone lies between these two spokes: the one under the middle of the line between their ends.
    m = (e0 + e1) / 2; c = np.array([cx, cy]); probe = c + (m - c) * .5
    zk = next((z for z in range(5) if zone_m[z][int(probe[1]), int(probe[0])]), k)
    u0 = (e0 - c) / np.linalg.norm(e0 - c); u1 = (e1 - c) / np.linalg.norm(e1 - c)
    out = [c + u0 * HUB + (e0 - c - u0 * HUB) * t for t in np.linspace(0, 1, 40)]
    back = [e1 + (c + u1 * HUB - e1) * t for t in np.linspace(0, 1, 40)]
    loop = np.array(out + arc(e0, e1, tip_ang[k], tip_ang[(k + 1) % 5])[1:-1] + back)
    loop, L = resample(loop, 1.0 / mpp, True)
    loop = smooth(loop, 3)                                 # rounds the corners over a few metres only
    loop = lane(loop)
    # Travel round the zone keeping it on the right? Check: the lane must stay on the road.
    on_road = np.mean([road[int(y), int(x)] for x, y in loop])
    routes.append(dict(px=loop, zone=zk, len_m=L * mpp, on_road=on_road))
    for s in range(CARS_PER_ZONE):
        i = int((s + .5) * len(loop) / CARS_PER_ZONE)        # evenly, none in the crossing at the start
        p0, p1 = loop[i], loop[(i + 1) % len(loop)]
        put(loop[i][0], loop[i][1], 'bumper', along(math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0]))), 'driving', mark=False, zone=zk)
        placed[-1].update(route=len(routes), routeStart=i)
print('loops', [(r['zone'], round(r['len_m']), f"{r['on_road']:.0%} on the road") for r in routes])

# The finale train (2026-12-03): the whole ring road, in the lane the bumper cars do not use (the other way round).
ring_loop, _ = resample(ring_mid, 1.0 / mpp, True)
ring_loop = smooth(ring_loop, 3)
cars_px = np.vstack([r['px'] for r in routes])
def clear_of_cars(pts):
    d = np.hypot(pts[:, None, 0] - cars_px[None, ::7, 0], pts[:, None, 1] - cars_px[None, ::7, 1]).min(1)
    return float(np.median(d))
train_loop = max((lane(ring_loop), lane(ring_loop[::-1].copy())), key=clear_of_cars)
# 2026-12-03: the track moved out onto the road's outer border, next to the edge walls: its middle TRAIN_IN metres in
# from the shore (the walls reach 0.3 m in, the cars are 1.43 m half-wide at Scale 2), the same way round as before.
TRAIN_IN = 2.3
def signed_area(p): return .5 * float(np.sum(p[:, 0] * np.roll(p[:, 1], -1) - np.roll(p[:, 0], -1) * p[:, 1]))
edge_loop = max(cv2.findContours((land & (inside >= TRAIN_IN)).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=cv2.contourArea)[:, 0, :].astype(float)
edge_loop, _ = resample(edge_loop, 1.0 / mpp, True); edge_loop = smooth(edge_loop, 3)
if (signed_area(edge_loop) > 0) != (signed_area(train_loop) > 0): edge_loop = edge_loop[::-1].copy()
train_loop = edge_loop
train_on_road = np.mean([road[int(y), int(x)] for x, y in train_loop])
print(f'finale train loop {len(train_loop)} m, {train_on_road:.0%} on the road, {clear_of_cars(train_loop) * mpp:.1f} m from the car lane')

got = Counter(p['key'] for p in placed)
print(a.map, 'placed', {k: f'{got[k]}/{COUNT[k]}' for k in COUNT})
short = {k: COUNT[k] - got[k] for k in COUNT if got[k] < COUNT[k]}
if short: print('SHORT', short)
print('per zone', {zk: sum(1 for p in placed if p['zone'] == zk) for zk in range(5)})

# ------------------------------------------------------------------ 4) start (on the road near the middle) and bots
spawn = world(cx + (ends[0][0] - cx) * .25, cy + (ends[0][1] - cy) * .25)
bots = []
ys2, xs2 = np.nonzero(road & (inside > 15))
for k in range(base['bots'] + 1):
    e = ends[(k * 2) % 5]; t = .55 + .1 * (k // 5)
    bots.append(world(cx + (e[0] - cx) * t, cy + (e[1] - cy) * t))

# ------------------------------------------------------------------ picture and file
COL = {'pot': (60, 200, 60), 'child': (0, 220, 255), 'popcorn': (0, 255, 255), 'gift': (230, 80, 230), 'cart1': (0, 140, 255),
       'horse': (255, 0, 255), 'bumper': (0, 0, 0), 'ferris1': (200, 120, 200), 'cart2': (0, 90, 200), 'carousel1': (255, 160, 0),
       'booth': (0, 0, 255), 'carousel2': (255, 110, 0), 'castle1': (160, 160, 255), 'ferris2': (140, 0, 140), 'castle2': (90, 90, 230)}
img = im.copy()
for r in routes: cv2.polylines(img, [np.round(r['px']).astype(np.int32)], True, (0, 0, 255), 2)
cv2.polylines(img, [np.round(train_loop).astype(np.int32)], True, (0, 220, 255), 2)
for p in sorted(placed, key=lambda p: (-LEVEL[p['key']], p['y'])):
    poly = footprint(p['px'], p['py'], p['key'], p['pyaw'])
    cv2.fillPoly(img, [poly], COL[p['key']]); cv2.polylines(img, [poly], True, (20, 20, 20), 1)
cv2.imwrite(os.path.join(OUT, 'layout_park_zones5.png'), cv2.resize(img, (1400, 1400), interpolation=cv2.INTER_AREA))
items = []
for n_, p in enumerate(sorted(placed, key=lambda p: (LEVEL[p['key']], p['pile'], p['x'], p['z'])), 1):
    items.append(dict(id=f'item_{n_:05d}', prefabId=PREFAB[p['key']], type=TYPE[p['key']], level=LEVEL[p['key']], x=p['x'], z=p['z'],
                      yaw=p['yaw'], kind='rect', radius=0.0, length=SIZE[p['key']], width=SIZE[p['key']], route=p.get('route', 0),
                      routeStart=p.get('routeStart', 0), routeYaw=DRIVE_YAW if p.get('route') else 0.0, y=p['y'], pile=p['pile']))
# The fence and the ground grid follow this island's outline (rebuilt when the outline changes, fix_star_outline.py):
# 200 long pieces 1.8 m inside the shore (the game's 2.5 m ground grid hides a piece right on it; level 3, as the sheet), the land strips the game reads the ground from.
FENCES = 200
# 2026-12-03: the fence moved out onto the edge, as one piece set by hand in Unity: its middle 1.6 m out over the sea,
# so its inner face is on the shore. The island outline the hole keeps to (boundary below) stays the shore itself.
FENCE_OUT = 1.6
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
                       yaw=round(math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0])) % 360, 1)))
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
base.update(items=items, spawnX=spawn[0], spawnZ=spawn[1], botX=[float(b[0]) for b in bots], botZ=[float(b[1]) for b in bots],
            routes=[dict(x=[round(world(*q)[0], 2) for q in r['px']], z=[round(world(*q)[1], 2) for q in r['px']], speed=CAR_SPEED, loop=True) for r in routes],
            finaleTrain=dict(x=[round(world(*q)[0], 2) for q in train_loop[::2]], z=[round(world(*q)[1], 2) for q in train_loop[::2]], speed=4.0, loop=True))
json.dump(base, open(F, 'w', encoding='utf-8'), ensure_ascii=False)
print('fence', len(fences), 'written', F)
