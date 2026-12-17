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
├── PlayerCombat          ← clic gauche → frapper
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
                          └── NPCAgent        → parle au PNJ (MerchantBrain : boutique, rumeur, raison de la fermeture)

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
| `Combat/PlayerCombat` | Frapper | les interfaces |
| `AI/MonsterAI` | IA de monstre | la **machine à états** (`enum` + `switch`) |
| `Building/BuildingSystem` | Construction | `Raycast`, `CheckBox`, `Instantiate` |
| `UI/GameHUD` | Interface | `OnGUI` (prototype) |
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
| `Character/CharacterCreator` | Écran de création : pseudo, race, genre et apparence | une interface en étapes, le jeu en pause (`Time.timeScale`) |
| `NPC/NPCAgent` | Socle des PNJ : besoins, cerveau (activités notées), marche, confiance, maison | l'**IA utilitaire** (notes + coroutines) et l'héritage (`virtual` / `override`) — voir [07_PNJ_ET_MARCHAND.md](07_PNJ_ET_MARCHAND.md) |
| `NPC/MerchantBrain` | La journée, le stock, les voyages et les réactions des marchands (Elva, Borin…) | les classes `partial` et les classes imbriquées (une classe par activité) |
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
