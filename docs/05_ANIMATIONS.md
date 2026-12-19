# 05 — Animations : le système est prêt, il ne manque que les clips

Le jeu **annonce** déjà chaque action (ramasser, manger, couper un arbre, mourir…).
Il suffit maintenant d'ajouter les animations. **Aucun code de gameplay ne sera à modifier.**

## 0. Les clips Mixamo branchés (déc. 2026)

Les FBX d'animation Mixamo (*FBX for Unity*) se rangent dans `Assets/_IMAGINE/Art/Characters/Mixamo/Animations/`
(dossier non versionné : licence Mixamo). Puis menu **IMAGINE > 7. Relier les animations Mixamo** :

- règle l'import de chaque FBX (rig Humanoid, un clip nommé comme le fichier, boucle pour le repos / la marche / la course / la chute,
  pas de déplacement du corps par le clip : c'est le jeu qui déplace les personnages) ;
- fabrique `ImagineHumanoid.controller` et le relie à `CharacterModelLibrary.controller`.

53 clips sont branchés (priorités 1, 2, 3 et le pack « épée et bouclier » complet). « Une au hasard » = paramètre `Variant` (0..11) tiré à chaque action.

**Couche de base (corps entier)**

| État | Clip | Quand |
|---|---|---|
| Repos | Breathing Idle | `Speed` < 0,15 |
| Démarrage | Start Walking | on se met en marche depuis l'arrêt (vers la marche à 45 % du clip) |
| Déplacement | Walking (1,5 m/s) ↔ Running (5,5 m/s), joués plus ou moins vite (`MoveRate`) | `Speed` |
| Garde / Déplacement armé | Sword And Shield Idle / Run / Run 2 | `Armed` (épée, dague, massue ; monstre avec arme en main) |
| Saut, Chute, Réception | Jump, Falling Idle, Falling To Landing | trigger `Jump` ; `Grounded` (lissé : 0,2 s en l'air avant de « tomber ») |
| Ramasser | Picking Up | `Pickup`, `FetchWater` |
| Prendre | Picking Up Object | `Stock`, `Serve`, `CollectEggs` |
| Soulever | Lifting Object | `LoadCart`, `UnloadCart`, `CarryLoad`, `OpenStall`, `CloseStall`, `HarnessAnimal` |
| Cueillir | Pick Fruit | `Harvest`, `Gather` |
| Boire | Drinking | `Drink`, `Eat`, `Heal` |
| À genoux | Kneeling | `Cook`, `OpenChest`, `Offering`, `Craft`, `LightForge`, `CoverFire`, `Quench`, `Treat`, `SetTrap`, `Skin`, `Sow`, `Milk`, `Wash` |
| Regarder autour | Looking Around | `Worry`, `Inspect`, `Track` |
| Terreur | Terrified | `Flee` (coupé dès qu'on court) |
| Assis 1 / 2 (boucle) | Sitting Idle / Sitting Drinking, un au hasard | `Sit` ; on se relève en repartant (`Speed` > 0,25) |
| Sommeil (boucle) | Sleeping Idle | `Sleep` ; `WakeUp` → Relevé, ou reprise de la marche |
| Mort 1 / 2 / 3 | Falling Back Death / Sword And Shield Death / Death 2 | `Dead`, une au hasard |
| Relevé | Standing Up | `Dead` repasse à faux (réapparition, chargement), ou réveil |

Les actions du corps entier ne partent qu'au sol, et s'interrompent si le personnage se remet à courir.

**Couche « Haut du corps »** (masque : buste, bras, tête ; les jambes gardent la marche)

| Groupe | Clips (un au hasard) | Quand |
|---|---|---|
| Coup reçu / Parade | 3 × Standing React Large / Sword And Shield Block 1-2 | `Hurt`, sans arme / armé |
| Poing | Punching, Hook, Hook Punch | `Attack`, mains vides |
| Geste d'outil | Sword And Shield Slash 1-3 | `ChopTree`, `Mine`, `Build`, `CraftWorkbench`, `Smith`, `Hammer` |
| Attaque | Sword And Shield Attack 1-4 + Slash 1-3 | `Attack`, avec n'importe quoi en main (arme, outil) ; monstre armé |
| Dégainer / Rengainer | Draw Sword / Sheath Sword | `Equip` / `Unequip` |
| Parler | Talking, Talking 2, Talking 3 | `Talk`, `Trade`, `TellStory` |
| Interpeller | Standing Arguing | `CallOut`, `Announce`, `CallForHelp` |
| Saluer | Waving | `Greet`, `Wave`, `Cheer` |
| Montrer | Pointing | `Point` |

**À l'arrêt** (`Speed` < 0,5), les coups reçus, la parade, les poings, les attaques et les gestes d'outil se jouent sur
**tout le corps** (couche de base) : les pieds suivent les pas du clip. En marchant ou en courant, seulement sur le haut du corps.

Saut : seulement le clip « Jump », joué en entier (sa phase en l'air, ~0,7 s, colle au saut du jeu : 1,2 m, gravité 20),
puis course ou repos. « Falling Idle » / « Falling To Landing » ne servent qu'aux vraies chutes (falaise). Dès le trigger `Jump`,
`Grounded` passe à faux sans attendre le délai de 0,2 s.

Ramasser : « Picking Up » (9,5 s) est joué à partir de 15 %, 3,5 fois plus vite : la main au sol en 0,3 s, debout en 0,9 s.

Frappes : le pas en avant des clips d'attaque (jusqu'à 3,6 m) est rendu au joueur à 45 % par `StrikeRootMotion`
(états tagués `Strike` ; les poings, tagués `Punch`, avancent de 0,35 m), à travers le CharacterController.

**Garde (clic droit maintenu, arme ou outil en main)** : `PlayerCombat.IsGuarding` → paramètre `Guarding`. Le joueur fait face
à la caméra, avance à 60 % de la marche, sans sprint ; 70 % des coups venus de devant (± 75°) sont arrêtés, 5 d'endurance par coup paré.

| État | Clips | Quand |
|---|---|---|
| En garde (2D, `MoveX` / `MoveZ` : vitesse vue du personnage) | Block Idle, Strafe (gauche), Strafe 2 (droite), Walking (avant, et à l'envers pour reculer) | `Guarding` |
| Bouclier levé (haut du corps) | Sword And Shield Block Idle | `Guarding` |
| Pivot droite / gauche | Sword And Shield Turn / Turn 2 | à l'arrêt, arme en main ou en garde, `TurnRate` > 70 °/s (s'arrête sous 25 °/s) |

Les gestes de conversation se jouent en marchant, mais s'arrêtent si le PNJ repart d'un bon pas (`Speed` > 2,5).

Avec ce contrôleur, `ModelFactory` laisse le squelette Mixamo intact et active l'Animator ; `HumanoidAnimator` passe en
**complément** : il n'ajoute que ce qui n'a pas encore de clip (le bras qui tient un objet, le coup d'outil, le coup de poing).
Sans contrôleur (dossier vide), tout redevient comme avant : animation « à la main ». Ajouter un clip plus tard
(attaque, récolte...) : le ranger dans le dossier, compléter `MixamoAnimationLinker`, relancer le menu 7.

## 1. Comment ça marche

```
Code de jeu ──► CharacterActions ──► AnimatorBridge ──► Animator Unity (tes clips)
 (WorldItem,      "Pickup !"          Trigger "Pickup"     joue l'animation
  PlayerCombat…)        │
                        └──► HumanoidAnimator / tes propres scripts (optionnel)
```

| Script | Rôle |
|---|---|
| `Animation/ActionType.cs` | La liste de toutes les actions animables. **Le nom = le nom du Trigger dans l'Animator.** |
| `Animation/CharacterActions.cs` | Le « haut-parleur » : `Play(ActionType…)`, l'événement `OnAction`, l'action en cours (`Current`, `IsBusy`). Coups reçus et mort annoncés automatiquement. |
| `Animation/AnimatorBridge.cs` | Transmet les actions et l'état (vitesse, au sol, mort…) à l'Animator du modèle. Un paramètre absent de l'Animator est **ignoré** : on peut ajouter les animations une par une. |

Ces deux composants sont déjà posés par le générateur de scène sur : **le joueur**, **la marchande** (son étal), **les loups**, **le golem** et les **monstres uniques** (Fenrir, le Gardien).

> 💡 Coche `Log Actions` sur le `CharacterActions` du joueur : chaque action s'écrit dans la Console. C'est pratique pour vérifier que tout est bien branché avant d'avoir les animations.

## 2. Les actions (Triggers à créer dans l'Animator Controller)

| Trigger | Qui | Déclenché par | Clip Mixamo suggéré |
|---|---|---|---|
| `Hurt` | tous | `Health` (automatique) | *Hit Reaction* |
| `Die` | tous | `Health` (automatique) | *Dying* / *Death* |
| `Spawn` | monstres | `MonsterAI` (réapparition), `UniqueMonsterEvent` | *Standing Up*, rugissement |
| `Despawn` | monstres uniques | `UniqueMonsterEvent` (aube) | (effet de fumée + recul) |
| `Jump` | joueur | `PlayerMovement` | *Jump* |
| `Land` | joueur | `PlayerMovement` (après ≥ 0,3 s en l'air) | *Falling To Landing* |
| `Respawn` | joueur | `PlayerRespawn` | *Getting Up* |
| `Attack` | joueur, monstres, PNJ | `PlayerCombat` (rien à récolter), `MonsterAI`, `VillagerBrain` (Tora défend le village) | *Sword Slash*, *Punch*, *Bite* |
| `ChopTree` | joueur | `PlayerCombat` (cible = arbre) | *Chopping* |
| `Mine` | joueur | `PlayerCombat` (cible = rocher / filon) | *Pickaxe Swing* / *Mining* |
| `Pickup` | joueur | `WorldItem` | *Picking Up* |
| `Harvest` | joueur | `BerryBush` | *Picking Fruit* / *Gathering* |
| `Eat` | joueur | `PlayerEquipment` (nourriture) | *Eating* |
| `Drink` | joueur | `WaterSource`, `PlayerEquipment` (gourde) | *Drinking* |
| `Heal` | joueur | `PlayerEquipment` (bandage, potion) | *Bandage* / *Drinking* |
| `Equip` / `Unequip` | joueur | `PlayerEquipment` (arme, outil) | *Draw Sword* / *Sheath Sword* |
| `EquipArmor` / `UnequipArmor` | joueur | `PlayerEquipment` (armure) | *Put On Armor* |
| `Craft` | joueur | `CraftingSystem` (à la main) | *Crafting* |
| `CraftWorkbench` | joueur | `CraftingSystem` (établi) | *Hammering* |
| `Smith` | joueur | `CraftingSystem` (forge) | *Blacksmith* |
| `Cook` | joueur | `CraftingSystem` (feu de camp) | *Cooking* / *Kneeling* |
| `Build` | joueur | `BuildingSystem` | *Hammering* |
| `Talk` | joueur, PNJ | `Merchant`, `NPCAgent` (parler à un PNJ), `MerchantBrain` (négocier en voyage) | *Talking* |
| `OpenChest` | joueur | `StorageChest` | *Opening* / *Kneeling* |
| `Offering` | joueur | `UniqueMonsterEvent` (autel) | *Kneeling* / *Praying* |
| `Greet` | PNJ | `Merchant`, `MerchantBrain` (un joueur approche) | *Waving* |
| `Trade` | PNJ | `Merchant` (achat / vente) | *Handing Over* |
| `Roar` | monstres | `MonsterAI` (repère sa cible) | *Roar* / *Howl* |
| `Sleep` | PNJ | `VillagerBrain` (rentre dormir) | *Lying Down* |
| `WakeUp` | PNJ | `VillagerBrain` (se lève, s'étire) | *Waking* / *Stretching* |
| `Sit` | PNJ | `VillagerBrain` (repas, feu du soir), `MerchantBrain` (tabouret), `BlacksmithBrain` (souffle un peu) | *Sitting* |
| `OpenStall` / `CloseStall` | PNJ | `MerchantBrain` (ouvre / ferme l'étal) | *Pulling* / *Box Lifting* |
| `Stock` | PNJ | `MerchantBrain` (installe / range la marchandise) | *Picking Up* / *Placing* |
| `CountGold` | PNJ | `MerchantBrain`, `BlacksmithBrain` (avare : plus souvent) | *Counting* |
| `CallOut` | PNJ | `MerchantBrain` (interpelle les passants), `BlacksmithBrain` (« Je rachète du bois ! ») | *Shouting* |
| `Wave` | PNJ | `VillagerBrain` (au revoir) | *Waving* |
| `Point` | PNJ | `NPCAgent` (un joueur l'a frappé) | *Pointing* |
| `Worry` | PNJ | `VillagerBrain` (monstre au village) | *Looking Around* |
| `Flee` | PNJ | `VillagerBrain` (début de la fuite) | *Scared* / *Running* |
| `CallForHelp` | PNJ | `VillagerBrain` (attaqué sur la route) | *Yelling* |
| `LoadCart` / `UnloadCart` | PNJ | `VillagerBrain` (voyage de réapprovisionnement), `BlacksmithBrain` (livraison à l'armurerie) | *Box Lifting* |
| `HarnessAnimal` | PNJ | `MerchantBrain` (avant le départ) | *Pulling* |
| `Announce` | PNJ | `MerchantBrain` (départ, « Nouvel arrivage ! »), `BlacksmithBrain` (« Ta hache est prête ! ») | *Shouting* / *Talking* |
| `LightForge` | PNJ | `BlacksmithBrain` (allume la forge le matin), `InnkeeperBrain` (allume le feu de la cuisine) | *Kneeling* / *Crouching* |
| `Bellows` | PNJ | `BlacksmithBrain` (actionne le soufflet, attise le feu) | *Pulling* / *Pushing* |
| `Hammer` | PNJ | `BlacksmithBrain` (frappe le métal sur l'enclume) | *Hammering* / *Blacksmith* |
| `Quench` | PNJ | `BlacksmithBrain` (trempe la pièce dans le baquet) | *Placing* / *Kneeling* |
| `Inspect` | PNJ | `BlacksmithBrain` (examine une pièce finie, ses outils) | *Looking At Object* |
| `CoverFire` | PNJ | `BlacksmithBrain` (couvre les braises le soir), `InnkeeperBrain` (éteint le feu de la cuisine) | *Kneeling* / *Picking Up* |
| `Sweep` | PNJ | `InnkeeperBrain` (balaie la salle) | *Sweeping* |
| `Serve` | PNJ | `InnkeeperBrain` (apporte un plat ou une chope à table ; sert un joueur) | *Carrying* / *Placing* |
| `Wipe` | PNJ | `InnkeeperBrain` (essuie le comptoir, range la salle le soir) | *Wiping* |
| `PourDrink` | PNJ | `InnkeeperBrain` (tire une chope au tonneau) | *Pouring* |
| `LightLamp` | PNJ | `InnkeeperBrain` (allume / éteint les lanternes) | *Reaching* |
| `FetchWater` | PNJ | `InnkeeperBrain` (remplit les gourdes au puits) | *Picking Up* / *Pulling* |
| `Water` | PNJ | `HerbalistBrain` (arrose son jardin) | *Watering* / *Pouring* |
| `Gather` | PNJ | `HerbalistBrain` (cueille une plante, au jardin ou dans la nature) | *Picking Up* / *Kneeling* |
| `Grind` | PNJ | `HerbalistBrain` (broie des herbes au mortier) | *Stirring* / *Grinding* |
| `Stir` | PNJ | `HerbalistBrain` (remue le chaudron) | *Stirring* |
| `Treat` | PNJ | `HerbalistBrain` (soigne un villageois, un joueur) | *Kneeling* / *Healing* |
| `Bottle` | PNJ | `HerbalistBrain` (met un remède en fiole) | *Pouring* / *Placing* |
| `Track` | PNJ | `HunterBrain` (examine des traces au sol) | *Kneeling* / *Looking Around* |
| `Aim` | PNJ | `HunterBrain` (bande l'arc et vise) | *Standing Aim* (arc) |
| `ShootArrow` | joueur, PNJ | `PlayerCombat` (arc en main), `HunterBrain` (chasse, battue) | *Standing Draw Arrow* / *Shoot Arrow* |
| `Skin` | PNJ | `HunterBrain` (dépèce le gibier, à genoux) | *Kneeling* / *Gathering* |
| `Tan` | PNJ | `HunterBrain` (gratte et tend une peau sur son cadre) | *Scrubbing* / *Wiping* |
| `SmokeMeat` | PNJ | `HunterBrain` (suspend la viande au-dessus du feu) | *Reaching* / *Placing* |
| `SetTrap` | PNJ | `HunterBrain` (relève ses collets) | *Kneeling* / *Picking Up* |
| `RingBell` | joueur, PNJ | `AlarmBell` (`[E]` sur la cloche), `ElderBrain` (un monstre au village) | *Pulling* / *Pull Rope* |
| `Write` | PNJ | `ElderBrain` (écrit dans le Livre du village, au pupitre) | *Writing* |
| `Read` | joueur, PNJ | `ElderLectern` (`[E]` sur le pupitre), `ElderBrain` (relit le Livre) | *Reading* |
| `TellStory` | PNJ | `ElderBrain` (raconte une légende au feu de camp) | *Talking* (grands gestes) / *Arguing* |
| `FeedBirds` | PNJ | `ElderBrain` (jette des miettes, assis sur son banc) | *Throwing* (petit geste) |
| `LeanOnCane` | PNJ | `ElderBrain` (s'arrête, appuyé sur sa canne) | *Old Man Idle* |
| `Bless` | PNJ | `ElderBrain` (un clan fondé, un duel qui commence, un remerciement) | *Praying* / *Raise Hand* |
| `Duel` | PNJ | `DuelArena` (le villageois salue son adversaire avant le duel) | *Bow* / *Salute* |
| `Yield` | PNJ | `DuelArena` (le villageois s'avoue vaincu, genou à terre) | *Kneeling* / *Defeated* |
| `Cheer` | PNJ | `DuelArena` (victoire), fête du village, concours gagné, villageois spectateurs | *Cheering* / *Victory* |
| `Hoe` | PNJ | `CommonerBrain` (Hugo laboure une parcelle) | *Digging* / *Hoeing* |
| `Sow` | PNJ | `CommonerBrain` (Hugo sème à la volée) | *Throwing* (petit geste) |
| `FeedAnimals` | PNJ | `CommonerBrain` (Hugo jette le grain aux poules) | *Throwing* (petit geste) |
| `CarryLoad` | joueur, PNJ | `Woodpile` (vendre son bois), `CommonerBrain` (panier, fagot, seaux) | *Picking Up* / *Box Carry* |
| `Wash` | PNJ | `CommonerBrain` (Maëlle lave au baquet) | *Scrubbing* |
| `HangLaundry` | PNJ | `CommonerBrain` (Maëlle étend ou décroche le linge) | *Reaching* |
| `Play` | PNJ | `CommonerBrain` (Pip et Lune jouent, courent, sautent) | *Jumping* / *Happy Idle* |
| `Bark` | animal | `FarmAnimal` (Croc aboie contre un monstre) | aboiement (quadrupède) |
| `Milk` | PNJ | `CommonerBrain` (Hugo trait Brune, accroupi) | *Kneeling* / *Milking* |
| `CollectEggs` | joueur, PNJ | `ChickenCoop` (`[E]` sur le nid), `CommonerBrain` (Hugo ramasse les œufs) | *Picking Up* (bas) |
| `Pet` | joueur, PNJ | `FarmAnimal` (`[E]` : caresser, nourrir), Pip et Lune avec Croc | *Petting* / *Kneeling* |
| `Crow` | animal | `FarmAnimal` (le coq chante à l'aube) | chant du coq |
| `Graze` | animal | `FarmAnimal` (Brune, Pâquerette broutent) | brouter (quadrupède) |
| `Peck` | animal | `FarmAnimal` (poules qui picorent, chat qui bondit), `PerchedBird` | picorer / bondir |
| `Purr` | animal | `FarmAnimal` (content d'être caressé : ronronne, remue la queue) | ronronner / remuer la queue |
| `FlyAway` | animal | `PerchedBird` (les oiseaux d'Aldric s'envolent) | envol |
| `WindUp` | monstre | `MonsterAI` (prépare son coup : se ramasser, gratter le sol, lever le bras) — le moment d'esquiver | *Wind Up* / *Crouch* |
| `Charge` | monstre | `MonsterAI` (sanglier, Grondefer : charge en ligne droite) | course de charge (quadrupède) |
| `Pounce` | monstre | `MonsterAI` (loup, Fenrir : bond sur la proie) | bond (quadrupède) |
| `Howl` | monstre | `MonsterAI` (le premier de la meute hurle pour appeler les autres) | hurlement |
| `RearUp` | monstre | `MonsterAI` (l'ours se dresse et grogne ; le golem lève les bras avant de frapper le sol) | se dresser / *Roar* |
| `SpinWeb` | monstre | `MonsterAI` (araignée : crache une toile, grimpe au plafond) | cracher / grimper |
| `DropDown` | monstre | `MonsterAI` (la Reine Tisseuse retombe du plafond) | chute + impact |
| `RiseFromGround` | monstre | `MonsterAI` (squelettes : sortir du sol, se relever) | *Zombie Stand Up* / *Getting Up* |
| `Stunned` | monstre | `MonsterAI` (sonné après une charge contre un arbre, ou par une arme qui renverse) | *Dizzy* / *Stunned* |

Chaque action a une durée indicative dans `CharacterActions.DefaultDuration` : ajuste-la à la longueur de tes clips.

## 3. Les paramètres continus (mis à jour à chaque image)

| Paramètre | Type | Sert à |
|---|---|---|
| `Speed` | Float (m/s) | Blend Tree repos → marche (~4) → course (~7) |
| `Grounded` | Bool | Passer en animation de chute quand il est faux |
| `Dead` | Bool | Rester allongé après `Die` (et revenir avec `Respawn`) |
| `Exhausted` | Bool | Posture essoufflée (endurance vide) |
| `HoldingItem` | Bool | Posture « objet en main » |
| `WeaponType` | Int | 0 aucun, 1 une main, 2 hache, 3 pioche, 4 dague, 5 massue : choisir le bon coup |

## 4. Brancher un vrai modèle (le jour venu)

1. Importe le personnage (FBX) et règle `Rig > Animation Type : Humanoid`.
2. Importe tes clips Mixamo (même réglage *Humanoid*).
3. Crée un **Animator Controller** dans `Assets/_IMAGINE/Art/Animations/` :
   - ajoute les paramètres des tableaux ci-dessus (uniquement ceux dont tu as besoin) ;
   - un Blend Tree `Locomotion` piloté par `Speed` ;
   - depuis **Any State**, une transition vers chaque clip avec la condition du Trigger du même nom.
4. Place le modèle comme **enfant** du joueur, avec son composant `Animator` et ce controller.
   `AnimatorBridge` le trouve tout seul.
5. Désactive l'ancien modèle en formes simples (et son `HumanoidAnimator`).

## 5. Réglages déjà prévus pour attendre la fin d'une animation

Ils valent 0 pour l'instant (comportement actuel). Mets la durée de ton clip quand il existera.

| Réglage | Script | Effet |
|---|---|---|
| `deathAnimationTime` | `MonsterAI` | Le corps reste visible le temps de tomber avant de disparaître |
| `depleteDelay` | `ResourceNode` | L'arbre reste le temps de tomber (on ne peut plus le frapper) |
| `despawnDelay` | `UniqueMonsterEvent` | Fenrir s'évanouit à l'aube avec son animation |

Événements disponibles pour animer des **objets** (et pas seulement des personnages) :

- `ResourceNode` : `OnHitEvent`, `OnDepleted`, `OnRespawned` (arbre qui tremble ou qui tombe) ;
- `BerryBush` : `OnPicked`, `OnRegrown` ;
- `StorageChest` : `OnOpened`, `OnClosed` (couvercle du coffre).

## 6. Pour aller plus loin

- **Bloquer le déplacement pendant une action** (manger, forger…) : tester `CharacterActions.IsBusy` dans `PlayerMovement`.
- **Synchroniser le coup avec l'impact** : ajouter un *Animation Event* sur le clip, qui appelle une méthode d'impact.
  Aujourd'hui les dégâts sont appliqués tout de suite, au clic.
- **Multijoueur** : il suffira d'envoyer l'`ActionType` (un simple nombre) aux autres joueurs.
  Leur `CharacterActions.Play()` jouera la même animation.
