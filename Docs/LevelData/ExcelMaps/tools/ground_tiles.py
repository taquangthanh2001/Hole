# -*- coding: utf-8 -*-
"""Sharp ground for Map 1: the one 2048 picture of the island (about 6 pixels a metre, blurry up close) is split into
its surfaces - lot concrete, pink paving, grass, asphalt, white marks, yellow marks. Each surface gets a signed
distance map (edges stay crisp at any zoom) and a small tiling picture laid in world space (detail at any zoom).
The shader "Hole/Ground Tiles" puts them back together.

Reads  Assets/Art/map01_khu_cong_nghiep/background/Source~/background_no_wall_albedo.png (the ground picture, dots removed)
Writes Assets/Art/map01_khu_cong_nghiep/background/GroundTiles/
         ground_sdf_a.png   R asphalt, G grass, B pink paving, A white marks (0.5 = edge, above = inside)
         ground_sdf_b.png   R yellow marks, G kerbs and pavement (light pink)
         tile_*.png         tiling detail pictures (grey around mid, the shader tints them)
         colors.json        surface colours read from the picture
         check.png          the ground rebuilt from the masks, for a look
"""
import json, os
import cv2, numpy as np

SRC = 'Assets/Art/map01_khu_cong_nghiep/background/Source~/background_no_wall_albedo.png'
OUT = 'Assets/Art/map01_khu_cong_nghiep/background/GroundTiles'
UP = 4                 # masks are smoothed and measured at 4x the picture, then the distance is brought back down
RANGE = 8.0            # distance (picture pixels) covered by the 0..1 of a distance map channel each side of an edge
os.makedirs(OUT, exist_ok=True)

im = cv2.imread(SRC)                                 # texture orientation (UV space of the ground model)
Hh, Ww = im.shape[:2]
hsv = cv2.cvtColor(im, cv2.COLOR_BGR2HSV).astype(int)
S, V = hsv[..., 1], hsv[..., 2]
b, g, r = [im[..., i].astype(int) for i in range(3)]

grass = (g > r + 12) & (g > b + 30)
yellow = (r > 165) & (g > 135) & (r - b > 60) & ~grass
yellow &= ~(cv2.dilate(grass.astype(np.uint8), np.ones((9, 9), np.uint8)) > 0)   # yellowish grass edges are not marks
low = (S < 60) & ~grass & ~yellow
# White marks are pure white; the pavement next to them is as bright but pinkish (saturation 20+).
white = low & (V >= 228) & (S < 16)
road = low & (V < 150)
# Measured: lot concrete V ~190-202, pad paving ~218, pavement and kerbs ~244 (pinkish, not white).
pink = low & (V >= 209) & (V < 232) & ~white
kerb = low & (V >= 232) & ~white

def clean(m, close=0, open_=0, min_area=0):
    m = m.astype(np.uint8)
    if close: m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (close, close)))
    if open_: m = cv2.morphologyEx(m, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (open_, open_)))
    if min_area:
        n, lab, st, _ = cv2.connectedComponentsWithStats(m)
        keep = np.zeros(n, np.uint8); keep[1:] = st[1:, 4] >= min_area
        m = keep[lab]
    return m

