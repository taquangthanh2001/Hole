# -*- coding: utf-8 -*-
"""Layout of any map built from models, with no hand-made rules: counts, levels and sizes come from the Excel file,
model proportions from the .glb files, and the ground is split into zones by colour (the walkway network, the blocks
it leaves, the shore band). Items are placed by level, as README_MapFromModels.md asks:
  L8 in the middle of the roomiest blocks, L7 in rows in the blocks next to them, L6 in rows in the next blocks
  (dense blocks round the landmarks), L5 in rows in the remaining blocks, L4 and L3 in groups along the shore band
  and the walkway edges, L1-L2 in small clusters everywhere else. Nothing on the walkway but small things.
Writes LayoutDemo/<map>/A_Natural/unity_level.json + layout_on_ground.png, as layout_zones.py.

  python layout_auto.py map03_dao_nui_lua [--walk <cluster>]   (--walk: force which colour cluster is the walkway)
"""
import argparse, glob, json, math, os, random, struct, sys
from collections import Counter
import cv2, numpy as np
import openpyxl

ap = argparse.ArgumentParser(); ap.add_argument('map'); ap.add_argument('--walk', type=int, default=-1); ap.add_argument('--k', type=int, default=5); ap.add_argument('--out', default='')
ap.add_argument('--block-rgb', default='', help='r,g,b of the blocks colour (the nearest colour cluster is the blocks)')
ap.add_argument('--edge', type=float, default=5, help='blocks start this many metres from the shore')
ap.add_argument('--block-at', default='', help='x,y of a picture pixel inside a block: blocks are that colour, the rest is walkway')
args = ap.parse_args()
MAP = args.map
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import level_config as lc
CFG = lc.load(MAP); NN, TAG, BASE = CFG['nn'], CFG['tag'], CFG['base']
OUT = args.out or f'Docs/LevelData/LayoutDemo/{MAP}/A_Natural'
rng = random.Random(20261110 + int(NN) + (500 if CFG['suffix'] else 0))

# ------------------------------------------------------------------ Excel and models
def glb_ratio(path):
    raw = open(path, 'rb').read(); n_ = struct.unpack_from('<I', raw, 12)[0]; js = json.loads(raw[20:20 + n_])
    mn = np.array([1e9] * 3); mx = -mn
    for m in js['meshes']:
        for p in m['primitives']:
            a = js['accessors'][p['attributes']['POSITION']]; mn = np.minimum(mn, a['min']); mx = np.maximum(mx, a['max'])
    e = mx - mn; return float(min(e[0], e[2]) / max(e[0], e[2]))
# Counts, levels and sizes from the Excel (level_config.py). Placing works by tier (rank of the level, 1..8); the json
# gets the real level (the hole size that eats it). PEOPLE: the second kind of level 1 (1.2), placed in small groups.
SHOWN = lc.shown_sizes(CFG['items'])
ITEMS, BY_LEVEL, REAL, PEOPLE = {}, {}, {}, []
for it in CFG['items']:
    name, tier = it['name'], it['tier']
    f = glob.glob(f'Assets/Art/{BASE}/items/L*_{name}.glb') or glob.glob(f'Assets/Art/{BASE}/items/parts/{name}_body.glb')
    ratio = glb_ratio(f[0]) if f else 1.0
    if tier == 7: ratio = max(ratio, .75)
    typ = 'Nhà' if it['type'] in ('Nhà', 'Công trình') else it['type']
    ITEMS[name] = (it['count'], tier, round(SHOWN[name], 2), round(ratio, 2), typ); REAL[name] = it['level']
    if it['extra']: PEOPLE.append(name)
    else: BY_LEVEL[tier] = name
cfg = dict(mapId=CFG['map_id'], theme=CFG['theme'], scene=CFG['scene'], time=CFG['time'], bots=CFG['bots'], skill=CFG['skill'], coins=CFG['coins'],
           wall=f'wall_straight_{NN}', ground=f'background_no_wall_{TAG}', wall_height=5.0)
print(MAP, {n: v[:3] for n, v in ITEMS.items()})

# ------------------------------------------------------------------ ground and zones
im = cv2.imread('Temp/ground_top.png'); H, W = im.shape[:2]
shot = json.load(open('Temp/ground_top.json'))
map_w, map_d = shot['metresX'], shot['metresZ']; mpp = map_w / W
land = cv2.imread('Temp/ground_land.png', 0) > 0
edge_far = cv2.distanceTransform(land.astype(np.uint8), cv2.DIST_L2, 5)
def world(px, py):
    x = (px / W - .5) * map_w; z = (.5 - py / H) * map_d
    return -x, -z
