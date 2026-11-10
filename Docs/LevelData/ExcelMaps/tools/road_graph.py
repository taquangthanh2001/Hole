# -*- coding: utf-8 -*-
"""Road centre lines of a top-down ground render: thins the road mask to one-pixel lines (Zhang-Suen), then traces
them into paths between junctions and dead ends. Each path is a list of (x, y) pixels in order, with the road
half-width (pixels) at every point. Used to put speed bumps across the road at even spacing, away from junctions."""
import cv2, numpy as np


def thin(mask):
    img = (mask > 0).astype(np.uint8)
    img = np.pad(img, 1)
    while True:
        changed = False
        for step in (0, 1):
            P = [np.roll(np.roll(img, -dy, 0), -dx, 1) for dy, dx in ((-1, 0), (-1, 1), (0, 1), (1, 1), (1, 0), (1, -1), (0, -1), (-1, -1))]
            B = sum(P)
            seq = P + [P[0]]
            A = sum(((seq[i] == 0) & (seq[i + 1] == 1)).astype(np.uint8) for i in range(8))
            p2, p4, p6, p8 = P[0], P[2], P[4], P[6]
            c1 = (p2 * p4 * p6 == 0) if step == 0 else (p2 * p4 * p8 == 0)
            c2 = (p4 * p6 * p8 == 0) if step == 0 else (p2 * p6 * p8 == 0)
            rm = (img == 1) & (B >= 2) & (B <= 6) & (A == 1) & c1 & c2
            if rm.any(): img[rm] = 0; changed = True
        if not changed: break
    return img[1:-1, 1:-1]


def paths(road_mask, min_len=20):
    m = cv2.morphologyEx((road_mask > 0).astype(np.uint8), cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8))
    m = cv2.morphologyEx(m, cv2.MORPH_OPEN, np.ones((9, 9), np.uint8))
    half = cv2.distanceTransform(m, cv2.DIST_L2, 5)
    sk = thin(m)
    H, W = sk.shape
    nb = lambda y, x: [(y + dy, x + dx) for dy in (-1, 0, 1) for dx in (-1, 0, 1) if (dy or dx) and 0 <= y + dy < H and 0 <= x + dx < W and sk[y + dy, x + dx]]
    ys, xs = np.nonzero(sk)
    deg = {(y, x): len(nb(y, x)) for y, x in zip(ys, xs)}
    nodes = {p for p, d in deg.items() if d != 2}
    seen, out = set(), []
    for start in nodes:
        for first in nb(*start):
            if (start, first) in seen: continue
            path, prev, cur = [start], start, first
            while True:
                path.append(cur)
                if cur in nodes: break
                nxt = [q for q in nb(*cur) if q != prev and q not in path[-3:]]
                if not nxt: break
                prev, cur = cur, nxt[0]
            seen.add((start, first)); seen.add((path[-1], path[-2]))
            if len(path) >= min_len:
                out.append(dict(pts=[(x, y) for y, x in path], half=[float(half[y, x]) for y, x in path],
                                ends=(deg[path[0]], deg.get(path[-1], 1))))
    junctions = [(x, y) for (y, x), d in deg.items() if d >= 3]
    return out, junctions, half


def centre(road_mask):
    """Centre-line pixels (x, y arrays), road half-width image, and for each centre pixel the number of road arms
    leaving a circle around it: 2 on a plain road, 1 at a dead end, 3 or more at a junction."""
    m = cv2.morphologyEx((road_mask > 0).astype(np.uint8), cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8))
    m = cv2.morphologyEx(m, cv2.MORPH_OPEN, np.ones((9, 9), np.uint8))
    half = cv2.distanceTransform(m, cv2.DIST_L2, 5)
    sk = thin(m)
    ys, xs = np.nonzero(sk)
    return xs, ys, half, m


def arms(m, x, y, r):
    """Road arms crossing a circle of radius r around (x, y): runs of road pixels along the circle."""
    a = np.linspace(0, 2 * np.pi, 180, endpoint=False)
    cx = np.clip((x + r * np.cos(a)).astype(int), 0, m.shape[1] - 1); cy = np.clip((y + r * np.sin(a)).astype(int), 0, m.shape[0] - 1)
    on = m[cy, cx] > 0
    if on.all(): return 0
    return int(((on) & ~np.roll(on, 1)).sum())
