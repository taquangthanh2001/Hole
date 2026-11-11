# -*- coding: utf-8 -*-
"""Sharp ground for any map (Maps 2-9; Map 1 has its own ground_tiles.py tuned to its roads and lots).

The ground model carries one 2048 picture of the whole island (about 6-10 pixels a metre): blurry up close. Here the
picture is split into its flat colour areas (sand, grass, paths, paving, pools...) and thin drawn lines, each redrawn
as if with a template (wobble smoothed, straight runs exactly straight, corners rounded) and stored as a signed
distance map, so edges stay crisp at any zoom. The shader "Hole/Ground Surfaces" puts them back together, with a
small world-space detail tile (soft grain, or pavers where the picture shows paving) on each area.

  python ground_tiles_auto.py map02_beach_resort [--k 9] [--merge 11]

Reads  the picture embedded in Assets/Art/<map>/background/background_no_wall_<nn>.glb (the texture as the model uses it)
Writes Assets/Art/<map>/background/GroundTiles/
         surfaces_sdf_a.png  surfaces 1-4 (R, G, B, A), surfaces_sdf_b.png  surfaces 5-7 (R, G, B); 0.5 = edge
         tile_grain.png, tile_pavers.png  detail tiles (grey around 0.5)
         surfaces.json       per surface, in drawing order: colour, kind (area / line), detail type and strength
       Assets/Art/<map>/background/Source~/ground_tiles_check.png  the picture next to its redrawing
Surface 0 (the largest area) is the base and needs no distance map.
"""
import argparse, glob, json, os, struct, sys
import cv2, numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

ap = argparse.ArgumentParser()
ap.add_argument('map')
ap.add_argument('--k', type=int, default=9, help='colour clusters before merging')
ap.add_argument('--merge', type=float, default=11.0, help='Lab distance under which two clusters are one surface')
ap.add_argument('--min-area', type=int, default=180, help='areas smaller than this (picture pixels) join their neighbours')
args = ap.parse_args()

M = args.map
ART = f'Assets/Art/{M}/background'
OUT = f'{ART}/GroundTiles'
UP = 4                 # masks are drawn at 4x the picture, then the distance is brought back down
RANGE = 8.0            # picture pixels covered by 0..1 of a distance channel each side of an edge
MAX_SURFACES = 8       # base + 7 distance channels
os.makedirs(OUT, exist_ok=True)
os.makedirs(f'{ART}/Source~', exist_ok=True)

# ------------------------------------------------------------------ the picture, exactly as the model's texture
glb = sorted(glob.glob(f'{ART}/background_no_wall*.glb'))[0]
data = open(glb, 'rb').read()
jlen = struct.unpack('<I', data[12:16])[0]
gj = json.loads(data[20:20 + jlen])
bin_start = 20 + jlen + 8
view = gj['bufferViews'][gj['images'][0]['bufferView']]
png = data[bin_start + view.get('byteOffset', 0): bin_start + view.get('byteOffset', 0) + view['byteLength']]
im = cv2.imdecode(np.frombuffer(png, np.uint8), cv2.IMREAD_COLOR)
Hh, Ww = im.shape[:2]
print(M, 'ground picture', Ww, 'x', Hh, 'from', os.path.basename(glb))

# Land: everything but the flat sea blue around the island (same rule as make_ground_glb.py).
b, g, r = [im[..., i].astype(int) for i in range(3)]
water = (b > 180) & (r < 90) & (g > 80) & (g < 190) & (b - r > 120)
land = (~water).astype(np.uint8)
land = cv2.morphologyEx(land, cv2.MORPH_OPEN, np.ones((9, 9), np.uint8))
n, lab, st, _ = cv2.connectedComponentsWithStats(land)
land = (lab == 1 + int(np.argmax(st[1:, 4]))).astype(np.uint8)
land = cv2.morphologyEx(land, cv2.MORPH_CLOSE, np.ones((15, 15), np.uint8)) > 0

