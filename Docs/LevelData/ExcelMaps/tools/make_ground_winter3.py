# -*- coding: utf-8 -*-
"""Map 8 (winter town) level 1 ground from the user's sketch (2026-12-03): three equal round islands at the corners of
an equilateral triangle, joined into one island with a middle zone between them. Each round island has a ring road
(dark, white dashes) inside its shore; straight roads join the rings along the triangle's sides. Zones: the three
rounds (inside their ring road, plus the rim outside it) and the middle. About the size of Map 10 A (48,000 m2,
~285 m across), on the same 299.3 m ground square.

Writes the ground model (background_no_wall_08.glb; the old one kept in background/Source~/before_winter3/), the
built albedo, LayoutDemo/<map>/ground_winter3.png and winter3.json: the zones' colours and the geometry in pixels of
the 2048 picture (the same pixels as Temp/ground_top.png from make_ground_top.py), for the layout.

  python make_ground_winter3.py [map08_thi_tran_mua_dong]
"""
import json, math, os, shutil, struct, subprocess, sys
import cv2, numpy as np

MAP = sys.argv[1] if len(sys.argv) > 1 else 'map08_thi_tran_mua_dong'
NN = MAP[3:5]
ART = f'Assets/Art/{MAP}'
GLB = f'{ART}/background/background_no_wall_{NN}.glb'
KEEP = f'{ART}/background/Source~/before_winter3/background_no_wall_{NN}.glb'
ALBEDO = f'{ART}/Built/background_no_wall_{NN}/background_no_wall_{NN}_albedo.png'
DEMO = f'Docs/LevelData/LayoutDemo/{MAP}'
S, GROUND_M = 2048, 340.0          # 299.3 until 2026-12-04: 20 big cabins, 15 town halls and 30 fountains needed room
mpp = GROUND_M / S

# Sizes in metres, from the sketch (887 px wide, ~0.32 m a pixel): ring road 8 m wide, a rim of land outside it.
ZONE_R = 45.0          # the round zone inside the ring road
ROAD_W = 8.0
RING_R = ZONE_R + ROAD_W / 2          # middle of the ring road
LAND_R = 66.0          # the round island's shore: an 11 m rim outside the ring road for the pine trees
SIDE = 192.0           # distance between the round islands' middles
NECK = 13.0            # land on the outer side of a joining road
FILLET = 14.0          # rounding where the rounds meet the necks
DASH_W, DASH_L, DASH_GAP = .9, 3.5, 2.6

def hexbgr(h): return (int(h[5:7], 16), int(h[3:5], 16), int(h[1:3], 16))
# The sketch's blues: three rounds (dark, middle, light), the middle zone and rim, the roads and their dashes.
# (not #3d86bf as in the sketch: ground_tiles_sharp.py and make_ground_glb.py take that blue for the sea)
# 2026-12-04 (the user's colour sketch): the three rounds one blue, the middle very light, the rim white.
ROUND_HEX = ['#6bbde0', '#6bbde0', '#6bbde0']
MIDDLE_HEX, RIM_HEX, ROAD_HEX, DASH_HEX = '#cef2fd', '#fdfdfc', '#1e4c77', '#f4f8fb'

px = lambda m: m / mpp
cx, cy = S / 2, S / 2
# Middles of the rounds: one up, two down, the triangle centred on the picture's middle (its box centred).
h_tri = SIDE * math.sqrt(3) / 2
centres = [(cx, cy - px(h_tri) / 2), (cx - px(SIDE) / 2, cy + px(h_tri) / 2), (cx + px(SIDE) / 2, cy + px(h_tri) / 2)]
centres = [(x, y) for x, y in centres]

up = 4
def circ(img, c, r, col, th=-1): cv2.circle(img, (int(round(c[0] * up * 8)), int(round(c[1] * up * 8))), int(round(r * up * 8)), col, th, cv2.LINE_AA, 3)
def line(img, a, b, col, w): cv2.line(img, (int(round(a[0] * up * 8)), int(round(a[1] * up * 8))), (int(round(b[0] * up * 8)), int(round(b[1] * up * 8))), col, max(1, int(round(w * up))), cv2.LINE_AA, 3)

# ------------------------------------------------------------------ the island's outline (4x, then down)
L = np.zeros((S * up, S * up), np.uint8)
for c in centres: circ(L, c, px(LAND_R), 255)
tri = np.array([[c[0] * up, c[1] * up] for c in centres], np.float32)
cv2.fillPoly(L, [np.round(tri * 8).astype(np.int32)], 255, cv2.LINE_AA, 3)
for i in range(3):
    # The neck: a band along the side, the joining road plus NECK of land on its outer side (a polygon: a thick
    # cv2.line that wide runs off to the picture's edges).
    a, b = np.array(centres[i]), np.array(centres[(i + 1) % 3])
    d = (b - a) / np.linalg.norm(b - a); n = np.array([-d[1], d[0]]) * px(ROAD_W / 2 + NECK)
    band = np.array([a + n, b + n, b - n, a - n]) * up
    cv2.fillPoly(L, [np.round(band * 8).astype(np.int32)], 255, cv2.LINE_AA, 3)
