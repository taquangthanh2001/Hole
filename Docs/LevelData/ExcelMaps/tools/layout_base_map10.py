"""Layout of L_Map10f: the items of Map 10 (same counts, levels, sizes; no wall) on the diamond base map
(Assets/ThemeFix/Base Map.fbx). Reads Temp/themefix/base_tris.txt (menu Theme Fix/Preview Base Map)."""
import json, math, os, random
import numpy as np
from PIL import Image, ImageDraw
random.seed(10)
SRC = 'Docs/LevelData/LayoutDemo/map10_cong_vien_giai_tri/A_Natural/unity_level.json'
OUT = 'Docs/LevelData/LayoutDemo/map10f_cong_vien_giai_tri/A_Natural'
d = json.load(open(SRC, encoding='utf-8'))
R = np.array([list(map(float, x.split())) for x in open('Temp/themefix/base_tris.txt').read().split(';') if x.strip()])
p = np.unique(np.round(R[R[:, 0] == 0][:, [1, 3]], 3), axis=0)
p = p[np.argsort(np.arctan2(p[:, 1], p[:, 0]))]
E = [(p[i], p[(i + 1) % len(p)]) for i in range(len(p))]


def edge(x, z):  # metres inside the rim (negative outside)
    return min(((b[0]-a[0])*(z-a[1])-(b[1]-a[1])*(x-a[0]))/math.hypot(b[0]-a[0], b[1]-a[1]) for a, b in E)


U, V = np.array([.657, -.754]), np.array([.657, .754])
N = np.array([.754, .657])  # perpendicular to U
BASE = -48.9                # layout yaw that turns a model's long side along U


def at(a, b): return tuple(a*U + b*V)


proto = {i['prefabId']: i for i in d['items']}
need = {}
for i in d['items']:
    if not i['prefabId'].startswith('wall_'):
        need[i['prefabId']] = need.get(i['prefabId'], 0) + 1
items, circles, rects = [], [], []   # circles: x z r; rects: x z half-u half-n


def free(x, z, r):
    if edge(x, z) < r + .8:
        return False
    if any((x-c[0])**2+(z-c[1])**2 < (r+c[2])**2 for c in circles):
        return False
    for c in rects:
        w = np.array([x-c[0], z-c[1]])
        if math.hypot(max(abs(w@U)-c[2], 0), max(abs(w@N)-c[3], 0)) < r:
            return False
    return True


def put(pid, x, z, yaw):
    i = dict(proto[pid])
    i.update(x=round(float(x), 2), z=round(float(z), 2), yaw=round(yaw % 360, 1), id='')
    items.append(i)
    need[pid] -= 1


def circle(pid, x, z, yaw, r):
    put(pid, x, z, yaw)
    circles.append((x, z, r))


# Wheels: rows along the diamond's sides, every other row shifted half a step (lined up they hide the lanes behind
# them from the camera); the middle row keeps only its ends, leaving the plaza.
for b, cols in ((-75, range(-72, 73, 36)), (-50, (-54, -18, 18, 54)), (-25, range(-72, 73, 36)), (0, (-54, 54)),
                (25, range(-72, 73, 36)), (50, (-54, -18, 18, 54)), (75, range(-72, 73, 36))):
    for a in cols:
        x, z = at(a, b)
        put('ferris_wheel_10', x, z, BASE)
        rects.append((x, z, 14.4, 7.4))
for k in range(6):
    for b in (-11.5, 11.5):
        circle('carousel_10', *at((k-2.5)*12.6, b), random.choice([0, 30, 60]), 5.2)


def booth(a, b):
    x, z = at(a, b)
    put('game_booth_10', x, z, BASE - 180)
    rects.append((x, z, 3.35, 2.2))


for k in range(5):
    for e in (-1, 1):
        booth(e*(5+6.8*k), 0)
for k in range(7):
    for e in (-1, 1):
        booth((k-3)*9, e*90)
spawns = [at(a, b) for a, b in ((0, -37.5), (0, 37.5), (36, -62.5), (-36, 62.5), (-36, -62.5), (36, 62.5), (54, 12.5), (-54, -12.5))]
circles += [(x, z, 3.2) for x, z in spawns]
# Horses stand in the lanes between the wheels.
spots = [at(a, b*12.5) for a in range(-90, 91, 18) for b in range(-6, 7)]
spots = [s for s in spots if free(*s, 2.75)]
chosen = []
while spots and len(chosen) < 39:
    s = max(spots, key=lambda q: min([math.dist(q, c) for c in chosen] or [1e9]))
    spots.remove(s)
    chosen.append(s)
for s in chosen:
    circle('carousel_horse_10', *s, BASE + random.choice([0, 180, 90]), 2.75)
RAD = {'bumper_car_10': 1.85, 'food_cart_10': 1.35, 'popcorn_bucket_10': .95, 'ticket_10': .95, 'children_10': .8, 'carousel_horse_10': 2.75}


