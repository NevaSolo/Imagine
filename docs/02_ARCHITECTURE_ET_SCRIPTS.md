# Architecture et scripts

## Le principe : des petits composants qui font UNE chose

Dans Unity, un personnage n'est pas un gros script : c'est un GameObject avec plusieurs **composants**. Le joueur du kit ressemble à ça :

```
Joueur (tag "Player", couche "Ignore Raycast")
├── CharacterController   ← collisions et déplacement physique (fourni par Unity)
├── Health                ← points de vie
├── SurvivalStats         ← faim, soif, endurance (phase 4)
├── Inventory             ← cases et objets
├── PlayerEquipment       ← objet en main + armure
├── PlayerMovement        ← touches → déplacement
├── PlayerInteractor      ← touche E, détection de ce qui est autour
├── PlayerCombat          ← clic gauche → frapper (ou tirer à l'arc)
├── CraftingSystem        ← recettes connues → fabriquer
├── BuildingSystem        ← mode construction
├── PlayerRespawn         ← mort → retour au village
├── HeldItemVisual        ← affiche l'objet en main et l'armure
└── Modèle (enfant)       ← HumanoidRig + HumanoidAnimator : le corps en formes simples
```

Un **monstre** réutilise les mêmes briques : `CharacterController` + `Health` + `MonsterAI`.

## Qui parle à qui ?

```
                ┌──────────── GameHUD (affichage seulement) ────────────┐
                │ lit : Health, Inventory, Equipment, Interactor, ...   │
                └───────────────────────────────────────────────────────┘
PlayerCombat ──clic──► ResourceNode.Hit() ──► Inventory.Add()
     │
     └──────────────► IDamageable.TakeDamage() ──► Health ──OnDied──► MonsterAI.Die() ──► WorldItem.Spawn() (butin)

PlayerInteractor ──E──► IInteractable.Interact()
                          ├── WorldItem       → Inventory.Add()
                          ├── CraftingStation → ouvre le menu Fabrication
                          ├── Merchant        → ouvre la boutique (si l'étal est ouvert)
                          ├── Smithy          → ouvre la forge (réparer, commander, fondre, vendre des matières)
                          └── NPCAgent        → parle au PNJ (MerchantBrain : boutique ; BlacksmithBrain : forge ; sinon rumeur, raison de la fermeture)

CraftingSystem.Craft()  : Inventory.Remove(ingrédients) → Inventory.Add(résultat)
BuildingSystem.Place()  : Inventory.Remove(coût) → Instantiate(prefab)
Inventory.OnChanged ──► PlayerEquipment (déséquipe si l'objet a disparu)
```

Trois idées à retenir :

1. **Les interfaces** (`IDamageable`, `IInteractable`) : le combat ne sait pas qu'il frappe un loup. Demain, un autre joueur ou une porte pourra être frappé sans changer `PlayerCombat`.
2. **Les événements** (`OnDied`, `OnChanged`…) : au lieu de vérifier la vie à chaque image, on est *prévenu* quand elle change.
3. **Les données séparées du code** (ScriptableObjects) : l'épée en fer est une *fiche* (`ItemData`), pas du code. Équilibrer le jeu = modifier des fiches dans l'Inspector.

## Les scripts un par un

