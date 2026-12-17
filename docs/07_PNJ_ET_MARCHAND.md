# 07 — Les PNJ et les marchands

Les PNJ d'IMAGINE **vivent leur journée tout seuls**, sans script et sans IA en ligne.
Les premiers PNJ sont deux **marchands**. Ils tiennent leur étal, mangent, boivent au puits, dorment, et partent se réapprovisionner quand leur stock est épuisé.

| | **Elva**, marchande | **Borin**, armurier |
|---|---|---|
| Race | Humaine | Nain (petit, large, barbu) |
| Vend | Potions, outils en pierre, lingots, gourdes, viande cuite | Massues, épées en fer, pioches en fer, armures de cuir |
| Personnalité | Bavarde, plutôt généreuse, un peu peureuse, travailleuse | Solitaire, avare, courageux, assez travailleur |
| Maison | Sud-est du village | Sud-ouest, près de la forge |
| Ce que ça change | Mange et passe ses soirées au feu de camp, interpelle souvent les clients, prix doux | Mange et passe ses soirées chez lui, prix plus chers, attend que la moitié de ses articles soient épuisés avant de partir |
| Voyages | Carrière, forêt, village de Brumeval (hors carte) | Carrière (**jusqu'au fond**, chez les loups), camp des chasseurs de la forêt |

Tout tourne sur le PC, sans connexion, et coûte très peu en performances.

---

## 1. Le principe : besoins + personnalité + activités

Chaque PNJ a :

| Élément | Exemple chez Elva | Script |
|---|---|---|
| **Besoins** qui évoluent avec l'heure du jeu | faim, soif, fatigue (0 = satisfait, 1 = urgent) | `NPCAgent` |
| **Personnalité** (4 traits de 0 à 1) | bavarde, plutôt généreuse, un peu peureuse, travailleuse | `NPCPersonality` |
| **Activités** notées en permanence | dormir, tenir l'étal, manger, voyager, fuir… | `NPCActivity`, `MerchantBrain.Activities` |
| **Répliques** (modèles de phrases) | « Ah, Kael ! Mon client préféré ! » | `NPCLines` |
| **Confiance** envers chaque joueur | monte quand on commerce, chute quand on la frappe | `NPCAgent` |

**Le choix de l'activité.** Environ toutes les secondes, le PNJ donne une note à chaque activité, puis il fait celle qui a la meilleure note. C'est ce qu'on appelle une « IA utilitaire ».

| Activité | Note | Quand |
|---|---|---|
| Fuir | 2 | Un monstre est proche (urgence) |
| Se soigner | 1,6 | Elle est blessée (urgence) |
| Dormir | 1 | La nuit |
| Voyager | 0,95 | Un voyage est prévu pour ce matin ; ne s'interrompt pas, sauf urgence |
| Manger / boire | 0,7 à 0,9 | Faim ou soif, ou heure du repas |
| Tenir l'étal | 0,6 à 0,7 | Heures d'ouverture |
| Soirée | 0,4 | Entre la fermeture et le coucher |
| Flâner | 0,05 | Rien d'autre à faire |

**Les performances.** Il n'y a ni NavMesh ni requête réseau : un PNJ, c'est quelques additions par seconde. Un PNJ loin du joueur (plus de 60 m) réfléchit seulement toutes les 4 secondes.

> **[F3]** affiche au-dessus de chaque PNJ **ce qu'il pense** (« Tient l'étal — se repose sur son tabouret »), ses besoins et sa personnalité. C'est très pratique pour comprendre et régler son comportement.

---

## 2. La journée d'Elva

Une journée de jeu dure 12 minutes, soit 30 secondes réelles par heure de jeu.

| Heure (jeu) | Ce qu'elle fait |
|---|---|
| ~6h | Se réveille devant sa maison (maison sud-est du village) |
| ~7h | Va à l'étal en contournant le comptoir, **l'ouvre** et installe la marchandise |
| Journée | Range l'étal, compte son or, s'assoit si elle est fatiguée, croque une pomme ; interpelle les passants |
| Midi | **Pause repas** au feu de camp (elle est bavarde) ; l'étal affiche « De retour bientôt » |
| Soif | Va boire au **puits** |
| ~18h30 | **Ferme l'étal** |
| Soirée | S'assoit au feu de camp et raconte les rumeurs du village |
| 21h30 | Rentre chez elle et dort : le marché est fermé, « Reviens demain ! » |