def opened(m, k): return cv2.morphologyEx(m.astype(np.uint8), cv2.MORPH_OPEN, np.ones((k, k), np.uint8))
def inner(mask, metres): return cv2.erode(mask.astype(np.uint8), np.ones((int(2 * metres / mpp) | 1,) * 2, np.uint8)) > 0

# Colour clusters of the land (Lab, blurred so patterns and seams do not split a surface).
lab_img = cv2.cvtColor(cv2.GaussianBlur(im, (0, 0), 3), cv2.COLOR_BGR2LAB).astype(np.float32)
small = cv2.resize(lab_img, (512, 512), interpolation=cv2.INTER_AREA); sland = cv2.resize(land.astype(np.uint8), (512, 512), interpolation=cv2.INTER_NEAREST) > 0
_, lb, centres = cv2.kmeans(small[sland].reshape(-1, 3), args.k, None, (cv2.TERM_CRITERIA_EPS + cv2.TERM_CRITERIA_MAX_ITER, 50, .5), 5, cv2.KMEANS_PP_CENTERS)
d = np.stack([np.linalg.norm(lab_img - c, axis=2) for c in centres], 0)
cluster = np.where(land, d.argmin(0), -1)
# The walkway: the cluster whose biggest connected piece reaches widest across the island while being thin
# (a network of paths), measured as its skeleton-free score area / (mean width^2).
best, walk = -1, None
for k in range(args.k):
    m = opened(cluster == k, 5); n, lab, st, _ = cv2.connectedComponentsWithStats(m)
    if n < 2: continue
    i = 1 + int(np.argmax(st[1:, 4])); piece = lab == i
    width = 2 * float(cv2.distanceTransform(piece.astype(np.uint8), cv2.DIST_L2, 5)[piece].mean())
    span = st[i][2] * st[i][3] / (W * H)
    score = span * st[i][4] / max(width, 1) ** 2 / 1e3
    print(f'  cluster {k}: lab {centres[k].astype(int)}, piece {st[i][4] * mpp * mpp:.0f} m2, width {width * mpp:.1f} m, span {span:.2f}, score {score:.1f}')
    if (args.walk < 0 and score > best) or args.walk == k: best, walk = score, piece
walk = cv2.morphologyEx(walk.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((7, 7), np.uint8)) > 0
if args.block_rgb:
    rgbv = np.uint8([[list(map(int, args.block_rgb.split(',')))[::-1]]])
    want = cv2.cvtColor(rgbv, cv2.COLOR_BGR2LAB).astype(np.float32)[0, 0]
    bk = int(np.argmin([np.linalg.norm(c - want) for c in centres])); args.block_at = '0,0'
    by, bx = np.argwhere(cluster == bk)[0]
elif args.block_at:
    bx, by = map(int, args.block_at.split(','))
    bk = cluster[by, bx]
if args.block_at:
    blk = opened(cluster == bk, 7) > 0
    walk = land & ~cv2.dilate(blk.astype(np.uint8), np.ones((5, 5), np.uint8)).astype(bool)
    print(f'  blocks: cluster {bk} at {bx},{by}, lab {centres[bk].astype(int)}')
shore = land & (edge_far * mpp < 9) & ~walk
blocks_m = (blk if args.block_at else land & ~cv2.dilate(walk.astype(np.uint8), np.ones((5, 5), np.uint8)).astype(bool)) & (edge_far * mpp >= args.edge)
n, lab, st, cen = cv2.connectedComponentsWithStats(opened(blocks_m, 9))
lots = []
for i in range(1, n):
    if st[i][4] * mpp * mpp < 120: continue
    cs_, _ = cv2.findContours((lab == i).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_SIMPLE)
    full = np.zeros((H, W), np.uint8); cv2.drawContours(full, [max(cs_, key=cv2.contourArea)], -1, 1, -1)
    ys, xs = np.nonzero(full)
    (cx, cy), (w, h), ang = cv2.minAreaRect(np.stack([xs, ys], 1).astype(np.float32))
    if w < h: w, h, ang = h, w, ang + 90
    lots.append(dict(cx=cx, cy=cy, w=w, h=h, ang=ang, area=full.sum() * mpp * mpp, mask=full > 0))
