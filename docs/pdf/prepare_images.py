# -*- coding: utf-8 -*-
"""
Découpe les planches fournies (images/sources/) en images individuelles pour le PDF.

Chaque entrée : fichier de sortie -> (planche source, (gauche, haut, droite, bas)) en pixels.
Relancer après avoir changé une planche, puis : python docs/pdf/build_presentation.py
"""
import os
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "images", "sources")
OUT = os.path.join(HERE, "images")

CROPS = {
    # Couverture : image entière
    "img01_couverture.png":   ("planche1_couverture.png", None),
    # Races en pied, sur la colline (titre de la planche retiré)
    "img02_races.png":        ("planche5.png", (862, 62, 1672, 384)),
    # Premiers pas : quête « Ramasser du bois », interface, barre d'objets
    "img03_depart.png":       ("planche2.png", (1019, 391, 1672, 658)),
    # Récolte : coup de hache, « + Bois x3 », jauges vie / faim / soif / endurance
    "img04_recolte.png":      ("planche5.png", (0, 389, 775, 638)),
    # Construction : maison et grille de placement
    "img06_construction.png": ("planche3.png", (1146, 403, 1672, 641)),
    # Village : moulin, marché, pont
    "img07_village.png":      ("planche5.png", (779, 389, 1672, 640)),
    # Exploration : zone dangereuse, cristaux violets
    "img09_combat.png":       ("planche4.png", (1128, 655, 1672, 941)),
    # Duels : arène, avertissement de perte d'équipement
    "img13_clans_pvp.png":    ("planche3.png", (1146, 646, 1672, 941)),
    # Forge : intérieur, lingot rougeoyant sur l'enclume
    "img05_forge.png":        ("forge.jpg", None),
    "img12_arme_unique.png":  ("arme_unique.png", None),
    # Nuit : feu de camp, yeux des loups dans la forêt
    "img08_nuit.png":         ("planche7.png", (838, 0, 1672, 468)),
    # Fenrir, le Loup d'Ombre
    "img10_fenrir.png":       ("planche6.png", (0, 473, 833, 941)),
    # Autel oublié et Gardien de Cristal
    "img11_gardien.png":      ("planche7.png", (838, 473, 1672, 941)),
    # Images supplémentaires
    "img14_monde.png":        ("planche5.png", (0, 686, 912, 896)),
    "img15_monstre.png":      ("planche5.png", (916, 686, 1672, 941)),
}


def main():
    for out, (src, box) in CROPS.items():
        img = Image.open(os.path.join(SRC, src)).convert("RGB")
        if box:
            img = img.crop(box)
        img.save(os.path.join(OUT, out))
        print(f"{out:24s} {img.size[0]}x{img.size[1]}  <- {src}")


if __name__ == "__main__":
    main()
