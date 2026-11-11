# -*- coding: utf-8 -*-
"""Map 1 laid out on the user's ground model, as in map01_demo: every warehouse on a pad of the ground, trucks in the
striped lots, containers on the yellow grids, trees on the grass spots, forklifts and workers at the doors, speed bumps
on the road, four factories on the big pads, walls along the edge.

Input: Temp/ground_top.png + ground_top.json (Tools/Hole Game/Models/Render Map 1 Ground From Above) and
Temp/ground_slots.json (detect_ground.py). Output: Docs/LevelData/LayoutDemo/map01_khu_cong_nghiep/A_Natural/.
"""
import json, math, os, random
import cv2, numpy as np

OUT = 'Docs/LevelData/LayoutDemo/map01_khu_cong_nghiep/A_Natural'
METRES_PER_PAD = 20.0          # a typical pad (median width) is this wide in metres
WAREHOUSE_FILL = .9            # warehouse width as a share of its pad
WAREHOUSE_YAW = 90         # gable end with the roller doors towards the pad's door band (the camera side), as in the demo
COUNTS = dict(factory_worker_01=202, speed_bump_01=181, roadside_tree_01=141, forklift_01=111, shipping_container_01=81, semi_truck_01=52, factory_building_01=4)
# Smaller objects drawn 1.3 times their Excel size, as the demo draws them (display only: item levels stay the same).
SHOW = 1.3
SIZES = dict(factory_worker_01=1.7 * SHOW, speed_bump_01=2.0, roadside_tree_01=3.0, forklift_01=3.2 * SHOW, shipping_container_01=6.1 * SHOW, semi_truck_01=12.0 * SHOW, warehouse_01=18.0, factory_building_01=30.0, wall_straight=6.0)
LEVEL = dict(factory_worker_01=1, speed_bump_01=2, roadside_tree_01=3, forklift_01=4, shipping_container_01=5, semi_truck_01=6, warehouse_01=7, factory_building_01=8, wall_straight=1)
TYPE = dict(factory_worker_01='Người', speed_bump_01='Đồ vật', roadside_tree_01='Cây', forklift_01='Xe', shipping_container_01='Đồ vật', semi_truck_01='Xe', warehouse_01='Nhà', factory_building_01='Nhà', wall_straight='Đồ vật')
# Big pads without a door band that hold the factories (pixel centres in the ground render, chosen against map01_demo).
FACTORIES = [(170, 230), (800, 845), (1690, 1180), (1760, 1790)]   # the four tilted pads with diagonal marks
# Warehouse pads of the ground model (centre x, centre y, width in pixels of the top-down image): every pad with door marks.
PADS = [(370, 265, 120), (510, 265, 120), (650, 265, 120), (800, 245, 125), (945, 175, 120),
        (1430, 250, 120), (1580, 200, 120), (1715, 200, 125), (1700, 430, 130),
        (240, 600, 125), (600, 660, 130), (735, 600, 130),
        (205, 910, 140), (385, 915, 145), (555, 915, 145),
        (1145, 550, 140), (1495, 665, 130), (1890, 660, 125),
        (1135, 830, 125), (1265, 830, 125), (1395, 830, 125), (1170, 970, 125),
        (1720, 930, 130), (1615, 1020, 135),
        (1060, 1350, 135), (1530, 1410, 125), (1680, 1450, 140),
        (1185, 1545, 125), (1060, 1800, 140), (1360, 1690, 145), (1510, 1690, 145),
        (1050, 1918, 140), (1232, 1918, 140), (1415, 1918, 145), (1613, 1918, 140)]
FACTORY_CLEAR = 85             # pixels around a factory where no warehouse pad is kept

rng = random.Random(20261109)
shot = json.load(open('Temp/ground_top.json')); slots = json.load(open('Temp/ground_slots.json'))
# Truck lots (white stalls) and container yards (yellow grids) of the ground, read by hand: x, y, w, h in pixels.
LOTS = [(280, 60, 540, 90, 'vertical'), (1780, 90, 110, 420, 'horizontal'), (1840, 1050, 90, 650, 'horizontal'),
        (400, 480, 80, 290, 'horizontal'), (840, 480, 90, 280, 'horizontal'), (1060, 1460, 90, 370, 'horizontal')]
YARDS = [(70, 235, 200, 155), (40, 525, 150, 260), (320, 525, 70, 220), (820, 520, 70, 195), (1245, 470, 165, 215),
         (1750, 565, 75, 230), (1830, 805, 160, 190), (1490, 1170, 160, 120), (980, 1440, 110, 170), (1790, 1870, 170, 120)]
STALLS = [(300, 55, 540, 95, 'v'), (1415, 60, 80, 75, 'v'), (1880, 95, 90, 440, 'h'), (430, 530, 80, 265, 'h'),
          (910, 515, 75, 210, 'h'), (10, 815, 75, 145, 'h'), (1440, 1070, 110, 90, 'v'),
          (1390, 1200, 80, 170, 'h'), (1950, 1100, 80, 640, 'h'), (1135, 1615, 85, 180, 'h'),
          (50, 430, 75, 75, 'h'), (655, 810, 95, 160, 'h')]
slots['lots'] = [dict(x=x, y=y, w=w, h=h, area=w * h, stripes='horizontal' if o == 'h' else 'vertical') for x, y, w, h, o in STALLS]
slots['yards'] = [dict(x=x, y=y, w=w, h=h, area=w * h) for x, y, w, h in YARDS]
im = cv2.imread('Temp/ground_top.png'); H, W = im.shape[:2]
land = cv2.imread('Temp/ground_land.png', 0) > 0
road = cv2.imread('Temp/ground_road.png', 0) > 0
road_far = cv2.distanceTransform((~road).astype(np.uint8), cv2.DIST_L2, 5)
edge_far = cv2.distanceTransform(land.astype(np.uint8), cv2.DIST_L2, 5)

# Pads: split doubled ones, drop the ones under a factory, keep sane sizes.
pads = [dict(x=cx - w / 2, y=cy - w / 2, w=w, h=w) for cx, cy, w in PADS]
median = 130
for p in []:
    k = max(1, round(p['w'] / median)) if p['w'] > 180 else 1
    for j in range(k):
        w = p['w'] / k
        q = dict(x=p['x'] + j * w, y=p['y'], w=w, h=min(p['h'], w * 1.05))
        cx, cy = q['x'] + q['w'] / 2, q['y'] + q['h'] / 2
        if q['w'] < 60 or any(math.dist((cx, cy), f) < FACTORY_CLEAR + q['w'] / 2 for f in FACTORIES): continue
        if any(abs(cx - (o['x'] + o['w'] / 2)) < (q['w'] + o['w']) * .4 and abs(cy - (o['y'] + o['h'] / 2)) < (q['h'] + o['h']) * .4 for o in pads): continue
        pads.append(q)
