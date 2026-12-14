"""Move the fence pieces of the fenced levels onto the shore edge (2026-12-14).

Reads Temp/wall_shift.txt written by Unity's Tools/Hole Dev/Walls To Shore Edge ("scene id x z" per piece) and writes
the new x/z into each level's LayoutDemo/<map>/A_Natural/unity_level.json. Run after any layout or grow_scale_map.py
rerun (they put the fence back 0.5 m out in the sea), then reimport the levels. The pieces are then joined: each runs
from joint to joint so neighbours share their end post.

    python wall_shift_apply.py [path/to/wall_shift.txt]
"""
import glob
import math
import json
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..', '..'))
shift_file = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, 'Temp', 'wall_shift.txt')
moves = {}
for line in open(shift_file, encoding='utf-8'):
    if line.startswith('#') or not line.strip():
        continue
    scene, item, x, z = line.split()
    moves.setdefault(scene, {})[item] = (round(float(x), 2), round(float(z), 2))
for scene, by_id in moves.items():
    m = re.match(r'L_Map(\d+)_A$', scene)
    path = glob.glob(os.path.join(ROOT, 'Docs', 'LevelData', 'LayoutDemo', f'map{int(m.group(1)):02d}_*', 'A_Natural', 'unity_level.json'))[0]
    with open(path, encoding='utf-8') as f:
        level = json.load(f)
    done = 0
    for o in level['items']:
        if o['id'] in by_id and o['prefabId'].startswith('wall_'):
            o['x'], o['z'] = by_id[o['id']]
            done += 1
    # The joints: each piece's end and the next piece's start meet in one point, and every piece runs exactly from
    # joint to joint, so the two end posts at a joint are one post (one length unit = end post centre to end post centre).
    walls = [o for o in level['items'] if o['prefabId'].startswith('wall_')]
    def ends(o):
        a = math.radians(o['yaw']); dx, dz = math.cos(a) * o['length'] / 2, math.sin(a) * o['length'] / 2
        return (o['x'] - dx, o['z'] - dz), (o['x'] + dx, o['z'] + dz)
    end_pts = [ends(o) for o in walls]
    nxt, worst = {}, 0.0
    for i, (_, e) in enumerate(end_pts):
        j = min((j for j in range(len(walls)) if j != i), key=lambda j: math.dist(e, end_pts[j][0]))
        nxt[i] = j; worst = max(worst, math.dist(e, end_pts[j][0]))
    assert sorted(nxt.values()) == list(range(len(walls))), 'the fence is not closed loops of pieces'
    joint = {i: tuple((a + b) / 2 for a, b in zip(end_pts[i][1], end_pts[j][0])) for i, j in nxt.items()}   # end of i
    prev = {j: i for i, j in nxt.items()}
    for i, o in enumerate(walls):
        s, e = joint[prev[i]], joint[i]
        o['x'], o['z'] = round((s[0] + e[0]) / 2, 2), round((s[1] + e[1]) / 2, 2)
        o['length'] = round(math.dist(s, e), 3)
        o['width'] = o['length']   # uniform scale: the model keeps its own shape (wall_recut.py)
        o['yaw'] = round(math.degrees(math.atan2(e[1] - s[1], e[0] - s[0])) % 360, 2)
    print(f'  joints: {len(walls)}, the widest end-to-start step before joining {worst:.2f} m')
    with open(path, 'w', encoding='utf-8') as f:
        json.dump(level, f, ensure_ascii=False)
    print(scene, done, 'of', len(by_id), 'pieces moved ->', os.path.relpath(path, ROOT))
