# -*- coding: utf-8 -*-
"""Sharp ground that stays true to the picture (replaces ground_tiles_auto.py, which broke thin lines and corners).

Every pixel gets the colour of the flat area or line it belongs to: a blurred edge pixel may only take a colour that is
really present (a flat spot or the middle of a line) within a few pixels, so no false rims appear and thin lines stay
whole. The labels are made at 4x, lightly smoothed, and stored as distance maps. Same outputs and shader as
ground_tiles_auto.py (surfaces_sdf_a/b.png, surfaces.json, Source~/ground_tiles_check.png; detail tiles are kept).

  python ground_tiles_sharp.py map10_cong_vien_giai_tri [--merge 5] [--check-only out.png]
"""
import argparse, glob, json, os, struct, sys
import cv2, numpy as np

ap = argparse.ArgumentParser()
ap.add_argument('map')
ap.add_argument('--merge', type=float, default=5.0, help='Lab distance under which two colours are one surface')
ap.add_argument('--smooth', type=float, default=.7, help='edge smoothing, picture pixels')
ap.add_argument('--boost', type=float, default=1.0, help='local contrast: brings 1-2 pixel lines back to their full colour')
ap.add_argument('--check-only', help='write only the comparison picture, here')
ap.add_argument('--dark', type=float, default=0, help='draw thin dark lines this much darker than both sides (try 4)')
ap.add_argument('--soft', action='store_true', help='pictures full of pavers (Maps 2, 8): areas only, the pavers come back through detail_ratio.png')
a = ap.parse_args()
if a.soft: a.boost, a.smooth = 0.0, 2.0
if a.dark: a.boost = 0.0
ART = f'Assets/Art/{a.map}/background'
OUT = ART + '/GroundTiles'
UP, RANGE, MAXS, REACH = 4, 8.0, 8, 4

d = open(sorted(glob.glob(f'{ART}/background_no_wall*.glb'))[0], 'rb').read()
jl = struct.unpack('<I', d[12:16])[0]
g = json.loads(d[20:20 + jl])
v = g['bufferViews'][g['images'][0]['bufferView']]
o = 28 + jl + v.get('byteOffset', 0)
im = cv2.imdecode(np.frombuffer(d[o:o + v['byteLength']], np.uint8), cv2.IMREAD_COLOR)
H, W = im.shape[:2]


def to_lab(x): return cv2.cvtColor(x.astype(np.float32) / 255, cv2.COLOR_BGR2LAB)


b, gg, r = [im[..., i].astype(int) for i in range(3)]
water = (b > 180) & (r < 90) & (gg > 80) & (gg < 190) & (b - r > 120)
land = cv2.morphologyEx((~water).astype(np.uint8), cv2.MORPH_OPEN, np.ones((9, 9), np.uint8))
n, cc, st, _ = cv2.connectedComponentsWithStats(land)
# Every piece of land bigger than 1% (an island cut by channels, Map 2's leaf), not only the largest.
land = cv2.morphologyEx(((cc > 0) & (st[cc, 4] > .01 * st[1:, 4].sum())).astype(np.uint8), cv2.MORPH_CLOSE, np.ones((15, 15), np.uint8))

soft = cv2.bilateralFilter(cv2.medianBlur(cv2.medianBlur(im, 7), 5), 9, 30, 7) if a.soft else cv2.bilateralFilter(im, 7, 14, 5)
lab = to_lab(soft)
gx, gy = cv2.Scharr(lab, cv2.CV_32F, 1, 0) / 32, cv2.Scharr(lab, cv2.CV_32F, 0, 1) / 32
grad = np.sqrt((gx ** 2 + gy ** 2).sum(-1))
raw = lab
lab = lab + a.boost * (lab - cv2.GaussianBlur(lab, (0, 0), 1.6))
core = cv2.erode(land, np.ones((3, 3), np.uint8)) > 0
# Seeds: flat spots, and the middles of lines (a local minimum of the gradient).
seed = core & (grad < 8) & (grad <= cv2.erode(grad, np.ones((3, 3), np.uint8)) + 1.2)

