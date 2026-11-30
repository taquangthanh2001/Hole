# -*- coding: utf-8 -*-
"""Moves the small items (level 1.1, 1.2 and 2: the two lowest item levels) of a finished layout towards the middle
of the island: many in every gap of the middle, fewer along the edge (asked 2026-11-26). Everything else (buildings,
bigger items, walls, spawn points) stays where it is; the counts stay the same.

  python small_items_centre.py map10_cong_vien_giai_tri [--edge-share 0.15] [--check-only out.png]

Reads and writes Docs/LevelData/LayoutDemo/<map>/A_Natural/unity_level.json (+ small_items_centre.png beside it).
"""
import argparse, glob, json, math, os, random, struct
import cv2, numpy as np

ap = argparse.ArgumentParser()
ap.add_argument('map')
ap.add_argument('--full', type=float, default=.45, help='from this share of the deepest inland distance on, the weight is full')
ap.add_argument('--power', type=float, default=2.5, help='how fast the weight falls towards the edge')
ap.add_argument('--check-only', default='', help='write only the check picture here')
a = ap.parse_args()
F = f'Docs/LevelData/LayoutDemo/{a.map}/A_Natural/unity_level.json'
d = json.load(open(F, encoding='utf-8'))
rng = random.Random(20261126)
nrng = np.random.default_rng(20261126)

# ------------------------------------------------------------------ grid over the land (world x flipped, as the picture)
PPM = 4.0  # pixels per metre
tz, t0, t1 = np.array(d['tileZ']), np.array(d['tileX0']), np.array(d['tileX1'])
xmin, xmax = min(t0.min(), min(d['boundaryX'])) - 6, max(t1.max(), max(d['boundaryX'])) + 6
zmin, zmax = min(tz.min(), min(d['boundaryZ'])) - 6, max(tz.max(), max(d['boundaryZ'])) + 6
W, H = int((xmax - xmin) * PPM), int((zmax - zmin) * PPM)
def px(x, z): return (x - xmin) * PPM, (z - zmin) * PPM
land = np.zeros((H, W), np.uint8)
for z, x0, x1 in zip(tz, t0, t1):
    (ax, ay), (bx, by) = px(x0, z - 1.25), px(x1, z + 1.25)
    cv2.rectangle(land, (int(ax), int(ay)), (int(math.ceil(bx)), int(math.ceil(by))), 1, -1)
edge = cv2.distanceTransform(land, cv2.DIST_L2, 5) / PPM   # metres from the edge of the land

wall = d['wallModel'] or None
walls = [o for o in d['items'] if o['prefabId'] == wall or o['prefabId'].startswith('wall_straight')]
others = [o for o in d['items'] if o not in walls]
levels = sorted({o['level'] for o in others})
SMALL = set(levels[:2])
small = [o for o in others if o['level'] in SMALL and not o['route']]
fixed = [o for o in others if o not in small]


# The layout's own footprint of a model (layout_auto.py): the Excel size along the yaw, size x the model's
# narrow/long ratio across (the json keeps only the size).
def glb_ratio(name):
    f = glob.glob(f'Assets/Art/*/items/L*_{name}.glb')
    if not f: return 1.0
    raw = open(f[0], 'rb').read(); n_ = struct.unpack_from('<I', raw, 12)[0]; js = json.loads(raw[20:20 + n_])
    mn = np.array([1e9] * 3); mx_ = -mn
    for m in js['meshes']:
        for p_ in m['primitives']:
            acc = js['accessors'][p_['attributes']['POSITION']]; mn = np.minimum(mn, acc['min']); mx_ = np.maximum(mx_, acc['max'])
    e = mx_ - mn; return max(.75, float(min(e[0], e[2]) / max(e[0], e[2])))
RATIO = {}


def box(o, x=None, z=None, yaw=None, grow=0.0):
    x = o['x'] if x is None else x; z = o['z'] if z is None else z; yaw = o['yaw'] if yaw is None else yaw
    cx, cy = px(x, z)
    if o['kind'] == 'circle' and o['radius'] > 0: L = Wd = 2 * o['radius']
    else: L, Wd = o['length'], o['width']
    if o['level'] not in SMALL:
        if o['prefabId'] not in RATIO: RATIO[o['prefabId']] = glb_ratio(o['prefabId'])
        Wd = Wd * RATIO[o['prefabId']]
    return cv2.boxPoints(((cx, cy), ((L + 2 * grow) * PPM, (Wd + 2 * grow) * PPM), float(yaw))).astype(np.int32)


taken = np.zeros((H, W), np.uint8)
for o in fixed: cv2.fillPoly(taken, [box(o)], 1)
for x, z in [(d['spawnX'], d['spawnZ'])] + list(zip(d['botX'], d['botZ'])):  # room to start in
    cx, cy = px(x, z); cv2.circle(taken, (int(cx), int(cy)), int(4 * PPM), 1, -1)


