# 07 — Les PNJ : marchands, forgeronne, aubergiste, herboriste, chasseur, l'Ancien, les villageois et les animaux

Les PNJ d'IMAGINE **vivent leur journée tout seuls**, sans script et sans IA en ligne.
Les premiers PNJ sont deux **marchands**, une **forgeronne**, un **aubergiste**, une **herboriste**, un **chasseur**, **l'Ancien** et des **villageois** :
- les marchands tiennent leur étal, mangent, boivent au puits, dorment, et partent se réapprovisionner quand leur stock est épuisé ;
- **Tora, la forgeronne**, répare, forge sur commande et fond le minerai. Elle approvisionne aussi l'armurerie de Borin (voir [partie 8](#8-tora-la-forgeronne)) ;
- **Gaspard, l'aubergiste**, nourrit, loge et renseigne les joueurs. Son auberge est le lieu de vie du soir et l'abri du village (voir [partie 9](#9-gaspard-laubergiste)) ;
- **Ysolde, l'herboriste**, cueille, prépare des remèdes, soigne joueurs et villageois, et fournit Elva en potions de soin (voir [partie 10](#10-ysolde-lherboriste)) ;
- **Rurik, le chasseur**, chasse le gibier, tanne et fume au camp des chasseurs, propose des primes et fournit l'auberge en viande et Borin en cuir (voir [partie 11](#11-rurik-le-chasseur)) ;
- **Aldric, l'Ancien**, tient le **Livre du village** (l'histoire du monde), raconte des légendes qui sont de vrais indices, sonne la **cloche d'alarme**, enregistre les **clans**, arbitre les **duels** et organise la **fête** chaque semaine (voir [partie 12](#12-aldric-lancien)) ;
- les **villageois** : **Hugo** le fermier, **Brann** le bûcheron, **Maëlle** la lavandière et ses enfants **Pip** et **Lune**, (voir [partie 13](#13-les-villageois-hugo-brann-maëlle-pip-et-lune)) ;
- les **animaux** : les poules et le coq, **Croc** le chien, **Brune** la vache, **Pâquerette** l'ânesse d'Elva, **Mistigri** le chat de l'auberge et les oiseaux d'Aldric (voir [partie 14](#14-les-animaux-du-village)).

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
| **Activités** notées en permanence | dormir, tenir l'étal, manger, voyager, fuir… | `NPCActivity` ; communes : `VillagerActivities` ; du métier : `MerchantBrain.Activities` |
| **Répliques** (modèles de phrases) | « Ah, Kael ! Mon client préféré ! » | `NPCLines` |
| **Confiance** envers chaque joueur | monte quand on commerce, chute quand on la frappe | `NPCAgent` |

**Le choix de l'activité.** Environ toutes les secondes, le PNJ donne une note à chaque activité, puis il fait celle qui a la meilleure note. C'est ce qu'on appelle une « IA utilitaire ».

| Activité | Note | Quand |
|---|---|---|
| Défendre le village | 2,2 | Un monstre entre au village et le villageois est courageux et défenseur (Tora) |
| Fuir | 2 | Un monstre est proche (urgence) |
| Se soigner | 1,6 | Elle est blessée (urgence) |
| Dormir | 1 | La nuit |
| Voyager | 0,95 | Un voyage est prévu pour ce matin ; ne s'interrompt pas, sauf urgence |
| Manger / boire | 0,7 à 0,9 | Faim ou soif, ou heure du repas |
| Tenir l'étal | 0,6 à 0,7 | Heures d'ouverture |
| Soirée | 0,4 | Entre la fermeture et le coucher |
| Flâner | 0,05 | Rien d'autre à faire |

**Ce qui est commun, ce qui est propre au métier.** Tous les villageois qui ont un métier héritent de **`VillagerBrain`** : dormir, manger, boire, soirée, fuir, défendre, se soigner, voyager, saluer, récompenser un sauveteur, les prix selon la personnalité. Le métier n'ajoute que son **activité de travail** (tenir l'étal, travailler à la forge) et répond à quelques questions : de quoi manque-t-il, que rapporte-t-il de voyage, où décharge-t-il…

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
- le stock (marchands) ;
- la réserve de bois, de minerai et de lingots, le carnet de commandes, la caisse pour l'armurerie et la chaleur du foyer (forge) ;
- la confiance envers chaque joueur ;
- la blessure ;
- le voyage prévu ;
- les besoins.

Un voyage **en cours** n'est pas repris : au chargement, le PNJ ressort de chez lui et reprend sa journée.

---

## 8. Tora, la forgeronne

| | **Tora**, forgeronne |
|---|---|
| Race | Humaine, carrure solide, cheveux roux sombre en queue-de-cheval |
| Atelier | Autour de la **forge du village** (ouest de la place) : enclume, baquet d'eau, réserve de bois |
| Maison | Nord-ouest, à deux pas de la forge |
| Personnalité | Peu bavarde, honnête, **très courageuse**, très travailleuse |
| Ce que ça change | Se lève tôt (la forge doit chauffer), travaille vite, mange et passe ses soirées chez elle, **défend le village** avec son marteau |
| Voyages | La forêt (elle coupe son bois), la carrière (elle pioche son minerai) |

### Sa journée

| Heure (jeu) | Ce qu'elle fait |
|---|---|
| ~5h | Se réveille |
| ~6h | **Allume la forge** et actionne le soufflet. Le foyer met environ **1 h de jeu** à chauffer (les braises rougissent, la lueur monte) |
| Journée | Travaille ses commandes **par passes** : chauffer la pièce au foyer, la marteler à l'enclume, parfois la tremper dans le baquet. Sinon, elle forge pour l'armurerie, entretient le feu, examine ses outils |
| Midi | Pause repas chez elle : le feu retombe doucement |
| ~18h | **Couvre les braises** |
| 21h | Dort |

### Ses services (`[E]` sur Tora ou sur l'enclume, quand elle travaille)

| Onglet | Fonctionnement |
|---|---|
| **Réparer** | Vous lui confiez un objet usé et vous payez (environ 45 % de sa valeur pour une réparation complète). Vous le récupérez **remis à neuf** après 15 min à 1 h de jeu, selon l'usure |
| **Commander** | Épée en fer ou pioche en fer. Vous apportez **3 lingots** et vous payez la façon (25 ou 20 or). Il vous manque des lingots ? La forge les fournit, contre de l'or |
| **Fondre** | **3 minerais de fer → 1 lingot**, gratuitement : la forge garde le 3e minerai pour sa peine. Plusieurs fontes s'ajoutent à la même commande |
| **Vendre des matières** | Elle rachète bois, minerai et lingots. Elle paie **plus cher quand elle en manque** |
| **Mes commandes** | L'avancement (« 40 % — prête vers 14h30 ») et le bouton **Récupérer** |

- Au plus **3 commandes** par joueur à la fois.
- Les commandes n'avancent **que si la forge est chaude et que Tora travaille**. Blessée, en voyage, à court de bois : tout prend du retard.
- Quand une commande est finie, elle l'**examine**, puis vous **appelle** si vous êtes dans les parages (« Kael, ta hache est prête ! »). Sinon, elle vous le dit en vous saluant.
- **Objets uniques** : elle refuse d'y toucher tant que votre confiance n'est pas très haute (0,6). Ensuite, la réparation coûte trois fois plus. *Pour l'instant, les armes uniques sont incassables : cette règle servira quand elles s'useront.*

### L'atelier tourne aussi sans vous

- Sans commande de joueur, elle **forge ce qui manque à l'armurerie de Borin** (épées, pioches), avec ses propres lingots.
- Elle va **livrer** quand l'étal de Borin est ouvert : « Livraison pour toi, Borin ! » — « Pas trop tôt, Tora ! ». Le stock de Borin se remplit sans qu'il ait à voyager.
- Sinon, elle **fond sa réserve de minerai** en lingots.

### Ses matières premières

| Matière | Réserve (départ / max) | Utilité |
|---|---|---|
| Bois | 14 / 24 | Le feu en brûle **0,5 par heure** tant qu'il est entretenu |
| Minerai de fer | 4 / 12 | Fondu en lingots |
| Lingots de fer | 3 / 8 | Les commandes et l'armurerie |

1. Quand le bois ou le métal manque, elle **crie aux passants** : « Je rachète du bois pour la forge ! ».
2. Plus de bois du tout : la forge refroidit, elle attend à l'enclume et réclame du bois.
3. Elle annonce un **voyage pour le lendemain** : la forêt (bois) ou la carrière (minerai), selon ce qui manque le plus.
4. **Si des joueurs lui ont vendu ce qu'il fallait** pendant la nuit, elle **annule** le voyage. C'est vrai pour tous les villageois, marchands compris.

### Ses réactions

| Situation | Réaction |
|---|---|
| Votre arme ou armure équipée est sous 25 % d'usure | « Ta hache est en piteux état. Passe me voir avant qu'elle casse ! » |
| Une commande vous attend | Elle vous le dit en vous saluant, et l'onglet **Mes commandes** s'ouvre directement |
| Vous avez vaincu un monstre unique | « Rapporte-moi un morceau de sa carcasse, j'en ferai quelque chose ! » |
| Un monstre entre au village | Elle **l'affronte** (12 dégâts par coup). Sous 50 % de vie, elle se replie chez elle. Si vous tuez le monstre près d'elle, elle vous récompense |
| On la frappe | Elle se fâche, et sa confiance baisse |

---

## 9. Gaspard, l'aubergiste

| | **Gaspard**, aubergiste |
|---|---|
| Race | Humain, bon vivant, barbe grisonnante, grand tablier |
| Lieu | **Le Chaudron Fumant**, au nord-est de la place : une salle de 8 × 6 m avec un comptoir, une cuisine, deux tables et les portes des chambres. Il y **dort** |
| Personnalité | **Très bavard**, généreux, un peu peureux |
| Ce que ça change | Ouvre tard et ferme tard, raconte tout ce qui se passe au village, prix doux, ne défend pas le village (il l'abrite) |
| Voyages | Le camp des chasseurs, à l'entrée de la forêt (viande crue). Il ne va pas plus loin |

### Sa journée

| Heure (jeu) | Ce qu'il fait |
|---|---|
| ~7h | Se réveille dans sa chambre |
| ~8h | **Mise en place** : ouvre les volets, balaie, va remplir les gourdes au puits, allume le feu de la cuisine, **cuisine le plat du jour** (« Le ragoût est prêt ! »). Puis il ouvre |
| Journée | Sert les villageois attablés (il prend le plat à la marmite ou tire une chope au tonneau, puis l'apporte à table). Sinon, il essuie le comptoir, remue la marmite, balaie, compte la recette, raconte les nouvelles |
| 18h | **Allume les lanternes** |
| ~22h30 | Ferme : éteint les lanternes et le feu, range la salle |
| 23h | Dort |

### Ses services (`[E]` sur Gaspard ou sur le comptoir, quand l'auberge est ouverte)

| Onglet | Fonctionnement |
|---|---|
| **Manger** | **Repas chaud** (8 or) : faim +60, soif +35. **Plat du jour** (15 or, **6 parts par jour**) : faim +85, soif +45. Les deux donnent **« Bien nourri »** (24 h : la vie remonte doucement) ; le plat du jour donne en plus son bonus |
| **Chambre** | **Louer** (20 or, 3 jours ; louer encore prolonge). Vous **réapparaissez dans votre chambre** si vous mourez. **Dormir** : la nuit passe jusqu'à 7h (ou une sieste de 3 h le jour), vous êtes soigné et **« Reposé »** (24 h : l'endurance remonte 30 % plus vite). Impossible avec un monstre à vos trousses |
| **Provisions** | Viande cuite (12 or) et gourdes d'eau (6 or) pour les expéditions. Les gourdes sont remplies chaque matin au puits |
| **Vendre** | Il rachète **viande crue** et **baies**. Il paie plus cher quand son garde-manger est vide |
| **Rumeurs** | **Les nouvelles** (gratuites) : qui est en voyage, qui est blessé, le dernier monstre unique vaincu. **Un indice** (5 or, **offert aux habitués**) : des informations **vraies** sur le monde (le fer de la carrière, le cristal des ruines gardé par le golem, le loup aux yeux violets, l'autel du sud-ouest…), dans l'ordre |

**Les plats du jour** (un différent chaque jour) :

| Plat | Bonus |
|---|---|
| Ragoût du chasseur | La vie remonte vite pendant 12 h |
| Soupe aux herbes | La faim et la soif baissent 30 % et 20 % moins vite pendant 24 h |
| Pain chaud au miel | L'endurance remonte 50 % plus vite pendant 12 h |

Les bonus actifs s'affichent sous vos barres de vie (« Reposé 18h · Ragoût du chasseur 9h ») et sont sauvegardés (`PlayerBuffs`).
🌐 En multijoueur, dormir ne pourra pas faire passer la nuit pour tout le monde : il restera le bonus.

### Le garde-manger

- **16 portions** au départ, 30 au plus. Un repas en prend une, le plat du jour en prend 6 le matin, une viande cuite vendue en prend une.
- Une viande crue vendue = 2 portions, des baies = 1 portion.
- Garde-manger presque vide : il **crie aux passants** qu'il rachète de la viande, puis il annonce un **voyage au camp des chasseurs** pour le lendemain (annulé si des joueurs lui ont vendu de quoi cuisiner).

### Les villageois à l'auberge

- Le soir, les **bavards** (Elva…) viennent **boire un verre** à l'auberge au lieu du feu de camp. Ils discutent avec leur voisin de table (« Alors Borin, tu pars vers la carrière demain ? ») et recommandent parfois une tournée.
- À midi et le soir, un villageois peut aussi y **manger** (toujours pour un bavard, de temps en temps pour les autres).
- Quatre places : si tout est pris, le villageois mange ailleurs.
- **Danger** : l'auberge est **l'abri du village**. Un villageois qui est plus près de l'auberge que de chez lui s'y réfugie (« Vite, tous à l'auberge ! »).

### Ses réactions

| Situation | Réaction |
|---|---|
| Vous avez faim (moins de 30 %) | « Votre ventre gargouille d'ici ! Un repas chaud ? » |
| Vous êtes blessé (moins de 50 % de vie) | Il vous conseille une nuit dans un bon lit |
| Vous êtes un habitué (confiance ≥ 0,35) | Il vous accueille par votre nom, et les indices sont offerts |
| **Bagarre** : vous frappez quelqu'un dans l'auberge (ou lui) | « Pas de bagarre dans mon auberge ! » : grosse perte de confiance. Sous −0,3, **il refuse de vous servir** |
| Un monstre entre au village | Il se met à l'abri dans l'auberge, avec les villageois |

---

## 10. Ysolde, l'herboriste

| | **Ysolde**, herboriste |
|---|---|
| Race | Elfe, cheveux blonds, robe vert mousse |
| Lieu | Une maison **à l'est**, à l'orée de la forêt, avec son **officine** devant la porte (établi, chaudron, séchoir, étagère de fioles, sous un auvent) et son **jardin** clôturé juste à côté |
| Personnalité | Calme, honnête, **assez courageuse**, très travailleuse, peu bavarde |
| Ce que ça change | Se lève à l'aube pour cueillir, travaille vite, passe ses soirées chez elle (parfois à l'auberge), **va soigner les blessés** |
| Voyages | Chaque matin, la **cueillette** à l'orée de la forêt ; la **carrière** quand elle n'a plus de racines ; les **ruines du nord** les nuits de pleine lune |

### Les plantes (nouvelles ressources)

| Plante | Où | Repousse | Remarque |
|---|---|---|---|
| **Feuille d'argent** | Orée de la forêt (à l'est) et jardin d'Ysolde | 6 h | La base de presque tous les remèdes |
| **Racine amère** | Entre les rochers de la carrière, et jardin d'Ysolde | 12 h | Chez les **loups des rochers**, dont la morsure empoisonne |
| **Fleur de lune** | Au sud des ruines du nord, près du golem | 24 h | **Ne s'ouvre que la nuit** et brille. Rare et chère |

`[E]` sur une plante pour la cueillir (les Elfes en cueillent davantage). **Le jardin d'Ysolde n'est pas à vous** : si elle vous voit y cueillir, elle se fâche (confiance −0,12).

### Les remèdes

| Remède | Effet | Préparé avec |
|---|---|---|
| **Potion de soin** | +60 PV | 2 feuilles + 1 racine |
| **Tisane de vigueur** | Endurance +50 % de récupération, 12 h | 3 feuilles |
| **Onguent** | +15 PV, puis la vie remonte doucement, 6 h | 3 feuilles + 1 racine |
| **Antidote** | Guérit le poison et en protège 4 h | 1 feuille + 2 racines |
| **Élixir de nuit** | 8 h : on voit mieux la nuit et les monstres vous repèrent **deux fois moins loin** | 2 feuilles + 1 fleur de lune (son secret : il s'achète, il ne se commande pas) |

### Le poison

- Les **loups des rochers** de la carrière (35 % de chance par morsure) **empoisonnent** pendant 2 h de jeu.
- Le poison fait perdre de la vie, mais **ne tue pas** : il s'arrête à 10 PV. Il s'affiche en rouge sous vos barres.
- On en guérit avec un **antidote** ou chez **Ysolde**.

### Sa journée

| Heure (jeu) | Ce qu'elle fait |
|---|---|
| ~5h | Se réveille |
| ~6h | **Cueillette** à l'orée de la forêt (feuilles d'argent). Elle peut y croiser un loup : il faut la sauver ! Au retour, elle suspend les plantes au séchoir |
| Journée | **Ouvre l'officine**. De temps en temps, **arrose et récolte son jardin**. Prépare les remèdes **par passes** : broyer au mortier, remuer le chaudron (il bouillonne et luit), mettre en fiole. **Livre des potions de soin à Elva** quand son étal en manque. Sinon : broyer des herbes, ranger le séchoir, examiner ses fioles |
| ~19h | Ferme |
| 22h30 | Dort |
| **Pleine lune** (une nuit sur quatre) | Vers 21h30, elle part seule vers les **ruines du nord** cueillir la **fleur de lune**. Le golem n'est pas loin... |

**Elle soigne les villageois** : quand un villageois est blessé (Tora après un combat, un marchand attaqué en route), Ysolde, une fois le danger passé, va le **soigner chez lui** (« J'arrive ! »). Sa convalescence est **divisée par deux**.

### Ses services (`[E]` sur Ysolde ou sur son établi, quand elle y travaille)

| Onglet | Fonctionnement |
|---|---|
| **Remèdes** | Acheter ce qui est sur les étagères (stock limité, refait au chaudron) |
| **Soins** | Elle referme vos plaies et chasse le poison. **Gratuit sous 20 % de vie** |
| **Commander** | Vous apportez les plantes, elle prépare le remède (prêt quelques heures plus tard). L'avancement et le bouton **Récupérer** sont en bas de l'onglet. Au plus 3 préparations à la fois |
| **Vendre des plantes** | Elle rachète feuilles, racines et fleurs de lune, plus cher quand elle en manque. Une fleur de lune vendue = beaucoup de confiance |
| **Herbier** | Où pousse chaque plante. Avec assez de confiance (0,3), elle vous **apprend une recette** (20 or) : la **tisane de vigueur** (feu de camp : 3 feuilles + 1 gourde d'eau) ou l'**onguent** (établi : 2 feuilles + 1 racine). Les recettes apprises sont sauvegardées |

### Ses réactions

| Situation | Réaction |
|---|---|
| Vous êtes empoisonné | « Viens ici, laisse-moi regarder ça... C'est du poison ! » |
| Vous êtes blessé (moins de 50 %) | « Tu saignes. Assieds-toi, je m'en occupe. » |
| Vous avez une fleur de lune dans votre sac | « Tu as trouvé de la fleur de lune ?! » |
| Vous lui vendez souvent des plantes | Vous devenez un habitué : meilleurs prix, recettes enseignées |
| Vous cueillez dans son jardin (sous ses yeux) | Elle se fâche. Sous −0,3 de confiance, elle **refuse de vous servir** |
| Elle manque de plantes | Elle le crie aux passants, puis prévoit un voyage à la carrière (annulé si on lui en vend) |

---

## 11. Rurik, le chasseur

| | **Rurik**, chasseur |
|---|---|
| Race | Orc, queue de cheval noire, veste de cuir, pantalon vert forêt |
| Lieu | **Le camp des chasseurs**, dans la forêt de l'est, au bout du chemin. On y trouve une tente, un feu de camp, un séchoir à viande, des cadres à peaux, une table de découpe (son étal) et un poteau de trophées |
| Personnalité | **Solitaire**, bourru mais juste, **très courageux**, travailleur |
| Ce que ça change | Chasse à l'aube, mange et passe ses soirées à son feu (parfois à l'auberge), **défend son camp** contre les loups |
| Voyages | Chaque jour, **livre le village** (viande pour Gaspard, cuir pour Borin). Sans gibier ni viande, il part au **cœur de la forêt**, hors de la carte |

### Le gibier (nouveau)

| Animal | Où | Ce qu'il laisse |
|---|---|---|
| **Cerf** (4) | Au nord du camp, entre les grands arbres | 2-3 viandes crues, 1-2 cuirs, un **bois de cerf** une fois sur deux |
| **Lièvre** (6) | À l'orée, près du chemin | 1 viande crue, parfois un cuir |

Le gibier **n'attaque jamais** : il broute, se promène, et **s'enfuit** dès que vous approchez (un cerf vous repère à 14 m, un lièvre à 9 m). Il fuit aussi les loups. Il s'enfuit à toutes pattes quand il est blessé. Un autre revient quelques minutes après sa mort.
- Comme pour les monstres, un **Elfe** ou un **Renard** l'approche de plus près, et l'**élixir de nuit** aide aussi.
- La nuit, le gibier voit moins bien.
- Rapportez votre chasse : si la viande et la peau d'une bête que vous avez tuée **pourrissent au sol** (environ 3 h de jeu), Rurik le saura.

### L'arc (nouveau)

- **Arc de chasse** : 22 dégâts par flèche, un tir toutes les 1,1 s (plus lent que l'épée). Il s'achète chez Rurik (45 or) ou se fabrique à l'établi (4 bois + 1 cuir tanné).
- **Clic gauche** : la flèche part **vers le centre de l'écran**. Elle retombe un peu avec la distance (portée 45 m).
- Chaque tir **consomme une flèche**. Le nombre de flèches restantes s'affiche sous le viseur.
- Une flèche qui rate se plante dans le décor et **se ramasse une fois sur deux**.
- Les **flèches** s'achètent par lots de 10 chez Rurik, ou se fabriquent à la main : 1 bois + 1 pierre donnent 4 flèches.

### Les produits du camp (nouveaux)

| Objet | Effet / usage |
|---|---|
| **Viande séchée** | Faim +30, +5 PV. Se garde longtemps : idéale pour la route. Recette (que Rurik vous apprend) : feu de camp, 2 viandes crues + 1 bois → 2 |
| **Cuir tanné** | Pour l'arc et l'armure renforcée |
| **Bois de cerf** | Trophée de chasse, se revend bien |
| **Armure de cuir renforcée** | −35 % de dégâts (contre −25 % pour l'armure de cuir). Établi : 4 cuirs tannés + 2 crocs + 1 bois de cerf |

### Sa journée

| Heure (jeu) | Ce qu'il fait |
|---|---|
| ~6h30 | Se réveille sous sa tente |
| Aube | **La chasse** : il part vers le nord du camp. Pour chaque bête (deux au plus), il **piste**, s'approche à portée, **vise** et **tire** ; touchée, il la **dépèce** sur place. Puis il relève ses **collets** (un lièvre de temps en temps). Exposé, il peut croiser un loup ! |
| Journée | Au camp : **tanne les peaux** sur les cadres, **fume la viande** au séchoir, **taille des flèches**. Une fois par jour, **livre la viande à l'auberge** quand le garde-manger de Gaspard baisse, et **le cuir tanné à Borin** quand il manque une armure de cuir à l'armurerie. Sinon : surveiller la lisière, aiguiser son couteau, ranger le séchoir |
| ~18h30 | Soirée **à son feu de camp**. Un soir sur quatre, il va boire une bière à l'auberge, puis rentre avant de dormir |
| 22h | Dort sous sa tente |

Rurik est **ouvert** dès qu'il est au camp, réveillé, et ni à la chasse ni en train de se battre. On peut donc lui parler le soir au coin du feu.

**Gaspard n'a presque plus besoin de voyager** : c'est Rurik qui remplit son garde-manger. Quand Gaspard vient quand même au camp, il prend la viande dans la réserve de Rurik.

### Ses services (`[E]` sur Rurik ou sur sa table de découpe, quand il est au camp)

| Onglet | Fonctionnement |
|---|---|
| **Acheter** | Viande séchée, arc de chasse, flèches (par 10), cuir tanné |
| **Vendre** | Il rachète viande crue, cuir, crocs et bois de cerf, plus cher quand il en manque. Il **aime qu'on rapporte sa chasse** : confiance en plus, encore plus pour un trophée |
| **Tanner / Fumer** | Déposez jusqu'à 5 peaux (4 or chacune) ou 5 viandes crues (2 or chacune). C'est prêt **4 h** (tannage) ou **3 h** (fumage) plus tard, même s'il est parti. Au plus 3 dépôts à la fois |
| **Primes** | **Une prime par jour**, à tour de rôle : 3 loups (30 or), 1 cerf (18 or), 3 lièvres (12 or), 2 loups des rochers (45 or). Acceptez-la : seules les bêtes tuées **après** comptent. Une prime du jour est oubliée le lendemain si elle n'est pas remplie. Une prime remplie se réclame quand vous voulez (or + confiance) |
| **Pistes** | Où trouver le gibier et quand. Avec un peu de confiance (0,1), **ce qu'il a vu ce matin** (combien de cerfs, de lièvres, de loups autour du camp). Avec plus de confiance (0,25), il vous apprend la **viande séchée** (15 or) |

### La battue

Quand **au moins 2 loups** rôdent à moins de 24 m du camp, Rurik annonce une **battue** (au plus une tous les deux jours) :
- une **prime spéciale** apparaît : 2 loups abattus autour du camp le jour même, 30 or ;
- Rurik part lui-même à leur rencontre et **tire de loin**. Un loup touché le charge. Au camp, Rurik se bat au corps à corps ; ailleurs, il recule vers le camp. Après deux loups abattus, la forêt est tranquille.

**Les monstres uniques** : quand un monstre unique rôde dans sa forêt, Rurik le **signale** (une fois par jour), mais **ne l'affronte jamais seul**. Même au camp, il recule.

### Ses réactions

| Situation | Réaction |
|---|---|
| Vous avez abattu un monstre unique | « Ça, c'est de la chasse. Respect. » (confiance +0,05, une fois par exploit) |
| Vous portez des peaux, des crocs ou des bois de cerf | Il les remarque et propose de les racheter |
| Vous avez un arc en main | Un conseil de tir |
| Vous lui vendez votre chasse | Il apprécie : confiance en plus |
| Une bête que vous avez tuée **pourrit sur place** | Il grogne (confiance −0,04) et vous le reproche à la prochaine rencontre |
| Vous frappez quelqu'un **dans son camp** | Il est furieux (confiance −0,15). Sous −0,3, il **refuse de commercer** |
| Battue en cours | Il vous interpelle pour vous demander de l'aide, et vous félicite pour chaque loup |
| Il manque de viande ou de peaux | Il le crie aux passants. Sans viande ni gibier, il prévoit un voyage au cœur de la forêt (annulé si on lui vend de la viande) |

---

## 12. Aldric, l'Ancien

| | **Aldric**, l'Ancien |
|---|---|
| Race | Humain, très âgé : cheveux et barbe blancs, longue robe grise, un peu voûté, **une canne** |
| Lieu | La maison **au nord de la place**, au départ du sentier des ruines. Devant : **son banc**, **le pupitre** avec le Livre du village, et **la cloche d'alarme** |
| Personnalité | **Très bavard**, sage, **pas avare du tout**, **peureux**, lent (il marche à petits pas, et « court » à peine) |
| Ce que ça change | Il ne se bat jamais : il **sonne la cloche** et laisse les braves se battre. Il mange à l'auberge, passe ses soirées au feu de camp à raconter des histoires |
| Voyages | Aucun : il ne quitte pas le village |

### Sa journée

| Heure (jeu) | Ce qu'il fait |
|---|---|
| ~8h30 | Se lève **tard** |
| Matin | Au pupitre : il **lit** puis **écrit la page du jour** dans le Livre du village |
| Fin de matinée | **Le tour du village**, à petits pas : il s'arrête chez chaque villageois (le plus proche d'abord), lui demande des nouvelles et note ce qu'il apprend (qui est blessé, qui part demain, qui est en voyage). Ces **nouvelles du jour** se lisent dans le Livre |
| Midi | Mange **à l'auberge** (il est bavard) |
| Après-midi | Sur **son banc** : il **nourrit les oiseaux** (ils apparaissent autour du banc) et reçoit les visiteurs |
| Soir | Au **feu de camp** : il **raconte des légendes** à ceux qui l'écoutent (à moins de 14 m). Chaque légende entendue est **apprise** et s'écrit dans l'onglet « Légendes » |
| 22h | Dort |

À tout moment, si un **grand événement** arrive (monstre unique vaincu, villageois sauvé, battue, clan fondé...), il va à son pupitre l'**écrire** et l'**annonce à voix haute**.

### La cloche d'alarme

- Quand un monstre **entre au village** (à moins de 26 m du centre), Aldric **court sonner la cloche** (sauf si le monstre est juste à côté de lui : il fuit d'abord). N'importe quel joueur peut aussi la sonner (`[E]` sur la cloche).
- Tant qu'elle sonne, **tous les villageois qui l'entendent** (à moins de 55 m) **se mettent à l'abri**, chez eux ou à l'auberge, et n'en ressortent que quand elle s'est tue.
- Les **braves qui défendent le village** (Tora, Borin, et Rurik s'il est assez près) **accourent** pour se battre. Un monstre unique reste trop fort pour Rurik.
- La cloche se tait quand plus aucun monstre n'est au village (et au moins 20 s après).
- Sonner la cloche pour un vrai danger : tout le village vous en est reconnaissant (+0,02 de confiance chez chaque villageois). **Pour rien** : −0,03 partout, et Aldric vous gronde.

### Le Livre du village (`[E]` sur Aldric ou sur son pupitre)

Le Livre **se lit même quand Aldric n'est pas là**. Seuls les services qui le demandent en personne (fonder un clan, arbitrer un duel, raconter une légende, inscrire au concours) attendent son retour.

| Onglet | Fonctionnement |
|---|---|
| **Chroniques** | Les **nouvelles du jour** (son tour du village) et **toutes les pages du Livre**, les plus récentes d'abord : monstres uniques vaincus (par qui, quel jour), objets légendaires (premier porteur, puis chaque nouveau porteur), villageois sauvés, battues, voyages qui ont mal tourné, clans fondés, fêtes, concours, duels gagnés |
| **Légendes** | Les légendes d'Aldric : ce sont de **vrais indices** (voir plus bas). Celles que vous avez entendues sont résumées. Les autres, il peut vous les raconter (approchez-vous de lui). Certaines ne sont confiées qu'aux joueurs qui ont un **titre** assez haut |
| **Réputation** | Votre **titre** au village, votre **réputation** (de −100 % à +100 %), ce que le titre apporte, le titre suivant, et ce que pense **chaque villageois** |
| **Clans** | Fonder un clan (nom, devise, couleur de bannière), le quitter, et le **registre** de tous les clans |
| **Duels** | Les règles du **duel officiel**, les **duels d'entraînement** contre un villageois volontaire, et l'inscription au **concours de tir** de la fête |

### La réputation au village (nouveau)

Chaque villageois a sa **confiance** envers vous. La **réputation au village** en est la **moyenne**, plus un bonus pour les exploits écrits dans le Livre (+12 % par monstre unique vaincu, +3 % par sauvetage, battue ou concours gagné ; au plus +35 %).

| Titre | Réputation | Ce que ça change |
|---|---|---|
| **Indésirable** | ≤ −30 % | Tout le village se méfie : **prix +10 %** partout, accueil glacial, Aldric vous le dit en face |
| **Mal vu** | ≤ −10 % | Prix +5 %, Aldric vous fait **la morale** |
| **Voyageur** | le début | — |
| **Ami du village** | ≥ 15 % | **Prix −3 %** chez tous les villageois. Vous pouvez **fonder un clan**. La légende de l'autel oublié |
| **Défenseur** | ≥ 35 % | **Prix −6 %**. La légende des trois cristaux |
| **Héros de la vallée** | ≥ 60 % **et** un monstre unique vaincu (ou ≥ 80 %) | **Prix −10 %**, les villageois vous acclament, toutes les légendes |

Le titre s'ajoute à la confiance propre à chaque villageois (un client fidèle de Borin paie déjà moins cher chez Borin).

### Les légendes (de vrais indices)

| Légende | Titre requis | Ce qu'elle apprend |
|---|---|---|
| La cloche et l'auberge | — | La cloche appelle à l'abri et appelle les braves ; l'auberge est le refuge |
| Les loups des rochers | — | Les loups de la carrière empoisonnent ; l'antidote d'Ysolde se fait avec la racine amère |
| Le gardien des ruines | — | Le Golem des ruines du nord, les cristaux anciens (pioche en fer), le danger de la nuit |
| La fleur qui n'aime pas le soleil | — | La fleur de lune s'ouvre la nuit près des ruines ; l'élixir de nuit |
| Le Loup d'Ombre | — | Fenrir : certaines nuits, au fond de la forêt de l'est, plusieurs repaires possibles, disparaît à l'aube |
| L'autel oublié | Ami du village | Très loin au sud-ouest, un cercle de rochers sans chemin, une seule ouverture au nord-est, trois emplacements vides |
| Les trois cristaux | Défenseur | Trois cristaux anciens posés sur l'autel réveillent le Gardien de Cristal |
| Les porteurs de légende | Héros de la vallée | Les armes uniques n'existent qu'une fois et changent de main par le duel |

Pour ajouter une légende : une ligne de plus dans `ElderLines.Legends` (titre, titre requis, phrases, résumé).

### Les clans (nouveau)

- **Fonder** : il faut être **« Ami du village »** et payer **100 or**. Choisissez un **nom** (3 à 24 caractères, unique), une **devise** (facultative, 60 caractères) et une **couleur de bannière** (8 couleurs).
- Aldric **bénit** le clan, l'écrit au **registre** et dans le **Livre du village**.
- Ensuite, **tous les villageois** saluent les membres par le nom de leur clan (« Salut à toi, Nym du clan « Les Loups Gris » ! »).
- **Quitter** le clan : le dernier membre qui part dissout le clan.
- Les clans sont enregistrés dans **l'état du monde** (`imagine_world.json`), comme les monstres uniques : recharger une vieille sauvegarde ne les efface pas.
- 🌐 Multijoueur : inviter d'autres joueurs (`ClanRegistry.AddMember` est prêt), une bannière au-dessus des membres, plus tard le conseil des clans.

### Les duels

**Le duel officiel** (entre joueurs, arbitré par Aldric) — règles prêtes dans `DuelRules` :
1. les deux joueurs le demandent à l'Ancien, qui les place dans le **cercle de duel** (sud-ouest de la place) ;
2. il **bénit** le duel et compte « Trois... Deux... Un... » ;
3. celui qui tombe **sous 30 % de vie**, **sort du cercle** ou abandonne **a perdu** ;
4. **le perdant perd son équipement** (arme en main et armure), qui passe au gagnant. Une arme unique change de porteur officiel et le Livre l'écrit ;
5. personne ne meurt ; un monstre au village interrompt le duel (rien n'est perdu).

🌐 Il demande un deuxième joueur : il sera branché avec le multijoueur.

**Le duel d'entraînement** (solo) : mêmes règles, **sans rien perdre**.
- Les **volontaires** sont les braves qui défendent le village (**Tora**, **Borin**), s'ils sont libres, de jour (8h - 19h), pas trop loin. Il faut au moins 60 % de vie, et qu'ils ne vous détestent pas.
- Le volontaire va au cercle ; **entrez-y** (vous avez une minute). Aldric vient arbitrer.
- Pendant le combat, le villageois peut être frappé (seulement le temps du duel) et il frappe (moins fort qu'un monstre). Personne ne meurt.
- À la fin, **chacun retrouve sa vie d'avant**. Gagner : le respect de votre adversaire (+0,04) et une page du Livre. Perdre : rien.
- Fin aussi si vous sortez du cercle (perdu), au bout de 90 s (égalité), ou si un monstre entre au village.

### La fête du village (nouveau)

**Tous les 7 jours** (jour 7, 14, 21...). Aldric l'**annonce la veille** (et le matin même).
- La veille au soir, on installe **les tables et les guirlandes** sur la place ; on les range le lendemain.
- Toute la journée : **−10 %** chez tous les villageois.
- **Concours de tir** (10h - 18h), inscription auprès d'Aldric (il faut un arc) : **5 flèches** dans la cible de paille au sud de la place, en 2 minutes. Une flèche rapporte **1 point, +1 par tranche de 10 m** de distance (4 au plus). Il faut **battre le score de Rurik** du jour (de 9 à 16). Prix : **40 or**, un peu de réputation et une page du Livre. **Une tentative par fête.**
- Le soir, **tout le village** se retrouve **autour du feu de camp** (on trinque, on chante) et Aldric raconte ses légendes plus souvent.
- Le **conseil** hebdomadaire à l'auberge : plus tard.

### Ses réactions

| Situation | Réaction |
|---|---|
| Vous portez une **arme unique** | « Le Croc de Fenrir... Je l'ai vu une fois, dans ma jeunesse. » (une fois par arme) |
| Vous partez **vers les ruines à la tombée de la nuit** | Il vous crie de faire demi-tour (une fois par nuit) |
| Vous avez **sauvé un villageois** | À la prochaine rencontre, il vous remercie **au nom de tout le village** (+0,02 chez chaque villageois) |
| Un **exploit** à votre nom est écrit dans le Livre | Il vous félicite (une fois par exploit) |
| Votre **réputation est mauvaise** | Un sermon. **Très mauvaise** : tout le village se méfie de vous, et il vous le dit |
| Vous avez un **clan** | Il vous salue par le nom de votre clan |
| Un villageois **appelle à l'aide sur la route** ou **ne rentre pas** de voyage | Il vous demande d'aller voir (si vous êtes près de lui) |
| Vous **sonnez la cloche** | Merci si un monstre est là, une remontrance sinon |
| La fête est demain / aujourd'hui | Il l'annonce |

### La sauvegarde

- Le **Livre** et les **clans** sont dans l'état du monde (`imagine_world.json`) : ils ne reviennent jamais en arrière.
- Dans la sauvegarde d'Aldric : les légendes que chaque joueur a entendues, les remerciements à faire, les exploits déjà salués, qui a tenté le concours de la fête, la dernière fête annoncée.
- Le jour de la fête se calcule (pas besoin de le sauvegarder). Un duel en cours n'est pas repris au chargement.

---

## 13. Les villageois : Hugo, Brann, Maëlle, Pip et Lune

Ils n'ont pas de boutique, mais le village **dépend** d'eux. Un seul cerveau, `CommonerBrain`, pour tous : le réglage `trade` choisit le métier (`Farmer`, `Woodcutter`, `Washer`, `Child`). La vie commune (dormir, manger à l'auberge, fuir, défendre, saluer, la cloche, les soirs de fête) vient de `VillagerBrain`, comme pour les autres.

| | **Hugo**, fermier | **Brann**, bûcheron | **Maëlle**, lavandière | **Pip** et **Lune**, enfants |
|---|---|---|---|---|
| Maison | Sud-est, à côté de son champ | Nord-est de la place (la maison libre), son tas de bois à côté | Ouest de la place | Chez leur mère, Maëlle |
| Personnalité | Assez bavard, travailleur, peureux | Taiseux, très courageux, travailleur | Très bavarde (la commère) | Bavards, peureux |
| Ce que ça change pour toi | Ses légumes remplissent le garde-manger de l'auberge | Son bois chauffe la forge de Tora et le feu de camp | Elle te raconte ce que le village dit… de toi | Ils te suivent si tu es un héros |

### La journée de Hugo et son champ

- À l'aube, il **nourrit ses poules** (elles accourent vers le grain).
- Puis il travaille ses **6 parcelles** : **labourer** → **semer** → **arroser** (avec l'eau du puits) → **récolter**. Une parcelle met environ un jour et demi à mûrir ; sans arrosage depuis plus d'un jour, elle pousse deux fois moins vite.
- La récolte va dans son **panier** (au bord du champ). Panier plein, ou en fin de journée : il **livre l'auberge** (`Inn.AddSupplies`). Les **légumes** (nouvel objet) se mangent et se vendent aussi à Gaspard.
- **Récolter une parcelle mûre** `[E]` :
  - pendant que Hugo travaille au champ, c'est un **coup de main** : les légumes vont dans son panier, il te paie **3 or** ;
  - sinon, c'est un **vol** : tu gardes les légumes. Si un villageois te voit (18 m, Hugo de plus loin), il crie au voleur : confiance en baisse chez lui et chez Hugo, un peu chez tout le village, et Maëlle le racontera. Si personne ne voit, Hugo découvre le pillage le lendemain matin.
- **Croc**, son chien, le suit la journée et dort devant sa porte. Il **aboie** quand un monstre s'approche du village (à 45 m du centre) : une pré-alerte, avant la cloche. Frapper les poules ou le chien fâche Hugo (ils ne meurent pas).

### La journée de Brann et son bois

- Il part **couper du bois à l'orée de la forêt** (trois arbres à lui, à l'est). Là-bas, il est **exposé** : un loup peut l'attaquer, il fuit et appelle à l'aide, comme un marchand sur la route.
- Il rapporte son fagot sur **son tas** (20 bûches au plus ; les bûches visibles suivent le stock).
- Si la **forge de Tora** manque de combustible, il lui porte jusqu'à 6 bûches (une fois par jour).
- En fin de journée, il porte **2 bûches au feu de camp**. Sinon, le soir, les villageois remarquent que « le feu est maigre ».
- Tas plein : il fend des bûches devant chez lui.
- **Vends-lui ton bois** `[E]` sur le tas : **2 or la bûche**.
- Très courageux, il **défend le village** à la hache et peut être ton adversaire au **cercle de duel**.

### La journée de Maëlle et les nouvelles

- Le matin, elle porte l'**eau de l'auberge** (elle remplit les gourdes de Gaspard).
- Elle **lave** au baquet près du puits, **étend** le linge derrière sa maison, le **décroche** l'après-midi.
- Le reste du temps, elle **bavarde au puits** avec qui passe.
- **La commère** : elle connaît chaque nouvelle page du **Livre** d'Aldric, les vols, les pillages, les coups de main. Quand tu la croises, elle te dit d'abord **ce qu'on raconte sur toi**, puis la dernière nouvelle que tu n'as pas encore entendue d'elle. Elle ne te répète jamais deux fois la même chose.
- Quand Croc aboie, elle **appelle ses enfants**.

### Pip et Lune

- Ils jouent entre 9 h et 17 h 30 près de chez eux : **chat** (Pip court devant, Lune lui court après) et **duel pour rire** avec des bâtons (Pip gagne toujours, Lune « se rend »). Seuls, ils courent et sautent.
- Un joueur de rang **Héros** passe au village ? Ils le **suivent** un moment (une fois toutes les 5 minutes).
- Le soir, si **Aldric raconte ses légendes** au feu de camp, ils viennent l'écouter. Sinon, ils jouent devant la maison. Couchés à 20 h 30.
- Quand **Croc aboie** (à moins de 50 m), ils rentrent en courant et ne ressortent que quand le calme est revenu (ni aboiement, ni cloche, ni monstre près de la maison).
- Ils mangent à la maison, ne se battent jamais et ne font pas de duel.

### Tout le monde

- Un **duel** commence au cercle : ils viennent former la foule autour et encouragent (`Cheer`).
- Quelqu'un tire au **concours de la fête** : ils regardent depuis le côté de la ligne de tir.
- Aldric les salue pendant son tour du village.

### La sauvegarde

Dans la sauvegarde de chacun (`NPCSave.notes`) : les parcelles (étape, pousse, dernier arrosage), le panier et les pillages non découverts (Hugo) ; le tas de bois et le dernier feu nourri (Brann) ; les nouvelles déjà racontées à chaque joueur (Maëlle) ; les tâches déjà faites aujourd'hui. Le linge est rentré au chargement.

### Ajouter un villageois

Pas de code : dans `TestSceneBuilder.CreateCommoners`, crée-le avec `CreateVillager<CommonerBrain>(…)`, choisis son `trade` et donne-lui ses lieux (champ, tas de bois, baquet, coin de jeu…). Un **nouveau métier** (meunier, berger…) : ajoute une valeur à `CommonerTrade`, une activité dans `CommonerBrain.Activities.cs` et ses phrases dans `CommonerLines`.

---

## 14. Les animaux du village

Un seul composant, `FarmAnimal`, pour tous : le réglage `kind` choisit l'espèce. Ce ne sont pas des PNJ (pas de `NPCAgent`) : un petit cerveau qui réfléchit deux fois par seconde suffit. Chacun a un **maître**, un **coin de jour** et un **abri pour la nuit**.

| Animal | Maître | Le jour | La nuit | Ce qu'il apporte |
|---|---|---|---|---|
| **Poules** (5) et le **coq** | Hugo | Picorent autour du poulailler, accourent au grain | Au poulailler | Un **œuf** par poule chaque matin ; le coq chante à l'aube |
| **Croc**, le chien | Hugo | Suit Hugo de loin | Devant la porte de Hugo | Aboie contre les monstres ; peut t'accompagner en expédition |
| **Brune**, la vache | Hugo | Broute dans son enclos, à l'est du champ | À l'étable | Le **lait**, trait chaque matin |
| **Pâquerette**, l'ânesse | Elva | Attachée au poteau près de l'étal | À l'écurie, près de la maison d'Elva | Tire la **charrette** pendant les voyages d'Elva |
| **Mistigri**, le chat | Gaspard | Près de l'âtre de l'auberge | Rôde entre l'auberge, le puits et le feu (il bondit sur les souris) | Ambiance : on le caresse |
| **Les oiseaux** d'Aldric | — | Picorent les miettes devant son banc | — | S'envolent quand tu arrives en courant, t'approches trop, ou qu'un monstre rôde |

### La ferme : œufs et lait

- Chaque matin, Hugo nourrit les poules, **ramasse les œufs** du nid, puis **trait Brune** (4 laits).
- Œufs et lait partent à l'auberge avec ses légumes. Les **Œufs frais** et le **Lait de Brune** sont deux nouveaux objets (ils se mangent et se boivent ; Gaspard les rachète).
- Nouveau plat du jour à l'auberge : l'**Omelette fermière** (la vie et l'endurance remontent un peu plus vite pendant 12 h).
- **Le nid** `[E]` (poulailler) : si Hugo est là, tu lui **achètes** les œufs (3 or pièce) ; sinon, tu les **prends**… c'est un vol, comme pour le champ (un témoin crie au voleur, Maëlle le raconte, sinon Hugo s'en aperçoit le lendemain).

### Croc, ton compagnon

- **Caresse-le** `[E]` (une fois par jour) et **donne-lui de la viande** (crue, cuite ou séchée, une fois par jour) : son **attachement** monte (affiché en %).
- À 60 % d'attachement, de jour : **« Emmener Croc en expédition »**. Il te suit partout et **aboie contre les monstres** qui approchent. Il rentre chez Hugo à la nuit tombée (ou si tu le lui dis `[E]`).
- Hors du village, les loups peuvent l'attaquer. Il ne meurt jamais : blessé, il rentre chez Hugo et se repose une journée.
- Le frapper fait chuter son attachement (et fâche Hugo).

### Les loups et les bêtes

- **Proies** : les poules hors du poulailler, Pâquerette sur la route avec Elva, Croc en expédition. Les autres animaux restent protégés.
- Une bête attaquée : son maître **appelle à l'aide** (« Au loup ! Mes poules ! »).
- **Tu tues le loup** : le maître te remercie (6 or pour une poule, 15 pour Croc ou Pâquerette, et une page dans le **Livre** d'Aldric pour ces deux-là).
- **Personne n'intervient** : une poule est **emportée** (une autre arrive au poulailler trois jours plus tard) ; Croc ou Pâquerette rentrent blessés.
- À la **cloche**, ou quand **Croc aboie**, toutes les bêtes rentrent à l'abri.

### Les joueurs et les bêtes

- **Caresser** Croc, Mistigri, Brune ou Pâquerette `[E]` : leur maître apprécie (un peu plus de confiance, une fois par jour) et il le dit s'il est là.
- **Frapper** un animal du village : aucun dégât, mais son maître se fâche, et le village un peu aussi.
- Pip et Lune viennent caresser Croc quand il passe près d'eux.

### La sauvegarde

Dans la sauvegarde de Hugo : les œufs du nid, les œufs et le lait à livrer, la dernière traite, les poules emportées (et le jour de leur retour), l'attachement de Croc à chaque joueur. L'âne et le chat repartent de leur coin au chargement.

---

## 15. Créer un autre marchand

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
- `workStartHour`, `workEndHour`, `sleepHour` : horaires (communs à tous les villageois) ;
- `restockThreshold`, `emptyItemsToTravel` : quand partir ;
- `knockdownHealth`, `injuryDays` : convalescence.

Chaque marchand a **son propre** stock, sa confiance envers chaque joueur et ses voyages. Plusieurs marchands peuvent être en voyage en même temps.

**Ajouter des répliques.** Ajoute simplement des lignes dans `NPCLines` (communes) ou `SmithLines` (forgeron).

## 16. Créer un autre type de PNJ

**Un villageois qui a un métier** (aubergiste, herboriste, chasseur, meunier…) : fais comme `BlacksmithBrain`.

1. Crée une classe qui hérite de **`VillagerBrain`**. Elle sait déjà dormir, manger, boire, fuir, se soigner, voyager et saluer.
2. Dans `SetupActivities()`, appelle `base.SetupActivities()`, puis ajoute **son activité de travail** : une classe qui hérite de `NPCActivity`, avec un `Score()` et un `Run()`.
3. Réponds aux crochets utiles :
   - `NeedsSupplies`, `SupplyNeed`, `FillCargo`, `StoreCargo` : ses voyages ;
   - `PrepareTrip`, `GoUnload`, `AnnounceArrival` : le départ et le retour ;
   - `OnTakeCover` : ce qu'il laisse en cas de danger ;
   - `GreetLine`, `WelcomeLine`, `PerceivePlayer`, `OnTalk` : ses échanges avec les joueurs.
4. Dans `TestSceneBuilder`, écris sa fiche (une classe qui hérite de `VillagerSetup`), puis crée-le avec `CreateVillager<TonCerveau>(village, fiche)`.

**Un villageois sans boutique** (fermier, enfant…) : utilise `CommonerBrain` (voir [partie 13](#13-les-villageois-hugo-brann-maëlle-pip-et-lune)). **Un animal** : voir `FarmAnimal` ([partie 14](#14-les-animaux-du-village)) : ajoute une valeur à `Kind` et sa fonction `Think…`. **Un PNJ vraiment à part** : hérite directement de **`NPCAgent`** et ajoute ses activités dans `SetupActivities()`.

Dans les deux cas, réutilise les outils du socle :
   - `WalkTo`, `FollowRoute`, `Do(action)`, `WaitSeconds`, `WaitGameHours` ;
   - `Hide` / `Show` (rentrer chez soi) ;
   - `Say`, `NearestThreat`, `TrustOf` / `AddTrust`.
4. Les animations de ses actions passent par `ActionType`, comme pour le joueur (voir [05_ANIMATIONS.md](05_ANIMATIONS.md)).

## 17. Ce qui viendra ensuite

- ☐ La **famille** d'Elva : un proche tient l'étal pendant son absence (stock réduit, sans rachat)
- ☐ La **charrette et l'âne** (modèles), avec les animaux du village
- ☐ Les **contrats** : escorte du marchand, recherche s'il tarde trop
- ◐ Les villageois et les animaux : fermier, bûcheron, lavandière, enfants ; poules, coq, chien, vache, âne et charrette, chat, oiseaux (fait). À venir : meunier, berger et ses moutons, les **saisons** du champ, un feu de camp qui **rapetisse vraiment** sans bois, les **sons** (coq, aboiements, meuglements), une **monture** pour le joueur
- ☐ L'Ancien : le **conseil** hebdomadaire à l'auberge, le **vrai duel** entre joueurs (multijoueur), les invitations dans un clan, la **bannière** au-dessus des membres, le son de la cloche, d'autres concours de fête (lancer de hache, course)
- ☐ Chasse : d'autres gibiers (sanglier qui charge, ours), les **vrais pièges** posés par le joueur, la **traque** (empreintes au sol), le **corps du gibier** à dépecer soi-même, les sons de l'arc
- ☐ Herboristerie : la **potion spéciale** à partir d'un trophée de monstre unique (croc de Fenrir), d'autres poisons (araignées), les **sons** du chaudron, la **vraie lune** dans le ciel (aujourd'hui : une nuit sur quatre)
- ☐ Auberge : les **sons** (brouhaha, chope posée), de **vraies chambres** (lit, coffre personnel), une **serveuse**, les jeux de taverne (dés, bras de fer)
- ☐ Forge : la **signature** du forgeron sur les objets (« C'est moi qui l'ai forgée ! »), les **améliorations** (+ durabilité max), les recettes à partir des **trophées de monstres uniques**
- ☐ Forge : les **sons** (coups d'enclume audibles de loin, vapeur de la trempe) et les étincelles
- ☐ Un forgeron **nain** : son affinité « Forge de maître » donnerait des objets plus solides
- ◐ Les discussions et l'échange de rumeurs **entre PNJ** (à table, à l'auberge : fait)
- ☑ La **réputation au village**, partagée entre tous les PNJ ; les **nouvelles** qui circulent (Maëlle)
- ☐ 🌐 En multijoueur, le serveur fait vivre les PNJ, et tous les joueurs voient la même Elva