seed &= cv2.dilate(water.astype(np.uint8), np.ones((5, 5), np.uint8)) == 0  # the sea is no surface

# Palette: the commonest colour, then the commonest not yet covered, ... (no averaging over blends).
q = np.clip((lab + [0, 128, 128]).round(), 0, 255).astype(np.int32)
hist = np.bincount((q[..., 0] * 65536 + q[..., 1] * 256 + q[..., 2])[seed], minlength=1 << 24).astype(np.float32)
bins = np.nonzero(hist)[0]
pos = np.stack([bins // 65536, bins // 256 % 256, bins % 256], 1) * 1.0 - [0, 128, 128]
cnt = hist[bins]
left = cnt.copy()
pal = []
while len(pal) < MAXS + 6 and left.sum() > 900:
    i = int(left.argmax())
    c = pos[i]
    for _ in range(3):
        m = np.linalg.norm(pos - c, axis=1) < a.merge
        if m.any(): c = np.average(pos[m], axis=0, weights=cnt[m])
    m = np.linalg.norm(pos - c, axis=1) < a.merge * 1.4
    got = float(left[m].sum())
    left[m] = 0
    left[i] = 0
    if got > 900 and all(np.linalg.norm(c - p) >= a.merge for p, _ in pal): pal.append((c, got))
pal.sort(key=lambda t: -t[1])
# At most 8: the largest first, then those that stand out most (by size and by difference) from what is kept.
keep, rest = pal[:1], pal[1:]
while rest and len(keep) < MAXS:
    i = max(range(len(rest)), key=lambda k: rest[k][1] ** .5 * min(np.linalg.norm(rest[k][0] - p) for p, _ in keep))
    keep.append(rest.pop(i))
P = np.array([p for p, _ in keep], np.float32)
K = len(P)


def nearest(x, allowed=None):
    best = idx = None
    for k in range(K):
        dd = ((x - P[k]) ** 2).sum(-1)
        if allowed is not None: dd = np.where(allowed[k], dd, 1e6 + dd)
        if best is None: best, idx = dd, np.zeros(dd.shape, np.uint8)
        else:
            m = dd < best
            best = np.where(m, dd, best)
            idx[m] = k
    return idx


def ell(r): return cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * r + 1,) * 2)
def up(m): return cv2.resize(m, (W * UP, m.shape[0] * UP), interpolation=cv2.INTER_NEAREST)


# Seeds of one colour must come in runs, not single specks.
lb = nearest(lab)
allowed = []
for k in range(K):
    n, cc, st, _ = cv2.connectedComponentsWithStats((seed & (lb == k)).astype(np.uint8), connectivity=8)
    ok = st[:, 4] >= 8
    ok[0] = False
    allowed.append(cv2.dilate(ok[cc].astype(np.uint8), ell(REACH - 1)))
big = np.empty((H * UP, W * UP), np.uint8)
step = 256
# Thin light lines (1-3 pixels, too blended to carry their own colour): ridges, drawn in the lightest colour.
light = int(P[:, 0].argmax())
L1 = cv2.GaussianBlur(to_lab(im)[..., 0], (0, 0), .6)
top = L1 - cv2.morphologyEx(L1, cv2.MORPH_OPEN, ell(3))
top[(cv2.dilate((seed & (lb == light)).astype(np.uint8), ell(40)) == 0)] = 0
peak = cv2.dilate(top, ell(2))
for y in range(0, H, step):
    y0, y1, ye = max(0, y - 8), min(H, y + step + 8), min(H, y + step)
    x = cv2.resize(lab[y0:y1], (W * UP, (y1 - y0) * UP), interpolation=cv2.INTER_CUBIC)
    ix = nearest(x, [up(m[y0:y1]) > 0 for m in allowed])
    t = cv2.resize(top[y0:y1], (W * UP, (y1 - y0) * UP), interpolation=cv2.INTER_CUBIC)
    p = cv2.resize(peak[y0:y1], (W * UP, (y1 - y0) * UP), interpolation=cv2.INTER_LINEAR)
    if not a.soft: ix[(t > 2.0) & (t > .5 * p)] = light
    big[y * UP:ye * UP] = ix[(y - y0) * UP:(ye - y0) * UP]


