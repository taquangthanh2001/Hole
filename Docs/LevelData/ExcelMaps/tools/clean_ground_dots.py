# -*- coding: utf-8 -*-
"""Removes the brown tree dots from the Map 1 ground texture (the trees stand there as models, the dots read as
holes in the grass). Reads the texture embedded in background_no_wall.glb, paints every dot over with the grass or
concrete around it, and writes background/Source~/background_no_wall_albedo.png, which GlbModelBuilder uses in
place of the embedded texture. Also writes Temp/tree_spots.json (texture dots turned 180 degrees, as Temp/ground_top.png)."""
import json, struct, sys
import cv2, numpy as np

GLB = 'Assets/Art/map01_khu_cong_nghiep/background/background_no_wall.glb'
OUT = 'Assets/Art/map01_khu_cong_nghiep/background/Source~/background_no_wall_albedo.png'

raw = open(GLB, 'rb').read()
n = struct.unpack_from('<I', raw, 12)[0]
gltf = json.loads(raw[20:20 + n]); bin_start = 20 + n + 8
view = gltf['bufferViews'][gltf['images'][0]['bufferView']]
data = raw[bin_start + view.get('byteOffset', 0): bin_start + view.get('byteOffset', 0) + view['byteLength']]
im = cv2.imdecode(np.frombuffer(data, np.uint8), cv2.IMREAD_UNCHANGED)
alpha = im[..., 3] if im.shape[2] == 4 else None
bgr = im[..., :3].copy()

hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV)
H, S, V = [hsv[..., i].astype(int) for i in range(3)]
b, g, r = [bgr[..., i].astype(int) for i in range(3)]
grass = ((g > r + 15) & (g > b + 30)).astype(np.uint8)
near = cv2.dilate(grass, np.ones((25, 25), np.uint8))
brown = ((H <= 28) & (S > 35) & (V > 25) & (V < 200) & (near > 0) & ~(g > r + 5)).astype(np.uint8)
brown = cv2.morphologyEx(brown, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
cnt, lab, st, cen = cv2.connectedComponentsWithStats(brown)
mask = np.zeros(brown.shape, np.uint8); spots = []
for i in range(1, cnt):
    x, y, w, h, a = st[i]
    if 50 <= a <= 2500 and .45 < w / max(1, h) < 2.2 and a / (w * h) > .4:
        spots.append(cen[i]); mask[lab == i] = 255
# Faint dots too: blobs on the grass clearly darker than the grass around them.
gmask = cv2.dilate(grass, np.ones((5, 5), np.uint8))
_w = (grass > 0).astype(np.float32)
gv = cv2.blur(V.astype(np.float32) * _w, (61, 61)) / np.maximum(cv2.blur(_w, (61, 61)), 1e-3)
dark = ((gmask > 0) & (V < gv.astype(int) - 22)).astype(np.uint8)
dark = cv2.morphologyEx(dark, cv2.MORPH_OPEN, np.ones((5, 5), np.uint8))
c2, l2, s2, e2 = cv2.connectedComponentsWithStats(dark)
for i in range(1, c2):
    x, y, w, h, a_ = s2[i]
    if 40 <= a_ <= 1500 and .45 < w / max(1, h) < 2.2 and a_ / (w * h) > .4 and mask[l2 == i].max() == 0:
        mask[l2 == i] = 255
# The dots have a soft dark rim and a shadow: grow the mask so none of it is left.
mask = cv2.dilate(mask, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (17, 17)))
# Fill every masked pixel from the nearest clean pixel (keeps grass on grass and concrete on concrete), then smooth
# inside the patch with the local average of clean pixels of the same kind, so no seam or smear is left.
_, lbl = cv2.distanceTransformWithLabels((mask == 0).astype(np.uint8) * 255 ^ 255, cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
ys, xs = np.nonzero(mask == 0)
lut = np.zeros((lbl.max() + 1, 2), np.int32)
# label k (1-based) is the k-th zero pixel of the input (= clean pixel) in raster order
lut[1:len(ys) + 1, 0], lut[1:len(ys) + 1, 1] = ys, xs
ny, nx = lut[lbl, 0], lut[lbl, 1]
clean = bgr[ny, nx]
# Grass unless the pixel under the dot is itself pale concrete (the dots sit on grass, some touch a curb).
kind = ~((S < 60) & (V > 150))
w_g = ((grass > 0) & (mask == 0)).astype(np.float32); w_c = ((grass == 0) & (mask == 0)).astype(np.float32)
def avg(w):
    num = cv2.blur(bgr.astype(np.float32) * w[..., None], (41, 41)); den = cv2.blur(w, (41, 41))[..., None]
    return num / np.maximum(den, 1e-3)
fill = np.where(kind[..., None] > 0, avg(w_g), avg(w_c))
m = mask > 0
clean = clean.astype(np.float32); clean[m] = fill[m] * .85 + clean[m] * .15
m3 = (cv2.GaussianBlur(mask, (0, 0), 3) / 255.0)[..., None]
clean = np.clip(cv2.GaussianBlur(clean, (0, 0), 1.2) * m3 + bgr * (1 - m3), 0, 255).astype(np.uint8)
out = np.dstack([clean, alpha]) if alpha is not None else clean
cv2.imwrite(OUT, out)
h, w = mask.shape
json.dump([[float(w - 1 - x), float(h - 1 - y)] for x, y in spots], open('Temp/tree_spots.json', 'w'))
print('dots removed', len(spots), 'texture', w, h, '->', OUT)
