# -*- coding: utf-8 -*-
"""Map 10 ground in five zones (asked 2026-12-02, from the user's sketch): the island keeps its outline and size; inside
it a road runs round the edge and five straight roads run from the middle out to the five tips, cutting it into five
wedge-shaped zones, each its own green. The roads are dark olive with a white dashed line down the middle; a small
white flower marks each tip where the roads meet.

Writes the picture into the ground model's texture (background_no_wall_10.glb, the original kept as
background/Source~/before_zones5/), the same picture as the built albedo, and
LayoutDemo/<map>/zones5.json: the road network in metres (picture space of make_ground_top.py is worked out later by
the layout, from Temp/ground_top.png) and the colours, so the layout can find the zones by colour.

  python make_ground_zones5.py [map10_cong_vien_giai_tri]
"""
import json, math, os, shutil, struct, sys
import cv2, numpy as np

MAP = sys.argv[1] if len(sys.argv) > 1 else 'map10_cong_vien_giai_tri'
NN = MAP[3:5]
GLB = f'Assets/Art/{MAP}/background/background_no_wall_{NN}.glb'
KEEP = f'Assets/Art/{MAP}/background/Source~/before_zones5/background_no_wall_{NN}.glb'   # the old ground (see README there)
ALBEDO = f'Assets/Art/{MAP}/Built/background_no_wall_{NN}/background_no_wall_{NN}_albedo.png'
GROUND_M = 299.3                                            # the model's size in the level (groundSize)

# Colours of the sketch (BGR).
def hexbgr(h): return (int(h[5:7], 16), int(h[3:5], 16), int(h[1:3], 16))
ZONES = [hexbgr(h) for h in ('#d1e4b0', '#abd57e', '#86ba59', '#5d9946', '#206f39')]
ROAD, EDGE, DASH, WATER = hexbgr('#44591c'), hexbgr('#35481a'), hexbgr('#f5f9dd'), None
ROAD_W, RING_IN, DASH_W, DASH_L, DASH_GAP = 8.0, 2.5, .9, 3.5, 2.6   # metres

if not os.path.exists(KEEP):
    os.makedirs(os.path.dirname(KEEP), exist_ok=True); shutil.copy(GLB, KEEP)
# The island to paint on: the star with its odd side fixed (fix_star_outline.py) when it is there, else the old model.
STAR = f'Assets/Art/{MAP}/background/Source~/star_base.glb'
raw = open(STAR if os.path.exists(STAR) else KEEP, 'rb').read()
jl = struct.unpack('<I', raw[12:16])[0]
g = json.loads(raw[20:20 + jl])
bin_start = 20 + jl + 8
view_i = g['images'][0]['bufferView']
v = g['bufferViews'][view_i]
tex = cv2.imdecode(np.frombuffer(raw[bin_start + v.get('byteOffset', 0): bin_start + v.get('byteOffset', 0) + v['byteLength']], np.uint8), cv2.IMREAD_COLOR)
H, W = tex.shape[:2]
mpp = GROUND_M / W

