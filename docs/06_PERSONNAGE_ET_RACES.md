# 06 — Création du personnage et races

Au premier lancement, le jeu se met en pause et affiche l'**écran de création** en 3 étapes :

```
[1. Pseudo] → [2. Race] → [3. Apparence] → « Entrer dans le monde »
```

Le personnage est ensuite enregistré dans `imagine_profile.json`, dans le même dossier que les sauvegardes (menu *IMAGINE > Sauvegarde > Ouvrir le dossier des sauvegardes*). Aux lancements suivants, il est chargé directement.

> **Règle d'or : personne n'a de pouvoir au départ.**
> Chaque race a seulement un **instinct** : de petits avantages et défauts naturels, toujours actifs.
> Les capacités spéciales (souffle de feu, rage, pièges…) sont des **apprentissages de prédilection**, à acquérir plus tard en jouant.

## 1. Le pseudo

- 3 à 16 caractères : lettres (accents permis), chiffres, `_` et `-`. Pas d'espace, au moins une lettre.
- Refusés :
  - les noms réservés : Admin, Modo, Serveur, les PNJ, les légendes comme Fenrir…
  - une petite liste de grossièretés.
- Le bouton **Pseudo au hasard** propose un nom dans le style de la race choisie (à l'étape 2, la race par défaut est Humain).
- Le pseudo est **définitif**.
- Règles dans `Character/NameRules.cs`.

🌐 En multijoueur, le serveur vérifiera en plus que le pseudo n'est pas déjà pris, et refera toutes ces vérifications.

## 2. Les races et leur instinct

| Race | Instinct | ▲ Avantages | ▼ Défauts | Apprentissages de prédilection |
|---|---|---|---|---|
| **Humain** | du bâtisseur | construction −15 %, achat −10 %, vente +10 %, usure des outils −15 % | aucun avantage au combat ni à la récolte | Commerce, Architecture, Diplomatie de clan |
| **Elfe** | sylvestre | bois +25 %, baies +25 %, récupération d'endurance +20 %, repéré 20 % moins loin | PV −10 % | Arc, Herboristerie, Discrétion |
| **Nain** | de la roche | pierre et minerai +25 %, PV +15 % | vitesse −8 %, saut −15 % | Forge de maître, Minage profond, Ingénierie |
| **Orc** | guerrier | dégâts avec arme +15 %, à mains nues +50 %, PV +10 % | achat +15 %, faim +15 % | Rage, Armes lourdes, Intimidation |
| **Feral – Loup** | de meute | course −20 % d'endurance, endurance max +10 % | PV −5 % | Pistage, Hurlement de meute, Course d'endurance |
| **Feral – Renard** | rusé | butin +30 %, repéré 30 % moins loin | PV −15 % | Pièges, Crochetage, Esquive |
| **Feral – Ours** | du colosse | PV +25 %, mains nues +60 %, baies +50 %, armure naturelle 5 % | vitesse −10 %, faim +25 % | Charge, Résistance au froid, Pêche |
| **Feral – Chat** | félin | saut +30 %, vitesse +8 %, excellente vision de nuit | PV −15 %, soif +15 % | Escalade, Acrobaties, Attaque surprise |
| **Drakéide** | draconique | armure naturelle 8 %, dégâts subis la nuit −15 % | soif +25 %, endurance max −10 % | Souffle de feu, Cœur de braise, Sens des légendes |

Tous les Ferals partagent aussi :
- **Carnivore** : la viande nourrit 30 % de plus, les baies 30 % de moins. L'Ours est omnivore : les baies le nourrissent normalement.
- **Vision nocturne** : la nuit paraît plus claire.

### Où chaque bonus est appliqué

Il n'y a pas d'exception dans le code : chaque système demande l'instinct du joueur avec `PlayerRace.Of(...)`.

| Bonus | Script |
|---|---|
| PV max, vitesse, saut, endurance, faim, soif | `PlayerRace.Apply` (une seule fois) |
| Armure naturelle | `PlayerEquipment.RefreshStats` (ajoutée à l'armure portée) |
| Dégâts (arme / mains nues) | `PlayerEquipment.Damage` |
| Usure des outils | `PlayerEquipment.WearMainHand` |
| Viande / baies | `PlayerEquipment.Consume` |
| Bois, pierre, minerai | `ResourceNode.Hit` |
| Baies cueillies | `BerryBush.Interact` |
| Prix au marché | `Merchant.BuyPrice` / `SellPrice` |
| Coût des constructions | `BuildingSystem.CostOf` |
| Distance de repérage | `MonsterAI` (rayon de détection) |
| Butin | `MonsterAI.DropLoot` (selon le vainqueur) |
| Dégâts subis la nuit | `Health.damageTakenMultiplier` (mis à jour par `PlayerRace`) |
| Vision nocturne | `DayNightCycle` (exposition de la caméra) |

## 3. L'apparence

L'étape se fait dans cet ordre :

1. **Le genre** : Homme ou Femme. Une femme est un peu plus fine et un peu plus petite en moyenne, avec un bassin plus large.
2. **Un modèle par défaut** de ce genre, comme point de départ : 2 modèles Homme et 2 modèles Femme par race.
3. **La personnalisation** du modèle choisi :
   - teinte de peau, de fourrure ou d'écailles ;
   - couleur des yeux (celle de la race, ou noirs, bruns, noisette, verts, bleus, gris, ambre) ;
   - coiffure (courts, longs, queue de cheval, rasés) et couleur des cheveux (sauf Drakéide) ;
   - barbe (Humain, Nain, Orc ; possible aussi pour une femme naine, par exemple) ;
   - couleur de la tunique et du pantalon ;
   - taille (±6 %) et carrure (mince à robuste, ±10 %).

Changer de genre **garde les retouches** : seule la barbe est retirée en passant à Femme. Le bouton **Annuler les retouches** revient au modèle par défaut.
- **Les traits de race sont automatiques :**
  - oreilles pointues (Elfe), défenses (Orc), cornes, écailles et queue (Drakéide) ;
  - museau, oreilles et queue (Ferals) ;
  - taille et carrure.
- Tout le monde commence avec la même **tunique de toile** : on ne commence avec rien.

Le modèle est construit par `ModelFactory.BuildHumanoid`, avec les formes simples actuelles. Avec de vrais modèles 3D, il suffira de changer `PlayerAppearance.Rebuild` pour qu'il crée le prefab de la race. Le reste du jeu ne change pas.

## 4. Les fichiers

| Fichier | Rôle |
|---|---|
| `Character/RaceData.cs` | Fiche d'une race (ScriptableObject) + `RaceInstinct` (les multiplicateurs) |
| `Character/RaceCatalog.cs` | Les 9 races du jeu, créées par code. **C'est ici qu'on règle l'équilibrage.** |
| `Character/CharacterAppearance.cs` | L'apparence choisie (couleurs, coiffure, barbe, taille) |
| `Character/PlayerProfile.cs` | Le profil (pseudo, race, apparence) et son enregistrement `imagine_profile.json` |
| `Character/NameRules.cs` | Règles du pseudo + noms au hasard |
| `Character/PlayerRace.cs` | Applique l'instinct ; `PlayerRace.Of(x)` pour le lire n'importe où |
| `Character/PlayerAppearance.cs` | Construit le modèle visible ; `ApplyProfile` applique un profil complet |
| `Character/CharacterCreator.cs` | L'écran de création (IMGUI) |

## 5. Tester

- Menu **IMAGINE > Sauvegarde > Recréer mon personnage**. Deux choix :
  - **Personnage seulement** : la partie en cours (inventaire, position, constructions) est gardée ;
  - **Personnage + partie** : on repart de zéro.
- Pour tester rapidement une race : crée-la, puis vérifie dans l'Inspector du joueur les valeurs de `Health`, `SurvivalStats` et `PlayerMovement`.

## 6. Ajouter une race

1. Dans `RaceCatalog.Create()`, copie le bloc d'une race existante.
2. Donne-lui un **id unique**, à ne jamais changer ensuite : il est enregistré dans les profils.
3. Règle son instinct, sa silhouette, ses couleurs et ses 4 modèles (`Presets`).
4. Si c'est une nouvelle famille, ajoute son nom dans `RaceCatalog.FamilyOrder`.

## 7. Pour la suite

- **Système d'apprentissage** : débloquer les apprentissages de prédilection en jouant. Une race apprendra plus vite ses capacités de prédilection.
- **Changer d'apparence** chez un PNJ du village (coiffeur, tailleur) contre de l'or. Le pseudo et la race restent définitifs.
- **Clans par race**, quêtes propres à chaque race, villages d'origine.
- **Multijoueur** : profil stocké sur le serveur, pseudo unique vérifié par le serveur.
