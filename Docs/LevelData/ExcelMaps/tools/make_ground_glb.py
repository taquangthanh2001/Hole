# -*- coding: utf-8 -*-
"""Ground model from a straight-down picture of the island (water around it in one flat blue): a flat slab 1 m thick
whose top is the island's outline, the picture laid on it as texture. Same conventions as the Map 1 ground model, so
every later step (make_ground_top, detect_ground, ground_tiles, layout) reads it the same way:
  texture = picture turned 180 degrees, u = 0.5 + x / sizeX, v = 0.5 + z / sizeZ.

  python make_ground_glb.py <ground_top.png> <out.glb> --area 26000
(--area: land area in square metres; the picture's scale is chosen to give it.)
"""
import argparse, json, math, struct
import cv2, numpy as np

ap = argparse.ArgumentParser()
ap.add_argument('picture'); ap.add_argument('out')
ap.add_argument('--area', type=float, default=26000)
ap.add_argument('--size', type=int, default=2048, help='texture size')
ap.add_argument('--parts', action='store_true', help='keep every piece of land (islands cut apart by channels), not only the largest')
ap.add_argument('--texture', help='another picture (same framing) to lay on the model; the outline still comes from the first')
args = ap.parse_args()

img = cv2.imread(args.picture)
img = cv2.resize(img, (args.size, args.size), interpolation=cv2.INTER_CUBIC)
S = args.size
b, g, r = [img[..., i].astype(int) for i in range(3)]
water = (b > 180) & (r < 90) & (g > 80) & (g < 190) & (b - r > 120)
land = (~water).astype(np.uint8)
land = cv2.morphologyEx(land, cv2.MORPH_OPEN, np.ones((9, 9), np.uint8))
n, lab, st, _ = cv2.connectedComponentsWithStats(land)
land = ((lab > 0) & (st[lab, 4] > .01 * st[1:, 4].sum())).astype(np.uint8) if args.parts else (lab == 1 + int(np.argmax(st[1:, 4]))).astype(np.uint8)
land = cv2.morphologyEx(land, cv2.MORPH_CLOSE, np.ones((15, 15), np.uint8))
mpp = math.sqrt(args.area / land.sum())
size_m = S * mpp
def smooth_poly(c):
    # Smooth the outline a little, then keep about one point per 2 picture pixels of wobble.
    c = c[:, 0, :].astype(np.float32)
    k = 6; gk = np.exp(-.5 * (np.arange(-3 * k, 3 * k + 1) / k) ** 2); gk /= gk.sum()
    pad = np.vstack([c[-3 * k:], c, c[:3 * k]])
    c = np.stack([np.convolve(pad[:, i], gk, 'valid') for i in range(2)], 1).astype(np.float32)
    return [tuple(q) for q in cv2.approxPolyDP(c.reshape(-1, 1, 2), 1.5, True)[:, 0, :].astype(float)]
cs, hier = cv2.findContours(land, cv2.RETR_CCOMP, cv2.CHAIN_APPROX_NONE)
total = land.sum()
outers = sorted((i for i in range(len(cs)) if hier[0][i][3] < 0), key=lambda i: -cv2.contourArea(cs[i]))
outers = [i for i in outers if cv2.contourArea(cs[i]) > .01 * total] if args.parts else outers[:1]
land = np.zeros_like(land)
for oi in outers:
    cv2.drawContours(land, cs, oi, 1, -1)
    # Holes: sea inside the island (a ring island's lake), when bigger than 1% of the land. The slab gets the same holes.
    for i in range(len(cs)):
        if hier[0][i][3] == oi and cv2.contourArea(cs[i]) > .01 * total: cv2.drawContours(land, cs, i, 0, -1)
mpp = math.sqrt(args.area / land.sum())
size_m = S * mpp

# Picture pixel -> world: the picture is the top view as the camera sees it; the model is laid turned 180 degrees,
# so the texture is the picture turned 180 and texture (u, v) = (1 - px / S, 1 - py / S).
def uv_of(p): return (1 - p[0] / S, 1 - p[1] / S)
def xz_of(p):
    u, v = uv_of(p); return ((u - .5) * size_m, (v - .5) * size_m)

