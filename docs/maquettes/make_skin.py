"""Reconstruit les images 9-slice du skin d'interface IMAGINE à partir de la maquette.
Usage : python make_skin.py <maquette.png> <dossier Skin> <dossier aperçu>"""
import sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageChops

src_path, skin_dir, preview_dir = sys.argv[1:4]
M = Image.open(src_path).convert('RGBA')
UP = 3  # agrandissement (bords plus nets une fois affichés)


def crop(x0, y0, x1, y1):
    return M.crop((x0, y0, x1, y1))


def nine(box, c, cx, cy, mid=6, center=None, cs=None):
    """box = (x0,y0,x1,y1) du cadre ; c = taille des coins ; cx / cy = colonne / ligne propres (sans texte)
    pour les bords ; center = (x,y) d'une zone propre pour le centre."""
    x0, y0, x1, y1 = box
    cx_t, cx_b = (cx, cx) if isinstance(cx, int) else cx
    cy_l, cy_r = (cy, cy) if isinstance(cy, int) else cy
    size = 2 * c + mid
    out = Image.new('RGBA', (size, size))
    out.paste(crop(x0, y0, x0 + c, y0 + c), (0, 0))
    out.paste(crop(x1 - c, y0, x1, y0 + c), (c + mid, 0))
    out.paste(crop(x0, y1 - c, x0 + c, y1), (0, c + mid))
    out.paste(crop(x1 - c, y1 - c, x1, y1), (c + mid, c + mid))
    out.paste(crop(cx_t, y0, cx_t + mid, y0 + c), (c, 0))
    out.paste(crop(cx_b, y1 - c, cx_b + mid, y1), (c, c + mid))
    out.paste(crop(x0, cy_l, x0 + c, cy_l + mid), (0, c))
    out.paste(crop(x1 - c, cy_r, x1, cy_r + mid), (c + mid, c))
    ccx, ccy = center if center else (cx_t, cy_l)
    # Le centre : la moyenne d'une petite zone propre (une matière unie, étirée sans motif).
    patch = crop(ccx, ccy, ccx + mid, ccy + mid).resize((1, 1), Image.BOX).resize((mid, mid))
    out.paste(patch, (c, c))
    return out


def band_h(x0, x1, y0, y1, mid):
    """Bande horizontale (bord haut) : chaque ligne moyennée sur x0..x1 (une matière régulière, sans motif)."""
    return crop(x0, y0, x1, y1).resize((1, y1 - y0), Image.BOX).resize((mid, y1 - y0))


def band_v(x0, x1, y0, y1, mid):
    """Bande verticale (bord gauche) : chaque colonne moyennée sur y0..y1."""
    return crop(x0, y0, x1, y1).resize((x1 - x0, 1), Image.BOX).resize((x1 - x0, mid))


def nine_sym(x0, y0, c, top_range, left_range, center, mid=6, feather=5, fill=None):
    """Un cadre symétrique : le coin haut-gauche (c×c) recopié en miroir aux 4 coins ;
    le bord haut moyenné sur top_range (colonnes propres), le bord gauche sur left_range (lignes propres) ;
    le centre : la couleur moyenne du bord intérieur (pas de raccord visible)."""
    size = 2 * c + mid
    tl = crop(x0, y0, x0 + c, y0 + c)
    # Les bords : prolongent le coin lui-même (ses 2 dernières colonnes / lignes), pour un raccord invisible.
    t = np.asarray(tl).astype(np.float32)
    top = Image.fromarray(np.repeat(t[:, -2:].mean(axis=1, keepdims=True), mid, axis=1).clip(0, 255).astype(np.uint8), 'RGBA')
    left = Image.fromarray(np.repeat(t[-2:, :].mean(axis=0, keepdims=True), mid, axis=0).clip(0, 255).astype(np.uint8), 'RGBA')
    out = Image.new('RGBA', (size, size))
    F, V = Image.FLIP_LEFT_RIGHT, Image.FLIP_TOP_BOTTOM
    out.paste(tl, (0, 0)); out.paste(tl.transpose(F), (c + mid, 0))
    out.paste(tl.transpose(V), (0, c + mid)); out.paste(tl.transpose(F).transpose(V), (c + mid, c + mid))
    out.paste(top, (c, 0)); out.paste(top.transpose(V), (c, c + mid))
    out.paste(left, (0, c)); out.paste(left.transpose(F), (c + mid, c))
    # Le centre : la médiane d'une zone propre de l'intérieur ; tout l'intérieur du cadre y fond progressivement.
    o = np.asarray(out).astype(np.float32)
    H, W = o.shape[:2]
    yy, xx = np.mgrid[0:H, 0:W]
    dist = np.minimum(np.minimum(xx, yy), np.minimum(W - 1 - xx, H - 1 - yy))
    # La couleur du centre : celle de l'anneau où commence le fondu (continuité parfaite).
    ring = o[dist == c - feather - 1]
    col = np.median(ring, axis=0) if fill is None else np.array(fill, dtype=np.float32)
    w = np.clip((dist - (c - feather - 1)) / feather, 0, 1)[..., None]
    o = o * (1 - w) + col * w
    return Image.fromarray(o.clip(0, 255).astype(np.uint8), 'RGBA')


