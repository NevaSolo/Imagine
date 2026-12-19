# -*- coding: utf-8 -*-
"""
Génère le monde d'IMAGINE (16 km x 16 km) d'après la carte docs/maquettes/carte_monde.png.

Ce que fait ce script :
  1. il lit les couleurs de la carte : mer (bleu), neige (blanc), sable (orange), roche volcanique (noir/rouge), roches (gris) ;
  2. il découpe le monde en régions (Cité d'IMAGINE, Forêt d'Émeraude, Royaume Glacial...) ;
  3. il calcule le relief (montagnes, volcan, dunes, marais, rivières, fonds marins) et les textures du sol ;
  4. il écrit 64 morceaux (8 x 8 terrains de 2 km) dans WorldSource/ (à la racine du projet Unity).

Dans Unity : menu IMAGINE > 11. Construire le monde d'après la carte (lit WorldSource/ et crée les terrains).

Relancer :  python docs/maquettes/make_world.py            (aperçu + fichiers)
            python docs/maquettes/make_world.py --preview  (aperçu seulement, rapide)
"""
import os
import sys
import json
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.normpath(os.path.join(HERE, "..", ".."))
MAP = os.path.join(HERE, "carte_monde.png")
OUT = os.path.join(PROJECT, "WorldSource")

# ---------------------------------------------------------------- Dimensions
WORLD = 32768.0            # m, monde carré centré sur (0, 0)
SC = WORLD / 16384.0       # échelle par rapport au premier monde (16 km)
TILES = 8                  # 8 x 8 terrains
TILE = WORLD / TILES       # 4096 m
HRES = 1025                # points de relief par terrain (4 m)
ARES = 512                 # pixels de texture par terrain (8 m)
BASE = -200.0              # le fond du terrain (fond de la mer), en m
HEIGHT = 2400.0            # hauteur totale du terrain (de -200 à +2200 m)
CELL = 8.0 * SC            # résolution de calcul (m)
N = int(WORLD / CELL) + 1  # 2049

IMG_W, IMG_H = 1536, 1024
PX = WORLD / IMG_W         # 21,3 m par pixel de la carte


def world_to_px(x, z):
    return x / PX + IMG_W / 2, IMG_H / 2 - z / PX


def px_to_world(u, v):
    return (u - IMG_W / 2) * PX, (IMG_H / 2 - v) * PX


# ---------------------------------------------------------------- Régions (centres en pixels de la carte)
REGIONS = [
    # id, nom, niveaux, centre (u, v), type de repère
    ("cite", "Cité d'IMAGINE", "Centre du monde", (815, 418), "Village"),
    ("vallee", "Vallée Fertile", "Niv. 1-15", (640, 690), "Place"),
    ("loups", "Plaine des Loups", "Niv. 5-20", (345, 505), "Place"),
    ("port", "Port de l'Aube", "Commerce", (215, 660), "Village"),
    ("emeraude", "Forêt d'Émeraude", "Niv. 10-30", (500, 270), "Place"),
    ("marais", "Marais Ténébreux", "Niv. 20-40", (950, 725), "Danger"),
    ("desert", "Désert Maudit", "Niv. 30-50", (1255, 470), "Danger"),
    ("inferno", "Monts Inferno", "Niv. 40-60", (1235, 205), "Danger"),
    ("sanctuaire", "Sanctuaire des Anciens", "Niv. 40-60", (1000, 110), "Dungeon"),
    ("glacial", "Royaume Glacial", "Niv. 50+", (715, 95), "Dungeon"),
    ("ile", "Île Légendaire", "Niv. 60+", (1240, 760), "Dungeon"),
]
VOLCANO_PEAK = (1250, 152)
ISLAND_PEAK = (1245, 745)

