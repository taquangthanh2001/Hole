# -*- coding: utf-8 -*-
"""Map 10's island is a five-point star, but one side between two tips bulged outwards instead of curving in like the
other four (seen 2026-12-02). This rebuilds the outline: the five tips stay where they are, and the odd side takes the
average shape of the four good sides (radius along the side, as a share of its tips' radius). Writes a top-view picture
of the fixed island (flat land, sea blue) and turns it into the ground model with make_ground_glb.py, at the same
size as before (299.3 m), as background/Source~/star_base.glb: make_ground_zones5.py paints the zones on it.

  python fix_star_outline.py   (needs Temp/ground_land.png and Temp/ground_top.json from make_ground_top/detect_ground)
"""
import json, math, os, subprocess, sys
import cv2, numpy as np

MAP = 'map10_cong_vien_giai_tri'
OUT_GLB = f'Assets/Art/{MAP}/background/Source~/star_base.glb'
land = cv2.imread('Temp/ground_land.png', 0) > 0
shot = json.load(open('Temp/ground_top.json'))
H, W = land.shape; mpp = shot['metresX'] / W
ys, xs = np.nonzero(land); cx, cy = xs.mean(), ys.mean()

def radius(t):
    """Distance from the middle to the shore along angle t (the last land pixel on the ray)."""
    r = 0.0
    for s in np.arange(0, W, .5):
        x, y = int(cx + math.cos(t) * s), int(cy + math.sin(t) * s)
        if not (0 <= x < W and 0 <= y < H): break
        if land[y, x]: r = s
    return r
cnt = max(cv2.findContours(land.astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=cv2.contourArea)[:, 0, :]
rad = np.hypot(cnt[:, 0] - cx, cnt[:, 1] - cy); ang = np.arctan2(cnt[:, 1] - cy, cnt[:, 0] - cx)
tips = []
for i in np.argsort(-rad):
    if all(abs((math.degrees(ang[i] - ang[j]) + 180) % 360 - 180) > 50 for j in tips): tips.append(i)
    if len(tips) == 5: break
tips = sorted(tips, key=lambda i: ang[i])
ta = [float(ang[i]) for i in tips]; tr = [float(rad[i]) for i in tips]
N = 300
T = np.linspace(0, 1, N, endpoint=False)
prof = []
for k in range(5):
    a0, span = ta[k], (ta[(k + 1) % 5] - ta[k]) % (2 * math.pi)
    ref = lambda t: tr[k] + (tr[(k + 1) % 5] - tr[k]) * t
    prof.append(np.array([radius(a0 + span * t) / ref(t) for t in T]))
score = [p[N // 5: 4 * N // 5].mean() for p in prof]     # the middle of each side: how far it comes out
bad = int(np.argmax(score))
good = [p for k, p in enumerate(prof) if k != bad]
print('side depth (radius share in the middle):', [round(s, 3) for s in score], '-> fixing side', bad)
avg = np.mean(good, axis=0)
prof[bad] = avg
if '--regular' in sys.argv:
    # A regular star (asked 2026-12-02, "not balanced"): tips 72 degrees apart, one pointing up, all at the same radius,
    # the middle of the map as its centre, every side the same shape and symmetric (mean of the sides, then of each
    # side with its mirror image).
    avg = np.mean(prof, axis=0)
    avg = (avg + avg[(N - np.arange(N)) % N]) / 2
    prof = [avg] * 5
    tr = [float(np.mean(tr))] * 5
    ta = [math.radians(-90 + 72 * k) for k in range(5)]
    # Centred on its own box, not on the star's middle: a star with a tip up is taller above its middle (R) than below
    # (R cos 36), and a 155 m tip would pass the 150 m edge of the ground picture.
    cx, cy = W / 2, H / 2 + tr[0] * (1 - math.cos(math.radians(36))) / 2
    print('regular star: tip radius %.1f m' % (tr[0] * mpp))
# The fixed outline: each side's profile times its tips' radius, joined round the middle.
pts = []
for k in range(5):
    a0, span = ta[k], (ta[(k + 1) % 5] - ta[k]) % (2 * math.pi)
    for t, p in zip(T, prof[k]):
        r = p * (tr[k] + (tr[(k + 1) % 5] - tr[k]) * t)
        pts.append((cx + math.cos(a0 + span * t) * r, cy + math.sin(a0 + span * t) * r))
pts = np.array(pts, np.float32)
# Smooth a touch where the averaged side meets its neighbours.
k_ = 4; g = np.exp(-.5 * (np.arange(-3 * k_, 3 * k_ + 1) / k_) ** 2); g /= g.sum()
pad = np.vstack([pts[-3 * k_:], pts, pts[:3 * k_]])
pts = np.stack([np.convolve(pad[:, i], g, 'valid') for i in range(2)], 1)
fixed = np.zeros((H, W), np.uint8)
cv2.fillPoly(fixed, [np.round(pts * 8).astype(np.int32)], 1, cv2.LINE_AA, 3)
pic = np.zeros((H, W, 3), np.uint8); pic[:] = (255, 140, 10); pic[fixed > 0] = (120, 200, 140)
os.makedirs('Temp', exist_ok=True)
cv2.imwrite('Temp/star_fixed_top.png', pic)
cmp_ = cv2.cvtColor((land * 255).astype(np.uint8), cv2.COLOR_GRAY2BGR); cmp_[(fixed > 0) & ~land] = (0, 200, 0); cmp_[(fixed == 0) & land] = (0, 0, 255)
cv2.imwrite(f'Docs/LevelData/LayoutDemo/{MAP}/star_fix_compare.png', cv2.resize(cmp_, (800, 800), interpolation=cv2.INTER_AREA))
area = float(fixed.sum()) * mpp * mpp
print(f'land {land.sum() * mpp * mpp:.0f} m2 -> {area:.0f} m2')
subprocess.run([sys.executable, '-I', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'make_ground_glb.py'),
                'Temp/star_fixed_top.png', OUT_GLB, '--area', str(area)], check=True)
print('written', OUT_GLB)
