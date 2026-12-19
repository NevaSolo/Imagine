# Maquettes d'interface

Les images de ce dossier (PNG ou JPG) s'affichent en transparence par-dessus le jeu avec **F12**
(dans l'éditeur et les builds de développement), suivies de celles de `docs/pdf/images/`.

- **F12** : maquette suivante, puis plus de maquette
- **Maj+F12** : opacité 25 / 50 / 75 / 100 %
- **Ctrl+F12** : recharge le skin d'interface (`Assets/_IMAGINE/Resources/UI/Skin/`) et la liste des maquettes

Idéalement en 1920×1080 et une fenêtre de jeu au même rapport (16:9) : l'image est ajustée à l'écran sans être déformée.

## Le skin tiré de la maquette

`make_skin.py` reconstruit les images 9-slice de `Assets/_IMAGINE/Resources/UI/Skin/` à partir de `interface_imagine.png`
(boutons du menu principal, bandeau « Création du personnage », cadre « Humain », cases de l'inventaire) :

    python docs/maquettes/make_skin.py docs/maquettes/interface_imagine.png Assets/_IMAGINE/Resources/UI/Skin <dossier d'aperçu>

Les coordonnées des zones prélevées sont dans le script. Une maquette plus grande (2× ou 4×) donnerait des bords plus nets.