def strip(box, capl, capr, midcol, mid=6, mirror_right=False):
    """Bouton / bandeau : bout gauche + bande du milieu (colonne sans texte) + bout droit, sur toute la hauteur."""
    x0, y0, x1, y1 = box
    h = y1 - y0
    left = crop(x0, y0, x0 + capl, y1)
    right = left.transpose(Image.FLIP_LEFT_RIGHT) if mirror_right else crop(x1 - capr, y0, x1, y1)
    capr = right.width
    out = Image.new('RGBA', (capl + mid + capr, h))
    out.paste(left, (0, 0))
    # La bande du milieu : les 3 dernières colonnes des deux bouts (sans texte), moyennées : aucun raccord.
    la = np.asarray(left).astype(np.float32)[:, -3:]
    ra = np.asarray(right).astype(np.float32)[:, :3]
    col = np.concatenate([la, ra], axis=1).mean(axis=1, keepdims=True)
    band = Image.fromarray(np.repeat(col, mid, axis=1).clip(0, 255).astype(np.uint8), 'RGBA')
    out.paste(band, (capl, 0))
    # Fondu : la fin de chaque bout rejoint doucement la bande du milieu (pas de raccord visible).
    o = np.asarray(out).astype(np.float32)
    f = min(10, capl - 2)
    for i in range(f):
        w = (i + 1) / (f + 1)
        xl = capl - f + i
        o[:, xl] = o[:, xl] * (1 - w) + col[:, 0] * w
        xr = capl + mid + f - 1 - i
        o[:, xr] = o[:, xr] * (1 - w) + col[:, 0] * w
    out = Image.fromarray(o.clip(0, 255).astype(np.uint8), 'RGBA')
    out.paste(right, (capl + mid, 0))
    return out


def pointed_mask(img, tip_l, tip_r):
    """Rend transparent le fond autour des bouts en pointe (hexagone : pointe au milieu de la hauteur)."""
    w, h = img.size
    mask = Image.new('L', (w * 4, h * 4), 0)
    d = ImageDraw.Draw(mask)
    s = 4
    pts = [(0, h / 2), (tip_l, 0), (w - tip_r, 0), (w, h / 2), (w - tip_r, h), (tip_l, h)]
    d.polygon([(x * s, y * s) for x, y in pts], fill=255)
    mask = mask.resize((w, h), Image.LANCZOS)
    img = img.copy()
    img.putalpha(ImageChops.multiply(img.getchannel('A'), mask))
    return img


def up(img):
    return img.resize((img.width * UP, img.height * UP), Image.LANCZOS)


def tone(img, bright=1.0, contrast=1.0, warm=0.0):
    a = img.getchannel('A')
    rgb = img.convert('RGB')
    if bright != 1.0: rgb = ImageEnhance.Brightness(rgb).enhance(bright)
    if contrast != 1.0: rgb = ImageEnhance.Contrast(rgb).enhance(contrast)
    if warm:
        r, g, b = rgb.split()
        r = r.point(lambda v: min(255, int(v * (1 + warm))))
        g = g.point(lambda v: min(255, int(v * (1 + warm * 0.6))))
        rgb = Image.merge('RGB', (r, g, b))
    out = rgb.convert('RGBA')
    out.putalpha(a)
    return out


def save(img, name, l, t, r, b, scale):
    for f in os.listdir(skin_dir):
        if f.split('@')[0].split('.')[0] == name and f.endswith('.png'):
            os.remove(os.path.join(skin_dir, f))
            if os.path.exists(os.path.join(skin_dir, f + '.meta')): os.remove(os.path.join(skin_dir, f + '.meta'))
    spec = f"{name}@{l * UP},{t * UP},{r * UP},{b * UP}s{scale:g}.png"
    img.save(os.path.join(skin_dir, spec))
    img.save(os.path.join(preview_dir, name + '.png'))
    print(spec, img.size)