# Rectangles de la carte qui ne sont pas du terrain.
# Sur la mer (titre, boussole, bandeau, échelle) : remplacés par de la mer.
OVER_SEA = [(0, 0, 352, 156), (0, 156, 196, 496), (1400, 26, 1515, 172), (1110, 946, 1536, 1024), (10, 948, 275, 1004)]
# Sur la terre (légende, étiquettes des régions) : remplis avec les couleurs autour.
OVERLAYS = [
    (636, 114, 804, 162), (916, 118, 1080, 166), (442, 272, 598, 322), (1192, 212, 1324, 262), (730, 412, 904, 468),
    (278, 502, 414, 552), (1206, 472, 1334, 522), (166, 648, 304, 722), (582, 678, 708, 728), (866, 718, 1044, 772),
    (1162, 768, 1314, 818),
]


# ---------------------------------------------------------------- Bruit
def fbm(shape, base, octaves, seed, ridged=False):
    """Bruit fractal 0..1 (grilles aléatoires agrandies)."""
    rng = np.random.default_rng(seed)
    out = np.zeros(shape, np.float32)
    amp, total = 1.0, 0.0
    cells = base
    for _ in range(octaves):
        gh, gw = max(2, int(shape[0] / cells) + 3), max(2, int(shape[1] / cells) + 3)
        g = rng.random((gh, gw), dtype=np.float32)
        z = ndi.zoom(g, (shape[0] / (gh - 3) * 1.0, shape[1] / (gw - 3) * 1.0), order=3, mode="reflect")
        z = z[:shape[0], :shape[1]]
        if z.shape != shape:
            z = np.pad(z, ((0, shape[0] - z.shape[0]), (0, shape[1] - z.shape[1])), mode="edge")
        if ridged:
            z = 1.0 - np.abs(z * 2.0 - 1.0)
            z = z * z
        out += z * amp
        total += amp
        amp *= 0.5
        cells /= 2.0
    return np.clip(out / total, 0, 1)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- Lecture de la carte
def read_map():
    img = np.asarray(Image.open(MAP).convert("RGB")).astype(np.float32)
    # Les rectangles de texte : on les remplace par la couleur la plus proche autour.
    bad = np.zeros(img.shape[:2], bool)
    for (x0, y0, x1, y1) in OVERLAYS:
        bad[y0:y1, x0:x1] = True
    idx = ndi.distance_transform_edt(bad, return_distances=False, return_indices=True)
    img = img[idx[0], idx[1]]
    soft = ndi.gaussian_filter(img, sigma=(7, 7, 0))                   # adoucit les traînées du remplissage
    img[bad] = soft[bad]
    for (x0, y0, x1, y1) in OVER_SEA:
        img[y0:y1, x0:x1] = (25, 60, 120)
    img = ndi.gaussian_filter(img, sigma=(1.2, 1.2, 0))
    r, g, b = img[..., 0], img[..., 1], img[..., 2]
    mx, mn = img.max(axis=2), img.min(axis=2)
    sat = (mx - mn) / np.maximum(mx, 1)
    lum = img.mean(axis=2)

    water = (b > r + 22) & (b > g - 5) & (lum < 200) & (sat > 0.33)   # la glace bleu pâle n'est pas de l'eau
    bright = (lum > 185) & (sat < 0.22)

    # Nuages : zones claires reliées au bord de l'image, en dehors des montagnes du nord.
    lab, n = ndi.label(bright)
    border = set(np.unique(np.concatenate([lab[0, :], lab[-1, :], lab[:, 0], lab[:, -1]]))) - {0}
    clouds = np.isin(lab, list(border))
    vv, uu = np.mgrid[0:IMG_H, 0:IMG_W]
    snow_zone = (vv < 260) & (uu > 360) & (uu < 1180)
    clouds &= ~(snow_zone & (vv > 12))
    clouds = ndi.binary_dilation(clouds, iterations=4)

    # Mer : grandes étendues d'eau reliées au bord (les rivières, fines, n'en font pas partie).
    sea_like = water | clouds
    big = ndi.binary_opening(sea_like, structure=np.ones((3, 3)), iterations=4)
    lab, n = ndi.label(big)
    border = set(np.unique(np.concatenate([lab[0, :], lab[-1, :], lab[:, 0], lab[:, -1]]))) - {0}
    ocean = np.isin(lab, list(border))
    ocean = ndi.binary_dilation(ocean, iterations=3) & sea_like
    ocean = ndi.binary_closing(ocean, iterations=2)
    land = ~ocean
    land = ndi.binary_opening(land, iterations=2)        # pas d'îlots d'un pixel
    land = ndi.binary_fill_holes(land) | (land & ~ndi.binary_fill_holes(land))
    inland_water = water & land & ~clouds

    cues = {
        "snow": (bright & snow_zone).astype(np.float32),
        "sand": ((r > 165) & (g > 115) & (b < 130) & (r - b > 65) & (uu > 1000)).astype(np.float32),
        "ash": ((((lum < 75) | ((r > 170) & (g < 110) & (b < 80))) & (uu > 960)).astype(np.float32)
                * np.clip((430 - vv) / 120, 0, 1)),
        "rock": ((sat < 0.18) & (lum > 95) & (lum < 200) & ~bright).astype(np.float32),
        "forest": ((g > r + 8) & (g > b + 10) & (lum < 95)).astype(np.float32),
    }
    return img, land.astype(np.float32), inland_water.astype(np.float32), cues