# Brown dots on the ground are tree spots and must stay visible: nudge a hand-placed pad off any dot it covers
# (by the smallest move, at most 45 px; the hand centres are only roughly on the drawn pads).
_spots = []
for sx, sy in json.load(open('Temp/tree_spots.json')):
    if all((sx - ax) ** 2 + (sy - ay) ** 2 > 25 ** 2 for ax, ay in _spots): _spots.append((sx, sy))
for q in pads:
    for _ in range(4):
        half = q['w'] * WAREHOUSE_FILL / 2 + 6
        cx, cy = q['x'] + q['w'] / 2, q['y'] + q['h'] / 2
        hit = [(sx, sy) for sx, sy in _spots if abs(sx - cx) < half and abs(sy - cy) < half]
        if not hit: break
        sx, sy = hit[0]
        dx = (half - abs(sx - cx)) * (-1 if sx > cx else 1); dy = (half - abs(sy - cy)) * (-1 if sy > cy else 1)
        if abs(dx) < abs(dy): q['x'] += dx
        else: q['y'] += dy
mpp = METRES_PER_PAD / median                       # metres per pixel
map_w, map_d = W * mpp, H * mpp
# The ground texture is square but the model is not: stretch the depth to the model's own proportions.
if 'metresX' in shot: map_d = map_w * shot['metresZ'] / shot['metresX']
print(f'median pad {median:.0f} px -> {mpp:.3f} m/px, ground {map_w:.0f} x {map_d:.0f} m, {len(pads)} warehouse pads')


def world(px, py):
    """Pixel of the render to world metres, after turning the ground 180 degrees so it faces the camera as in the demo."""
    x = (px / W - .5) * map_w; z = (.5 - py / H) * map_d
    return -x, -z


placed, occ = [], []


def free(x, z, r):
    return all((x - ox) ** 2 + (z - oz) ** 2 >= (r + orr) ** 2 for ox, oz, orr in occ)


def put(model, px, py, yaw, r=None, check=True):
    x, z = world(px, py)
    r = r if r is not None else SIZES[model] * .5
    if check and not free(x, z, r): return False
    occ.append((x, z, r))
    # The ground turned 180 degrees turns every object with it.
    placed.append(dict(model=model, x=round(x, 2), z=round(z, 2), yaw=round((yaw + 180) % 360, 1)))
    return True


def ok_px(px, py, margin=6, on_road=False):
    ix, iy = int(px), int(py)
    if not (0 <= ix < W and 0 <= iy < H) or not land[iy, ix] or edge_far[iy, ix] < margin: return False
    return on_road or road_far[iy, ix] > 4


# 1) Factories, then warehouses on the pads (doors on the band side, which is the top of the pad in the render).
# Edge wall as single bricks just inside the shore: item level 1, eaten from the first size.
BRICK = 1.7                # piece length: fits in the size-1 hole (about 2 m across)
WALL_BODY = SIZES['wall_straight']   # height and thickness stay those of the 6 m piece
# The shore line is the ground model's own top outline (its UVs map straight onto this picture, turned 180 degrees).
# Sides longer than STRAIGHT_SIDE metres are laid as one exact straight line (the model's edge wobbles by up to
# ~0.6 m there); the rounded parts keep every vertex of the model. Each piece of the line is moved 0.6 m inland,
# then the line is walked and cut into equal pieces of about BRICK metres (plus 4 % so the joints close).
STRAIGHT_SIDE = 15.0
def _mesh_outline_px():
    import struct
    from collections import Counter
    raw = open('Assets/Art/map01_khu_cong_nghiep/background/background_no_wall.glb', 'rb').read()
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
_out = _mesh_outline_px()
_simple = cv2.approxPolyDP(_out.astype(np.float32).reshape(-1, 1, 2), 4, True)[:, 0, :]
_idx = [int(np.argmin(np.hypot(*(_out - q).T))) for q in _simple]
_line = []                                           # (a, b) pieces of the shore, in order
for _k in range(len(_idx)):
    i0, i1 = _idx[_k], _idx[(_k + 1) % len(_idx)]
    if math.dist(_out[i0], _out[i1]) * mpp > STRAIGHT_SIDE: _line.append((_out[i0], _out[i1]))
    else:
        seq = [(_out[(i0 + m) % len(_out)]) for m in range(((i1 - i0) % len(_out)) + 1)]
        _line += list(zip(seq[:-1], seq[1:]))
_inset = .6 / mpp
_pts = []
for a_, b_ in _line:
    t_ = b_ - a_; L_ = np.linalg.norm(t_)
    if L_ < 1e-6: continue
    t_ = t_ / L_; n_ = np.array([-t_[1], t_[0]])
    pr_ = ((a_ + b_) / 2 + n_ * 6).astype(int)
    if not (0 <= pr_[0] < W and 0 <= pr_[1] < H and land[pr_[1], pr_[0]]): n_ = -n_
    for f in np.arange(0, L_, .5): _pts.append(a_ + t_ * f + n_ * _inset)
_ring = np.array(_pts)
print('shore sides', len(_idx), 'straight', sum(1 for k in range(len(_idx)) if math.dist(_out[_idx[k]], _out[_idx[(k + 1) % len(_idx)]]) * mpp > STRAIGHT_SIDE))
# Cut by straight distance (the shore line still wiggles a little, so cutting by distance along it would leave short
# pieces): every piece is the same length, chosen so the last one closes the ring at that length too.
def _walk(T):
    cuts, last = [_ring[0]], _ring[0]
    for q in _ring[1:]:
        if math.dist(q, last) * mpp >= T: cuts.append(q); last = q
    return cuts, math.dist(cuts[-1], cuts[0]) * mpp
_best = min((abs(_walk(T)[1] - T), T) for T in np.arange(BRICK * .93, BRICK * 1.07, .01))[1]
_cuts, _ = _walk(_best); _count = len(_cuts)
bricks = 0; wall_len = {}
for _i in range(_count):
    a_, b_ = _cuts[_i], _cuts[(_i + 1) % _count]
    t_ = b_ - a_; m_ = (a_ + b_) / 2
    # Image y runs down, so the brick's angle flips sign; put() adds the 180 degree turn of the ground.
    if put('wall_straight', m_[0], m_[1], -math.degrees(math.atan2(t_[1], t_[0])), r=.3, check=False):
        wall_len[len(placed) - 1] = round(math.hypot(*t_) * mpp * 1.04, 2); bricks += 1
