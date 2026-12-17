using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// Un lieu où un villageois part se réapprovisionner (carrière, forêt, village lointain...).
    /// </summary>
    [Serializable]
    public class TravelDestination
    {
        public string id = "destination";
        [Tooltip("Nom dans les phrases : « la carrière », « le village de Brumeval »...")]
        public string displayName = "la carrière";
        [Tooltip("Route depuis le village jusqu'à la destination (le dernier point = sur place).")]
        public List<Vector3> route = new List<Vector3>();
        [Tooltip("Optionnel : route plus longue mais plus sûre (choisie par un villageois peureux).")]
        public List<Vector3> safeRoute = new List<Vector3>();
        [Tooltip("Coché : la destination est hors de la carte, il disparaît au bout de la route.")]
        public bool offMap;
        [Tooltip("Heures de JEU passées sur place (négocier, charger, couper du bois...).")]
        public float hoursThere = 1.5f;
        [Tooltip("Objets qu'on trouve là-bas.")]
        public List<ItemData> supplies = new List<ItemData>();
    }

    /// <summary>
    /// Socle commun aux villageois qui ont un MÉTIER (marchand, forgeron, plus tard aubergiste, herboriste...).
    /// Tout ce qui ne dépend pas du métier est ici, écrit une seule fois :
    ///
    ///   Journée     : se lever, travailler (activité du métier), manger, boire au puits, soirée, dormir.
    ///   Voyages     : quand il manque de quelque chose, il l'annonce la veille et part le lendemain à l'aube.
    ///   Danger      : se met à l'abri au village ; sur la route, il fuit et appelle à l'aide.
    ///                 Un villageois courageux qui « défend le village » affronte le monstre à la place.
    ///                 Rattrapé, il perd une partie de sa cargaison et rentre blessé (il ne meurt jamais).
    ///   Joueurs     : salue, dit au revoir, commente l'équipement et les exploits, récompense celui qui le sauve.
    ///   Prix        : selon la personnalité (avare / généreux) et la confiance envers chaque joueur.
    ///
    /// Une classe dérivée ajoute son activité de travail et répond aux « crochets » (méthodes virtual) :
    /// de quoi a-t-il besoin, que rapporte-t-il, comment prépare-t-il son départ, où décharge-t-il...
    /// Les activités communes sont dans NPC/Activities/VillagerActivities.cs.
    /// </summary>
    public abstract partial class VillagerBrain : NPCAgent
    {
        [Header("Lieux du village")]
        public Vector3 wellSpot;
        public Vector3 campfireSpot;
        public Vector3 villageCenter;

        [Header("Horaires (ajustés par la personnalité)")]
        [Tooltip("Début du travail (un villageois travailleur commence plus tôt).")]
        public float workStartHour = 7.5f;
        [Tooltip("Fin du travail (un villageois travailleur finit plus tard).")]
        public float workEndHour = 18f;
        public float sleepHour = 21.5f;

        [Header("Voyages (réapprovisionnement)")]
        public List<TravelDestination> destinations = new List<TravelDestination>();

        [Header("Danger")]
        [Tooltip("Sous cette part de vie, il est « rattrapé » : il perd une partie de sa cargaison et rentre blessé.")]
        [Range(0.1f, 0.9f)] public float knockdownHealth = 0.35f;
        [Tooltip("Durée de la convalescence, en JOURS de jeu.")]
        public float injuryDays = 1f;
        public float fearRadiusBrave = 7f;
        public float fearRadiusFearful = 15f;
        [Tooltip("Coché : s'il est courageux, il affronte les monstres qui entrent au village au lieu de fuir (forgeron, garde...).")]
        public bool defendsVillage;
        public float defendDamage = 10f;
        public float defendCooldown = 1.4f;
        [Tooltip("Il ne défend que ce qui est à moins de cette distance du centre du village.")]
        public float villageRadius = 30f;

        // ------------------------------------------------------------------ Horaires

        public float WorkStart => workStartHour - (personality.diligence - 0.5f) * 2f;
        public float WorkEnd => workEndHour + (personality.diligence - 0.5f) * 2f;
        public float WakeHour => WorkStart - 1f;
        public bool IsSleepTime => IsBetween(Hour, sleepHour, WakeHour);
        public bool IsWorkTime => IsBetween(Hour, WorkStart, WorkEnd);
        public bool IsEvening => IsBetween(Hour, WorkEnd, sleepHour);
        public float FearRadius => Mathf.Lerp(fearRadiusFearful, fearRadiusBrave, personality.courage);

        // ------------------------------------------------------------------ État public

        /// <summary>En voyage (de la préparation de la charrette au déchargement).</summary>
        public bool Traveling => tripInProgress;
        public string TripDestinationName => tripDestination != null ? tripDestination.displayName : null;
        public string PlannedDestinationName => plannedTripDay >= 0 && plannedDestination != null ? plannedDestination.displayName : null;
        /// <summary>Enfermé chez lui le temps qu'un monstre s'éloigne.</summary>
        public bool Sheltering { get; private set; }
        /// <summary>En train d'affronter un monstre au village.</summary>
        public bool Defending { get; private set; }
        /// <summary>Sur la route, poursuivi par un monstre : il appelle à l'aide.</summary>
        public bool CallingForHelp => fleeing && Exposed;
        /// <summary>En voyage depuis bien plus longtemps que prévu (l'Ancien s'inquiète).</summary>
        public bool TripOverdue => tripInProgress && tripDestination != null && Now - tripStartedAt > tripDestination.hoursThere + 5f;
        /// <summary>Le cercle de duel où il s'entraîne avec un joueur (null = pas de duel).</summary>
        public DuelArena Duel { get; set; }
        public bool InDuel => Duel != null;
        /// <summary>Il entend la cloche d'alarme (il court s'abriter, ou défendre le village s'il est brave).</summary>
        public bool HearsAlarm =>
            AlarmBell.Alarm && !Exposed && !tripInProgress && AlarmBell.Instance.Hears(transform.position);

        /// <summary>Un joueur vient de sauver un villageois (l'Ancien remercie au nom du village).</summary>
        public static event Action<VillagerBrain, GameObject> Rescued;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRescued() => Rescued = null;

        /// <summary>La monnaie (pour les récompenses). Fournie par le métier (l'étal, la forge...).</summary>
        protected virtual ItemData Currency => null;

        /// <summary>Il est à son poste de travail (il peut répondre même pendant une activité non interruptible).</summary>
        protected virtual bool AtWorkplace => false;

        // ------------------------------------------------------------------ Interne

        private enum TripPhase { Prepare, Outbound, AtDestination, Return, Unload }

        private int plannedTripDay = -1;
        private TravelDestination plannedDestination;
        private bool tripInProgress;
        private TripPhase tripPhase;
        private float tripStartedAt;
        private int tripWaypoint;
        private TravelDestination tripDestination;
        private List<Vector3> tripRoute;
        /// <summary>Ce que le villageois rapporte de voyage (objet → quantité).</summary>
        protected readonly Dictionary<ItemData, int> cargo = new Dictionary<ItemData, int>();

        private bool fleeing;
        private bool pendingDangerComment;
        private float nextCallForHelpLog;

        // Joueur proche (salut, au revoir)
        private bool playerNear, greetedThisVisit;
        private float lastGreetTime = -999f;

        // Monstres qui l'attaquent (pour récompenser celui qui le sauve)
        private readonly HashSet<MonsterAI> attackers = new HashSet<MonsterAI>();
        private float nextRescueReward;

        private SleepActivity sleepActivity;
        private RecoverActivity recoverActivity;
        private TripActivity tripActivity;

        // ================================================================== Mise en place

        protected override void Start()
        {
            base.Start();
            Health.cannotDie = true;            // un villageois ne meurt jamais
            Health.protectedFromPlayers = true; // personne ne peut l'attaquer au village
        }

        /// <summary>Les activités communes. La classe dérivée appelle base.SetupActivities() puis ajoute son travail.</summary>
        protected override void SetupActivities()
        {
            sleepActivity = new SleepActivity(this);
            recoverActivity = new RecoverActivity(this);
            tripActivity = new TripActivity(this);

            activities.Add(new DefendActivity(this));
            activities.Add(new DuelActivity(this));
            activities.Add(new FleeActivity(this));
            activities.Add(recoverActivity);
            activities.Add(sleepActivity);
            activities.Add(tripActivity);
            activities.Add(new EatActivity(this));
            activities.Add(new DrinkActivity(this));
            activities.Add(new EveningActivity(this));
            activities.Add(new IdleActivity(this));
        }

        protected override bool KeepsHidden(NPCActivity activity) =>
            activity == sleepActivity || activity == recoverActivity || activity == tripActivity;

        // ================================================================== Crochets du métier (voyages)

        /// <summary>Faut-il partir chercher quelque chose ? (stock presque vide, plus de bois...)</summary>
        protected virtual bool NeedsSupplies() => false;

        /// <summary>Intérêt d'une destination : 0 = inutile, plus c'est haut, plus elle remplit ce qui manque.</summary>
        protected virtual float SupplyNeed(TravelDestination destination) => 0f;

        /// <summary>Sur place : remplit la charrette (« cargo ») avec ce qu'il manque.</summary>
        protected virtual void FillCargo(TravelDestination destination) { }

        /// <summary>Range la cargaison (étal, réserve de la forge...). Retourne la liste lisible des objets.</summary>
        protected virtual string StoreCargo()
        {
            cargo.Clear();
            return "";
        }

        /// <summary>Avant de partir : fermer l'étal, couvrir la forge, charger la charrette...</summary>
        protected virtual IEnumerator PrepareTrip(TravelDestination destination)
        {
            if (Hidden) Show(homeDoor);
            yield return Do(ActionType.LoadCart);
        }

        /// <summary>Va là où il décharge (devant l'étal, la réserve de bois...).</summary>
        protected virtual IEnumerator GoUnload()
        {
            yield return WalkTo(homeDoor);
        }

        /// <summary>Annonce son retour (destination null : il range ce qui restait après une blessure).</summary>
        protected virtual IEnumerator AnnounceArrival(TravelDestination destination, string delivered)
        {
            MessageLog.Add(string.IsNullOrEmpty(delivered)
                               ? $"{npcName} est rentré{E} de {destination.displayName}."
                               : $"{npcName} est rentré{E} de {destination.displayName} avec : {delivered}.",
                           MessageLog.Good);
            yield break;
        }

        protected virtual string TripPlannedLine(TravelDestination destination) => NPCLines.TripPlanned(destination.displayName);
        protected virtual string TripDepartureLine(TravelDestination destination) => NPCLines.TripDeparture(destination.displayName);
        protected virtual string TripLogLine(TravelDestination destination) => $"{npcName} part vers {destination.displayName}.";

        // ================================================================== Crochets du métier (danger, joueurs)

        /// <summary>Un monstre approche du village : il laisse son travail (fermer l'étal...).</summary>
        protected virtual void OnTakeCover() { }

        /// <summary>Réplique quand il est guéri.</summary>
        protected virtual string RecoveredLine() => NPCLines.Recovered(E);

        /// <summary>Réplique quand il court s'abriter.</summary>
        protected virtual string TakeCoverLine() => NPCLines.Hide();

        /// <summary>Va-t-il manger et passer ses soirées à l'auberge ? (L'aubergiste, lui, y travaille.)</summary>
        protected virtual bool UsesInn => true;

        /// <summary>Où il mange quand il ne va pas à l'auberge : au feu de camp s'il est bavard, sinon chez lui.</summary>
        protected virtual Vector3 MealSpot => personality.IsTalkative ? campfireSpot : homeDoor;

        /// <summary>Où il va boire (le puits).</summary>
        protected virtual Vector3 DrinkSpot => wellSpot;

        /// <summary>Une soirée propre au métier (null = soirée normale : auberge, feu de camp ou maison).</summary>
        protected virtual IEnumerator CustomEvening() => null;

        /// <summary>Il anime la soirée lui-même, même un soir de fête (l'Ancien raconte ses légendes).</summary>
        protected virtual bool HostsEvening => false;

        // ================================================================== Se déplacer : la porte de l'auberge

        // On n'entre et ne sort de l'auberge QUE par la porte. Le métier ajoute ses propres détours
        // dehors (contourner l'étal) et dedans (passer derrière le comptoir).
        protected sealed override IEnumerable<Vector3> Waypoints(Vector3 from, Vector3 to)
        {
            Inn inn = Inn.Instance;
            bool fromIn = inn != null && inn.IsInside(from);
            bool toIn = inn != null && inn.IsInside(to);

            if (!fromIn && !toIn)
            {
                foreach (var p in OutsideWaypoints(from, to)) yield return p;
            }
            else if (fromIn && toIn)
            {
                foreach (var p in InsideWaypoints(from, to)) yield return p;
            }
            else if (fromIn)
            {
                foreach (var p in InsideWaypoints(from, inn.DoorInside)) yield return p;
                yield return inn.DoorInside;
                yield return inn.DoorOutside;
                foreach (var p in OutsideWaypoints(inn.DoorOutside, to)) yield return p;
            }
            else
            {
                foreach (var p in OutsideWaypoints(from, inn.DoorOutside)) yield return p;
                yield return inn.DoorOutside;
                yield return inn.DoorInside;
                foreach (var p in InsideWaypoints(inn.DoorInside, to)) yield return p;
            }
        }

        /// <summary>Détours dehors (ex : contourner le comptoir de l'étal). Aucun par défaut.</summary>
        protected virtual IEnumerable<Vector3> OutsideWaypoints(Vector3 from, Vector3 to)
        {
            yield break;
        }

        /// <summary>Détours dans l'auberge (ex : passer derrière le comptoir). Aucun par défaut.</summary>
        protected virtual IEnumerable<Vector3> InsideWaypoints(Vector3 from, Vector3 to)
        {
            yield break;
        }

        // ================================================================== Bagarre à l'auberge

        protected override void OnHitByPlayer(GameObject player)
        {
            base.OnHitByPlayer(player);
            // On frappe un client de l'auberge : l'aubergiste n'apprécie pas du tout.
            Inn inn = Inn.Instance;
            if (inn != null && inn.brain != null && inn.brain != this && inn.IsInside(transform.position))
                inn.brain.OnBrawl(player);
            // On frappe quelqu'un au camp des chasseurs : le chasseur se fâche.
            HuntingCamp camp = HuntingCamp.Instance;
            if (camp != null && camp.brain != null && camp.brain != this && FlatDistance(transform.position, camp.Center) < 15f)
                camp.brain.OnCampFight(player);
        }

        /// <summary>Ose-t-il affronter ce monstre (pour défendre le village) ? Le chasseur refuse les monstres uniques.</summary>
        public virtual bool WillFight(MonsterAI monster) => true;

        // ================================================================== Être soigné (par l'herboriste)

        private float caredInjury = -1f;

        /// <summary>Blessé, et personne n'est encore venu le soigner pour cette blessure.</summary>
        public bool NeedsCare => Injured && !Mathf.Approximately(caredInjury, InjuredUntil);

        /// <summary>Un soigneur (l'herboriste) panse ses blessures : sa convalescence est divisée par deux.</summary>
        public void ReceiveCare(NPCAgent healer)
        {
            if (!Injured) return;
            float left = InjuredUntil - Now;
            InjuredUntil = Now + left * 0.5f;
            caredInjury = InjuredUntil;
            Note = $"soigné{E} par {(healer != null ? healer.npcName : "quelqu'un")}, se repose";
            if (healer != null) SayIfPlayerNear(NPCLines.Pick($"Merci, {healer.npcName}... Ça va déjà mieux.", "Aïe ! ... Merci."), 12f);
        }

        // ================================================================== Ses bêtes (voir FarmAnimal)

        private float nextAnimalComplaint, nextAnimalAlarm;

        /// <summary>Un joueur frappe une de ses bêtes : il n'apprécie pas (et le village non plus).</summary>
        public virtual void OnAnimalHit(GameObject player, FarmAnimal animal)
        {
            if (player == null || Time.time < nextAnimalComplaint) return;
            nextAnimalComplaint = Time.time + 4f;
            AddTrust(player.transform, -0.08f);
            VillageReputation.AddToAll(player.transform, -0.01f);
            if (Hidden || Sleeping || FlatDistance(transform.position, animal.transform.position) > 30f) return;
            AttendTo(player.transform, 3f);
            Act(ActionType.Point, player);
            Say(AnimalLines.AnimalHit(PlayerIdentity.NameOf(player), animal));
        }

        /// <summary>Un loup attaque une de ses bêtes : il appelle à l'aide.</summary>
        public virtual void OnAnimalAttacked(FarmAnimal animal, MonsterAI monster)
        {
            if (Time.time < nextAnimalAlarm) return;
            nextAnimalAlarm = Time.time + 20f;
            // 🌐 En multijoueur : entendu par les joueurs proches.
            MessageLog.Add($"{monster.displayName} attaque {animal.TheName} de {npcName} ! Chassez-le !", MessageLog.Warning);
            if (Hidden || Sleeping || FlatDistance(transform.position, animal.transform.position) > 45f) return;
            Act(ActionType.CallForHelp);
            Say(AnimalLines.AnimalAttacked(animal), 2.5f);
        }

        /// <summary>Un joueur a tué le loup qui attaquait une de ses bêtes : il le récompense.</summary>
        public virtual void OnAnimalRescued(GameObject player, FarmAnimal animal)
        {
            bool big = animal.kind == FarmAnimal.Kind.Donkey || animal.kind == FarmAnimal.Kind.Dog || animal.kind == FarmAnimal.Kind.Cow;
            int gold = big ? 15 : 6;
            var inventory = player.GetComponent<Inventory>();
            ItemData currency = Currency;
            if (currency != null && inventory != null)
            {
                int left = inventory.Add(currency, gold);
                if (left > 0) WorldItem.Spawn(currency, left, player.transform.position + Vector3.up * 0.5f);
            }
            else gold = 0;
            AddTrust(player.transform, big ? 0.2f : 0.1f);
            string playerName = PlayerIdentity.NameOf(player);
            if (!Hidden && !Sleeping && FlatDistance(transform.position, player.transform.position) < 40f)
            {
                AttendTo(player.transform, 4f);
                Say(AnimalLines.AnimalRescued(playerName, animal, gold));
            }
            MessageLog.Add($"{npcName} vous remercie d'avoir sauvé {animal.TheName}{(gold > 0 ? $" : +{gold} or" : "")}.", MessageLog.Good);
            if (big)
                VillageChronicle.Record(ChronicleKind.Rescue, $"{playerName} a sauvé {animal.TheName}, {AnimalOwnerWord(animal)} de {npcName}, des crocs d'un loup.",
                                        player, $"bete:{animal.animalId}:{Day}");
        }

        private static string AnimalOwnerWord(FarmAnimal animal)
        {
            switch (animal.kind)
            {
                case FarmAnimal.Kind.Dog: return "le chien";
                case FarmAnimal.Kind.Donkey: return "l'ânesse";
                case FarmAnimal.Kind.Cow: return "la vache";
            }
            return "la bête";
        }

        /// <summary>Un loup a emporté une de ses poules.</summary>
        public virtual void OnAnimalLost(FarmAnimal animal)
        {
            MessageLog.Add($"Un loup a emporté {animal.TheName} de {npcName}. Une autre arrivera dans quelques jours.", MessageLog.Bad);
            if (!Hidden && !Sleeping) SayIfPlayerNear(AnimalLines.AnimalLost(animal), 40f);
        }

        /// <summary>Le joueur est à cette distance (crier pour attirer le client, annoncer qu'une commande est prête...).</summary>
        protected virtual void PerceivePlayer(float distance) { }

        /// <summary>Phrase d'accueil par défaut (quand il n'a rien de particulier à dire).</summary>
        public virtual string WelcomeLine(string hello) =>
            NPCLines.Pick($"{hello}, voyageur !", $"{hello} ! Belle journée, non ?", "Tiens, de la visite !");

        // ================================================================== Prix (personnalité + confiance)

        /// <summary>Multiplicateur du prix que paie ce client (achat, réparation, commande).</summary>
        public float PriceFactorFor(Component buyer)
        {
            float trust = TrustOf(buyer);
            float factor = 1f + (personality.greed - 0.5f) * 0.3f;   // avare : jusqu'à +15 %, généreux : -15 %
            factor -= 0.1f * Mathf.Clamp01(trust);                     // client fidèle : jusqu'à -10 %
            if (trust <= -0.2f) factor += 0.2f;                        // client mal vu : +20 %
            factor += VillageReputation.PriceModifier(buyer);          // titre au village : de -10 % à +10 %
            if (VillageFestival.Today) factor -= VillageFestival.Discount; // jour de fête : -10 %

            // Généreux : petit coup de pouce aux débutants (presque pas d'or).
            ItemData gold = Currency;
            if (personality.IsGenerous && gold != null && buyer != null)
            {
                var inventory = buyer.GetComponentInParent<Inventory>();
                if (inventory != null && inventory.Count(gold) < 20) factor -= 0.1f;
            }
            return Mathf.Max(0.5f, factor);
        }

        /// <summary>Multiplicateur de ce qu'il PAIE quand un joueur lui vend quelque chose.</summary>
        public float SellFactorFor(Component seller)
        {
            float trust = TrustOf(seller);
            float factor = 1f - (personality.greed - 0.5f) * 0.3f + 0.05f * Mathf.Clamp01(trust);
            if (trust <= -0.2f) factor -= 0.15f;
            factor -= VillageReputation.PriceModifier(seller) * 0.5f;  // un héros vend un peu mieux
            return Mathf.Max(0.3f, factor);
        }

        // ================================================================== Réflexion : prévoir un voyage

        protected override void Plan()
        {
            if (tripInProgress || Injured || plannedTripDay >= 0) return;
            if (!NeedsSupplies()) return;

            TravelDestination destination = ChooseDestination();
            if (destination == null) return;

            // Il prévient la veille : il partira le lendemain à l'aube.
            plannedDestination = destination;
            plannedTripDay = Day + 1;
            SayIfPlayerNear(TripPlannedLine(destination));
            // 🌐 La rumeur se répand dans le village (en multijoueur : message à tous les joueurs proches du village).
            MessageLog.Add($"Rumeur : {npcName} partira demain matin vers {destination.displayName}.",
                           new Color(0.85f, 0.8f, 1f));
        }

        /// <summary>La destination qui remplit le mieux ce qui manque.</summary>
        private TravelDestination ChooseDestination()
        {
            TravelDestination best = null;
            float bestNeed = 0f;
            foreach (var destination in destinations)
            {
                if (destination == null || destination.route.Count == 0) continue;
                float need = SupplyNeed(destination);
                if (need > bestNeed)
                {
                    bestNeed = need;
                    best = destination;
                }
            }
            return best;
        }

        // Fenêtre de départ : un courageux part dès son réveil, un peureux attend le plein jour.
        private float DepartFrom => personality.IsFearful ? WakeHour + 1.5f : WakeHour;
        private float DepartTo => DepartFrom + 3.5f;

        private bool TripDue =>
            plannedTripDay >= 0 && !Injured && Day >= plannedTripDay && IsBetween(Hour, DepartFrom, DepartTo);

        private void BeginTrip()
        {
            // Les joueurs lui ont vendu ce qui manquait pendant la nuit ? Plus besoin de partir.
            if (!NeedsSupplies())
            {
                SayIfPlayerNear(NPCLines.TripCancelled());
                MessageLog.Add($"{npcName} ne part plus vers {plannedDestination?.displayName ?? "sa destination"} : on lui a apporté ce qu'il fallait.",
                               new Color(0.85f, 0.8f, 1f));
                tripInProgress = false;
                return;
            }

            tripDestination = plannedDestination ?? ChooseDestination();
            tripInProgress = tripDestination != null;
            if (!tripInProgress) return;

            bool safe = personality.IsFearful && tripDestination.safeRoute.Count > 0;
            tripRoute = safe ? tripDestination.safeRoute : tripDestination.route;
            tripPhase = TripPhase.Prepare;
            tripWaypoint = 0;
            tripStartedAt = Now;
            cargo.Clear();
        }

        private void EndTrip()
        {
            tripInProgress = false;
            tripDestination = null;
            plannedTripDay = -1;
            plannedDestination = null;
            Exposed = false;
        }

        // ================================================================== Danger : rattrapé par un monstre

        protected override void OnHurt(float amount, GameObject source)
        {
            if (InDuel) return; // un duel d'entraînement : le cercle décide de la fin, pas de blessure
            if (Injured || Health.Normalized > knockdownHealth) return;
            Knockdown(source);
        }

        /// <summary>Le dernier jour où les gobelins l'ont dévalisé (il en parle aux joueurs).</summary>
        private int robbedDay = -99;

        private void Knockdown(GameObject source)
        {
            // Les gobelins ne laissent rien sur la route : ils emportent tout à leur camp.
            MonsterAI attacker = source != null ? source.GetComponent<MonsterAI>() : null;
            GoblinCamp camp = attacker != null && attacker.stealsCargo ? GoblinCamp.Instance : null;
            InjuredUntil = Now + injuryDays * 24f;
            string where = tripInProgress && tripDestination != null ? $" sur la route de {tripDestination.displayName}" : "";

            // Une partie de la cargaison tombe sur la route : les joueurs peuvent la ramasser (et la lui revendre !).
            bool lostSomething = false;
            var dropped = new List<ItemData>(cargo.Keys);
            foreach (var item in dropped)
            {
                int lost = Mathf.CeilToInt(cargo[item] * 0.5f);
                cargo[item] -= lost;
                if (camp != null)
                {
                    camp.Stash(item, lost);
                    lostSomething = true;
                    continue;
                }
                for (int i = 0; i < lost; i++)
                {
                    Vector2 offset = Random.insideUnitCircle * 2f;
                    WorldItem.Spawn(item, 1, transform.position + new Vector3(offset.x, 0.4f, offset.y));
                    lostSomething = true;
                }
            }

            // Il abandonne le voyage ; ce qui reste dans la charrette sera rangé après sa guérison.
            tripInProgress = false;
            tripDestination = null;
            plannedTripDay = -1;
            plannedDestination = null;
            fleeing = false;
            Defending = false;
            Exposed = false; // il rentre au village : les monstres le laissent

            Act(ActionType.Hurt);
            Say(NPCLines.Knocked());
            string pronoun = feminine ? "Elle" : "Il";
            string lostText = !lostSomething ? "" : camp != null ? $" Les gobelins ont emporté une partie de sa cargaison à {camp.campName} !" : " Une partie de sa cargaison est tombée.";
            if (camp != null && lostSomething) robbedDay = Day;
            MessageLog.Add($"{npcName} a été attaqué{E}{where} !{lostText} {pronoun} rentre blessé{E}.", MessageLog.Bad);
            if (where.Length > 0)
                VillageChronicle.Add(ChronicleKind.Trip, $"{npcName} a été attaqué{E}{where} et est rentré{E} blessé{E}.", "", "",
                                     $"route:{npcId}:{Day}", true);
            ThinkNow();
        }

        // Garde la liste des monstres qui l'attaquent : si un joueur les tue, il le récompense.
        private void TrackAttackers()
        {
            foreach (var monster in MonsterAI.All)
            {
                if (monster == null || monster.IsDead || monster.CurrentTarget != gameObject) continue;
                if (attackers.Add(monster)) monster.OnKilled += OnAttackerKilled;
            }
            // On garde un monstre tant qu'il se bat près de lui (même s'il s'est retourné contre le joueur venu l'aider).
            attackers.RemoveWhere(m =>
            {
                if (m == null || m.IsDead) return true;
                bool stillAround = m.IsInCombat && FlatDistance(m.transform.position, transform.position) < 40f;
                if (stillAround) return false;
                m.OnKilled -= OnAttackerKilled; // il est reparti : on ne l'écoute plus
                return true;
            });
        }

        private void OnAttackerKilled(GameObject killer)
        {
            foreach (var m in attackers)
                if (m != null) m.OnKilled -= OnAttackerKilled;
            attackers.Clear();

            if (killer == null || !killer.CompareTag("Player") || Time.time < nextRescueReward) return;
            if (FlatDistance(killer.transform.position, transform.position) > 30f) return;
            nextRescueReward = Time.time + 20f;

            // Un généreux récompense mieux qu'un avare.
            int gold = Mathf.RoundToInt(Mathf.Lerp(25f, 8f, personality.greed));
            var inventory = killer.GetComponent<Inventory>();
            ItemData currency = Currency;
            if (currency != null && inventory != null)
            {
                int left = inventory.Add(currency, gold);
                if (left > 0) WorldItem.Spawn(currency, left, killer.transform.position + Vector3.up * 0.5f);
            }
            AddTrust(killer.transform, 0.3f);
            AttendTo(killer.transform, 4f);
            Say(NPCLines.RescueThanks(PlayerIdentity.NameOf(killer), gold));
            MessageLog.Add($"{npcName} vous remercie de l'avoir aidé{E} : +{gold} or.", MessageLog.Good);
            VillageChronicle.Record(ChronicleKind.Rescue, $"{PlayerIdentity.NameOf(killer)} a sauvé {npcName} d'un monstre.", killer,
                                    $"sauvetage:{npcId}:{Day}");
            Rescued?.Invoke(this, killer);
        }

        // ================================================================== Perception : le joueur

        protected override void Perceive()
        {
            TrackAttackers();
            if (Player == null || fleeing || Sheltering || Defending) return;

            float distance = DistanceToPlayer;
            bool canChat = !Sleeping && (CurrentActivity == null || CurrentActivity.CanInterrupt || AtWorkplace);

            // Arrivée du joueur : il le salue (une fois par visite).
            if (distance < 7f)
            {
                if (!IsMoving) AttendTo(Player, 1.5f);
                if (!playerNear)
                {
                    playerNear = true;
                    greetedThisVisit = false;
                }
                if (!greetedThisVisit && canChat && Time.time - lastGreetTime > 60f)
                {
                    greetedThisVisit = true;
                    lastGreetTime = Time.time;
                    Act(ActionType.Greet, Player.gameObject);
                    Say(GreetLine());
                }
            }
            // Départ du joueur : au revoir de la main.
            else if (distance > 11f && playerNear)
            {
                playerNear = false;
                if (greetedThisVisit && canChat)
                {
                    Act(ActionType.Wave, Player.gameObject);
                    Say(NPCLines.Farewell(PlayerIdentity.NameOf(Player.gameObject), TrustOf(Player)));
                }
            }

            PerceivePlayer(distance);
        }

        /// <summary>Ce qu'il dit en saluant le joueur. Le métier peut ajouter ses propres sujets (puis appeler base).</summary>
        protected virtual string GreetLine()
        {
            GameObject p = Player.gameObject;
            string playerName = PlayerIdentity.NameOf(p);
            float trust = TrustOf(Player);

            if (pendingDangerComment)
            {
                pendingDangerComment = false;
                return NPCLines.DangerComment();
            }

            // Dévalisé par les gobelins ces jours-ci : il en parle.
            if (Day - robbedDay <= 2 && Random.value < 0.6f) return MonsterLines.RobbedByGoblins(playerName);

            // Ce que le village tout entier pense de lui (voir VillageReputation), et son clan.
            ReputationRank rank = VillageReputation.RankOf(Player);
            if (rank == ReputationRank.Unwanted && Random.value < 0.7f) return NPCLines.VillageDistrust(playerName);
            ClanRecord clan = ClanRegistry.ClanOf(Player);
            if (clan != null && Random.value < 0.3f) return NPCLines.ClanGreet(playerName, clan.name);
            if (rank == ReputationRank.Hero && Random.value < 0.35f) return NPCLines.HeroGreet(playerName);
            if (VillageFestival.Today && Random.value < 0.4f) return NPCLines.FestivalGreet();

            // Un exploit de ce joueur ? On en parle !
            if (Random.value < 0.35f)
            {
                foreach (var record in WorldState.DefeatedMonsters)
                    if (record.defeatedBy == playerName) return NPCLines.ExploitComment(record);
            }

            // Son arme ?
            var equipment = p.GetComponent<PlayerEquipment>();
            if (equipment != null && equipment.MainHand != null && equipment.MainHand.category == ItemCategory.Weapon &&
                Random.value < 0.25f + personality.talkative * 0.2f)
                return NPCLines.EquipmentComment(equipment.MainHand);

            var race = p.GetComponent<PlayerRace>();
            string raceId = race != null && race.Race != null ? race.Race.id : null;
            return NPCLines.Greet(this, playerName, trust, raceId);
        }

        /// <summary>Ce qu'il répond quand on lui parle en dehors de son travail.</summary>
        protected virtual string IdleTalkLine()
        {
            if (Traveling) return $"Je n'ai pas le temps, je suis en route pour {TripDestinationName} !";
            if (Injured) return "Aïe... Laisse-moi me reposer. Je reprends bientôt le travail.";
            if (!IsWorkTime && Random.value < 0.6f) return NPCLines.Night();
            return NPCLines.Rumor(this);
        }

        // ================================================================== Sauvegarde

        public override void CaptureState(NPCSave save)
        {
            base.CaptureState(save);
            save.plannedTripDay = plannedTripDay;
            save.plannedDestination = plannedDestination != null ? plannedDestination.id : "";
        }

        public override void RestoreState(NPCSave save)
        {
            // Un voyage ou une fuite en cours ne sont pas repris : le villageois ressort de chez lui.
            tripInProgress = false;
            tripDestination = null;
            cargo.Clear();
            fleeing = false;
            Sheltering = false;
            Defending = false;
            if (Duel != null) Duel.End(null, "la partie a été rechargée");

            base.RestoreState(save);

            plannedTripDay = save.plannedTripDay;
            plannedDestination = destinations.Find(d => d != null && d.id == save.plannedDestination);
            if (plannedDestination == null) plannedTripDay = -1;
        }
    }
}
