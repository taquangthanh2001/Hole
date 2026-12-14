"""Cut the fence of the fenced levels into pieces of about PIECE m (2026-12-14: no stretched fence models).

The fence models (wall_straight_NN, one unit = end post centre to end post centre) are drawn at a uniform scale:
length = width = the piece's length, so height, thickness and posts keep the model's own shape. 200 pieces of
7-10 m stretched them 1.3-1.9x along the shore; pieces of PIECE (5) m keep the height the levels had (5 x the model).

Each closed run of pieces (joint to joint, as wall_shift_apply.py leaves them) is resampled into round(run / PIECE)
equal pieces along its joints. Then run Unity's Tools/Hole Dev/Walls To Shore Edge and wall_shift_apply.py (which puts
them on the shore edge and joins them again), and reimport the levels.

    python wall_recut.py [map10 map05 map08 map09]
"""
import glob
import json
import math
import os
import sys

PIECE = 5.0
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..', '..'))


def ends(o):
    a = math.radians(o['yaw']); dx, dz = math.cos(a) * o['length'] / 2, math.sin(a) * o['length'] / 2
    return (o['x'] - dx, o['z'] - dz), (o['x'] + dx, o['z'] + dz)


def loops(walls):
    """The pieces as closed runs, each a list of joint points in order."""
    pts = [ends(o) for o in walls]
    nxt = {i: min((j for j in range(len(walls)) if j != i), key=lambda j: math.dist(pts[i][1], pts[j][0])) for i in range(len(walls))}
    assert sorted(nxt.values()) == list(range(len(walls))), 'the fence is not closed runs of pieces'
    seen, runs = set(), []
    for start in range(len(walls)):
        if start in seen:
            continue
        run, i = [], start
        while i not in seen:
            seen.add(i)
            j = nxt[i]
            run.append(tuple((a + b) / 2 for a, b in zip(pts[i][1], pts[j][0])))   # the joint after piece i
            i = j
        runs.append(run)
    return runs


def resample(run, n):
    closed = run + run[:1]
    cum = [0.0]
    for a, b in zip(closed, closed[1:]):
        cum.append(cum[-1] + math.dist(a, b))
    out, k = [], 0
    for m in range(n):
        s = cum[-1] * m / n
        while cum[k + 1] < s:
            k += 1
        t = (s - cum[k]) / max(1e-9, cum[k + 1] - cum[k])
        out.append(tuple(a + (b - a) * t for a, b in zip(closed[k], closed[k + 1])))
    return out, cum[-1]


for name in sys.argv[1:] or ['map10', 'map05', 'map08', 'map09']:
    path = glob.glob(os.path.join(ROOT, 'Docs', 'LevelData', 'LayoutDemo', f'{name}_*', 'A_Natural', 'unity_level.json'))[0]
    with open(path, encoding='utf-8') as f:
        level = json.load(f)
    items = level['items']
    walls = [o for o in items if o['prefabId'].startswith('wall_')]
    rest = [o for o in items if not o['prefabId'].startswith('wall_')]
    template = dict(walls[0])
    new, report = [], []
    for run in loops(walls):
        n = max(3, round(sum(math.dist(a, b) for a, b in zip(run, run[1:] + run[:1])) / PIECE))
        pts, total = resample(run, n)
        report.append(f'{total:.0f} m -> {n} pieces of {total / n:.2f} m')
        for a, b in zip(pts, pts[1:] + pts[:1]):
            L = round(math.dist(a, b), 3)
            new.append(dict(template, x=round((a[0] + b[0]) / 2, 2), z=round((a[1] + b[1]) / 2, 2), length=L, width=L,
                            yaw=round(math.degrees(math.atan2(b[1] - a[1], b[0] - a[0])) % 360, 2)))
    first = max(int(o['id'].split('_')[1]) for o in rest) + 1
    for k, o in enumerate(new):
        o['id'] = f'item_{first + k:05d}'
    level['items'] = rest + new
    with open(path, 'w', encoding='utf-8') as f:
        json.dump(level, f, ensure_ascii=False)
    print(name, len(walls), '->', len(new), 'pieces;', '; '.join(report))