print('wall bricks', bricks)
# No building may reach onto the road (1 m clear): slide a pad the least distance that clears it (keeping off the
# tree dots), or make the warehouse smaller when no slide of up to 6 m does.
ROAD_CLEAR = 1.0
_road_u8 = road.astype(np.uint8)
def _square_hits_road(cx, cy, half):
    m = half + ROAD_CLEAR / mpp
    x0, y0, x1, y1 = int(max(0, cx - m)), int(max(0, cy - m)), int(min(W, cx + m)), int(min(H, cy + m))
    return _road_u8[y0:y1, x0:x1].any()
def _covers_spot(cx, cy, half):
    return any(abs(sx - cx) < half + 4 and abs(sy - cy) < half + 4 for sx, sy in _spots)
def clear_of_road(q):
    cx, cy, half = q['x'] + q['w'] / 2, q['y'] + q['h'] / 2, q['w'] * WAREHOUSE_FILL / 2
    if not _square_hits_road(cx, cy, half): return 'ok'
    for d in range(2, int(6 / mpp), 2):
        for ang in range(0, 360, 15):
            nx_, ny_ = cx + d * math.cos(math.radians(ang)), cy + d * math.sin(math.radians(ang))
            if not _square_hits_road(nx_, ny_, half) and not _covers_spot(nx_, ny_, half):
                q['x'] += nx_ - cx; q['y'] += ny_ - cy; return f'moved {d * mpp:.1f} m'
    w0 = q['w']
    while q['w'] > w0 * .7 and _square_hits_road(cx, cy, q['w'] * WAREHOUSE_FILL / 2): q['w'] -= 2
    q['x'] = cx - q['w'] / 2; q['h'] = q['w']; q['y'] = cy - q['h'] / 2
    return f'smaller {w0 * mpp * WAREHOUSE_FILL:.1f} -> {q["w"] * mpp * WAREHOUSE_FILL:.1f} m'
# Factories too: the nearest spot (up to 20 m away) where the whole 30 m square is clear of the road, the tree dots,
# the warehouse pads and the shore.
_fh = SIZES['factory_building_01'] / mpp / 2
def _factory_ok(cx, cy):
    if _square_hits_road(cx, cy, _fh) or _covers_spot(cx, cy, _fh - 4): return False
    if not (0 <= cx - _fh and cx + _fh < W and 0 <= cy - _fh and cy + _fh < H): return False
    if edge_far[int(cy - _fh):int(cy + _fh), int(cx - _fh):int(cx + _fh)].min() * mpp < 2.5: return False
    return not any(abs(cx - (q['x'] + q['w'] / 2)) < _fh + q['w'] * WAREHOUSE_FILL / 2 and abs(cy - (q['y'] + q['h'] / 2)) < _fh + q['w'] * WAREHOUSE_FILL / 2 for q in pads)
for k_, (fx, fy) in enumerate(FACTORIES):
    if _factory_ok(fx, fy): continue
    best = None
    for d in range(2, int(20 / mpp), 3):
        for ang in range(0, 360, 10):
            nx_, ny_ = fx + d * math.cos(math.radians(ang)), fy + d * math.sin(math.radians(ang))
            if _factory_ok(nx_, ny_): best = (nx_, ny_); break
        if best: break
    if best: FACTORIES[k_] = best; print('  factory', (fx, fy), 'moved', round(math.dist(best, (fx, fy)) * mpp, 1), 'm')
    else: print('  factory', (fx, fy), 'NO clear spot')
for fx, fy in FACTORIES: put('factory_building_01', fx, fy, 0, r=SIZES['factory_building_01'] * .5, check=False)
for q in pads:
    r_ = clear_of_road(q)
    if r_ != 'ok': print('  warehouse at', int(q['x'] + q['w'] / 2), int(q['y'] + q['h'] / 2), r_)
for p in pads:
    put('warehouse_01', p['x'] + p['w'] / 2, p['y'] + p['h'] / 2, WAREHOUSE_YAW, r=p['w'] * mpp * WAREHOUSE_FILL * .5, check=False)
    p['size'] = p['w'] * mpp * WAREHOUSE_FILL

# 1a) A tree on every brown dot of the ground texture (the dots are drawn tree spots), before anything else can
# take the place. Dots hidden under a warehouse are skipped. Spots come from Temp/tree_spots.json (brown blobs).
trees = 0
for sx, sy in _spots:
    # Square footprints, as the buildings stand: a round check would wrongly reject the dots beside a pad corner.
    _hid = any(abs(sx - (q['x'] + q['w'] / 2)) < q['w'] * WAREHOUSE_FILL / 2 and abs(sy - (q['y'] + q['h'] / 2)) < q['w'] * WAREHOUSE_FILL / 2 for q in pads)         or any(abs(sx - fx) < SIZES['factory_building_01'] / mpp / 2 and abs(sy - fy) < SIZES['factory_building_01'] / mpp / 2 for fx, fy in FACTORIES)
    if trees < COUNTS['roadside_tree_01'] and land[int(sy), int(sx)] and not _hid and put('roadside_tree_01', sx, sy, rng.uniform(0, 360), r=.9, check=False): trees += 1
    else: print('  spot without tree', int(sx), int(sy))
print('tree spots', len(_spots), 'trees on spots', trees)

