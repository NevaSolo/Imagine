# 08 — Modèles 3D et animations à trouver

Liste de travail pour remplacer les formes simples par de vrais modèles et de vraies animations.
Coche chaque ligne (☐ → ☑) quand le modèle ou le clip est importé et branché.

Toutes les valeurs (taille, carrure, vie, caractère, vitesse) viennent de la scène de test (`World/TestSceneBuilder.cs`).
Les tailles se calculent sur une base de **1,75 m** pour un humain adulte.
Pour brancher un modèle ou un clip, voir [05_ANIMATIONS.md](05_ANIMATIONS.md).

---

## 1. Les PNJ humanoïdes

| | PNJ | Rôle | Race, sexe | Taille | Carrure | Apparence | Caractère | Vie |
|---|---|---|---|---|---|---|---|---|
| ☐ | **Elva** | Marchande | Humaine, F | 1,75 m | normale | robe, queue de cheval | bavarde, généreuse, un peu peureuse | 60 |
| ☐ | **Borin** | Armurier | Nain, H | ~1,47 m | très large (×1,2) | barbe, tenue de cuir brun | solitaire, avare, courageux | 90 |
| ☐ | **Tora** | Forgeronne | Humaine, F | 1,75 m | bras costauds (×1,1) | queue de cheval, tablier de forge | taiseuse, honnête, très courageuse | 100 |
| ☐ | **Gaspard** | Aubergiste | Humain, H | 1,75 m | bedonnant (×1,2) | cheveux courts, barbe, tablier | très bavard, généreux, peureux | 70 |
| ☐ | **Ysolde** | Herboriste | Elfe, F | ~1,87 m | élancée (×0,92) | oreilles pointues, cheveux longs, robe verte | calme, honnête, plutôt courageuse | 55 |
| ☐ | **Rurik** | Chasseur | Orc, H | ~1,89 m | très large (×1,2) | peau verte, défenses, queue de cheval, cuir et vert forêt | bourru mais juste, très courageux | 110 |
| ☐ | **Aldric** | Ancien | Humain, H | ~1,66 m | voûté, mince | cheveux et barbe blancs, longue robe grise | sage, très bavard, peureux, lent | 45 |
| ☐ | **Hugo** | Fermier | Humain, H | 1,75 m | trapu (×1,08) | barbe, chemise de lin, pantalon brun | travailleur, assez bavard, peureux | 60 |
| ☐ | **Brann** | Bûcheron | Humain, H | ~1,86 m | massif (×1,18) | barbe brune, chemise rouge (carreaux) | taiseux, très courageux | 85 |
| ☐ | **Maëlle** | Lavandière | Humaine, F | 1,75 m | normale | robe bleue, cheveux roux en queue de cheval | très bavarde (la commère) | 55 |
| ☐ | **Pip** | Enfant | Humain, garçon | ~1,08 m | menu | cheveux courts roux, habits ocre | bavard, peureux | 30 |
| ☐ | **Lune** | Enfant | Humaine, fille | ~1,08 m | menue | cheveux longs roux, robe mauve | bavarde, peureuse | 30 |

### Accessoires

À modéliser à part, puis à placer dans la main (comme la canne d'Aldric aujourd'hui).

| | PNJ | Accessoires |
|---|---|---|
| ☐ | Aldric | canne |
| ☐ | Rurik | arc de chasse et carquois |
| ☐ | Tora | marteau de forge et pinces (pas encore dans le jeu) |
| ☐ | Brann | hache et fagot de bois |
| ☐ | Hugo | panier, houe et seau |
| ☐ | Maëlle | seau ou panier à linge |
| ☐ | Pip et Lune | bâton (pour les duels pour rire) |

### Races jouables

Même squelette que les PNJ. Il faut une version homme et une version femme pour chacune.

- ☐ Humain
- ☐ Elfe
- ☐ Nain
- ☐ Orc
- ☐ Drakéide
- ☐ Féraux : loup, renard, ours, chat

---

## 2. Les animaux et monstres