# The island: everything that is not the sea blue.
b, gr, r = [tex[..., k].astype(int) for k in range(3)]
sea = (b > 180) & (r < 90) & (gr > 90) & (gr < 200)
land = ~sea
n, lab, stats, _ = cv2.connectedComponentsWithStats(land.astype(np.uint8), 8)
land = lab == 1 + int(np.argmax(stats[1:, cv2.CC_STAT_AREA]))
land = cv2.morphologyEx(land.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8)) > 0
inside = cv2.distanceTransform(land.astype(np.uint8), cv2.DIST_L2, 5) * mpp
ys, xs = np.nonzero(land)
cx, cy = xs.mean(), ys.mean()
# The five tips: farthest points of the outline from the middle, at least 50 degrees apart.
cnt = max(cv2.findContours(land.astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=cv2.contourArea)[:, 0, :]
rad = np.hypot(cnt[:, 0] - cx, cnt[:, 1] - cy); ang = np.degrees(np.arctan2(cnt[:, 1] - cy, cnt[:, 0] - cx))
tips = []
for i in np.argsort(-rad):
    if all(abs((ang[i] - ang[j] + 180) % 360 - 180) > 50 for j in tips): tips.append(i)
    if len(tips) == 5: break
def tip_middle(i):
    """The middle of a rounded tip: the mean direction of the outline points within 1 m of its farthest point."""
    near = (np.abs((ang - ang[i] + 180) % 360 - 180) < 25) & (rad > rad[i] - 1.0 / mpp)
    d = np.radians(ang[near]); return math.degrees(math.atan2(np.sin(d).mean(), np.cos(d).mean()))
tip_ang = sorted(math.radians(tip_middle(i)) for i in tips)

# The ring road: a band RING_IN..RING_IN+ROAD_W metres in from the shore; its middle line at RING_IN+ROAD_W/2.
ring = land & (inside >= RING_IN) & (inside < RING_IN + ROAD_W)
mid_r = RING_IN + ROAD_W / 2
inner = land & (inside >= RING_IN + ROAD_W)
# Where each spoke meets the ring's middle line: walk out from the middle towards the tip until that depth.
def out_to(a, depth):
    for s in np.arange(0, W, .5):
        x, y = cx + math.cos(a) * s, cy + math.sin(a) * s
        if not (0 <= x < W and 0 <= y < H) or inside[int(y), int(x)] < depth: return x, y
    return x, y
ends = [out_to(a, mid_r) for a in tip_ang]

img = np.zeros_like(tex); img[:] = tex[0, 0]                 # the sea as it was
img[sea] = tex[sea]
# Zones: the wedge between two neighbouring spokes (by angle round the middle).
yy, xx = np.mgrid[0:H, 0:W]
pa = np.arctan2(yy - cy, xx - cx)
zone = np.zeros((H, W), np.int8)
for k in range(5):
    a0, a1 = tip_ang[k], tip_ang[(k + 1) % 5]
    span = (a1 - a0) % (2 * math.pi)
    sel = ((pa - a0) % (2 * math.pi)) < span
    zone[sel] = k
# Colour order as the sketch seen from above (the model is placed turned 180): lightest top left, darker clockwise.
for k in range(5): img[land & (zone == k)] = ZONES[(k - 2) % 5]
# Roads: the ring and the five spokes, a darker rim along the shore outside the ring (as the sketch's outline).
img[land & (inside < RING_IN)] = EDGE
img[ring] = ROAD
road = ring.copy()
for x, y in ends:
    m = np.zeros((H, W), np.uint8)
    cv2.line(m, (int(round(cx)), int(round(cy))), (int(round(x)), int(round(y))), 1, max(1, int(round(ROAD_W / mpp))), cv2.LINE_AA)
    road |= (m > 0) & land
img[road] = ROAD
# Dashed middle lines: along the ring (the contour at mid_r) and along each spoke, from the middle outwards.
def dashes(poly, closed):
    pts = np.asarray(poly, float)
    if closed: pts = np.vstack([pts, pts[:1]])
    seg = np.hypot(*np.diff(pts, axis=0).T) * mpp
    cum = np.concatenate([[0], np.cumsum(seg)])
    period = DASH_L + DASH_GAP
    for s0 in np.arange(DASH_GAP / 2, cum[-1] - DASH_L, period):
        a_, b_ = np.interp([s0, s0 + DASH_L], cum, pts[:, 0]), np.interp([s0, s0 + DASH_L], cum, pts[:, 1])
        # Follow the line inside the dash (the ring bends).
        ss = np.linspace(s0, s0 + DASH_L, 6)
        line = np.stack([np.interp(ss, cum, pts[:, 0]), np.interp(ss, cum, pts[:, 1])], 1)
        cv2.polylines(img, [np.round(line * 4).astype(np.int32)], False, DASH, max(1, int(round(DASH_W / mpp))), cv2.LINE_AA, 2)
ring_mid = max(cv2.findContours((land & (inside >= mid_r)).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=cv2.contourArea)[:, 0, :]
ring_mid = cv2.approxPolyDP(ring_mid.reshape(-1, 1, 2).astype(np.float32), 1.0, True)[:, 0, :]
dashes(ring_mid, True)
hub = ROAD_W / 2 / mpp                                      # no dashes over the crossing in the middle
for x, y in ends:
    d = math.hypot(x - cx, y - cy); ux, uy = (x - cx) / d, (y - cy) / d
    dashes([(cx + ux * hub, cy + uy * hub), (x - ux * hub, y - uy * hub)], False)
# A small white flower where each spoke meets the ring.
for x, y in ends:
    for k in range(8):
        a_ = k * math.pi / 4
        cv2.ellipse(img, (int(x + math.cos(a_) * 1.6 / mpp), int(y + math.sin(a_) * 1.6 / mpp)), (int(1.3 / mpp), int(.7 / mpp)),
                    math.degrees(a_), 0, 360, DASH, -1, cv2.LINE_AA)
    cv2.circle(img, (int(x), int(y)), int(1.0 / mpp), hexbgr('#f2d24b'), -1, cv2.LINE_AA)
# Soften the shore line a touch (the old texture's outline was anti-aliased).
edge = cv2.dilate(land.astype(np.uint8), np.ones((3, 3), np.uint8)) - cv2.erode(land.astype(np.uint8), np.ones((3, 3), np.uint8))
img[edge > 0] = cv2.GaussianBlur(img, (5, 5), 0)[edge > 0]

ok, png = cv2.imencode('.png', img)
png = png.tobytes()
# New glb: the texture is the buffer's last view (checked); the views after it, if any, move with it.
blob = bytearray(raw[bin_start:bin_start + g['buffers'][0]['byteLength']])
off, old_len = v.get('byteOffset', 0), v['byteLength']
assert all(x.get('byteOffset', 0) < off for i, x in enumerate(g['bufferViews']) if i != view_i), 'texture is not the last view'
blob = blob[:off] + png
while len(blob) % 4: blob += b'\0'
v['byteLength'] = len(png); g['buffers'][0]['byteLength'] = len(blob)
js = json.dumps(g, separators=(',', ':')).encode()
while len(js) % 4: js += b' '
out = b'glTF' + struct.pack('<II', 2, 12 + 8 + len(js) + 8 + len(blob)) + struct.pack('<I', len(js)) + b'JSON' + js + struct.pack('<I', len(blob)) + b'BIN\0' + bytes(blob)
open(GLB, 'wb').write(out)
cv2.imwrite(ALBEDO, img)
os.makedirs(f'Docs/LevelData/LayoutDemo/{MAP}', exist_ok=True)
cv2.imwrite(f'Docs/LevelData/LayoutDemo/{MAP}/ground_zones5.png', cv2.resize(img, (1024, 1024), interpolation=cv2.INTER_AREA))
json.dump(dict(zones=['#d1e4b0', '#abd57e', '#86ba59', '#5d9946', '#206f39'], road='#44591c', edge='#35481a', dash='#f5f9dd',
               road_w=ROAD_W, ring_in=RING_IN, mpp_texture=mpp),
          open(f'Docs/LevelData/LayoutDemo/{MAP}/zones5.json', 'w'), indent=1)
print(f'island {land.sum() * mpp * mpp:.0f} m2, tips at', [round(math.degrees(a)) for a in tip_ang], 'glb', len(out), 'bytes')
