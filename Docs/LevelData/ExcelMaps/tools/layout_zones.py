# -*- coding: utf-8 -*-
"""Layout of a map built from models, for maps whose ground is drawn as zones (lots, pads, walkways, sand) rather
than roads: reads Temp/ground_top.png / .json and Temp/ground_land.png (make_ground_top.py, detect_ground.py),
splits the ground into its zones by colour, places every Excel item by the map's rules (MAPS below) and writes
LayoutDemo/<map>/A_Natural/unity_level.json + layout_on_ground.png. Same file format and wall rules as
layout_from_ground.py (Map 1).

  python layout_zones.py map02_beach_resort
"""
import json, math, os, random, struct, sys
from collections import Counter
import cv2, numpy as np

MAP = sys.argv[1]
OUT = f'Docs/LevelData/LayoutDemo/{MAP}/A_Natural'

# ------------------------------------------------------------------ map rules
# size: metres shown (largest side of the footprint); Excel's size where it is playable, small things larger
# (a 0.3 m shell would make the size-1 hole too small to see). ratio: short side / long side of the model.
MAPS = {
    'map02_beach_resort': dict(
        mapId='Map 2', theme='Bãi biển nghỉ dưỡng', scene='L_Map2', time=120.0, bots=2, skill=.2, coins=45,
        wall='wall_straight_02', ground='background_no_wall_02', wall_height=5.0,
        colours=dict(pink=((0, 14), (70, 255)), pad=((17, 30), (135, 255)), sand=((17, 32), (95, 135))),
        items=dict(  # name: (count, level, size m, ratio, type)
            seashell_02=(243, 1, 1.4, .73, 'Đồ vật'), beach_ball_02=(203, 2, 1.8, 1.0, 'Đồ vật'),
            beach_chair_02=(142, 3, 2.6, .83, 'Đồ vật'), banana_boat_02=(101, 4, 3.6, .43, 'Đồ vật'),
            speedboat_02=(61, 5, 5.0, .72, 'Xe'), lifeguard_tower_02=(32, 6, 7.0, .80, 'Nhà'),
            beach_cafe_02=(16, 7, 12.0, 1.0, 'Nhà'), resort_hotel_02=(2, 8, 14.0, .76, 'Nhà')),
    ),
}
cfg = MAPS[MAP]
ITEMS = cfg['items']
rng = random.Random(20261110)

# ------------------------------------------------------------------ ground
im = cv2.imread('Temp/ground_top.png'); H, W = im.shape[:2]
shot = json.load(open('Temp/ground_top.json'))
map_w, map_d = shot['metresX'], shot['metresZ']
mpp = map_w / W
land = cv2.imread('Temp/ground_land.png', 0) > 0
hsv = cv2.cvtColor(im, cv2.COLOR_BGR2HSV).astype(int)
Hh, Ss = hsv[..., 0], hsv[..., 1]
def colour(name):
    (h0, h1), (s0, s1) = cfg['colours'][name]
    return land & (Hh >= h0) & (Hh <= h1) & (Ss >= s0) & (Ss <= s1)
def opened(m, k): return cv2.morphologyEx(m.astype(np.uint8), cv2.MORPH_OPEN, np.ones((k, k), np.uint8))
edge_far = cv2.distanceTransform(land.astype(np.uint8), cv2.DIST_L2, 5)

def world(px, py):
    x = (px / W - .5) * map_w; z = (.5 - py / H) * map_d
    return -x, -z

