# Cadres des portraits de race (maquette « Création du personnage ») : bord et coins ciselés, centre transparent.
# python -I frames.py <maquette> <dossier Skin> <aperçu.png>
import sys, numpy as np
from PIL import Image
src, out, prev = sys.argv[1], sys.argv[2], sys.argv[3]
im = Image.open(src).convert('RGB')
UP = 3
M = 3          # marge autour de la case (lueur dorée de la case choisie)
BAND = 4       # épaisseur du bord, en pixels de maquette
CORNER = 10    # taille des coins ciselés

def frame(box, glow):
    x0, y0, x1, y1 = box
    crop = im.crop((x0 - M, y0 - M, x1 + M, y1 + M))
    w, h = crop.size
    a = np.asarray(crop).astype(np.float32)
    lum = a.mean(2)
    yy, xx = np.mgrid[0:h, 0:w]
    dx = np.minimum(xx - M, (w - 1 - M) - xx)
    dy = np.minimum(yy - M, (h - 1 - M) - yy)
    d = np.minimum(dx, dy)                       # < 0 : hors de la case
    alpha = np.zeros((h, w), np.float32)
    alpha[(d >= 0) & (d < BAND)] = 1.0
    alpha[(d >= BAND) & (d < BAND + 1)] = 0.5
    corner = (dx < CORNER) & (dy < CORNER) & (d >= 0)
    alpha[corner] = np.maximum(alpha[corner], np.clip((lum[corner] - 70) / 50, 0, 1))
    out_ = d < 0
    alpha[out_] = np.clip((lum[out_] - 25) / 60, 0, 1) * (0.9 if glow else 0.4)
    # Symétrie : moyenne avec les miroirs (des coins réguliers, sans le portrait qui déborde).
    rgba = np.dstack([a, alpha * 255])
    sym = (rgba + rgba[:, ::-1] + rgba[::-1] + rgba[::-1, ::-1]) / 4
    # Les bords entre les coins : la médiane, profondeur par profondeur (efface les mèches du portrait qui débordent).
    c0, c1 = M + CORNER, w - M - CORNER
    r0, r1 = M + CORNER, h - M - CORNER
    for y in list(range(0, r0)) + list(range(r1, h)):
        sym[y, c0:c1] = np.median(sym[y, c0:c1], axis=0)
    for x in list(range(0, c0)) + list(range(c1, w)):
        sym[r0:r1, x] = np.median(sym[r0:r1, x], axis=0)
    img = Image.fromarray(sym.clip(0, 255).astype(np.uint8))
    return img.resize((w * UP, h * UP), Image.LANCZOS)

s = (M + CORNER) * UP
name = f'@{s},{s},{s},{s}s0.55'
normal = frame((958, 78, 1036, 162), False)
selected = frame((868, 77, 947, 162), True)
arr = np.asarray(normal).astype(np.float32)
hover = arr.copy(); hover[..., :3] = np.clip(hover[..., :3] * 1.35, 0, 255)
hover = Image.fromarray(hover.astype(np.uint8))
normal.save(f'{out}/portrait_frame{name}.png')
hover.save(f'{out}/portrait_frame_hover{name}.png')
selected.save(f'{out}/portrait_frame_selected{name}.png')

pv = Image.new('RGB', (normal.size[0] * 3 + 40, normal.size[1] + 20), (60, 70, 80))
for i, f in enumerate((normal, hover, selected)):
    pv.paste(f, (10 + i * (normal.size[0] + 10), 10), f)
pv.save(prev)
