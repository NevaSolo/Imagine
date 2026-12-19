# Carte du monde (maquette) : le cadre de la carte (9-slice, centre transparent) et la rose des vents.
# python -I make_map.py <maquette> <dossier Skin> <aperçu.png>
import sys, numpy as np
from PIL import Image
src, out, prev = sys.argv[1], sys.argv[2], sys.argv[3]
im = Image.open(src).convert('RGB')
A = np.asarray(im).astype(np.float32)
UP = 3

# ---------------------------------------------------------------- le cadre
X0, Y0 = 1033, 693      # coin haut gauche du cadre dans la maquette
C = 30                  # taille du coin ciselé
B = 14                  # épaisseur des bandes (bois sombre + filets d'or)
N = 2 * C + 8           # taille de l'image (en pixels de maquette) : coins + un peu de bord étirable

corner = A[Y0:Y0 + C, X0:X0 + C].copy()
lum = corner.mean(2)
yy, xx = np.mgrid[0:C, 0:C]
d = np.minimum(xx, yy)
ca = np.where(d < B, 1.0, np.clip((lum - 85) / 40, 0, 1))           # la bande + l'ornement doré
ca[(d >= B) & (xx >= B + 4) & (yy >= B + 4)] *= 0.0                    # rien du dedans de la carte
corner_rgba = np.dstack([corner, ca * 255])

# Le bord : le profil d'une ligne de la bande gauche (loin des coins), moyenné sur 40 lignes.
prof = A[760:800, X0:X0 + C].mean(0)                                   # (C, 3)
pa = np.where(np.arange(C) < B, 1.0, 0.0)
edge = np.dstack([np.repeat(prof[None], 1, 0), pa[None] * 255])[0]     # (C, 4)

img = np.zeros((N, N, 4), np.float32)
# bords : gauche (profil tel quel), droite (miroir), haut et bas (profil transposé)
for y in range(N):
    img[y, :C] = edge
    img[y, N - C:] = edge[::-1]
for x in range(N):
    img[:C, x] = np.maximum(img[:C, x], edge) if False else edge
    img[N - C:, x] = edge[::-1]
# les coins : celui de la maquette, en miroir
img[:C, :C] = corner_rgba
img[:C, N - C:] = corner_rgba[:, ::-1]
img[N - C:, :C] = corner_rgba[::-1]
img[N - C:, N - C:] = corner_rgba[::-1, ::-1]
img[C:N - C, C:N - C] = 0
frame = Image.fromarray(img.clip(0, 255).astype(np.uint8)).resize((N * UP, N * UP), Image.LANCZOS)
s = C * UP
frame.save(f'{out}/map_frame@{s},{s},{s},{s}s0.6.png')

# ---------------------------------------------------------------- la rose des vents (le métal clair sur le parchemin)
box = (1395, 709, 1463, 789)
crop = im.crop(box)
w, h = crop.size
crop = crop.resize((w * 4, h * 4), Image.LANCZOS)
a = np.asarray(crop).astype(np.float32)
lum = a.mean(2)
alpha = np.clip((lum - 95) / 40, 0, 1)
# on garde le disque de la rose (le N et les pointes compris), pas le liseré du cadre à droite
yy, xx = np.mgrid[0:h * 4, 0:w * 4]
cx, cy = (1428.3 - box[0]) * 4, (748.5 - box[1]) * 4
alpha[np.hypot(xx - cx, yy - cy) > 37 * 4] = 0
rgba = np.dstack([a, alpha * 255]).astype(np.uint8)
rose = Image.fromarray(rgba)
rose = rose.crop(rose.getbbox())
rose.save(f'{out}/compass.png')

pv = Image.new('RGB', (frame.size[0] + rose.size[0] + 40, max(frame.size[1], rose.size[1]) + 20), (70, 110, 60))
pv.paste(frame, (10, 10), frame)
pv.paste(rose, (frame.size[0] + 30, 10), rose)
pv.save(prev)
