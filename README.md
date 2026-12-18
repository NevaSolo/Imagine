# IMAGINE — Kit de démarrage Unity

> **Survive · Craft · Build · Together**
> Un RPG 3D en monde ouvert : tu commences sans pouvoir ni équipement. Tu fabriques tes outils, tes armes et ta base, tu explores des zones de plus en plus dangereuses, puis tu joues avec les autres (clans, duels…).

Ce dossier est **un projet Unity prêt à l'emploi** (Unity 6, **HDRP**) :

- 44 scripts C# commentés en français (joueur, inventaire, objets, récolte, crafting, combat, IA, construction, marché, interface) ;
- **phase 4 incluse** : faim, soif, endurance, cycle jour/nuit, coffres, sauvegarde JSON, durabilité des outils ;
- **monstres uniques** qui ne réapparaissent jamais une fois vaincus, et **armes uniques** (un seul exemplaire au monde) ;
- **une scène de test jouable sans aucun modèle 3D** : elle se génère toute seule quand tu appuies sur Play (village, forêt, carrière, ruines, loups, golem) ;
- un menu `IMAGINE` dans Unity pour créer les dossiers et la scène en un clic ;
- la documentation pour la suite, dans [docs/](docs/).

---

## 1. Installer Unity (≈ 30 min)