def thermal(h, talus_deg, iters, rate=0.4, cell=None):
    """Érosion thermique : la matière des pentes plus raides que talus_deg glisse vers le bas (éboulis)."""
    T = (cell or CELL) * np.tan(np.radians(talus_deg))
    h = h.copy()
    for _ in range(iters):
        for axis, shift in ((0, 1), (0, -1), (1, 1), (1, -1)):
            d = h - np.roll(h, shift, axis)
            move = np.clip(d - T, 0, None) * (rate * 0.5)
            h -= move
            h += np.roll(move, -shift, axis)
    return h


def sample(field, xs, zs, order=1):
    """Lit un champ de la carte (en pixels) aux positions du monde."""
    u, v = world_to_px(xs, zs)
    return ndi.map_coordinates(field, [v - 0.5, u - 0.5], order=order, mode="nearest")


# ---------------------------------------------------------------- Monde
def build():
    img, land_px, water_px, cues = read_map()
    zs = np.linspace(-WORLD / 2, WORLD / 2, N, dtype=np.float32)
    xs = np.linspace(-WORLD / 2, WORLD / 2, N, dtype=np.float32)
    X, Z = np.meshgrid(xs, zs)              # [z, x], z = 0 au sud

    land = sample(ndi.gaussian_filter(land_px, 1.0), X, Z) > 0.5
    # En dehors de l'image (bandes nord et sud) : la mer.
    u, v = world_to_px(X, Z)
    land &= (v > 2) & (v < IMG_H - 2) & (u > 2) & (u < IMG_W - 2)
    water_px = ndi.binary_closing(water_px > 0.5, iterations=2).astype(np.float32)   # relie les morceaux de rivière
    river = sample(ndi.gaussian_filter(water_px, 0.8), X, Z) > 0.35
    river &= land
    cue = {k: np.clip(sample(ndi.gaussian_filter(c, 2.0), X, Z), 0, 1) for k, c in cues.items()}

    # Distance à la côte (m), côté terre et côté mer.
    d_land = ndi.distance_transform_edt(land) * CELL
    d_sea = ndi.distance_transform_edt(~land) * CELL

    # Régions : la plus proche (en tenant compte d'un peu de bruit pour des frontières naturelles).
    wob = (fbm(X.shape, 120, 3, 7) - 0.5) * 900 * SC
    dist = []
    for (rid, name, lvl, (pu, pv), kind) in REGIONS:
        cx, cz = px_to_world(pu, pv)
        dist.append(np.hypot(X - cx + wob, Z - cz - wob))
    dist = np.stack(dist)
    region = np.argmin(dist, axis=0)
    ids = [r[0] for r in REGIONS]
    R = {rid: ndi.gaussian_filter((region == i).astype(np.float32), 25) for i, rid in enumerate(ids)}

    n_small = fbm(X.shape, 60, 4, 11)
    n_mid = fbm(X.shape, 200, 4, 12)
    n_big = fbm(X.shape, 500, 3, 13)
    ridges = fbm(X.shape, 160, 5, 14, ridged=True)

    # ---- Relief de base : la terre monte doucement depuis la côte.
    h = 2.0 + 14.0 * smooth(0, 1800 * SC, d_land) + (n_mid - 0.5) * 14

    # ---- Régions
    # Les montagnes du nord : la bande enneigée de la carte (en haut, entre l'ouest et le volcan).
    mount_glacial = smooth(285, 175, v) * smooth(330, 420, u) * smooth(1170, 1090, u)
    mount_glacial = ndi.gaussian_filter(mount_glacial, 12)
    h += mount_glacial * (400 + 1500 * ridges * (0.55 + 0.45 * n_big)) * smooth(0, 700 * SC, d_land)
    h += R["emeraude"] * (40 + 170 * n_mid * n_big)
    h += R["loups"] * (n_mid * 40)
    h += R["vallee"] * (n_mid * 14)
    sand = ndi.gaussian_filter(smooth(0.1, 0.45, cue["sand"]), 10)
    ash = ndi.gaussian_filter(smooth(0.1, 0.45, cue["ash"]), 10)
    h += sand * (20 + 50 * fbm(X.shape, 90, 3, 21, ridged=True))          # dunes
    # Volcan
    vx, vz = px_to_world(*VOLCANO_PEAK)
    rv = np.hypot(X - vx, Z - vz)
    cone = np.clip(1 - rv / (2600 * SC), 0, 1) ** 1.6 * 1550
    crater = np.clip(1 - rv / (220 * SC), 0, 1) ** 0.8 * 260
    volcano = smooth(3200 * SC, 1800 * SC, rv) * smooth(0, 400 * SC, d_land)               # le pied du volcan
    h += volcano * (cone - crater) + ash * 300 * ridges * smooth(0, 1200 * SC, d_land)
    # Marais : très bas, avec des mares.
    h = h * (1 - R["marais"]) + R["marais"] * (1.0 + 4.0 * n_small - 1.5 * (n_mid < 0.42))
    # Île légendaire
    ix, iz = px_to_world(*ISLAND_PEAK)
    ri = np.hypot(X - ix, Z - iz)
    h += R["ile"] * np.clip(1 - ri / (900 * SC), 0, 1) ** 1.3 * 340
    # Rochers dessinés sur la carte (montagnes grises) : des collines rocheuses.
    rock_hills = ndi.gaussian_filter(cue["rock"] * (1 - mount_glacial), 6) * (1 - sand * 0.5)
    h += np.clip(rock_hills * 3, 0, 1) * (110 + 230 * ridges)
    # Buttes du désert
    h += sand * np.clip(ndi.gaussian_filter(cue["rock"], 3) * 4, 0, 1) * 100

    # ---- Endroits plats : la Cité (plateau) et le port.
    cx, cz = px_to_world(*REGIONS[0][3])
    plateau = smooth(650 * SC, 380 * SC, np.hypot(X - cx, Z - cz))
    h = h * (1 - plateau) + plateau * 18.0
    px_, pz_ = px_to_world(*REGIONS[3][3])
    harbour = smooth(450 * SC, 250 * SC, np.hypot(X - px_, Z - pz_))
    h = h * (1 - harbour) + harbour * 3.0

    # ---- Rivières et lacs : creusés sous le niveau de la mer (l'eau de la mer les remplit).
    riv = ndi.gaussian_filter(river.astype(np.float32), 1.2)
    riv_core = smooth(0.25, 0.6, riv)
    banks = smooth(0.02, 0.3, ndi.gaussian_filter(river.astype(np.float32), 4))
    # En plaine, l'eau est creusée sous le niveau de la mer (l'océan la remplit).
    # En montagne, la rivière ou le lac devient une vallée / un creux de 60 m (pas de falaise de 1 000 m).
    hb = ndi.gaussian_filter(h, 6)
    mw = smooth(30, 150, hb)
    bank_target = (1 - mw) * np.minimum(h, 4.0) + mw * np.minimum(h, hb - 25)
    h = h * (1 - banks * 0.7) + banks * 0.7 * bank_target
    core_target = (1 - mw) * -2.5 + mw * (hb - 60)
    h = h * (1 - riv_core) + riv_core * core_target

    # ---- Côtes et fonds marins
    beach = smooth(0, 120 * SC, d_land)
    depth = ndi.gaussian_filter(-4 - 170 * smooth(0, 1600 * SC, d_sea), 10) - 14 * n_mid
    h = np.where(land, h * beach + (1 - beach) * 0.6, np.minimum(depth, -2.0))

    # Éboulis : pas de pente de plus de ~42°, puis les rivières sont recreusées.
    hc = ndi.zoom(h, 0.25, order=1)                     # d'abord à grande échelle (les grands murs)
    hc2 = thermal(hc, 38, 150, cell=CELL * h.shape[0] / hc.shape[0])
    h = h + ndi.zoom(hc2 - hc, (h.shape[0] / hc.shape[0], h.shape[1] / hc.shape[1]), order=1)[:h.shape[0], :h.shape[1]]
    h = thermal(h, 42, 80)
    h = np.where(land, h * (1 - riv_core) + riv_core * np.minimum(h, core_target), h)
    h = ndi.gaussian_filter(h, 0.8)
    slope = np.degrees(np.arctan(np.hypot(*np.gradient(h, CELL))))
    return dict(volcano=volcano, h=h.astype(np.float32), land=land, river=river, region=region, R=R, cue=cue, sand=sand, ash=ash,
                mount=mount_glacial,
                slope=slope, d_land=d_land, ids=ids, n_small=n_small, n_mid=n_mid, img=img)


