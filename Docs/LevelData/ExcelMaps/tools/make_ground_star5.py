# -*- coding: utf-8 -*-
"""Map 9 (fairy-tale castle) level 1 ground from the user's sketch (2026-12-03): a rounded five-point star cut into 5
equal wedge zones by 5 straight roads from the middle out to the tips (one tip up), with a road (white dashes) round
the edge and a rim of land outside it for the fast food carts. About the size of Map 10 A (48,000 m2), on the same
299.3 m ground square.

Writes the ground model (background_no_wall_09.glb; the old one kept in background/Source~/before_star5/), the built
albedo, LayoutDemo/<map>/ground_star5.png and star5.json (colours and geometry in pixels of the 2048 picture, the
same pixels as Temp/ground_top.png), for the layout.

  python make_ground_star5.py [map09_lau_dai_co_tich]
"""
import json, math, os, shutil, subprocess, sys
import cv2, numpy as np

MAP = sys.argv[1] if len(sys.argv) > 1 else 'map09_lau_dai_co_tich'
NN = MAP[3:5]
ART = f'Assets/Art/{MAP}'
GLB = f'{ART}/background/background_no_wall_{NN}.glb'
KEEP = f'{ART}/background/Source~/before_star5/background_no_wall_{NN}.glb'
ALBEDO = f'{ART}/Built/background_no_wall_{NN}/background_no_wall_{NN}_albedo.png'
DEMO = f'Docs/LevelData/LayoutDemo/{MAP}'
S, GROUND_M = 2048, 299.3
mpp = GROUND_M / S

R0, BULGE = 122.0, .15                    # the star: r = R0 (1 + BULGE cos 5(t - up)): soft tips like the sketch
ROAD_W, RIM = 8.0, 7.0                    # the ring road, and the land outside it (fast food carts, the fence)
SPOKES = [math.radians(-90 + 72 * k) for k in range(5)]   # picture angles (y down): the first tip points up
DASH_W, DASH_L, DASH_GAP = .9, 3.5, 2.6

def hexbgr(h): return (int(h[5:7], 16), int(h[3:5], 16), int(h[1:3], 16))
# The sketch's sands and golds (clockwise from the top right), the rim, the brown road and its dashes.
ZONE_HEX = ['#fbe27a', '#eac75f', '#eab04f', '#dfac74', '#f2d3a2']
RIM_HEX, ROAD_HEX, DASH_HEX = '#f7ebcf', '#b8763e', '#fdfaf4'
px = lambda m: m / mpp
cx, cy = S / 2, S / 2 + px(R0 * BULGE * .5)               # the box of the star centred (a tip up reaches further)
up = 4
def P(x, y): return (int(round(x * up * 8)), int(round(y * up * 8)))
def line(img, a, b, col, w): cv2.line(img, P(*a), P(*b), col, max(1, int(round(w * up))), cv2.LINE_AA, 3)