def area2(pts): return sum(pts[i][0] * pts[(i + 1) % len(pts)][1] - pts[(i + 1) % len(pts)][0] * pts[i][1] for i in range(len(pts)))
def crosses(p, q, loops):
    def ccw(a, b, c): return (c[1] - a[1]) * (b[0] - a[0]) > (b[1] - a[1]) * (c[0] - a[0])
    for L in loops:
        for i in range(len(L)):
            a, b = L[i], L[(i + 1) % len(L)]
            if a in (p, q) or b in (p, q): continue
            if ccw(p, a, b) != ccw(q, a, b) and ccw(p, q, a) != ccw(p, q, b): return True
    return False
def inside(p, a, b_, c_):
    def s(p1, p2, p3): return (p1[0] - p3[0]) * (p2[1] - p3[1]) - (p2[0] - p3[0]) * (p1[1] - p3[1])
    d1, d2, d3 = s(p, a, b_), s(p, b_, c_), s(p, c_, a)
    return not ((d1 < 0 or d2 < 0 or d3 < 0) and (d1 > 0 or d2 > 0 or d3 > 0))
P, UV, NR, I = [], [], [], []
n_out = n_holes = n_tris = 0
for oi in outers:
    outer = smooth_poly(cs[oi])
    holes = [smooth_poly(cs[i]) for i in range(len(cs)) if hier[0][i][3] == oi and cv2.contourArea(cs[i]) > .01 * total]
    if area2(outer) < 0: outer = outer[::-1]
    holes = [h[::-1] if area2(h) > 0 else h for h in holes]      # holes turn the other way
    # One polygon: each hole joined to the outline by a cut (two copies of the cut's ends).
    pts = list(outer)
    for h in sorted(holes, key=lambda h: -max(q[0] for q in h)):
        m = max(range(len(h)), key=lambda i: h[i][0]); hp = h[m]
        for k_ in sorted(range(len(pts)), key=lambda i: math.dist(pts[i], hp)):
            if not crosses(pts[k_], hp, [pts] + holes): break
        pts = pts[:k_ + 1] + h[m:] + h[:m + 1] + pts[k_:]
    # Ear clipping (counter-clockwise polygon in picture coordinates).
    idx = list(range(len(pts))); tris = []
    guard = 0
    while len(idx) > 3 and guard < 100000:
        guard += 1
        for i in range(len(idx)):
            a, b_, c_ = idx[i - 1], idx[i], idx[(i + 1) % len(idx)]
            A, B, C = pts[a], pts[b_], pts[c_]
            if (B[0] - A[0]) * (C[1] - A[1]) - (B[1] - A[1]) * (C[0] - A[0]) <= 0: continue
            if any(inside(pts[j], A, B, C) for j in idx if j not in (a, b_, c_) and pts[j] not in (A, B, C)): continue
            tris.append((a, b_, c_)); idx.pop(i); break
        else: break
    if len(idx) == 3: tris.append(tuple(idx))
    o = len(P)
    for p in pts:                                         # top, y = 0
        x, z = xz_of(p); P.append((x, 0, z)); UV.append(uv_of(p)); NR.append((0, 1, 0))
    # Picture is CCW with y down = clockwise seen from above in world after the flips; keep faces up by testing.
    for a, b_, c_ in tris:
        pa, pb, pc = np.array(P[o + a]), np.array(P[o + b_]), np.array(P[o + c_])
        I += [o + a, o + b_, o + c_] if np.cross(pb - pa, pc - pa)[1] > 0 else [o + a, o + c_, o + b_]
    # Sides: a quad per edge of the outline and of each hole down to y = -1, facing the sea (away from this piece's
    # middle for its outline, towards a hole's middle for a hole).
    ox, oz = np.mean([xz_of(q) for q in outer], 0)
    for loop, is_hole in [(outer, False)] + [(h, True) for h in holes]:
        cx_, cz_ = np.mean([xz_of(q) for q in loop], 0)
        for i in range(len(loop)):
            j = (i + 1) % len(loop)
            base = len(P)
            for q, y in ((loop[i], 0), (loop[j], 0), (loop[j], -1), (loop[i], -1)):
                x, z = xz_of(q); P.append((x, y, z)); UV.append(uv_of(q)); NR.append((0, 0, 0))
            a, b_, c_, d = base, base + 1, base + 2, base + 3
            pa, pb, pc = np.array(P[a]), np.array(P[b_]), np.array(P[c_])
            nrm = np.cross(pb - pa, pc - pa); mid = (pa + pb) / 2
            out = np.array([cx_ - mid[0], 0, cz_ - mid[2]]) if is_hole else np.array([mid[0] - ox, 0, mid[2] - oz])
            if np.dot(nrm, out) < 0: I += [a, c_, b_, a, d, c_]
            else: I += [a, b_, c_, a, c_, d]
            nn = nrm / (np.linalg.norm(nrm) + 1e-9) * (1 if np.dot(nrm, out) >= 0 else -1)
            for k_ in range(4): NR[base + k_] = tuple(nn)
    n_out += 1; n_holes += len(holes); n_tris += len(tris)

