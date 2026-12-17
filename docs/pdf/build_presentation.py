# -*- coding: utf-8 -*-
"""
Génère docs/IMAGINE_Presentation.pdf

Les images se placent dans docs/pdf/images/ avec les noms indiqués (img01_couverture.png, ...).
Une image absente est remplacée par un cadre qui la décrit ; les prompts pour une IA d'images
sont regroupés dans l'annexe du PDF.

Relancer :  python docs/pdf/build_presentation.py
"""
import os
from reportlab.lib.pagesizes import A4
from reportlab.lib.units import mm
from reportlab.lib import colors
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.enums import TA_LEFT, TA_CENTER
from reportlab.lib.utils import simpleSplit, ImageReader
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.fonts import addMapping
from reportlab.platypus import (BaseDocTemplate, PageTemplate, Frame, Paragraph, Spacer, PageBreak,
                                Table, TableStyle, KeepTogether, Flowable, NextPageTemplate, CondPageBreak)

HERE = os.path.dirname(os.path.abspath(__file__))
IMG_DIR = os.path.join(HERE, "images")
OUT = os.path.normpath(os.path.join(HERE, "..", "IMAGINE_Presentation.pdf"))

# ---------------------------------------------------------------- Polices
FONTS = "C:/Windows/Fonts"
pdfmetrics.registerFont(TTFont("Body", os.path.join(FONTS, "segoeui.ttf")))
pdfmetrics.registerFont(TTFont("Body-B", os.path.join(FONTS, "segoeuib.ttf")))
pdfmetrics.registerFont(TTFont("Body-I", os.path.join(FONTS, "segoeuii.ttf")))
pdfmetrics.registerFont(TTFont("Body-L", os.path.join(FONTS, "segoeuil.ttf")))
pdfmetrics.registerFont(TTFont("Title", os.path.join(FONTS, "georgia.ttf")))
pdfmetrics.registerFont(TTFont("Title-B", os.path.join(FONTS, "georgiab.ttf")))
addMapping("Body", 0, 0, "Body"); addMapping("Body", 1, 0, "Body-B")
addMapping("Body", 0, 1, "Body-I"); addMapping("Body", 1, 1, "Body-B")

# ---------------------------------------------------------------- Couleurs
INK = colors.HexColor("#22252B")
MUTED = colors.HexColor("#5E6470")
GOLD = colors.HexColor("#B8892A")
GOLD_SOFT = colors.HexColor("#F4ECDA")
NIGHT = colors.HexColor("#15171C")
FOREST = colors.HexColor("#3F5A3C")
LINE = colors.HexColor("#D9D4C7")
GOOD = colors.HexColor("#2F7A3E")
BAD = colors.HexColor("#A8432F")
PLACE_BG = colors.HexColor("#ECE8DF")
PLACE_LINE = colors.HexColor("#B9B09D")

PAGE_W, PAGE_H = A4
MARGIN = 18 * mm
CONTENT_W = PAGE_W - 2 * MARGIN

# ---------------------------------------------------------------- Styles
S = {
    "h1": ParagraphStyle("h1", fontName="Title-B", fontSize=24, leading=29, textColor=INK, spaceAfter=4),
    "kicker": ParagraphStyle("kicker", fontName="Body-B", fontSize=8.5, leading=11, textColor=GOLD, spaceAfter=2),
    "h2": ParagraphStyle("h2", fontName="Title-B", fontSize=15.5, leading=20, textColor=INK, spaceBefore=10, spaceAfter=5),
    "h3": ParagraphStyle("h3", fontName="Body-B", fontSize=11, leading=15, textColor=INK, spaceBefore=6, spaceAfter=2),
    "lead": ParagraphStyle("lead", fontName="Body-L", fontSize=12.5, leading=18, textColor=INK, spaceAfter=8),
    "body": ParagraphStyle("body", fontName="Body", fontSize=10, leading=14.6, textColor=INK, spaceAfter=5),
    "bullet": ParagraphStyle("bullet", fontName="Body", fontSize=10, leading=14.2, textColor=INK,
                             leftIndent=12, bulletIndent=2, spaceAfter=2.5),
    "small": ParagraphStyle("small", fontName="Body", fontSize=8.6, leading=11.8, textColor=MUTED, spaceAfter=3),
    "cell": ParagraphStyle("cell", fontName="Body", fontSize=8.6, leading=11.4, textColor=INK),
    "cellb": ParagraphStyle("cellb", fontName="Body-B", fontSize=8.6, leading=11.4, textColor=INK),
    "cellh": ParagraphStyle("cellh", fontName="Body-B", fontSize=8.6, leading=11.4, textColor=colors.white),
    "caption": ParagraphStyle("caption", fontName="Body-I", fontSize=8.6, leading=11.5, textColor=MUTED,
                              alignment=TA_LEFT, spaceBefore=3, spaceAfter=10),
    "prompt": ParagraphStyle("prompt", fontName="Body", fontSize=8.4, leading=11.6, textColor=INK,
                             backColor=GOLD_SOFT, borderPadding=(5, 6, 5, 6), spaceAfter=12, spaceBefore=2),
    "status_ok": ParagraphStyle("status_ok", fontName="Body-B", fontSize=8.5, leading=11, textColor=GOOD, spaceAfter=2),
    "status_next": ParagraphStyle("status_next", fontName="Body-B", fontSize=8.5, leading=11, textColor=GOLD, spaceAfter=2),
}

# ---------------------------------------------------------------- Images (à générer)
STYLE = ("photorealistic video game screenshot, third-person camera, cinematic natural lighting, "
         "volumetric atmosphere, highly detailed textures, realistic proportions, no text, no logo, 16:9")

