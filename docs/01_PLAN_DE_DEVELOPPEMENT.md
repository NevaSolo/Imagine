# Plan de développement d'IMAGINE

Règle d'or : **chaque étape doit donner quelque chose de jouable**. On ne passe à l'étape suivante que lorsque la précédente fonctionne et qu'on la comprend.

Le kit couvre déjà les phases 1 à 4 (version prototype). Les cases ☑ indiquent ce qui est fourni.

---

## Phase 0 — Prise en main d'Unity (1 à 2 semaines)

Objectif : savoir te déplacer dans l'éditeur et comprendre les concepts de base.

- ☑ Installer Unity 6 LTS et lancer la scène de test du kit (voir README)
- ☑ Le dépôt est un vrai projet Unity (Unity 6000.0.40f1, HDRP) qui s'ouvre directement dans Unity Hub
- ☑ Claude connecté à l'éditeur : package `com.unity.pipeline` + serveur MCP `unity-editor-mcp`
- ☐ Suivre le parcours gratuit **Unity Learn › Unity Essentials** (https://learn.unity.com)
- ☐ Comprendre : *GameObject*, *Component*, *Transform*, *Prefab*, *Inspector*, *Hierarchy*, *Console*
- ☐ Comprendre le cycle de vie d'un script : `Awake` → `Start` → `Update` (chaque image) → `OnDestroy`
- ☐ Exercice : pendant le jeu, sélectionne « Joueur » dans la *Hierarchy* et change `walkSpeed` dans l'Inspector

## Phase 1 — Le joueur (fourni)

- ☑ Déplacement 3e personne, course, saut, gravité — `PlayerMovement`
- ☑ Caméra orbitale avec collisions — `PlayerCamera`
- ☑ Points de vie, mort, réapparition — `Health`, `PlayerRespawn`
- ☑ Personnage en formes simples (tête, buste, bras, jambes), animé par code : marche, course, saut, coup de hache / de poing, recul quand il est touché, dos voûté quand il est épuisé, chute à la mort — `ModelFactory`, `HumanoidRig`, `HumanoidAnimator`
- ☑ L'objet en main et l'armure portée sont visibles sur le personnage — `HeldItemVisual`
- ☐ **À toi** : importer un personnage réaliste + animations (voir doc 03) et un `Animator` (marche, course, attaque)
- ☐ **À toi** : remplacer la caméra par **Cinemachine** (package officiel)

## Phase 2 — Objets, inventaire, interaction (fourni)

- ☑ Objets en **ScriptableObjects** — `ItemData`
- ☑ Inventaire à cases et piles — `Inventory`
- ☑ Ramasser / jeter — `WorldItem`, `PlayerInteractor`
- ☑ Équipement main + armure — `PlayerEquipment`
- ☑ Une forme simple pour chaque objet, au sol et en main (bûche, pierre, minerai, hache, pioche, épée, potion, baies, viande…) ; les objets uniques brillent — `ModelFactory`, `ItemData.shape`
- ☑ Champ `modelPrefab` dans chaque objet : y glisser un vrai modèle 3D le remplace partout, sans toucher au code
- ☐ **À toi** : créer tes objets en assets (`Create > IMAGINE > Objet`) avec des icônes
- ☐ **À toi** : une vraie interface d'inventaire (glisser-déposer) avec **UI Toolkit** ou **uGUI**

## Phase 3 — Récolte, crafting, combat, construction (fourni en version simple)

- ☑ Arbres, rochers, minerais avec niveau d'outil requis et repousse — `ResourceNode`
- ☑ Recettes + stations (établi, forge) — `RecipeData`, `CraftingSystem`, `CraftingStation`
- ☑ Attaque au corps à corps — `PlayerCombat`
- ☑ Monstre avec IA (patrouille, poursuite, attaque, retour, butin, réapparition) — `MonsterAI`
- ☑ Construction avec fantôme, grille, rotation, coût — `BuildingSystem`
- ☑ Marché du village (achat/vente) — `Merchant` ; la marchande est un PNJ qui vit sa journée (voir plus bas)
- ☑ Loups et golem en formes simples, animés (pattes, queue, bras levés et morsure à l'attaque) — `LegSwingAnimator`
- ☐ **À toi** : NavMesh pour que les monstres contournent les obstacles (doc 03)
- ☐ **À toi** : esquive / roulade, blocage au bouclier, endurance
- ☐ **À toi** : construction « par emboîtement » (les murs se collent aux sols) avec des points d'accroche

## Phase 4 — Survie et sauvegarde (fourni)

- ☑ Faim, soif, endurance, dégâts de famine, régénération quand on est bien nourri — `SurvivalStats`
- ☑ Nourriture et eau : baies (`BerryBush`), viande crue → cuite au feu de camp, puits et étang (`WaterSource`), gourde
- ☑ Cycle jour/nuit (soleil, lumière ambiante, brouillard) ; monstres enragés la nuit — `DayNightCycle`, `MonsterAI`
- ☑ Coffres de stockage constructibles — `StorageChest`
- ☑ Sauvegarde/chargement JSON (F5/F9 + auto) : position, stats, inventaire, équipement, heure, bâtiments et contenu des coffres — `SaveSystem`, `ContentRegistry`
- ☑ Durabilité des outils, armes et armure (avec alerte avant la casse) — `PlayerEquipment`
- ☐ **À toi** : réparer les outils à l'établi (recette qui rend de la durabilité)
- ☐ **À toi** : démonter ses constructions (rendre une partie des ressources)
- ☐ **À toi** : dormir dans un lit pour passer la nuit et définir son point de réapparition
- ☐ **À toi** : plusieurs emplacements de sauvegarde, menu « Continuer / Nouvelle partie »
- ☐ **À toi** : sauvegarder aussi les ressources récoltées et les objets au sol

## Bonus — Monstres et objets uniques (fourni)

- ☑ Monstres uniques qui ne réapparaissent jamais une fois vaincus — `UniqueMonster`
- ☑ Événements uniques pour les faire apparaître : nuits rares, autel caché avec offrande — `UniqueMonsterEvent`
- ☑ Armes uniques (un seul exemplaire au monde), protégées contre la duplication — `WorldState`, `UniqueItemTracker`
- ☐ **À toi** : d'autres légendes (voir les idées dans [04_MONSTRES_ET_OBJETS_UNIQUES.md](04_MONSTRES_ET_OBJETS_UNIQUES.md))

## Création du personnage (fourni)

- ☑ Écran de création en 3 étapes : pseudo → race → apparence — `CharacterCreator`
- ☑ 9 races (Humain, Elfe, Nain, Orc, Feral Loup/Renard/Ours/Chat, Drakéide) avec leur **instinct**, sans aucun pouvoir au départ — `RaceData`, `RaceCatalog`, `PlayerRace`
- ☑ 4 modèles par défaut par race + retouches, profil enregistré à part — `PlayerAppearance`, `PlayerProfile`
- ☐ **À toi** : le système d'apprentissage (débloquer les apprentissages de prédilection de chaque race)
- ☐ **À toi** : changer d'apparence chez un PNJ du village

## PNJ — Les marchands Elva et Borin, la forgeronne Tora, l'aubergiste Gaspard, l'herboriste Ysolde, le chasseur Rurik, l'Ancien Aldric (fourni)

- ☑ Socle commun des PNJ : besoins, personnalité, choix d'activité par notes, déplacement, confiance, bulles — `NPCAgent`, `NPCActivity`, `NPCPersonality`, `NPCSpeech`
- ☑ La journée d'Elva : réveil, ouverture de l'étal, repas, puits, fermeture, soirée au feu, sommeil — `MerchantBrain`
- ☑ Stock réel, ruptures et prix qui suivent le stock, la personnalité et la confiance — `Merchant`
- ☑ Voyages de réapprovisionnement (carrière, forêt, village hors carte), annoncés la veille
- ☑ Dangers : abri au village ; sur la route, fuite, appel à l'aide, sauvetage récompensé, marchandise perdue, convalescence
- ☑ Réactions aux joueurs : salut, pseudo des fidèles, exploits, arme, interpellation, au revoir, méfiance — `NPCLines`
- ☑ Sauvegarde : stock, confiance, blessure, voyage prévu
- ☑ Plusieurs marchands, chacun décrit par une fiche (`MerchantSetup`) : Elva (marchande humaine) et Borin (armurier nain)
- ☐ **À toi** : sa famille (remplaçant à l'étal), la charrette et l'âne, les contrats d'escorte et de recherche
- ☑ Vie commune à tous les villageois qui ont un métier (dormir, manger, fuir, défendre, voyager, saluer, prix) — `VillagerBrain`, `VillagerActivities`
- ☑ Tora la forgeronne : allume la forge, répare, forge sur commande, fond le minerai, rachète bois et minerai, livre l'armurerie de Borin, défend le village — `BlacksmithBrain`, `Smithy`, `SmithLines`
- ☑ Carnet de commandes sauvegardé ; les commandes prennent du retard si elle est blessée, en voyage ou à court de bois
- ☐ **À toi** : la signature et les améliorations de la forge, les sons de l'enclume
- ☑ Gaspard l'aubergiste et « Le Chaudron Fumant » : mise en place, plat du jour, service à table, lanternes, repas, chambres (dormir, réapparaître), provisions, rachat de nourriture, nouvelles et indices, refus des bagarreurs — `InnkeeperBrain`, `Inn`, `InnLines`
- ☑ Bonus temporaires du joueur (Bien nourri, Reposé, plats du jour), affichés et sauvegardés — `PlayerBuffs`
- ☑ Soirées et repas des villageois à l'auberge, discussions entre voisins de table ; l'auberge sert d'abri
- ☑ Ysolde l'herboriste : cueillette du matin, jardin, chaudron, remèdes, soins (joueurs et villageois), livraison de potions à Elva, fleur de lune les nuits de pleine lune, recettes enseignées — `HerbalistBrain`, `Apothecary`, `HerbLines`
- ☑ Plantes à cueillir (feuille d'argent, racine amère, fleur de lune qui ne s'ouvre que la nuit) — `HerbPlant` ; nouveaux remèdes (tisane, onguent, antidote, élixir de nuit)
- ☑ Le poison (morsure des loups des rochers de la carrière) — `PlayerBuffs`, `MonsterAI.poisonChance`
- ☑ Rurik le chasseur (Orc) et le camp des chasseurs : chasse de l'aube, collets, tannage, fumage, flèches, livraisons (viande à l'auberge, cuir à l'armurerie), primes et battue, pistes, recette de la viande séchée, défense du camp — `HunterBrain`, `HuntingCamp`, `HuntLines`
- ☑ Le gibier (cerfs, lièvres) qui fuit et revient ; les bêtes tuées comptent pour les primes — `GameAnimal`, `HuntRecords`
- ☑ L'arc et les flèches : tir vers le centre de l'écran, flèches consommées et parfois récupérables — `PlayerCombat`, `Projectile` ; nouveaux objets (viande séchée, cuir tanné, bois de cerf, armure de cuir renforcée)
- ☑ Aldric l'Ancien : écrit le Livre du village, fait le tour du village pour prendre des nouvelles, nourrit les oiseaux, mange à l'auberge, raconte des légendes (vrais indices) au feu de camp, sonne la cloche d'alarme — `ElderBrain`, `ElderLines`, `ElderLectern`
- ☑ Le Livre du village (monstres uniques, objets légendaires, sauvetages, battues, voyages qui tournent mal, clans, fêtes, duels), enregistré dans l'état du monde — `VillageChronicle`, `WorldState`
- ☑ La cloche d'alarme : tout le village s'abrite, les braves accourent — `AlarmBell`
- ☑ La réputation au village et ses titres (Indésirable → Héros de la vallée), avec effet sur les prix et l'accueil de tous les villageois — `VillageReputation`
- ☑ Les clans : fondation (nom, devise, bannière), registre sauvegardé, salut des PNJ par le nom du clan — `ClanRegistry`
- ☑ Les duels : règles du duel officiel prêtes pour le multijoueur (le perdant perd son équipement), duel d'entraînement en solo contre un villageois volontaire — `DuelRules`, `DuelArena`
- ☑ La fête du village tous les 7 jours : décor, prix réduits, concours de tir contre le score de Rurik, veillée au feu de camp — `VillageFestival`, `FestivalDecor`, `ArcheryTarget`
- ☐ **À toi** : les autres PNJ (villageois, enfants, animaux), le conseil hebdomadaire de l'Ancien, le vrai duel entre joueurs — voir [07_PNJ_ET_MARCHAND.md](07_PNJ_ET_MARCHAND.md)

## Bonus — Animations (structure fournie)

- ☑ Chaque action du jeu est annoncée (107 actions : récolte, survie, fabrication, combat, PNJ, monstres) — `CharacterActions`, `ActionType`
- ☑ Pont vers l'Animator Unity (Triggers + vitesse, au sol, mort, arme en main) — `AnimatorBridge`
- ☐ **À toi** : importer les clips (Mixamo) et créer l'Animator Controller — voir [05_ANIMATIONS.md](05_ANIMATIONS.md)

## Phase 5 — Le monde (en continu)

- ☑ Remplacer le sol plat par un **Terrain** Unity : textures Book of the Dead, collines au bord, sentiers peints (rivières : à faire)
- ◐ Placer de vrais modèles (arbres, rochers, maisons) — garder les mêmes scripts ! *(arbres : pins Book of the Dead ✔ ; rochers et maisons : à faire)*
- ☐ Zones de danger croissant : prairie → forêt → montagnes → terres maudites
- ☐ Zones « difficiles d'accès » : falaises, ponts à réparer, passages qui demandent un objet
- ☐ Plusieurs types de monstres et des boss
- ☐ Sons (pas, coups, ambiance) et musique

## Phase 6 — Multijoueur (2 à 3 mois, la grosse étape)

⚠️ À commencer **uniquement** quand le jeu solo est amusant. Lire attentivement la doc 03.

- ☐ Choisir une solution réseau (recommandé : **Netcode for GameObjects**, officiel Unity)
- ☐ Prototype réseau séparé : 2 capsules qui se voient bouger
- ☐ Le serveur décide de tout (inventaire, dégâts, récolte) : l'« autorité serveur »
- ☐ Adapter les systèmes un par un : déplacement → santé → inventaire → récolte → combat → construction

## Phase 7 — Social : clans, PvP, économie

- ☐ Clans : créer, inviter, rangs (chef, officier, membre), base de clan partagée
- ☐ Duels : demande / acceptation, zone de duel, **perte d'équipement** pour le perdant
- ☐ Marché entre joueurs (hôtel des ventes) géré par le serveur
- ☐ Base de données des comptes et des personnages

## Phase 8 — Finition et publication

- ☐ Menus (titre, options, touches), tutoriel
- ☐ Optimisation (LOD, occlusion culling, profiler)
- ☐ Tests avec des amis, corrections
- ☐ Page Steam / itch.io, bande-annonce

---

## Ordre conseillé pour ajouter les systèmes (et pourquoi)

```
Joueur → Objets → Inventaire → Interaction → Récolte → Crafting → Combat → IA → Construction
   → Survie/Sauvegarde → Monde → Multijoueur → Clans/PvP
```

- Chaque système **dépend du précédent** : le crafting a besoin de l'inventaire, qui a besoin des objets.
- La **sauvegarde** vient avant le multijoueur : elle t'oblige à séparer les *données* (ce qu'on sauvegarde) de l'*affichage*, exactement ce que demande le réseau.
- Le **multijoueur** arrive tard mais doit rester dans un coin de ta tête : c'est pour ça que le kit fait déjà passer les dégâts par `IDamageable` et l'inventaire par des méthodes `Add/Remove` (faciles à exécuter côté serveur).
