"""Sharp ground for the remade grounds (Assets/ThemeFix/mapNN.png, flat colours).

One picture over a 400 m map is only ~5-10 pixels a metre, so the game camera blows it up and the edges go
blurry and stair-stepped. This turns the picture into the "Hole/Ground Surfaces" form: one colour per surface and
a signed distance map per surface (0.5 = edge), which stays crisp at any zoom.

  python -I ground_swap_sdf.py 10 [05 08 09]

Writes next to the ground prefab (Assets/Art/<map>/Built/background_no_wall_NN/):
  background_no_wall_NN_swap_sdf_a.png / _b.png (+ .meta, settings of the old SDF maps)
and rewrites background_no_wall_NN_swap.mat (already used by the prefab) to the Ground Surfaces shader.
The mesh UVs are those of mapNN.png, so the maps line up with no other change. Map 02 has no picture (colours per
face) and is left as it is.
"""
import os, sys, uuid, re
import numpy as np, cv2

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..', '..'))
ART = {'05': 'map05_vuon_thu', '08': 'map08_thi_tran_mua_dong', '09': 'map09_lau_dai_co_tich',
       '10': 'map10_cong_vien_giai_tri'}
SIZE = 2048            # distance map size (old SDF maps were 2048 too)
RANGE = 8.0            # texels each side covered by 0..1 (material _SdfRange)
MIN_AREA = 0.004       # colours under this share of the picture are edge blends, folded into their neighbours
SDF_META = 'Assets/Art/map10_cong_vien_giai_tri/background/GroundTiles/surfaces_sdf_a.png.meta'
SHADER_GUID = 'a18f460070facb2469d646acf4e104f1'   # Hole/Ground Surfaces


