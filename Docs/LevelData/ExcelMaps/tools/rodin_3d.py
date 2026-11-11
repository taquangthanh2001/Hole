# -*- coding: utf-8 -*-
"""Image -> 3D model with Hyper3D Rodin. Takes one 4-view turnaround sheet (front, side, back, three-quarter in one
row, as in Docs/LevelData/Models/<map>/), cuts it into its views, sends them as views of one object, waits, and
saves the .glb.

The API key is read from the file named by the HYPER3D_KEY_FILE environment variable (never kept in the project).

  HYPER3D_KEY_FILE=<key file> python rodin_3d.py <sheet.png> <out.glb> [--views 4] [--tier Regular]
"""
import argparse, io, json, os, sys, time
import requests
from PIL import Image

API = 'https://hyperhuman.deemos.com/api/v2'

ap = argparse.ArgumentParser()
ap.add_argument('sheet'); ap.add_argument('out')
ap.add_argument('--views', type=int, default=4, help='how many views are side by side in the sheet')
ap.add_argument('--tier', default='Regular')
ap.add_argument('--quality', default='medium')
args = ap.parse_args()
key = open(os.environ['HYPER3D_KEY_FILE']).read().strip()
H = {'Authorization': f'Bearer {key}'}

sheet = Image.open(args.sheet).convert('RGB')
w, h = sheet.size; step = w / args.views
files = []
for i in range(args.views):
    view = sheet.crop((int(i * step), 0, int((i + 1) * step), h))
    buf = io.BytesIO(); view.save(buf, 'PNG'); buf.seek(0)
    files.append(('images', (f'view{i}.png', buf, 'image/png')))
data = {'tier': args.tier, 'geometry_file_format': 'glb', 'material': 'PBR', 'quality': args.quality,
        'condition_mode': 'concat'}
r = requests.post(f'{API}/rodin', headers=H, files=files, data=data, timeout=120)
r.raise_for_status(); job = r.json()
if job.get('error'): sys.exit(f'submit failed: {job}')
uuid, sub = job['uuid'], job['jobs']['subscription_key']
print('submitted', uuid, flush=True)
t0 = time.time()
while True:
    time.sleep(10)
    st = requests.post(f'{API}/status', headers=H, json={'subscription_key': sub}, timeout=60).json()
    states = [j['status'] for j in st.get('jobs', [])]
    if states and all(s == 'Done' for s in states): break
    if any(s == 'Failed' for s in states): sys.exit(f'failed: {st}')
    if time.time() - t0 > 900: sys.exit('timed out')
dl = requests.post(f'{API}/download', headers=H, json={'task_uuid': uuid}, timeout=60).json()
glbs = [f for f in dl.get('list', []) if f['name'].lower().endswith('.glb')]
if not glbs: sys.exit(f'no glb in {dl}')
os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
open(args.out, 'wb').write(requests.get(glbs[0]['url'], timeout=300).content)
print('saved', args.out, round(os.path.getsize(args.out) / 1e6, 1), 'MB in', int(time.time() - t0), 's')