# 1b) The demo is denser than the pads with door marks: more warehouses on open concrete, up to WAREHOUSE_TARGET.
WAREHOUSE_TARGET = 50
_img = cv2.imread('Temp/ground_top.png'); _b, _g, _r = [_img[..., i].astype(int) for i in range(3)]
_grass = land & (_g > _r + 15) & (_g > _b + 30)
_busy = np.zeros((H, W), np.uint8)
for l in slots['lots'] + slots['yards']: _busy[l['y']:l['y'] + l['h'], l['x']:l['x'] + l['w']] = 1
EXTRA_PX = 120                                     # a slightly smaller warehouse than the pad ones
_cands = []
for cy in range(EXTRA_PX // 2 + 10, H - EXTRA_PX // 2, 12):
    for cx in range(EXTRA_PX // 2 + 10, W - EXTRA_PX // 2, 12):
        x0, y0, x1, y1 = cx - EXTRA_PX // 2, cy - EXTRA_PX // 2, cx + EXTRA_PX // 2, cy + EXTRA_PX // 2
        if not land[y0:y1, x0:x1].all() or edge_far[cy, cx] < EXTRA_PX * .75: continue
        if road_far[y0:y1, x0:x1].min() * mpp < ROAD_CLEAR + .6 or _grass[y0:y1, x0:x1].mean() > .08 or _busy[y0:y1, x0:x1].any(): continue
        _cands.append((cx, cy))
rng.shuffle(_cands)
extra = 0
for cx, cy in _cands:
    if len(pads) >= WAREHOUSE_TARGET: break
    # Square footprints: no overlap with any pad or factory box (plus a small gap), which a round check lets through.
    gap = 10
    if any(abs(cx - (q['x'] + q['w'] / 2)) < (EXTRA_PX + q['w']) / 2 + gap and abs(cy - (q['y'] + q['h'] / 2)) < (EXTRA_PX + q['h']) / 2 + gap for q in pads): continue
    if any(abs(cx - fx) < EXTRA_PX / 2 + SIZES['factory_building_01'] / mpp / 2 + gap and abs(cy - fy) < EXTRA_PX / 2 + SIZES['factory_building_01'] / mpp / 2 + gap for fx, fy in FACTORIES): continue
    if any(abs(cx - sx) < EXTRA_PX / 2 + 8 and abs(cy - sy) < EXTRA_PX / 2 for sx, sy in _spots): continue
    if put('warehouse_01', cx, cy, WAREHOUSE_YAW, r=EXTRA_PX * mpp * WAREHOUSE_FILL * .5):
        pads.append(dict(x=cx - EXTRA_PX / 2, y=cy - EXTRA_PX / 2, w=EXTRA_PX, h=EXTRA_PX, size=EXTRA_PX * mpp * WAREHOUSE_FILL)); extra += 1
print('extra warehouses on open concrete', extra, 'candidates', len(_cands))

# 1c) Vehicles that drive (Excel marks trucks and forklifts as moving). They are taken from the Excel counts, so the
# totals stay the same. Trucks are 7 m wide on an 11 m road, two cannot pass: trucks go one way round the road
# loop; each dead-end branch gets one forklift driving to its end and back, stopping short of the junction.
import sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from road_graph import centre, arms
MOVING_TRUCKS = 4
# Extra turn so the nose leads: both models face the far end of their long side (cab, forks).
DRIVE_YAW = dict(semi_truck_01=180.0, forklift_01=180.0)
cxs, cys, half, road_m = centre(road.astype(np.uint8) * 255)
arm = np.array([arms(road_m, x, y, max(45, half[y, x] * 2.2)) for x, y in zip(cxs, cys)])
_cc, _hier = cv2.findContours(road_m, cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE)
_holes = [c for c, h_ in zip(_cc, _hier[0]) if h_[3] >= 0 and cv2.contourArea(c) > 20000]
routes, movers = [], []                               # routes: (pixel points, speed m/s, loop); movers: (model, route, start)
def _resample(pts, step_m, closed):
    pts = np.asarray(pts, float)
    if closed: pts = np.vstack([pts, pts[:1]])
    seg = np.linalg.norm(np.diff(pts, axis=0), axis=1); cum = np.concatenate([[0], np.cumsum(seg)])
    n = max(2, int(cum[-1] * mpp // step_m))
    out = [pts[min(np.searchsorted(cum, t, 'right') - 1, len(seg) - 1)] + (pts[min(np.searchsorted(cum, t, 'right'), len(pts) - 1)] - pts[min(np.searchsorted(cum, t, 'right') - 1, len(seg) - 1)]) * ((t - cum[min(np.searchsorted(cum, t, 'right') - 1, len(seg) - 1)]) / max(seg[min(np.searchsorted(cum, t, 'right') - 1, len(seg) - 1)], 1e-6)) for t in np.linspace(0, cum[-1], n, endpoint=not closed)]
    return np.array(out)
def _smooth(pts, k, closed):
    pts = np.asarray(pts, float)
    if len(pts) < 2 * k + 1: return pts
    g = np.exp(-.5 * (np.arange(-2 * k, 2 * k + 1) / k) ** 2); g /= g.sum()
    if closed:
        pad = np.vstack([pts[-2 * k:], pts, pts[:2 * k]])
        return np.stack([np.convolve(pad[:, i], g, 'valid') for i in range(2)], 1)
    pad = np.vstack([np.repeat(pts[:1], 2 * k, 0), pts, np.repeat(pts[-1:], 2 * k, 0)])
    return np.stack([np.convolve(pad[:, i], g, 'valid') for i in range(2)], 1)
loop_band = np.zeros((H, W), np.uint8)
for hole in _holes:
    inner = np.zeros((H, W), np.uint8); cv2.drawContours(inner, [hole], -1, 1, -1)
    d_in = cv2.distanceTransform(1 - inner, cv2.DIST_L2, 5)
    # The road's middle: the centre-line pixels that ring this loop (within a road width of its inside), chained
    # nearest to nearest into one closed line.
    hw = float(np.median([half[y, x] for x, y in zip(cxs, cys) if 0 < d_in[y, x] < 120]))
    sel = np.array([0 < d_in[y, x] < hw * 1.6 for x, y in zip(cxs, cys)])
    P_ = np.stack([cxs[sel], cys[sel]], 1).astype(float)
    used = np.zeros(len(P_), bool); cur = 0; chain = [P_[0]]; used[0] = True
    while True:
        d_ = np.hypot(P_[:, 0] - P_[cur, 0], P_[:, 1] - P_[cur, 1]); d_[used] = 1e9
        j = int(d_.argmin())
        if d_[j] > 6: break
        used[j] = True; cur = j; chain.append(P_[j])
    line = _smooth(chain, 6, True)
    line = _resample(line, 4.0, True)
    routes.append((line, 5.5, True))
    loop_band |= ((d_in < 2 * hw + 12 / mpp)).astype(np.uint8)
    for k in range(MOVING_TRUCKS): movers.append(('semi_truck_01', len(routes), k * len(line) // MOVING_TRUCKS))
# Branches: centre-line pixels outside the loop's road, at least 14 m from any junction, long enough to drive.
junc = np.stack([cxs[arm >= 3], cys[arm >= 3]], 1).astype(float)
keep = np.zeros((H, W), np.uint8)
for x, y, a in zip(cxs, cys, arm):
    if a <= 2 and not loop_band[y, x] and (not len(junc) or np.hypot(junc[:, 0] - x, junc[:, 1] - y).min() * mpp > 14): keep[y, x] = 1
nb_, lab_, st_, _ = cv2.connectedComponentsWithStats(keep, connectivity=8)
for i in range(1, nb_):
    ys_, xs_ = np.nonzero(lab_ == i)
    if len(xs_) * mpp < 30: continue
    # Order the pixels from one end: breadth-first from the pixel farthest from the middle.
    pts = set(zip(xs_.tolist(), ys_.tolist()))
    far = max(pts, key=lambda q: (q[0] - xs_.mean()) ** 2 + (q[1] - ys_.mean()) ** 2)
    order, seen, frontier = [far], {far}, [far]
    while frontier:
        nxt = []
        for qx, qy in frontier:
            for dx in (-1, 0, 1):
                for dy in (-1, 0, 1):
                    q = (qx + dx, qy + dy)
                    if q in pts and q not in seen: seen.add(q); nxt.append(q); order.append(q)
        frontier = nxt
    line = _resample(_smooth(order, 6, False), 4.0, False)
    routes.append((line, 3.0, False))
    movers.append(('forklift_01', len(routes), 0))
print('routes', [(('loop' if r[2] else 'branch'), round(len(r[0]) * 4.0)) for r in routes], 'movers', len(movers))
for m_, _, _ in movers: COUNTS[m_] -= 1                # the parked / standing ones are fewer by as many

# 2) Trucks only in the striped lots, one truck per stall, never on the road. Lots read by hand from the stall
# marks of the ground (x, y, w, h in pixels; 'h' = marks run across the picture, so trucks lie across too and stack
# down the lot; 'v' = marks run up and down, trucks stand upright and stack across).
truck_len, truck_w = SIZES['semi_truck_01'], SIZES['semi_truck_01'] * .46
pitch = (truck_w + 1.0) / mpp                        # one stall: a truck and a 1 m gap
trucks = 0
for x, y, w, h, o in STALLS:
    run = h if o == 'h' else w
    n = max(1, int(run // pitch)); start = (run - n * pitch) / 2 + pitch / 2
    for k in range(n):
        if trucks >= COUNTS['semi_truck_01']: break
        px, py = (x + w / 2, y + start + k * pitch) if o == 'h' else (x + start + k * pitch, y + h / 2)
        # A long truck can stick out past a lot: slide it along its length until both ends stand on land, clear of
        # the edge wall (2 m) and of the road (1.5 m, the driving trucks pass there).
        ax, ay = (1, 0) if o == 'h' else (0, 1); half_len = truck_len / 2 / mpp
        for _ in range(60):
            ends = [(px + sgn * half_len * ax, py + sgn * half_len * ay) for sgn in (-1, 1)]
            far = [edge_far[int(min(H - 1, max(0, ey))), int(min(W - 1, max(0, ex)))] for ex, ey in ends]
            rfar = [road_far[int(min(H - 1, max(0, ey))), int(min(W - 1, max(0, ex)))] for ex, ey in ends]
            if min(far) * mpp >= 2.0 and min(rfar) * mpp >= 1.5: break
            # Away from whichever is closer: the shore or the road.
            k0, k1 = min(far[0] * mpp - 2.0, rfar[0] * mpp - 1.5), min(far[1] * mpp - 2.0, rfar[1] * mpp - 1.5)
            sgn = 1 if k0 < k1 else -1
            px += sgn * ax * 2; py += sgn * ay * 2
        if land[int(py), int(px)] and put('semi_truck_01', px, py, 0 if o == 'h' else 90, r=truck_w * .5): trucks += 1
        else:
            x_, z_ = world(px, py); hit = min(occ, key=lambda o_: (o_[0] - x_) ** 2 + (o_[1] - z_) ** 2)
            print('  stall blocked', (x, y), int(px), int(py), 'by', [q['model'] for q in placed if abs(q['x'] - hit[0]) < .01 and abs(q['z'] - hit[1]) < .01][:1])
print('trucks in stalls', trucks, 'of', COUNTS['semi_truck_01'])
road_pts = slots['road']

# 3) Containers on the yellow grids, in tidy rows.
cont_len, cont_w = SIZES['shipping_container_01'], SIZES['shipping_container_01'] * .47
yards = [y for y in slots['yards'] if not any(abs((y['x'] + y['w'] / 2) - (p['x'] + p['w'] / 2)) < p['w'] * .5 and abs((y['y'] + y['h'] / 2) - (p['y'] + p['h'] / 2)) < p['h'] * .5 for p in pads)]
conts = 0
# Spread over every yard (as in the demo: several small yards, not one big block), each a few tidy rows.
cells_by_yard = []
for y in yards:
    nx = max(1, int(y['w'] * mpp // (cont_len + .8))); ny = max(1, int(y['h'] * mpp // (cont_w + .8)))
    cells_by_yard.append([(y['x'] + (i + .5) / nx * y['w'], y['y'] + (j + .5) / ny * y['h']) for j in range(ny) for i in range(nx)])
print('yards', len(yards), 'cells', [len(c) for c in cells_by_yard])
# Round by round, one container per yard each round, so every yard fills evenly (tidy rows, front cells first).
for rnd in range(max(len(c) for c in cells_by_yard)):
    for cells in cells_by_yard:
        if conts >= COUNTS['shipping_container_01']: break
        if rnd < len(cells):
            px, py = cells[rnd]
            if ok_px(px, py) and put('shipping_container_01', px, py, 0, r=cont_w * .6): conts += 1
print('containers in yards', conts)
# Yards full: small stacks beside the warehouses.
for p in sorted(pads, key=lambda p: rng.random()):
    if conts >= COUNTS['shipping_container_01']: break
    for side in (-1, 1):
        px = p['x'] + p['w'] / 2 + side * (p['w'] / 2 + cont_w / mpp * .8); py = p['y'] + p['h'] * .6
        if conts < COUNTS['shipping_container_01'] and ok_px(px, py) and put('shipping_container_01', px, py, 90, r=cont_w * .6): conts += 1

# 4) Trees on the grass spots, then along the grass strips.
grass = cv2.imread('Temp/ground_top.png'); g = grass[..., 1].astype(int); r_ = grass[..., 2].astype(int); b = grass[..., 0].astype(int)
gy, gx = np.nonzero(land & (g > r_ + 15) & (g > b + 30))
order = list(range(len(gx))); rng.shuffle(order)
for k in order:
    if trees >= COUNTS['roadside_tree_01']: break
    if ok_px(gx[k], gy[k], 4) and put('roadside_tree_01', gx[k], gy[k], rng.uniform(0, 360), r=SIZES['roadside_tree_01'] * .6): trees += 1

# 6) Speed bumps (placed before the people so the driveway mouths are still free).
# 6a) On the road only a few: full lines across the road (pieces end to end), evenly spread, away from junctions and
#     dead ends. 6b) The rest lie in rows across the mouths of the driveways, where a lot or yard opens onto the road.
ROAD_BUMPS = 35                                    # about this many of the Excel count go on the road
BUMP = SIZES['speed_bump_01']
bumps = 0
junc = np.stack([cxs[arm >= 3], cys[arm >= 3]], 1).astype(float); dead = np.stack([cxs[arm == 1], cys[arm == 1]], 1).astype(float)
def _far(pts, x, y): return np.hypot(pts[:, 0] - x, pts[:, 1] - y).min() * mpp if len(pts) else 1e9
cand = [(x, y) for x, y, a in zip(cxs, cys, arm) if a == 2 and _far(junc, x, y) > 30 and _far(dead, x, y) > 14]
cpts = np.stack([cxs, cys], 1).astype(float)
def _road_dir(x, y):
    near = cpts[np.hypot(cpts[:, 0] - x, cpts[:, 1] - y) < 30]
    d = near - near.mean(0); v = np.linalg.svd(d)[2][0]; return v / np.linalg.norm(v)
def _road_line(x, y):
    """Pieces for one full line across the road at centre pixel (x, y): (px, py, yaw) each."""
    t = _road_dir(x, y); n = np.array([-t[1], t[0]])
    width = 2 * half[y, x] * mpp; k = max(1, int((width - .6) // BUMP))
    yaw = -math.degrees(math.atan2(n[1], n[0]))
    return [(x + n[0] * (i - (k - 1) / 2) * BUMP / mpp, y + n[1] * (i - (k - 1) / 2) * BUMP / mpp, yaw) for i in range(k)]
# Farthest-point spread: the first line nearest the middle of the road network, each next one farthest from the rest.
lines = []
rows = max(1, round(ROAD_BUMPS / max(1, len(_road_line(*cand[len(cand) // 2])))))
pick = [cand[len(cand) // 2]]
dist = np.hypot(np.array([c[0] for c in cand]) - pick[0][0], np.array([c[1] for c in cand]) - pick[0][1])
while len(pick) < rows:
    j = int(dist.argmax()); pick.append(cand[j])
    dist = np.minimum(dist, np.hypot(np.array([c[0] for c in cand]) - cand[j][0], np.array([c[1] for c in cand]) - cand[j][1]))
for x, y in pick:
    for px, py, yaw in _road_line(x, y):
        if put('speed_bump_01', px, py, yaw, r=.4, check=False): bumps += 1
road_bumps = bumps
print('road bump lines', len(pick), 'bumps on road', road_bumps)

# 6b) The rest in short rows (3-4 pieces) laid across the open aisles between buildings, lots and yards: the middle
#     line of the open concrete left after everything placed so far, each row across the aisle, rows spread apart.
RATIO = dict(semi_truck_01=.46, shipping_container_01=.47, speed_bump_01=.4, wall_straight=.19, forklift_01=.55,
             factory_worker_01=.6, roadside_tree_01=1.0, warehouse_01=1.0, factory_building_01=1.0)
def footprint_px(p):
    x, z = -p['x'], -p['z']; px, py = (x / map_w + .5) * W, (.5 - z / map_d) * H
    if p['model'] == 'warehouse_01':
        pad = min(pads, key=lambda q: math.dist(world(q['x'] + q['w'] / 2, q['y'] + q['h'] / 2), (p['x'], p['z']))); L = pad['size'] / mpp
    else: L = (p.get('_len') or SIZES[p['model']]) / mpp
    return cv2.boxPoints(((px, py), (L, L * RATIO[p['model']]), -(p['yaw'] - 180)))
taken = np.zeros((H, W), np.uint8)
for p in placed: cv2.fillPoly(taken, [footprint_px(p).astype(np.int32)], 1)
_img = cv2.imread('Temp/ground_top.png'); _b, _g, _r = [_img[..., i].astype(int) for i in range(3)]
_grass = (_g > _r + 15) & (_g > _b + 30)
open_ = (land & ~_grass & (road_far * mpp > 2.5) & (edge_far * mpp > 3) & (taken == 0)).astype(np.uint8)
open_ = cv2.morphologyEx(open_, cv2.MORPH_OPEN, np.ones((5, 5), np.uint8))
room = cv2.distanceTransform(open_, cv2.DIST_L2, 5)          # half the aisle width, pixels
from road_graph import thin
mid = thin(open_)
ys, xs = np.nonzero(mid)
ok = (room[ys, xs] * mpp >= 3.2) & (room[ys, xs] * mpp <= 9)
mx, my = xs[ok].astype(float), ys[ok].astype(float)
gy_, gx_ = np.gradient(cv2.GaussianBlur(room, (0, 0), 3))
SPACING = 16.0                                              # metres between rows
chosen = []
order = np.argsort(-room[my.astype(int), mx.astype(int)])   # roomy aisles first
taken_rows = np.zeros(len(mx), bool)
mpts = np.stack([mx, my], 1)
for j in order:
    if bumps >= COUNTS['speed_bump_01']: break
    if taken_rows[j]: continue
    x, y = mx[j], my[j]
    # Across the aisle = along the direction the room changes fastest... on the middle line that is ~zero, so use
    # the middle line's own direction and turn it 90 degrees.
    near = mpts[np.hypot(mpts[:, 0] - x, mpts[:, 1] - y) < 25]
    if len(near) < 6: continue
    v = np.linalg.svd(near - near.mean(0))[2][0]; n = np.array([-v[1], v[0]])
    k = int(min(4, max(0, (2 * room[int(y), int(x)] * mpp - 2.0) // BUMP)))
    if k < 3: continue
    # Snap to the map's grid (buildings and lots are square to the picture) unless the aisle is clearly slanted.
    ang = math.degrees(math.atan2(n[1], n[0])); snap = round(ang / 90) * 90
    if abs(ang - snap) < 30: ang = snap; n = np.array([math.cos(math.radians(ang)), math.sin(math.radians(ang))])
    yaw = -ang
    row = [(x + n[0] * (i - (k - 1) / 2) * BUMP / mpp, y + n[1] * (i - (k - 1) / 2) * BUMP / mpp) for i in range(k)]
    if not all(open_[int(qy), int(qx)] for qx, qy in row): continue
    for qx, qy in row:
        if bumps < COUNTS['speed_bump_01'] and put('speed_bump_01', qx, qy, yaw, r=.4, check=False): bumps += 1
    chosen.append((x, y))
    taken_rows |= np.hypot(mx - x, my - y) * mpp < SPACING
print('aisle rows', len(chosen))
print('bumps', bumps, 'road', road_bumps, 'driveways', bumps - road_bumps)

# 5) People and forklifts where the work is, in small groups, never on the road or its edge:
#    forklifts at the warehouse doors (facing the door) and beside the container yards; workers in groups of 3-4 at
#    the doors, around the factories, at the truck lots and the yards.
lifts = workers = 0
CLEAR = 3.0                                          # metres kept free along the road edge
def spot_ok(px, py):
    ix, iy = int(px), int(py)
    return 0 <= ix < W and 0 <= iy < H and land[iy, ix] and edge_far[iy, ix] * mpp > 2.5 and road_far[iy, ix] * mpp > CLEAR
def lift(px, py, yaw):
    global lifts
    if lifts < COUNTS['forklift_01'] and spot_ok(px, py) and put('forklift_01', px, py, yaw + rng.uniform(-8, 8), r=SIZES['forklift_01'] * .45):
        lifts += 1; return True
    return False
def group(cx, cy, n, spread=2.2):
    """n workers standing around (cx, cy), about spread metres apart, facing the middle."""
    global workers
    got = 0
    for k in range(n * 4):
        if got >= n or workers >= COUNTS['factory_worker_01']: break
        a = rng.uniform(0, 2 * math.pi); d = rng.uniform(.6, 1.0) * spread / mpp
        px, py = cx + math.cos(a) * d, cy + math.sin(a) * d
        if spot_ok(px, py) and put('factory_worker_01', px, py, -math.degrees(math.atan2(cy - py, cx - px)), r=.55):
            workers += 1; got += 1
    return got
door_pads = sorted(pads, key=lambda q: (q['y'], q['x']))
# Forklifts: two per warehouse door, 4 m in front, facing the door.
for q in door_pads:
    cx, top, half_w = q['x'] + q['w'] / 2, q['y'] + q['h'] / 2 - q['size'] / mpp / 2, q['size'] / mpp / 2
    for f in (-.28, .28):
        lift(cx + f * 2 * half_w, top - 4.0 / mpp, 90)
# Forklifts beside the container yards: along the long side of each yard, every ~9 m.
for y in yards:
    if lifts >= COUNTS['forklift_01']: break
    long_x = y['w'] >= y['h']
    n = max(1, int((y['w'] if long_x else y['h']) * mpp // 9))
    for k in range(n):
        t = (k + .5) / n
        px, py = (y['x'] + t * y['w'], y['y'] + y['h'] + 3.0 / mpp) if long_x else (y['x'] + y['w'] + 3.0 / mpp, y['y'] + t * y['h'])
        lift(px, py, 90 if long_x else 0)
# Workers: a group of 3-4 at each door, between the forklifts.
for q in door_pads:
    cx, top = q['x'] + q['w'] / 2, q['y'] + q['h'] / 2 - q['size'] / mpp / 2
    group(cx, top - 3.0 / mpp, rng.choice((3, 4)))
# Around the factories: two groups each.
for fx, fy in FACTORIES:
    for a in rng.sample(range(8), 8):
        ang = a * math.pi / 4; d = SIZES['factory_building_01'] / 2 / mpp + 4.0 / mpp
        if group(fx + math.cos(ang) * d, fy + math.sin(ang) * d, 4) >= 3: break
    for a in rng.sample(range(8), 8):
        ang = a * math.pi / 4; d = SIZES['factory_building_01'] / 2 / mpp + 4.0 / mpp
        if group(fx + math.cos(ang) * d, fy + math.sin(ang) * d, 3) >= 3: break
# Truck lots: drivers by the trucks' ends, one small group per lot.
for x, y, w, h, o in STALLS:
    cx, cy = x + w / 2, y + h / 2
    ex, ey = (cx + (w / 2 + 3.0 / mpp), cy) if o == 'h' else (cx, cy + (h / 2 + 3.0 / mpp))
    group(ex, ey, 3)
# Yards: one group each.
for y in yards:
    group(y['x'] + y['w'] / 2, y['y'] - 3.0 / mpp, 3)
# Still short: more groups at the doors (second row), then forklifts on the far side of the yards.
for q in door_pads * 3:
    if workers >= COUNTS['factory_worker_01']: break
    cx, top = q['x'] + q['w'] / 2 + rng.uniform(-.35, .35) * q['w'], q['y'] + q['h'] / 2 - q['size'] / mpp / 2
    group(cx, top - rng.uniform(5, 9) / mpp, 3)
for y in yards * 2:
    if lifts >= COUNTS['forklift_01']: break
    lift(y['x'] + rng.uniform(0, y['w']), y['y'] - rng.uniform(2.5, 6) / mpp, 90)
for q in door_pads * 3:
    if lifts >= COUNTS['forklift_01']: break
    cx, top = q['x'] + q['w'] / 2 + rng.uniform(-.4, .4) * q['w'], q['y'] + q['h'] / 2 - q['size'] / mpp / 2
    lift(cx, top - rng.uniform(6, 10) / mpp, 90)
print('forklifts', lifts, 'workers', workers)

# The moving vehicles, on their route start points (on the road, nothing else stands there).
for m_, ri, st in movers:
    line = routes[ri - 1][0]; a_, b_ = line[st], line[(st + 1) % len(line)]
    put(m_, a_[0], a_[1], -math.degrees(math.atan2(b_[1] - a_[1], b_[0] - a_[0])), r=SIZES[m_] * .3, check=False)
    placed[-1]['route'] = ri; placed[-1]['routeStart'] = int(st)
    COUNTS[m_] += 1
counts = {}
for p in placed: counts[p['model']] = counts.get(p['model'], 0) + 1
print('placed', counts)

# Ground walk area as strips (the walk grid reads boxes), walls along the edge.
cell = 2.5; strips = dict(z=[], x0=[], x1=[])
step = cell / mpp
for row in np.arange(0, H, step):
    line = land[int(min(H - 1, row + step / 2))]
    run = None
    for col in np.arange(0, W + step, step):
        on = col < W and line[int(min(W - 1, col + step / 2))]
        if on and run is None: run = col
        if not on and run is not None:
            x0, z0 = world(run, row + step / 2); x1, _ = world(col, row + step / 2)
            lo, hi = min(x0, x1), max(x0, x1)
            # The game ignores ground pieces over 300 m when it maps the walkable land: keep each strip short.
            pieces = max(1, math.ceil((hi - lo) / 60.0))
            for k in range(pieces):
                a = lo + (hi - lo) * k / pieces; b2 = lo + (hi - lo) * (k + 1) / pieces
                strips['z'].append(round(z0, 2)); strips['x0'].append(round(a, 2)); strips['x1'].append(round(b2, 2))
            run = None
contours, _ = cv2.findContours(land.astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
outline = max(contours, key=len)[:, 0, :].astype(float)
walls, seg = [], 6.0
acc, last = 0.0, outline[0]
for p in outline[1:]:
    acc += math.dist(p, last) * mpp; last = p
    if acc >= seg:
        acc = 0.0
        i = len(walls)
        walls.append(p)
wall_rows = []
for i, p in enumerate(walls):
    q = walls[(i + 1) % len(walls)]; m = (p + q) / 2
    x, z = world(*m); x2, z2 = world(*q); x1, z1 = world(*p)
    wall_rows.append([round(x, 2), round(z, 2), round(math.degrees(math.atan2(z2 - z1, x2 - x1)) * -1 % 360, 1), round(math.hypot(x2 - x1, z2 - z1), 2)])

# Height of the ground model's walking surface: most of its top is up to 1.5 m below its highest bump.
import struct
_b = open('Assets/Art/map01_khu_cong_nghiep/background/background_no_wall.glb', 'rb').read()
_n = struct.unpack_from('<I', _b, 12)[0]; _j = json.loads(_b[20:20 + _n]); _bin = 20 + _n + 8
_P = np.concatenate([np.frombuffer(_b, dtype='<f4', count=_j['accessors'][pr['attributes']['POSITION']]['count'] * 3,
                                    offset=_bin + _j['bufferViews'][_j['accessors'][pr['attributes']['POSITION']]['bufferView']].get('byteOffset', 0)
                                    + _j['accessors'][pr['attributes']['POSITION']].get('byteOffset', 0)).reshape(-1, 3) for m in _j['meshes'] for pr in m['primitives']])
_span = max(np.ptp(_P[:, 0]), np.ptp(_P[:, 2])); _t = (_P[:, 1] - _P[:, 1].min()) / _span
_top = _t[_t > _t.max() - min(.006, .25 * _t.max())]
ground_surface = float(np.median(_top))            # walking surface, model units above its bottom
ground_lowest_top = float(np.percentile(_top, 2))   # lowest part of the top surface
sea_y = round(-(ground_surface - ground_lowest_top) * map_w - .3, 2)
print(f'ground surface {ground_surface:.4f} (top {_t.max():.4f}), sea at {sea_y} m')

# Same file format as the procedural layouts, plus the ground model and walls.
items = []
for idx, p in enumerate(placed): p['_len'] = wall_len.get(idx)
for n, p in enumerate(sorted(placed, key=lambda p: (LEVEL[p['model']], p['x'], p['z'])), 1):
    s = p['_len'] or SIZES[p['model']]
    if p['model'] == 'warehouse_01':
        pad = min(pads, key=lambda q: math.dist(world(q['x'] + q['w'] / 2, q['y'] + q['h'] / 2), (p['x'], p['z'])))
        s = round(pad['size'], 2)
    items.append(dict(id=f'item_{n:05d}', prefabId=p['model'], type=TYPE[p['model']], level=LEVEL[p['model']], x=p['x'], z=p['z'], yaw=p['yaw'], kind='rect', radius=0.0, length=s, width=WALL_BODY if p['model'] == 'wall_straight' else s, route=p.get('route', 0), routeStart=p.get('routeStart', 0), routeYaw=DRIVE_YAW.get(p['model'], 0.0) if p.get('route') else 0.0))
ys, xs = np.nonzero(land)
spawn = world(float(np.median(xs[ys > H * .8])), float(H * .93))
bots = [world(*c) for c in ((400, 500), (1500, 400), (1300, 1500))]
os.makedirs(OUT, exist_ok=True)
level = dict(mapId='Map 1', theme='Khu công nghiệp', scene='L_Map1', variant='A', time=120.0, bots=2, skill=.18, coins=40, groundColor=[.6, .6, .6],
             boundaryX=[world(*p)[0] for p in outline[::8]], boundaryZ=[world(*p)[1] for p in outline[::8]],
             spawnX=spawn[0], spawnZ=spawn[1], botX=[b[0] for b in bots], botZ=[b[1] for b in bots],
             tileZ=strips['z'], tileX0=strips['x0'], tileX1=strips['x1'], tileKind=[0] * len(strips['z']), palette=[.6, .6, .6],
             groundModel='background_no_wall', groundSize=round(max(map_w, map_d), 2), groundYaw=180.0, wallModel='', seaMaterial='Assets/Material/Water_CityRevised.mat', groundSurface=round(ground_surface, 5), seaY=sea_y,
             wallX=[w[0] for w in wall_rows], wallZ=[w[1] for w in wall_rows], wallYaw=[w[2] for w in wall_rows], wallLength=[w[3] for w in wall_rows],
             routes=[dict(x=[round(world(*q)[0], 2) for q in r[0]], z=[round(world(*q)[1], 2) for q in r[0]], speed=r[1], loop=r[2]) for r in routes],
             items=items)
json.dump(level, open(os.path.join(OUT, 'unity_level.json'), 'w', encoding='utf-8'), ensure_ascii=False)

# Check image: what went where on the render.
chk = (im * .6).astype(np.uint8)
col = dict(wall_straight=(200, 200, 200), warehouse_01=(255, 80, 255), factory_building_01=(0, 0, 255), semi_truck_01=(255, 120, 0), shipping_container_01=(0, 200, 255), roadside_tree_01=(0, 255, 0), forklift_01=(0, 255, 255), factory_worker_01=(255, 255, 255), speed_bump_01=(40, 40, 40))
# Each object as its real footprint: long side along its yaw, short side by the model's proportions.
RATIO = dict(semi_truck_01=.46, shipping_container_01=.47, speed_bump_01=.4, wall_straight=.19, forklift_01=.55,
             factory_worker_01=.6, roadside_tree_01=1.0, warehouse_01=1.0, factory_building_01=1.0)
for idx, p in enumerate(placed):
    x, z = -p['x'], -p['z']
    px, py = (x / map_w + .5) * W, (.5 - z / map_d) * H
    L = (p.get('_len') or (pads and SIZES[p['model']] if p['model'] != 'warehouse_01' else METRES_PER_PAD * WAREHOUSE_FILL)) / mpp
    a_ = math.radians(-(p['yaw'] - 180))
    box = cv2.boxPoints(((px, py), (L, L * RATIO[p['model']]), math.degrees(a_)))
    if p['model'] in ('warehouse_01', 'factory_building_01'): cv2.polylines(chk, [box.astype(np.int32)], True, col[p['model']], 3)
    else: cv2.fillPoly(chk, [box.astype(np.int32)], col[p['model']])
for line, _, closed in routes:
    cv2.polylines(chk, [line.astype(np.int32)], closed, (0, 140, 255) if closed else (255, 255, 0), 3)
    for a_, b_ in list(zip(line[:-1], line[1:]))[::8]:
        cv2.arrowedLine(chk, tuple(a_.astype(int)), tuple((a_ + (b_ - a_) * 3).astype(int)), (0, 0, 255), 3, tipLength=.6)
cv2.imwrite(os.path.join(OUT, 'layout_on_ground.png'), chk)
print('walls', len(wall_rows), 'strips', len(strips['z']))
