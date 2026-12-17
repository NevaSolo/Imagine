# Monstres, monstres uniques et objets uniques

## Les monstres ordinaires

Tous partagent la même IA (`AI/MonsterAI.cs`) ; une **fiche par espèce** (les réglages dans `TestSceneBuilder`) dit comment chacun se bat.

| Monstre | Zone | Vie | Dégâts | Caractère | Attaque spéciale | Butin |
|---|---|---|---|---|---|---|
| **Loup** (3) | Lisière de la forêt de l'est | 45 | 7 | Chasse **en meute** | **Bond** (3 à 6,5 m) | Cuir, viande, crocs, pièces |
| **Loup des rochers** (2) | Carrière | 45 | 7 + poison | En meute | Bond | Cuir, viande, crocs |
| **Sanglier** (3) | Forêt de l'est | 70 | 10 | **Paisible** : attaque si on l'approche à moins de 4,5 m, ou si on le frappe | **Charge** en ligne droite ; sonné s'il percute un arbre | Viande, cuir, **défense de sanglier** |
| **Ours** | Tanière, au fond de la forêt de l'est | 260 | 24 | **Territorial** : se dresse et grogne 3 s ; attaque si on reste ou si on approche à moins de 7 m | **Coup au sol** (rayon 3 m, renverse) | Viande, **peau d'ours**, **griffes**, pièces |
| **Araignée géante** (3) | Grotte de la carrière | 55 | 9 + poison | Embusquée (voit à 7 m le jour, bien plus loin la nuit) | **Toile** : le joueur est ralenti quelques secondes | **Soie**, **glande à venin** |
| **Gobelin pillard** (4) | Camp à l'ouest de la route de la carrière | 35 | 6 | En bande ; s'enfuit vers son camp sous 35 % de vie | — | Pièces, gourdin, baies |
| **Squelette gardien** (4) | Ruines du nord, **la nuit seulement** | 40 | 9 | Sort du sol à la nuit tombée, y retourne à l'aube | **Se relève une fois** si on ne l'achève pas quand il est à terre | **Os**, vieilles pièces, parfois un cristal |
| **Golem ancien** | Ruines du nord | 500 | 35 | Ne fuit jamais | **Coup au sol** (rayon 4 m) | Cristaux, pièces, lingots |

### Comment ils se battent