# ------------------------------------------------------------------ colour areas
# Paver hatching and grain are smoothed away first (the detail tile brings them back evenly); thin lines survive
# a small median, so they are found on the lightly smoothed picture.
soft = cv2.bilateralFilter(cv2.medianBlur(im, 5), 9, 40, 9)
lab_img = cv2.cvtColor(soft, cv2.COLOR_BGR2LAB).astype(np.float32)
px = lab_img[land]
rng = np.random.default_rng(3)
sample = px[rng.choice(len(px), min(len(px), 120000), replace=False)]
crit = (cv2.TERM_CRITERIA_EPS + cv2.TERM_CRITERIA_MAX_ITER, 60, 0.5)
_, _, centers = cv2.kmeans(sample, args.k, None, crit, 4, cv2.KMEANS_PP_CENTERS)

# Merge clusters closer than --merge (one surface drawn in two shades by the picture's lighting).
groups = list(range(len(centers)))
def find(i):
    while groups[i] != i: i = groups[i]
    return i
for i in range(len(centers)):
    for j in range(i + 1, len(centers)):
        if np.linalg.norm(centers[i] - centers[j]) < args.merge: groups[find(j)] = find(i)
roots = sorted({find(i) for i in range(len(centers))})
merged = np.array([np.mean([centers[i] for i in range(len(centers)) if find(i) == r_], 0) for r_ in roots], np.float32)

d = np.linalg.norm(lab_img[..., None, :] - merged[None, None], axis=-1)
label = np.where(land, d.argmin(-1), -1).astype(np.int32)
K = len(merged)

# Thin lines (outlines drawn round lots and beds) are told apart from areas by their width.
def width_of(mask):
    dt = cv2.distanceTransform(mask.astype(np.uint8), cv2.DIST_L2, 5)
    inner = dt[dt > 0]
    return float(np.percentile(inner, 90)) * 2 if inner.size else 0
kinds = []
for k in range(K):
    m = label == k
    kinds.append('line' if m.sum() > 0 and width_of(m) < 7 else 'area')

# Areas by majority (a pixel takes what most of its neighbourhood is), lines do not vote.
area_ids = [k for k in range(K) if kinds[k] == 'area']
votes = np.stack([cv2.GaussianBlur((label == k).astype(np.float32), (0, 0), 3.0) for k in area_ids], 0)
alabel = np.where(land, np.array(area_ids)[votes.argmax(0)], -1)
# Too small to be real (a stain, a shading blot): taken by the nearest kept area.
for _ in range(2):
    small = np.zeros(alabel.shape, bool)
    for k in area_ids:
        n_, lab_, st_, _ = cv2.connectedComponentsWithStats((alabel == k).astype(np.uint8), connectivity=4)
        bad = np.zeros(n_, bool); bad[1:] = st_[1:, 4] < args.min_area
        small |= bad[lab_]
    dist = np.stack([cv2.distanceTransform(((alabel != k) | small).astype(np.uint8), cv2.DIST_L2, 5) for k in area_ids], 0)
    alabel = np.where(small & land, np.array(area_ids)[dist.argmin(0)], alabel)
votes = np.stack([cv2.GaussianBlur((alabel == k).astype(np.float32), (0, 0), 2.0) for k in area_ids], 0)
alabel = np.where(land, np.array(area_ids)[votes.argmax(0)], -1)

# ------------------------------------------------------------------ redraw as with a template (as ground_tiles.py)
STRAIGHT_EPS = 2.5     # picture pixels a run may stray from a straight line and still be drawn as one
MIN_STRAIGHT = 18      # picture pixels: shorter runs are part of a curve

def straighten(c):
    if len(c) < 8: return c
    ap_ = cv2.approxPolyDP(c.reshape(-1, 1, 2), STRAIGHT_EPS, True)[:, 0, :]
    idx = sorted({int(np.argmin(((c - q) ** 2).sum(1))) for q in ap_})
    if len(idx) < 3: return c
    out = []
    for k in range(len(idx)):
        i0, i1 = idx[k], idx[(k + 1) % len(idx)]
        run = c[i0:i1 + 1] if i1 > i0 else np.vstack([c[i0:], c[:i1 + 1]])
        if np.linalg.norm(c[i1] - c[i0]) >= MIN_STRAIGHT: out.append(c[i0:i0 + 1])
        else: out.append(run[:-1])
    return np.vstack(out).astype(np.float32)

