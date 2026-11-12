# -*- coding: utf-8 -*-
"""Step 1 of a map from models: the straight-down picture of the ground model that every later step reads.
Takes the texture of the ground .glb (its UVs map linearly onto the slab), turns it 180 degrees (the ground is placed
turned 180 so it faces the camera as in the demo) and paints everything outside the model's top outline pure blue.
Writes Temp/ground_top.png and Temp/ground_top.json (metresX, metresZ: the model's size).

  python Docs/LevelData/ExcelMaps/tools/make_ground_top.py [path/to/background_no_wall.glb]
"""
import json, struct, sys
from collections import Counter
import cv2, numpy as np

GLB = sys.argv[1] if len(sys.argv) > 1 else 'Assets/Art/map01_khu_cong_nghiep/background/background_no_wall.glb'
raw = open(GLB, 'rb').read()
n = struct.unpack_from('<I', raw, 12)[0]; js = json.loads(raw[20:20 + n]); bs = 20 + n + 8
def acc(i):
    a = js['accessors'][i]; v = js['bufferViews'][a['bufferView']]
    comp = {5126: '<f4', 5123: '<u2', 5125: '<u4'}[a['componentType']]; k = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}[a['type']]
    arr = np.frombuffer(raw, comp, a['count'] * k, bs + v.get('byteOffset', 0) + a.get('byteOffset', 0))
    return arr.reshape(-1, k) if k > 1 else arr
view = js['bufferViews'][js['images'][0]['bufferView']]
tex = cv2.imdecode(np.frombuffer(raw[bs + view.get('byteOffset', 0): bs + view.get('byteOffset', 0) + view['byteLength']], np.uint8), cv2.IMREAD_COLOR)
H, W = tex.shape[:2]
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
# Every edge loop of the top: the outline and the holes (a ring island's lake); filled together, the holes stay sea.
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
# Texture pixel of a UV (glTF: v down from the top), then the 180 degree turn.
polys = []
for loop in loops:
    uv = np.array([uvof[q] for q in loop]); polys.append(np.round(np.c_[W * (1 - uv[:, 0]), H * (1 - uv[:, 1])]).astype(np.int32))
img = cv2.rotate(tex, cv2.ROTATE_180)
mask = np.zeros((H, W), np.uint8); cv2.fillPoly(mask, polys, 1)
img[mask == 0] = (255, 0, 0)
cv2.imwrite('Temp/ground_top.png', img)
json.dump(dict(metresX=float(np.ptp(P[:, 0])), metresZ=float(np.ptp(P[:, 2]))), open('Temp/ground_top.json', 'w'))
print('ground', W, 'x', H, 'px, model', round(float(np.ptp(P[:, 0])), 2), 'x', round(float(np.ptp(P[:, 2])), 2), 'm')