IMAGES = [
    ("01", "img01_couverture.png", "Couverture — le monde d'IMAGINE",
     "Un voyageur en simple tunique, sur une colline à l'aube, découvre le monde : village, forêts, carrière, ruines, montagnes.",
     "Epic key art of a lone traveler in a plain linen tunic standing on a grassy hill at dawn, seen from behind, "
     "overlooking a vast realistic open world: a small medieval village with a market square in a valley, dense pine "
     "forests, a rocky quarry, ancient ruins on a distant ridge and misty mountains, golden hour light, volumetric fog, "
     "cinematic wide shot, photorealistic, 16:9, no text"),
    ("02", "img02_races.png", "Création du personnage — les races",
     "Les 9 races côte à côte, hommes et femmes, en tunique de toile : Humain, Elfe, Nain, Orc, Ferals (Loup, Renard, Ours, Chat), Drakéide.",
     "Character creation lineup for a realistic fantasy survival game: nine adventurers, men and women, all wearing "
     "simple linen tunics, standing side by side on a neutral studio background: a human, a tall slender elf with long "
     "pointed ears, a short stocky bearded dwarf, a muscular green-skinned orc with small tusks, four beastfolk with "
     "animal heads and tails (grey wolf, red fox with a white-tipped tail, brown bear, black cat), and a tall dragonborn "
     "with red scales, horns and a reptilian tail, soft studio lighting, photorealistic, highly detailed, 16:9, no text"),
    ("03", "img03_depart.png", "Le départ — on commence avec rien",
     "Mains vides, le joueur ramasse branches et cailloux à l'orée de la forêt. Interface discrète : vie, faim, soif, endurance.",
     "A player character in a plain linen tunic with empty hands kneeling to pick up branches and small stones at the "
     "edge of a pine forest in the morning, a small village visible in the background, a minimal survival HUD in the "
     "top-left corner with four thin bars (health, hunger, thirst, stamina), " + STYLE),
    ("04", "img04_recolte.png", "Récolter — couper, miner, cueillir",
     "Le joueur abat un grand pin avec une hache en pierre ; copeaux de bois, rayons de soleil dans la forêt.",
     "A player swinging a crude stone axe into the trunk of a tall pine tree in a dense forest, wood chips flying, "
     "sun rays through the canopy, a few logs already on the ground, " + STYLE),
    ("05", "img05_forge.png", "Fabriquer — l'établi et la forge",
     "À la forge du village, le joueur martèle un lingot de fer rougeoyant ; étincelles, établi et outils autour.",
     "Inside a rustic village forge at dusk, a player hammering a glowing red-hot iron ingot on an anvil, sparks flying, "
     "a stone furnace with fire, a wooden workbench with tools and a stone pickaxe nearby, warm firelight, " + STYLE),
    ("06", "img06_construction.png", "Construire — son abri, son camp",
     "Un petit abri en bois en construction : sols, murs, aperçu vert transparent du prochain mur, feu de camp et coffre.",
     "A player building a small wooden shelter at the edge of a forest: wooden floor tiles and wall panels already "
     "placed, a semi-transparent green holographic preview of the next wall being positioned, a stone campfire and a "
     "wooden storage chest nearby, late afternoon light, " + STYLE),
    ("07", "img07_village.png", "Le village et son marché",
     "La place du marché : étals en bois, marchande, puits en pierre, habitants de toutes les races.",
     "A lively small medieval village market square, wooden stalls with fabric awnings, a merchant woman in purple "
     "clothes selling potions, food and tools, a round stone well, timber-framed houses, villagers of different fantasy "
     "races (humans, elves, a dwarf, beastfolk) trading, overcast daylight, " + STYLE),
    ("08", "img08_nuit.png", "Survivre — la nuit tombe",
     "Le joueur fait cuire de la viande au feu de camp ; dans la forêt sombre, des yeux de loups brillent.",
     "Night in the wilderness: a player sitting by a small campfire cooking a piece of meat on a stick, moonlight on a "
     "clearing, glowing eyes of wolves hidden in the dark pine forest behind, tense quiet atmosphere, realistic night "
     "lighting with warm fire glow, " + STYLE),
    ("09", "img09_combat.png", "Explorer — les zones dangereuses",
     "À la lisière, de nuit, le joueur en armure de cuir et épée de fer affronte deux loups gris agressifs.",
     "Combat at the forest edge at night: a player wearing leather armor and holding an iron sword facing two aggressive "
     "grey wolves with bared fangs, one leaping, motion and tension, moonlight and orange firelight, " + STYLE),
    ("10", "img10_fenrir.png", "Légende — Fenrir, le Loup d'Ombre",
     "Un loup gigantesque au pelage sombre aux reflets violets et aux yeux luisants surgit d'une forêt brumeuse face à un guerrier seul.",
     "A gigantic shadow wolf three times the size of a horse, dark fur with purple highlights and glowing violet eyes, "
     "emerging from a misty moonlit pine forest, a lone warrior with a sword facing it, sense of epic scale, legendary "
     "boss encounter, " + STYLE),
    ("11", "img11_gardien.png", "Légende — l'autel oublié et le Gardien de Cristal",
     "Un autel de pierre caché ; trois cristaux en offrande ; un colosse de pierre et de cristal cyan s'éveille derrière.",
     "An ancient forgotten stone altar hidden in a remote rocky valley ringed by standing stones, three glowing ancient "
     "crystals placed on it as an offering, a colossal golem made of dark stone and luminous cyan crystal awakening "
     "behind it, dust falling, dramatic low-angle shot, " + STYLE),
    ("12", "img12_arme_unique.png", "Objet unique au monde",
     "La Lame du Gardien de Cristal : une épée de cristal cyan, unique sur tout le serveur, posée sur un socle.",
     "Close-up showcase of a legendary unique weapon: a sword with a blade of living cyan crystal glowing softly, "
     "resting on an old stone pedestal in a dark ruin, dust particles in a beam of light, golden rim light, "
     "photorealistic, highly detailed, 16:9, no text"),
    ("13", "img13_clans_pvp.png", "Vision — des duels à enjeu",
     "Deux joueurs en duel dans un cercle de pierres près du village, observés par des membres de clans avec bannières.",
     "Two players dueling in a ring of standing stones outside a medieval village, one in leather armor with an iron "
     "sword, the other in a fur cloak with a crystal dagger, a crowd of clan members holding colored banners watching, "
     "sunset light, " + STYLE),
]
# Images fournies en plus (pas de prompt à générer)
IMAGES += [
    ("14", "img14_monde.png", "Un monde vaste à explorer",
     "Forêts, lacs, montagnes, ruines et terres volcaniques au loin.", None),
    ("15", "img15_monstre.png", "Les monstres des ruines",
     "Un guerrier affronte une bête colossale au milieu de ruines.", None),
]
IMG = {i[0]: i for i in IMAGES}