LAYERS = ["Herbe", "Herbe sèche", "Sol forestier", "Cailloux", "Neige", "Sable", "Cendre volcanique", "Boue"]


def splat(w):
    """Poids des 8 textures (somme = 1) sur la grille de calcul."""
    h, R, cue, slope, n = w["h"], w["R"], w["cue"], w["slope"], w["n_mid"]
    L = np.zeros((len(LAYERS),) + h.shape, np.float32)
    L[0] = 1.0
    L[1] = smooth(0.5, 0.75, n) * 0.8 * (R["loups"] + R["vallee"] + R["cite"] + R["port"]) + w["sand"] * 0.3
    L[2] = (R["emeraude"] * (0.4 + 0.6 * smooth(0.0, 0.4, cue["forest"])) + smooth(0.15, 0.5, cue["forest"]) * 0.7
            + R["marais"] * 0.4)
    L[5] = np.clip(w["sand"] * 1.6, 0, 1) + (w["land"] & (h < 2.2)) * 1.0 + (h < -1) * 0.8
    L[6] = np.clip(w["ash"] * 1.6 + w["volcano"] * smooth(220, 480, h), 0, 1)
    L[7] = R["marais"] * (0.5 + 0.5 * smooth(0.4, 0.7, n))
    snowline = w["mount"] * np.maximum(smooth(330, 700, h), smooth(0.1, 0.5, cue["snow"]))
    L[4] = snowline * 1.5
    rocky = smooth(26, 38, slope)
    L[3] = rocky * 2.0 + w["river"] * 0.6
    # Mélange : les couches « fortes » recouvrent l'herbe.
    for k in range(1, len(LAYERS)):
        L[k] = np.clip(L[k], 0, None)
    order = [1, 2, 7, 5, 6, 4, 3]
    out = np.zeros_like(L)
    rest = np.ones(h.shape, np.float32)
    for k in order:
        a = np.clip(L[k], 0, 1)
        out[k] = rest * a
        rest = rest * (1 - a)
    out[0] = rest
    return out