print(f'{MAP}: {mpp:.3f} m/px, {len(lots)} blocks ({sum(l["area"] for l in lots):.0f} m2), walkway {walk.sum() * mpp * mpp:.0f} m2, shore {shore.sum() * mpp * mpp:.0f} m2')
# ZONES_OUT=<file.npz>: only write the zones (for layout_park.py and other themed layouts) and stop.
if os.environ.get('ZONES_OUT'):
    np.savez_compressed(os.environ['ZONES_OUT'], land=land, walk=walk, shore=shore, edge_far=edge_far, mpp=mpp, map_w=map_w, map_d=map_d,
                        lots=np.array([[l['cx'], l['cy'], l['w'], l['h'], l['ang'], l['area']] for l in lots]), lot_masks=np.stack([l['mask'] for l in lots]))
    print('zones written', os.environ['ZONES_OUT']); sys.exit(0)

# ------------------------------------------------------------------ placing
placed = []
taken = np.zeros((H, W), np.uint8)
def footprint(px, py, model, yaw, grow=0.0):
    count, lvl, size, ratio, _ = ITEMS[model] if model in ITEMS else (0, 1, 1, 1, '')
    L = size / mpp + 2 * grow; Wd = size * ratio / mpp + 2 * grow
    return cv2.boxPoints(((float(px), float(py)), (float(L), float(Wd)), -float(yaw))).astype(np.int32)
def fits(px, py, model, yaw, area=None, gap=.4):
    px, py, yaw = float(px), float(py), float(yaw)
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


# 1) L8: the most square, roomiest blocks, one in the middle of each.
L = BY_LEVEL
def squareness(l): return l['area'] * min(l['w'], l['h']) / max(l['w'], l['h'])
def near(l, others): return min(math.dist((l['cx'], l['cy']), (o['cx'], o['cy'])) for o in others) if others else 0
def pitch(name, gap_m):
    c, lvl, size, ratio, _ = ITEMS[name]; return size / mpp + gap_m / mpp, size * ratio / mpp + gap_m / mpp
landmarks = []
for l in sorted(lots, key=lambda l: -squareness(l)):
    if count(L[8]) >= ITEMS[L[8]][0]: break
    if grid_in(l, l['ang'], L[8], 1, 1, l['cx'], l['cy'], 1, inner(l['mask'], .8)): landmarks.append(l)
# 2) L7 then 3) L6: rows filling the blocks nearest the landmarks, so each landmark stands in a dense block.
for lvl, per_block, gap in ((7, 6, 1.2), (6, 12, 1.0)):
    per_block = max(per_block, math.ceil(ITEMS[L[lvl]][0] / max(1, len(lots))) + 2)
    pl, pw = pitch(L[lvl], gap)
    for l in sorted(lots, key=lambda l: near(l, landmarks)):
        if count(L[lvl]) >= ITEMS[L[lvl]][0]: break
        grid_in(l, l['ang'], L[lvl], pl, pw, l['cx'], l['cy'], per_block, inner(l['mask'], .6))
# 4) L5: rows in the blocks left, spread over all of them; then along the shore.
pl, pw = pitch(L[5], .8)
free_lots = sorted(lots, key=lambda l: -l['area'])
per = ITEMS[L[5]][0] // max(1, len(free_lots)) + 2
for rnd in range(2):
    for l in free_lots:
        if count(L[5]) >= ITEMS[L[5]][0]: break
        grid_in(l, l['ang'], L[5], pl, pw, l['cx'], l['cy'], per if rnd == 0 else 99, inner(l['mask'], .5))

# Shore band's middle line, for rows along the shore.
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from road_graph import thin
band = cv2.morphologyEx((shore & (edge_far * mpp > 3)).astype(np.uint8), cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8))
ys, xs = np.nonzero(thin(band)); spine = np.stack([xs, ys], 1).astype(float)
def along(px, py):
    nb = spine[np.hypot(spine[:, 0] - px, spine[:, 1] - py) < 40]
    if len(nb) < 4: return 0.0
    v = np.linalg.svd(nb - nb.mean(0))[2][0]; return math.degrees(math.atan2(v[1], v[0]))