def image_path(num):
    path = os.path.join(IMG_DIR, IMG[num][1])
    return path if os.path.exists(path) else None


def draw_image_slot(c, x, y, w, h, num, dark=False):
    """Image si elle existe dans images/, sinon un cadre qui la décrit."""
    _, file, title, desc, _ = IMG[num]
    path = os.path.join(IMG_DIR, file)
    if os.path.exists(path):
        img = ImageReader(path)
        iw, ih = img.getSize()
        # Remplit le cadre (recadrage centré)
        scale = max(w / iw, h / ih)
        dw, dh = iw * scale, ih * scale
        c.saveState()
        p = c.beginPath(); p.roundRect(x, y, w, h, 6)
        c.clipPath(p, stroke=0, fill=0)
        c.drawImage(img, x + (w - dw) / 2, y + (h - dh) / 2, dw, dh)
        c.restoreState()
        return

    c.saveState()
    c.setFillColor(colors.HexColor("#262931") if dark else PLACE_BG)
    c.setStrokeColor(colors.HexColor("#6B6450") if dark else PLACE_LINE)
    c.setDash(4, 3); c.setLineWidth(1)
    c.roundRect(x, y, w, h, 6, stroke=1, fill=1)
    c.setDash()
    txt = colors.HexColor("#D8CFB8") if dark else MUTED
    cx = x + w / 2
    c.setFillColor(GOLD)
    c.setFont("Body-B", 9)
    c.drawCentredString(cx, y + h / 2 + 26, f"IMAGE {num} — À GÉNÉRER")
    c.setFillColor(colors.white if dark else INK)
    c.setFont("Title-B", 13)
    c.drawCentredString(cx, y + h / 2 + 9, title)
    c.setFillColor(txt)
    c.setFont("Body", 9)
    lines = simpleSplit(desc, "Body", 9, w - 60)
    for i, line in enumerate(lines[:3]):
        c.drawCentredString(cx, y + h / 2 - 9 - i * 12, line)
    c.setFont("Body-I", 7.8)
    c.drawCentredString(cx, y + 12, f"Fichier : docs/pdf/images/{file}   ·   prompt en annexe, image {num}")
    c.restoreState()


class ImageSlot(Flowable):
    def __init__(self, num, ratio=9 / 16, width=None):
        super().__init__()
        self.num, self.ratio, self.fixed_w = num, ratio, width

    def wrap(self, aw, ah):
        self.w = self.fixed_w or aw
        ratio = self.ratio
        path = image_path(self.num)
        if path:  # image fournie : ses proportions, sans dépasser la hauteur prévue (sinon recadrage centré)
            iw, ih = ImageReader(path).getSize()
            ratio = min(ih / iw, self.ratio)
        self.h = self.w * ratio
        return self.w, self.h

    def draw(self):
        draw_image_slot(self.canv, 0, 0, self.w, self.h, self.num)


class Rule(Flowable):
    def __init__(self, width=36, color=GOLD, thickness=2.2):
        super().__init__()
        self.rw, self.color, self.t = width, color, thickness

    def wrap(self, aw, ah):
        return self.rw, self.t + 6

    def draw(self):
        self.canv.setStrokeColor(self.color); self.canv.setLineWidth(self.t)
        self.canv.line(0, 3, self.rw, 3)


# ---------------------------------------------------------------- Aides de mise en page
def P(text, style="body"):
    return Paragraph(text, S[style])


def bullets(items, style="bullet"):
    return [Paragraph(t, S[style], bulletText="•") for t in items]


def section_title(kicker, title):
    return [P(kicker.upper(), "kicker"), P(title, "h1"), Rule(), Spacer(1, 8)]


BANNER = 0.42  # format bandeau (image recadrée) pour les pages à deux images


def figure(num, ratio=9 / 16, caption=None):
    title = IMG[num][2]
    return KeepTogether([ImageSlot(num, ratio), P(caption or title, "caption")])


def status(available, planned=None):
    out = []
    if available:
        out.append(P("DANS LE PROTOTYPE : " + available, "status_ok"))
    if planned:
        out.append(P("PRÉVU : " + planned, "status_next"))
    return out


def table(rows, widths, header=True, zebra=True):
    data = []
    for r, row in enumerate(rows):
        style = "cellh" if header and r == 0 else "cell"
        data.append([c if isinstance(c, Flowable) else Paragraph(str(c), S[style]) for c in row])
    t = Table(data, colWidths=widths, repeatRows=1 if header else 0)
    st = [
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 5), ("RIGHTPADDING", (0, 0), (-1, -1), 5),
        ("TOPPADDING", (0, 0), (-1, -1), 4), ("BOTTOMPADDING", (0, 0), (-1, -1), 4),
        ("LINEBELOW", (0, 0), (-1, -1), 0.4, LINE),
    ]
    if header:
        st.append(("BACKGROUND", (0, 0), (-1, 0), INK))
    if zebra:
        for r in range(1 if header else 0, len(rows)):
            if r % 2 == 0:
                st.append(("BACKGROUND", (0, r), (-1, r), colors.HexColor("#F7F5F0")))
    t.setStyle(TableStyle(st))
    return t