# Zones: pink paving split by its light border lines into lots; the largest piece is the walkway joining them.
pink = opened(colour('pink'), 9)
n, lab, st, cen = cv2.connectedComponentsWithStats(pink)
parts = sorted(range(1, n), key=lambda i: -st[i][4])
walk_id = parts[0]
walk = lab == walk_id
lots = []
for i in parts[1:]:
    if st[i][4] * mpp * mpp < 150: continue
    ys, xs = np.nonzero(lab == i)
    (cx, cy), (w, h), ang = cv2.minAreaRect(np.stack([xs, ys], 1).astype(np.float32))
    if w < h: w, h, ang = h, w, ang + 90
    # The paving's pattern leaves specks out of the colour mask: a lot is everything inside its outline.
    cs_, _ = cv2.findContours((lab == i).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    full = np.zeros((H, W), np.uint8); cv2.drawContours(full, [max(cs_, key=cv2.contourArea)], -1, 1, -1)
    lots.append(dict(id=i, cx=cx, cy=cy, w=w, h=h, ang=ang, area=full.sum() * mpp * mpp, mask=full > 0))
pad = opened(colour('pad'), 9)
n, plab, pst, pcen = cv2.connectedComponentsWithStats(pad)
pads = []
for i in range(1, n):
    if pst[i][4] * mpp * mpp < 20: continue
    ys, xs = np.nonzero(plab == i)
    (cx, cy), (w, h), ang = cv2.minAreaRect(np.stack([xs, ys], 1).astype(np.float32))
    if w < h: w, h, ang = h, w, ang + 90
    cs_, _ = cv2.findContours((plab == i).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    full = np.zeros((H, W), np.uint8); cv2.drawContours(full, [max(cs_, key=cv2.contourArea)], -1, 1, -1)
    pads.append(dict(cx=cx, cy=cy, w=w, h=h, ang=ang, size=math.sqrt(pst[i][4]) * mpp, mask=full > 0))
big_pads = [p for p in pads if p['size'] > 14]; small_pads = [p for p in pads if p['size'] <= 14]
sand = opened(colour('sand'), 5) > 0
for l in lots: print('  lot', int(l['cx']), int(l['cy']), round(l['w'] * mpp, 1), 'x', round(l['h'] * mpp, 1), 'm')
print(f'{MAP}: {mpp:.3f} m/px, {len(lots)} lots, walkway {walk.sum() * mpp * mpp:.0f} m2, {len(big_pads)} big pads, {len(small_pads)} small pads, sand {sand.sum() * mpp * mpp:.0f} m2')

# ------------------------------------------------------------------ placing
placed = []
taken = np.zeros((H, W), np.uint8)
def footprint(px, py, model, yaw, grow=0.0):
    count, lvl, size, ratio, _ = ITEMS[model] if model in ITEMS else (0, 1, 1, 1, '')
    L = size / mpp + 2 * grow; Wd = size * ratio / mpp + 2 * grow
    return cv2.boxPoints(((px, py), (L, Wd), -yaw)).astype(np.int32)
def fits(px, py, model, yaw, area=None, gap=.4):
    if not (0 <= px < W and 0 <= py < H) or (area is not None and not area[int(py), int(px)]) or taken[int(py), int(px)]: return False
    poly = footprint(px, py, model, yaw, gap / mpp)
    x0, y0 = poly.min(0); x1, y1 = poly.max(0) + 1
    if x0 < 0 or y0 < 0 or x1 > W or y1 > H: return False
    m = np.zeros((y1 - y0, x1 - x0), np.uint8); cv2.fillPoly(m, [poly - (x0, y0)], 1)
    sel = m > 0
    if not sel.any() or taken[y0:y1, x0:x1][sel].any(): return False
    if not land[y0:y1, x0:x1][sel].all() or edge_far[y0:y1, x0:x1][sel].min() * mpp < 2.2: return False   # off the edge wall
    if area is not None and not area[y0:y1, x0:x1][sel].all(): return False
    return True
def put(px, py, model, yaw, **kw):
    """yaw: degrees in picture space (0 = long side along +x of the picture)."""
    cv2.fillPoly(taken, [footprint(px, py, model, yaw)], 1)
    x, z = world(px, py)
    # The picture is the ground turned 180 degrees: a picture angle a is world yaw a + 180 (as in Map 1).
    placed.append(dict(model=model, x=round(x, 2), z=round(z, 2), yaw=round((yaw + 180) % 360, 1), **kw))
def count(model): return sum(1 for p in placed if p['model'] == model)

def grid_in(region, ang, model, pitch_l, pitch_w, cx, cy, limit, area_mask):
    """Rows and columns along the region's own axes, centred on (cx, cy), nearest the centre first."""
    a = math.radians(ang); ux, uy = math.cos(a), math.sin(a); vx, vy = -uy, ux
    R = int(max(region['w'], region['h']) / min(pitch_l, pitch_w)) + 2
    def cells_for(si, sj):
        out = []
        for i in range(-R, R + 1):
            for j in range(-R, R + 1):
                a_, b_ = i + si, j + sj
                qx, qy = cx + (a_ * pitch_l) * ux + (b_ * pitch_w) * vx, cy + (a_ * pitch_l) * uy + (b_ * pitch_w) * vy
                if not (0 <= qx < W and 0 <= qy < H) or not area_mask[int(qy), int(qx)]: continue
                out.append((a_ * a_ + b_ * b_, cx + (a_ * pitch_l) * ux + (b_ * pitch_w) * vx, cy + (a_ * pitch_l) * uy + (b_ * pitch_w) * vy))
        return sorted(out)
    # The grid may sit on the centre or half a cell off it on either axis: take the one that holds the most (a lot
    # two cells wide holds 2, not 1, when the grid is off centre).
    want = min(limit, ITEMS[model][0] - count(model))
    best = max(((si, sj) for si in (0, .5) for sj in (0, .5)),
               key=lambda s: min(want, sum(1 for _, px, py in cells_for(*s) if 0 <= px < W and 0 <= py < H and fits(px, py, model, -ang, area_mask, .3))))
    got = 0
    for _, px, py in cells_for(*best):
        if got >= limit or count(model) >= ITEMS[model][0]: break
        if 0 <= px < W and 0 <= py < H and fits(px, py, model, -ang, area_mask, .3):
            put(px, py, model, -ang); got += 1
    return got

def inner(mask, metres):
    return cv2.erode(mask.astype(np.uint8), np.ones((int(2 * metres / mpp) | 1,) * 2, np.uint8)) > 0

# 1) Hotels (level 8): the two most square, roomiest lots, each in the middle of its lot.
def squareness(l): return l['area'] * min(l['w'], l['h']) / max(l['w'], l['h'])
lot_order = sorted(lots, key=lambda l: -squareness(l))
hotel_lots = []
for l in lot_order:
    if count('resort_hotel_02') >= ITEMS['resort_hotel_02'][0]: break
    if grid_in(l, l['ang'], 'resort_hotel_02', 1, 1, l['cx'], l['cy'], 1, inner(l['mask'], .8)): hotel_lots.append(l)
# 2) Cafés (level 7): blocks of 2 x 2 in the lots nearest the hotels, so each hotel stands in a dense block.
def near(l, others): return min(math.dist((l['cx'], l['cy']), (o['cx'], o['cy'])) for o in others) if others else 0
cafe_size = ITEMS['beach_cafe_02'][2] / mpp
for l in sorted(lots, key=lambda l: near(l, hotel_lots)):
    if count('beach_cafe_02') >= ITEMS['beach_cafe_02'][0]: break
    grid_in(l, l['ang'], 'beach_cafe_02', cafe_size + 1.2 / mpp, cafe_size + 1.2 / mpp, l['cx'], l['cy'], 6, inner(l['mask'], .6))
# 3) Lifeguard towers (level 6): in rows in the remaining lots, then one on each small pad by the beach.
tw = ITEMS['lifeguard_tower_02']; tl, tw_ = tw[2] / mpp, tw[2] * tw[3] / mpp
for l in sorted(lots, key=lambda l: near(l, hotel_lots)):
    if count('lifeguard_tower_02') >= tw[0] - len(small_pads): break
    grid_in(l, l['ang'], 'lifeguard_tower_02', tl + 1 / mpp, tw_ + 1 / mpp, l['cx'], l['cy'], 12, inner(l['mask'], .6))
for p in small_pads:
    if count('lifeguard_tower_02') >= tw[0]: break
    if fits(p['cx'], p['cy'], 'lifeguard_tower_02', -p['ang'], None, .2): put(p['cx'], p['cy'], 'lifeguard_tower_02', -p['ang'])
for l in lots:
    if count('lifeguard_tower_02') >= tw[0]: break
    grid_in(l, l['ang'], 'lifeguard_tower_02', tl + 1 / mpp, tw_ + 1 / mpp, l['cx'], l['cy'], 12, inner(l['mask'], .6))
# 4) Speedboats (level 5): parked in tidy rows on the big yellow pads (the boat yard), spread over every pad.
sb = ITEMS['speedboat_02']; sl, sw = sb[2] / mpp, sb[2] * sb[3] / mpp
per = sb[0] // max(1, len(big_pads)) + 1
for rnd in range(3):
    for p in big_pads:
        grid_in(p, p['ang'], 'speedboat_02', sl + .8 / mpp, sw + .8 / mpp, p['cx'], p['cy'], per if rnd == 0 else 99, inner(p['mask'], .3))
for l in lots:
    if count('speedboat_02') >= sb[0]: break
    grid_in(l, l['ang'], 'speedboat_02', sl + .8 / mpp, sw + .8 / mpp, l['cx'], l['cy'], 99, inner(l['mask'], .5))

# 5) Beach things along the sand: shore-parallel rows. The sand band's middle line, walked in order.
shore = sand & (edge_far * mpp > 3)
sk = cv2.ximgproc.thinning(shore.astype(np.uint8) * 255) > 0 if hasattr(cv2, 'ximgproc') else None
if sk is None:
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from road_graph import thin
    sk = thin(cv2.morphologyEx(shore.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8))) > 0
ys, xs = np.nonzero(sk)
spine = np.stack([xs, ys], 1).astype(float)
def along(px, py):
    near_ = spine[np.hypot(spine[:, 0] - px, spine[:, 1] - py) < 40]
    if len(near_) < 4: return 0.0
    v = np.linalg.svd(near_ - near_.mean(0))[2][0]; return math.degrees(math.atan2(v[1], v[0]))
order = list(range(len(spine))); rng.shuffle(order)
def rows_on_sand(model, group, step_m, side_m):
    """Groups of `group` items side by side across the sand band, a group every step_m along it."""
    c, lvl, size, ratio, _ = ITEMS[model]
    marks = []
    for k in order:
        if count(model) >= c: break
        px, py = spine[k]
        if any(math.dist((px, py), m) * mpp < step_m for m in marks): continue
        a = along(px, py); ar = math.radians(a)
        nx, ny = -math.sin(ar), math.cos(ar)
        got = 0
        for g in range(group):
            off = (g - (group - 1) / 2) * side_m / mpp
            qx, qy = px + nx * off * 0 + math.cos(ar) * off, py + math.sin(ar) * off
            if count(model) < c and fits(qx, qy, model, a + 90, None, .25): put(qx, qy, model, a + 90); got += 1
        if got: marks.append((px, py))
rows_on_sand('banana_boat_02', 4, 9, 1.9)
rows_on_sand('beach_chair_02', 3, 7, 2.6)
# Chairs left: around the small pads and on the walkway's edges, in pairs.
def scatter(model, area, cluster, spread_m, min_gap_m):
    c = ITEMS[model][0]
    ys, xs = np.nonzero(area); idx = list(range(len(xs))); rng.shuffle(idx); idx = idx[:20000]
    centres = []
    for k in idx:
        if count(model) >= c: break
        cx_, cy_ = xs[k], ys[k]
        if any(math.dist((cx_, cy_), m) * mpp < min_gap_m for m in centres): continue
        got = 0
        for _ in range(cluster * 4):
            if got >= cluster or count(model) >= c: break
            a = rng.uniform(0, 2 * math.pi); d = rng.uniform(.2, 1) * spread_m / mpp
            qx, qy = cx_ + math.cos(a) * d, cy_ + math.sin(a) * d
            yaw = rng.uniform(0, 360)
            if 0 <= qx < W and 0 <= qy < H and area[int(qy), int(qx)] and fits(qx, qy, model, yaw, None, .15): put(qx, qy, model, yaw); got += 1
        if got: centres.append((cx_, cy_))
walk_edge = walk & ~inner(walk, 2.5)
scatter('beach_chair_02', sand | walk_edge, 2, 2.5, 6)
scatter('banana_boat_02', sand, 3, 3, 8)
# 6) Balls and shells: small clusters, balls on the walkway and the sand, shells on the sand near the water.
scatter('beach_ball_02', walk | sand, 4, 2.5, 7)
scatter('seashell_02', sand, 5, 2.0, 5)
scatter('seashell_02', walk, 4, 2.0, 5)
scatter('beach_ball_02', land, 3, 2.5, 5)
scatter('seashell_02', land, 3, 2.0, 4)

counts = Counter(p['model'] for p in placed)
print('placed', dict(counts))
short = {m: ITEMS[m][0] - counts.get(m, 0) for m in ITEMS if counts.get(m, 0) < ITEMS[m][0]}
if short: print('SHORT', short)

# ------------------------------------------------------------------ wall (as Map 1: the model's own outline)
def mesh_outline_px():
    raw = open(f'Assets/Art/{MAP}/background/{cfg["ground"]}.glb', 'rb').read()
    n_ = struct.unpack_from('<I', raw, 12)[0]; js = json.loads(raw[20:20 + n_]); bs = 20 + n_ + 8
    def acc(i):
        a = js['accessors'][i]; v = js['bufferViews'][a['bufferView']]
        comp = {5126: '<f4', 5123: '<u2', 5125: '<u4'}[a['componentType']]; k = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}[a['type']]
        arr = np.frombuffer(raw, comp, a['count'] * k, bs + v.get('byteOffset', 0) + a.get('byteOffset', 0))
        return arr.reshape(-1, k) if k > 1 else arr
    pr = js['meshes'][0]['primitives'][0]
    P = acc(pr['attributes']['POSITION']); UV = acc(pr['attributes']['TEXCOORD_0']); I = acc(pr['indices']).reshape(-1, 3)
    top = P[:, 1].max() - .25 * np.ptp(P[:, 1])
    key = lambda i: (round(float(P[i, 0]), 4), round(float(P[i, 2]), 4))
    E = Counter()
    for t in I:
        if all(P[t, 1] > top):
            for a_, b_ in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])): E[tuple(sorted((key(a_), key(b_))))] += 1
    adj = {}
    for (a_, b_), c in E.items():
        if c == 1: adj.setdefault(a_, []).append(b_); adj.setdefault(b_, []).append(a_)
    start = next(iter(adj)); loop, prev, cur = [start], None, start
    while True:
        nxt = [q for q in adj[cur] if q != prev]; prev, cur = cur, nxt[0]
        if cur == start: break
        loop.append(cur)
    uvof = {}
    for i in range(len(P)): uvof.setdefault(key(i), UV[i])
    uv = np.array([uvof[q] for q in loop])
    return np.c_[W * (1 - uv[:, 0]), H * (1 - uv[:, 1])]
