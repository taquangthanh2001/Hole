# -*- coding: utf-8 -*-
"""Map 5 (zoo) level 1 ground from the user's sketch (2026-12-03): a ring island ("vành khuyên") round a round lake,
cut into 5 equal zones by 5 straight roads from the inner ring road to the outer one (one pointing up). A road (dark,
white dashes) runs round both edges, with a rim of land outside it for the pine trees. About the size of Map 10 A,
on the same 299.3 m ground square.

Writes the ground model (background_no_wall_05.glb; the old one kept in background/Source~/before_ring5/), the built
albedo, LayoutDemo/<map>/ground_ring5.png and ring5.json (colours and geometry in pixels of the 2048 picture, the
same pixels as Temp/ground_top.png), for the layout.

  python make_ground_ring5.py [map05_vuon_thu]
"""
import json, math, os, shutil, subprocess, sys
import cv2, numpy as np

MAP = sys.argv[1] if len(sys.argv) > 1 else 'map05_vuon_thu'
NN = MAP[3:5]
ART = f'Assets/Art/{MAP}'
GLB = f'{ART}/background/background_no_wall_{NN}.glb'
KEEP = f'{ART}/background/Source~/before_ring5/background_no_wall_{NN}.glb'
ALBEDO = f'{ART}/Built/background_no_wall_{NN}/background_no_wall_{NN}_albedo.png'
DEMO = f'Docs/LevelData/LayoutDemo/{MAP}'
S, GROUND_M = 2048, 299.3
mpp = GROUND_M / S

OUT_R = 142.0          # the shore (136 until 2026-12-04, when more fountains, castles and safari centres came)
LAKE_R = 42.0          # the lake in the middle
ROAD_W = 8.0
RIM_OUT, RIM_IN = 8.0, 5.0             # land outside the outer road (the pine trees) and between the lake and the inner road
OUT_ROAD = OUT_R - RIM_OUT - ROAD_W / 2              # middle line of each ring road
IN_ROAD = LAKE_R + RIM_IN + ROAD_W / 2
SPOKES = [math.radians(-90 + 72 * k) for k in range(5)]   # picture angles (y down): the first points up
DASH_W, DASH_L, DASH_GAP = .9, 3.5, 2.6

def hexbgr(h): return (int(h[5:7], 16), int(h[3:5], 16), int(h[1:3], 16))
# The sketch's purples (none of them blue enough to be taken for the sea), the rims, the road and its dashes.
ZONE_HEX = ['#e6ddf5', '#cbb5e8', '#b99fe0', '#a688d4', '#9068c0']
RIM_HEX, ROAD_HEX, DASH_HEX = '#f2edfa', '#5a2d6e', '#fbf8fd'
px = lambda m: m / mpp
cx, cy = S / 2, S / 2
up = 4
def P(x, y): return (int(round(x * up * 8)), int(round(y * up * 8)))
def circ(img, r, col, th=-1): cv2.circle(img, P(cx, cy), int(round(r * up * 8)), col, th, cv2.LINE_AA, 3)
def line(img, a, b, col, w): cv2.line(img, P(*a), P(*b), col, max(1, int(round(w * up))), cv2.LINE_AA, 3)

# ------------------------------------------------------------------ the island (a ring) and the picture
land = np.zeros((S, S), np.uint8)
yy, xx = np.mgrid[0:S, 0:S]
rr = np.hypot(xx + .5 - cx, yy + .5 - cy) * mpp
land = (rr <= OUT_R) & (rr >= LAKE_R)
area = float(land.sum()) * mpp * mpp
print(f'island {area:.0f} m2, {2 * OUT_R:.0f} m across, lake {2 * LAKE_R:.0f} m')

