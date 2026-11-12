# -*- coding: utf-8 -*-
"""Land area for a map: 2.6 times the footprints of all its Excel items at their shown size (Map 2: 26 000 m2 for
7 300 m2 of footprints looked right), at least 22 000 m2.   python map_area.py map03_dao_nui_lua"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import level_config as lc
cfg = lc.load(sys.argv[1]); size = lc.shown_sizes(cfg['items'])
total = sum(it['count'] * size[it['name']] ** 2 * .8 for it in cfg['items'])
# 3.5 left the v3 maps (30 level-15 items) with big empty parts: 2.6 since 2026-11-12 (AREA_FACTOR to try others).
print(int(max(22000, float(os.environ.get('AREA_FACTOR', '2.6')) * total)))