| Script | Rôle | À lire pour comprendre… |
|---|---|---|
| `Core/Health` | Vie, armure, événements | les événements C# (`event Action`) |
| `Core/MessageLog` | Messages à l'écran | les classes `static` |
| `Items/ItemData` | Fiche d'objet | `ScriptableObject`, `[CreateAssetMenu]`, `[Header]` |
| `Inventory/Inventory` | Ajout/retrait avec piles | les boucles et les listes |
| `Player/PlayerMovement` | Déplacement | `CharacterController.Move`, `Time.deltaTime` |
| `Player/PlayerCamera` | Caméra 3e personne | `LateUpdate`, `Quaternion`, `SphereCast` |
| `Player/PlayerInteractor` | Détection autour du joueur | `Physics.OverlapSphere`, `GetComponentInParent` |
| `Gathering/ResourceNode` | Récolte + repousse | les **coroutines** (`IEnumerator`, `yield`) |
| `Combat/PlayerCombat` | Frapper, ou tirer une flèche avec un arc | les interfaces |
| `Combat/Projectile` | Une flèche en vol (retombe un peu, touche ce qui est vivant) | un **rayon** par image le long du trajet, plutôt qu'un Rigidbody |
| `AI/GameAnimal` | Le gibier (cerf, lièvre) : broute, fuit, revient ; et `HuntRecords`, le registre des bêtes tuées | un **événement statique** que plusieurs systèmes écoutent (primes du chasseur) |
| `AI/MonsterAI` | IA de tous les monstres : caractère, coups annoncés, attaques spéciales, meutes, fuite, guérison lente, créatures de la nuit, résurrection | la **machine à états** (`enum` + `switch`) ; une **fiche par espèce** (des réglages, pas de sous-classe) |
| `Village/Bestiary` | Le bestiaire du Livre de l'Ancien | une page écrite **une seule fois** par espèce (clé du Livre) |
| `Village/VillageRaid` | Les nuits de lune rouge : une meute attaque le village | un tirage **déterministe** par nuit (recharger ne change rien) |
| `Village/GoblinCamp` | Le camp des gobelins et son coffre de butin volé | réutiliser un coffre ordinaire (`StorageChest`) |
| `NPC/MonsterLines` | Les phrases des villageois au sujet des monstres | |
| `Building/BuildingSystem` | Construction | `Raycast`, `CheckBox`, `Instantiate` |
| `UI/GameHUD` | Interface en jeu (HUD, inventaire, panneaux des PNJ) | `OnGUI` (prototype, remplacé écran par écran) |
| `UI/Toolkit/ImagineUI` + `ImagineTheme` + `ImagineElements` | L'interface « Or et cuir » (UI Toolkit) : menu principal, pause, options | une **pile d'écrans** ; une charte **en code** (aucun asset) ; voir [09_INTERFACE.md](09_INTERFACE.md) |
| `Core/GameSettings` | Les réglages du joueur (graphismes, son, souris) | `PlayerPrefs`, appliqués au lancement (`RuntimeInitializeOnLoadMethod`) |
| `World/TestSceneBuilder` | Génère la scène | comment assembler tous les composants |
| `Survival/SurvivalStats` | Faim, soif, endurance | des valeurs qui évoluent avec `Time.deltaTime` |
| `World/DayNightCycle` | Jour/nuit | Soleil en lux, lune, exposition HDRP, valeur partagée (`static`) |
| `World/WorldTerrain` | Terrain généré par code | `TerrainData` : relief (collines au bord), peinture des textures (places, chemins, forêt) |
| `World/EnvironmentPalette` | Liste du décor (ScriptableObject) | Pointe vers les textures et pins Book of the Dead ; vide = formes simples |
| `World/HdrpLighting` | Outils d'éclairage HDRP | Lumières en unités physiques, `Volume` créé par code (ciel, exposition, brouillard) |
| `Storage/StorageChest` | Coffre | réutiliser un composant (`Inventory`) sur un autre objet |
| `Save/SaveSystem` | Sauvegarde JSON | `JsonUtility`, `File`, séparer données et objets Unity |
| `Save/ContentRegistry` | id → objet | les dictionnaires (`Dictionary`) |
| `World/ModelFactory` | Modèles simples (personnage, loup, golem, objets) | les hiérarchies de Transform et les **pivots** (articulations) |
| `Animation/HumanoidAnimator` | Marche, saut, coup, mort du personnage | l'animation **procédurale** (`Mathf.Sin`, `Quaternion.Euler`, `LateUpdate`) |
| `Animation/LegSwingAnimator` | Pattes et attaque des monstres | réutiliser une même idée avec des réglages différents |
| `Character/PlayerRace` | Applique l'instinct de race ; `PlayerRace.Of(x)` le donne aux autres systèmes | un point d'accès unique plutôt que des cas particuliers partout (voir [06_PERSONNAGE_ET_RACES.md](06_PERSONNAGE_ET_RACES.md)) |
| `Character/CharacterCreator` | Création du personnage : l'état des étapes (pseudo, race, apparence), le personnage 3D et sa caméra ; l'écran est `UI/Toolkit/Screens/CharacterCreationScreen` | séparer la **logique** (le contrôleur) de l'**affichage** (l'écran UI Toolkit, qui écoute ses événements) — voir [09_INTERFACE.md](09_INTERFACE.md) |
| `NPC/NPCAgent` | Socle des PNJ : besoins, cerveau (activités notées), marche, confiance, maison | l'**IA utilitaire** (notes + coroutines) et l'héritage (`virtual` / `override`) — voir [07_PNJ_ET_MARCHAND.md](07_PNJ_ET_MARCHAND.md) |
| `NPC/VillagerBrain` | La vie commune des villageois qui ont un métier : journée, voyages, danger, saluts, prix | une classe **abstraite** avec des « crochets » (`virtual`) que chaque métier remplit |
| `NPC/Activities/VillagerActivities` | Les activités communes : dormir, manger, boire, fuir, défendre, se soigner, voyager, soirée | les classes imbriquées `protected` (une classe par activité) |
| `NPC/MerchantBrain` | Le métier de marchand : tenir l'étal, stock, voyages (Elva, Borin…) | les classes `partial` |
| `NPC/BlacksmithBrain` | Le métier de forgeron : allumer la forge, travailler les commandes, livrer l'armurerie (Tora) | une activité découpée en petites coroutines (passe, livraison, occupations) |
| `NPC/InnkeeperBrain` | Le métier d'aubergiste : mise en place, service à table, lanternes, garde-manger (Gaspard) | passer derrière un comptoir avec des points de passage (`InsideWaypoints`) |
| `NPC/InnLines` | Les phrases de l'aubergiste, les nouvelles du village et les indices | des textes générés à partir de l'**état du monde** (qui voyage, qui est blessé) |
| `Village/Inn` | L'auberge : menu, plat du jour, chambres, provisions, rumeurs, places à table | un lieu partagé par plusieurs PNJ (réserver une place, demander le service) |
| `Player/PlayerBuffs` | Les bonus temporaires du joueur (Bien nourri, Reposé, remèdes…) et le **poison** | des effets qui **expirent** à une heure de jeu et règlent des multiplicateurs |
| `NPC/HerbalistBrain` | Le métier d'herboriste : cueillette, jardin, chaudron, soins des villageois, fleur de lune (Ysolde) | trois activités qui se partagent la journée et la nuit (travail, soins, pleine lune) |
| `NPC/HerbLines` | Les phrases de l'herboriste | |
| `Village/Apothecary` | L'officine : réserve de plantes, étagères de remèdes, préparations, soins, recettes enseignées | réutiliser la sauvegarde de la forge (`SmithOrderSave`) pour un autre carnet |
| `NPC/HunterBrain` | Le métier de chasseur : chasse de l'aube, camp, livraisons, battue, soirée au feu (Rurik) | une IA qui **simule** la chasse (pister, viser, tirer) sans viser vraiment, et tire de vraies flèches pendant la battue |
| `NPC/HuntLines` | Les phrases du chasseur | |
| `Village/HuntingCamp` | Le camp des chasseurs : réserve de gibier, étal, tannage et fumage, primes, pistes, livraisons | des primes **propres à chaque joueur** (copie de la prime + compteur) |
| `NPC/ElderBrain` | L'Ancien : le Livre, le tour du village, le banc, la cloche, les légendes du soir, l'arbitrage des duels (Aldric) | un PNJ qui **écoute** des événements statiques (page écrite, villageois sauvé, cloche, concours) |
| `NPC/ElderLines` | Les phrases de l'Ancien et ses **légendes** (de vrais indices) | des données (`ElderLegend`) rangées à côté du texte |
| `Village/VillageChronicle` | Le Livre du village : les grands événements, écrits dans l'état du monde | une clé par événement pour ne **jamais** l'écrire deux fois |
| `Village/VillageReputation` | La réputation de chaque joueur auprès de tout le village, ses titres et leurs effets | une valeur **calculée** (moyenne des confiances + exploits), gardée une seconde en cache |
| `Village/ClanRegistry` | Le registre des clans (fonder, quitter, membres) | des données partagées par tous les joueurs, prêtes pour un serveur |
| `Village/AlarmBell` | La cloche d'alarme : abri pour tous, appel aux braves | un état **global** (`AlarmBell.Alarm`) lu par toutes les activités des villageois |
| `NPC/CommonerBrain` | Les villageois sans boutique : fermier, bûcheron, lavandière, enfants (Hugo, Brann, Maëlle, Pip, Lune) ; les nouvelles qui circulent | **un seul cerveau**, le métier choisi par un réglage (`trade`) : un nouveau villageois ne demande pas de code |
| `NPC/CommonerLines` | Les phrases des villageois | |
| `Village/VillageField`, `Village/Woodpile` | Le champ et ses parcelles (aider ou voler `[E]`), le nid du poulailler (`ChickenCoop` : acheter ou prendre les œufs), le lait ; le tas de bois (vendre son bois `[E]`) | un stock **visible** (plants qui grandissent, bûches affichées selon le stock) |
| `Village/FarmAnimal` | Les animaux du village : poules, coq, chien (compagnon d'expédition), vache, âne (charrette), chat ; abri, proies des loups, caresses | un animal **sans** `NPCAgent` : un petit `Update` suffit ; un seul composant, l'espèce choisie par `kind` |
| `Village/PerchedBird` | Les oiseaux d'Aldric (ils s'envolent) | un signe de danger **visible**, sans message |
| `NPC/AnimalLines` | Les phrases autour des animaux (maîtres, caresses) | |
| `Village/ElderLectern` | Le pupitre du Livre (`[E]`, même sans l'Ancien) | séparer le **lieu** de la **personne** (comme l'étal et le marchand) |
| `Village/DuelArena` | Le cercle de duel (entraînement en solo) et `DuelRules`, les règles du duel officiel | une **machine à états** (rassemblement, compte à rebours, combat) |
| `Village/VillageFestival` | La fête tous les 7 jours et le concours de tir | un calendrier **calculé** (rien à sauvegarder) |
| `Village/FestivalDecor`, `Village/ArcheryTarget` | Les tables de la fête ; la cible du concours | `SetActive` selon l'heure ; une cible qui reçoit les flèches (`IDamageable`) |
| `Survival/HerbPlant` | Une plante à cueillir qui repousse (certaines seulement la nuit) | un temps exprimé en **heures de jeu** (`NPCAgent.Now`) plutôt qu'en secondes |
| `Village/Smithy` | L'atelier : réserve de matières, foyer, carnet de commandes, prix des services | un carnet de commandes **sauvegardé** (`SmithOrder` → `SmithOrderSave`) |
| `Village/Merchant` | L'étal : stock réel, prix, achat / vente | séparer le **lieu** (l'étal) de la **personne** (le PNJ) |
| `Animation/CharacterActions` | Annonce chaque action (ramasser, manger, couper…) | les **événements** pour séparer le jeu de son affichage |
| `Animation/AnimatorBridge` | Transmet les actions à l'Animator Unity | `Animator.SetTrigger`, paramètres tolérants (voir [05_ANIMATIONS.md](05_ANIMATIONS.md)) |