img = np.zeros((S * up, S * up, 3), np.uint8); img[:] = hexbgr(RIM_HEX)
circ(img, px(OUT_ROAD + ROAD_W / 2), hexbgr(ROAD_HEX))
# The five zones: sectors between the two ring roads (drawn as polygons, then the inner road and rim over them).
for k in range(5):
    a0, a1 = SPOKES[k], SPOKES[(k + 1) % 5] + (2 * math.pi if k == 4 else 0)
    t = np.linspace(a0, a1, 200)
    poly = [(cx + math.cos(a) * px(OUT_ROAD - ROAD_W / 2), cy + math.sin(a) * px(OUT_ROAD - ROAD_W / 2)) for a in t] + [(cx, cy)]
    cv2.fillPoly(img, [np.array([P(*p) for p in poly], np.int32)], hexbgr(ZONE_HEX[k]), cv2.LINE_AA, 3)
circ(img, px(IN_ROAD + ROAD_W / 2), hexbgr(ROAD_HEX))
circ(img, px(IN_ROAD - ROAD_W / 2), hexbgr(RIM_HEX))
spokes = []
for a in SPOKES:
    p0 = (cx + math.cos(a) * px(IN_ROAD), cy + math.sin(a) * px(IN_ROAD))
    p1 = (cx + math.cos(a) * px(OUT_ROAD), cy + math.sin(a) * px(OUT_ROAD))
    spokes.append((p0, p1)); line(img, p0, p1, hexbgr(ROAD_HEX), px(ROAD_W))
def dashes(pts, closed):
    pts = np.asarray(pts, float); loop = np.vstack([pts, pts[:1]]) if closed else pts
    cum = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(loop, axis=0).T))])
    s = px(DASH_GAP) / 2
    while s + px(DASH_L) <= cum[-1]:
        a = (np.interp(s, cum, loop[:, 0]), np.interp(s, cum, loop[:, 1])); e = s + px(DASH_L)
        b = (np.interp(e, cum, loop[:, 0]), np.interp(e, cum, loop[:, 1]))
        line(img, a, b, hexbgr(DASH_HEX), px(DASH_W)); s += px(DASH_L + DASH_GAP)
for R in (OUT_ROAD, IN_ROAD):
    t = np.linspace(0, 2 * math.pi, 1440, endpoint=False)
    dashes(np.c_[cx + np.cos(t) * px(R), cy + np.sin(t) * px(R)], True)
for p0, p1 in spokes:
    d = np.subtract(p1, p0); d = d / np.linalg.norm(d)
    dashes([np.add(p0, d * px(ROAD_W / 2 + 1)), np.subtract(p1, d * px(ROAD_W / 2 + 1))], False)
img = cv2.resize(img, (S, S), interpolation=cv2.INTER_AREA)
WATER = (255, 140, 10)
img[~land] = WATER

# ------------------------------------------------------------------ the model
if not os.path.exists(KEEP):
    os.makedirs(os.path.dirname(KEEP), exist_ok=True); shutil.copy(GLB, KEEP)
os.makedirs('Temp', exist_ok=True)
outline = np.zeros((S, S, 3), np.uint8); outline[:] = WATER; outline[land] = (120, 200, 140)
cv2.imwrite('Temp/ring5_outline.png', outline)
cv2.imwrite('Temp/ring5_paint.png', img)
subprocess.run([sys.executable, '-I', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'make_ground_glb.py'),
                'Temp/ring5_outline.png', GLB, '--area', str(area), '--texture', 'Temp/ring5_paint.png'], check=True)
os.makedirs(os.path.dirname(ALBEDO), exist_ok=True)
cv2.imwrite(ALBEDO, cv2.rotate(img, cv2.ROTATE_180))
os.makedirs(DEMO, exist_ok=True)
cv2.imwrite(f'{DEMO}/ground_ring5.png', cv2.resize(img, (1024, 1024), interpolation=cv2.INTER_AREA))
json.dump(dict(zones=ZONE_HEX, rim=RIM_HEX, road=ROAD_HEX, dash=DASH_HEX, mpp=mpp, centre=[cx, cy],
               out_r=px(OUT_R), lake_r=px(LAKE_R), out_road=px(OUT_ROAD), in_road=px(IN_ROAD), road_w=px(ROAD_W),
               spokes=[math.degrees(a) for a in SPOKES]), open(f'{DEMO}/ring5.json', 'w'), indent=1)
print('written', GLB, ALBEDO, f'{DEMO}/ring5.json')