1. Télécharge **Unity Hub** : https://unity.com/download
2. Dans Unity Hub > **Installs** > **Install Editor** : choisis la dernière version **Unity 6 LTS** (6000.x).
   - Modules conseillés : *Microsoft Visual Studio Community* (éditeur de code) et la documentation.
   - Tu peux aussi utiliser **VS Code** (avec l'extension « Unity ») ou **JetBrains Rider**.
3. Crée un compte Unity (gratuit, licence *Personal*).

## 2. Ouvrir le projet (≈ 5 min)

Ce dossier **est** un projet Unity complet (Unity **6000.0.40f1**, rendu **HDRP**, il faut un PC avec une carte graphique correcte) :

1. Unity Hub > **Projects** > **Add** > **Add project from disk**, puis choisis ce dossier (celui qui contient `Assets`, `Packages` et `ProjectSettings`).
2. Ouvre-le. La 1re ouverture prend quelques minutes (Unity importe les packages et crée le dossier `Library`).
   > Si Unity Hub propose une autre version d'Unity, installe plutôt la **6000.0.40f1** (ou une 6000.0.x plus récente).

Le réglage *Active Input Handling* est déjà sur **Both** (les scripts utilisent l'ancien système de touches, plus simple pour apprendre).

### Décor « Book of the Dead » (à importer soi-même)

Le terrain et les arbres réalistes viennent du pack gratuit **Book Of The Dead Environment | 3D Sample** (Unity Asset Store).
Sa licence interdit de le redistribuer : il **n'est pas dans le dépôt Git** (voir `.gitignore`). Pour l'ajouter :

1. Récupère le pack (gratuit) sur l'Asset Store avec ton compte Unity.
2. Dans Unity : **Window > Package Manager > My Assets** > *Book Of The Dead Environment* > **Download** puis **Import**.
3. À l'import, **décoche `ProjectSettings` et `Packages`** : ils écraseraient les réglages d'IMAGINE (entrées, collisions, souris inversée…).
4. Menu **IMAGINE > 4. Relier le décor Book of the Dead** : remplit `Assets/_IMAGINE/Resources/EnvironmentPalette.asset` (textures de sol + pins).

Avec le pack, la scène de test a un vrai **Terrain** de 400 × 400 m (zone de jeu plate, collines boisées sur les bords, chemins et places peints)
et les arbres de la forêt sont des **pins réalistes** (toujours récoltables à la hache).

Sans ce pack, le jeu fonctionne quand même (formes simples), seuls quelques avertissements « diffusion profile manquant » peuvent apparaître.

L'éclairage est physique (HDRP) : soleil en lux, lampes en lumens, ciel *Physically Based Sky* et exposition pilotés par `DayNightCycle` (voir `World/HdrpLighting.cs`).

## 3. Lancer la scène de test (1 min)

1. Dans la fenêtre *Project* : ouvre **`Assets/_IMAGINE/Scenes/TestScene`** (double-clic).
   > Elle est aussi accessible via le menu **IMAGINE > 3. Ouvrir la scène de test**. Pour la régénérer : **IMAGINE > 2. Créer la scène de test**.
2. Appuie sur **Play ▶**. Clique dans la vue *Game* pour capturer la souris.

### Commandes

| Touche | Action |
|---|---|
| ZQSD / WASD / flèches | Se déplacer |
| Maj | Courir |
| Espace | Sauter |
| Souris / molette | Caméra / zoom |
| Clic gauche | Frapper (récolter un arbre, miner, attaquer) |
| E | Interagir / ramasser |
| Tab ou I | Inventaire (clic = équiper/utiliser, Maj+clic = jeter) |
| C | Fabrication |
| B | Mode construction (1-9 choisir, R tourner, clic gauche placer, clic droit quitter) |
| F5 / F9 | Sauvegarder / charger (sauvegarde auto toutes les 2 min et en quittant) |
| Échap | Fermer le menu / libérer la souris |
| H | Afficher/masquer l'aide |
| F3 | Voir ce que pensent les PNJ (activité, besoins, personnalité) |

### Ce que tu peux tester tout de suite (la boucle de jeu)

0. **Créer ton personnage** : au premier lancement, choisis ton pseudo, ta race (Humain, Elfe, Nain, Orc, Feral ou Drakéide) et ton apparence. Chaque race a son **instinct**, mais personne n'a de pouvoir au départ. Voir [docs/06](docs/06_PERSONNAGE_ET_RACES.md).
1. **Survivre** : ramasse les branches et cailloux autour de toi (`E`).
2. **Fabriquer** : `C` → *Hache en pierre* et *Pioche en pierre*. Équipe-les depuis l'inventaire (`Tab`).
3. **Récolter** : suis le chemin vers l'**est** → forêt. Coupe des arbres (plus rapide avec la hache).
4. **Combattre** : des **loups** rôdent à la lisière. Ils lâchent du cuir, des crocs et de l'or.
5. **Commercer** : reviens au village, parle à la **Marchande Elva** (`E`) pour vendre et acheter des potions. Pour les armes et armures, va voir **Borin l'armurier**, un Nain avare installé près de la forge. À la forge, **Tora la forgeronne** répare ton équipement usé, forge des épées et des pioches sur commande et fond ton minerai en lingots. Au nord-est de la place, **Gaspard l'aubergiste** tient « Le Chaudron Fumant » : repas et plat du jour (avec un bonus), chambre où dormir et réapparaître, provisions, nouvelles du village et indices sur le monde. À l'est, **Ysolde l'herboriste** (une Elfe) vend des remèdes, te soigne, guérit le poison des loups des rochers de la carrière et t'apprend des recettes ; les plantes (feuille d'argent, racine amère, fleur de lune nocturne) se cueillent dans la nature. Au bout du chemin de la forêt, au **camp des chasseurs**, **Rurik le chasseur** (un Orc bourru mais juste) vend la viande séchée, l'**arc de chasse** et les **flèches** (clic gauche : tir vers le centre de l'écran), rachète ta chasse (cerfs et lièvres qui s'enfuient, loups), tanne tes peaux, fume ta viande et propose des **primes** — et une **battue** quand les loups encerclent son camp. Au nord de la place, **Aldric l'Ancien** tient le **Livre du village** (exploits, objets légendaires, sauvetages), raconte le soir au feu de camp des **légendes qui sont de vrais indices**, sonne la **cloche d'alarme** quand un monstre entre au village, t'inscrit dans un **clan**, arbitre des **duels d'entraînement** et annonce la **fête** du village (tous les 7 jours : prix réduits, concours de tir contre Rurik). Les **villageois** font vivre le reste : **Hugo le fermier** (aide-le à récolter, il paie ; vole dans son champ, tout le village le saura) livre ses légumes à l'auberge, **Brann le bûcheron** rachète ton bois et chauffe la forge et le feu du soir, **Maëlle la lavandière** colporte les nouvelles (y compris sur toi), ses enfants **Pip et Lune** jouent sur la place et suivent les héros, et **Croc**, le chien, aboie quand un monstre approche : caresse-le, nourris-le, et il t'accompagnera en expédition. Les **animaux** vivent aussi : les poules pondent (achète les œufs à Hugo), **Brune** la vache donne son lait, **Pâquerette** l'ânesse tire la charrette d'Elva, **Mistigri** dort près de l'âtre de l'auberge… et les loups rôdent autour du poulailler. Ta **réputation au village** te donne un titre, de « Voyageur » à « Héros de la vallée ». Les marchands **vivent leur journée** : ils ouvrent leur étal le matin, mangent à midi, dorment la nuit, et leur **stock est limité**. Quand il est épuisé, ils partent se réapprovisionner (carrière, forêt, village lointain)… et peuvent se faire attaquer par les loups en route : sauve-les ! Voir [docs/07](docs/07_PNJ_ET_MARCHAND.md).
6. **Progresser** : à la **carrière (nord-ouest)**, mine le **minerai de fer** (pioche obligatoire) → *Lingot* à la **Forge** → *Épée en fer*, *Pioche en fer* et *Armure de cuir* à l'**Établi**.
7. **Construire** : `B` → murs, sols, feu de camp, et même ton propre établi ou ta forge.
8. **Survivre** : la faim et la soif baissent. Cueille des **baies** (`E` sur les buissons), cuis la **viande** de loup au **feu de camp** (`C` à côté du feu), bois au **puits** ou à l'**étang**. Courir, sauter et frapper consomment de l'**endurance**.
9. **Stocker** : construis un **coffre** (`B`) pour ranger tes ressources. Attention, tes outils **s'usent** et finissent par casser.
10. **La nuit** : toutes les 12 minutes, une nuit tombe et les monstres deviennent **enragés** (plus rapides, plus forts, voient plus loin).
11. **Les légendes** : certaines nuits, **Fenrir** rôde dans la forêt… et un autel oublié dort quelque part au sud-ouest. Ces monstres uniques ne meurent qu'une fois et laissent une **arme unique au monde** ; deux autres attendent : **Grondefer**, le Roi Sanglier (après cinq sangliers abattus), et la **Reine Tisseuse**, au fond de la grotte de la carrière (une torche pour brûler son mur de toiles). Les monstres ordinaires **annoncent leurs coups** (recule au bon moment), chassent en **meute**, chargent (sanglier), préviennent (ours), t'engluent (araignées) ou se relèvent (squelettes des ruines, la nuit). Des **gobelins** pillent les marchands sur la route de la carrière, et certaines **nuits de lune rouge**, une meute attaque le village. Chaque espèce abattue s'écrit au **bestiaire** du Livre d'Aldric. Voir [docs/04](docs/04_MONSTRES_ET_OBJETS_UNIQUES.md).
12. **Le défi** : les **ruines au nord** cachent des cristaux rares… gardés par un **Golem ancien** (500 PV, 35 dégâts). N'y va pas sans épée en fer, armure et potions !

---

## 4. Structure du projet

```
Assets/_IMAGINE/
├── Scripts/
│   ├── Core/          Health, IDamageable, MessageLog, UIState      ← briques communes
│   ├── Player/        Movement, Camera, Interactor, Equipment, Respawn
│   ├── Character/     Création du personnage : races, instinct, apparence, profil, pseudo
│   ├── Items/         ItemData (ScriptableObject), ItemAmount, WorldItem
│   ├── Inventory/     Inventory, InventorySlot
│   ├── Interaction/   IInteractable
│   ├── Gathering/     ResourceNode (arbres, rochers, minerais)
│   ├── Crafting/      RecipeData (ScriptableObject), CraftingSystem, CraftingStation
│   ├── Combat/        PlayerCombat, HeldItemVisual
│   ├── AI/            MonsterAI (machine à états)
│   ├── Building/      BuildingData (ScriptableObject), BuildingSystem
│   ├── Village/       Merchant (l'étal : stock, prix, achat / vente), Smithy (la forge : réserve, commandes)
│   ├── NPC/           NPCAgent (socle), VillagerBrain (vie commune), MerchantBrain, BlacksmithBrain, répliques
│   ├── Survival/      SurvivalStats, WaterSource, BerryBush           ← phase 4
│   ├── Storage/       StorageChest                                    ← phase 4
│   ├── Save/          SaveSystem, SaveData, ContentRegistry           ← phase 4
│   ├── UI/            GameHUD (interface de prototype)
│   ├── World/         TestSceneBuilder, GameContent, Visuals, DayNightCycle, ModelFactory
│   ├── Animation/     HumanoidRig, HumanoidAnimator, LegSwingAnimator   ← modèles simples animés
│   │                  CharacterActions, AnimatorBridge, ActionType       ← crochets pour les vraies animations
│   └── Editor/        ImagineEditorMenu (menu IMAGINE)
├── ScriptableObjects/ Items/ Recipes/ Buildings/   ← tes futures fiches de données
├── Prefabs/           Player/ Monsters/ Buildings/ Items/ Environment/
├── Art/               Models/ Materials/ Textures/ Animations/
├── Audio/             Music/ SFX/
├── Scenes/
└── UI/
```

Pourquoi un dossier `_IMAGINE` ? Le `_` le place en haut de la liste, et il sépare **ton** travail des packages que tu importeras depuis l'Asset Store (qui créent leurs propres dossiers).

## 5. Documentation

| Fichier | Contenu |
|---|---|
| [docs/01_PLAN_DE_DEVELOPPEMENT.md](docs/01_PLAN_DE_DEVELOPPEMENT.md) | Le plan étape par étape, du prototype au multijoueur |
| [docs/02_ARCHITECTURE_ET_SCRIPTS.md](docs/02_ARCHITECTURE_ET_SCRIPTS.md) | Comment les scripts fonctionnent ensemble + ajouter un objet, une recette, un monstre, un bâtiment |
| [docs/03_SUITE_DU_DEVELOPPEMENT.md](docs/03_SUITE_DU_DEVELOPPEMENT.md) | Conseils : graphismes réalistes, sauvegarde, multijoueur, clans, PvP, organisation |
| [docs/04_MONSTRES_ET_OBJETS_UNIQUES.md](docs/04_MONSTRES_ET_OBJETS_UNIQUES.md) | Les monstres (IA, meutes, attaques spéciales, gobelins, lune rouge, bestiaire), les monstres légendaires, les événements uniques, les armes uniques au monde |
| [docs/05_ANIMATIONS.md](docs/05_ANIMATIONS.md) | Les actions animables, les Triggers de l'Animator et comment brancher des clips Mixamo |
| [docs/06_PERSONNAGE_ET_RACES.md](docs/06_PERSONNAGE_ET_RACES.md) | Création du personnage : pseudo, les 9 races et leur instinct, apparence |
| [docs/07_PNJ_ET_MARCHAND.md](docs/07_PNJ_ET_MARCHAND.md) | Les PNJ qui vivent seuls : les marchands Elva et Borin, la forgeronne Tora, l'aubergiste Gaspard, l'herboriste Ysolde, le chasseur Rurik, l'Ancien Aldric (Livre du village, cloche, clans, duels, fête), les villageois Hugo, Brann, Maëlle, Pip et Lune, les animaux du village, leur journée, leur stock, leurs commandes, leurs voyages, les dangers, leurs réactions ; ajouter un PNJ |
| [docs/08_MODELES_ET_ANIMATIONS.md](docs/08_MODELES_ET_ANIMATIONS.md) | La liste de travail pour les vrais modèles 3D et animations : chaque PNJ, animal et monstre (taille, carrure, apparence, vie), les accessoires, les clips Mixamo à chercher par priorité, les conseils d'import |
| [docs/09_INTERFACE.md](docs/09_INTERFACE.md) | L'interface « Or et cuir » (UI Toolkit) : la charte v2, le menu principal, la pause, les options, comment créer un écran, ce qu'il reste à faire et les images à fournir |

## 6. Si quelque chose ne marche pas

| Problème | Solution |
|---|---|
| Erreur `InvalidOperationException … Input System package` | `Edit > Project Settings > Player > Other Settings > Active Input Handling` → **Both** (déjà réglé dans ce projet) |
| Les objets sont **roses** | Vérifie `Edit > Project Settings > Graphics` (et `Quality`) : le pipeline doit être `HDRP_IMAGINE` (dossier `Assets/_IMAGINE/Settings`) |
| Le menu `IMAGINE` n'apparaît pas | Une erreur de compilation bloque tout : ouvre la **Console** (`Ctrl+Maj+C`) et lis la 1re erreur rouge |
| La souris ne tourne pas la caméra | Clique dans la vue *Game* (Échap libère la souris) |
| Le jeu est sombre | C'est peut-être la nuit (voir l'horloge en haut à gauche). Sinon, vérifie qu'il y a une *Directional Light* |
| Je veux recommencer à zéro | Menu **IMAGINE > Sauvegarde > Supprimer la sauvegarde** (hors mode Play) |
| Une ancienne sauvegarde charge mal après une modification | Normal si tu as changé un `id` d'objet : supprime la sauvegarde |