Sa personnalité change ces horaires. Un marchand **travailleur** ouvre plus tôt et ferme plus tard. Un marchand **solitaire** mange et passe la soirée chez lui.

---

## 3. Le stock et les prix

- Chaque article a une **quantité** et une **quantité maximale** (`Merchant.ShopEntry`). Un article épuisé affiche **« Rupture de stock »**.
- Le prix suit le stock. Il vaut environ **1,4 ×** le prix de base quand il ne reste presque rien, et **0,9 ×** quand l'étal est plein.
- Les ressources vendues par les joueurs **remplissent son stock** si elle vend cet article. Elle rachète moins cher ce dont elle a déjà plein.
- Le prix final combine quatre facteurs :
  - le prix de base ;
  - le stock ;
  - l'**instinct de race** du joueur (Humain moins cher, Orc plus cher) ;
  - l'**humeur** d'Elva : un marchand avare est plus cher, un client fidèle a jusqu'à −10 %, un client mal vu paie +20 %, et un marchand généreux aide les débutants.

## 4. Le voyage de réapprovisionnement

1. **Décision.** Elle part quand le stock total passe sous un seuil, ou quand plusieurs articles sont en rupture. La personnalité compte : un avare attend la moitié des articles en rupture, un travailleur part plus tôt.
2. **La veille.** Elle annonce son départ. Une **rumeur** apparaît : « Elva partira demain matin vers la carrière ».
3. **L'heure du départ.** Elle part à l'aube ; une marchande peureuse attend le plein jour. Elle choisit la destination qui remplira le plus son étal :

| Destination | Ce qu'elle rapporte | Particularité |
|---|---|---|
| La carrière (nord-ouest) | Lingots de fer, pioches | Des loups rôdent près de la carrière |
| La forêt (est) | Haches, viande cuite | Des loups rôdent en lisière |
| Le village de Brumeval (sud) | Potions, gourdes, viande cuite | **Hors de la carte** : elle disparaît au bout de la route pendant 4 h de jeu |

4. **Le voyage**, en cinq étapes :
   - **Préparation** à l'étal : elle ferme, charge la charrette et attelle l'animal. Pour l'instant ce ne sont que les animations ; la charrette et l'âne viendront avec les animaux.
   - **L'aller** sur la route : elle est **exposée**, et les monstres peuvent l'attaquer.
   - **Sur place** : elle négocie et charge (1,5 h de jeu).
   - **Le retour** par la même route.
   - **L'arrivée** : elle décharge et annonce « **Nouvel arrivage chez Elva : … !** ».

Une marchande **peureuse** prend la **route sûre**, qui s'arrête à l'entrée de la carrière ou de la forêt, loin des loups. Une marchande **courageuse** va jusqu'au bout.

## 5. Les dangers et le sauvetage

- **Au village**, si un monstre approche, elle **ferme l'étal en urgence** et court s'enfermer chez elle. Elle ressort quand le danger est passé, et en parle au prochain client.
- **Sur la route**, les loups peuvent la **poursuivre** : `MonsterAI` cible maintenant le joueur **ou** un PNJ exposé.
  - Elle **fuit** et **appelle à l'aide**. Le message s'affiche à l'écran : « Elva appelle à l'aide sur la route de la carrière ! ».
  - **Sauvetage** : frapper le loup le détourne vers vous. Le tuer près d'Elva rapporte de **l'or** (8 à 25 selon sa générosité) et beaucoup de **confiance** (+0,3).
  - **Rattrapée** (sous 35 % de vie), elle perd **la moitié de sa marchandise**, qui tombe **sur la route** : les joueurs peuvent la ramasser… et la lui revendre. Elle rentre **blessée**.
  - **Blessée**, elle se repose chez elle **1 jour de jeu** et le marché reste fermé. Elle ne meurt **jamais** (`Health.cannotDie`).
- **Personne ne peut la frapper** (`Health.protectedFromPlayers`). Un joueur qui essaie fait baisser sa confiance (« Hé ! Range ça tout de suite ! »).

## 6. Les réactions aux joueurs

| Situation | Réaction |
|---|---|
| Un joueur approche (< 7 m) | Le regarde et **salue**. La phrase dépend de la confiance (froide, polie, chaleureuse), de la race (même race, Orc) et du moment (« Bonsoir ») |
| Client fidèle (confiance ≥ 0,35) | L'appelle par son **pseudo** |
| Le joueur a vaincu un monstre unique | « C'est toi qui as vaincu Fenrir ? Tout le village en parle ! » |
| Le joueur tient une arme | Commente son arme |
| Achat / vente | Remercie, et sa confiance monte (+0,03) |
| Un joueur passe près de l'étal ouvert | Une bavarde l'**interpelle** (« Potions à bon prix ! ») |
| Le joueur s'éloigne | **Au revoir** de la main |
| `[E]` quand l'étal est fermé | Explique pourquoi (voyage, blessure, pause, nuit) ou raconte une **rumeur** |

