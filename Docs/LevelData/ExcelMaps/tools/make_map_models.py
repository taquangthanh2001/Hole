# -*- coding: utf-8 -*-
"""Every 3D model of one map, from its pictures (README_MapFromModels.md, section 2b):
  - the straight wall piece cut from background/wall.png (top row, two views)
  - L7 split into a stackable body and a roof: two turnaround sheets drawn by Codex from the L7 sheet
  - the ground redrawn straight from above by Codex, then a flat slab model of it (make_ground_glb.py)
  - every item, the wall, the body and the roof made 3D by Hyper3D Rodin (rodin_3d.py), several at once
Steps already done (output file present) are skipped, so a run can be repeated after a failure.

  HYPER3D_KEY_FILE=<key> python make_map_models.py map03_dao_nui_lua [--area 26000]
"""
import argparse, glob, os, shutil, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from PIL import Image

T = os.path.dirname(os.path.abspath(__file__))
ap = argparse.ArgumentParser(); ap.add_argument('map'); ap.add_argument('--area', type=float, default=26000)
args = ap.parse_args()
M = args.map; nn = M[3:5]
MODELS = f'Docs/LevelData/Models/{M}'; ASSETS = f'Docs/LevelData/MapAssets/{M}/background'; ART = f'Assets/Art/{M}'
os.makedirs(f'{ART}/items/parts', exist_ok=True); os.makedirs(f'{ART}/background', exist_ok=True)
CODEX_OUT = os.path.expanduser('~/.codex/generated_images')
def log(*a): print(f'[{M}]', *a, flush=True)

# 1) Wall: the top row of the wall sheet (the straight piece, front and three-quarter view).
wall_sheet = f'{ASSETS}/wall_straight_sheet.png'
if not os.path.exists(wall_sheet):
    im = Image.open(f'{ASSETS}/wall.png').convert('RGB'); a = np.asarray(im).astype(int)
    bg = np.median(a[:5, :5].reshape(-1, 3), 0)
    fg = (np.abs(a - bg).sum(2) > 40).any(1)
    rows = np.nonzero(fg)[0]; top = rows[0]
    end = top
    while end < len(fg) and fg[end]: end += 1
    cols = np.nonzero((np.abs(a[top:end] - bg).sum(2) > 40).any(0))[0]
    im.crop((max(0, cols[0] - 30), max(0, top - 30), min(im.width, cols[-1] + 30), min(im.height, end + 30))).save(wall_sheet)
    log('wall sheet', Image.open(wall_sheet).size)

# 2) Codex pictures, one at a time (each run's picture is the newest folder in ~/.codex/generated_images).
def codex(prompt_file, image, out):
    if os.path.exists(out): return
    before = set(os.listdir(CODEX_OUT)) if os.path.isdir(CODEX_OUT) else set()
    for attempt in range(3):
        # The prompt goes in on stdin ('-'): a many-line argument does not survive the Windows command shim.
        subprocess.run([shutil.which('codex.cmd') or shutil.which('codex') or 'codex', 'exec', '--skip-git-repo-check', '-', '--image', image],
                       input=open(prompt_file, encoding='utf-8').read(), text=True, encoding='utf-8',
                       stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=900)
        new = [d for d in os.listdir(CODEX_OUT) if d not in before]
        pngs = sorted((p for d in new for p in glob.glob(os.path.join(CODEX_OUT, d, '*.png'))), key=os.path.getmtime)
        if pngs: shutil.copy(pngs[-1], out); log('codex ->', out); return
        log('codex gave no picture, retry', attempt + 1)
    sys.exit(f'codex failed for {out}')

l7 = glob.glob(f'{MODELS}/L7_*.png')[0]
stem = os.path.splitext(os.path.basename(l7))[0].split('_', 1)[1]
if not os.path.exists(f'{MODELS}/parts/prompts/{stem}_body.txt'): subprocess.run([sys.executable, f'{T}/parts_prompts.py', l7], check=True, stdout=subprocess.DEVNULL)
for part in ('body', 'roof'):
    codex(f'{MODELS}/parts/prompts/{stem}_{part}.txt', l7, f'{MODELS}/parts/{stem}_{part}.png')
ground_prompt = f'{ASSETS}/ground_top_prompt.txt'
if not os.path.exists(ground_prompt): shutil.copy('Docs/LevelData/MapAssets/map02_beach_resort/background/ground_top_prompt.txt', ground_prompt)
codex(ground_prompt, f'{ASSETS}/background_no_wall.png', f'{ASSETS}/ground_top.png')

# 3) Rodin, five at a time.
jobs = [(p, f'{ART}/items/{os.path.basename(p)[:-4]}.glb', 4) for p in sorted(glob.glob(f'{MODELS}/L*.png')) if not os.path.basename(p).startswith('L7_')]
jobs += [(f'{MODELS}/parts/{stem}_{part}.png', f'{ART}/items/parts/{stem}_{part}.glb', 4) for part in ('body', 'roof')]
jobs += [(wall_sheet, f'{ART}/background/wall_straight_{nn}.glb', 2)]
def rodin(job):
    src, out, views = job
    if os.path.exists(out): return f'{out} (had)'
    for attempt in range(3):
        r = subprocess.run([sys.executable, f'{T}/rodin_3d.py', src, out, '--views', str(views)], capture_output=True, text=True)
        if r.returncode == 0 and os.path.exists(out): return out
        time.sleep(20)
    return f'{out} FAILED: {r.stdout[-300:]} {r.stderr[-300:]}'
with ThreadPoolExecutor(5) as ex:
    for res in ex.map(rodin, jobs): log('rodin', res)

# 4) Ground model.
g = f'{ART}/background/background_no_wall_{nn}.glb'
if not os.path.exists(g):
    subprocess.run([sys.executable, f'{T}/make_ground_glb.py', f'{ASSETS}/ground_top.png', g, '--area', str(args.area)], check=True)
log('done')