def pros_cons(good, bad):
    g = ", ".join(good)
    b = ", ".join(bad) if bad else "aucun"
    return Paragraph(f'<font color="#2F7A3E">+ {g}</font><br/><font color="#A8432F">− {b}</font>', S["cell"])


# ---------------------------------------------------------------- Pages
def on_cover(c, doc):
    c.saveState()
    c.setFillColor(NIGHT)
    c.rect(0, 0, PAGE_W, PAGE_H, stroke=0, fill=1)
    # Image de couverture : pleine largeur, en haut de la page
    cover = image_path("01")
    if cover:
        iw, ih = ImageReader(cover).getSize()
        img_h = PAGE_W * ih / iw
        c.drawImage(ImageReader(cover), 0, PAGE_H - img_h, PAGE_W, img_h)
        # fondu vers le fond sombre
        steps = 40
        for i in range(steps):
            a = i / steps
            c.setFillColor(NIGHT, alpha=a)
            c.rect(0, PAGE_H - img_h + (steps - i - 1) * (18 * mm / steps), PAGE_W, 18 * mm / steps + 0.5, stroke=0, fill=1)
        top = PAGE_H - img_h
    else:
        img_h = PAGE_H * 0.52
        draw_image_slot(c, MARGIN, PAGE_H - MARGIN - img_h, CONTENT_W, img_h, "01", dark=True)
        top = PAGE_H - MARGIN - img_h
    # Titre
    y = top - 34 * mm
    c.setFillColor(GOLD)
    c.setFont("Body-B", 9.5)
    c.drawString(MARGIN, y + 16 * mm, "DOSSIER DE PRÉSENTATION ET DE CONCEPTION")
    c.setFillColor(colors.white)
    c.setFont("Title-B", 54)
    c.drawString(MARGIN - 2, y, "IMAGINE")
    c.setStrokeColor(GOLD); c.setLineWidth(2.5)
    c.line(MARGIN, y - 8 * mm, MARGIN + 30 * mm, y - 8 * mm)
    c.setFont("Body-L", 15)
    c.setFillColor(colors.HexColor("#E6E0D2"))
    c.drawString(MARGIN, y - 18 * mm, "Un monde ouvert réaliste. Tout le monde commence avec rien.")
    c.setFont("Body", 10.5)
    c.setFillColor(colors.HexColor("#A9A392"))
    c.drawString(MARGIN, y - 26 * mm, "Survie  ·  Récolte et artisanat  ·  Construction  ·  Village et commerce  ·  Légendes uniques  ·  Clans et duels")
    c.setFont("Body", 8.5)
    c.drawString(MARGIN, MARGIN, "Jeu en développement sous Unity (HDRP)  —  les images sont des illustrations d'intention, pas des captures du jeu.")
    c.restoreState()


def on_page(c, doc):
    c.saveState()
    c.setStrokeColor(LINE); c.setLineWidth(0.6)
    c.line(MARGIN, PAGE_H - 12 * mm, PAGE_W - MARGIN, PAGE_H - 12 * mm)
    c.setFont("Title-B", 9); c.setFillColor(INK)
    c.drawString(MARGIN, PAGE_H - 10 * mm, "IMAGINE")
    c.setFont("Body", 8); c.setFillColor(MUTED)
    part = getattr(doc, "part_name", "")
    c.drawRightString(PAGE_W - MARGIN, PAGE_H - 10 * mm, part)
    c.drawRightString(PAGE_W - MARGIN, 10 * mm, str(doc.page))
    c.restoreState()


class PartMarker(Flowable):
    """Change le nom de partie affiché en haut des pages."""
    def __init__(self, name):
        super().__init__(); self.name = name

    def wrap(self, aw, ah):
        return 0, 0

    def draw(self):
        self.canv._doctemplate.part_name = self.name