- **Coups annoncés** : avant chaque coup, le monstre se prépare une fraction de seconde (`attackWindup`). Recule à ce moment-là : le coup part dans le vide.
- **Attaques spéciales** (`special`), elles aussi annoncées par une préparation plus longue : **bond** (loup), **charge** (sanglier, Grondefer), **coup au sol** (ours, golem, Gardien), **toile** (araignées), **chute du plafond** (la Reine Tisseuse).
- **Meutes** (`packId`) : le premier qui te voit **hurle**, les autres de la meute (à moins de 35 m) accourent ; ils **t'encerclent** au lieu de faire la queue.
- **Fuite** (`fleeHealth`) : un loup ou un sanglier très blessé s'enfuit ; un gobelin court vers son camp.
- **Contourner** : bloqué par un arbre ou un rocher, il fait un pas de côté (pas de NavMesh).
- **Guérison lente** : il ne se soigne plus d'un coup en rentrant chez lui ; sa vie remonte doucement (1 % par seconde). Revenir l'achever paie.
- **Caractère** (`temper`) : *Aggressive* (attaque tout ce qu'il voit), *Passive* (seulement qui s'approche ou le frappe), *Territorial* (prévient d'abord).
- La nuit, comme avant : plus forts, plus rapides, plus attentifs.

### Les armes à effets

- **Défense de Grondefer** : chaque coup **renverse** le monstre (il recule et reste un instant sonné).
- **Croc-Venin** : chaque coup **empoisonne** le monstre (5 dégâts par seconde pendant 6 s).

### Le butin et les recettes

| Objet | Vient de | Sert à |
|---|---|---|
| **Torche** | Bois + soie d'araignée (à la main) | Brûler le mur de toiles de la Reine Tisseuse |
| **Bandages** (×3) | 2 soies d'araignée (à la main) | Se soigner |
| **Manteau en peau d'ours** | 2 peaux d'ours + 2 cuirs + 1 griffe (établi) | Armure : −40 % de dégâts reçus |
| Défense de sanglier, griffes, os, glande à venin | Les monstres | Trophées, à vendre (Rurik met des primes sur les sangliers et l'ours) |

## Les gobelins pillards

- Leur camp est à l'ouest de la route de la carrière, à une dizaine de mètres : ils **guettent la route**.
- Un marchand rattrapé par eux perd la moitié de sa cargaison, qui part dans le **coffre du camp** (au lieu de tomber sur la route). Rentré au village, il te demande de la retrouver.
- Quand tous les gobelins sont à terre, le camp est sans défense (ils reviennent au bout de 3 minutes). Le coffre se pille comme n'importe quel coffre.

## Les nuits de lune rouge

- À partir du jour 4, environ **une nuit sur dix** (tirage fixe par nuit : recharger ne change rien).
- **À 19 h** : « La lune se lève, rouge comme le sang... ». Maëlle en parle aussi.
- **À 22 h** : une meute de **5 loups** sort de la lisière de l'est et fonce vers la place. Croc aboie, Aldric sonne la cloche, les braves (Tora, Rurik, Brann) se battent, les autres s'abritent, les bêtes rentrent.
- **La fin** : meute abattue (victoire) ou l'aube (les survivants repartent).
- Les joueurs qui ont abattu des loups sont **remerciés par tout le village** (+0,02 de confiance par loup chez chaque villageois, 0,1 au plus) et **écrits dans le Livre** (page « Lune rouge »).

## Le bestiaire du Livre

- La **première** fois qu'une espèce est abattue (par n'importe quel joueur), une page « Bestiaire » s'écrit dans le Livre d'Aldric.
- L'onglet **Bestiaire** du Livre montre alors sa fiche : zone, description, **le conseil de l'Ancien**, butin. Les espèces encore inconnues affichent seulement leur zone.
- Les fiches sont dans `Village/Bestiary.cs` ; un monstre y est rangé par son `speciesId`.

---

## Les monstres uniques

### Le principe

- Un **monstre unique** (légendaire) n'existe qu'**une seule fois dans toute l'histoire du monde**. Quand un joueur le bat, il ne réapparaît **plus jamais**, pour personne.
- Il ne rôde pas sur la carte : il n'apparaît que lors d'un **événement unique** (une nuit rare, une offrande sur un autel caché, une piste…). Il faut donc le chercher et mériter la rencontre.
- Le vainqueur reçoit un **objet unique** : une arme qui n'existe qu'en **un seul exemplaire sur tout le serveur**.

### Ce qui est déjà dans la scène de test

| Monstre unique | Comment le trouver | Combat | Récompense unique |
|---|---|---|---|
| **Fenrir, le Loup d'Ombre** (450 PV, très rapide) | À partir du jour 2, chaque nuit a **35 % de chances** qu'il apparaisse dans **une des 4 cachettes** au fond de la forêt (un hurlement l'annonce). À l'aube, s'il n'est pas en combat, il disparaît… jusqu'à une autre nuit. | Bonds puissants | **Croc de Fenrir** (dague, 38 dégâts, très rapide) |
| **Le Gardien de Cristal** (1 400 PV, 45 dégâts) | Un **autel oublié** caché tout au **sud-ouest**, derrière un cercle de rochers avec une seule ouverture, sans chemin. Il faut y déposer **3 Cristaux anciens**, qu'on mine dans les ruines gardées par le Golem. Seul indice : la description du Cristal ancien. | Coups au sol (rayon 5 m) | **Lame du Gardien de Cristal** (épée, 65 dégâts) |
| **Grondefer, le Roi Sanglier** (1 100 PV, 30 dégâts) | Une **piste** : après **5 sangliers abattus** (par n'importe qui), il sort de sa bauge dans la forêt de l'est. Un indice arrive deux sangliers avant. Le compte est gardé dans l'état du monde. | Charges en série. Sa peau arrête 40 % des coups ; s'il percute un obstacle, il reste **sonné 3,5 s** et prend **le triple** de dégâts | **Défense de Grondefer** (lance, 52 dégâts, renverse) |
| **La Reine Tisseuse** (900 PV, 26 dégâts + poison) | Au fond de la **grotte de la carrière**, derrière un **mur de toiles** qu'il faut brûler avec une **torche** (bois + soie de ses propres filles). | Grimpe au plafond et **retombe sur sa proie** ; appelle ses **petites araignées** (3 au plus) | **Croc-Venin** (dague, 30 dégâts, empoisonne) |

Aldric a une **légende** pour chacun (un vrai indice) : « Le père des sangliers », « La grotte qui tisse » (titre « Ami » requis).

Les objets uniques :
- sont **incassables** ;
- ne peuvent être **ni vendus, ni jetés, ni fabriqués, ni achetés** ;
- peuvent être rangés dans **son propre coffre** ;
- s'affichent en **doré avec une ★**. Au survol, l'inventaire affiche leur histoire et le nom du premier joueur qui les a obtenus.

## Comment ça marche (les scripts)

| Script | Rôle |
|---|---|
| `AI/MonsterAI.cs` | L'IA de tous les monstres : caractère, coups annoncés, attaques spéciales, meutes, fuite, contournement, guérison lente, créatures de la nuit, résurrection, invocation, vol de cargaison. |
| `Village/Bestiary.cs` | Les fiches du bestiaire et la première page de chaque espèce dans le Livre. |
| `Village/VillageRaid.cs` | Les nuits de lune rouge : l'annonce, la meute, les remerciements. |
| `Village/GoblinCamp.cs` | Le camp des gobelins et son coffre de butin volé. |
| `Save/WorldState.cs` | **La mémoire du monde** : monstres uniques vaincus (par qui, quand), propriétaire de chaque objet unique, **compteurs** (la piste de Grondefer). Fichier séparé `imagine_world.json`, enregistré **immédiatement** à chaque changement. |
| `AI/UniqueMonster.cs` | À ajouter sur un monstre : désactive sa réapparition, l'enregistre comme vaincu, donne la récompense au vainqueur et annonce l'exploit. |
| `AI/UniqueMonsterEvent.cs` | L'événement qui invoque le monstre : déclencheur **Night** (nuits rares), **Offering** (autel + offrande, ou le mur de toiles + une torche) ou **Trail** (une piste : N bêtes d'une espèce abattues). |
| `Player/PlayerIdentity.cs` | L'identifiant du joueur (qui possède quoi, qui a vaincu qui). |
| `Player/UniqueItemTracker.cs` | Quand un objet unique entre dans l'inventaire, le joueur en devient propriétaire. Si l'objet appartient à quelqu'un d'autre, il est retiré (anti-duplication). |

### Pourquoi un fichier « monde » séparé de la sauvegarde du joueur ?

Sinon il suffirait de recharger une vieille sauvegarde pour faire revenir Fenrir ou retrouver une arme qu'on a perdue en duel. L'état du monde, lui, ne revient **jamais en arrière**. Au chargement d'une sauvegarde de joueur, tout objet unique dont il n'est plus le propriétaire officiel est retiré.

## Créer ton propre monstre

**Un monstre ordinaire** : dans `TestSceneBuilder`, écris une fonction sur le modèle de `Boar()` ou `Bear()` : `Beast(...)` crée le corps, un modèle (`ModelFactory.BuildWolf`, `BuildBoar`, `BuildBear`, `BuildSpider`, `BuildGolem`, ou `HumanoidMonster` pour un humanoïde), puis règle sa fiche : `speciesId` (et sa fiche dans `Bestiary`), `temper`, `attackWindup`, `special`, `packId`, `fleeHealth`, `nightOnly`, `reviveOnce`, le butin.

**Un monstre unique** :

1. Crée le monstre normalement (`CharacterController` + `Health` + `MonsterAI`) et rends-le très fort.
2. Ajoute **UniqueMonster** : choisis un `uniqueId` définitif (ex. `dragon_cendres`), un `title` et l'arme `uniqueReward`.
3. Fais-en un **prefab** (il ne doit PAS être posé dans la scène).
4. Crée l'arme : **Create > IMAGINE > Objet**, coche **isUnique**, mets `maxDurability = 0`, écris son histoire dans `lore` ; un effet si tu veux (`knockback`, `poisonDamage`). N'oublie pas de l'enregistrer dans `ContentRegistry` (voir doc 02).
5. Crée l'événement : un GameObject avec **UniqueMonsterEvent**, `uniqueMonsterId` = le même id, `monsterTemplate` = le prefab, et les `spawnPositions`.
   - **Night** : règle `firstDay` et `chancePerNight` (plus c'est bas, plus c'est rare).
   - **Offering** : ajoute un collider (l'autel), puis la liste `offering` (et `offeringLabel`, `hideOnSpawn` pour un obstacle qui disparaît).
   - **Trail** : `trailCreature` (nom affiché de la bête), `trailCount`, `trailHint`.

Idées d'événements à ajouter plus tard : éclipse (une fois par mois réel), quête en plusieurs étapes, carte au trésor en morceaux, boss qui n'apparaît que si **tous les joueurs** du serveur ont accompli quelque chose, monstre qui se déplace de zone en zone chaque jour.

## Tester pendant le développement

- Pour voir Fenrir sans attendre : mets `chancePerNight` à **1** et `dayLengthMinutes` du *Cycle jour-nuit* à **2**.
- Pour la lune rouge : `chancePerNight` à **1** et `firstDay` à **1** sur l'objet *Nuits de lune rouge*.
- Pour Grondefer : `trailCount` à **1** sur *Événement - Piste de Grondefer*.
- Pour tout remettre à zéro : **IMAGINE > Sauvegarde > Réinitialiser le monde**.
- Le fichier `imagine_world.json` est lisible : **IMAGINE > Sauvegarde > Ouvrir le dossier des sauvegardes**.

## 🌐 Quand le jeu sera en ligne

En solo, la règle « un seul exemplaire » est respectée sur ton PC. Mais un joueur pourrait modifier ses fichiers locaux. **Sur un serveur, la garantie vient uniquement du serveur** :

1. `WorldState` devient une **base de données côté serveur** (jamais sur le PC des joueurs).
2. Seul le serveur décide qu'un monstre unique est mort et à qui va l'arme, dans une **transaction** : si deux joueurs portent le coup final en même temps, un seul gagne.
3. `PlayerIdentity.PlayerId` devient l'**id du compte** donné par le serveur.
4. Les annonces (`MessageLog`) deviennent des messages envoyés à **tous les joueurs connectés**.
5. **Duels avec perte d'équipement** : si le perdant porte une arme unique, le serveur appelle `WorldState.Claim(...)` pour le gagnant. L'arme change de mains, elle n'est jamais copiée.
6. Garde un **historique** des propriétaires de chaque arme unique : c'est une super source d'histoires pour ta communauté (« la Lame du Gardien a eu 7 porteurs »).
