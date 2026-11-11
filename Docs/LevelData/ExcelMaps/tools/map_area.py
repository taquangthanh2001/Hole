# -*- coding: utf-8 -*-
"""Land area for a map: 3.5 times the footprints of all its Excel items at their shown size (Map 2: 26 000 m2 for
7 300 m2 of footprints looked right), at least 22 000 m2.   python map_area.py map03_dao_nui_lua"""
import sys, openpyxl
NN = sys.argv[1][3:5]
MIN_SIZE = {1: 1.4, 2: 1.8, 3: 2.4, 4: 3.2, 5: 4.5, 6: 6.5, 7: 10.0, 8: 12.0}
wb = openpyxl.load_workbook('Docs/LevelData/LevelConfig_800item_v2.xlsx', data_only=True)
row = next(r for r in wb['Maps'].iter_rows(values_only=True) if r[0] == f'Map {int(NN)}')
items = sorted((r for r in wb['Items'].iter_rows(min_row=3, values_only=True) if r[0] and str(r[0]).endswith('_' + NN)), key=lambda r: r[2])
total, prev = 0.0, 0
for r in items:
    lvl = int(r[2]); s = max(float(r[3]), MIN_SIZE[lvl], prev * 1.15); prev = s
    total += row[6 + lvl] * s * s * .8
print(int(max(22000, 3.5 * total)))