def areas_big(mask, sigma=6.0):
    cs, hier = cv2.findContours(mask.astype(np.uint8), cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE)
    mh, mw = mask.shape
    out = np.zeros((mh * UP, mw * UP), np.uint8)
    if hier is None: return out > 0
    k = int(3 * sigma); gk = np.exp(-.5 * (np.arange(-k, k + 1) / sigma) ** 2); gk /= gk.sum()
    smooth = []
    for c in cs:
        c = c[:, 0, :].astype(np.float32)
        if len(c) > 2 * k + 2:
            pad = np.vstack([c[-k:], c, c[:k]])
            c = np.stack([np.convolve(pad[:, i], gk, 'valid') for i in range(2)], 1).astype(np.float32)
        c = straighten(c)
        smooth.append(np.round((c + .5) * UP - .5).astype(np.int32))
    for i, h_ in enumerate(hier[0]):
        if h_[3] >= 0: continue
        x, y, w, h = cv2.boundingRect(smooth[i])
        tmp = np.zeros((h + 2, w + 2), np.uint8); off = np.array([x - 1, y - 1])
        cv2.fillPoly(tmp, [smooth[i] - off], 1)
        j = h_[2]
        while j >= 0:
            cv2.fillPoly(tmp, [smooth[j] - off], 0); j = hier[0][j][0]
        x0, y0 = max(0, x - 1), max(0, y - 1)
        sub = tmp[y0 - (y - 1):, x0 - (x - 1):][:out.shape[0] - y0, :out.shape[1] - x0]
        out[y0:y0 + sub.shape[0], x0:x0 + sub.shape[1]] |= sub
    return out > 0

def fillet(big, r_px):
    kk = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (int(2 * r_px * UP) | 1,) * 2)
    m = cv2.morphologyEx(big.astype(np.uint8), cv2.MORPH_CLOSE, kk)
    return cv2.morphologyEx(m, cv2.MORPH_OPEN, kk) > 0