# Closing by a round brush of FILLET metres (distance maps: a kernel that big would take minutes).
r = px(FILLET) * up
pad = int(r) + 8                                           # sea round the picture, else the edge stops the shrinking back
Lp = cv2.copyMakeBorder(L, pad, pad, pad, pad, cv2.BORDER_CONSTANT, value=0)
grown = cv2.distanceTransform((Lp < 128).astype(np.uint8), cv2.DIST_L2, 5) <= r
Lp = np.where(cv2.distanceTransform(grown.astype(np.uint8), cv2.DIST_L2, 5) > r, 255, 0).astype(np.uint8)
L = Lp[pad:-pad, pad:-pad].copy()
L = cv2.GaussianBlur(L, (0, 0), up * 1.5)
land = cv2.resize(L, (S, S), interpolation=cv2.INTER_AREA) > 127
area = float(land.sum()) * mpp * mpp
ys, xs = np.nonzero(land)
print(f'island {area:.0f} m2, {(xs.max() - xs.min()) * mpp:.0f} x {(ys.max() - ys.min()) * mpp:.0f} m')

# ------------------------------------------------------------------ the painted picture (4x, then down)
img = np.zeros((S * up, S * up, 3), np.uint8); img[:] = hexbgr(RIM_HEX)
# The middle zone: the triangle between the rounds' middles (the rounds and the joining roads cover its edges).
cv2.fillPoly(img, [np.round(np.array(centres) * up * 8).astype(np.int32)], hexbgr(MIDDLE_HEX), cv2.LINE_AA, 3)
for c, hx in zip(centres, ROUND_HEX):
    circ(img, c, px(RING_R + ROAD_W / 2), hexbgr(ROAD_HEX))
# Joining roads: along the triangle's sides, from ring to ring.
joins = []
for i in range(3):
    a, b = np.array(centres[i]), np.array(centres[(i + 1) % 3])
    d = (b - a) / np.linalg.norm(b - a)
    p0, p1 = a + d * px(RING_R), b - d * px(RING_R)
    joins.append((p0, p1))
    line(img, p0, p1, hexbgr(ROAD_HEX), px(ROAD_W))
for c, hx in zip(centres, ROUND_HEX):
    circ(img, c, px(ZONE_R), hexbgr(hx))
# Dashes down the middle of every road.
def dashes(pts, closed):
    pts = np.asarray(pts, float)
    seg = np.hypot(*np.diff(np.vstack([pts, pts[:1]]) if closed else pts, axis=0).T)
    cum = np.concatenate([[0], np.cumsum(seg)])
    step, on = px(DASH_L + DASH_GAP), px(DASH_L)
    s = px(DASH_GAP) / 2
    loop = np.vstack([pts, pts[:1]]) if closed else pts
    while s + on <= cum[-1]:
        a = np.array([np.interp(s, cum, loop[:, 0]), np.interp(s, cum, loop[:, 1])])
        b = np.array([np.interp(s + on, cum, loop[:, 0]), np.interp(s + on, cum, loop[:, 1])])
        line(img, a, b, hexbgr(DASH_HEX), px(DASH_W)); s += step
for c in centres:
    n = 720; t = np.linspace(0, 2 * math.pi, n, endpoint=False)
    dashes(np.c_[c[0] + np.cos(t) * px(RING_R), c[1] + np.sin(t) * px(RING_R)], True)
for p0, p1 in joins:
    d = (p1 - p0) / np.linalg.norm(p1 - p0)
    dashes([p0 + d * px(ROAD_W / 2 + 1), p1 - d * px(ROAD_W / 2 + 1)], False)
img = cv2.resize(img, (S, S), interpolation=cv2.INTER_AREA)
WATER = (255, 140, 10)
img[~land] = WATER

# ------------------------------------------------------------------ the model: slab from the outline, this picture on it
if not os.path.exists(KEEP):
    os.makedirs(os.path.dirname(KEEP), exist_ok=True); shutil.copy(GLB, KEEP)
os.makedirs('Temp', exist_ok=True)
outline = np.zeros((S, S, 3), np.uint8); outline[:] = WATER; outline[land] = (120, 200, 140)
cv2.imwrite('Temp/winter3_outline.png', outline)
cv2.imwrite('Temp/winter3_paint.png', img)
subprocess.run([sys.executable, '-I', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'make_ground_glb.py'),
                'Temp/winter3_outline.png', GLB, '--area', str(area), '--texture', 'Temp/winter3_paint.png'], check=True)
os.makedirs(os.path.dirname(ALBEDO), exist_ok=True)
cv2.imwrite(ALBEDO, cv2.rotate(img, cv2.ROTATE_180))
os.makedirs(DEMO, exist_ok=True)
cv2.imwrite(f'{DEMO}/ground_winter3.png', cv2.resize(img, (1024, 1024), interpolation=cv2.INTER_AREA))
json.dump(dict(rounds=ROUND_HEX, middle=MIDDLE_HEX, rim=RIM_HEX, road=ROAD_HEX, dash=DASH_HEX, mpp=mpp,
               centres=[[round(x, 2), round(y, 2)] for x, y in centres], zone_r=px(ZONE_R), ring_r=px(RING_R),
               road_w=px(ROAD_W), land_r=px(LAND_R), joins=[[p0.round(2).tolist(), p1.round(2).tolist()] for p0, p1 in joins]),
          open(f'{DEMO}/winter3.json', 'w'), indent=1)
print('written', GLB, ALBEDO, f'{DEMO}/winter3.json')