def preview(w, S, path):
    h = w["h"]
    small = slice(None, None, 2)
    hs = h[small, small]
    gy, gx = np.gradient(hs, CELL * 2)
    shade = np.clip(0.8 + (-gx * 0.7 + gy * 0.7) * 3.0, 0.3, 1.35)
    colors = np.array([[92, 140, 60], [170, 160, 90], [70, 90, 45], [130, 128, 120], [240, 244, 250],
                       [214, 180, 120], [45, 40, 42], [80, 85, 55]], np.float32)
    s = S[:, small, small]
    rgb = np.tensordot(np.moveaxis(s, 0, -1), colors, axes=1)
    sea = hs < 0
    rgb[sea] = (np.array([30, 70, 130]) * (0.6 + 0.4 * np.clip(1 + hs[sea] / 180, 0, 1))[:, None])
    rgb = rgb * shade[..., None]
    rgb = np.clip(rgb, 0, 255).astype(np.uint8)[::-1]          # nord en haut
    im = Image.fromarray(rgb)
    orig = Image.open(MAP).convert("RGB").resize((im.width, int(im.width * IMG_H / IMG_W)))
    canvas = Image.new("RGB", (im.width * 2 + 20, im.height), (255, 255, 255))
    canvas.paste(orig, (0, (im.height - orig.height) // 2))
    canvas.paste(im, (im.width + 20, 0))
    canvas.save(path)
    im.save(path.replace(".png", "_grand.png"))
    print("aperçu :", path)


def write_tiles(w, S):
    os.makedirs(OUT, exist_ok=True)
    full = HRES * TILES - (TILES - 1)                  # 8193 points de relief (4 m)
    print("relief en 4 m ...")
    h = ndi.zoom(w["h"], (full / N, full / N), order=3)[:full, :full]
    fine = fbm(h.shape, 30, 3, 31) - 0.5
    rough = np.clip(np.abs(np.gradient(h)[0]) + np.abs(np.gradient(h)[1]), 0, 3) / 3
    fine2 = fbm(h.shape, 8, 3, 32) - 0.5
    h = h + fine * (1.0 + 7.0 * rough) + fine2 * (0.3 + 2.5 * rough)
    hn = np.clip((h - BASE) / HEIGHT, 0, 1)
    hu = (hn * 65535).round().astype("<u2")
    afull = ARES * TILES                               # 4096 (8 m)
    print("textures en 8 m ...")
    Sa = np.stack([ndi.zoom(S[k], (afull / N, afull / N), order=1)[:afull, :afull] for k in range(len(LAYERS))])
    Sa = Sa / np.maximum(Sa.sum(axis=0, keepdims=True), 1e-4)
    Sa8 = (Sa * 255).round().astype(np.uint8)
    step = HRES - 1
    for j in range(TILES):
        for i in range(TILES):
            tile_h = hu[j * step:j * step + HRES, i * step:i * step + HRES]
            tile_h.tofile(os.path.join(OUT, f"h_{i}_{j}.raw"))
            tile_s = Sa8[:, j * ARES:(j + 1) * ARES, i * ARES:(i + 1) * ARES]
            np.ascontiguousarray(np.moveaxis(tile_s, 0, -1)).tofile(os.path.join(OUT, f"s_{i}_{j}.raw"))
    regions = []
    for (rid, name, lvl, (pu, pv), kind) in REGIONS:
        x, z = px_to_world(pu, pv)
        regions.append(dict(id=rid, name=name, level=lvl, x=round(float(x), 1), z=round(float(z), 1), kind=kind))
    meta = dict(world=WORLD, tiles=TILES, tile=TILE, heightRes=HRES, alphaRes=ARES, baseY=BASE, height=HEIGHT,
                layers=LAYERS, regions=regions)
    with open(os.path.join(OUT, "monde.json"), "w", encoding="utf-8") as f:
        json.dump(meta, f, ensure_ascii=False, indent=1)
    print("fichiers :", OUT)


if __name__ == "__main__":
    w = build()
    S = splat(w)
    preview(w, S, os.path.join(HERE, "monde_apercu.png"))
    if "--preview" not in sys.argv:
        write_tiles(w, S)
