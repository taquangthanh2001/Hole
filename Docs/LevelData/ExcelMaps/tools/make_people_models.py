# -*- coding: utf-8 -*-
"""The level 1.2 people of the v3 Excel (2026-11-12): a 4-view sheet per person drawn by Codex in the style of the
theme's other items (the Map 1 worker sheet shows how a person is drawn), then a 3D model by Hyper3D Rodin.
Steps already done (output present) are skipped.

  HYPER3D_KEY_FILE=<key> python make_people_models.py [--sheets-only]
"""
import glob, os, shutil, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
T = os.path.dirname(os.path.abspath(__file__))
CODEX_OUT = os.path.expanduser('~/.codex/generated_images')
WORKER = 'Docs/LevelData/Models/map01_khu_cong_nghiep/L1_factory_worker_01.png'
PEOPLE = [  # map, file name, theme, palette, what
    ('map02_beach_resort', 'beachgoer_02', 'Beach Resort', 'warm sand, coral, sunny yellow and turquoise',
     'beachgoer (người đi tắm biển): small round cartoon tourist in a bright swimsuit with sunglasses and a sun hat, standing'),
    ('map05_vuon_thu', 'human_05', 'Zoo', 'fresh green, warm wood, sunny yellow and safari orange',
     'zoo visitor (con người): small round cartoon visitor in a safari shirt, shorts and a bucket hat, standing'),
    ('map08_thi_tran_mua_dong', 'santa_claus_08', 'Winter Town', 'white snow, icy blue, warm wood',
     'Santa Claus (ông già noel): small round cartoon Santa in a red coat with white fur trim, black belt and a white beard, standing'),
    ('map09_lau_dai_co_tich', 'witch_09', 'Fairytale Castle', 'pastel pink, royal blue, gold and fresh green',
     'witch (phù thủy): small round friendly cartoon witch in a purple robe and a tall pointed hat, standing'),
    ('map10_cong_vien_giai_tri', 'children_10', 'Amusement Park', 'candy pink, turquoise, sunny yellow and red',
     'child (trẻ em): small round cartoon kid in a colourful t-shirt and a cap, holding a balloon string short, standing'),
]
def log(*a): print(*a, flush=True)
def prompt(theme, palette, what):
    return f'''$imagegen Create one 3D model turnaround reference sheet of a single character for a casual mobile 3D game, theme "{theme}".

OBJECT: {what}. Item level 1 of the theme (the smallest things). One single person, chunky toy proportions like the attached worker (big head, short body), about 1.7 m tall.
The first attached image shows how a person is drawn in this game (the worker): keep that toy style, proportions and level of detail, but make this theme's character. The second image is the theme's item sheet: use its colours and style.

Show the SAME character four times in one row, same size and scale, evenly spaced, each view clearly separated: front view, side view, back view, and three-quarter view from above. Clean flat light-grey background, soft even studio light, soft contact shadow under each view, no environment.

STYLE: GLOSSY TOY CASUAL 3D, stylized low-to-mid-poly, rounded beveled shapes, smooth plastic-like materials, palette {palette}, clear silhouette, suitable as a reference for 3D modelling.

Do NOT include: text, labels, numbers, logos, grids, arrows, measurement lines, other objects or other people, photorealism.'''
def codex(text, images, out):
    if os.path.exists(out): return
    before = set(os.listdir(CODEX_OUT)) if os.path.isdir(CODEX_OUT) else set()
    exe = shutil.which('codex.cmd') or shutil.which('codex') or 'codex'
    args = [exe, 'exec', '--skip-git-repo-check', '-']
    for im in images: args += ['--image', im]
    for attempt in range(3):
        subprocess.run(args, input=text, text=True, encoding='utf-8', stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=900)
        new = [d for d in os.listdir(CODEX_OUT) if d not in before] if os.path.isdir(CODEX_OUT) else []
        pngs = sorted((p for d in new for p in glob.glob(os.path.join(CODEX_OUT, d, '*.png'))), key=os.path.getmtime)
        if pngs: shutil.copy(pngs[-1], out); log('codex ->', out); return
        log('codex gave no picture, retry', attempt + 1, out)
    log('CODEX FAILED', out)
jobs = []
for m, name, theme, pal, what in PEOPLE:
    sheet = f'Docs/LevelData/Models/{m}/L1_{name}.png'
    os.makedirs(f'Docs/LevelData/Models/{m}/prompts', exist_ok=True)
    text = prompt(theme, pal, what); open(f'Docs/LevelData/Models/{m}/prompts/L1_{name}.txt', 'w', encoding='utf-8').write(text)
    codex(text, [WORKER, f'Docs/LevelData/Models/{m}/overview.png'], sheet)
    if os.path.exists(sheet): jobs.append((sheet, f'Assets/Art/{m}/items/L1_{name}.glb'))
def rodin(job):
    src, out = job
    if os.path.exists(out): return f'{out} (had)'
    for attempt in range(3):
        r = subprocess.run([sys.executable, f'{T}/rodin_3d.py', src, out, '--views', '4'], capture_output=True, text=True)
        if r.returncode == 0 and os.path.exists(out): return out
        time.sleep(20)
    return f'{out} FAILED: {r.stdout[-300:]} {r.stderr[-300:]}'
if '--sheets-only' in sys.argv: log('sheets only'); sys.exit()
with ThreadPoolExecutor(5) as ex:
    for res in ex.map(rodin, jobs): log('rodin', res)
log('done')
