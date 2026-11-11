# -*- coding: utf-8 -*-
"""Reads Temp/ground_top.png (straight-down render of the Map 1 ground) and finds where things go:
warehouse pads (a solid yellow door band on their top edge), container yards (speckled yellow grid), parking lots
(light stripes), grass tree spots and the road. Writes Temp/ground_slots.json (pixels) and Temp/ground_slots.png."""
import json, cv2, numpy as np

im = cv2.imread('Temp/ground_top.png'); h, w = im.shape[:2]
hsv = cv2.cvtColor(im, cv2.COLOR_BGR2HSV).astype(int)
S, V = hsv[..., 1], hsv[..., 2]
b, g, r = [im[..., i].astype(int) for i in range(3)]
land = ~((b > 200) & (g < 40) & (r < 40))
road = land & (V < 135) & (S < 70)
grass = land & (g > r + 15) & (g > b + 30)
yellow = (land & (r > 170) & (g > 150) & (b < 140) & ~grass).astype(np.uint8)

# Door bands: yellow that survives a wide horizontal opening (solid strips), wider than tall.
solid = cv2.morphologyEx(yellow, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_RECT, (25, 9)))
solid = cv2.morphologyEx(solid, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_RECT, (15, 5)))
n, lab, st, cen = cv2.connectedComponentsWithStats(solid)
pads = []
for i in range(1, n):
    x, y, bw, bh, area = st[i]
    if bw < 60 or bw > 260 or bh > 90 or area < 900 or area / (bw * bh) < .45: continue
    # The pad runs down from the band: its depth is about its width (warehouse footprint is nearly square).
    depth = int(bw * 1.05)
    box = (x, y, bw, min(depth, h - y))
    region = land[y:y + box[3], x:x + bw]
    if region.mean() < .85: continue
    pads.append(dict(x=int(x), y=int(y), w=int(bw), h=int(box[3])))

# Container yards: speckled yellow, dense in a window but not a solid band, and not on a pad.
dens = cv2.blur(yellow.astype(np.float32), (41, 41))
padmask = np.zeros((h, w), np.uint8)
for p in pads: padmask[p['y']:p['y'] + p['h'], p['x']:p['x'] + p['w']] = 1
grid = ((dens > .22) & (dens < .75) & (solid == 0) & (padmask == 0) & land).astype(np.uint8)
grid = cv2.morphologyEx(grid, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_RECT, (21, 21)))
n, lab, st, cen = cv2.connectedComponentsWithStats(grid)
yards = [dict(x=int(st[i][0]), y=int(st[i][1]), w=int(st[i][2]), h=int(st[i][3]), area=int(st[i][4])) for i in range(1, n) if st[i][4] > 2500]

# Parking lots: thin light stripes (much lighter than their neighbourhood, little colour), grouped.
gray = cv2.cvtColor(im, cv2.COLOR_BGR2GRAY).astype(np.float32)
local = cv2.blur(gray, (31, 31))
stripes = (land & (gray > local + 18) & (S < 45) & ~grass & ~road & (padmask == 0)).astype(np.uint8)
lots_m = cv2.morphologyEx(stripes, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_RECT, (29, 29)))
lots_m = cv2.morphologyEx(lots_m, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_RECT, (25, 25)))
n, lab, st, cen = cv2.connectedComponentsWithStats(lots_m)
lots = []
for i in range(1, n):
    x, y, bw, bh, area = st[i]
    if area < 3000: continue
    sub = stripes[y:y + bh, x:x + bw]
    # Stripe direction: stripes across the lot mean cars park along that axis.
    vert = np.abs(np.diff(sub.astype(int), axis=1)).sum(); horiz = np.abs(np.diff(sub.astype(int), axis=0)).sum()
    lots.append(dict(x=int(x), y=int(y), w=int(bw), h=int(bh), area=int(area), stripes='vertical' if vert > horiz else 'horizontal'))

# Tree spots: the brown dots drawn on the grass (and its edges). Also written to Temp/tree_spots.json.
H_ = hsv[..., 0]
near = cv2.dilate(grass.astype(np.uint8), np.ones((25, 25), np.uint8))
brown = ((H_ <= 28) & (S > 35) & (V > 25) & (V < 200) & (near > 0) & ~(g > r + 5)).astype(np.uint8)
brown = cv2.morphologyEx(brown, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
n, lab, st, cen = cv2.connectedComponentsWithStats(brown)
trees = [dict(x=float(cen[i][0]), y=float(cen[i][1])) for i in range(1, n)
         if 50 <= st[i][4] <= 2500 and .45 < st[i][2] / max(1, st[i][3]) < 2.2 and st[i][4] / (st[i][2] * st[i][3]) > .4]
json.dump([[t['x'], t['y']] for t in trees], open('Temp/tree_spots.json', 'w'))

# Road centre points for things along the road.
skel = cv2.erode(road.astype(np.uint8), np.ones((15, 15), np.uint8))
ys, xs = np.nonzero(skel)
road_pts = [[int(x), int(y)] for x, y in zip(xs[::40], ys[::40])]

json.dump(dict(width=w, height=h, pads=pads, yards=yards, lots=lots, trees=trees, road=road_pts, land=int(land.sum())), open('Temp/ground_slots.json', 'w'))
cv2.imwrite('Temp/ground_land.png', (land * 255).astype(np.uint8))
cv2.imwrite('Temp/ground_road.png', (road * 255).astype(np.uint8))
out = (im * .55).astype(np.uint8)
for p in pads: cv2.rectangle(out, (p['x'], p['y']), (p['x'] + p['w'], p['y'] + p['h']), (255, 80, 255), 4)
for p in yards: cv2.rectangle(out, (p['x'], p['y']), (p['x'] + p['w'], p['y'] + p['h']), (0, 230, 255), 4)
for p in lots: cv2.rectangle(out, (p['x'], p['y']), (p['x'] + p['w'], p['y'] + p['h']), (255, 255, 255), 4)
for t in trees: cv2.circle(out, (int(t['x']), int(t['y'])), 6, (0, 255, 0), -1)
cv2.imwrite('Temp/ground_slots.png', out)
print('pads', len(pads), 'yards', len(yards), 'lots', len(lots), 'trees', len(trees), 'pad widths', sorted(p['w'] for p in pads))