out_ = mesh_outline_px()
simple = cv2.approxPolyDP(out_.astype(np.float32).reshape(-1, 1, 2), 4, True)[:, 0, :]
idx_ = [int(np.argmin(np.hypot(*(out_ - q).T))) for q in simple]
line = []
for k in range(len(idx_)):
    i0, i1 = idx_[k], idx_[(k + 1) % len(idx_)]
    if math.dist(out_[i0], out_[i1]) * mpp > 15: line.append((out_[i0], out_[i1]))
    else:
        seq = [out_[(i0 + m) % len(out_)] for m in range(((i1 - i0) % len(out_)) + 1)]
        line += list(zip(seq[:-1], seq[1:]))
pts = []
for a_, b_ in line:
    t_ = b_ - a_; L_ = np.linalg.norm(t_)
    if L_ < 1e-6: continue
    t_ = t_ / L_; n_ = np.array([-t_[1], t_[0]])
    pr_ = ((a_ + b_) / 2 + n_ * 6).astype(int)
    if not (0 <= pr_[0] < W and 0 <= pr_[1] < H and land[pr_[1], pr_[0]]): n_ = -n_
    for f in np.arange(0, L_, .5): pts.append(a_ + t_ * f + n_ * (.6 / mpp))
ring = np.array(pts)
# Piece length: fits the size-1 hole (largest level-1 item x 1.15 across), a little under.
level1 = max(v[2] for v in ITEMS.values() if v[1] == 1)
BRICK = level1 * 1.15 * .9 / 1.04
def walk_cut(T):
    cuts, last = [ring[0]], ring[0]
    for q in ring[1:]:
        if math.dist(q, last) * mpp >= T: cuts.append(q); last = q
    return cuts, math.dist(cuts[-1], cuts[0]) * mpp