def cluster(pid, shape, yaws, ring=None):
    r, best = RAD[pid], None
    mine = [(i['x'], i['z']) for i in items if i['prefabId'] == pid]
    for t in range(60):
        for _ in range(200):
            x, z = random.uniform(-128, 128), random.uniform(-147, 147)
            e = edge(x, z)
            if e > 2 and (ring is None or ring[0] < e < ring[1]):
                break
        turn = random.choice([0, math.pi/2])
        c, s = math.cos(turn), math.sin(turn)
        pts = [tuple(np.array([x, z]) + (o[0]*c-o[1]*s)*U + (o[0]*s+o[1]*c)*N) for o in shape]
        if not all(free(*q, r) for q in pts):
            continue
        score = min([math.dist((x, z), m) for m in mine] or [1e9])
        if best is None or score > best[0]:
            best = (score, pts, turn)
    if not best:
        return False
    for q in best[1]:
        circle(pid, *q, BASE + random.choice(yaws) - math.degrees(best[2]), r)
    return True


def fill(pid, sizes, gap, yaws, ring=None):
    fails = 0
    while need[pid] > 0:
        n = min(random.choice(sizes), need[pid])
        step = RAD[pid]*2 + gap
        if fails > 8:
            n, ring = 1, None
        if n > 2 and pid in ('popcorn_bucket_10', 'children_10'):
            q = step*(.62 if n < 4 else .75)
            shape = [(math.cos(k*2*math.pi/n)*q, math.sin(k*2*math.pi/n)*q) for k in range(n)]
        else:
            shape = [((k-(n-1)/2)*step, 0) for k in range(n)]
        if not cluster(pid, shape, yaws, ring):
            fails += 1
            assert fails < 60, (pid, need[pid])


fill('carousel_horse_10', [1], 0, [0, 90, 180])
fill('bumper_car_10', [3, 4, 5], .1, [90], (2, 13))
fill('food_cart_10', [2, 3], .2, [0, 180])
fill('popcorn_bucket_10', [3, 4], .15, [0, 45])
fill('children_10', [4], .1, [0, 90, 200, 300])
fill('ticket_10', [4, 5, 6], .1, [0])
assert all(v == 0 for v in need.values()), need
# The player starts where the most level-1 and 2 food is near and no wheel stands in view.
small = [(i['x'], i['z']) for i in items if i['level'] <= 2]
open_spots = [q for q in ((x, z) for x in range(-120, 121, 2) for z in range(-140, 141, 2)) if free(*q, 2.5) and edge(*q) > 6
              and not any(abs(np.array([q[0]-c[0], q[1]-c[1]])@U) < 18 and -16 < np.array([c[0]-q[0], c[1]-q[1]])@N < 26 for c in rects if c[2] > 10)]
spawns[0] = max(open_spots, key=lambda q: sum(math.dist(q, t) < 13 for t in small))
print('start', spawns[0], sum(math.dist(spawns[0], t) < 13 for t in small))
for k, i in enumerate(items):
    i['id'] = 'item_%05d' % (k+1)
d.update(mapId='Map 10f', scene='L_Map10f', items=items, groundModel='base_map_10', groundSize=1.0, groundYaw=0.0, groundSurface=0.00001,
         spawnX=float(spawns[0][0]), spawnZ=float(spawns[0][1]), botX=[float(s[0]) for s in spawns[1:]], botZ=[float(s[1]) for s in spawns[1:]],
         boundaryX=[float(q[0]) for q in p], boundaryZ=[float(q[1]) for q in p])
z, tz, t0, t1 = -145.0, [], [], []
while z <= 145:
    xs = [a[0]+(z-a[1])/(b[1]-a[1])*(b[0]-a[0]) for a, b in E if (a[1] < z) != (b[1] < z)]
    if len(xs) == 2:
        tz.append(z)
        t0.append(float(min(xs)))
        t1.append(float(max(xs)))
    z += 2.5
d.update(tileZ=tz, tileX0=t0, tileX1=t1, tileKind=[0]*len(tz))
os.makedirs(OUT, exist_ok=True)
json.dump(d, open(OUT+'/unity_level.json', 'w', encoding='utf-8'), ensure_ascii=False)
print(len(items), len(tz), 'area', sum((b-a)*2.5 for a, b in zip(t0, t1)))
im = Image.new('RGB', (1100, 1250), (90, 160, 230))
g = ImageDraw.Draw(im)


def P(x, z): return (550+x*4, 625-z*4)


g.polygon([P(*q) for q in p], fill=(255, 255, 228))
C = {'ferris_wheel_10': '#ff56c0', 'carousel_10': '#d8345f', 'game_booth_10': '#a01010', 'carousel_horse_10': '#295d77', 'bumper_car_10': '#222222',
     'food_cart_10': '#ffb200', 'popcorn_bucket_10': '#c08010', 'ticket_10': '#3c9a00', 'children_10': '#ff00ff'}
S = {'ferris_wheel_10': (14, 6.9), 'game_booth_10': (3.25, 1.75)}
for i in items:
    h = S.get(i['prefabId'], (i['length']/2,)*2)
    o = np.array([i['x'], i['z']])
    g.polygon([P(*(o+sx*h[0]*U+sz*h[1]*N)) for sx, sz in ((1, 1), (1, -1), (-1, -1), (-1, 1))], fill=C[i['prefabId']])
for s in spawns:
    x, y = P(*s)
    g.ellipse((x-8, y-8, x+8, y+8), outline='blue', width=3)
im.save(OUT+'/layout_on_ground.png')
im.save('Temp/themefix/layout.png')
