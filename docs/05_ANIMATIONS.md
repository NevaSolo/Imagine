# 05 — Animations : le système est prêt, il ne manque que les clips

Le jeu **annonce** déjà chaque action (ramasser, manger, couper un arbre, mourir…).
Il suffit maintenant d'ajouter les animations. **Aucun code de gameplay ne sera à modifier.**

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
| `Attack` | joueur, monstres | `PlayerCombat` (rien à récolter), `MonsterAI` | *Sword Slash*, *Punch*, *Bite* |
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
| `Sleep` | PNJ | `MerchantBrain` (rentre dormir) | *Lying Down* |
| `WakeUp` | PNJ | `MerchantBrain` (se lève, s'étire) | *Waking* / *Stretching* |
| `Sit` | PNJ | `MerchantBrain` (tabouret, repas, feu du soir) | *Sitting* |
| `OpenStall` / `CloseStall` | PNJ | `MerchantBrain` (ouvre / ferme l'étal) | *Pulling* / *Box Lifting* |
| `Stock` | PNJ | `MerchantBrain` (installe / range la marchandise) | *Picking Up* / *Placing* |
| `CountGold` | PNJ | `MerchantBrain` (avare : plus souvent) | *Counting* |
| `CallOut` | PNJ | `MerchantBrain` (interpelle les passants) | *Shouting* |
| `Wave` | PNJ | `MerchantBrain` (au revoir) | *Waving* |
| `Point` | PNJ | `NPCAgent` (un joueur l'a frappé) | *Pointing* |
| `Worry` | PNJ | `MerchantBrain` (monstre au village) | *Looking Around* |
| `Flee` | PNJ | `MerchantBrain` (début de la fuite) | *Scared* / *Running* |
| `CallForHelp` | PNJ | `MerchantBrain` (attaqué sur la route) | *Yelling* |
| `LoadCart` / `UnloadCart` | PNJ | `MerchantBrain` (voyage de réapprovisionnement) | *Box Lifting* |
| `HarnessAnimal` | PNJ | `MerchantBrain` (avant le départ) | *Pulling* |
| `Announce` | PNJ | `MerchantBrain` (départ, « Nouvel arrivage ! ») | *Shouting* / *Talking* |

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