# Surfaces by majority, then cleaned region by region:
# 1) every pixel takes the surface most of its neighbourhood belongs to (fills paver seams, dashes, soft rims);
# 2) regions too small to be real (a stain on a pad, a highlight on a kerb) are given to the surface around them;
# 3) the kerb is one band: its light top and darker side, both read as kerb.
# Marks (white, yellow) do not vote; white marks are kept only on asphalt and lot concrete, where the game draws them.
lot0 = low & (V >= 150) & (V < 209)
kerb = kerb | (low & (V >= 200) & (S >= 16) & (cv2.dilate(kerb.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0))
surfaces = dict(lot=lot0, pink=pink, kerb=kerb, grass=grass, road=road)
names = list(surfaces)
votes = np.stack([cv2.GaussianBlur(m.astype(np.float32), (0, 0), 3.5) for m in surfaces.values()], 0)
votes[names.index('kerb')] *= 1.35           # a thin band loses every vote against wide areas: give it weight
label = votes.argmax(0).astype(np.int32)
MIN_AREA = dict(lot=2500, pink=2500, kerb=300, grass=250, road=3000)
for _ in range(2):
    small = np.zeros(label.shape, bool)
    for k, nm in enumerate(names):
        n_, lab_, st_, _ = cv2.connectedComponentsWithStats((label == k).astype(np.uint8), connectivity=4)
        bad = np.zeros(n_, bool); bad[1:] = st_[1:, 4] < MIN_AREA[nm]
        small |= bad[lab_]
    # Each removed pixel takes the nearest kept surface.
    dist = np.stack([cv2.distanceTransform(((label != k) | small).astype(np.uint8), cv2.DIST_L2, 5) for k in range(len(names))], 0)
    label = np.where(small, dist.argmin(0), label)
# One more smoothing pass on the final labels, so the borders run smooth instead of pixel-stepped.
votes = np.stack([cv2.GaussianBlur((label == k).astype(np.float32), (0, 0), 2.0) for k in range(len(names))], 0)
votes[names.index('kerb')] *= 1.1
label = votes.argmax(0)
lot, pink, kerb, grass, road = [(label == names.index(n)).astype(np.uint8) for n in ('lot', 'pink', 'kerb', 'grass', 'road')]
on_paint = (cv2.dilate(road, np.ones((5, 5), np.uint8)) > 0) | (cv2.erode(lot, np.ones((7, 7), np.uint8)) > 0)
kerb = (kerb | (white & ~on_paint)).astype(np.uint8)      # the light rims round the pads are kerbs, not paint
white = white & on_paint
white = clean(white, close=3, open_=2, min_area=25)
yellow = clean(yellow, close=3, min_area=20)

import sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from road_graph import thin

def big_from(mask):
    return cv2.resize(mask.astype(np.float32), (Ww * UP, Hh * UP), interpolation=cv2.INTER_LINEAR) > .5

STRAIGHT_EPS = 2.5     # picture pixels a run may stray from a straight line and still be drawn as one
MIN_STRAIGHT = 18      # picture pixels (about 3 m): shorter runs are part of a curve

def straighten(c):
    """A smoothed closed outline (N x 2): every run that stays within STRAIGHT_EPS of a straight line for at least
    MIN_STRAIGHT pixels becomes exactly that line; curves in between keep their smooth points."""
    if len(c) < 8: return c
    ap = cv2.approxPolyDP(c.reshape(-1, 1, 2), STRAIGHT_EPS, True)[:, 0, :]
    idx = sorted({int(np.argmin(((c - q) ** 2).sum(1))) for q in ap})
    if len(idx) < 3: return c
    out = []
    for k in range(len(idx)):
        i0, i1 = idx[k], idx[(k + 1) % len(idx)]
        run = c[i0:i1 + 1] if i1 > i0 else np.vstack([c[i0:], c[:i1 + 1]])
        if np.linalg.norm(c[i1] - c[i0]) >= MIN_STRAIGHT: out.append(c[i0:i0 + 1])      # straight: just its start
        else: out.append(run[:-1])                                                     # curve: every point
    return np.vstack(out).astype(np.float32)

def fillet(big, r_px):
    """Round every corner of a 4x mask with radius r_px picture pixels (concave and convex alike)."""
    k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (int(2 * r_px * UP) | 1,) * 2)
    m = cv2.morphologyEx(big.astype(np.uint8), cv2.MORPH_CLOSE, k)
    return cv2.morphologyEx(m, cv2.MORPH_OPEN, k) > 0

def areas_big(mask, sigma=7.0, eps=1.2):
    """An area redrawn as if drawn with a template: every outline (holes too) is smoothed along its length (the
    wobble goes, corners become small round arcs), then straight runs are made exactly straight. Drawn at 4x."""
    cs, hier = cv2.findContours(mask.astype(np.uint8), cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE)
    out = np.zeros((Hh * UP, Ww * UP), np.uint8)
    if hier is None: return out > 0
    k = int(3 * sigma); g = np.exp(-.5 * (np.arange(-k, k + 1) / sigma) ** 2); g /= g.sum()
    smooth = []
    for c in cs:
        c = c[:, 0, :].astype(np.float32)
        if len(c) > 2 * k + 2:
            pad = np.vstack([c[-k:], c, c[:k]])
            c = np.stack([np.convolve(pad[:, i], g, 'valid') for i in range(2)], 1).astype(np.float32)
        c = straighten(c)
        smooth.append(np.round((c + .5) * UP - .5).astype(np.int32))
    # Each piece on its own (its outline filled, then its own holes cleared): a piece standing inside another
    # piece's hole must not be cleared by that hole.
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