# ---------------------------------------------------------------- Boutons (menu principal)
# Secondaire « Continuer » : x 51..224, y 201..234 (texte à partir de x 101, jusqu'à 172).
sec = pointed_mask(strip((51, 201, 225, 235), 26, 26, (100, 174)), 11, 10)
h = sec.height  # 34
half = h // 2
# Les bords haut et bas prennent toute la hauteur (pas d'étirement vertical des pointes) ;
# échelle : 34 px de maquette → ~48 px en jeu (fenêtre 1920 / maquette 1672 ≈ 1,15 ; boutons du jeu un peu plus hauts).
btn_scale = round(48 / (h * UP), 3)
save(up(sec), 'button', 26, half, 26, h - half - 1, btn_scale)
save(up(tone(sec, 1.25, 1.1, 0.08)), 'button_hover', 26, half, 26, h - half - 1, btn_scale)
save(up(tone(sec, 0.75)), 'button_pressed', 26, half, 26, h - half - 1, btn_scale)

# Principal « Nouvelle partie » : x 46..228, y 160..194 (texte de x 84 à 191).
pri = pointed_mask(strip((46, 160, 229, 195), 28, 28, (84, 192)), 12, 12)
h = pri.height
half = h // 2
save(up(pri), 'button_primary', 28, half, 28, h - half - 1, round(56 / (h * UP), 3))
save(up(tone(pri, 1.15, 1.05)), 'button_primary_hover', 28, half, 28, h - half - 1, round(56 / (h * UP), 3))
save(up(tone(pri, 0.8)), 'button_primary_pressed', 28, half, 28, h - half - 1, round(56 / (h * UP), 3))

# ---------------------------------------------------------------- Bandeau de titre
# « Création du personnage » : x 855..1139, y 10..41 ; pointe à gauche (texte dès x 879), recopiée en miroir à droite.
ban = strip((855, 10, 1140, 42), 20, 0, (880, 1104), mirror_right=True)
ban = pointed_mask(ban, 11, 11)
h = ban.height
half = h // 2
save(up(ban), 'banner', 20, half, 20, h - half - 1, round(52 / (h * UP), 3))

# ---------------------------------------------------------------- Panneau
# Le cadre « Humain » (fiche de race) : x 1425..1625, y 257..338 ; coins ciselés, cuir sombre.
pan = nine_sym(1425, 257, 13, (1570, 1610), (290, 300), (1565, 275, 1615, 320))
save(up(pan), 'panel', 13, 13, 13, 13, 0.9)