def lines_big(mask):
    """Drawn lines as strokes of one even width along their middle line (straight runs exactly straight)."""
    from road_graph import thin
    m = mask.astype(np.uint8)
    sk = thin(m)
    width = 2 * np.median(cv2.distanceTransform(m, cv2.DIST_L2, 5)[sk > 0]) if sk.any() else 2
    wpx = max(2, int(round(width * UP)))
    out = np.zeros((Hh * UP, Ww * UP), np.uint8)
    segs = cv2.HoughLinesP((sk * 255).astype(np.uint8), 1, np.pi / 360, threshold=6, minLineLength=8, maxLineGap=3)
    if segs is not None:
        for x0, y0, x1, y1 in segs.reshape(-1, 4).astype(float):
            if abs(x1 - x0) <= 1.5 and abs(y1 - y0) > 4: x0 = x1 = (x0 + x1) / 2
            if abs(y1 - y0) <= 1.5 and abs(x1 - x0) > 4: y0 = y1 = (y0 + y1) / 2
            cv2.line(out, (int((x0 + .5) * UP), int((y0 + .5) * UP)), (int((x1 + .5) * UP), int((y1 + .5) * UP)), 1, wpx)
    ys, xs = np.nonzero(sk)
    dots = np.zeros_like(out); dots[(ys * UP + UP // 2), (xs * UP + UP // 2)] = 1
    out |= cv2.dilate(dots, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (wpx | 1, wpx | 1)))
    return out > 0, float(width)

def sdf(big):
    inside = big.astype(np.uint8)
    dd = (cv2.distanceTransform(inside, cv2.DIST_L2, 5) - cv2.distanceTransform(1 - inside, cv2.DIST_L2, 5)) / UP
    dd = cv2.resize(dd, (Ww, Hh), interpolation=cv2.INTER_AREA)
    return np.clip(.5 + dd / (2 * RANGE), 0, 1)

# ------------------------------------------------------------------ surfaces in drawing order
def bgr_of(mask):
    """Median colour of a surface's own pixels (away from its edges), from the unsmoothed picture."""
    inner = cv2.erode(mask.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0
    if inner.sum() < 30: inner = mask
    return np.median(im[inner], axis=0)

def paver_strength(mask):
    """How much hatching/grain the picture shows inside the area (0 = flat colour)."""
    inner = cv2.erode(mask.astype(np.uint8), np.ones((9, 9), np.uint8)) > 0
    if inner.sum() < 200: return 0.0
    gray = cv2.cvtColor(im, cv2.COLOR_BGR2GRAY).astype(np.float32)
    hp = gray - cv2.GaussianBlur(gray, (0, 0), 3)
    return float(np.std(hp[inner]))

areas = sorted([k for k in area_ids if (alabel == k).any()], key=lambda k: -(alabel == k).sum())
lines = [k for k in range(K) if kinds[k] == 'line' and (label == k).sum() > 150]
# A soft drawn rim lands in two or three clusters (its bright middle, its paler sides): one line of one colour.
line_groups = []
for k in sorted(lines, key=lambda k: -(label == k).sum()):
    for grp in line_groups:
        if np.linalg.norm(merged[k] - merged[grp[0]]) < 24: grp.append(k); break
    else: line_groups.append([k])
lines = [tuple(g_) for g_ in line_groups]
order = [('area', k) for k in areas] + [('line', k) for k in lines]
if len(order) > MAX_SURFACES:
    # Keep the base, the biggest areas and the longest lines; the rest fold into the base.
    keep_lines = sorted(lines, key=lambda k: -np.isin(label, k).sum())[:2]
    keep_areas = areas[:MAX_SURFACES - len(keep_lines)]
    order = [('area', k) for k in keep_areas] + [('line', k) for k in keep_lines]

surfaces, channels = [], []
for i, (kind, k) in enumerate(order):
    if kind == 'area':
        mask = alabel == k
        big = None if i == 0 else fillet(areas_big(mask), 2.5)
        note = ''
    else:
        mask = np.isin(label, k) & land
        # Lines and marks: gaps closed, specks dropped, then drawn at 4x with smooth sides (no polygon tracing:
        # thin rings and dashes would be filled wrong).
        m8 = cv2.morphologyEx(mask.astype(np.uint8), cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (3, 3)))
        n_, lab_, st_, _ = cv2.connectedComponentsWithStats(m8)
        keep = np.zeros(n_, np.uint8); keep[1:] = st_[1:, 4] >= 12
        mask = keep[lab_] > 0
        up = cv2.resize(mask.astype(np.float32), (Ww * UP, Hh * UP), interpolation=cv2.INTER_LINEAR)
        soft_big = cv2.GaussianBlur(up, (0, 0), UP * 2.6) > 0.38
        # Each piece of line traced as a thin area and straightened (ruler-straight runs, as on Map 1); a piece whose
        # tracing goes wrong (a ring filled across, a wedge) keeps the smoothed drawing instead.
        big = np.zeros_like(soft_big)
        n_, lab_, st_, _ = cv2.connectedComponentsWithStats(mask.astype(np.uint8))
        traced = 0
        for ci in range(1, n_):
            x, y, w, h, area = st_[ci]
            pad = 6
            x0, y0, x1, y1 = max(0, x - pad), max(0, y - pad), min(Ww, x + w + pad), min(Hh, y + h + pad)
            comp = lab_[y0:y1, x0:x1] == ci
            sub_soft = soft_big[y0 * UP:y1 * UP, x0 * UP:x1 * UP]
            ok = False
            if area >= 60:
                tr = areas_big(comp, 4.0)
                own_up = cv2.resize(comp.astype(np.uint8), (tr.shape[1], tr.shape[0]), interpolation=cv2.INTER_NEAREST) > 0
                ratio = tr.sum() / max(1, own_up.sum())
                inter = (tr & own_up).sum() / max(1, (tr | own_up).sum())
                ok = 0.75 < ratio < 1.3 and inter > 0.6
                if ok: big[y0 * UP:y1 * UP, x0 * UP:x1 * UP] |= tr; traced += 1
            if not ok:
                own = cv2.resize(comp.astype(np.uint8), ((x1 - x0) * UP, (y1 - y0) * UP), interpolation=cv2.INTER_NEAREST) > 0
                own = cv2.dilate(own.astype(np.uint8), np.ones((UP * 4 + 1,) * 2, np.uint8)) > 0
                big[y0 * UP:y1 * UP, x0 * UP:x1 * UP] |= sub_soft & own
        note_traced = f' traced {traced}/{n_ - 1}'
        note = f' width {width_of(mask):.1f}px' + note_traced
    col = bgr_of(mask)
    hatch = paver_strength(mask) if kind == 'area' else 0.0
    # Pavers only where the picture clearly draws them (Map 2's paths); elsewhere a faint grain, so flat areas stay
    # clean toon colours instead of looking stained.
    detail = 'pavers' if hatch > 10 else 'grain'
    strength = np.clip(hatch / 80.0, 0.05, 0.10) if detail == 'pavers' else np.clip(hatch / 120.0, 0.015, 0.04)
    surfaces.append(dict(kind=kind, color=[round(float(x) / 255, 4) for x in col[::-1]], detail=detail,
                         strength=round(float(strength), 3), pixels=int(mask.sum())))
    if i > 0: channels.append(sdf(big))
    print(f'  surface {i}: {kind:4s} rgb {tuple(int(x) for x in col[::-1])} {int(mask.sum()):7d} px detail {detail} ({hatch:.1f}){note}')

while len(channels) < MAX_SURFACES - 1: channels.append(np.zeros((Hh, Ww)))
def u8(x): return (np.clip(x, 0, 1) * 255 + .5).astype(np.uint8)
A = np.dstack(channels[0:4]); B = np.dstack(channels[4:7] + [np.ones((Hh, Ww))])
cv2.imwrite(f'{OUT}/surfaces_sdf_a.png', u8(A[..., [2, 1, 0, 3]]))
cv2.imwrite(f'{OUT}/surfaces_sdf_b.png', u8(B[..., [2, 1, 0, 3]]))
json.dump(dict(map=M, range=RANGE, surfaces=surfaces), open(f'{OUT}/surfaces.json', 'w'), indent=1)

# ------------------------------------------------------------------ detail tiles (grey around 0.5, 512 px, tiling)
rng = np.random.default_rng(7)
def noise(size, scale, octaves=3):
    out = np.zeros((size, size), np.float32)
    for o in range(octaves):
        nn = rng.standard_normal((size // (scale >> o or 1) + 1,) * 2).astype(np.float32)
        nn = np.tile(nn, (2, 2))
        out += cv2.resize(nn, (size * 2, size * 2), interpolation=cv2.INTER_CUBIC)[:size, :size] / (2 ** o)
    out -= out.mean(); out /= (np.abs(out).max() + 1e-6)
    return out
def tileable(img):
    s = img.shape[0]; sh = np.roll(np.roll(img, s // 2, 0), s // 2, 1)
    y, x = np.mgrid[0:s, 0:s] / s
    w = np.clip(np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)) * 6, 0, 1)
    return img * w + sh * (1 - w)
s = 512
y, x = np.mgrid[0:s, 0:s]
# Grain: soft toon blotches. Pavers: square tiles with soft seams (the shader scales the strength per surface).
cv2.imwrite(f'{OUT}/tile_grain.png', u8(tileable(.5 + .5 * noise(s, 32) + .25 * noise(s, 8, 1))))
seam = ((x % (s // 8) < 4) | (y % (s // 8) < 4)).astype(np.float32)
cv2.imwrite(f'{OUT}/tile_pavers.png', u8(.5 + .25 * tileable(noise(s, 32)) - .9 * cv2.GaussianBlur(seam, (0, 0), 1.4)))

# ------------------------------------------------------------------ a look: the picture next to the redrawing
rebuilt = np.zeros_like(im, np.float32) + np.array(surfaces[0]['color'][::-1]) * 255
for i in range(1, len(surfaces)):
    ch = channels[i - 1] > .5
    rebuilt[ch] = np.array(surfaces[i]['color'][::-1]) * 255
rebuilt[~land] = im[~land]
check = np.hstack([cv2.rotate(im, cv2.ROTATE_180), cv2.rotate(rebuilt.astype(np.uint8), cv2.ROTATE_180)])
cv2.imwrite(f'{ART}/Source~/ground_tiles_check.png', check)
print('  wrote', OUT, '+ Source~/ground_tiles_check.png')
