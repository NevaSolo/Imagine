# -*- coding: utf-8 -*-
"""
Génère docs/10_TERRAIN_TUTORIEL.pdf : le monde d'IMAGINE (16 km) et comment le travailler à la main
(relief avec Terrain Tools, textures, arbres, herbe, agrandir le terrain).

Les captures sont dans docs/pdf/images/terrain/.
Relancer :  python docs/pdf/build_terrain_tutorial.py
"""
import os
from reportlab.lib.pagesizes import A4
from reportlab.lib.units import mm
from reportlab.lib import colors
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.utils import ImageReader
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.fonts import addMapping
from reportlab.platypus import (BaseDocTemplate, PageTemplate, Frame, Paragraph, Spacer, PageBreak,
                                Table, TableStyle, Image, KeepTogether, CondPageBreak)

HERE = os.path.dirname(os.path.abspath(__file__))
IMG = os.path.join(HERE, "images", "terrain")
OUT = os.path.normpath(os.path.join(HERE, "..", "10_TERRAIN_TUTORIEL.pdf"))

FONTS = "C:/Windows/Fonts"
pdfmetrics.registerFont(TTFont("Body", os.path.join(FONTS, "segoeui.ttf")))
pdfmetrics.registerFont(TTFont("Body-B", os.path.join(FONTS, "segoeuib.ttf")))
pdfmetrics.registerFont(TTFont("Body-I", os.path.join(FONTS, "segoeuii.ttf")))
pdfmetrics.registerFont(TTFont("Body-L", os.path.join(FONTS, "segoeuil.ttf")))
pdfmetrics.registerFont(TTFont("Title-B", os.path.join(FONTS, "georgiab.ttf")))
pdfmetrics.registerFont(TTFont("Mono", os.path.join(FONTS, "consola.ttf")))
addMapping("Body", 0, 0, "Body"); addMapping("Body", 1, 0, "Body-B")
addMapping("Body", 0, 1, "Body-I"); addMapping("Body", 1, 1, "Body-B")

INK = colors.HexColor("#22252B")
MUTED = colors.HexColor("#5E6470")
GOLD = colors.HexColor("#B8892A")
GOLD_SOFT = colors.HexColor("#F4ECDA")
NIGHT = colors.HexColor("#15171C")
FOREST = colors.HexColor("#3F5A3C")
FOREST_SOFT = colors.HexColor("#E6EEE3")
LINE = colors.HexColor("#D9D4C7")
WARN_SOFT = colors.HexColor("#F7E3DD")
BAD = colors.HexColor("#A8432F")

PAGE_W, PAGE_H = A4
MARGIN = 18 * mm
CONTENT_W = PAGE_W - 2 * MARGIN

S = {
    "h1": ParagraphStyle("h1", fontName="Title-B", fontSize=23, leading=28, textColor=INK, spaceAfter=4),
    "kicker": ParagraphStyle("kicker", fontName="Body-B", fontSize=8.5, leading=11, textColor=GOLD, spaceAfter=2),
    "h2": ParagraphStyle("h2", fontName="Title-B", fontSize=14.5, leading=19, textColor=INK, spaceBefore=10, spaceAfter=4, keepWithNext=1),
    "h3": ParagraphStyle("h3", fontName="Body-B", fontSize=10.8, leading=14.5, textColor=FOREST, spaceBefore=6, spaceAfter=2, keepWithNext=1),
    "lead": ParagraphStyle("lead", fontName="Body-L", fontSize=12, leading=17, textColor=INK, spaceAfter=8),
    "body": ParagraphStyle("body", fontName="Body", fontSize=9.8, leading=14.2, textColor=INK, spaceAfter=5),
    "bullet": ParagraphStyle("bullet", fontName="Body", fontSize=9.8, leading=13.8, textColor=INK,
                             leftIndent=13, bulletIndent=2, spaceAfter=2.5),
    "step": ParagraphStyle("step", fontName="Body", fontSize=9.8, leading=13.8, textColor=INK,
                           leftIndent=16, bulletIndent=0, spaceAfter=3),
    "caption": ParagraphStyle("caption", fontName="Body-I", fontSize=8.5, leading=11.4, textColor=MUTED,
                              spaceBefore=3, spaceAfter=9),
    "cell": ParagraphStyle("cell", fontName="Body", fontSize=8.7, leading=11.6, textColor=INK),
    "cellb": ParagraphStyle("cellb", fontName="Body-B", fontSize=8.7, leading=11.6, textColor=INK),
    "cellh": ParagraphStyle("cellh", fontName="Body-B", fontSize=8.7, leading=11.6, textColor=colors.white),
    "box": ParagraphStyle("box", fontName="Body", fontSize=9.3, leading=13.2, textColor=INK),
    "cover_t": ParagraphStyle("cover_t", fontName="Title-B", fontSize=34, leading=40, textColor=colors.white),
    "cover_s": ParagraphStyle("cover_s", fontName="Body-L", fontSize=14, leading=20, textColor=colors.HexColor("#E8DFC8")),
    "toc": ParagraphStyle("toc", fontName="Body", fontSize=10.5, leading=17, textColor=INK),
}


def P(text, style="body"):
    return Paragraph(text, S[style])


def B(text):
    return Paragraph(text, S["bullet"], bulletText="•")


def STEP(n, text):
    return Paragraph(text, S["step"], bulletText=f"{n}.")


def K(key):
    """Touche ou bouton d'Unity, en gras doré."""
    return f'<font name="Body-B" color="#8A6417">{key}</font>'


def PATH(p):
    return f'<font name="Mono" size="8.6" color="#3F5A3C">{p}</font>'


def box(flowables, bg=GOLD_SOFT, edge=GOLD, title=None):
    content = []
    if title:
        content.append(Paragraph(f'<font name="Body-B">{title}</font>', S["box"]))
        content.append(Spacer(1, 2))
    content += [f if not isinstance(f, str) else Paragraph(f, S["box"]) for f in flowables]
    t = Table([[content]], colWidths=[CONTENT_W])
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, -1), bg),
        ("LINEBEFORE", (0, 0), (0, -1), 3, edge),
        ("LEFTPADDING", (0, 0), (-1, -1), 10), ("RIGHTPADDING", (0, 0), (-1, -1), 10),
        ("TOPPADDING", (0, 0), (-1, -1), 7), ("BOTTOMPADDING", (0, 0), (-1, -1), 7),
    ]))
    return [Spacer(1, 3), t, Spacer(1, 8)]