# ---------------------------------------------------------------- Cases d'objet (inventaire)
# Normale : 6e case de la 1re ligne (x 869..911, y 457..500) ; sélectionnée : la 1re, bordée d'or (x 633..677).
slot = nine_sym(728, 504, 7, (738, 760), (512, 538), (733, 509, 740, 516), mid=4, feather=3)
save(up(slot), 'slot', 7, 7, 7, 7, 0.55)
sel = nine_sym(633, 457, 7, (642, 652), (464, 474), (638, 462, 645, 469), mid=4, feather=4, fill=slot.getpixel((slot.width // 2, slot.height // 2)))
save(up(sel), 'slot_selected', 7, 7, 7, 7, 0.55)
save(up(tone(slot, 1.3, 1.1, 0.06)), 'slot_hover', 7, 7, 7, 7, 0.55)


# ================================================================ Menu principal et HUD
from PIL import ImageFilter
A = np.asarray(M.convert('RGB')).astype(np.float32)


def save_plain(img, name):
    """Une image entière (pas de découpe) : logo, anneaux."""
    for f in os.listdir(skin_dir):
        if f.split('@')[0].split('.')[0] == name and f.endswith('.png'):
            os.remove(os.path.join(skin_dir, f))
            if os.path.exists(os.path.join(skin_dir, f + '.meta')): os.remove(os.path.join(skin_dir, f + '.meta'))
    img.save(os.path.join(skin_dir, name + '.png'))
    img.save(os.path.join(preview_dir, name + '.png'))
    print(name + '.png', img.size)


# ---------------------------------------------------------------- Logo « IMAGINE » (étoile, lettres, devise)
c = A[0:145, 60:420]; H, W = c.shape[:2]
L = c.mean(axis=2)
yy, xx = np.mgrid[0:H, 0:W]
letters = (xx >= 12) & (xx <= 344) & (yy >= 44) & (yy <= 108)
tag = (xx >= 30) & (xx <= 325) & (yy >= 112) & (yy <= 135)
comp = ((xx - 187) ** 2 + (yy - 57) ** 2) <= 46 ** 2
core = ((L > 125) & (letters | tag)) | ((L > 95) & comp & ~tag)
m = Image.fromarray((core * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(0.8))
a = np.asarray(m).astype(np.float32) * (letters | tag | comp)
logo = Image.fromarray(np.dstack([c, a]).astype(np.uint8), 'RGBA')
bbox = logo.getbbox()
save_plain(logo.crop(bbox).resize(((bbox[2] - bbox[0]) * 2, (bbox[3] - bbox[1]) * 2), Image.LANCZOS), 'logo')


# ---------------------------------------------------------------- Anneaux (portrait, boussole)
def ring(cx, cy, r_in, r_out, arcs, up_=4, pad=1.0):
    """Reconstruit un anneau parfaitement rond : pour chaque rayon, la couleur médiane le long des arcs
    sans ornement (degrés, repère image : 0 = droite, -90 = haut). Transparent dedans et dehors."""
    radii = np.arange(r_in - pad, r_out + pad, 0.25)
    angles = np.concatenate([np.radians(np.linspace(a0, a1, 90)) for a0, a1 in arcs])
    prof = []
    for r in radii:
        xs = cx + r * np.cos(angles); ys = cy + r * np.sin(angles)
        x0 = np.floor(xs).astype(int); y0 = np.floor(ys).astype(int); fx = (xs - x0)[:, None]; fy = (ys - y0)[:, None]
        v = (A[y0, x0] * (1 - fx) * (1 - fy) + A[y0, x0 + 1] * fx * (1 - fy) + A[y0 + 1, x0] * (1 - fx) * fy + A[y0 + 1, x0 + 1] * fx * fy)
        prof.append(np.median(v, axis=0))
    prof = np.array(prof)
    R = r_out + pad
    size = int(np.ceil(2 * R * up_))
    yy, xx = np.mgrid[0:size, 0:size]
    rr = np.hypot(xx + 0.5 - size / 2, yy + 0.5 - size / 2) / up_
    idx = np.clip(((rr - radii[0]) / 0.25).astype(int), 0, len(radii) - 1)
    rgb = prof[idx]
    alpha = np.clip(rr - (r_in - 0.5), 0, 1) * np.clip((r_out + 0.5) - rr, 0, 1)
    return Image.fromarray(np.dstack([rgb, alpha * 255]).clip(0, 255).astype(np.uint8), 'RGBA')


# Portrait : centre (45.5, 423.5), cadre de 22,5 à 27 px ; on évite l'insigne de niveau (bas gauche) et la jonction des barres (droite).
save_plain(ring(45.5, 423.5, 23.8, 27.3, [(-160, -25)]), 'portrait_ring')
# Boussole : centre (557.5, 440), cadre de 36 à 42 px ; on évite le N, le bouton du haut à droite, les repères et l'insigne.
save_plain(ring(557.5, 440.0, 38.3, 42.2, [(-165, -122), (12, 80), (100, 118)], up_=3), 'minimap_ring')


# ---------------------------------------------------------------- Jauges (barre de vie)
# Cadre : y 405..418 ; bout doré en pointe x 196..213. L'intérieur est transparent : la couleur de la jauge passe dessous.
bar = M.crop((190, 405, 214, 419)).copy()
b = np.asarray(bar).astype(np.float32)
sky = (b[..., 2] > b[..., 0] + 25) & (b[..., :3].mean(axis=2) > 110)   # le ciel bleu autour de la pointe
alpha = np.where(sky, 0, 255).astype(np.float32)
alpha[2:12, 0:14] = 0                                                     # l'intérieur de la barre (la couleur rouge)
b[..., 3] = alpha
tip = Image.fromarray(b.clip(0, 255).astype(np.uint8), 'RGBA')
h = tip.height
edge = np.asarray(tip).astype(np.float32)[:, 2:4].mean(axis=1, keepdims=True)      # le bord haut / bas, sans la pointe
left = np.repeat(edge, 3, axis=1); left[2:12, :, 3] = 0; left[1:13, 0, :3] = (20, 14, 10); left[1:13, 0, 3] = 255
gauge = np.concatenate([left, np.repeat(edge, 6, axis=1), np.asarray(tip).astype(np.float32)[:, 3:]], axis=1)
gimg = Image.fromarray(gauge.clip(0, 255).astype(np.uint8), 'RGBA')
capr = gimg.width - 9
save(up(gimg), "gauge", 3, 2, capr, 2, 0.5)
# Le reflet du remplissage : le profil vertical du rouge de la maquette, en niveaux de gris (teinté par la couleur de la jauge).
fill = A[407:417, 120:180].mean(axis=1)
lum = fill[:, 0] / fill[:, 0].max()
g = (np.repeat(lum[:, None], 8, axis=1) * 255)
save_plain(Image.fromarray(np.dstack([g, g, g, np.full_like(g, 255)]).astype(np.uint8), 'RGBA').resize((8, 30), Image.BICUBIC), 'gauge_fill')

# ---------------------------------------------------------------- Barre d'objets
hot = nine_sym(352, 640, 6, (0, 0), (0, 0), None, mid=4, feather=3)
save(up(hot), 'hotbar_slot', 6, 6, 6, 6, 0.6)
hsel = nine_sym(153, 640, 6, (0, 0), (0, 0), None, mid=4, feather=3, fill=hot.getpixel((hot.width // 2, hot.height // 2)))
save(up(hsel), 'hotbar_slot_selected', 6, 6, 6, 6, 0.6)


# ================================================================ Écrans du village et artisanat
def nine_corner(tl, mid=6, feather=4, fill=None):
    """Comme nine_sym, à partir d'une image de coin haut-gauche déjà découpée (on peut la prendre en miroir)."""
    c = tl.width
    size = 2 * c + mid
    t = np.asarray(tl).astype(np.float32)
    top = Image.fromarray(np.repeat(t[:, -2:].mean(axis=1, keepdims=True), mid, axis=1).clip(0, 255).astype(np.uint8), 'RGBA')
    left = Image.fromarray(np.repeat(t[-2:, :].mean(axis=0, keepdims=True), mid, axis=0).clip(0, 255).astype(np.uint8), 'RGBA')
    out = Image.new('RGBA', (size, size))
    F, V = Image.FLIP_LEFT_RIGHT, Image.FLIP_TOP_BOTTOM
    out.paste(tl, (0, 0)); out.paste(tl.transpose(F), (c + mid, 0))
    out.paste(tl.transpose(V), (0, c + mid)); out.paste(tl.transpose(F).transpose(V), (c + mid, c + mid))
    out.paste(top, (c, 0)); out.paste(top.transpose(V), (c, c + mid))
    out.paste(left, (0, c)); out.paste(left.transpose(F), (c + mid, c))
    o = np.asarray(out).astype(np.float32)
    H, W = o.shape[:2]
    yy, xx = np.mgrid[0:H, 0:W]
    dist = np.minimum(np.minimum(xx, yy), np.minimum(W - 1 - xx, H - 1 - yy))
    ring_ = o[dist == c - feather - 1]
    col = np.median(ring_, axis=0) if fill is None else np.array(fill, dtype=np.float32)
    w = np.clip((dist - (c - feather - 1)) / feather, 0, 1)[..., None]
    o = o * (1 - w) + col * w
    return Image.fromarray(o.clip(0, 255).astype(np.uint8), 'RGBA')


def desaturate(img, amount, dark):
    a = img.getchannel('A')
    rgb = ImageEnhance.Color(img.convert('RGB')).enhance(amount)
    rgb = ImageEnhance.Brightness(rgb).enhance(dark)
    out = rgb.convert('RGBA'); out.putalpha(a)
    return out


# Onglets : « Tout » (doré, x 636..690, y 428..449) et « Équipement » (sombre, x 693..765) ; coins coupés.
tab_sel = nine_corner(crop(636, 428, 643, 435), mid=4, feather=3)
tab = nine_corner(crop(694, 428, 701, 435), mid=4, feather=3)
save(up(tab_sel), 'tab_selected', 7, 7, 7, 7, 0.7)
save(up(tab), 'tab', 7, 7, 7, 7, 0.7)
save(up(tone(tab, 1.3, 1.1, 0.08)), 'tab_hover', 7, 7, 7, 7, 0.7)

# Lignes de liste (recettes, actions des métiers) : « Hache en pierre » sélectionnée (x 1102..1285, y 460..493).
# Le coin gauche porte l'icône : on prend le coin haut-DROIT, recopié en miroir.
row_sel = nine_corner(crop(1278, 460, 1285, 467).transpose(Image.FLIP_LEFT_RIGHT), mid=4, feather=3)
save(up(row_sel), 'row_selected', 7, 7, 7, 7, 0.65)
row = desaturate(row_sel, 0.35, 0.55)
save(up(row), 'row', 7, 7, 7, 7, 0.65)
save(up(desaturate(row_sel, 0.6, 0.8)), 'row_hover', 7, 7, 7, 7, 0.65)

# Encadré (fiche d'objet, contenu des métiers) : la fiche « Épée en acier » (x 923..1065, y 453..647), coin ciselé.
inset = nine_corner(crop(923, 453, 934, 464), mid=6, feather=4)
save(up(inset), 'inset', 11, 11, 11, 11, 0.6)