| | Créature | Taille | Vie | Dégâts | Allure |
|---|---|---|---|---|---|
| ☐ | **Loup** | ~0,9 m au garrot | 45 | 7 | gris, yeux rouges |
| ☐ | **Loup des rochers** (carrière) | idem | 45 | 7 + poison | variante du loup |
| ☐ | **Fenrir, le Loup d'Ombre** (unique, la nuit) | très grand | 450 | 22 | noir et violet, presque aussi rapide qu'un joueur (6,8 m/s) |
| ☐ | **Golem ancien** (ruines) | ~3 m | 500 | 35 | pierre grise, cristaux turquoise |
| ☐ | **Gardien de Cristal** (unique) | très grand | 1 400 | 45 | pierre et cristal, lent (3,6 m/s) |
| ☐ | **Sanglier** | ~0,9 m au garrot | 70 | 10 | brun-noir, crinière, défenses blanches |
| ☐ | **Grondefer, le Roi Sanglier** (unique) | ~1,7 m au garrot | 1 100 | 30 | sanglier géant presque noir, énormes défenses |
| ☐ | **Ours** | ~1,3 m au garrot, ~2,4 m dressé | 260 | 24 | brun, bosse sur le dos, petites oreilles rondes |
| ☐ | **Araignée géante** | ~1,8 m d'envergure | 55 | 9 + poison | brun-noir, marque rouge sur l'abdomen, yeux rouges |
| ☐ | **Petite araignée** (appelée par la Reine) | ~1 m d'envergure | 18 | 4 | idem, plus petite |
| ☐ | **La Reine Tisseuse** (unique) | ~4 m d'envergure | 900 | 26 + poison | araignée géante, plus sombre |
| ☐ | **Gobelin pillard** (humanoïde) | ~1,2 m | 35 | 6 | peau verte, oreilles pointues, crâne rasé, gourdin |
| ☐ | **Squelette gardien** (humanoïde) | 1,75 m | 40 | 9 | os jaunis, yeux turquoise, vieille lame |
| ☐ | **Cerf** | 1,6 m | 60 | 0 | brun, bois de cerf, fuit à 8,5 m/s |
| ☐ | **Lièvre** | 0,45 m | 12 | 0 | brun clair, fuit à 7,5 m/s |
| ☐ | **Croc**, le chien | ~0,7 m | protégé | 0 | brun, oreilles dressées |
| ☐ | **Poules** (5) | ~0,4 m | 20 (emportées par un loup sous 30 %) | 0 | blanches, rousses, noires |
| ☐ | **Coq** | ~0,5 m | 20 | 0 | roux, grande crête rouge, queue vert sombre |
| ☐ | **Brune**, la vache | ~1,4 m | 120 (protégée) | 0 | brune tachée de blanc, petites cornes |
| ☐ | **Pâquerette**, l'ânesse + sa **charrette** | ~1,2 m (oreilles : 1,6 m) | 80 | 0 | grise, ventre et museau clairs ; charrette à deux roues chargée |
| ☐ | **Mistigri**, le chat | ~0,35 m | 20 (protégé) | 0 | gris foncé, rayé |
| ☐ | **Oiseaux** d'Aldric (4) | ~0,2 m | — | 0 | gris, ronds, bec jaune (moineaux, pigeons) |

---

## 3. Les animations à chercher

Les mots-clés sont à taper dans la recherche **Mixamo** (gratuit, humanoïdes uniquement).
Ce sont des termes de recherche : le nom exact du clip peut varier un peu.
Chaque clip se branche sur le Trigger du même nom (voir [05_ANIMATIONS.md](05_ANIMATIONS.md), partie 2).

### Priorité 1 : le minimum pour que tout bouge