# Four loose vertices at the picture's corners (in no triangle): the model's box is then the whole picture, as for a
# full slab, so the tools that centre and size a model by its box place this ground exactly like the Map 1 one.
for q in ((0, 0), (S, 0), (S, S), (0, S)):
    x, z = xz_of(q); P.append((x, -1, z)); UV.append(uv_of(q)); NR.append((0, -1, 0))
tex = cv2.rotate(cv2.resize(cv2.imread(args.texture), (S, S), interpolation=cv2.INTER_AREA) if args.texture else img, cv2.ROTATE_180)
ok, png = cv2.imencode('.png', tex); png = png.tobytes()
P = np.array(P, np.float32); UV = np.array(UV, np.float32); NR = np.array(NR, np.float32); I = np.array(I, np.uint32)
blobs = [P.tobytes(), NR.tobytes(), UV.tobytes(), I.tobytes(), png]
offs, bin_ = [], b''
for bl in blobs:
    offs.append(len(bin_)); bin_ += bl + b'\0' * ((4 - len(bl) % 4) % 4)
gltf = {
    'asset': {'version': '2.0'}, 'scene': 0, 'scenes': [{'nodes': [0]}], 'nodes': [{'mesh': 0, 'name': 'geometry_0'}],
    'meshes': [{'primitives': [{'attributes': {'POSITION': 0, 'NORMAL': 1, 'TEXCOORD_0': 2}, 'indices': 3, 'material': 0}]}],
    'materials': [{'pbrMetallicRoughness': {'baseColorTexture': {'index': 0}, 'metallicFactor': 0, 'roughnessFactor': 1}}],
    'textures': [{'source': 0}], 'images': [{'bufferView': 4, 'mimeType': 'image/png'}],
    'buffers': [{'byteLength': len(bin_)}],
    'bufferViews': [{'buffer': 0, 'byteOffset': offs[i], 'byteLength': len(blobs[i])} for i in range(5)],
    'accessors': [
        {'bufferView': 0, 'componentType': 5126, 'count': len(P), 'type': 'VEC3', 'min': P.min(0).tolist(), 'max': P.max(0).tolist()},
        {'bufferView': 1, 'componentType': 5126, 'count': len(NR), 'type': 'VEC3'},
        {'bufferView': 2, 'componentType': 5126, 'count': len(UV), 'type': 'VEC2'},
        {'bufferView': 3, 'componentType': 5125, 'count': len(I), 'type': 'SCALAR'}],
}
js = json.dumps(gltf).encode(); js += b' ' * ((4 - len(js) % 4) % 4)
out = struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(bin_)) + struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(bin_), 0x004E4942) + bin_
open(args.out, 'wb').write(out)
print(f'ground {size_m:.1f} m square picture, {mpp:.3f} m/px, land {land.sum() * mpp * mpp:.0f} m2, {n_out} pieces, {n_holes} holes, {len(I) // 3} triangles')
