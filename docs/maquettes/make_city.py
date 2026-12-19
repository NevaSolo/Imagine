"""
Lit le plan de la Cité d'IMAGINE (docs/maquettes/cite_plan.png, vu du dessus, nord en haut)
et écrit les calques que le menu Unity « IMAGINE > 14. Poser les fondations de la Cité » applique au terrain :

    WorldSource/cite.json         échelle, remparts (polygone), portes, monuments
    WorldSource/cite_<calque>.raw  calques 8 bits à la taille du plan : eau, rues, parcs, champs, interieur, palais

Lancer :  python docs/maquettes/make_city.py      (un aperçu est écrit dans docs/maquettes/cite_apercu.png)
"""
import json
import os

import cv2
import numpy as np
import scipy.ndimage as ndi
from PIL import Image
from skimage.measure import approximate_polygon, find_contours

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.normpath(os.path.join(HERE, "..", ".."))
PLAN = os.path.join(HERE, "cite_plan.png")
OUT = os.path.join(PROJECT, "WorldSource")

M_PER_PX = 2.7          # le plan fait 1037 px de large → 2,8 km ; les remparts ≈ 2,6 km × 1,9 km

# Monuments (pixels du plan) : nom, centre, rayon (px), note
LANDMARKS = [
    ("Palais Royal", (510, 283), 48, "Sur une butte (+10 m), entouré d'une grande esplanade pavée. Les canaux l'entourent à l'ouest et à l'est."),
    ("Arène Royale", (486, 428), 52, "Sur une île du canal. Piste creusée de 3 m au centre ; gradins à construire autour."),
    ("Quartier Elfique", (100, 445), 60, "Bastion carré à l'ouest, avec ses propres murs."),
    ("Grand Marché (Marketway)", (712, 478), 35, "Halle du marché et la grande rue marchande en diagonale."),
    ("Temple", (352, 606), 30, "Le temple et son jardin, au sud-ouest."),
    ("Hippodrome", (822, 382), 32, "Le grand ovale à l'est, au croisement des avenues."),
    ("Château du Nord-Ouest", (392, 148), 40, "La forteresse ronde dans le parc, au bord de la baie."),
    ("Port (quais de la baie)", (520, 105), 40, "Les quais au bord de la baie, au nord. Pontons à construire."),
    ("Fort de l'île", (358, 40), 30, "Le fort sur l'île à l'ouest de la baie."),
    ("Île aux tours", (552, 42), 35, "L'île aux tours rondes, au milieu de la baie."),
    ("Bassin de l'Est", (916, 456), 18, "Le petit bassin carré à l'est."),
    ("Lac du Sud-Ouest", (82, 722), 35, "Le lac hors des murs, au sud-ouest."),
]
PALACE_PX = [(462, 243), (558, 243), (566, 322), (510, 335), (458, 322)]   # la butte du Palais
ARENA_PX = ((486, 428), 30)                                                  # la piste (px)
SPAWN_PX = (540, 340)                                                        # l'esplanade au sud du Palais


def classify(img):
    r, g, b = img[..., 0], img[..., 1], img[..., 2]
    lum = (r + g + b) / 3
    mx, mn = img.max(-1), img.min(-1)
    sat = (mx - mn) / np.maximum(mx, 1)
    water = (b > r + 30) & (b >= g) & (lum > 100)
    road = (lum > 165) & (sat < 0.12)
    grass = (g > r + 8) & (g > b + 12)
    field = (r > g + 8) & (g > b + 15) & (lum > 95)      # champs jaunes / bruns
    return water, road, grass, field