order = list(range(len(spine))); rng.shuffle(order)
def rows_along(model, group, step_m, side_m):
    c = ITEMS[model][0]; marks = []
    for k in order:
        if count(model) >= c: break
        px, py = spine[k]
        if any(math.dist((px, py), m) * mpp < step_m for m in marks): continue
        a = along(px, py); ar = math.radians(a); got = 0
        for g in range(group):
            off = (g - (group - 1) / 2) * side_m / mpp
            qx, qy = px + math.cos(ar) * off, py + math.sin(ar) * off
            if count(model) < c and fits(qx, qy, model, a + 90, None, .25): put(qx, qy, model, a + 90); got += 1
        if got: marks.append((px, py))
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
            a = rng.uniform(0, 2 * math.pi); dd = rng.uniform(.2, 1) * spread_m / mpp
            qx, qy = cx_ + math.cos(a) * dd, cy_ + math.sin(a) * dd; yaw = rng.uniform(0, 360)
            if 0 <= qx < W and 0 <= qy < H and area[int(qy), int(qx)] and fits(qx, qy, model, yaw, None, .15): put(qx, qy, model, yaw); got += 1
        if got: centres.append((cx_, cy_))
blocks_all = np.zeros((H, W), bool)
for l in lots: blocks_all |= l['mask']
walk_edge = walk & ~inner(walk, max(2.5, ITEMS[L[3]][2]))
# Fill the gaps first (2026-11-12, maps looked empty): every empty 10 m cell of the land gets a small group, taking
# turns among L4, L3, L2, L1 and the people, up to FILL_SHARE of each kind; the rest go to the shore and walkways below.
FILL_SHARE = float(os.environ.get('FILL_SHARE', '.45'))
# CENTER_SMALL=1 (Sheet-5 test level): level 1.1, 1.2 and 2 crowd the middle of the island, fewer towards the edge
# (scatter_centre below); the gap fill then leaves them out.
CENTER_SMALL = os.environ.get('CENTER_SMALL') == '1'
def scatter_centre(model, cluster, spread_m, min_gap_m, power=2.0):
    """Small clusters with their centres drawn with a weight growing with the distance from the shore."""
    c = ITEMS[model][0]
    ys, xs = np.nonzero(land & (edge_far * mpp > 2.5))
    w = (edge_far[ys, xs] * mpp) ** power; w = w / w.sum()
    pick = np.random.default_rng(rng.randrange(1 << 30)).choice(len(xs), size=min(len(xs), 60000), p=w)
    centres = []
    for k in pick:
        if count(model) >= c: break
        cx_, cy_ = xs[k], ys[k]
        if any(math.dist((cx_, cy_), m) * mpp < min_gap_m for m in centres[-400:]): continue
        got = 0
        for _ in range(cluster * 4):
            if got >= cluster or count(model) >= c: break
            a = rng.uniform(0, 2 * math.pi); dd = rng.uniform(.2, 1) * spread_m / mpp
            qx, qy = cx_ + math.cos(a) * dd, cy_ + math.sin(a) * dd; yaw = rng.uniform(0, 360)
            if 0 <= qx < W and 0 <= qy < H and land[int(qy), int(qx)] and fits(qx, qy, model, yaw, None, .15): put(qx, qy, model, yaw); got += 1
        if got: centres.append((cx_, cy_))
