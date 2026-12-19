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

## Icônes et séparateur (make_icons.py)

`python -I make_icons.py interface_imagine.png ../../Assets/_IMAGINE/Resources/UI/Skin apercu.png`

- Découpées dans la maquette : `icon_hunger`, `icon_thirst`, `icon_stamina` (pastilles du HUD), `icon_coin` (or du HUD et du marché),
  `map_you`, `map_village`, `map_dungeon`, `map_danger`, `map_monster` (carte du monde, légende et mini-carte).
- `build_structure`, `build_defense`, `build_decoration`, `build_special` : onglets de la construction.
- Redessinés avec l'or de la maquette (trop pâles pour être découpés) : `separator` (filet étiré sur la largeur) et `separator_gem` (losange au centre).
- Les icônes de la carte sont minuscules dans la maquette (16 px) : pour plus de netteté, remplacer les PNG par des versions peintes en grand, même nom.

## Cadres des portraits de race (make_frames.py)

`python -I make_frames.py interface_imagine.png ../../Assets/_IMAGINE/Resources/UI/Skin apercu.png`

`portrait_frame`, `portrait_frame_hover`, `portrait_frame_selected` : le cadre de bronze (or pour la race choisie) des cases
« Choisissez votre race », centre transparent, posé par-dessus les portraits en 9-slice.

## Carte du monde (make_map.py)

`python -I make_map.py interface_imagine.png ../../Assets/_IMAGINE/Resources/UI/Skin apercu.png`

`map_frame` : le cadre de bois sombre aux coins dorés (coin de la maquette en miroir, centre transparent, 9-slice) ;
`compass` : la rose des vents (le métal clair détaché du parchemin, le N compris).
