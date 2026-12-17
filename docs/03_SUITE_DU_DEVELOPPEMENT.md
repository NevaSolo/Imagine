# Conseils pour continuer le développement

## 1. Apprendre efficacement

- **Modifie avant de créer.** Change une valeur, relance, observe. Puis modifie un script existant (ex. ajouter une recette). Puis seulement, crée ton propre script.
- **Un petit objectif par session** : « aujourd'hui, les loups font un son quand ils attaquent ».
- **Lis la Console** : la 1re erreur rouge indique le fichier et la ligne. Double-clic dessus pour ouvrir le code.
- **`Debug.Log("...")`** partout où tu as un doute : c'est l'outil n°1 pour comprendre ce qui se passe.
- Ressources : Unity Learn (gratuit), la doc officielle (https://docs.unity3d.com), et Claude pour t'expliquer un script ligne par ligne.

## 2. Sauvegarde ton travail avec Git (indispensable)

Un projet de cette taille **va** casser un jour. Git te permet de revenir en arrière.

1. Installe **GitHub Desktop** (le plus simple) ou Git.
2. Crée un dépôt dans le dossier de ton projet Unity, avec un `.gitignore` « Unity » (GitHub Desktop le propose ; le kit en contient aussi un).
3. Fais un *commit* à chaque étape qui marche : « Ajout de la faim », « Loups avec NavMesh »…
4. Pour les gros fichiers (modèles, textures), active **Git LFS**.

## 3. Vers un rendu réaliste

- Le projet utilise **HDRP** (photoréaliste, PC uniquement) pour profiter du pack *Book of the Dead*. Unités physiques : soleil ≈ 100 000 lux, lampe ≈ 800 lumens ; ciel, brouillard et exposition passent par des **Volumes** (`World/HdrpLighting.cs`).
- Si un jour il faut viser les consoles légères ou le mobile, il faudra repasser en **URP** (matériaux et lumières à convertir).
- Le réalisme vient surtout de : l'**éclairage** (skybox HDRI, *Volumes* de post-traitement : bloom, color grading, ambient occlusion), le **Terrain** avec de bonnes textures, la **végétation** dense, le **brouillard**.
- Assets gratuits de qualité : **Quixel Megascans** (via Fab), **Poly Haven** (textures, HDRI), **Mixamo** (personnages + animations gratuites), l'**Asset Store** (filtre « Free »).
- Les scripts du kit ne dépendent pas des formes : remplace la capsule par un modèle Mixamo, le cylindre par un arbre réaliste — `ResourceNode`, `MonsterAI` etc. restent identiques.

## 4. Améliorations prioritaires des systèmes

| Système | Amélioration | Comment |
|---|---|---|
| IA | Contourner les obstacles | Package **AI Navigation** : *NavMesh Surface* sur le sol, *Bake*, puis remplace le `CharacterController.Move` de `MonsterAI` par un `NavMeshAgent.SetDestination()` |
| Animation | Personnage animé | `Animator` + paramètres `Speed` et `Attack` réglés depuis `PlayerMovement` / `PlayerCombat` |
| Combat | Sensations (« game feel ») | Sons d'impact, particules, léger tremblement de caméra, petit temps d'arrêt (hit-stop) |
| Interface | Vraie UI | **UI Toolkit** : un écran d'inventaire avec icônes et glisser-déposer. Les systèmes ne changent pas, seule `GameHUD` est remplacée |
| Touches | Manette, remappage | Passer au **Input System** (nouveau système) quand tu seras à l'aise |
| Données | Tout en assets | Recréer le contenu de `GameContent.cs` en ScriptableObjects et un prefab de joueur |
| Sauvegarde | Persistance | Classes `[Serializable]` de sauvegarde + `JsonUtility.ToJson` → fichier dans `Application.persistentDataPath`. On sauvegarde les **`id`** d'objets, pas les objets |

## 5. Le multijoueur (à lire AVANT de te lancer)

### Le concept clé : l'autorité serveur

En multijoueur, **le serveur décide**. Le joueur *demande* (« je frappe cet arbre »), le serveur *vérifie* (est-il assez près ? a-t-il une hache ?) puis *applique* et *informe* tout le monde. Sinon, n'importe qui pourrait tricher et se donner 1000 lingots.

```
Client : clic → ServerRpc "Frapper(arbreId)"
Serveur : vérifie → Inventory.Add() → l'inventaire (NetworkVariable / liste réseau) se synchronise
Clients : reçoivent la mise à jour → l'interface se rafraîchit
```

C'est pour ça que le kit sépare déjà la **logique** (Inventory, Health, ResourceNode) de l'**affichage** (GameHUD) : la logique ira côté serveur.

### Quelle solution réseau ?

| Solution | Pour qui | Remarque |
|---|---|---|
| **Netcode for GameObjects** (Unity) | Débuter, jusqu'à quelques dizaines de joueurs | Officiel, bien documenté, s'intègre avec Unity Gaming Services (Relay, Lobby). **Recommandé pour commencer** |
| **Fish-Net** | Projets plus ambitieux | Gratuit, open source, très performant, bon pour serveurs dédiés |
| **Mirror** | Beaucoup de tutoriels | Mature, grosse communauté |
| **Photon Fusion** | Hébergement clé en main | Payant au-delà d'un seuil de joueurs |

Un vrai MMO (des centaines de joueurs dans un monde persistant) est un projet de studio. Vise d'abord **des serveurs de 10 à 50 joueurs** (comme Valheim, Rust ou ARK) : c'est déjà énorme et faisable.

### Étapes conseillées

1. Projet de test séparé : deux capsules qui se voient bouger (tutoriel officiel « Netcode for GameObjects – Get started »).
2. Hôte + client sur ton PC (*Multiplayer Play Mode* d'Unity 6 permet de lancer plusieurs joueurs dans l'éditeur).
3. Porter les systèmes dans cet ordre : déplacement → santé/dégâts → objets au sol → inventaire → récolte → crafting → construction → monstres (IA côté serveur uniquement).
4. Serveur dédié (build *Dedicated Server* d'Unity) + hébergement.

## 6. Clans

Données (côté serveur) :

```csharp
[System.Serializable]
public class Clan
{
    public string id;
    public string name;
    public string leaderPlayerId;
    public List<ClanMember> members;     // playerId + rang (Chef, Officier, Membre)
    public List<string> ownedBuildingIds; // bâtiments du clan
}
```

Fonctionnalités dans l'ordre : créer / inviter / quitter → rangs et permissions → chat de clan → bâtiments partagés (seuls les membres ouvrent les portes et coffres) → coffre de clan → territoires.

## 7. PvP : duel avec perte d'équipement

Règles conseillées pour que ce soit juste et amusant :

1. **Consentement** : un joueur envoie une demande, l'autre accepte (pas d'attaque surprise hors zones PvP).
2. **Mise visible** : les deux voient ce qui est en jeu (tout l'équipement porté, ou une mise choisie).
3. **Arène** : une zone de duel (cercle) ; sortir du cercle = abandon.
4. **Fin** : quand la vie du perdant tombe à 0 (ou 1 PV pour ne pas le tuer), le **serveur** transfère l'équipement.
5. **Anti-abus** : délai entre deux duels, pas de duel contre un joueur beaucoup plus faible, journal des duels.

Dans le code, ça s'appuie sur ce qui existe déjà : `IDamageable.TakeDamage` pour les coups, `Health.OnDied` pour détecter la fin, `Inventory.TakeSlot` / `Add` pour transférer l'équipement.

## 8. Garder la motivation

- Montre ton jeu tôt (amis, Discord, r/Unity3D) : les retours motivent et évitent de partir dans la mauvaise direction.
- Coupe les idées en petits morceaux. « Clans » est trop gros ; « créer un clan avec un nom » est une tâche.
- Le prototype moche mais amusant d'abord ; le joli ensuite.