def fill(bad, lbl):
    """The label of the nearest good pixel for every bad one."""
    _, near = cv2.distanceTransformWithLabels(bad.astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
    lut = np.zeros(int(near.max()) + 1, np.uint8)
    good = bad == 0
    lut[near[good]] = lbl[good]
    return np.where(good, lbl, lut[near])


# Outside the island the rim is carried outwards, so no sea colour bleeds in.
inner = cv2.erode(land, np.ones((5, 5), np.uint8))
out_big = up(1 - inner)
big = fill(out_big, big)


def smoothed(sig):
    best, idx = None, np.zeros(big.shape, np.uint8)
    for k in range(K):
        s = cv2.GaussianBlur((big == k).astype(np.uint8) * 255, (0, 0), sig)
        if best is None: best = s
        else:
            m = s > best
            best = np.where(m, s, best)
            idx[m] = k
    return idx


big = smoothed(a.smooth * UP)
for _ in range(2):  # specks join what surrounds them
    bad = np.zeros(big.shape, bool)
    for k in range(K):
        n, cc, st, _ = cv2.connectedComponentsWithStats((big == k).astype(np.uint8), connectivity=4)
        ok = st[:, 4] < (250 if a.soft else 30) * UP * UP
        ok[0] = False
        bad |= ok[cc]
    if not bad.any(): break
    big = fill(bad.astype(np.uint8), big)

def redraw_lines(lbl):
    """Light lines drawn again as strokes of one even width along their smoothed middle (the picture's lines swell and wobble)."""
    global big
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from road_graph import thin
    up2 = 2
    m = (big[UP // up2 // 2::UP // up2, UP // up2 // 2::UP // up2] == lbl).astype(np.uint8)
    half = cv2.distanceTransform(m, cv2.DIST_L2, 5)
    thick = cv2.dilate((half > 7 * up2).astype(np.uint8), ell(9 * up2))  # a wide light area or the rim is no line
    line = m & (thick == 0)
    near_rim = cv2.resize(cv2.erode(inner, ell(12)), (line.shape[1], line.shape[0]), interpolation=cv2.INTER_NEAREST)
    line &= near_rim
    n, cc, st, _ = cv2.connectedComponentsWithStats(line, connectivity=8)
    ok = st[:, 4] > 60 * up2
    ok[0] = False
    line = ok[cc].astype(np.uint8)
    if line.sum() < 500: return
    half = cv2.distanceTransform(line, cv2.DIST_L2, 5)
    sk = thin(line)
    pts = set(zip(*np.nonzero(sk)))

    def nb(p):
        # 4-neighbours first; a diagonal only where no 4-neighbour already joins the two.
        y, x = p
        r = [(y + dy, x + dx) for dy, dx in ((0, 1), (1, 0), (0, -1), (-1, 0)) if (y + dy, x + dx) in pts]
        for dy, dx in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
            if (y + dy, x + dx) in pts and (y + dy, x) not in pts and (y, x + dx) not in pts: r.append((y + dy, x + dx))
        return r

    deg = {p: len(nb(p)) for p in pts}
    used, paths = set(), []

    def walk(a, b):
        path = [a, b]
        used.add((a, b)); used.add((b, a))
        while deg[path[-1]] == 2:
            q = [x for x in nb(path[-1]) if x != path[-2]]
            if not q or (path[-1], q[0]) in used: break
            used.add((path[-1], q[0])); used.add((q[0], path[-1]))
            path.append(q[0])
            if path[-1] == path[0]: break
        return path

    for p in [p for p in pts if deg[p] != 2] + [p for p in pts if deg[p] == 2]:
        for q in nb(p):
            if (p, q) not in used: paths.append(walk(p, q))
    sig = 5 * up2
    k = 3 * sig
    gk = np.exp(-.5 * (np.arange(-k, k + 1) / sig) ** 2)
    gk /= gk.sum()
    stroke = np.zeros(big.shape, np.uint8)
    drawn = 0
    for path in paths:
        a0 = np.array(path, np.float32)
        w = float(np.median([half[p] for p in path])) / up2
        ends = min(deg[path[0]], deg[path[-1]])
        if len(path) < 5 * up2 and ends == 1: continue  # a spur of the thinning
        loop = path[0] == path[-1]
        if len(a0) > 8:
            if loop:
                c = a0[:-1]
                if len(c) < k: cont = c
                else:
                    pad = np.concatenate([c[-k:], c, c[:k]])
                    cont = np.stack([np.convolve(pad[:, i], gk, 'valid') for i in range(2)], 1)
                a0 = np.concatenate([cont, cont[:1]])
            else:  # the ends stay where they are: mirrored through them
                kk = min(k, len(a0) - 1)
                g2 = gk[k - kk:k + kk + 1] / gk[k - kk:k + kk + 1].sum()
                pad = np.concatenate([2 * a0[0] - a0[kk:0:-1], a0, 2 * a0[-1] - a0[-2:-kk - 2:-1]])
                a0 = np.stack([np.convolve(pad[:, i], g2, 'valid') for i in range(2)], 1)
        xy = np.round(((a0[:, ::-1] + .5) * (UP / up2) - .5) * 16).astype(np.int32)
        width = max(1.5, min(2 * w - .4, 9.0))
        cv2.polylines(stroke, [xy.reshape(-1, 1, 2)], False, 1, int(round(width * UP)), cv2.LINE_8, 4)
        drawn += 1
    old = up_to(line)
    reach = cv2.dilate(old, ell(3 * UP))
    # A line the strokes do not cover (a blob, a lost path) keeps its first drawing.
    miss = old & (cv2.dilate(stroke, ell(2 * UP)) == 0)
    keep_old = cv2.dilate(miss, ell(2 * UP)) & old
    stroke = (stroke & reach) | keep_old
    big = fill(cv2.dilate(old, ell(UP)), big)
    big[stroke > 0] = lbl
    print('  lines redrawn', drawn, 'of', len(paths))


def up_to(m): return cv2.resize(m, (W * UP, H * UP), interpolation=cv2.INTER_NEAREST)


if not a.soft: redraw_lines(light)
dark_k = -1
if a.dark:
    # Thin dark lines (a darker rim round paths): a surface of their own, as strokes of one even width.
    bot = cv2.morphologyEx(L1, cv2.MORPH_CLOSE, ell(4)) - L1
    bot[cv2.erode(inner, ell(4)) == 0] = 0
    m = ((bot > a.dark) & (bot > .5 * cv2.dilate(bot, ell(2)))).astype(np.uint8)
    n, cc, st, _ = cv2.connectedComponentsWithStats(m, connectivity=8)
    ok = np.maximum(st[:, 2], st[:, 3]) > 40
    ok[0] = False
    m = ok[cc].astype(np.uint8)
    if m.sum() > 1500:
        g4 = cv2.resize(m.astype(np.float32), (W * UP, H * UP), interpolation=cv2.INTER_CUBIC)
        if K >= MAXS:  # no room: the smallest surface joins its neighbours
            c = [int((big[::UP, ::UP] == k).sum()) for k in range(K)]
            k0 = int(np.argmin(c))
            big = fill((big == k0).astype(np.uint8), big)
            dark_k = k0
        else: dark_k, K = K, K + 1
        big[g4 > .5] = dark_k
        redraw_lines(dark_k)

# Faint patterns (pale stripes) inside the largest area: its lighter and darker parts become surfaces of their own.
base = int(np.bincount(big[::UP, ::UP][inner > 0].ravel(), minlength=K).argmax())
m1 = ((big[UP // 2::UP, UP // 2::UP] == base) & (inner > 0)).astype(np.uint8)
m1 = cv2.erode(m1, ell(2)).astype(np.float32)
w = cv2.GaussianBlur(m1, (0, 0), 2.0) + 1e-4
mean = cv2.GaussianBlur(raw * m1[..., None], (0, 0), 2.0) / w[..., None]
med = np.median(mean[m1 > 0], axis=0)
dev = np.linalg.norm(mean - med, axis=-1)
ax = (mean - med)[(m1 > 0) & (dev > 1.2)]
if not a.soft and len(ax) > 4000 and K < MAXS:
    u, _, vt = np.linalg.svd(np.cov(ax.T))
    side = ((mean - med) * vt[0]).sum(-1)
    for sg in (1, -1):
        e = side * sg
        on = (e > 1.4) & (w > .05)
        n, cc, st, _ = cv2.connectedComponentsWithStats((on & (m1 > 0)).astype(np.uint8))
        ok = st[:, 4] > 3000
        ok[0] = False
        if K >= MAXS or ok[cc].sum() < 4000: continue
        g4 = cv2.resize(np.where(cv2.dilate(ok[cc].astype(np.uint8), ell(4)) > 0, e, 0).astype(np.float32), (W * UP, H * UP), interpolation=cv2.INTER_CUBIC)
        big[(g4 > 1.4) & (big == base)] = K
        print('  faint pattern', int(ok[cc].sum()), 'px')
        K += 1

at1 = big[UP // 2::UP, UP // 2::UP]
count = [int(((at1 == k) & (inner > 0)).sum()) for k in range(K)]
order = [k for k in sorted(range(K), key=lambda k: -count[k]) if count[k] > 150]
gray = cv2.cvtColor(im, cv2.COLOR_BGR2GRAY).astype(np.float32)
hp = gray - cv2.GaussianBlur(gray, (0, 0), 3)
rank = np.full(256, 99, np.uint8)
for i, k in enumerate(order): rank[k] = i
rb = rank[big]
surf, chan = [], []
for i, k in enumerate(order):
    m = ((at1 == k) & (inner > 0)).astype(np.uint8)
    e = cv2.erode(m, np.ones((5, 5), np.uint8))
    if e.sum() < 60: e = cv2.erode(m, np.ones((3, 3), np.uint8))
    if e.sum() < 60: e = m
    if a.dark and k == dark_k:  # its own colour: the pixels least mixed with the grass beside it
        al = raw[..., 1][m > 0]
        e = ((m > 0) & (raw[..., 1] >= np.percentile(al, 70))).astype(np.uint8)
    c = np.median(im[e > 0], axis=0)
    e = cv2.erode(m, np.ones((9, 9), np.uint8)) > 0
    hatch = float(hp[e].std()) if e.sum() > 200 else 0
    det, stren = 'grain', .015  # the picture's own pavers come through detail_ratio.png
    surf.append(dict(kind='area', color=[round(float(x) / 255, 4) for x in c[::-1]], detail=det,
                     strength=round(float(stren), 3), pixels=count[k]))
    print(f'  {i}: rgb {tuple(int(x) for x in c[::-1])} {count[k]} {det} {hatch:.1f}')
    if i:
        # Reaches a little under the surfaces drawn after it, so the base never shows through at their shared edge.
        own = (rb == i).astype(np.uint8)
        own |= cv2.dilate(own, ell(UP)) & ((rb > i) & (rb < 99)).astype(np.uint8)
        dd = (cv2.distanceTransform(own, cv2.DIST_L2, 5) - cv2.distanceTransform(1 - own, cv2.DIST_L2, 5)) / UP
        dd = np.clip(cv2.resize(dd, (W, H), interpolation=cv2.INTER_AREA), -RANGE, RANGE)
        # Edges of anything wider than a thin line (or gap) are smoothed, so they do not wobble up close.
        wide = (np.minimum(cv2.dilate(dd, ell(4)), -cv2.erode(dd, ell(4))) > 2.2).astype(np.float32)
        wide = cv2.GaussianBlur(wide, (0, 0), 1.5)
        dd = dd + wide * (cv2.GaussianBlur(dd, (0, 0), 1.8) - dd) + (1 - wide) * (cv2.GaussianBlur(dd, (0, 0), .6) - dd)
        chan.append(.5 + dd / (2 * RANGE))
while len(chan) < MAXS - 1: chan.append(np.zeros((H, W), np.float32))


def u8(x): return (np.clip(x, 0, 1) * 255 + .5).astype(np.uint8)


# The check shows what the game draws: the 8-bit distances, read back at 2x.
out = np.zeros((H * 2, W * 2, 3), np.float32) + np.array(surf[0]['color'][::-1], np.float32) * 255
for i in range(1, len(surf)):
    s = cv2.resize(u8(chan[i - 1]).astype(np.float32) / 255, (W * 2, H * 2), interpolation=cv2.INTER_LINEAR)
    t = np.clip((s - .5) * 2 * RANGE * 2 + .5, 0, 1)[..., None]
    out = out * (1 - t) + np.array(surf[i]['color'][::-1], np.float32) * 255 * t
# What the flat colours leave out (pavers, soft shades) as a ratio of the picture to them, 0.5 = the same; none at the
# edges, which stay the sharp ones of the distance maps.
flat = cv2.resize(out, (W, H), interpolation=cv2.INTER_AREA)
edge = np.zeros(big.shape, np.uint8)
edge[:, 1:] |= (rb[:, 1:] != rb[:, :-1]).astype(np.uint8)
edge[1:] |= (rb[1:] != rb[:-1]).astype(np.uint8)
far = cv2.resize(cv2.distanceTransform(1 - edge, cv2.DIST_L2, 5) / UP, (W, H), interpolation=cv2.INTER_AREA)
far = np.minimum(far, cv2.distanceTransform(inner, cv2.DIST_L2, 5))
wt = np.clip((far - 2.2) / 1.6, 0, 1)[..., None]
ratio = 1 + wt * (np.clip((im + 8.0) / (flat + 8.0), .4, 1.6) - 1)
if not a.soft:
    # Flat toon areas: the picture's faint stains are left out (they look dirty up close), real patterns stay.
    dr = ratio - 1
    mag = np.abs(dr).max(-1, keepdims=True)
    dr *= np.clip((cv2.GaussianBlur(mag, (0, 0), 3)[..., None] - .03) / .03, 0, 1)
    ratio = 1 + dr
ratio8 = u8(ratio / 2)
out = np.clip(out * cv2.resize(ratio8.astype(np.float32) / 127.5, (W * 2, H * 2), interpolation=cv2.INTER_LINEAR), 0, 255)
lm = cv2.resize(land.astype(np.float32), (W * 2, H * 2))[..., None]
out = out * lm + cv2.resize(im, (W * 2, H * 2)) * (1 - lm)
game = cv2.resize(out, (W, H), interpolation=cv2.INTER_AREA).astype(np.uint8)
print(a.map, 'mean difference to the picture', round(float(np.abs(game.astype(int) - im)[inner > 0].mean()), 2))
check = np.hstack([cv2.rotate(im, cv2.ROTATE_180), cv2.rotate(game, cv2.ROTATE_180)])
if a.check_only:
    cv2.imwrite(a.check_only, check)
else:
    A, B = np.dstack(chan[0:4]), np.dstack(chan[4:7])
    cv2.imwrite(f'{OUT}/surfaces_sdf_a.png', u8(A[..., [2, 1, 0, 3]]))
    cv2.imwrite(f'{OUT}/detail_ratio.png', ratio8)
    cv2.imwrite(f'{OUT}/surfaces_sdf_b.png', u8(B[..., [2, 1, 0]]))
    json.dump(dict(map=a.map, range=RANGE, surfaces=surf), open(f'{OUT}/surfaces.json', 'w'), indent=1)
    cv2.imwrite(f'{ART}/Source~/ground_tiles_check.png', check)