- ☐ **Déplacements** : *Breathing Idle*, *Walking*, *Running*, *Sprint*, *Jump*, *Falling Idle*, *Landing*
- ☐ **Variantes de marche** : *Female Walk*, *Old Man Walk* et *Old Man Idle* (Aldric), *Injured Walk* (PNJ blessé), *Drunk Walking* (soirées à l'auberge)
- ☐ **Combat** : *Sword Slash*, *Punching*, *Axe Attack* (massue, hache), *Stab* (dague), *Hit Reaction*, *Dying*, *Standing Up* (réapparition)
- ☐ **Récolte** : *Picking Up*, *Gathering Objects*, *Mining*, *Chopping* (arbre)

### Priorité 2 : la vie du village

- ☐ **Conversation** : *Talking*, *Waving*, *Pointing*, *Agreeing*, *Arguing*, *Laughing*
- ☐ **Assis, couché** : *Sitting Idle*, *Sitting Talking*, *Sitting Drinking*, *Sleeping*, *Lying Down*, *Getting Up*
- ☐ **Manger, boire** : *Eating*, *Drinking*
- ☐ **Émotions** : *Cheering*, *Clapping*, *Victory*, *Defeated* (abandon d'un duel), *Bow* ou *Salute* (saluer avant un duel), *Nervously Look Around*, *Terrified* (cloche, fuite), *Yelling* (appel à l'aide, cri au voleur)
- ☐ **Idles variés** (le plus important pour un village vivant) : *Looking Around*, *Arms Crossed*, *Leaning*, *Bored*, *Thinking*. Il en faut 2 ou 3 par PNJ pour éviter l'effet « mannequin ».

### Priorité 3 : les métiers

| | Métier | Mots-clés |
|---|---|---|
| ☐ | Marchands | *Counting*, *Box Lifting* (installer l'étal, charger la charrette), *Pushing Cart* |
| ☐ | Forge (Tora) | *Hammering*, *Kneeling* (trempe) |
| ☐ | Auberge (Gaspard) | *Wiping*, *Sweeping*, *Serving*, *Pouring* |
| ☐ | Herboriste (Ysolde) | *Gathering*, *Kneeling*, *Stirring*, *Grinding* |
| ☐ | Chasse (Rurik) | *Standing Draw Arrow*, *Standing Aim*, *Kneeling Idle* (pister, dépecer) |
| ☐ | Ancien (Aldric) | *Writing*, *Reading*, *Telling a Story* (grands gestes), *Praying* (bénir), *Pulling Rope* (cloche) |
| ☐ | Fermier (Hugo) | *Digging* (houe), *Throwing* (semer, nourrir les poules), *Harvesting*, *Kneeling* (traire) |
| ☐ | Avec les animaux (tous) | *Petting* (caresser), *Picking Up* (ramasser les œufs) |
| ☐ | Bûcheron (Brann) | *Chopping Wood*, *Box Carry* (fagot) |
| ☐ | Lavandière (Maëlle) | *Scrubbing* (lessive), *Reaching* (étendre le linge), *Carrying Bucket* |
| ☐ | Enfants | *Happy Idle*, *Jumping*, *Run Forward* (jouer à chat), *Sword Play* (duel pour rire) |

### Animaux et monstres (pas sur Mixamo)

Mixamo ne fait **que des humanoïdes**. Pour les quadrupèdes, il faut un pack de modèles **déjà animés** :
Unity Asset Store, Sketchfab, Quaternius (CC0), etc.

| | Créature | Animations à chercher |
|---|---|---|
| ☐ | **Loup, Fenrir** | idle, marche, course, se ramasser, **bond**, attaque (morsure), hurlement, fuite, coup reçu, mort |
| ☐ | **Golem, Gardien** | idle lourd, marche lourde, **bras levés**, coup de poing au sol, rugissement, coup reçu, mort (effondrement) |
| ◐ | **Sanglier, Grondefer** (Quaternius *Pig* teinté : idle seulement) | idle, fouiller le sol, marche, course, **gratter le sol**, **charge**, **sonné**, coup de boutoir, mort |
| ☐ | **Ours** | idle, marche, course, **se dresser et grogner**, coup de patte, **coup au sol**, mort |
| ◐ | **Araignées, Reine** (Quaternius *Spider* : idle, marche, attaque, mort) | idle, marche, course, **cracher une toile**, **grimper / retomber**, morsure, mort |
| ☐ | **Gobelins** (Mixamo) | *Goblin Idle* / *Sneaking*, *Run*, *Club Attack*, *Running Away* (fuite), *Dying* |
| ☐ | **Squelettes** (Mixamo) | *Zombie Walk*, *Zombie Attack*, *Zombie Stand Up* (sortir du sol, se relever), *Dying* |
| ☐ | **Cerf, lièvre** | idle, brouter, marche, fuite (galop ou bonds), mort |
| ◐ | **Chien** (Quaternius *Pug* : idle seulement) | idle, marche, course, assis, couché, aboyer, remuer la queue |
| ☐ | **Poules, coq** | idle, picorer, marche, course affolée ; le coq : chanter |
| ◐ | **Vache, âne** (Quaternius *Cow*, *Horse* : idle, marche, course, mort) | idle, brouter, marche, trot, couché ; l'âne : tirer la charrette |
| ☐ | **Chat** | idle, marche, course, bondir, s'étirer, dormir en boule, ronronner |
| ☐ | **Oiseaux** | picorer, sautiller, s'envoler |

◐ = un vrai modèle est branché, il manque encore des animations. Sans modèle, la créature garde ses formes simples.

### Packs Quaternius branchés (animaux, bêtes, village)

Rangés dans `Assets/_IMAGINE/Art/Quaternius/` (`FarmAnimals/`, `Enemies/`, `Village/`), ignorés par git.
Menu **IMAGINE > 6. Relier les animaux, les ennemis et le village** : remplit
`Resources/WorldModelLibrary.asset` et passe les animaux en animation *Legacy*.

- **Créatures** : `WorldModelLibrary.TryReplaceCreature` range les formes simples (désactivées) et pose le modèle,
  mis à la bonne taille. `CreatureClipAnimator` choisit le clip : repos, marche ou course selon la vitesse,
  attaque à chaque coup de `MonsterAI`, mort. Sans clip de marche (cochon, carlin), le modèle sautille.
- **Maisons** : `WorldModelLibrary.TryBuildHouse` monte une maison de 6 × 4 m (murs, coins, porte, toit, pignons,
  cheminée) ; les formes simples ne gardent que leurs collisions.
- Toujours en formes simples : loup, cerf, lièvre, ours, golem, poules, chat, auberge, étable.

---

## 4. Conseils pour choisir les modèles

- **Squelette** : importe en `Rig > Humanoid`. Une seule bibliothèque d'animations sert alors à tous les PNJ et à toutes les races, y compris le Nain et les enfants à l'échelle.
- **Style** : réaliste pour coller à la charte graphique, et la même échelle partout (humain = 1,75 m).
- **Polygones** : environ 10 000 à 30 000 triangles par personnage, et moins pour les animaux. Il y aura beaucoup de PNJ à l'écran.
- **Accessoires** : séparés du modèle, accrochés à la main au lancement du jeu, comme la canne d'Aldric aujourd'hui.
- **Licence** : vérifie-la pour chaque téléchargement. Mixamo est libre d'usage dans un jeu. Comme pour Book of the Dead, ne mets pas dans git ce qui ne peut pas être redistribué.
