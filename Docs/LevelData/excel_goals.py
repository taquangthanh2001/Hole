"""Win goals of each level from the level Excel (sheet Maps: "Muc tieu 1/2: model / so luong") to level_goals_v3.json.

Unity reads that file in Tools/Hole Game/Levels/Use V3 Maps For Levels 1-10.
Run:  PYTHONPATH=Temp/pylib python -I Docs/LevelData/excel_goals.py [Docs/LevelData/LevelConfig_800item_v2.xlsx]
"""
import json
import os
import sys

sys.path.insert(0, os.path.join(os.getcwd(), "Temp", "pylib"))
import openpyxl  # noqa: E402

src = sys.argv[1] if len(sys.argv) > 1 else "Docs/LevelData/LevelConfig_800item_v2.xlsx"
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "level_goals_v3.json")

ws = openpyxl.load_workbook(src, read_only=True, data_only=True)["Maps"]
rows = list(ws.iter_rows(values_only=True))
header = next(i for i, r in enumerate(rows) if r and r[0] == "Map")
cols = rows[header]
scene_col = cols.index("Scene")
goal_cols = [(i, i + 1) for i, c in enumerate(cols) if isinstance(c, str) and c.startswith("Mục tiêu") and c.endswith("model")]

levels = []
for r in rows[header + 1:]:
    if not r or not r[scene_col]:
        continue
    models, counts = [], []
    for m, n in goal_cols:
        if r[m] and r[n]:
            models.append(str(r[m]).strip())
            counts.append(int(r[n]))
    levels.append({"scene": str(r[scene_col]).strip() + "_A", "models": models, "counts": counts})

with open(out, "w", encoding="utf-8") as f:
    json.dump({"levels": levels}, f, indent=1)
for lv in levels:
    print(lv["scene"], list(zip(lv["models"], lv["counts"])))