---

## Recettes pratiques

### Ajouter un objet (méthode Unity « normale », avec des assets)

1. Dans la fenêtre *Project* : `Assets/_IMAGINE/ScriptableObjects/Items` > clic droit > **Create > IMAGINE > Objet**.
2. Nomme-le `Objet_HacheEnFer`, remplis : `id = hache_fer`, `displayName = Hache en fer`, `category = Tool`, `toolType = Axe`, `toolTier = 2`, `damage = 15`…
3. Crée sa recette : **Create > IMAGINE > Recette**, `result = Objet_HacheEnFer`, ajoute les ingrédients, `requiredStation = Workbench`.
4. Ajoute la recette à la liste `knownRecipes` du `CraftingSystem` du joueur.

> Dans la scène de test, tout le contenu est créé par code dans `World/GameContent.cs` (pour fonctionner sans assets). Pour un essai rapide, tu peux aussi ajouter ton objet directement là, en copiant une ligne existante.

### Ajouter une ressource récoltable

Sur n'importe quel modèle 3D (avec un collider) : **Add Component > ResourceNode**, puis choisis la `resource` (l'ItemData donné), le `bestTool`, le `requiredTier`… C'est tout.

### Ajouter un monstre

1. Crée un GameObject avec un modèle 3D.
2. Ajoute **CharacterController** (règle `Height`, `Radius`, `Center` pour englober le modèle), **Health**, **MonsterAI**.
3. Règle vitesse, dégâts, détection et la table de butin (`loot`) dans l'Inspector.
4. Glisse-le dans `Prefabs/Monsters` pour en faire un **prefab** réutilisable.

