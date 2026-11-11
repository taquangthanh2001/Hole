# -*- coding: utf-8 -*-
"""Prompts that split a level-7 building sheet into a stackable BODY (one floor) and a ROOF, as done for the Map 1
warehouse. Writes <map>/parts/prompts/<name>_body.txt and _roof.txt next to the item sheets.

  python parts_prompts.py Docs/LevelData/Models/<map>/L7_<name>.png
"""
import os, sys
sheet = sys.argv[1]
base = os.path.splitext(os.path.basename(sheet))[0].split('_', 1)[1]          # L7_beach_cafe_02 -> beach_cafe_02
out = os.path.join(os.path.dirname(sheet), 'parts', 'prompts'); os.makedirs(out, exist_ok=True)
COMMON = """Show the SAME piece four times in one row, same size and scale, evenly spaced: front view, side view, back view, and three-quarter view from above. Clean flat light-grey background, soft even studio light, soft contact shadow, no environment.

STYLE: GLOSSY TOY CASUAL 3D, stylized low-to-mid-poly, rounded beveled shapes, smooth plastic-like materials, clear silhouette, suitable as a reference for 3D modelling."""
body = f"""$imagegen Create one 3D model turnaround reference sheet of a single modular game piece: the WALL BOX ONLY of the attached building, as one stackable floor.

The attached image shows the full building in four views. Keep exactly its design, colours, doors, windows, awnings and trims at wall level. Draw only the body below the roof, with NO roof and nothing standing on top: the top is completely flat and level, showing a plain flat top surface with a thin trim around the edge.

The box must stack: its flat top and its flat bottom are exactly the same footprint, the walls are straight and vertical, so several identical boxes can be placed on top of each other and a separate roof can sit on the top one. Do not add a base plate wider than the walls.

{COMMON}

Do NOT include: a roof, domes, chimneys, signs on top, text, labels, numbers, logos, grids, arrows, measurement lines, other objects, photorealism."""
roof = f"""$imagegen Create one 3D model turnaround reference sheet of a single modular game piece: the ROOF ONLY of the attached building.

The attached image shows the full building in four views. Keep exactly its design and colours. Draw only the roof part with everything that stands on it (domes, arches, chimneys, signs on top) and its thin eaves. Remove everything below the roof: no walls, no doors, no windows of the walls.

The roof must be a clean separate piece that sits on top of a box: its underside is completely flat and level, exactly the same footprint as the top of the building's walls, so it can be placed on one wall module or on a stack of them.

{COMMON}

Do NOT include: walls, text, labels, numbers, logos, grids, arrows, measurement lines, other objects, photorealism."""
for n, t in (('body', body), ('roof', roof)):
    p = os.path.join(out, f'{base}_{n}.txt'); open(p, 'w', encoding='utf-8').write(t); print(p)