best = min((abs(walk_cut(T)[1] - T), T) for T in np.arange(BRICK * .93, BRICK * 1.07, .01))[1]
cuts, _ = walk_cut(best)
walls = []
for i in range(len(cuts)):
    a_, b_ = cuts[i], cuts[(i + 1) % len(cuts)]; t_ = b_ - a_; m_ = (a_ + b_) / 2
    x, z = world(*m_)
    walls.append(dict(model=cfg['wall'], x=round(x, 2), z=round(z, 2), yaw=round((-math.degrees(math.atan2(t_[1], t_[0])) + 180) % 360, 1),
                      length=round(math.hypot(*t_) * mpp * 1.04, 2)))
print('wall pieces', len(walls), 'length', round(best * 1.04, 2), 'm')

# ------------------------------------------------------------------ level file
cell = 2.5; strips = dict(z=[], x0=[], x1=[]); step = cell / mpp
for row in np.arange(0, H, step):
    ln = land[int(min(H - 1, row + step / 2))]; run = None
    for col in np.arange(0, W + step, step):
        on = col < W and ln[int(min(W - 1, col + step / 2))]
        if on and run is None: run = col
        if not on and run is not None:
            x0, z0 = world(run, row + step / 2); x1, _ = world(col, row + step / 2)
            lo, hi = min(x0, x1), max(x0, x1); pieces = max(1, math.ceil((hi - lo) / 60.0))
            for k in range(pieces):
                strips['z'].append(round(z0, 2)); strips['x0'].append(round(lo + (hi - lo) * k / pieces, 2)); strips['x1'].append(round(lo + (hi - lo) * (k + 1) / pieces, 2))
            run = None
