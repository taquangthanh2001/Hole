# -*- coding: utf-8 -*-
"""A new island ground for a map of the v3 Excel (2026-11-12): Codex draws it straight from above, from the island
shape, road style, areas and landmark of the "Khu vực" sheet; the theme's earlier ground is attached only for its
colours and drawing style. Output: Docs/LevelData/MapAssets/<map>/background/ground_top.png (prompt next to it).
The earlier ground is kept once as ground_top_style.png. An existing ground_top.png is kept unless --redo.

  python make_ground_new.py map02a_beach_resort [--redo]
"""
import glob, os, shutil, subprocess, sys
import openpyxl
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import level_config as lc
sys.stdout.reconfigure(encoding='utf-8')

THEME_EN = {'02': 'Beach Resort', '05': 'Zoo', '08': 'Winter Town', '09': 'Fairytale Castle', '10': 'Amusement Park'}
CODEX_OUT = os.path.expanduser('~/.codex/generated_images')
M = sys.argv[1]; redo = '--redo' in sys.argv
cfg = lc.load(M)
out_dir = f'Docs/LevelData/MapAssets/{M}/background'; os.makedirs(out_dir, exist_ok=True)
out = f'{out_dir}/ground_top.png'
base_dir = f'Docs/LevelData/MapAssets/{cfg["base"]}/background'
style = f'{base_dir}/ground_top_style.png'
if not os.path.exists(style): shutil.copy(f'{base_dir}/ground_top.png', style)
done = f'{out_dir}/ground_top_v3.done'
if os.path.exists(done) and not redo: sys.exit(f'{out} already drawn (--redo to draw again)')

wb = openpyxl.load_workbook(lc.XLSX, data_only=True); sh = wb['Mẫu hình đảo']
shapes = {str(r[1]).strip().lower(): r[3] for r in sh.iter_rows(min_row=5, values_only=True) if r[1]}
roads = {str(r[8]).strip().lower(): r[9] for r in sh.iter_rows(min_row=5, values_only=True) if len(r) > 9 and r[8]}
shape = shapes.get(str(cfg['shape']).strip().lower(), cfg['shape'])
road = roads.get(str(cfg['roads'] or '').strip().lower(), cfg['roads'])
zones = ', '.join(cfg['zones'])
prompt = f'''$imagegen Draw a NEW island for a casual 3D hole game, as a GROUND TEXTURE seen exactly straight from above (orthographic top-down, camera pointing straight down, no perspective, no tilt, no horizon, no side faces visible). Theme: {THEME_EN[cfg["nn"]]}.

ISLAND OUTLINE: shaped like {shape}. The outline must read clearly as that shape at a glance, with smooth rounded edges. The island fills most of the square picture.
PATHS: {road}. The paths are wide paved walkways (about 1/40 of the picture wide), all connected, in ONE colour that is clearly different from the blocks.
BLOCKS: the walkways split the land into roomy flat blocks (lots) of plain ground in one even colour, where buildings will stand later; a few blocks are large and nearly square. Keep a thin even shore band along the whole edge in its own colour.
AREAS (themed by colour and ground pattern only): {zones}. In the middle leave one big empty plaza for the landmark: {cfg["landmark"]}.
Every part of the land is connected; every narrow part, neck or bridge is at least 1/12 of the picture wide.

The attached picture is an earlier island of this theme: use it ONLY for the colours, ground materials and flat toy drawing style. Do NOT copy its outline or its layout.

The ground is completely flat and empty: no buildings, no objects, no trees, no people, no walls, no fences, no shadows. Around the island there is only flat plain water in ONE solid even colour (pure blue #1E90FF), no waves, no foam, no shading.

Square image. Do NOT include: text, labels, numbers, grids, arrows, objects of any kind, perspective, side walls of the island.'''
open(f'{out_dir}/ground_top_prompt_v3.txt', 'w', encoding='utf-8').write(prompt)
before = set(os.listdir(CODEX_OUT)) if os.path.isdir(CODEX_OUT) else set()
exe = shutil.which('codex.cmd') or shutil.which('codex') or 'codex'
for attempt in range(3):
    subprocess.run([exe, 'exec', '--skip-git-repo-check', '-', '--image', style], input=prompt, text=True, encoding='utf-8',
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=900)
    new = [d for d in os.listdir(CODEX_OUT) if d not in before]
    pngs = sorted((p for d in new for p in glob.glob(os.path.join(CODEX_OUT, d, '*.png'))), key=os.path.getmtime)
    if pngs: shutil.copy(pngs[-1], out); open(done, 'w').write(pngs[-1]); print(M, '->', out, flush=True); sys.exit()
    print(M, 'codex gave no picture, retry', attempt + 1, flush=True)
sys.exit(f'{M}: codex failed')