## 7. La sauvegarde

Ces informations sont enregistrées dans `imagine_save.json`, liste `npcs` :
- le stock ;
- la confiance envers chaque joueur ;
- la blessure ;
- le voyage prévu ;
- les besoins.

Un voyage **en cours** n'est pas repris : au chargement, le PNJ ressort de chez lui et reprend sa journée.

---

## 8. Créer un autre marchand

Chaque marchand est décrit par une **fiche** (`MerchantSetup`) dans `TestSceneBuilder`. Pour en ajouter un :

1. Écris une fonction sur le modèle de `ElvaSetup()` ou `BorinSetup()`.
2. Ajoute une ligne dans `CreateVillage` : `CreateMerchant(village, MaFicheSetup());`.

`CreateMerchant` construit tout le reste : l'étal, le corps animé et le cerveau.

| Réglage de la fiche | Effet |
|---|---|
| `id` | Doit être **unique** (sauvegarde) |
| `name`, `shopName`, `role`, `feminine`, `raceId` | Identité et titre de la boutique |
| `look` | Apparence. Pour un PNJ d'une autre race, pars d'un modèle de la race : `RaceCatalog.Find("nain").presets[0].ToLook(race)` (voir Borin) |
| `personality` | Traits de 0 à 1 : `talkative`, `greed`, `courage`, `diligence` |
| `maxHealth` | Vie (il ne meurt jamais, mais une vie plus haute résiste mieux aux loups) |
| `housePosition` | Une des maisons du village |
| `stallPosition`, `stallYaw` | Son étal (sans `stallYaw`, le comptoir regarde la place) |
| `canopyColor`, `crateColors` | Couleurs de la toile et des caisses |
| `wellSpot`, `campfireSpot` | Sa place au puits et au feu (différente pour chaque marchand, pour qu'ils ne se bousculent pas) |
| `stock` | Ce qu'il vend : `Sells(objet, prix, quantité, quantité max)` |
| `destinations` | Nom, route, route sûre, hors carte, heures sur place, objets rapportés |

Les réglages avancés se font directement sur le composant `MerchantBrain` :
- `baseOpenHour`, `baseCloseHour`, `sleepHour` : horaires ;
- `restockThreshold`, `emptyItemsToTravel` : quand partir ;
- `knockdownHealth`, `injuryDays` : convalescence.

Chaque marchand a **son propre** stock, sa confiance envers chaque joueur et ses voyages. Plusieurs marchands peuvent être en voyage en même temps.

**Ajouter des répliques.** Ajoute simplement des lignes dans `NPCLines`.

## 9. Créer un autre type de PNJ (villageois, enfant…)

1. Crée une classe qui hérite de **`NPCAgent`**, par exemple `VillagerBrain`.
2. Dans `SetupActivities()`, ajoute ses activités. Ce sont des classes qui héritent de `NPCActivity`, avec un `Score()` et un `Run()`.
3. Réutilise les outils du socle :
   - `WalkTo`, `FollowRoute`, `Do(action)`, `WaitSeconds`, `WaitGameHours` ;
   - `Hide` / `Show` (rentrer chez soi) ;
   - `Say`, `NearestThreat`, `TrustOf` / `AddTrust`.
4. Les animations de ses actions passent par `ActionType`, comme pour le joueur (voir [05_ANIMATIONS.md](05_ANIMATIONS.md)).

## 10. Ce qui viendra ensuite

- ☐ La **famille** d'Elva : un proche tient l'étal pendant son absence (stock réduit, sans rachat)
- ☐ La **charrette et l'âne** (modèles), avec les animaux du village
- ☐ Les **contrats** : escorte du marchand, recherche s'il tarde trop
- ☐ Les autres PNJ : villageois, enfants, animaux, forgeron, aubergiste, Ancien
- ☐ Les discussions et l'échange de rumeurs **entre PNJ**
- ☐ La **réputation au village**, partagée entre tous les PNJ
- ☐ 🌐 En multijoueur, le serveur fait vivre les PNJ, et tous les joueurs voient la même Elva
