# 09 — L'interface « Or et cuir »

Les menus d'IMAGINE suivent les maquettes : panneaux de cuir sombre cerclés d'or, titres dans un cartouche doré,
bouton principal en or massif, onglet sélectionné en or. Cette page explique comment c'est fait, où on en est,
et ce qu'il faudra fournir plus tard.

**À quoi ça ressemble** : [IMAGINE_Interface.pdf](IMAGINE_Interface.pdf) — chaque écran redessiné avec les mêmes couleurs, polices,
tailles et ornements que le code (menu principal, pause, options, inventaire, artisanat, création du personnage, et toutes les briques avec leurs états).

> **Charte v3 « Bronze et charbon »** (déc. 2026, d'après la maquette de l'interface) : les couleurs ont changé — panneaux charbon
> (`#12100d` → `#25201a`), cadres bronze / or ancien (`#a87f48`, `#e8c27c`), texte crème (`#ebdfc6`), bouton principal en **plaque de bronze**
> avec texte crème, titres en casse normale (plus de capitales forcées). Les formes (cadres ornés, cartouches, biseaux) décrites ci-dessous
> restent les mêmes. Les valeurs exactes sont dans `ImagineTheme.cs`.

## 1. La charte v2 « Or et cuir »

Elle complète la [charte v1](IMAGINE_Charte_graphique.pdf) : mêmes couleurs de fond et de texte, même or `#FFD54A`,
mais l'or devient aussi un **métal** (cadres, reliefs) et les menus ont des **ornements**.