### Ajouter un bâtiment

1. Crée le modèle avec son **pivot au sol** (un GameObject vide parent, le modèle en enfant posé dessus).
2. Fais-en un prefab dans `Prefabs/Buildings`.
3. **Create > IMAGINE > Bâtiment** : glisse le prefab, indique la `size` et le `cost`.
4. Ajoute-le à la liste `buildings` du `BuildingSystem` du joueur.
5. Bonus : ajoute un composant `CraftingStation` au prefab → il devient une station de fabrication.

### Ajouter un objet interactif (coffre, porte, PNJ…)

Crée un script qui implémente `IInteractable` :

```csharp
using UnityEngine;

namespace Imagine
{
    public class Coffre : MonoBehaviour, IInteractable
    {
        private bool ouvert;

        public string Prompt => ouvert ? "Fermer le coffre" : "Ouvrir le coffre";
        public bool CanInteract => true;

        public void Interact(PlayerInteractor player)
        {
            ouvert = !ouvert;
            MessageLog.Add(ouvert ? "Le coffre grince en s'ouvrant." : "Coffre fermé.");
        }
    }
}
```

Mets-le sur un objet avec un collider : le joueur verra « [E] Ouvrir le coffre » en s'approchant. Aucun autre script à modifier.

---

### La sauvegarde : ce qu'il faut savoir