def lines_big(mask):
    """Painted marks redrawn as strokes of one even width along their middle line: straight runs as exact straight
    segments (Hough), the rest following the middle line itself. Drawn at 4x."""
    m = mask.astype(np.uint8)
    sk = thin(m)
    width = 2 * np.median(cv2.distanceTransform(m, cv2.DIST_L2, 5)[sk > 0]) if sk.any() else 2
    wpx = max(2, int(round(width * UP)))
    out = np.zeros((Hh * UP, Ww * UP), np.uint8)
    segs = cv2.HoughLinesP((sk * 255).astype(np.uint8), 1, np.pi / 360, threshold=5, minLineLength=5, maxLineGap=4)
    if segs is not None:
        for x0, y0, x1, y1 in segs.reshape(-1, 4).astype(float):
            if abs(x1 - x0) <= 1.5 and abs(y1 - y0) > 4: x0 = x1 = (x0 + x1) / 2
            if abs(y1 - y0) <= 1.5 and abs(x1 - x0) > 4: y0 = y1 = (y0 + y1) / 2
            cv2.line(out, (int((x0 + .5) * UP), int((y0 + .5) * UP)), (int((x1 + .5) * UP), int((y1 + .5) * UP)), 1, wpx)
    # The middle line itself, same width: fills what the straight segments missed (curves, short ends).
    ys, xs = np.nonzero(sk)
    dots = np.zeros_like(out); dots[(ys * UP + UP // 2), (xs * UP + UP // 2)] = 1
    dots = cv2.dilate(dots, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (wpx | 1, wpx | 1)))
    out |= dots
    print('  marks width', round(float(width), 1), 'px')
    return out > 0

def dashes_big(mask, on):
    """The dashes down the middle of the road: every short straight white mark on the asphalt becomes the same
    rectangle (square ends, the typical length and width), on its own axis. Returns (dashes at 4x, mask of them)."""
    n, lab, st, _ = cv2.connectedComponentsWithStats(mask.astype(np.uint8))
    rects, ids = [], []
    for i in range(1, n):
        if not on[int(_[i][1]), int(_[i][0])] if False else False: pass
    for i in range(1, n):
        ys, xs = np.nonzero(lab[st[i][1]:st[i][1] + st[i][3], st[i][0]:st[i][0] + st[i][2]] == i)
        pts = np.stack([xs + st[i][0], ys + st[i][1]], 1).astype(np.float32)
        (cx, cy), (w, h), ang = cv2.minAreaRect(pts)
        L, Wd = max(w, h), min(w, h)
        if not on[int(cy), int(cx)] or L > 40 or L < 5 or L < 2 * Wd: continue
        if w < h: ang += 90
        rects.append((cx, cy, ang)); ids.append(i); lens = rects
    if not rects: return np.zeros((Hh * UP, Ww * UP), bool), np.zeros(mask.shape, bool)
    Ls = [max(cv2.minAreaRect(np.stack(np.nonzero(lab == i)[::-1], 1).astype(np.float32))[1]) for i in ids[:200]]
    L = float(np.median(Ls)); Wd = float(np.median([min(cv2.minAreaRect(np.stack(np.nonzero(lab == i)[::-1], 1).astype(np.float32))[1]) for i in ids[:200]])) + 1
    out = np.zeros((Hh * UP, Ww * UP), np.uint8)
    for cx, cy, ang in rects:
        box = cv2.boxPoints((((cx + .5) * UP, (cy + .5) * UP), (L * UP, Wd * UP), ang))
        cv2.fillPoly(out, [np.round(box).astype(np.int32)], 1)
    used = np.isin(lab, ids)
    print('  dashes', len(rects), 'length', round(L, 1), 'width', round(Wd, 1), 'px')
    return out > 0, used

def sdf(big):
    """Signed distance (picture pixels, inside positive) of a 4x mask, brought back to the picture's size."""
    inside = big.astype(np.uint8)
    d = (cv2.distanceTransform(inside, cv2.DIST_L2, 5) - cv2.distanceTransform(1 - inside, cv2.DIST_L2, 5)) / UP
    d = cv2.resize(d, (Ww, Hh), interpolation=cv2.INTER_AREA)
    return np.clip(.5 + d / (2 * RANGE), 0, 1)

def u8(x): return (np.clip(x, 0, 1) * 255 + .5).astype(np.uint8)
pink_big = fillet(areas_big(pink, 9, 1.4), 3)
_dash_big, _dash = dashes_big(white, cv2.dilate(road, np.ones((5, 5), np.uint8)) > 0)
white_big = _dash_big | lines_big(white & ~_dash)
road_big = fillet(areas_big(road, 20, 1.5), 4)
grass_big = fillet(areas_big(grass, 20, 1.5), 3)
# Kerbs drawn from the template, not traced: the pavement is a band of one width along every road edge, grass beds
# and pads get a rim of one width. All their edges then run parallel to the road / bed / pad edge they follow.
_near_road = (cv2.dilate(road, np.ones((9, 9), np.uint8)) > 0) & (kerb > 0)
_kd = cv2.distanceTransform((~(road > 0)).astype(np.uint8), cv2.DIST_L2, 5)
PAVE = float(np.percentile(_kd[_near_road | ((kerb > 0) & (_kd < 20))], 80)) if (kerb > 0).any() else 8
print('  pavement width', round(PAVE, 1), 'px')
def ring(big, w_px):
    k = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (int(2 * w_px * UP) | 1,) * 2)
    return (cv2.dilate(big.astype(np.uint8), k) > 0) & ~big