def tip(*lines):
    return box(list(lines), title="Astuce")


def warn(*lines):
    return box(list(lines), bg=WARN_SOFT, edge=BAD, title="Attention")


def picture(name, width=CONTENT_W, caption=None):
    path = os.path.join(IMG, name)
    w, h = ImageReader(path).getSize()
    img = Image(path, width=width, height=width * h / w)
    out = [img]
    if caption:
        out.append(P(caption, "caption"))
    return [KeepTogether(out)]


def side(name, flowables, img_w=58 * mm, caption=None):
    """Capture de l'Inspector à gauche, explications à droite."""
    path = os.path.join(IMG, name)
    w, h = ImageReader(path).getSize()
    left = [Image(path, width=img_w, height=img_w * h / w)]
    if caption:
        left.append(P(caption, "caption"))
    t = Table([[left, flowables]], colWidths=[img_w + 6 * mm, CONTENT_W - img_w - 6 * mm])
    t.setStyle(TableStyle([
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 0), ("RIGHTPADDING", (0, 0), (0, -1), 6 * mm),
        ("RIGHTPADDING", (1, 0), (1, -1), 0),
    ]))
    return [t, Spacer(1, 6)]


def table(rows, widths, header=True):
    data = []
    for i, r in enumerate(rows):
        style = "cellh" if header and i == 0 else "cell"
        data.append([Paragraph(c, S["cellb"] if (j == 0 and style == "cell") else S[style]) for j, c in enumerate(r)])
    t = Table(data, colWidths=widths, repeatRows=1 if header else 0)
    st = [
        ("GRID", (0, 0), (-1, -1), 0.5, LINE),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 5), ("RIGHTPADDING", (0, 0), (-1, -1), 5),
        ("TOPPADDING", (0, 0), (-1, -1), 3.5), ("BOTTOMPADDING", (0, 0), (-1, -1), 3.5),
    ]
    if header:
        st.append(("BACKGROUND", (0, 0), (-1, 0), FOREST))
    for i in range(1 if header else 0, len(rows)):
        if i % 2 == 0:
            st.append(("BACKGROUND", (0, i), (-1, i), colors.HexColor("#F7F5F0")))
    t.setStyle(TableStyle(st))
    return [t, Spacer(1, 8)]


def chapter(num, title, kicker):
    return [PageBreak(), P(f"CHAPITRE {num} · {kicker.upper()}", "kicker"), P(title, "h1"),
            Spacer(1, 2)]


# ---------------------------------------------------------------- Pages

def on_cover(c, doc):
    c.saveState()
    c.setFillColor(NIGHT)
    c.rect(0, 0, PAGE_W, PAGE_H, stroke=0, fill=1)
    img = os.path.join(IMG, "monde_en_jeu.png")
    w, h = ImageReader(img).getSize()
    ih = PAGE_W * h / w
    c.drawImage(img, 0, PAGE_H - ih - 40 * mm, PAGE_W, ih)
    c.setFillColor(GOLD)
    c.rect(MARGIN, 70 * mm, 40 * mm, 1.2 * mm, stroke=0, fill=1)
    c.restoreState()


def on_page(c, doc):
    c.saveState()
    c.setStrokeColor(LINE)
    c.setLineWidth(0.6)
    c.line(MARGIN, 12 * mm, PAGE_W - MARGIN, 12 * mm)
    c.setFont("Body", 8)
    c.setFillColor(MUTED)
    c.drawString(MARGIN, 8 * mm, "IMAGINE · Le monde et le terrain : tutoriel")
    c.drawRightString(PAGE_W - MARGIN, 8 * mm, str(doc.page))
    c.restoreState()



# ---------------------------------------------------------------- Contenu