def build():
    doc = BaseDocTemplate(OUT, pagesize=A4, leftMargin=MARGIN, rightMargin=MARGIN,
                          topMargin=18 * mm, bottomMargin=16 * mm,
                          title="IMAGINE — Dossier de présentation et de conception", author="NevaSolo")
    frame = Frame(MARGIN, 16 * mm, CONTENT_W, PAGE_H - 34 * mm, id="f", leftPadding=0, rightPadding=0,
                  topPadding=0, bottomPadding=0)
    doc.addPageTemplates([
        PageTemplate(id="cover", frames=[frame], onPage=on_cover),
        PageTemplate(id="page", frames=[frame], onPageEnd=on_page),  # en fin de page : le nom de partie est à jour
    ])
    doc.part_name = ""

    st = [NextPageTemplate("page"), PageBreak()]

    # ============================================================ PARTIE 1 : PRÉSENTATION
    st.append(PartMarker("Partie 1 — Présentation"))
    st += section_title("Le concept", "Survivre, apprendre, laisser sa légende")
    st.append(P("IMAGINE est un RPG de survie en monde ouvert, au rendu réaliste. Chaque joueur arrive "
                "<b>sans rien</b> : ni arme, ni outil, ni pouvoir. Il ramasse ses premières branches, taille "
                "une hache de pierre, construit un abri, apprend à survivre à la nuit… et peut un jour affronter "
                "une créature légendaire que personne d'autre ne reverra jamais.", "lead"))
    st.append(P("Les six piliers du jeu", "h2"))
    pillars = [
        ["Pilier", "Ce que vit le joueur"],
        ["<b>Partir de rien</b>", "Pas d'équipement de départ, pas de pouvoir. Tout s'obtient : en récoltant, en fabriquant, en apprenant."],
        ["<b>Survivre</b>", "Faim, soif, endurance, nuits dangereuses. Le monde ne fait pas de cadeau."],
        ["<b>Créer</b>", "Récolter, fabriquer outils et armes, construire son camp, sa maison, sa forge."],
        ["<b>Échanger</b>", "Un village avec son marché : vendre ses ressources, acheter ce qui manque."],
        ["<b>Explorer</b>", "Les zones les plus difficiles d'accès cachent les monstres les plus forts… et les meilleures récompenses."],
        ["<b>Devenir une légende</b>", "Monstres uniques qui ne meurent qu'une fois, armes uniques sur tout le serveur, clans et duels."],
    ]
    st.append(table(pillars, [40 * mm, CONTENT_W - 40 * mm]))
    st.append(Spacer(1, 10))
    st.append(P("Ce qui rend IMAGINE différent", "h2"))
    st += bullets([
        "<b>Une égalité de départ réelle</b> : la race donne un instinct, jamais un avantage décisif. Le joueur se distingue par ce qu'il fait.",
        "<b>Une rareté vraie</b> : un monstre unique vaincu disparaît du monde pour toujours, et son arme n'existe qu'en un exemplaire sur le serveur.",
        "<b>Un enjeu dans les duels</b> : le perdant d'un duel perd son équipement. Chaque combat compte.",
        "<b>Un monde qui réagit</b> : la nuit rend les monstres enragés, les ressources s'épuisent et repoussent.",
    ])
    st.append(Spacer(1, 8))
    st.append(figure("14"))
    st.append(PageBreak())

    # --- Création du personnage
    st += section_title("Pilier 1 — Partir de rien", "Créer son personnage")
    st.append(figure("02"))
    st.append(P("Au premier lancement, le joueur choisit son <b>pseudo</b> (définitif et visible de tous), puis sa "
                "<b>race</b> parmi neuf, puis son <b>apparence</b> : Homme ou Femme, un modèle par défaut comme point "
                "de départ, et tout se personnalise ensuite — peau, fourrure ou écailles, yeux, coiffure, barbe, tenue, "
                "taille, carrure."))
    st.append(P("Chaque race possède un <b>instinct</b> : de petits avantages et défauts naturels. "
                "<b>Aucune race n'a de pouvoir au départ.</b> Le souffle de feu du Drakéide, la rage de l'Orc ou les pièges "
                "du Renard sont des <i>apprentissages de prédilection</i>, à acquérir en jouant."))
    st += status("écran de création complet, 9 races, instincts actifs en jeu, apparence personnalisable.",
                 "système d'apprentissage, changement d'apparence chez un PNJ du village.")
    st.append(PageBreak())

    # --- Survie
    st += section_title("Pilier 2 — Survivre", "Le monde ne fait pas de cadeau")
    st.append(figure("03", BANNER))
    st.append(P("Le joueur commence les mains vides. Il ramasse branches et cailloux, surveille sa <b>faim</b>, sa "
                "<b>soif</b> et son <b>endurance</b>. Courir, sauter et frapper fatiguent ; à bout de souffle, il faut "
                "s'arrêter. Bien nourri et hydraté, il récupère de la vie ; affamé, il en perd."))
    st.append(figure("08", BANNER))
    st.append(P("Toutes les douze minutes, <b>la nuit tombe</b>. Les monstres deviennent enragés : ils voient plus loin, "
                "courent plus vite et frappent plus fort. Un feu de camp, de la viande cuite et un abri font la différence."))
    st += status("faim, soif, endurance, cycle jour/nuit, monstres enragés la nuit, mort et réapparition au village.",
                 "météo, températures, maladies.")
    st.append(PageBreak())

    # --- Récolte, artisanat, construction
    st += section_title("Pilier 3 — Créer", "Récolter, fabriquer, construire")
    st.append(figure("04", BANNER))
    st.append(P("Arbres, rochers et filons se récoltent en frappant. À mains nues, on obtient peu ; avec le bon outil, "
                "beaucoup plus. Certaines ressources exigent un outil d'un certain niveau : le fer demande une pioche, "
                "les cristaux anciens une pioche en fer. Les ressources épuisées repoussent avec le temps."))
    st.append(figure("05", BANNER))
    st.append(P("Les recettes se fabriquent à la main, à l'<b>établi</b>, à la <b>forge</b> ou au <b>feu de camp</b>. "
                "Outils et armes <b>s'usent</b> à chaque coup et finissent par casser : il faut sans cesse produire."))
    st.append(PageBreak())
    st += section_title("Pilier 3 — Créer", "Construire son camp")
    st.append(figure("06"))
    st.append(P("Le mode construction permet de poser sols, murs, feu de camp, établi, forge et coffres, avec un aperçu "
                "qui indique si l'emplacement est libre et si l'on a les ressources."))
    st += status("récolte avec niveaux d'outils, 11 recettes, 4 lieux de fabrication, usure, 6 constructions, coffres.",
                 "plus de matériaux (pierre taillée, métal), toits et portes, démontage, réparation.")
    st.append(PageBreak())

    # --- Village
    st += section_title("Pilier 4 — Échanger", "Le village et son marché")
    st.append(figure("07"))
    st.append(P("Le village est le cœur de la vie sociale. Le joueur y revient après la mort, y boit au puits et commerce "
                "avec la marchande : il vend ses ressources et ses trophées, achète bandages, potions et outils. "
                "Les objets uniques ne se vendent pas."))
    st += status("village, marchande (achat et vente), puits, réapparition au village.",
                 "marché entre joueurs, plusieurs marchands spécialisés, quêtes de village.")
    st.append(PageBreak())

    # --- Combat
    st += section_title("Pilier 5 — Explorer", "Plus c'est loin, plus c'est dangereux")
    st.append(figure("09", BANNER))
    st.append(P("Les loups rôdent à la lisière de la forêt ; au nord, des ruines cachent des cristaux rares gardés par un "
                "<b>Golem ancien</b> de 500 points de vie. L'équipement compte : épée de fer, armure de cuir et potions "
                "sont indispensables pour s'y risquer."))
    st.append(figure("15", BANNER))
    st.append(P("Plus on s'éloigne du village, plus les créatures sont redoutables. Les zones les plus difficiles d'accès "
                "abritent les monstres les plus forts… et les meilleures récompenses."))
    st += status("monstres avec comportement (repos, errance, poursuite, attaque, retour), butin, golem gardien.",
                 "zones de danger croissant : prairie, forêt, montagnes, terres maudites.")
    st.append(PageBreak())

    # --- Légendes
    st += section_title("Pilier 6 — Devenir une légende", "Monstres uniques et objets uniques au monde")
    st.append(figure("10", 0.47))
    st.append(P("Certains monstres n'existent <b>qu'une seule fois</b>. Ils n'apparaissent que lors d'<b>événements uniques</b> "
                "et, une fois vaincus, <b>ne reviennent jamais</b>. <b>Fenrir, le Loup d'Ombre</b> ne rôde que certaines nuits, "
                "à un endroit tiré au hasard ; à l'aube, s'il n'est pas en combat, il s'évanouit."))
    st.append(figure("11", 0.47))
    st.append(P("Un <b>autel oublié</b>, caché loin au sud-ouest, attend une offrande de trois cristaux anciens. "
                "Celui qui la dépose réveille le <b>Gardien de Cristal</b>, 1 400 points de vie."))
    st.append(PageBreak())
    st += section_title("Pilier 6 — Devenir une légende", "Une arme, un seul porteur")
    st.append(figure("12"))
    st.append(P("Chaque légende laisse une <b>arme unique</b> : un seul exemplaire sur tout le serveur, protégé contre la "
                "duplication. Le monde se souvient de qui l'a obtenue en premier et de qui la porte aujourd'hui."))
    st += status("2 monstres uniques, événement de nuit et événement d'offrande, 2 armes uniques, registre du monde.",
                 "nouvelles légendes, annonces à tout le serveur, histoire de chaque arme.")
    st.append(PageBreak())

    # --- Vision
    st += section_title("La vision", "Clans, duels et monde partagé")
    st.append(figure("13"))
    st.append(P("À terme, IMAGINE est un monde <b>multijoueur</b>. Les joueurs forment des <b>clans</b>, bâtissent ensemble, "
                "se disputent les zones riches et s'affrontent en <b>duels</b> : <b>le perdant perd son équipement</b>. "
                "Les armes uniques changent alors de main… et deviennent des trophées convoités."))
    st += bullets([
        "Clans : création, rangs, territoire, bannières, coffres communs.",
        "Duels : défi accepté par les deux joueurs, arène ou terrain libre, équipement en jeu.",
        "Serveur : profils, pseudos uniques et objets uniques gérés par le serveur (anti-triche).",
    ])
    st += status(None, "multijoueur, clans, duels avec perte d'équipement.")
    st.append(PageBreak())

    # ============================================================ PARTIE 2 : CONCEPTION
    st.append(PartMarker("Partie 2 — Conception détaillée"))
    st += section_title("Partie 2", "Conception détaillée")
    st.append(P("Cette partie décrit précisément ce qui existe dans le prototype actuel : règles, chiffres et "
                "équilibrage. Toutes les valeurs se règlent dans le code (fichiers indiqués).", "lead"))

    st.append(P("La boucle de jeu", "h2"))
    loop = [
        ["Étape", "Action", "Récompense"],
        ["1. Ramasser", "Branches et cailloux au sol (E)", "De quoi fabriquer ses premiers outils"],
        ["2. Fabriquer", "Hache et pioche en pierre, à la main", "Récolte beaucoup plus efficace"],
        ["3. Récolter", "Arbres de la forêt, rochers de la carrière", "Bois, pierre, minerai de fer"],
        ["4. Combattre", "Loups à la lisière de la forêt", "Cuir, crocs, viande, or"],
        ["5. Commercer", "Vendre au marché, acheter potions et outils", "Or, consommables"],
        ["6. Progresser", "Forge (lingots) puis établi (épée, pioche en fer, armure)", "Accès aux zones dangereuses"],
        ["7. Construire", "Abri, feu de camp, établi, forge, coffres", "Une base à soi"],
        ["8. Légendes", "Fenrir la nuit, autel du Gardien", "Armes uniques au monde"],
    ]
    st.append(table(loop, [30 * mm, 76 * mm, CONTENT_W - 106 * mm]))

    st.append(P("Commandes", "h2"))
    keys = [
        ["Touche", "Action", "Touche", "Action"],
        ["ZQSD / WASD", "Se déplacer", "Tab ou I", "Inventaire"],
        ["Maj", "Courir", "C", "Fabrication"],
        ["Espace", "Sauter", "B", "Construction (1-9, R, clics)"],
        ["Clic gauche", "Frapper, récolter", "F5 / F9", "Sauvegarder / charger"],
        ["E", "Interagir, ramasser", "H", "Aide"],
    ]
    st.append(table(keys, [28 * mm, 55 * mm, 28 * mm, CONTENT_W - 111 * mm]))
    st.append(PageBreak())

    # --- Races
    st.append(P("Les races et leur instinct", "h2"))
    st.append(P("L'instinct est toujours actif mais reste modeste (10 à 25 %), pour préserver l'équilibre des duels. "
                "Réglages : <i>Character/RaceCatalog.cs</i>.", "small"))
    races = [
        ["Race", "Instinct", "Effets", "Apprentissages de prédilection (plus tard)"],
        ["<b>Humain</b>", "du bâtisseur", pros_cons(["construction −15 %", "achat −10 %", "vente +10 %", "usure −15 %"], []), "Commerce, architecture, diplomatie de clan"],
        ["<b>Elfe</b>", "sylvestre", pros_cons(["bois +25 %", "baies +25 %", "récup. endurance +20 %", "repéré 20 % moins loin"], ["PV −10 %"]), "Arc, herboristerie, discrétion"],
        ["<b>Nain</b>", "de la roche", pros_cons(["pierre et minerai +25 %", "PV +15 %"], ["vitesse −8 %", "saut −15 %"]), "Forge de maître, minage profond, ingénierie"],
        ["<b>Orc</b>", "guerrier", pros_cons(["dégâts arme +15 %", "mains nues +50 %", "PV +10 %"], ["achat +15 %", "faim +15 %"]), "Rage, armes lourdes, intimidation"],
        ["<b>Feral – Loup</b>", "de meute", pros_cons(["course −20 % d'endurance", "endurance max +10 %"], ["PV −5 %"]), "Pistage, hurlement de meute, course d'endurance"],
        ["<b>Feral – Renard</b>", "rusé", pros_cons(["butin +30 %", "repéré 30 % moins loin"], ["PV −15 %"]), "Pièges, crochetage, esquive"],
        ["<b>Feral – Ours</b>", "du colosse", pros_cons(["PV +25 %", "mains nues +60 %", "baies +50 %", "armure naturelle 5 %"], ["vitesse −10 %", "faim +25 %"]), "Charge, résistance au froid, pêche"],
        ["<b>Feral – Chat</b>", "félin", pros_cons(["saut +30 %", "vitesse +8 %", "excellente vision de nuit"], ["PV −15 %", "soif +15 %"]), "Escalade, acrobaties, attaque surprise"],
        ["<b>Drakéide</b>", "draconique", pros_cons(["armure naturelle 8 %", "dégâts subis la nuit −15 %"], ["soif +25 %", "endurance max −10 %"]), "Souffle de feu, cœur de braise, sens des légendes"],
    ]
    st.append(table(races, [27 * mm, 22 * mm, 72 * mm, CONTENT_W - 121 * mm]))
    st.append(Spacer(1, 4))
    st.append(P("Tous les Ferals sont carnivores (viande +30 %, baies −30 %, sauf l'Ours, omnivore) et voient mieux la nuit.", "small"))

    st.append(P("Apparence et pseudo", "h2"))
    st += bullets([
        "<b>Genre</b> : Homme ou Femme. <b>2 modèles par défaut</b> par genre et par race, comme point de départ.",
        "<b>Personnalisation</b> : peau / fourrure / écailles, yeux, coiffure (courts, longs, queue de cheval, rasés), "
        "couleur des cheveux, barbe, tunique, pantalon, taille (±6 %), carrure (±10 %).",
        "<b>Traits de race automatiques</b> : oreilles pointues, défenses, cornes, écailles, museaux, queues, taille et carrure.",
        "<b>Pseudo</b> : 3 à 16 caractères, lettres, chiffres, _ et -. Noms réservés et grossièretés refusés. Définitif.",
        "Le personnage est enregistré à part de la partie (<i>imagine_profile.json</i>).",
    ])
    st.append(PageBreak())

    # --- Survie chiffres
    st.append(P("Survie", "h2"))
    surv = [
        ["Jauge", "Fonctionnement", "Valeurs"],
        ["Faim", "Baisse en continu, plus vite en courant", "0 en environ 20 min"],
        ["Soif", "Baisse en continu, plus vite en courant", "0 en environ 15 min"],
        ["Vie", "Perdue si faim ou soif à 0 ; regagnée si bien nourri et hydraté (≥ 75 %)", "−1 PV/s par jauge vide, +0,5 PV/s"],
        ["Endurance", "Courir, sauter, frapper. Vide = épuisé jusqu'à 25 %", "Course 15/s, saut 10, coup 6"],
        ["Nuit", "Toutes les 12 min. Monstres enragés", "Dégâts ×1,5, vitesse ×1,2, détection ×1,6"],
    ]
    st.append(table(surv, [24 * mm, 86 * mm, CONTENT_W - 110 * mm]))

    st.append(P("Objets, outils et armes", "h2"))
    items = [
        ["Objet", "Type", "Dégâts", "Niveau", "Durabilité", "Fabrication"],
        ["Hache en pierre", "Outil (arbres)", "9", "1", "60 coups", "3 bois, 2 pierres — à la main"],
        ["Pioche en pierre", "Outil (roche)", "8", "1", "60 coups", "3 bois, 3 pierres — à la main"],
        ["Massue en bois", "Arme", "14", "—", "80 coups", "6 bois — à la main"],
        ["Pioche en fer", "Outil (roche)", "14", "2", "200 coups", "3 lingots, 2 bois — établi"],
        ["Épée en fer", "Arme", "28", "—", "220 coups", "3 lingots, 2 bois — établi"],
        ["Armure de cuir", "Armure", "−25 % dégâts", "—", "s'use à chaque coup reçu", "6 cuirs, 2 crocs — établi"],
        ["Lingot de fer", "Ressource", "—", "—", "—", "2 minerais, 1 bois — forge"],
        ["Viande cuite", "Nourriture", "—", "—", "—", "1 viande crue, 1 bois — feu de camp"],
        ["Bandage (×2)", "Soin +20 PV", "—", "—", "—", "1 cuir — à la main"],
        ["Potion de soin", "Soin +60 PV", "—", "—", "—", "au marché"],
        ["Mains nues", "—", "5", "—", "—", "—"],
    ]
    st.append(table(items, [30 * mm, 26 * mm, 20 * mm, 14 * mm, 30 * mm, CONTENT_W - 120 * mm]))

    st.append(P("Constructions", "h2"))
    builds = [
        ["Construction", "Coût", "Rôle"],
        ["Sol en bois", "3 bois", "Base d'un abri"],
        ["Mur en bois", "4 bois", "Protection"],
        ["Feu de camp", "2 bois, 5 pierres", "Lumière, cuisson"],
        ["Établi", "6 bois, 2 pierres", "Outils et armes en fer, armure"],
        ["Forge", "10 pierres, 4 bois", "Lingots de fer"],
        ["Coffre", "8 bois, 2 pierres", "Stockage, enregistré dans la sauvegarde"],
    ]
    st.append(table(builds, [34 * mm, 40 * mm, CONTENT_W - 74 * mm]))
    st.append(PageBreak())

    # --- Monstres
    st.append(P("Monstres", "h2"))
    mons = [
        ["Monstre", "PV", "Dégâts", "Particularités", "Butin"],
        ["Loup", "45", "7", "Lisière de forêt et carrière ; réapparaît", "Cuir, crocs, viande, or"],
        ["Golem ancien", "500", "35", "Garde les ruines du nord et les cristaux", "Lingots de fer, or"],
        ["<b>Fenrir, le Loup d'Ombre</b>", "450", "22", "Unique. Certaines nuits, lieu au hasard. S'évanouit à l'aube", "<b>Croc de Fenrir</b> (unique), 150-200 or, cuir"],
        ["<b>Le Gardien de Cristal</b>", "1 400", "—", "Unique. Réveillé par 3 cristaux anciens déposés sur l'autel oublié", "<b>Lame du Gardien de Cristal</b> (unique)"],
    ]
    st.append(table(mons, [38 * mm, 14 * mm, 16 * mm, 64 * mm, CONTENT_W - 132 * mm]))
    st.append(Spacer(1, 6))
    st.append(P("Comportement : repos → errance → poursuite dès que le joueur est repéré → attaque → retour au point de départ "
                "s'il s'éloigne trop (il se soigne alors). Un monstre frappé riposte même s'il n'avait rien vu.", "small"))

    st.append(P("Règles des objets uniques", "h2"))
    st += bullets([
        "Un seul exemplaire par serveur. Le registre du monde retient le premier à l'avoir obtenu et le porteur actuel.",
        "Protection anti-duplication : une copie illégitime est retirée au chargement.",
        "Les objets uniques ne se vendent pas au marché. Ils pourront changer de main lors des duels.",
        "<b>Croc de Fenrir</b> : dague, 38 dégâts, très rapide. <b>Lame du Gardien de Cristal</b> : épée, 65 dégâts.",
    ])

    st.append(P("Sauvegarde", "h2"))
    st += bullets([
        "<b>Partie</b> (<i>imagine_save.json</i>) : position, vie, faim, soif, inventaire, équipement, heure, constructions, coffres. "
        "Sauvegarde auto toutes les 2 minutes et en quittant ; F5 / F9.",
        "<b>Monde</b> (<i>imagine_world.json</i>) : monstres uniques vaincus, objets uniques et leurs porteurs.",
        "<b>Personnage</b> (<i>imagine_profile.json</i>) : pseudo, race, apparence.",
    ])

    st.append(P("Animations", "h2"))
    st.append(P("Le jeu annonce déjà <b>30 actions</b> animables : ramasser, cueillir, couper, miner, manger, boire, se soigner, "
                "équiper, fabriquer, forger, cuisiner, construire, parler, ouvrir un coffre, déposer une offrande, sauter, "
                "atterrir, se relever ; pour les monstres : rugir, attaquer, apparaître, disparaître ; pour tous : être touché, mourir. "
                "Les vrais clips (Mixamo) se brancheront sans modifier le gameplay."))
    st.append(PageBreak())

    # --- Avancement
    st.append(P("Avancement et feuille de route", "h2"))
    road = [
        ["Étape", "Contenu", "État"],
        ["Phase 1-3", "Déplacement, inventaire, récolte, fabrication, combat, IA, construction, village", '<font color="#2F7A3E"><b>Fait</b></font>'],
        ["Phase 4", "Survie, jour/nuit, coffres, sauvegarde, durabilité", '<font color="#2F7A3E"><b>Fait</b></font>'],
        ["Légendes", "Monstres uniques, événements, armes uniques", '<font color="#2F7A3E"><b>Fait</b></font>'],
        ["Personnage", "Création : pseudo, 9 races, instinct, genre, apparence", '<font color="#2F7A3E"><b>Fait</b></font>'],
        ["Animations", "Structure prête (30 actions) ; clips à importer", '<font color="#B8892A"><b>En cours</b></font>'],
        ["Phase 5", "Monde réaliste : terrain, végétation, vrais modèles, zones de danger", '<font color="#B8892A"><b>En cours</b></font>'],
        ["Apprentissage", "Débloquer les capacités (dont celles de prédilection de chaque race)", "À venir"],
        ["Multijoueur", "Serveur, profils et pseudos uniques, synchronisation", "À venir"],
        ["Clans et PvP", "Clans, territoires, duels avec perte d'équipement", "À venir"],
    ]
    st.append(table(road, [30 * mm, 112 * mm, CONTENT_W - 142 * mm]))
    # ============================================================ ANNEXE : PROMPTS
    # Uniquement s'il reste des images à générer.
    missing = [i for i in IMAGES if i[4] and not image_path(i[0])]
    if missing:
        st.append(PageBreak())
        st.append(PartMarker("Annexe — Prompts des images"))
        st += section_title("Annexe", "Prompts pour générer les images")
        st.append(P(f"Images encore à générer : <b>{len(missing)}</b>. "
                    "Chaque cadre « À GÉNÉRER » de ce document correspond à un prompt ci-dessous. Ils sont en anglais car "
                    "les IA d'images (Midjourney, DALL·E, Leonardo, Stable Diffusion…) les comprennent mieux.", "body"))
        st += bullets([
            "Génère chaque image au format <b>16:9</b> (par exemple 1920 × 1080).",
            "Enregistre-la dans <b>docs/pdf/images/</b> avec le nom de fichier indiqué.",
            "Relance <b>python docs/pdf/build_presentation.py</b> : les images remplacent les cadres automatiquement.",
            "Pour un style cohérent, garde la même IA et les mêmes réglages pour toutes les images.",
            "Sur les pages à deux images, l'image est recadrée en bandeau (le centre est conservé) : garde le sujet au centre.",
        ])
        st.append(Spacer(1, 6))
        for num, file, title, desc, prompt in missing:
            st.append(KeepTogether([
                P(f"Image {num} — {title}", "h3"),
                P(f"<font color='#5E6470'>Fichier : {file}</font>", "small"),
                P(prompt, "prompt"),
            ]))

    doc.build(st)
    print("PDF créé :", OUT)


if __name__ == "__main__":
    os.makedirs(IMG_DIR, exist_ok=True)
    build()
