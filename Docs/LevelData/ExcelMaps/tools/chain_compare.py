# -*- coding: utf-8 -*-
"""Swallowing-chain metrics of saved layouts (placements.json), so an older layout can be measured the same way as a new one.

    python chain_compare.py --source <workbook> --layouts <folder> --variant A_Natural
"""
import argparse, glob, importlib.util, json, os
here = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location('v3', os.path.join(here, 'generate_v3.py'))
v3 = importlib.util.module_from_spec(spec); spec.loader.exec_module(v3)
ap = argparse.ArgumentParser(); ap.add_argument('--source', required=True); ap.add_argument('--layouts', required=True); ap.add_argument('--variant', default='A_Natural')
args = ap.parse_args()
cfgs, _ = v3.gen.read_config(args.source)
out = {}
for cfg in cfgs:
    n = int(cfg['id'].split()[1])
    path = glob.glob(os.path.join(args.layouts, f'map{n:02d}_*', args.variant, 'placements.json'))
    if not path: continue
    items = {i['model']: i for i in cfg['items']}
    objs = [(items[r['prefabId']], r['position'][0], r['position'][2]) for r in json.load(open(path[0], encoding='utf-8')) if r['itemLevel'] >= 6]
    out[cfg['id']] = v3.chain_metrics(objs)
print(json.dumps(out, ensure_ascii=False))