def build(m):
    d = os.path.join(ROOT, 'Assets', 'Art', ART[m], 'Built', f'background_no_wall_{m}')
    src = cv2.imread(os.path.join(ROOT, 'Assets', 'ThemeFix', f'map{m}.png'), cv2.IMREAD_COLOR)
    rgb = src[..., ::-1].astype(np.int32)
    h, w = rgb.shape[:2]

    # Palette: the big flat colours. The sea colour (the corner) is outside the island.
    key = (rgb[..., 0] << 16) | (rgb[..., 1] << 8) | rgb[..., 2]
    vals, counts = np.unique(key, return_counts=True)
    sea = int(key[0, 0])
    pal = [int(v) for v, c in sorted(zip(vals, counts), key=lambda t: -t[1]) if c / key.size >= MIN_AREA and int(v) != sea]
    # Merge near-identical colours (e.g. FFFFFF and FDFDFC).
    keep = []
    for v in pal:
        c = np.array([(v >> 16) & 255, (v >> 8) & 255, v & 255])
        if all(np.abs(c - k).max() > 6 for k in keep):
            keep.append(c)
    pal = np.array(keep)
    if len(pal) > 8:
        raise SystemExit(f'map{m}: {len(pal)} colours, the shader takes 8')

    # Pixels close to one palette colour (or the sea) keep it. Edge blends between two colours could sit nearest a
    # third one, so they take the colour of the nearest clean pixel instead; then the sea takes the nearest land.
    def fill(take, label):
        """Pixels where take is False get the label of their nearest pixel where it is True."""
        _, lab = cv2.distanceTransformWithLabels((~take).astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
        lut = np.zeros(lab.max() + 1, np.int32)
        lut[lab[take]] = label[take]
        return lut[lab]
    seac = np.array([(sea >> 16) & 255, (sea >> 8) & 255, sea & 255])
    full = np.vstack([pal, seac[None]])
    diff = np.stack([np.abs(rgb - c).max(-1) for c in full], 0)
    label = diff.argmin(0).astype(np.int32)
    clean = diff.min(0) <= 14
    label = fill(clean, label)
    land = label < len(pal)
    label = fill(land, label)

    # Draw order: largest surface is the base, then by area. Surface i is drawn where it shows once surfaces 0..i
    # are down, with every later surface filled by what lies under it (its nearest pixel of rank <= i). So a later
    # surface sits on exactly the one it borders, and an edge blends just those two colours.
    area = np.bincount(label.ravel(), minlength=len(pal))
    order = list(np.argsort(-area))
    rank = np.empty(len(pal), np.int32); rank[order] = np.arange(len(pal))
    rlabel = rank[label]
    chans = []
    for i in range(1, len(pal)):
        later = (rlabel > i)
        filled = rlabel
        if later.any():
            _, lab = cv2.distanceTransformWithLabels(later.astype(np.uint8), cv2.DIST_L2, 5, labelType=cv2.DIST_LABEL_PIXEL)
            lut = np.zeros(lab.max() + 1, np.int32)
            lut[lab[~later]] = rlabel[~later]
            filled = lut[lab]
        inside = (filled == i).astype(np.uint8)
        sd = cv2.distanceTransform(inside, cv2.DIST_L2, 5) - cv2.distanceTransform(1 - inside, cv2.DIST_L2, 5)
        sd = cv2.GaussianBlur(sd, (0, 0), 0.8)                       # takes the pixel steps out of the edge
        sd = cv2.resize(sd, (SIZE, SIZE), interpolation=cv2.INTER_AREA) * (SIZE / w)
        chans.append(np.clip(0.5 + sd / (2 * RANGE), 0, 1))
    while len(chans) < 7:
        chans.append(np.zeros((SIZE, SIZE), np.float32))
    a = np.stack(chans[0:4], -1); b = np.stack(chans[4:7] + [np.ones((SIZE, SIZE), np.float32)], -1)
    names = []
    for tag, arr in (('a', a), ('b', b)):
        p = os.path.join(d, f'background_no_wall_{m}_swap_sdf_{tag}.png')
        img = (arr * 255 + 0.5).astype(np.uint8)
        cv2.imwrite(p, cv2.cvtColor(img, cv2.COLOR_RGBA2BGRA))
        meta = p + '.meta'
        if os.path.exists(meta):
            guid = re.search(r'guid: (\w+)', open(meta).read()).group(1)
        else:
            guid = uuid.uuid4().hex
            t = open(os.path.join(ROOT, SDF_META)).read()
            open(meta, 'w', newline='\n').write(re.sub(r'guid: \w+', f'guid: {guid}', t, count=1))
        names.append(guid)

    cols = [pal[k] / 255.0 for k in order] + [np.ones(3)] * (8 - len(pal))
    write_mat(d, m, names, cols)
    print(f'map{m}: {len(pal)} surfaces', ['%02X%02X%02X' % tuple(pal[k]) for k in order])
    return a, b, cols


def write_mat(d, m, guids, cols):
    p = os.path.join(d, f'background_no_wall_{m}_swap.mat')
    tex = lambda name, g: (f'    - {name}:\n        m_Texture: {{fileID: ' + (f'2800000, guid: {g}, type: 3}}' if g else '0}') +
                           '\n        m_Scale: {x: 1, y: 1}\n        m_Offset: {x: 0, y: 0}\n')
    colours = ''.join(f'    - _Col{i}: {{r: {c[0]:.6f}, g: {c[1]:.6f}, b: {c[2]:.6f}, a: 1}}\n' for i, c in enumerate(cols))
    dets = ''.join(f'    - _Det{i}: {{r: 0, g: 0, b: 0, a: 0}}\n' for i in range(8))
    text = f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: background_no_wall_{m}_swap
  m_Shader: {{fileID: 4800000, guid: {SHADER_GUID}, type: 3}}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties:
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
{tex('_DetailRatio', None)}{tex('_SdfA', guids[0])}{tex('_SdfB', guids[1])}{tex('_TileGrain', None)}{tex('_TilePavers', None)}    m_Ints: []
    m_Floats:
    - _SdfRange: {RANGE:g}
    m_Colors:
{colours}    - _Color: {{r: 1, g: 1, b: 1, a: 1}}
{dets}    - _TileSize: {{r: 9, g: 4, b: 0, a: 0}}
  m_BuildTextureStacks: []
  m_AllowLocking: 1
"""
    open(p, 'w', newline='\n').write(text)


def preview(m, a, b, cols, out, cx, cy, span, px=1024):
    """Renders a square of the ground (UV centre cx,cy; span in UV) the way the shader does."""
    u = cx + (np.arange(px) / px - 0.5) * span
    v = cy + (np.arange(px) / px - 0.5) * span
    X, Y = np.meshgrid(u * SIZE - 0.5, v * SIZE - 0.5)
    sample = lambda arr: np.stack([cv2.remap(arr[..., k].astype(np.float32), X.astype(np.float32), Y.astype(np.float32),
                                             cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE) for k in range(4)], -1)
    sa, sb = sample(a), sample(b)
    texel = span * SIZE / px                     # texels per screen pixel
    cover = lambda s: np.clip((s - 0.5) * 2 * RANGE / max(texel, 1e-4) + 0.5, 0, 1)[..., None]
    c = np.ones((px, px, 3)) * cols[0]
    for i, s in enumerate([sa[..., 0], sa[..., 1], sa[..., 2], sa[..., 3], sb[..., 0], sb[..., 1], sb[..., 2]]):
        c = c * (1 - cover(s)) + cols[i + 1] * cover(s)
    cv2.imwrite(out, (c[..., ::-1] * 255).astype(np.uint8))


if __name__ == '__main__':
    args = [x for x in sys.argv[1:] if not x.startswith('--')]
    prev = next((x.split('=', 1)[1] for x in sys.argv[1:] if x.startswith('--preview=')), None)
    for m in args or ['05', '08', '09', '10']:
        a, b, cols = build(m)
        if prev:
            preview(m, a, b, cols, os.path.join(prev, f'sharp_{m}.png'), 0.47, 0.45, 0.06)
