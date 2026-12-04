# -*- coding: utf-8 -*-
"""Map 2 (beach resort) level 1 ground from the user's sketch (2026-12-03, LayoutDemo/<map>/sketch_leaf5.png): a leaf,
cut into 5 zones by water channels instead of roads (the user: "thay vì đi đường thì đi dưới nước", no walls). The
leaf and its cuts are read from the sketch itself (the 5 green pieces), laid on a 360 m ground square (a leaf this
long does not fit Map 10's 299 m one), the channels widened to CHANNEL_W so speedboats run in them.

Writes the ground model (background_no_wall_02.glb, the old one kept in background/Source~/before_leaf5/; the pieces
are separate islands, so --parts), the built albedo, LayoutDemo/<map>/ground_leaf5.png and leaf5.json (zone colours
and the channels as straight lines in pixels of the 2048 picture, the pixels of Temp/ground_top.png).

  python make_ground_leaf5.py [map02_beach_resort]
"""
import json, math, os, shutil, subprocess, sys
import cv2, numpy as np

MAP = sys.argv[1] if len(sys.argv) > 1 else 'map02_beach_resort'
NN = MAP[3:5]
ART = f'Assets/Art/{MAP}'
GLB = f'{ART}/background/background_no_wall_{NN}.glb'
KEEP = f'{ART}/background/Source~/before_leaf5/background_no_wall_{NN}.glb'
ALBEDO = f'{ART}/Built/background_no_wall_{NN}/background_no_wall_{NN}_albedo.png'
DEMO = f'Docs/LevelData/LayoutDemo/{MAP}'
SKETCH = f'{DEMO}/sketch_leaf5.png'
S, GROUND_M = 2048, 400.0
mpp = GROUND_M / S
LEAF_H = 378.0         # the leaf's height in the picture (it lies as in the sketch, tip down-left); 360 until 2026-12-04 (90 ferris wheels 1)
CHANNEL_W = 10.0       # water between the zones

sk = cv2.imread(SKETCH)
b, g, r = [sk[..., i].astype(int) for i in range(3)]
green = (g > b).astype(np.uint8)
n, lab, st, _ = cv2.connectedComponentsWithStats(green, 8)
pieces = [i for i in range(1, n) if st[i, 4] > 2000]
assert len(pieces) == 5, f'{len(pieces)} green pieces in the sketch'
leaf = cv2.morphologyEx(green, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (41, 41)))
ys, xs = np.nonzero(leaf)
k = LEAF_H / mpp / (ys.max() - ys.min())                  # picture pixels per sketch pixel
cx_s, cy_s = (xs.max() + xs.min()) / 2, (ys.max() + ys.min()) / 2
M = np.float32([[k, 0, S / 2 - cx_s * k], [0, k, S / 2 - cy_s * k]])
def warp(m, interp=cv2.INTER_LINEAR): return cv2.warpAffine(m, M, (S, S), flags=interp)
leaf_p = warp(leaf.astype(np.float32) * 255) > 127
# The zones: each green piece of the sketch, laid on the picture.
zones_p = [warp((lab == i).astype(np.float32) * 255) > 127 for i in pieces]
colours = ['#%02x%02x%02x' % tuple(int(v) for v in sk[lab == i].mean(0)[::-1]) for i in pieces]
# Order: from the leaf's top (rounded end) down to the tip, left before right.
order = sorted(range(5), key=lambda z: (round(np.nonzero(zones_p[z])[0].mean() / 150), np.nonzero(zones_p[z])[1].mean()))
zones_p = [zones_p[z] for z in order]; colours = [colours[z] for z in order]
# The channels: the leaf where no zone is, widened to CHANNEL_W (all zones shrink back from them evenly).
chan = leaf_p & ~np.any(zones_p, 0)
# Only the channel network itself (one piece); the little gaps the closing left along the leaf's edge are land.
n_, lab_, st_, _ = cv2.connectedComponentsWithStats(chan.astype(np.uint8), 8)
chan = lab_ == 1 + int(np.argmax(st_[1:, cv2.CC_STAT_AREA]))
for z in zones_p: z |= leaf_p & ~chan & (cv2.distanceTransform((~z).astype(np.uint8), cv2.DIST_L2, 5) < 12)
dt_c = cv2.distanceTransform((~chan).astype(np.uint8), cv2.DIST_L2, 5) * mpp
water_in = leaf_p & (dt_c <= CHANNEL_W / 2 - .3)
# A channel's straight line: where two zones meet (the pixels near both), fitted, from end to end in the leaf.
dz = [cv2.distanceTransform((~z).astype(np.uint8), cv2.DIST_L2, 5) * mpp for z in zones_p]
lines = []
for i in range(5):
    for j in range(i + 1, 5):
        both = water_in & (dz[i] < CHANNEL_W) & (dz[j] < CHANNEL_W)
        if both.sum() < 2000: continue
        yy, xx = np.nonzero(both); pts = np.c_[xx, yy].astype(float)
        c0 = pts.mean(0); w_, v_ = np.linalg.eigh(np.cov((pts - c0).T)); u = v_[:, -1]
        t = (pts - c0) @ u
        if (t.max() - t.min()) * mpp < 40: continue        # two zones touching only across a crossing
        lines.append(dict(zones=[i, j], a=(c0 + u * t.min()).round(1).tolist(), b=(c0 + u * t.max()).round(1).tolist()))
land = leaf_p & ~water_in
area = float(land.sum()) * mpp * mpp
ys2, xs2 = np.nonzero(land)
print(f'leaf {area:.0f} m2 of land, {(xs2.max() - xs2.min()) * mpp:.0f} x {(ys2.max() - ys2.min()) * mpp:.0f} m, '
      f'{len(lines)} channels, zones m2', [round(float((z & land).sum()) * mpp * mpp) for z in zones_p])

def hexbgr(h): return (int(h[5:7], 16), int(h[3:5], 16), int(h[1:3], 16))
WATER = (255, 140, 10)
img = np.zeros((S, S, 3), np.uint8); img[:] = WATER
for z, hx in zip(zones_p, colours): img[z & land] = hexbgr(hx)
# Smooth edges: the colours at 4x then down would be better, but flat zones with clean edges are what the sharp
# ground tool wants; a light blur on the outline only.
if not os.path.exists(KEEP):
    os.makedirs(os.path.dirname(KEEP), exist_ok=True); shutil.copy(GLB, KEEP)
os.makedirs('Temp', exist_ok=True)
outline = np.zeros((S, S, 3), np.uint8); outline[:] = WATER; outline[land] = (120, 200, 140)
cv2.imwrite('Temp/leaf5_outline.png', outline)
cv2.imwrite('Temp/leaf5_paint.png', img)
subprocess.run([sys.executable, '-I', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'make_ground_glb.py'),
                'Temp/leaf5_outline.png', GLB, '--area', str(area), '--texture', 'Temp/leaf5_paint.png', '--parts'], check=True)
os.makedirs(os.path.dirname(ALBEDO), exist_ok=True)
cv2.imwrite(ALBEDO, cv2.rotate(img, cv2.ROTATE_180))
cv2.imwrite(f'{DEMO}/ground_leaf5.png', cv2.resize(img, (1024, 1024), interpolation=cv2.INTER_AREA))
json.dump(dict(zones=colours, mpp=mpp, channel_w=CHANNEL_W / mpp, channels=lines), open(f'{DEMO}/leaf5.json', 'w'), indent=1)
print('written', GLB, ALBEDO, f'{DEMO}/leaf5.json')