def main():
    img = np.array(Image.open(PLAN).convert("RGB")).astype(np.int32)
    H, W = img.shape[:2]
    water, road, grass, field = classify(img)

    # Eau : on enlève les petits points (toits bleus), on garde baie, canaux, lacs.
    water = padded(ndi.binary_opening, water, 2)
    lab, n = ndi.label(water)
    sizes = ndi.sum(np.ones_like(lab), lab, range(1, n + 1))
    water = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s >= 150])
    water = padded(ndi.binary_closing, water, 2)

    # La ville : tout ce qui n'est ni herbe, ni champ, ni eau, en un seul gros morceau, bouché.
    built = ~(grass | field | water)
    built = ndi.binary_opening(built, iterations=5)
    lab, n = ndi.label(built)
    sizes = ndi.sum(np.ones_like(lab), lab, range(1, n + 1))
    city = lab == (int(np.argmax(sizes)) + 1)
    city = ndi.binary_closing(city, structure=np.ones((3, 3)), iterations=14)
    city = ndi.binary_fill_holes(city | (water & ndi.binary_dilation(city, iterations=25) & ~touch_top(water)))
    bay = ndi.binary_dilation(touch_top(water), iterations=2)
    city = ndi.binary_opening(city & ~bay, iterations=9)
    lab, n = ndi.label(city)
    sizes = ndi.sum(np.ones_like(lab), lab, range(1, n + 1))
    city = lab == (int(np.argmax(sizes)) + 1)

    # Les remparts : le contour de la ville, simplifié en polygone (nord en haut, en pixels).
    contour = max(find_contours(city.astype(np.float32), 0.5), key=len)
    poly = approximate_polygon(contour, tolerance=4.0)       # (ligne, colonne)
    wall = [(float(c), float(r)) for r, c in poly[:-1]]

    # Rues : pavés clairs, joints bouchés, petits bruits enlevés.
    roads = ndi.binary_closing(road, iterations=2)
    roads = ndi.binary_opening(roads, iterations=1)
    lab, n = ndi.label(roads)
    sizes = ndi.sum(np.ones_like(lab), lab, range(1, n + 1))
    roads = np.isin(lab, [i + 1 for i, s in enumerate(sizes) if s >= 120]) & ~water

    parks = ndi.binary_opening(grass, iterations=2) & city
    fields = ndi.binary_opening(field, iterations=2) & ~city

    # Portes : là où une rue traverse le contour des remparts.
    band = city & ~ndi.binary_erosion(city, iterations=6)
    gate_mask = band & ndi.binary_dilation(roads, iterations=2) & ndi.binary_dilation(roads & ~city, iterations=14)
    lab, n = ndi.label(ndi.binary_dilation(gate_mask, iterations=4))
    gates = []
    for i in range(1, n + 1):
        ys, xs = np.nonzero(lab == i)
        if len(xs) >= 25:
            gx, gy = float(xs.mean()), float(ys.mean())
            # Seulement sur les remparts (pas sur les routes des champs).
            if abs(cv2.pointPolygonTest(np.array(wall, np.float32), (gx, gy), True)) <= 10:
                gates.append((gx, gy))

    palace = np.zeros((H, W), np.uint8)
    cv2.fillPoly(palace, [np.array(PALACE_PX, np.int32)], 1)

    os.makedirs(OUT, exist_ok=True)
    layers = {"eau": water, "rues": roads, "parcs": parks, "champs": fields, "interieur": city, "palais": palace.astype(bool)}
    # Bords adoucis (en pixels) : la butte du Palais en pente douce, les quais un peu moins nets.
    blur = {"eau": 1.0, "rues": 0.7, "parcs": 1.0, "champs": 1.5, "interieur": 1.0, "palais": 5.0}
    for name, m in layers.items():
        v = ndi.gaussian_filter(m.astype(np.float32), blur[name])
        (np.clip(v, 0, 1) * 255).round().astype(np.uint8)[::-1].tofile(os.path.join(OUT, f"cite_{name}.raw"))   # ligne 0 = sud
    meta = dict(width=W, height=H, metersPerPixel=M_PER_PX, layers=list(layers),
                wall=[dict(x=x, y=y) for x, y in wall],
                gates=[dict(x=x, y=y) for x, y in gates],
                landmarks=[dict(name=nm, x=c[0], y=c[1], radius=rad, note=note) for nm, c, rad, note in LANDMARKS],
                arena=dict(x=ARENA_PX[0][0], y=ARENA_PX[0][1], radius=ARENA_PX[1]),
                spawn=dict(x=SPAWN_PX[0], y=SPAWN_PX[1]))
    with open(os.path.join(OUT, "cite.json"), "w", encoding="utf-8") as f:
        json.dump(meta, f, ensure_ascii=False, indent=1)

    # Aperçu : le plan, et par-dessus ce que le terrain recevra.
    prev = (img * 0.45).astype(np.uint8)
    prev[fields] = (190, 170, 90)
    prev[parks] = (70, 150, 60)
    prev[roads] = (225, 225, 215)
    prev[water] = (40, 100, 220)
    prev[palace.astype(bool)] = (120, 170, 255)
    pim = Image.fromarray(prev)
    cv = np.array(pim)
    pts = np.array([(int(x), int(y)) for x, y in wall], np.int32)
    cv2.polylines(cv, [pts], True, (255, 60, 40), 3)
    for x, y in gates:
        cv2.circle(cv, (int(x), int(y)), 9, (255, 200, 0), -1)
    for nm, c, rad, _ in LANDMARKS:
        cv2.circle(cv, c, rad, (255, 255, 255), 2)
    Image.fromarray(cv).save(os.path.join(HERE, "cite_apercu.png"))
    area = cv2.contourArea(pts.astype(np.float32)) * M_PER_PX ** 2 / 1e6
    print(f"remparts : {len(wall)} sommets, {area:.1f} km² ; portes : {len(gates)} ; aperçu : cite_apercu.png")


def padded(op, mask, iterations):
    """Ouverture / fermeture sans ronger les bords du plan (la baie touche le bord nord)."""
    m = np.pad(mask, iterations + 2, mode="edge")
    return op(m, iterations=iterations)[iterations + 2:-(iterations + 2), iterations + 2:-(iterations + 2)]


def touch_top(water):
    """L'eau reliée au bord du plan (la baie) : elle reste hors des murs."""
    lab, n = ndi.label(water)
    border = set(np.unique(np.concatenate([lab[:6, :].ravel(), lab[:, :6].ravel(), lab[:, -6:].ravel(), lab[-6:, :].ravel()]))) - {0}
    return np.isin(lab, list(border))


if __name__ == "__main__":
    main()