- Chaque objet (`ItemData.id`) et bâtiment (`BuildingData.id`) a un **identifiant texte unique**. La sauvegarde n'enregistre que ces id.
- Au chargement, `ContentRegistry` retrouve l'objet à partir de son id. **Tout nouvel objet doit être enregistré** dans le registre (c'est fait automatiquement pour le contenu de `GameContent`). Avec tes propres assets, crée une liste de tous tes objets (par ex. un ScriptableObject « Bibliothèque ») et appelle `ContentRegistry.Register` au démarrage.
- **Ne renomme jamais un id** une fois que des joueurs ont des sauvegardes.
- Pour sauvegarder une nouvelle donnée (ex. niveau du joueur) : ajoute un champ dans `PlayerSave` (SaveData.cs), remplis-le dans `SaveSystem.Save`, relis-le dans `SaveSystem.Load`.
- Le fichier est lisible : ouvre-le via **IMAGINE > Sauvegarde > Ouvrir le dossier des sauvegardes** pour voir ce qui est enregistré.

### Ajouter de la nourriture

Un objet `Consumable` avec `hungerRestore` et/ou `thirstRestore` (et éventuellement `healAmount`). Pour la cuisiner : une recette avec `requiredStation = Campfire`.

## Conventions de code du projet

- Tout le code est dans le namespace `Imagine` (évite les conflits avec les packages de l'Asset Store).
- Un script = une responsabilité. Si un script dépasse ~300 lignes, découpe-le.
- `[SerializeField] private` plutôt que `public` quand un champ ne doit être modifié que dans l'Inspector.
- On récupère les composants **une fois** (`Awake`/`Start`) et pas dans `Update`.
- Pas de `GameObject.Find("...")` par nom dans `Update` : c'est lent et fragile.