kerb_big = ring(road_big, PAVE) | ring(grass_big, 2.5) | ring(pink_big, 2.5)
A = np.dstack([sdf(road_big), sdf(grass_big), sdf(pink_big), sdf(white_big)])
Bm = np.dstack([sdf(lines_big(yellow)), sdf(kerb_big), np.zeros((Hh, Ww)), np.ones((Hh, Ww))])
# cv2 writes BGRA: put channels in that order so the file reads R,G,B,A as documented.
cv2.imwrite(os.path.join(OUT, 'ground_sdf_a.png'), u8(A[..., [2, 1, 0, 3]]))
cv2.imwrite(os.path.join(OUT, 'ground_sdf_b.png'), u8(Bm[..., [2, 1, 0, 3]]))

# Surface colours: the median of each surface's own pixels (away from its edges).
island = cv2.rotate(cv2.imread('Temp/ground_land.png', 0), cv2.ROTATE_180) > 0
lot = (lot > 0) & lot0 & island
def med(m):
    m = (cv2.erode(m.astype(np.uint8), np.ones((5, 5), np.uint8)) > 0) & island
    return [round(float(x) / 255, 4) for x in np.median(im[m], axis=0)[::-1]]
colors = dict(lot=med(lot), pink=med((pink > 0) & surfaces['pink']), kerb=med((kerb > 0) & surfaces['kerb']), grass=med((grass > 0) & surfaces['grass']), road=med((road > 0) & surfaces['road']), white=med(white > 0), yellow=med(yellow > 0))
json.dump(colors, open(os.path.join(OUT, 'colors.json'), 'w'), indent=1)
print('colours', colors)

# Tiling detail pictures, 512 px, grey around 0.5 (the shader multiplies by 2 x colour): soft and toon-like.
rng = np.random.default_rng(7)
def noise(size, scale, octaves=3):
    out = np.zeros((size, size), np.float32)
    for o in range(octaves):
        n = rng.standard_normal((size // (scale >> o or 1) + 1,) * 2).astype(np.float32)
        n = np.tile(n, (2, 2))
        k = size * 2 // n.shape[0] * 2 or 1
        big = cv2.resize(n, (size * 2, size * 2), interpolation=cv2.INTER_CUBIC)[:size, :size]
        out += big / (2 ** o)
    out -= out.mean(); out /= (np.abs(out).max() + 1e-6)
    return out
def tileable(img):
    """Blend the picture with itself shifted half a tile so its edges wrap."""
    s = img.shape[0]; sh = np.roll(np.roll(img, s // 2, 0), s // 2, 1)
    y, x = np.mgrid[0:s, 0:s] / s
    w = (np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)) * 2)[..., None] if img.ndim == 3 else np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)) * 2
    w = np.clip(w * 3, 0, 1)
    return img * w + sh * (1 - w)
def save_tile(name, gray):
    gray = tileable(gray)
    cv2.imwrite(os.path.join(OUT, f'tile_{name}.png'), u8(gray))

s = 512
# Asphalt: fine grain.
save_tile('road', .5 + .025 * noise(s, 8) + .015 * noise(s, 2, 1))
# Lot concrete: soft blotches and a faint slab grid (one slab = a quarter of the tile).
y, x = np.mgrid[0:s, 0:s]
seam = ((x % (s // 4) < 3) | (y % (s // 4) < 3)).astype(np.float32)
save_tile('lot', .5 + .015 * noise(s, 64) + .01 * noise(s, 4, 1) - .035 * cv2.GaussianBlur(seam, (0, 0), 1.2))
# Pink paving: square pavers with soft seams.
seam = ((x % (s // 8) < 3) | (y % (s // 8) < 3)).astype(np.float32)
save_tile('pink', .5 + .02 * noise(s, 32) - .04 * cv2.GaussianBlur(seam, (0, 0), 1.2))
# Grass: toon tufts - light and dark patches.
save_tile('grass', .5 + .02 * noise(s, 32) + .01 * noise(s, 8, 1))

# A look at the result: the masks with flat colours (no detail), against the original.
def c8(c): return np.array(c[::-1]) * 255
rebuilt = np.zeros_like(im, np.float32) + c8(colors['lot'])
for k, arr, ch in (('pink', A, 2), ('kerb', Bm, 1), ('grass', A, 1), ('road', A, 0), ('white', A, 3)):
    a = (arr[..., ch] > .5)[..., None]; rebuilt = np.where(a, c8(colors[k]), rebuilt)
rebuilt = np.where((Bm[..., 0] > .5)[..., None], c8(colors['yellow']), rebuilt)
check = np.hstack([cv2.rotate(im, cv2.ROTATE_180), cv2.rotate(rebuilt.astype(np.uint8), cv2.ROTATE_180)])
cv2.imwrite(os.path.join(OUT, '..', 'Source~', 'ground_tiles_check.png'), check)
print('done')
