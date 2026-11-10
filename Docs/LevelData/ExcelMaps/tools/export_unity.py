# -*- coding: utf-8 -*-
"""Writes unity_level.json next to each variant: the same locked layout in the flat form Unity's JsonUtility can read.

    python export_unity.py --source Docs/LevelData/LevelConfig_800item.xlsx --out Docs/LevelData/ExcelMaps_800
"""
import argparse, glob, importlib.util, json, os

ap = argparse.ArgumentParser(); ap.add_argument('--source', required=True); ap.add_argument('--out', required=True)
args = ap.parse_args()
spec = importlib.util.spec_from_file_location('gen', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'generate_maps.py'))
gen = importlib.util.module_from_spec(spec); spec.loader.exec_module(gen)
wb_maps, _ = gen.read_config(args.source)
written = 0
for cfg in wb_maps:
    n = int(cfg['id'].split()[1]); slug = gen.THEME[n][0]
    types = {i['model']: i['type'] for i in cfg['items']}
    wb = gen.load_workbook(args.source, data_only=True)['Maps']
    row = cfg['row']
    for folder in glob.glob(os.path.join(args.out, f'map{n:02d}_{slug}', '*')):
        layout_path = os.path.join(folder, 'layout.json')
        if not os.path.exists(layout_path): continue
        layout = json.load(open(layout_path, encoding='utf-8'))
        rows = json.load(open(os.path.join(folder, 'placements.json'), encoding='utf-8'))
        data = dict(mapId=cfg['id'], theme=cfg['theme'], scene=cfg['scene'], variant=layout['variant'][0], time=float(cfg['time'] or 120), bots=cfg['bots'],
                    skill=float(str(wb.cell(row, 6).value).replace(',', '.')), coins=int(wb.cell(row, 7).value or 0),
                    groundColor=[c / 255 for c in gen.GROUND_COLOUR[n]],
                    boundaryX=[p[0] for p in layout['boundary']], boundaryZ=[p[1] for p in layout['boundary']],
                    spawnX=layout['playerSpawn'][0], spawnZ=layout['playerSpawn'][2], botX=[b[0] for b in layout['botSpawns']], botZ=[b[2] for b in layout['botSpawns']],
                    items=[dict(id=r['instanceId'], prefabId=r['prefabId'], type=types[r['prefabId']], level=r['itemLevel'], x=r['position'][0], z=r['position'][2], yaw=r['rotationY'],
                                kind=r['footprint']['kind'], radius=r['footprint'].get('radius', 0.0), length=r['footprint'].get('length', 0.0), width=r['footprint'].get('width', 0.0)) for r in rows])
        with open(os.path.join(folder, 'unity_level.json'), 'w', encoding='utf-8') as f: json.dump(data, f, ensure_ascii=False)
        written += 1
print('written', written)