def fill_gaps():
    kinds = [L[t] for t in (4, 3, 2, 1) if t in L] + PEOPLE
    if CENTER_SMALL: kinds = [L[t] for t in (4, 3) if t in L]
    quota = {m: int(ITEMS[m][0] * FILL_SHARE) for m in kinds}
    got = {m: 0 for m in kinds}
    cell = int(10 / mpp); ok = land & (edge_far * mpp > 3)
    cells = [(x, y) for y in range(cell // 2, H, cell) for x in range(cell // 2, W, cell)
             if ok[y, x] and taken[max(0, y - cell // 2):y + cell // 2, max(0, x - cell // 2):x + cell // 2].mean() < .05]
    rng.shuffle(cells)
    for cx_, cy_ in cells:
        left = [m for m in kinds if got[m] < quota[m] and count(m) < ITEMS[m][0]]
        if not left: break
        m = max(left, key=lambda k: (quota[k] - got[k]) / max(1, quota[k]))
        n = 3 if ITEMS[m][1] <= 2 else 2
        for _ in range(n * 5):
            if n <= 0 or count(m) >= ITEMS[m][0]: break
            a = rng.uniform(0, 2 * math.pi); dd = rng.uniform(0, 3.5) / mpp
            qx, qy = cx_ + math.cos(a) * dd, cy_ + math.sin(a) * dd; yaw = rng.uniform(0, 360)
            if 0 <= qx < W and 0 <= qy < H and fits(qx, qy, m, yaw, None, .2): put(qx, qy, m, yaw); got[m] += 1; n -= 1
    print('gap fill', {m: got[m] for m in kinds}, 'in', len(cells), 'empty cells')
def place_big_leftovers():
    for lvl in (8, 7, 6, 5):
        pl, pw = pitch(L[lvl], .8)
        for l in sorted(lots, key=lambda l: -l['area']):
            if count(L[lvl]) >= ITEMS[L[lvl]][0]: break
            grid_in(l, l['ang'], L[lvl], pl, pw, l['cx'], l['cy'], 999, inner(l['mask'], .3))
        if count(L[lvl]) < ITEMS[L[lvl]][0]:
            ys, xs = np.nonzero(land & (edge_far * mpp > 4)); idx = list(range(len(xs))); rng.shuffle(idx)
            for k in idx[:40000]:
                if count(L[lvl]) >= ITEMS[L[lvl]][0]: break
                px, py = xs[k], ys[k]
                a = min(lots, key=lambda l: math.dist((px, py), (l['cx'], l['cy'])))['ang'] if lots else 0
                if fits(px, py, L[lvl], -a, None, .5): put(px, py, L[lvl], -a)
# Big things first take what room is left, then the gaps get the small things.
place_big_leftovers()
if FILL_SHARE > 0: fill_gaps()
# L5 left over: along the shore. 5) L4 and 6) L3: groups along the shore, then the blocks and walkway edges.
rows_along(L[5], 2, 12, ITEMS[L[5]][2] * ITEMS[L[5]][3] + 1)
rows_along(L[4], 4, 9, ITEMS[L[4]][2] * ITEMS[L[4]][3] + .8)
rows_along(L[3], 3, 7, ITEMS[L[3]][2] * ITEMS[L[3]][3] + .8)
for lvl, cl, spread, gap in ((5, 2, 5, 9), (4, 3, 4, 8), (3, 2, 3, 6)):
    scatter(L[lvl], blocks_all | walk_edge | shore, cl, spread, gap)
# 7) L2 and L1: small clusters on the walkway and the shore, then anywhere.
if CENTER_SMALL:
    for pp in PEOPLE: scatter_centre(pp, 4, 2.2, 3)   # people still stand in groups of 3-4
    scatter_centre(L[2], 4, 2.5, 3)
    scatter_centre(L[1], 5, 2.0, 2.5)
else:
    for pp in PEOPLE: scatter(pp, (shore | walk_edge | blocks_all) & ~walk, 4, 2.2, 6)   # people stand in groups of 3-4
    scatter(L[2], walk | shore, 4, 2.5, 7)
    scatter(L[1], shore | walk, 5, 2.0, 5)
scatter(L[2], land, 3, 2.5, 5)
scatter(L[1], land, 3, 2.0, 4)
# Big things left over: rows in any block with room, then on the walkway aligned to the nearest block (never at a slant).
place_big_leftovers()
for pp in PEOPLE: scatter(pp, land, 3, 2.2, 4)
for lvl in range(4, 0, -1): scatter(L[lvl], land, 1, 1, 0)      # last resort for small things: anywhere it fits
for pp in PEOPLE: scatter(pp, land, 1, 1, 0)

cnt = Counter(p['model'] for p in placed)
print('placed', dict(cnt))
short = {m: ITEMS[m][0] - cnt.get(m, 0) for m in ITEMS if cnt.get(m, 0) < ITEMS[m][0]}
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
    loops, seen = [], set()
    for start in adj:
        if start in seen: continue
        loop, prev, cur = [start], None, start
        while True:
            nxt = [q for q in adj[cur] if q != prev]; prev, cur = cur, nxt[0]
            if cur == start: break
            loop.append(cur)
        seen.update(loop); loops.append(loop)
    uvof = {}
    for i in range(len(P)): uvof.setdefault(key(i), UV[i])
    out = []
    for loop in loops:
        uv = np.array([uvof[q] for q in loop]); out.append(np.c_[W * (1 - uv[:, 0]), H * (1 - uv[:, 1])])
    return out
# Wall along every edge loop of the ground model: the outline and a ring island's lake shore.
walls = []
for out_ in mesh_outline_px():
  if len(out_) < 8: continue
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
    items.append(dict(id=f'item_{n_:05d}', prefabId=p['model'], type=typ, level=REAL[p['model']], x=p['x'], z=p['z'], yaw=p['yaw'], kind='rect', radius=0.0,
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