# ------------------------------------------------------------------ the island and the picture (4x, then down)
yy, xx = np.mgrid[0:S * up, 0:S * up].astype(np.float32)
xx = (xx + .5) / up - cx; yy = (yy + .5) / up - cy
tt = np.arctan2(yy, xx)
star = np.hypot(xx, yy) * mpp <= R0 * (1 + BULGE * np.cos(5 * (tt - SPOKES[0])))
sect = (((tt - SPOKES[0]) % (2 * math.pi)) // (2 * math.pi / 5)).astype(np.int8)
del xx, yy, tt
inside_big = cv2.distanceTransform(star.astype(np.uint8), cv2.DIST_L2, 5) * (mpp / up)
land = cv2.resize(star.astype(np.float32), (S, S), interpolation=cv2.INTER_AREA) > .5
area = float(land.sum()) * mpp * mpp
ys, xs = np.nonzero(land)
print(f'island {area:.0f} m2, {(xs.max() - xs.min()) * mpp:.0f} x {(ys.max() - ys.min()) * mpp:.0f} m')

img = np.zeros((S * up, S * up, 3), np.uint8); img[:] = hexbgr(RIM_HEX)
zones_big = inside_big >= RIM + ROAD_W
for k in range(5): img[zones_big & (sect == k)] = hexbgr(ZONE_HEX[k])
img[(inside_big >= RIM) & (inside_big < RIM + ROAD_W)] = hexbgr(ROAD_HEX)
del sect, zones_big
# The ring road's middle line, and the spokes from the middle out to it at each tip.
ring = max(cv2.findContours((inside_big >= RIM + ROAD_W / 2).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=len)[:, 0, :].astype(float) / up
del inside_big
def ring_at(a):
    t = np.arctan2(ring[:, 1] - cy, ring[:, 0] - cx)
    return tuple(map(float, ring[int(np.argmin(np.abs((t - a + math.pi) % (2 * math.pi) - math.pi)))]))
spokes = []
for a in SPOKES:
    p1 = ring_at(a); spokes.append(((cx, cy), p1)); line(img, (cx, cy), p1, hexbgr(ROAD_HEX), px(ROAD_W))
cv2.circle(img, P(cx, cy), int(round(px(ROAD_W * .9) * up * 8)), hexbgr(ROAD_HEX), -1, cv2.LINE_AA, 3)   # where they meet
def dashes(pts, closed):
    pts = np.asarray(pts, float); loop = np.vstack([pts, pts[:1]]) if closed else pts
    cum = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(loop, axis=0).T))])
    s = px(DASH_GAP) / 2
    while s + px(DASH_L) <= cum[-1]:
        a = (np.interp(s, cum, loop[:, 0]), np.interp(s, cum, loop[:, 1])); e = s + px(DASH_L)
        b = (np.interp(e, cum, loop[:, 0]), np.interp(e, cum, loop[:, 1]))
        line(img, a, b, hexbgr(DASH_HEX), px(DASH_W)); s += px(DASH_L + DASH_GAP)
dashes(ring[::4], True)
for p0, p1 in spokes:
    d = np.subtract(p1, p0); d = d / np.linalg.norm(d)
    dashes([np.add(p0, d * px(ROAD_W)), np.subtract(p1, d * px(ROAD_W / 2 + 1))], False)
img = cv2.resize(img, (S, S), interpolation=cv2.INTER_AREA)
WATER = (255, 140, 10)
img[~land] = WATER

# ------------------------------------------------------------------ the model
if not os.path.exists(KEEP):
    os.makedirs(os.path.dirname(KEEP), exist_ok=True); shutil.copy(GLB, KEEP)
os.makedirs('Temp', exist_ok=True)
outline = np.zeros((S, S, 3), np.uint8); outline[:] = WATER; outline[land] = (120, 200, 140)
cv2.imwrite('Temp/star5_outline.png', outline)
cv2.imwrite('Temp/star5_paint.png', img)
subprocess.run([sys.executable, '-I', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'make_ground_glb.py'),
                'Temp/star5_outline.png', GLB, '--area', str(area), '--texture', 'Temp/star5_paint.png'], check=True)
os.makedirs(os.path.dirname(ALBEDO), exist_ok=True)
cv2.imwrite(ALBEDO, cv2.rotate(img, cv2.ROTATE_180))
os.makedirs(DEMO, exist_ok=True)
cv2.imwrite(f'{DEMO}/ground_star5.png', cv2.resize(img, (1024, 1024), interpolation=cv2.INTER_AREA))
json.dump(dict(zones=ZONE_HEX, rim=RIM_HEX, road=ROAD_HEX, dash=DASH_HEX, mpp=mpp, centre=[cx, cy], rim_w=px(RIM),
               road_w=px(ROAD_W), spokes=[math.degrees(a) for a in SPOKES], ring=ring[::4].round(1).tolist(),
               spoke_ends=[list(p1) for _, p1 in spokes]), open(f'{DEMO}/star5.json', 'w'), indent=1)
print('written', GLB, ALBEDO, f'{DEMO}/star5.json')