| Élément | Règle |
|---|---|
| Panneau | Cuir grainé (`#2D261D` → `#14110D`, bords plus sombres) enchâssé dans un **cadre de métal** : bande d'or biseautée, ombre portée sur le monde, ombre intérieure, **coins ciselés** (équerre d'or, losange, perles) et fleuron au milieu du bas |
| Titre de panneau | Cartouche à pointes en relief (ombre portée, reflet sur le haut, cadre d'or), avec des **ailes** dorées de chaque côté ; texte en **capitales espacées**, Cormorant Garamond, `or-pâle` `#FFF0A8`, ombré |
| Bouton principal | **Lingot d'or** (dégradé `#FFF2B0` → `#8A6214`, biseau : reflet en haut, ombre en bas), texte sombre `on-blason` **gravé**, losanges gravés. Il dépasse (ombre portée) ; enfoncé, il touche le fond. Un seul par écran |
| Bouton secondaire | Cuir (dégradé), bord noir, liseré d'or, léger biseau, ombre portée ; au survol ou au focus : texte en or et losanges |
| Onglet actif | Or massif biseauté, en relief, avec un losange ; les autres : texte `encre-douce` sur un filet |
| Case d'objet | **En creux** : ombre intérieure et biseau inversé (sombre en haut, reflet en bas) |
| Ligne de réglage | Libellé à gauche, valeur en `or-pâle` à droite ; au survol ou au focus : voile d'or qui s'éteint vers la droite |
| Séparateur | Filet `or-ancien` avec un losange au milieu |
| Focus (clavier, manette) | Contour plein de 2 px en `or` |
| Polices | Titres : Cormorant Garamond SemiBold, en capitales ; interface : Alegreya Sans (Regular, Medium, Bold) |
| Fond des menus | Le monde, assombri (bas de l'écran, vignette), ou une image peinte si elle existe |
| Le relief | Lumière en haut à gauche, partout : reflet clair sur les bords haut et gauche, ombre sur les bords bas et droit |

## 2. Comment c'est fait

- **UI Toolkit** (intégré à Unity 6). Le gestionnaire `ImagineUI` crée tout seul son `UIDocument` et ses `PanelSettings` au lancement : **aucun asset** à préparer. Mise à l'échelle sur 1920 × 1080.
- **Tout est dessiné par le code** : les dégradés (or, cuir) et le grain du cuir sont des textures fabriquées au lancement ; les cadres, biseaux, ombres, coins ciselés et losanges sont tracés (`Painter2D`). Le jour où le kit d'images arrive, il remplacera ces textures sans rien changer d'autre.
- Les polices sont dans `Assets/_IMAGINE/Resources/UI/Fonts/` (licence OFL : libres, redistribuables).
- La **logique du jeu ne bouge pas** : les écrans appellent les systèmes existants (sauvegarde, création du personnage, inventaire...).

| Script | Rôle |
|---|---|
| `UI/Toolkit/ImagineTheme.cs` | La charte en code : couleurs, espacements, polices, textures fabriquées, raccourcis de mise en page |
| `UI/Toolkit/ImagineElements.cs` | Les briques : `OrnatePanel`, `TitleBanner`, `OrnamentLine`, `ImagineButton`, `OptionSelector`, `ImagineSlider`, `ImagineToggle`, `InfoRow`, `VerticalTabs` |
| `UI/Toolkit/ImagineUI.cs` | Le gestionnaire : la **pile d'écrans**, la pause, la souris, Échap. `UIScreen` : la base d'un écran |
| `UI/Toolkit/Screens/MainMenuScreen.cs` | Le menu principal |
| `UI/Toolkit/Screens/PauseScreen.cs` | Le menu pause |
| `UI/Toolkit/Screens/OptionsScreen.cs` | Les options |
| `UI/Toolkit/Screens/InventoryScreen.cs` | L'inventaire |
| `UI/Toolkit/Screens/CraftingScreen.cs` | L'artisanat |
| `UI/Toolkit/Screens/CharacterCreationScreen.cs` | La création du personnage (et « Personnaliser ») : étapes, médaillons des races, fiche, apparence |
| `Character/CharacterCreator.cs` | Le contrôleur de la création : l'état (étape, race, apparence), le personnage 3D et sa caméra ; plus d'IMGUI |
| `UI/Toolkit/ItemIcon.cs` | Les icônes d'objets (pictogrammes dessinés, ou image peinte si elle existe) |
| `UI/Toolkit/ItemSlotView.cs` | La case d'objet, et les textes d'un objet (catégorie, effets, verbe « Équiper », « Boire »...) |
| `UI/Toolkit/HudView.cs` | Le HUD en jeu : portrait et barres (haut gauche), minimap qui tourne avec la caméra et objectif (haut droite), faim / soif / endurance et messages (bas gauche), barre rapide 1-8 (bas), barre de construction |
| `UI/Toolkit/WorldMap.cs` | La carte du monde : texture fabriquée depuis le terrain (herbe, forêts, eau, toits) et les lieux enregistrés par `TestSceneBuilder` |
| `UI/Toolkit/Screens/MarketScreen.cs` | Le marché (portrait du marchand, Objet / Prix / Stock, Acheter / Vendre) |
| `UI/Toolkit/Screens/BuildScreen.cs` | La construction (B) : bâtiments, aperçu, matériaux, Construire |
| `UI/Toolkit/Screens/WorldMapScreen.cs` | La carte du monde (M) : lieux, rose des vents, légende |
| `UI/Toolkit/Screens/ServiceScreen.cs` | La base des écrans de métier : portrait du PNJ, réserves, onglets, lignes « icône / texte / bouton », message du jeu ; se redessine chaque seconde, se ferme si on s'éloigne ou si le PNJ ferme |
| `UI/Toolkit/Screens/VillageScreens.cs` | Forge, Auberge, Herboristerie, Camp des chasseurs, Livre de l'Ancien (même logique que les anciens panneaux IMGUI) |
| `UI/Toolkit/Screens/ChestScreen.cs` | Le coffre (deux grilles, un clic fait passer la case de l'autre côté) et l'écran de mort |
| `Core/GameSettings.cs` | Les réglages, gardés sur le PC (PlayerPrefs) et appliqués au lancement |

### Le comportement

- **Au lancement** : le menu principal, posé sur le monde (le joueur, de dos, face à la vallée). Le jeu est en pause.
  - **Jouer** : sans personnage, ouvre la création ; sinon, reprend la partie (chargée au lancement).
  - **Personnaliser** : l'écran de création, pré-rempli avec le personnage actuel (race, apparence ; le pseudo reste définitif), avec « Annuler » ; puis retour au menu.
  - **Charger** : reprend la dernière sauvegarde (grisé s'il n'y en a pas).
  - **Options**, **Quitter** (la partie est sauvegardée avant).
- **En jeu, Échap** (si aucun panneau n'est ouvert) : le **menu pause** — Reprendre, Inventaire, Sauvegarder, Options, Quitter au menu principal (sauvegarde d'abord).
- **Options** : Graphismes (qualité, résolution, mode d'affichage, synchronisation verticale, flou de mouvement, luminosité), Audio (volume général), Gameplay (sensibilité et axe de la souris, champ de vision, sauvegarde automatique, pensées des PNJ), Commandes (la liste des touches). Tout s'applique tout de suite, sauf la résolution et le mode d'affichage (« Appliquer »). « Par défaut » remet tout comme au départ.
- Tant qu'un écran est ouvert : jeu en pause, souris libre, HUD caché, pas de sauvegarde automatique.
- **Clavier et manette** : flèches pour se déplacer, Entrée pour valider, flèches gauche / droite pour changer une valeur, Échap pour revenir.
- **Inventaire** (Tab ou I) : à gauche l'équipement (main, armure) et l'état du personnage (vie, faim, soif, dégâts, armure) ; au centre la grille et ses filtres (Tous, Équipement, Consommables, Ressources, Divers), avec la place restante ; à droite la fiche de l'objet (icône, catégorie, description, effets, usure, histoire d'un objet unique) et ses boutons (Équiper / Ranger, Manger / Boire / Utiliser, Jeter au sol). Clic : choisir ; double-clic ou Entrée : utiliser. L'or est en haut à droite.
- **Artisanat** (C, ou `[E]` sur un établi, une forge, un feu de camp) : catégories (Tout, Outils, Armes, Armures, Consommables, Ressources), liste des recettes (« Prêt à fabriquer » + losange d'or si tout est réuni), fiche (objet, effets, lieu requis et s'il est à portée, matériaux possédés / requis en vert ou orange, « Fabriquer »). Les recettes pas encore apprises sont grisées, avec qui les enseigne (Ysolde ou Rurik).
- L'inventaire et l'artisanat **ne mettent pas le jeu en pause** (c'est un jeu de survie) : le joueur ne bouge plus, mais le monde continue. C dans l'inventaire passe à l'artisanat, Tab ou I dans l'artisanat revient à l'inventaire.
- **Icônes d'objets** : un pictogramme dessiné par le code pour chaque forme d'objet (bûche, pierre, minerai, lingot, peau, croc, cristal, pièces, potion, bandage, baies, viande, gourde, hache, pioche, épée, dague, massue, armure, plante, arc, flèches), dans la couleur de l'objet ; un halo et une étoile pour les objets uniques. Une image `Resources/UI/Icons/<id de l'objet>.png` (ex. `bois.png`) remplace le pictogramme.
- **Création du personnage** : trois étapes, rappelées sous le titre (1 Pseudo › 2 Race › 3 Apparence ; en « Personnaliser », le pseudo est sauté). Le personnage, en 3D, est au centre et tourne tout seul ; on le fait pivoter en le **glissant à la souris** ou en maintenant ‹ ›, « Arrêter » / « Tourner ». En bas : « Retour » (ou « Annuler » en Personnaliser), le résumé (race, instinct) et le bouton d'or « Suivant », puis « Entrer dans le monde » (ou « Enregistrer »). Échap revient à l'étape précédente.
  - **Pseudo** : le champ (taper, Retour arrière, Entrée), l'erreur s'il est invalide, « Pseudo au hasard » ; à droite, « Ce qui t'attend ».
  - **Race** : à gauche, une ligne par race avec son **médaillon** (un buste dessiné : peau, cheveux, oreilles pointues, barbe, défenses, museau, cornes) ; les Ferals choisissent leur animal totem. À droite, la fiche : histoire, instinct et ses effets (+ en vert, − en orange), apprentissages de prédilection. Une image `Resources/UI/Races/<id de la race>.png` (ex. `elfe.png`) remplace le médaillon dessiné.
  - **Apparence** (maquette) : à gauche, la grille des races reste visible ; à droite le panneau **Personnalisation** — Sexe, Modèle, Peau / Fourrure, Coiffure et sa couleur, Barbe, Yeux, Taille, Carrure, Tunique, Pantalon, « Annuler les retouches », et l'instinct de la race. Le bouton d'or devient « Valider ».
- Pour tester sans le menu : décoche **Show Main Menu** sur l'objet *TestSceneBuilder*.

### Créer un nouvel écran

1. Une classe qui hérite de `UIScreen` ; construis son contenu dans `Build()` avec les briques (un `OrnatePanel`, un `TitleBanner`, des `ImagineButton`...). Mets l'élément à focaliser dans `FirstFocus`.
2. Ouvre-le avec `ImagineUI.Instance.Push(new MonEcran())` ; `Pop()` le ferme, `CloseAll()` rend la main au jeu.

## 3. Où on en est

| Écran des maquettes | État |
|---|---|
| Menu principal, pause, options | ☑ Étape 1 (UI Toolkit) |
| Inventaire, artisanat, icônes d'objets | ☑ Étape 2 |
| Coffre (même grille que l'inventaire), écran de mort | ☑ |
| HUD en jeu (portrait, barres, minimap, objectif, barre rapide) | ☑ |
| Marché, construction | ☑ |
| Création du personnage (portraits des races, aperçu 3D) | ☑ Étape 3 |
| Rendu « en relief » (cuir, biseaux, ombres, coins ciselés) sur tous les écrans | ☑ Étape 3 |
| Panneaux des PNJ (forge, auberge, herboristerie, camp), Livre d'Aldric | ☑ |
| Écran de duel « VS » | ☐ |
| Carte du monde | ☑ (M) — quêtes : objectifs simples « Premiers pas » dans le HUD |

## 4. Ce qu'il faudra fournir (au moment venu)

| Quand | Quoi | Où le mettre |
|---|---|---|
| ☑ Fait | L'image du menu principal (ta 3ᵉ maquette, sans les boutons ni le titre), en PNG ou JPG, 1920 × 1080 ou plus | `Assets/_IMAGINE/Resources/UI/Backgrounds/MenuPrincipal.png` — elle remplace le monde en fond, rien d'autre à faire |
| Quand tu veux (facultatif) | Des **portraits de races** (PNG carré, 256 × 256, le visage centré : il est découpé en rond), nommés d'après l'id de la race : `humain.png`, `elfe.png`, `nain.png`, `orc.png`, `drakeide.png`, et un par animal totem des Ferals (`feral_loup.png`, `feral_renard.png`, `feral_ours.png`, `feral_chat.png`). Chacun remplace son médaillon dessiné | `Assets/_IMAGINE/Resources/UI/Races/` |
| Quand tu veux (facultatif) | Des **icônes peintes** (PNG carré, 256 × 256, fond transparent), nommées d'après l'id de l'objet : `bois.png`, `hache_pierre.png`... Chacune remplace son pictogramme | `Assets/_IMAGINE/Resources/UI/Icons/` |
| Plus tard | Le **kit d'images** des cadres ornés (cadre de panneau, cartouche, boutons, onglet, case d'objet...) : la liste exacte, avec tailles et découpes, sera donnée à ce moment-là | `Assets/_IMAGINE/Resources/UI/Frames/` |
| Plus tard | Le logo IMAGINE doré (PNG transparent) | `Assets/_IMAGINE/Resources/UI/Logo.png` |
