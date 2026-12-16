# Monstres uniques et objets uniques

## Le principe

- Un **monstre unique** (légendaire) n'existe qu'**une seule fois dans toute l'histoire du monde**. Quand un joueur le bat, il ne réapparaît **plus jamais**, pour personne.
- Il ne rôde pas sur la carte : il n'apparaît que lors d'un **événement unique** (une nuit rare, une offrande sur un autel caché…). Il faut donc le chercher et mériter la rencontre.
- Le vainqueur reçoit un **objet unique** : une arme qui n'existe qu'en **un seul exemplaire sur tout le serveur**.

## Ce qui est déjà dans la scène de test

| Monstre unique | Comment le trouver | Récompense unique |
|---|---|---|
| **Fenrir, le Loup d'Ombre** (450 PV, très rapide) | À partir du jour 2, chaque nuit a **35 % de chances** qu'il apparaisse dans **une des 4 cachettes** au fond de la forêt (un hurlement l'annonce). À l'aube, s'il n'est pas en combat, il disparaît… jusqu'à une autre nuit. | **Croc de Fenrir** (dague, 38 dégâts, très rapide) |
| **Le Gardien de Cristal** (1 400 PV, 45 dégâts) | Un **autel oublié** caché tout au **sud-ouest**, derrière un cercle de rochers avec une seule ouverture, sans chemin. Il faut y déposer **3 Cristaux anciens**, qu'on mine dans les ruines gardées par le Golem. Seul indice : la description du Cristal ancien. | **Lame du Gardien de Cristal** (épée, 65 dégâts) |

Les objets uniques :
- sont **incassables** ;
- ne peuvent être **ni vendus, ni jetés, ni fabriqués, ni achetés** ;
- peuvent être rangés dans **son propre coffre** ;
- s'affichent en **doré avec une ★**. Au survol, l'inventaire affiche leur histoire et le nom du premier joueur qui les a obtenus.

## Comment ça marche (les scripts)

| Script | Rôle |
|---|---|
| `Save/WorldState.cs` | **La mémoire du monde** : monstres uniques vaincus (par qui, quand) et propriétaire de chaque objet unique. Fichier séparé `imagine_world.json`, enregistré **immédiatement** à chaque changement. |
| `AI/UniqueMonster.cs` | À ajouter sur un monstre : désactive sa réapparition, l'enregistre comme vaincu, donne la récompense au vainqueur et annonce l'exploit. |
| `AI/UniqueMonsterEvent.cs` | L'événement qui invoque le monstre : déclencheur **Night** (nuits rares) ou **Offering** (autel + offrande). |
| `Player/PlayerIdentity.cs` | L'identifiant du joueur (qui possède quoi, qui a vaincu qui). |
| `Player/UniqueItemTracker.cs` | Quand un objet unique entre dans l'inventaire, le joueur en devient propriétaire. Si l'objet appartient à quelqu'un d'autre, il est retiré (anti-duplication). |

### Pourquoi un fichier « monde » séparé de la sauvegarde du joueur ?

Sinon il suffirait de recharger une vieille sauvegarde pour faire revenir Fenrir ou retrouver une arme qu'on a perdue en duel. L'état du monde, lui, ne revient **jamais en arrière**. Au chargement d'une sauvegarde de joueur, tout objet unique dont il n'est plus le propriétaire officiel est retiré.

## Créer ton propre monstre unique

1. Crée le monstre normalement (`CharacterController` + `Health` + `MonsterAI`) et rends-le très fort.
2. Ajoute **UniqueMonster** : choisis un `uniqueId` définitif (ex. `dragon_cendres`), un `title` et l'arme `uniqueReward`.
3. Fais-en un **prefab** (il ne doit PAS être posé dans la scène).
4. Crée l'arme : **Create > IMAGINE > Objet**, coche **isUnique**, mets `maxDurability = 0`, écris son histoire dans `lore`. N'oublie pas de l'enregistrer dans `ContentRegistry` (voir doc 02).
5. Crée l'événement : un GameObject avec **UniqueMonsterEvent**, `uniqueMonsterId` = le même id, `monsterTemplate` = le prefab, et les `spawnPositions`.
   - **Night** : règle `firstDay` et `chancePerNight` (plus c'est bas, plus c'est rare).
   - **Offering** : ajoute un collider (l'autel), puis la liste `offering`.

Idées d'événements à ajouter plus tard : éclipse (une fois par mois réel), quête en plusieurs étapes, carte au trésor en morceaux, boss qui n'apparaît que si **tous les joueurs** du serveur ont accompli quelque chose, monstre qui se déplace de zone en zone chaque jour.

## Tester pendant le développement

- Pour voir Fenrir sans attendre : mets `chancePerNight` à **1** et `dayLengthMinutes` du *Cycle jour-nuit* à **2**.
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