def build():
    from reportlab.platypus import NextPageTemplate
    doc = BaseDocTemplate(OUT, pagesize=A4, leftMargin=MARGIN, rightMargin=MARGIN,
                          topMargin=16 * mm, bottomMargin=18 * mm,
                          title="IMAGINE — Le monde et le terrain", author="IMAGINE")
    frame = Frame(MARGIN, 18 * mm, CONTENT_W, PAGE_H - 34 * mm, id="f")
    cover_frame = Frame(MARGIN, 22 * mm, CONTENT_W, 46 * mm, id="c")
    doc.addPageTemplates([PageTemplate("cover", [cover_frame], onPage=on_cover),
                          PageTemplate("page", [frame], onPage=on_page)])
    st = []

    # ---------------------------------------------------- Couverture
    st += [P("Le monde d'IMAGINE", "cover_t"), Spacer(1, 6),
           P("Tutoriel pas à pas : le monde de 32 km, sculpter avec Terrain Tools, peindre le sol, "
             "planter les arbres et l'herbe, agrandir le terrain", "cover_s"),
           NextPageTemplate("page"), PageBreak()]

    # ---------------------------------------------------- Sommaire
    st += [P("SOMMAIRE", "kicker"), P("Ce que tu vas apprendre", "h1"), Spacer(1, 4)]
    for n, t in [("1", "Le monde d'IMAGINE : 32 km d'après ta carte"),
                 ("2", "Premiers pas : sélectionner un terrain, se déplacer dans un monde immense, annuler, enregistrer"),
                 ("3", "Le relief : monter, creuser, aplanir, adoucir, poser une montagne d'un clic"),
                 ("4", "Les outils avancés de Terrain Tools : érosion, bruit, terrasses, pont..."),
                 ("5", "Les textures du sol"),
                 ("6", "Les arbres"),
                 ("7", "L'herbe, les fougères et les petites plantes"),
                 ("8", "Rochers et objets posés à la main"),
                 ("9", "Agrandir le terrain"),
                 ("10", "Les réglages du terrain"),
                 ("11", "Tester dans le jeu"),
                 ("12", "Méthode : travailler une région du début à la fin"),
                 ("A", "Annexes : raccourcis, refaire le monde, problèmes fréquents")]:
        st.append(P(f'<font name="Body-B" color="#B8892A">{n}</font>&nbsp;&nbsp;&nbsp;{t}', "toc"))
    st += [Spacer(1, 10)]
    st += picture("monde_carte.png", width=CONTENT_W * 0.82,
                  caption="La carte du monde dans le jeu (touche M) : elle est dessinée d'après le terrain, avec les 11 régions.")

    # ---------------------------------------------------- 1
    st += chapter(1, "Le monde d'IMAGINE", "Ta base")
    st += [P("Ta carte a servi de plan : le monde fait <b>32 km × 32 km</b>, soit environ 1 000 km², "
             "une dizaine de fois la carte d'un grand jeu en monde ouvert. "
             "Le relief et les textures de chaque région sont déjà posés ; les arbres, l'herbe, les villes et les donjons, "
             "c'est toi qui les places.", "lead")]
    st += picture("monde_apercu.png", caption="À gauche ta carte, à droite le monde créé d'après elle (vu du ciel) : côtes, rivières, "
                                              "montagnes enneigées au nord, volcan au nord-est, désert à l'est, marais au sud, île légendaire.")
    st += [P("Ce qui a été fait", "h3"),
           B("<b>64 terrains de 4 km</b> (8 × 8), reliés entre eux : un pinceau qui passe d'un terrain à l'autre ne laisse pas de marche. "
             "Le relief a un point tous les 4 m, les textures un point tous les 8 m, l'herbe une case tous les 2 m."),
           B("<b>Le niveau de la mer est la hauteur 0.</b> Les plaines sont entre 2 et 50 m, les montagnes du nord et les crêtes "
             "des Monts Inferno montent jusqu'à environ 1 600 m. Le fond de la mer descend jusqu'à −180 m."),
           B("<b>L'océan</b> (objet « Océan » de la Hierarchy) : une eau infinie à la hauteur 0. Tout ce qui est creusé sous 0 se remplit "
             "d'eau : la mer, les rivières de plaine, les mares du marais."),
           B("Dans les montagnes, les rivières et les lacs de la carte sont des <b>vallées et des creux</b> (au-dessus de la mer, donc sans eau) : "
             "le menu IMAGINE > 13 les remplit d'eau (102 lacs, objet « Lacs (eau) » de la Hierarchy)."),
           B("<b>8 textures</b> peintes selon la région, la hauteur et la pente : herbe, herbe sèche, sol forestier, roche, neige, sable, "
             "cendre volcanique, boue."),
           B("<b>11 repères de région</b> (dossier « Régions » de la Hierarchy) : une colonne de couleur de 600 m au centre de chaque région, "
             "visible dans la vue Scene et cachée en jeu. Ils apparaissent sur la carte du monde (M)."),
           B("<b>Le point d'apparition</b> (capsule orange) est dans la Cité d'IMAGINE.")]
    st += table([
        ["Région", "Niveaux", "Centre (x, z)", "Ce qu'il y a"],
        ["Cité d'IMAGINE", "Centre du monde", "1 003, 2 005", "Plateau plat d'environ 2 km, à 18 m : la place pour ta capitale."],
        ["Vallée Fertile", "Niv. 1-15", "−2 731, −3 797", "Plaines douces, rivières : la zone de départ idéale."],
        ["Plaine des Loups", "Niv. 5-20", "−9 024, 149", "Plaines et collines, herbe sèche."],
        ["Port de l'Aube", "Commerce", "−11 797, −3 157", "Bord de mer aplani à 3 m pour un port."],
        ["Forêt d'Émeraude", "Niv. 10-30", "−5 717, 5 163", "Collines jusqu'à 200 m, sol forestier."],
        ["Marais Ténébreux", "Niv. 20-40", "3 883, −4 544", "Très bas (1 à 5 m), boue, mares remplies d'eau."],
        ["Désert Maudit", "Niv. 30-50", "10 389, 896", "Dunes de sable, buttes rocheuses."],
        ["Monts Inferno", "Niv. 40-60", "9 963, 6 549", "Volcan avec cratère, crêtes de cendre noire."],
        ["Sanctuaire des Anciens", "Niv. 40-60", "4 949, 8 576", "Pied des montagnes, creux de lacs."],
        ["Royaume Glacial", "Niv. 50+", "−1 131, 8 896", "La grande chaîne de montagnes enneigées du nord."],
        ["Île Légendaire", "Niv. 60+", "10 069, −5 291", "Île au sud-est avec un sommet."],
    ], [36 * mm, 24 * mm, 26 * mm, CONTENT_W - 86 * mm])
    st += picture("monde_en_jeu.png", caption="Dans le jeu, depuis la Cité : les montagnes du Royaume Glacial à l'horizon, à 7 km.")
    st += [P("Les menus IMAGINE pour le terrain", "h3")]
    st += table([
        ["Menu", "Ce qu'il fait"],
        ["IMAGINE > 9. Préparer l'herbe...", "Prépare les herbes de Book of the Dead pour le pinceau d'herbe (chapitre 7)."],
        ["IMAGINE > 10. Agrandir le terrain", "Ajoute une rangée de terrains tout autour du monde (chapitre 9)."],
        ["IMAGINE > 11. Construire le monde d'après la carte",
         "<b>Refait</b> les 64 terrains d'après la carte. <font color='#A8432F'>Efface tout ce que tu as sculpté et peint.</font> (Annexe)"],
        ["IMAGINE > 12. Mettre à jour les textures du monde", "Remet les 8 textures sur tous les terrains (après l'import d'un pack). Garde ta peinture."],
        ["IMAGINE > 13. Remplir d'eau les lacs de montagne", "Cherche les creux au-dessus de 80 m et les remplit d'eau jusqu'au bord. À relancer après avoir sculpté un lac."],
        ["IMAGINE > 14. Poser les fondations de la Cité", "Aplanit la Cité d'après le plan vu du dessus (docs/maquettes/cite_plan.png, lu par make_city.py) : "
         "baie, canaux, butte du Palais, arène, rues pavées, repères de chantier. <font color='#A8432F'>Remplace le relief et la peinture dans les murs.</font>"],
        ["IMAGINE > 8. Créer le terrain modifiable", "Ancien : crée un seul terrain plat de 1 km (pour des essais dans une autre scène)."],
    ], [62 * mm, CONTENT_W - 62 * mm])
    st += [P("Ce qui est installé", "h3"),
           B("<b>Terrain Tools</b> (package d'Unity) : beaucoup plus d'outils pour sculpter (érosion, bruit, terrasses, pont...)."),
           B("<b>Terrain Sample Asset Pack</b> (dossier " + PATH("Assets/TerrainSampleAssets") + ") : 44 tampons de relief "
             "(montagnes, volcans, canyons...), 16 textures de sol et 20 herbes et plantes prêtes pour HDRP."),
           B("Le village, la forêt et les monstres de l'ancien monde de test sont désactivés (case <b>Empty World</b> du "
             "« Générateur de scène de test »), pas effacés.")]
    st += warn("Le monde pèse environ <b>300 Mo</b> (" + PATH("Assets/_IMAGINE/Terrain/Monde/") + "). "
               "Si tu utilises Git, active <b>Git LFS</b> pour les fichiers <b>.asset</b> de ce dossier.")

    # ---------------------------------------------------- 2
    st += chapter(2, "Premiers pas", "Les bases")
    st += [P("Sélectionner un terrain", "h3"),
           P(f"Le monde est fait de 64 terrains, rangés dans {K('Monde (terrains)')} dans la {K('Hierarchy')}. "
             f"Clique simplement <b>sur le sol</b> dans la vue Scene : le terrain sous la souris est sélectionné. "
             f"Les outils sont dans l'{K('Inspector')}, sous la barre de <b>5 boutons</b> du composant Terrain. "
             "Avec Terrain Tools, un pinceau peut déborder sur les terrains voisins sans laisser de marche.")]
    st += table([
        ["Bouton", "Nom", "Ce qu'il fait"],
        ["1", "Create Neighbor Terrains", "Ajouter un terrain à côté (chapitre 9)."],
        ["2", "Paint Terrain", "Sculpter le relief <b>et</b> peindre les textures : le menu déroulant juste dessous choisit l'outil."],
        ["3", "Paint Trees", "Planter des arbres."],
        ["4", "Paint Details", "Peindre l'herbe et les petites plantes."],
        ["5", "Terrain Settings", "Les réglages (distances d'affichage...)."],
    ], [14 * mm, 42 * mm, CONTENT_W - 56 * mm])
    st += [P("Se déplacer dans un monde immense", "h3")]
    st += table([
        ["Action", "Comment"],
        ["Aller à une région", f"Dans la Hierarchy, ouvre {K('Régions')}, <b>double-clique</b> sur la région : la vue s'y place. (Ou sélectionne-la puis touche {K('F')}.)"],
        ["Voler comme dans un jeu", f"Maintiens le {K('clic droit')} + {K('Z Q S D')} (ou {K('W A S D')}). {K('Maj')} va plus vite ; la {K('molette')} pendant le vol change la vitesse."],
        ["Tourner autour d'un point", f"{K('Alt')} + {K('clic gauche')} et glisser."],
        ["Voir le nom des régions", f"Allume le bouton {K('Gizmos')} (en haut à droite de la vue Scene) : le nom s'affiche au-dessus des colonnes."],
        ["Voir loin", f"Icône de caméra de la vue Scene > décoche {K('Dynamic Clipping')} et mets {K('Far')} à 40 000."],
    ], [44 * mm, CONTENT_W - 44 * mm])
    st += [P("Annuler et enregistrer", "h3"),
           B(f"{K('Ctrl + Z')} annule le dernier coup de pinceau. {K('Ctrl + Y')} le refait."),
           B(f"{K('Ctrl + S')} enregistre la scène <b>et</b> les terrains. Fais-le souvent !"),
           B(f"Avant une grosse modification, copie le dossier {PATH('Assets/_IMAGINE/Terrain/Monde')} ailleurs (en dehors d'Unity).")]
    st += tip("<b>Lis toujours le cadre gris</b> sous le nom de l'outil : il donne les raccourcis de l'outil choisi "
              "(par exemple « Hold Ctrl + Click to decrease the height »).",
              "Le message <i>« The brush is read-only »</i> est normal : les pinceaux d'Unity ne se modifient pas, mais ils s'utilisent.")

    # ---------------------------------------------------- 3
    st += chapter(3, "Le relief", "Sculpter")
    st += [P(f"2<sup>e</sup> bouton ({K('Paint Terrain')}), puis l'outil dans le menu déroulant. Avec Terrain Tools, la force et la "
             f"taille du pinceau sont plus bas, dans la partie {K('Stroke')} : {K('Brush Strength')} (force, 0 à 1) et {K('Brush Size')} (taille, en mètres).", "lead")]
    st += side("tt_raise.png", [
        P("Raise or Lower Terrain : monter et creuser", "h3"),
        STEP(1, f"Choisis {K('Raise or Lower Terrain')}."),
        STEP(2, "Choisis un pinceau : le rond flou est le plus doux ; les pinceaux en « nuage » donnent un relief irrégulier."),
        STEP(3, f"{K('Brush Size')} : pour une colline, 100 à 300 m ; pour une montagne, utilise plutôt Stamp (plus bas). "
                f"{K('Brush Strength')} : commence bas (0,1 à 0,3)."),
        STEP(4, f"{K('Clic gauche')} maintenu = monter. <b>{K('Ctrl + clic')} = creuser.</b>"),
        Spacer(1, 4),
        P("Raccourcis : maintiens <b>A</b> (taille) ou <b>S</b> (force) et bouge la souris.", "body"),
    ], caption="Raise or Lower Terrain (Terrain Tools)")
    st += side("tt_setheight.png", [
        P("Set Height : mettre à une hauteur précise", "h3"),
        P(f"Le pinceau amène le sol à la hauteur {K('Height')}.", "body"),
        B(f"{K('Ctrl + clic')} sur le terrain : <b>prend</b> la hauteur de cet endroit."),
        B("<b>Hauteur 0 = le niveau de la mer.</b> Mets 18 pour prolonger le plateau de la Cité, 3 pour un quai de port."),
        B("Sous 0 : l'eau de l'océan remplit le trou (lac de plaine, rivière, douves d'un château)."),
        Spacer(1, 3),
        P('<font color="#A8432F"><b>Ne clique jamais sur « Flatten All » ni « Flatten Tile »</b></font> : ils aplatissent des terrains entiers.', "body"),
    ], caption="Set Height")
    st += side("tt_smooth.png", [
        P("Smooth Height : adoucir", "h3"),
        P("Arrondit le relief. À passer au pied des montagnes, sur les berges et sur les bords trop raides.", "body"),
    ], caption="Smooth Height")
    st += side("tt_stamp.png", [
        P("Stamp Terrain : une montagne en un clic", "h3"),
        STEP(1, f"Choisis {K('Stamp Terrain')}."),
        STEP(2, "Dans les pinceaux, descends : les <b>tampons du Terrain Sample</b> sont là (Terrainstamp_Mountain01 à 11, Volcano01 et 02, "
                "Canyon01 à 05, Plateau, Ridge, Hills, Island...)."),
        STEP(3, f"{K('Brush Size')} : 1 000 à 3 000 m pour une vraie montagne de ce monde."),
        STEP(4, f"{K('Ctrl + molette')} : la hauteur du tampon. {K('Ctrl + clic')} : creuser au lieu de monter. "
                f"Touche {K('C')} : tourner / agrandir le tampon avec une poignée."),
        STEP(5, f"{K('Clic')} : le relief est posé. Puis Smooth au pied."),
    ], caption="Stamp Terrain")
    st += picture("02_relief.png", width=CONTENT_W * 0.8,
                  caption="Exemple sur un terrain d'essai : une montagne (Raise grand pinceau, puis pinceau « nuage » pour les crêtes, "
                          "Smooth au pied) et un petit lac creusé.")
    st += [P("Recettes", "h2")]
    st += table([
        ["Je veux...", "Comment faire"],
        ["Une montagne réaliste", "Stamp avec <b>Terrainstamp_Mountain</b> (taille 1 000 à 3 000), puis <b>Erosion/Hydraulic</b> (chapitre 4) pour les ravins, "
                                  "puis Smooth au pied."],
        ["Le château du Royaume Glacial", "Set Height (Ctrl + clic pour prendre la hauteur d'un sommet), pinceau rond net : un replat au sommet."],
        ["Agrandir le volcan", "Stamp <b>Terrainstamp_Volcano01</b> sur les Monts Inferno, puis Erosion/Thermal pour des pentes d'éboulis."],
        ["Un canyon dans le désert", "Stamp <b>Terrainstamp_Canyon</b> avec Ctrl + clic (creuser), puis Erosion/Wind."],
        ["Une falaise de bord de mer", "Set Height à 30 avec un pinceau net, en longeant la côte ; Sharpen Peaks pour durcir le haut."],
        ["Un lac de plaine", "Creuse sous 0 (Ctrl + clic avec Raise, ou Set Height à −6) : l'océan le remplit."],
        ["Un lac de montagne", "Creuse une cuvette fermée (au moins 2 m de profondeur, au-dessus de 80 m), puis menu "
                               "<b>IMAGINE > 13. Remplir d'eau les lacs de montagne</b> : l'eau monte jusqu'au bord le plus bas. "
                               "Tous les lacs sont recalculés à chaque fois."],
        ["Une rivière", "Set Height à −2, pinceau de 10 à 20 m, en suivant le tracé jusqu'à la mer ; Smooth sur les berges."],
        ["Une route", "Set Height à la hauteur du terrain (Ctrl + clic), pinceau de 8 m, puis peindre la texture Roche ou Sol forestier."],
        ["Le site d'une ville", "Set Height, grand pinceau, à la hauteur choisie : les bâtiments ont besoin d'un sol plat."],
    ], [42 * mm, CONTENT_W - 42 * mm])
    st += tip("Le joueur mesure 1,80 m : regarde tes montagnes à côté de la capsule orange, et depuis le sol. "
              "Une montagne qui paraît énorme vue du ciel est souvent petite vue du jeu.")

    # ---------------------------------------------------- 4
    st += chapter(4, "Les outils avancés", "Terrain Tools")
    st += [P("Terrain Tools ajoute beaucoup d'outils au menu déroulant de <b>Paint Terrain</b>. "
             "Les plus utiles pour un monde réaliste sont l'<b>érosion</b> (la pluie et le vent qui usent les montagnes) et le <b>bruit</b>.", "lead")]
    st += side("tt_hydro.png", [
        P("Erosion/Hydraulic : la pluie", "h3"),
        P("Simule l'eau qui ruisselle : elle creuse des <b>ravins</b> sur les pentes et dépose la terre en bas. "
          "C'est l'outil qui rend une montagne crédible.", "body"),
        B("Passe-le sur une montagne déjà formée (après Stamp ou Raise)."),
        B("Plusieurs petits passages valent mieux qu'un seul fort."),
        Spacer(1, 4),
        P("Erosion/Thermal : les éboulis", "h3"),
        P("Fait glisser la matière des pentes trop raides : des pentes d'éboulis régulières, parfait pour le volcan et les falaises.", "body"),
        P("Erosion/Wind : le vent", "h3"),
        P(f"Sculpte comme le vent : dunes et roches usées dans le désert. {K('D + glisser')} change la direction du vent.", "body"),
    ], caption="Erosion/Hydraulic")
    st += side("tt_noise.png", [
        P("Sculpt/Noise : du relief naturel", "h3"),
        P(f"Ajoute (ou enlève avec {K('Ctrl + clic')}) un relief irrégulier calculé (bruit fractal). "
          "Idéal pour casser une plaine trop lisse ou donner du grain à une colline.", "body"),
        P("Sculpt/Terrace : des terrasses", "h3"),
        P("Transforme une pente en <b>marches</b> plates : rizières, falaises en strates, plateaux du désert.", "body"),
        P("Effects/Sharpen Peaks : des sommets pointus", "h3"),
        P("Rend les sommets plus pointus et aplanit les creux : pour les montagnes du Royaume Glacial.", "body"),
    ], caption="Sculpt/Noise")
    st += side("tt_bridge.png", [
        P("Sculpt/Bridge : un passage entre deux points", "h3"),
        P(f"{K('Ctrl + clic')} sur le point de départ, puis {K('clic')} sur le point d'arrivée : une rampe de terre relie les deux. "
          "Pour un col entre deux montagnes, un chemin qui monte à un château, une digue.", "body"),
    ], caption="Sculpt/Bridge")
    st += [P("Les autres outils", "h3")]
    st += table([
        ["Outil", "Ce qu'il fait"],
        ["Sculpt/Clone", "Copie le relief d'un endroit à un autre (Ctrl + clic pour choisir la source)."],
        ["Transform/Smudge", "Étire le relief dans le sens du coup de pinceau (comme un doigt dans la pâte)."],
        ["Transform/Pinch", "Resserre (ou écarte) le relief vers le centre du pinceau."],
        ["Transform/Twist", "Tord le relief en tourbillon."],
        ["Effects/Contrast", "Accentue les différences de hauteur (crêtes plus hautes, creux plus bas)."],
        ["Effects/Slope Flatten", "Aplanit les pentes douces en gardant les pentes raides."],
        ["Paint Holes", "Fait de vrais trous dans le terrain (entrée de grotte, puits)."],
    ], [38 * mm, CONTENT_W - 38 * mm])
    st += [P("Brush Mask : peindre seulement là où il faut", "h3"),
           P(f"Sous les pinceaux, {K('Brush Mask Filters')} > {K('+')} ajoute un filtre. Exemples : <b>Height</b> (seulement entre deux hauteurs) "
             "ou <b>Slope</b> (seulement sur les pentes). Avec Paint Texture : peindre la neige seulement au-dessus de 600 m, "
             "ou la roche seulement sur les pentes raides, sans déborder.", "body")]

    # ---------------------------------------------------- 5
    st += chapter(5, "Les textures du sol", "Peindre")
    st += side("tt_texture.png", [
        P("Paint Texture", "h3"),
        STEP(1, f"2<sup>e</sup> bouton, puis {K('Paint Texture')}."),
        STEP(2, f"Dans {K('Terrain Layers')} (plus bas dans l'Inspector), clique sur la texture voulue."),
        STEP(3, f"{K('Brush Strength')} bas (0,2 à 0,4) pour des mélanges doux."),
        STEP(4, f"{K('Clic gauche')} pour peindre. {K('Maj + A + clic')} sur le sol : prend la texture de cet endroit."),
        Spacer(1, 3),
        P("La peinture a un point tous les <b>8 m</b> : un chemin peint fait au moins 10 à 15 m de large. "
          "Pour des chemins plus fins, voir « Control Texture Resolution » au chapitre 10.", "body"),
    ], caption="Paint Texture")
    st += table([
        ["N°", "Texture", "Vient de", "Où elle est peinte"],
        ["1", "Herbe", "Book of the Dead", "Partout par défaut."],
        ["2", "Herbe sèche", "Book of the Dead", "Taches dans les plaines, bord du désert."],
        ["3", "Sol forestier", "Book of the Dead", "Forêt d'Émeraude, zones de forêt de la carte, marais."],
        ["4", "Roche", "Terrain Sample (Rock)", "Pentes raides, berges des rivières."],
        ["5", "Neige", "Terrain Sample (Snow)", "Montagnes du nord, au-dessus de 330 à 700 m."],
        ["6", "Sable", "Terrain Sample (Sand)", "Désert, plages, fond de la mer."],
        ["7", "Cendre volcanique", "Terrain Sample (Black_Sand)", "Monts Inferno."],
        ["8", "Boue", "Terrain Sample (Muddy)", "Marais Ténébreux."],
    ], [10 * mm, 32 * mm, 44 * mm, CONTENT_W - 86 * mm])
    st += [P("Changer une texture", "h3"),
           P(f"Les 8 textures sont dans {PATH('Assets/_IMAGINE/Terrain/Couches/')}. Clique sur l'une d'elles : dans l'Inspector, "
             f"remplace l'image {K('Diffuse')} (et la {K('Normal Map')}) par une autre, par exemple une texture du dossier "
             f"{PATH('Assets/TerrainSampleAssets/Textures')} ou de <b>Poly Haven</b>. Les 64 terrains changent d'un coup.", "body")]
    st += warn("Le monde utilise déjà <b>8 textures</b> : c'est le maximum conseillé en HDRP (au-delà, le jeu ralentit). "
               "Pour une nouvelle texture, <b>remplace</b> plutôt une des 8.")

    # ---------------------------------------------------- 6
    st += chapter(6, "Les arbres", "Planter")
    st += side("i_trees.png", [
        P("Paint Trees", "h3"),
        STEP(1, f"3<sup>e</sup> bouton ({K('Paint Trees')})."),
        STEP(2, f"{K('Edit Trees...')} > {K('Add Tree')} : choisis un prefab d'arbre, puis {K('Add')}. Ajoute plusieurs arbres différents."),
        STEP(3, f"{K('Brush Size')} = la zone, {K('Tree Density')} = combien d'arbres. {K('Tree Height')} + {K('Random?')} : tailles variées."),
        STEP(4, f"{K('Clic')} pour planter, {K('Maj + clic')} pour enlever, {K('Ctrl + clic')} pour enlever seulement l'arbre choisi."),
        Spacer(1, 4),
        P("<b>Chaque terrain a sa propre liste d'arbres.</b> Ajoute les arbres sur le terrain où tu travailles (ou sur plusieurs terrains "
          "sélectionnés en même temps avec Ctrl + clic dans la Hierarchy).", "body"),
    ], caption="Paint Trees")
    st += picture("04_arbres.png", width=CONTENT_W * 0.8, caption="Une forêt de pins sur un terrain d'essai.")
    st += table([
        ["Arbre", "Fichier"],
        ["Grands pins", PATH("Assets/Art/Environment/Vegetation/Trees/Pines/Pine_002_new/Pine_002_L.prefab, Pine_002_U.prefab")],
        ["Pins moyens", PATH(".../Pine_002_new/Pine_002_M.prefab, Pine_002_M2.prefab, Pine_002_M3.prefab")],
        ["Pins morts (volcan, marais)", PATH(".../Pines/PineDead_001/PineDead_02.prefab, PineDead_03.prefab")],
    ], [40 * mm, CONTENT_W - 40 * mm])
    st += warn("On traverse certains arbres sans collision (Pine_002_M) : préfère Pine_002_L, ou ajoute un Capsule Collider au prefab.",
               "Les arbres peints sont du décor : on ne peut pas encore les couper. Demande à Claude un outil qui les rend récoltables.")

    # ---------------------------------------------------- 7
    st += chapter(7, "L'herbe et les petites plantes", "Les détails")
    st += side("tt_details.png", [
        P("Paint Details", "h3"),
        STEP(1, f"4<sup>e</sup> bouton ({K('Paint Details')})."),
        STEP(2, f"Plus bas : {K('Edit Details...')} > {K('Add Detail Mesh')}."),
        STEP(3, f"{K('Detail Prefab')} : choisis une herbe (liste ci-dessous)."),
        STEP(4, f"Coche {K('Use GPU Instancing')} (obligatoire en HDRP), règle {K('Min/Max Width')} et {K('Height')} (0,8 à 1,3), puis {K('Add')}."),
        STEP(5, "Sélectionne l'herbe dans la liste et peins. Le cadre gris de l'outil indique la touche pour effacer."),
    ], caption="Paint Details")
    st += picture("05_herbe.png", width=CONTENT_W * 0.8, caption="Herbes de prairie, herbe sèche et fougères (terrain d'essai).")
    st += table([
        ["Herbe / plante", "Prêtes à l'emploi : Terrain Sample", "Book of the Dead (après IMAGINE > 9)"],
        ["Herbe verte", PATH("TerrainSampleAssets/Prefabs/Grass_A à Grass_D"), "Vegetation_BotD/Meadow_Grass_01_Var1 à 3"],
        ["Herbe sèche", PATH("GrassDry_A à GrassDry_C"), "Dead_Grass_02_Var..."],
        ["Fougères", PATH("Fern_A à Fern_C"), "Fern_var01 à 03"],
        ["Bruyère (montagne)", PATH("Heather_A, Heather_B"), "—"],
        ["Buissons", PATH("Bush_A, Bush_B, BushDry_A, BushDry_B"), "—"],
        ["Petites plantes", PATH("Plant_A à Plant_D"), "Clover_01..., Dead_Plant3_03..."],
    ], [32 * mm, 70 * mm, CONTENT_W - 102 * mm])
    st += warn("« Add Grass Texture » (herbe en image plate) <b>ne marche pas en HDRP</b> : toujours « Add Detail Mesh ».",
               "L'herbe ne s'affiche qu'autour de la caméra (Detail Distance, 120 m). Dans un monde de 32 km, peins l'herbe là où le "
               "joueur passe (villes, chemins, prairies), pas partout : chaque terrain garde ses cartes d'herbe en mémoire.")

    # ---------------------------------------------------- 8
    st += chapter(8, "Rochers et objets posés à la main", "Le décor")
    st += [STEP(1, f"Dans la fenêtre {K('Project')}, cherche <b>Rock_</b> ({PATH('Assets/Art/Environment/Cliffs/')})."),
           STEP(2, f"Glisse le prefab dans la vue {K('Scene')}."),
           STEP(3, f"{K('W')} déplacer, {K('E')} tourner, {K('R')} changer la taille."),
           STEP(4, f"Pour coller l'objet au sol : {K('Ctrl + Maj')} en faisant glisser le petit carré central de la flèche de déplacement."),
           STEP(5, "Enfonce un peu les rochers dans le sol : c'est plus naturel."),
           P(f"Range : un objet vide par région ({K('Create Empty')}), par exemple « Décor - Forêt d'Émeraude », et glisse les objets dedans.", "body")]

    # ---------------------------------------------------- 9
    st += chapter(9, "Agrandir le terrain", "Plus grand encore")
    st += [P("Le monde est passé de 16 à <b>32 km</b> en refaisant les terrains d'après la carte (Annexe). "
             "Pour ajouter des terres <b>autour</b> du monde actuel (une nouvelle île, un continent), il y a trois façons de faire.", "lead")]
    st += [P("1. Le menu IMAGINE > 10 (le plus simple)", "h3"),
           STEP(1, f"Menu {K('IMAGINE > 10. Agrandir le terrain (une rangée de terrains autour)')}."),
           STEP(2, "Une rangée de terrains de 4 km est ajoutée <b>tout autour</b> du monde : 32 km × 32 km devient 40 km × 40 km "
                   "(36 terrains de plus). Les nouveaux terrains sont plats, au-dessus de la mer : creuse-les sous 0 pour faire la mer."),
           STEP(3, "Ils ont les mêmes textures et réglages, et sont reliés aux autres. Sculpte une île dessus, comme d'habitude."),
           STEP(4, f"{K('Ctrl + S')}. ({K('Ctrl + Z')} annule si tu t'es trompé.)")]
    st += side("tt_neighbor.png", [
        P("2. Create Neighbor Terrains (un seul terrain)", "h3"),
        STEP(1, "Sélectionne un terrain du bord du monde."),
        STEP(2, f"1<sup>er</sup> bouton ({K('Create Neighbor Terrains')})."),
        STEP(3, "Dans la vue Scene, des cases apparaissent autour du terrain : <b>clique sur une case</b> pour créer le terrain voisin."),
        STEP(4, f"{K('Fill Heightmap Using')} coché : le bord du nouveau terrain prolonge celui de son voisin (pas de falaise)."),
        Spacer(1, 4),
        P("3. Terrain Toolbox (beaucoup de terrains d'un coup)", "h3"),
        P(f"Menu {K('Window > Terrain > Terrain Toolbox')} > onglet {K('Create New Terrain')} : choisis la taille totale, "
          "le nombre de terrains et leur résolution, puis Create.", "body"),
    ], caption="Create Neighbor Terrains")
    st += warn("<b>32 km, c'est déjà la limite raisonnable.</b> Le bord du monde est à 16 km du centre ; plus loin, Unity perd en précision : "
               "le personnage, la caméra et les animations se mettent à trembler. Pour aller au-delà, il faut un système qui recentre "
               "le monde autour du joueur (« floating origin ») : demande à Claude si tu en as besoin.",
               "Chaque terrain de 4 km ajoute environ 5 Mo et un peu de mémoire.")

    # ---------------------------------------------------- 10
    st += chapter(10, "Les réglages du terrain", "Terrain Settings")
    st += side("tt_settings.png", [
        P(f"5<sup>e</sup> bouton ({K('Terrain Settings')}). Pour changer <b>tous</b> les terrains : sélectionne-les tous dans la Hierarchy "
          "(clic sur le premier, Maj + clic sur le dernier) avant de modifier.", "body"),
        B(f"{K('Pixel Error')} (5) : précision du relief au loin. Plus bas = plus joli, plus lourd."),
        B(f"{K('Base Map Dist.')} (400) : au-delà, les textures sont simplifiées."),
        B(f"{K('Detail Distance')} (120) : jusqu'où l'herbe s'affiche."),
        B(f"{K('Tree Distance')} (3000) : jusqu'où les arbres s'affichent."),
        B(f"{K('Billboard Start')} (150) : au-delà, les arbres deviennent des images plates."),
        B(f"{K('Control Texture Resolution')} (512) : la finesse de la peinture. 1024 = un point tous les 4 m, "
          "pour des chemins plus fins (fais-le seulement sur les terrains des villes : 4 fois plus lourd)."),
        Spacer(1, 4),
        P('<font color="#A8432F"><b>Ne change pas</b></font> la <b>Heightmap Resolution</b> ni la <b>taille</b> des terrains : tout le relief serait déformé.', "body"),
    ], caption="Terrain Settings")

    # ---------------------------------------------------- 11
    st += chapter(11, "Tester dans le jeu", "Play")
    st += [STEP(1, f"{K('Ctrl + S')}, puis {K('Play')} (▶). Au menu principal : Nouvelle partie ou Continuer."),
           STEP(2, "Tu apparais sur la <b>capsule orange</b> (dans la Cité). Déplace-la dans la région que tu veux tester."),
           STEP(3, f"Touche {K('M')} : la carte du monde, dessinée d'après tes terrains, avec les régions."),
           STEP(4, "Arrête le jeu <b>avant</b> de modifier le terrain : les changements faits pendant le jeu sont perdus.")]
    st += picture("monde_north.png", caption="Vue Scene : la chaîne enneigée du Royaume Glacial, les rivières de plaine remplies par l'océan.")
    st += tip("Une partie sauvegardée remet le joueur à sa dernière position. Pour repartir de la capsule : "
              "IMAGINE > Sauvegarde > Supprimer la sauvegarde.")

    # ---------------------------------------------------- 12
    st += chapter(12, "Méthode : travailler une région", "En pratique")
    st += [P("32 km, c'est immense : travaille <b>une région à la fois</b>, en commençant par celle où le joueur commence "
             "(la Cité et la Vallée Fertile). Toujours du plus grand au plus petit :", "lead")]
    st += table([
        ["Étape", "Quoi", "Outil"],
        ["1. Plan", "Où sont les villes, les donjons, les chemins entre eux.", "Papier, ta carte"],
        ["2. Grandes formes", "Montagnes, vallées, lacs : grands pinceaux, tampons.", "Stamp, Raise / Lower"],
        ["3. Usure", "Ravins, éboulis, dunes.", "Erosion (Hydraulic, Thermal, Wind)"],
        ["4. Aplanir", "Sites des villes, routes, ponts.", "Set Height, Bridge"],
        ["5. Adoucir", "Pieds de montagnes, berges.", "Smooth Height"],
        ["6. Tester", "Marcher : pentes trop raides ? Trop vide ?", "Play"],
        ["7. Textures", "Retouches : chemins, plages, roche.", "Paint Texture (+ Brush Mask)"],
        ["8. Arbres", "Forêts, arbres isolés.", "Paint Trees"],
        ["9. Herbe", "Autour des villes et des chemins.", "Paint Details"],
        ["10. Décor", "Rochers, ruines, ponts, bâtiments.", "Glisser-déposer"],
        ["11. Enregistrer", "Ctrl + S, et une copie du dossier Monde.", "Ctrl + S"],
    ], [26 * mm, CONTENT_W - 70 * mm, 44 * mm])
    st += picture("monde_volcano.png", caption="Les Monts Inferno : le volcan, son cratère et les crêtes de cendre. "
                                               "À travailler avec le tampon Volcano et l'érosion.")
    st += picture("monde_desert.png", caption="Le Désert Maudit : dunes, avec le volcan au fond. Erosion/Wind et Terrace pour des plateaux.")

    # ---------------------------------------------------- Annexes
    st += chapter("A", "Annexes", "Aide-mémoire")
    st += [P("Raccourcis (avec Terrain Tools)", "h3")]
    st += table([
        ["Raccourci", "Action"],
        ["Clic gauche", "Monter / peindre / planter"],
        ["Ctrl + clic", "Creuser (Raise or Lower) · prendre la hauteur (Set Height) · creuser (Stamp) · point de départ (Bridge)"],
        ["Maj + clic", "Enlever des arbres"],
        ["Maj + A + clic", "Prendre la texture du sol (Paint Texture)"],
        ["A / S + souris", "Taille / force du pinceau"],
        ["Ctrl + molette", "Hauteur du tampon (Stamp)"],
        ["D + glisser", "Direction du vent (Erosion/Wind)"],
        ["Ctrl + Z / Ctrl + Y", "Annuler / refaire"],
        ["Ctrl + S", "Enregistrer"],
        ["Double-clic (Hierarchy) / F", "Aller à l'objet"],
        ["Clic droit + ZQSD", "Voler dans la vue Scene"],
    ], [44 * mm, CONTENT_W - 44 * mm])
    menu11 = "IMAGINE > 11. Construire le monde d'après la carte (32 km)"
    st += [P("Refaire le monde d'après la carte", "h3"),
           P("Si tu modifies ta carte (" + PATH("docs/maquettes/carte_monde.png") + ") ou les réglages du générateur, tu peux tout régénérer :", "body"),
           STEP(1, "Dans un terminal, à la racine du projet : " + PATH("python docs/maquettes/make_world.py") + " (environ 2 minutes). "
                   "Un aperçu est écrit dans " + PATH("docs/maquettes/monde_apercu.png") + " ; avec " + PATH("--preview") + ", seulement l'aperçu."),
           STEP(2, f"Dans Unity : {K(menu11)}, puis {K('Ctrl + S')}."),
           P("Les réglages sont en haut du fichier " + PATH("make_world.py") + " : " + PATH("WORLD") + " (la taille du monde en mètres), "
             + PATH("TILES") + " (le nombre de terrains par côté), " + PATH("HEIGHT") + " (la hauteur maximale). "
             "Les hauteurs des montagnes, du volcan, des dunes sont dans la fonction " + PATH("build()") + ".", "body")]
    st += warn("Le menu 11 <b>remplace les 64 terrains</b> : tout ce que tu as sculpté, peint et planté dessus est perdu. "
               "À n'utiliser qu'au tout début, ou après avoir copié le dossier Monde.")
    st += [P("Problèmes fréquents", "h3")]
    st += table([
        ["Problème", "Solution"],
        ["Clic sur le terrain : rien ne se passe", "Vérifie que le 2<sup>e</sup> bouton est actif et que Brush Strength n'est pas à 0 (partie Stroke)."],
        ["Maj + clic ne creuse pas", "Avec Terrain Tools, c'est Ctrl + clic."],
        ["Un trou creusé reste sec", "Au-dessus de 0 : relance IMAGINE > 13 (cuvette fermée, 2 m de profondeur, au-dessus de 80 m). Sinon creuse sous 0."],
        ["Je ne vois pas le nom des régions", "Allume le bouton Gizmos de la vue Scene."],
        ["Les montagnes au loin disparaissent", "Vue Scene : caméra > Far à 40 000 (chapitre 2). En jeu, la caméra voit à 25 km."],
        ["L'herbe ne s'affiche pas", "Use GPU Instancing coché ? Detail Distance ? Herbe du Terrain Sample ou de Vegetation_BotD ?"],
        ["Le joueur traverse les arbres", "Arbre sans collision : Pine_002_L, ou un Capsule Collider sur le prefab."],
        ["Mes terrains ont disparu en jeu", "Case Empty World décochée : recoche-la."],
        ["Le jeu rame", "Baisse Detail Distance et Tree Distance, monte Pixel Error à 8, moins d'herbe."],
        ["Le joueur apparaît dans une montagne", "Déplace la capsule orange, ou supprime la sauvegarde."],
    ], [52 * mm, CONTENT_W - 52 * mm])

    doc.build(st)
    print("PDF :", OUT)


if __name__ == "__main__":
    build()