def fits(o, x, z, yaw, gap=.15):
    poly = box(o, x, z, yaw, gap)
    x0, y0 = poly.min(0); x1, y1 = poly.max(0) + 1
    if x0 < 0 or y0 < 0 or x1 > W or y1 > H: return False
    m = np.zeros((y1 - y0, x1 - x0), np.uint8); cv2.fillPoly(m, [poly - (x0, y0)], 1); sel = m > 0
    if taken[y0:y1, x0:x1][sel].any(): return False
    e = edge[y0:y1, x0:x1][sel]
    return e.min() >= 2.2   # off the edge wall


def edge_bands(objs):
    mx = edge.max(); h = np.zeros(5)
    for o in objs:
        cx, cy = px(o['x'], o['z']); h[min(4, int(edge[int(cy), int(cx)] / mx * 5))] += 1
    return (h / max(1, h.sum()) * 100).round().astype(int).tolist()


before = edge_bands(small)
# ------------------------------------------------------------------ weight: full in the middle, falling towards the edge
mx = edge.max()
wmap = np.clip(edge / (a.full * mx), 0, 1) ** a.power
wmap[edge < 2.5] = 0
ys, xs = np.nonzero(wmap > 0)
p = wmap[ys, xs]; p = p / p.sum()

by_model = {}
for o in small: by_model.setdefault(o['prefabId'], []).append(o)
# People (the level-1 kind in groups) first, then level 2, then the other level-1 kind: rarest first gets the best room.
order = sorted(by_model, key=lambda m: (len(by_model[m]), -by_model[m][0]['level']))
out, short = [], {}
for m in order:
    objs = by_model[m]; size = max(objs[0]['length'], objs[0]['width'])
    cluster, spread, gap = (4, 2.2, 3.0) if size >= 1.2 else (5, 2.0, 2.5)
    left = list(objs); centres = []
    pick = nrng.choice(len(xs), size=min(len(xs), 200000), p=p)
    for k in pick:
        if not left: break
        cx, cy = xs[k], ys[k]
        if any(abs(cx - q[0]) < gap * PPM and abs(cy - q[1]) < gap * PPM and math.dist((cx, cy), q) < gap * PPM for q in centres[-300:]): continue
        got = 0
        for _ in range(cluster * 4):
            if got >= cluster or not left: break
            ang = rng.uniform(0, 2 * math.pi); dd = rng.uniform(.2, 1) * spread * PPM
            qx, qy = cx + math.cos(ang) * dd, cy + math.sin(ang) * dd
            x, z = qx / PPM + xmin, qy / PPM + zmin; yaw = rng.uniform(0, 360)
            o = left[-1]
            if fits(o, x, z, yaw):
                n = dict(o, x=round(x, 2), z=round(z, 2), yaw=round(yaw, 1)); left.pop(); out.append(n)
                cv2.fillPoly(taken, [box(n)], 1); got += 1
        if got: centres.append((cx, cy))
    # Not all fitted in groups: one by one anywhere on the land with room, still by the weight.
    for k in nrng.choice(len(xs), size=min(len(xs), 200000), p=p):
        if not left: break
        x, z = xs[k] / PPM + xmin, ys[k] / PPM + zmin; yaw = rng.uniform(0, 360)
        if fits(left[-1], x, z, yaw, .1):
            n = dict(left.pop(), x=round(x, 2), z=round(z, 2), yaw=round(yaw, 1)); out.append(n); cv2.fillPoly(taken, [box(n)], 1)
    if left: short[m] = len(left); out += left   # kept where they were
after = edge_bands(out)
print(a.map, 'small levels', sorted(SMALL), {m: len(v) for m, v in by_model.items()})
print('  share by band edge->middle  before', before, ' after', after, ' land', edge_bands([]) if False else '')
if short: print('  SHORT (left where they were)', short)

# ------------------------------------------------------------------ check picture: before | after
def draw(objs):
    img = cv2.cvtColor((np.clip(edge / mx, 0, 1) * 120 + (land > 0) * 60).astype(np.uint8), cv2.COLOR_GRAY2BGR)
    for o in fixed: cv2.fillPoly(img, [box(o)], (90, 90, 160))
    col = {m: c for m, c in zip(order, [(0, 255, 255), (0, 200, 0), (255, 160, 0), (255, 0, 255)])}
    for o in objs: cv2.fillPoly(img, [box(o)], col[o['prefabId']])
    return cv2.flip(img, 0)
pic = np.hstack([draw(small), np.full((H, 8, 3), 255, np.uint8), draw(out)])
s = 1400 / pic.shape[1]
pic = cv2.resize(pic, None, fx=s, fy=s, interpolation=cv2.INTER_AREA)
if a.check_only:
    cv2.imwrite(a.check_only, pic)
else:
    cv2.imwrite(os.path.join(os.path.dirname(F), 'small_items_centre.png'), pic)
    keep = {id(o) for o in small}
    items = [o for o in d['items'] if id(o) not in keep] + out
    d['items'] = items
    json.dump(d, open(F, 'w', encoding='utf-8'), ensure_ascii=False)
    print('  written', F)