contours, _ = cv2.findContours(land.astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
outline = max(contours, key=len)[:, 0, :].astype(float)
# Start on open walkway, away from everything: the free walkway point farthest from what is placed.
free = (walk & (taken == 0)).astype(np.uint8)
fd = cv2.distanceTransform(free, cv2.DIST_L2, 5)
sy, sx = np.unravel_index(int(fd.argmax()), fd.shape)
spawn = world(sx, sy)
fd2 = fd.copy(); bots = []
for _ in range(cfg['bots'] + 1):
    yy, xx = np.nonzero(fd2 > 8)
    if not len(xx): break
    far = np.full(len(xx), 1e9)
    for q in [(sx, sy)] + [b[2] for b in bots]: far = np.minimum(far, np.hypot(xx - q[0], yy - q[1]))
    k = int(far.argmax()); bots.append((*world(xx[k], yy[k]), (xx[k], yy[k])))
items = []
for n_, p in enumerate(sorted(placed, key=lambda p: (ITEMS[p['model']][1], p['x'], p['z'])), 1):
    c, lvl, size, ratio, typ = ITEMS[p['model']]
    items.append(dict(id=f'item_{n_:05d}', prefabId=p['model'], type=typ, level=lvl, x=p['x'], z=p['z'], yaw=p['yaw'], kind='rect', radius=0.0,
                      length=size, width=size, route=0, routeStart=0, routeYaw=0.0))
for k, w in enumerate(walls, len(items) + 1):
    items.append(dict(id=f'item_{k:05d}', prefabId=w['model'], type='Đồ vật', level=1, x=w['x'], z=w['z'], yaw=w['yaw'], kind='rect', radius=0.0,
                      length=w['length'], width=cfg['wall_height'], route=0, routeStart=0, routeYaw=0.0))
os.makedirs(OUT, exist_ok=True)
level = dict(mapId=cfg['mapId'], theme=cfg['theme'], scene=cfg['scene'], variant='A', time=cfg['time'], bots=cfg['bots'], skill=cfg['skill'], coins=cfg['coins'],
             groundColor=[.6, .6, .6], boundaryX=[world(*p)[0] for p in outline[::8]], boundaryZ=[world(*p)[1] for p in outline[::8]],
             spawnX=spawn[0], spawnZ=spawn[1], botX=[b[0] for b in bots[:cfg['bots'] + 1]], botZ=[b[1] for b in bots[:cfg['bots'] + 1]],
             tileZ=strips['z'], tileX0=strips['x0'], tileX1=strips['x1'], tileKind=[0] * len(strips['z']), palette=[.6, .6, .6],
             groundModel=cfg['ground'], groundSize=round(map_w, 2), groundYaw=180.0, wallModel='', seaMaterial='Assets/Material/Water_CityRevised.mat',
             groundSurface=round(1.0 / map_w, 5), seaY=-0.3, wallX=[], wallZ=[], wallYaw=[], wallLength=[], routes=[], items=items)
json.dump(level, open(os.path.join(OUT, 'unity_level.json'), 'w', encoding='utf-8'), ensure_ascii=False)

# ------------------------------------------------------------------ check picture
pal = [(255, 255, 255), (0, 255, 255), (0, 200, 0), (255, 160, 0), (255, 0, 255), (0, 120, 255), (0, 0, 255), (120, 0, 120)]
chk = (im * .55).astype(np.uint8)
for p in placed:
    c, lvl, size, ratio, _ = ITEMS[p['model']]
    x, z = -p['x'], -p['z']; px, py = (x / map_w + .5) * W, (.5 - z / map_d) * H
    box = cv2.boxPoints(((px, py), (size / mpp, size * ratio / mpp), -(p['yaw'] - 180))).astype(np.int32)
    (cv2.polylines(chk, [box], True, pal[lvl - 1], 3) if lvl >= 6 else cv2.fillPoly(chk, [box], pal[lvl - 1]))
for w in walls:
    x, z = -w['x'], -w['z']; px, py = (x / map_w + .5) * W, (.5 - z / map_d) * H
    cv2.circle(chk, (int(px), int(py)), 2, (200, 200, 200), -1)
cv2.circle(chk, (int(sx), int(sy)), 18, (0, 0, 255), 4)
cv2.imwrite(os.path.join(OUT, 'layout_on_ground.png'), chk)
print('written', OUT)
