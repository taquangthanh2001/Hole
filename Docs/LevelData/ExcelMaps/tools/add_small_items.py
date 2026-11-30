# -*- coding: utf-8 -*-
"""Adds N more of each item level 1.1 / 1.2 model (the models of the lowest item level) to a finished layout, spread
evenly over the whole island (asked 2026-11-30: "each item 50 more, spread evenly over the whole map"). Each new item
goes to the free spot, among a few random ones, farthest from the other new ones (blue noise over the free land:
the same density in the middle as at the edge, no clumps). Nothing else moves.

  python add_small_items.py map10_cong_vien_giai_tri [--count 50] [--check-only out.png]

Reads and writes Docs/LevelData/LayoutDemo/<map>/A_Natural/unity_level.json (+ add_small_items.png beside it).
"""
import argparse, glob, json, math, os, random, struct
import cv2, numpy as np

ap = argparse.ArgumentParser()
ap.add_argument('map')
ap.add_argument('--count', type=int, default=50)
ap.add_argument('--tries', type=int, default=8, help='random free spots weighed per new item')
ap.add_argument('--check-only', default='')
a = ap.parse_args()
F = f'Docs/LevelData/LayoutDemo/{a.map}/A_Natural/unity_level.json'
d = json.load(open(F, encoding='utf-8'))
rng = random.Random(20261130)

PPM = 4.0
tz, t0, t1 = np.array(d['tileZ']), np.array(d['tileX0']), np.array(d['tileX1'])
xmin, xmax = min(t0.min(), min(d['boundaryX'])) - 6, max(t1.max(), max(d['boundaryX'])) + 6
zmin, zmax = min(tz.min(), min(d['boundaryZ'])) - 6, max(tz.max(), max(d['boundaryZ'])) + 6
W, H = int((xmax - xmin) * PPM), int((zmax - zmin) * PPM)
def px(x, z): return (x - xmin) * PPM, (z - zmin) * PPM
land = np.zeros((H, W), np.uint8)
for z, x0, x1 in zip(tz, t0, t1):
    (ax, ay), (bx, by) = px(x0, z - 1.25), px(x1, z + 1.25)
    cv2.rectangle(land, (int(ax), int(ay)), (int(math.ceil(bx)), int(math.ceil(by))), 1, -1)
edge = cv2.distanceTransform(land, cv2.DIST_L2, 5) / PPM

wall = d['wallModel'] or None
isw = lambda o: o['prefabId'] == wall or o['prefabId'].startswith('wall_straight')
others = [o for o in d['items'] if not isw(o)]
LOW = min(o['level'] for o in others)
models = sorted({o['prefabId'] for o in others if o['level'] == LOW})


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
    if o['level'] != LOW:
        if o['prefabId'] not in RATIO: RATIO[o['prefabId']] = glb_ratio(o['prefabId'])
        Wd = Wd * RATIO[o['prefabId']]
    return cv2.boxPoints(((cx, cy), ((L + 2 * grow) * PPM, (Wd + 2 * grow) * PPM), float(yaw))).astype(np.int32)


taken = np.zeros((H, W), np.uint8)
for o in others: cv2.fillPoly(taken, [box(o)], 1)
for x, z in [(d['spawnX'], d['spawnZ'])] + list(zip(d['botX'], d['botZ'])):
    cx, cy = px(x, z); cv2.circle(taken, (int(cx), int(cy)), int(4 * PPM), 1, -1)


def fits(o, x, z, yaw, gap=.15):
    poly = box(o, x, z, yaw, gap)
    x0, y0 = poly.min(0); x1, y1 = poly.max(0) + 1
    if x0 < 0 or y0 < 0 or x1 > W or y1 > H: return False
    m = np.zeros((y1 - y0, x1 - x0), np.uint8); cv2.fillPoly(m, [poly - (x0, y0)], 1); sel = m > 0
    if taken[y0:y1, x0:x1][sel].any(): return False
    return edge[y0:y1, x0:x1][sel].min() >= 2.2


ys, xs = np.nonzero(edge >= 2.5)
low_pts = [(o['x'], o['z']) for o in others if o['level'] == LOW]
added = []
for k in range(a.count * len(models)):
    m = models[k % len(models)]   # alternate the two models
    tmpl = next(o for o in others if o['prefabId'] == m)
    pts = np.array([(o["x"], o["z"]) for o in added])   # spaced among the new ones only: even over the land
    best = None
    for _ in range(a.tries * 20):
        i = rng.randrange(len(xs)); x, z = xs[i] / PPM + xmin, ys[i] / PPM + zmin; yaw = rng.uniform(0, 360)
        if not fits(tmpl, x, z, yaw): continue
        dist = float(np.min(np.hypot(pts[:, 0] - x, pts[:, 1] - z))) if len(pts) else 1e9
        if best is None or dist > best[0]: best = (dist, x, z, yaw)
        if (_ + 1) >= a.tries and best: break
    if not best: print('  no room for', m); continue
    _, x, z, yaw = best
    n = dict(tmpl, x=round(x, 2), z=round(z, 2), yaw=round(yaw, 1), route=False)
    added.append(n); low_pts.append((n['x'], n['z'])); cv2.fillPoly(taken, [box(n)], 1)
print(a.map, 'level', LOW, 'models', models, 'added', {m: sum(o['prefabId'] == m for o in added) for m in models})

img = cv2.cvtColor(((land > 0) * 90 + np.clip(edge / edge.max(), 0, 1) * 60).astype(np.uint8), cv2.COLOR_GRAY2BGR)
for o in others: cv2.fillPoly(img, [box(o)], (0, 200, 0) if o['level'] == LOW else (90, 90, 160))
for o in added: cv2.fillPoly(img, [box(o, grow=.3)], (0, 0, 255))
img = cv2.flip(img, 0); s = 900 / img.shape[1]
img = cv2.resize(img, None, fx=s, fy=s, interpolation=cv2.INTER_AREA)
if a.check_only:
    cv2.imwrite(a.check_only, img)
else:
    cv2.imwrite(os.path.join(os.path.dirname(F), 'add_small_items.png'), img)
    d['items'] = d['items'] + added
    json.dump(d, open(F, 'w', encoding='utf-8'), ensure_ascii=False)
    print('  written', F)
