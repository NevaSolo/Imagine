using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// Le cerveau de l'aubergiste (voir docs/07_PNJ_ET_MARCHAND.md, partie « Gaspard l'aubergiste »).
    /// La vie commune (dormir, manger, fuir, voyager, saluer...) est dans VillagerBrain ;
    /// ici, seulement ce qui fait l'AUBERGISTE :
    ///
    ///   Journée     : se lever plus tard, ouvrir les volets, balayer, chercher l'eau au puits, allumer le feu,
    ///                 cuisiner le plat du jour, servir, allumer les lanternes le soir, fermer tard. Il dort à l'auberge.
    ///   Clients     : sert les joueurs au comptoir (Inn) et les villageois attablés.
    ///   Rumeurs     : il sait tout ce qui se passe au village ; il vend des indices (offerts aux habitués).
    ///   Garde-manger: il rachète viande crue et baies ; s'il n'a plus rien, il part au camp des chasseurs.
    ///   Danger      : l'auberge devient l'abri du village (« Vite, tous à l'auberge ! »).
    ///   Joueurs     : reconnaît les habitués, remarque la faim et les blessures, refuse de servir un bagarreur.
    /// </summary>
    public partial class InnkeeperBrain : VillagerBrain
    {
        public enum TavernState { Closed, Preparing, Open, Pause }

        [Header("Auberge")]
        public Inn inn;
        [Tooltip("Derrière le comptoir.")]
        public Vector3 counterSpot;
        public Vector3 counterLookAt;
        [Tooltip("Devant le feu de la cuisine.")]
        public Vector3 kitchenSpot;
        public Vector3 kitchenLookAt;
        [Tooltip("Au milieu de la salle (balayer, allumer les lanternes).")]
        public Vector3 hallSpot;

        // ------------------------------------------------------------------ État public

        public TavernState State
        {
            get
            {
                if (Traveling || Injured || Sheltering) return TavernState.Closed;
                return tavernState;
            }
        }

        public bool InsideInn => !Hidden && inn != null && inn.IsInside(transform.position);

        /// <summary>On peut commander : l'auberge est ouverte et il est dans la salle.</summary>
        public bool ServiceOpen => State == TavernState.Open && InsideInn;

        /// <summary>Les villageois peuvent venir s'attabler (même s'il mange un morceau dans sa cuisine).</summary>
        public bool TavernOpen => State == TavernState.Open || (State == TavernState.Pause && InsideInn);

        public string ClosedReason
        {
            get
            {
                if (Traveling) return $"{npcName} est parti{E} chercher des provisions ({TripDestinationName ?? "en voyage"})";
                if (Injured) return $"{npcName} est blessé{E} et se repose";
                if (Sheltering) return "Porte fermée : un monstre rôde !";
                switch (tavernState)
                {
                    case TavernState.Preparing: return $"{npcName} prépare l'auberge, ouverture dans un instant";
                    case TavernState.Pause: return "De retour bientôt";
                    case TavernState.Open: return $"{npcName} n'est pas dans la salle";
                }
                if (Sleeping) return $"{npcName} dort. L'auberge ouvre à {HourText(WorkStart)}";
                return $"L'auberge est fermée (ouverte de {HourText(WorkStart)} à {HourText(WorkEnd)})";
            }
        }

        protected override ItemData Currency => inn != null ? inn.currency : null;
        protected override bool AtWorkplace => InsideInn;
        protected override bool UsesInn => false;          // il y travaille : il mange dans sa cuisine
        protected override Vector3 MealSpot => kitchenSpot;
        protected override Vector3 DrinkSpot => counterSpot;

        // ------------------------------------------------------------------ Interne

        private TavernState tavernState = TavernState.Closed;
        private float nextCallOut;

        // ================================================================== Mise en place

        protected override void Start()
        {
            base.Start();
            if (inn != null) inn.brain = this;
            nextCallOut = Time.time + Random.Range(20f, 40f);
        }

        protected override void SetupActivities()
        {
            base.SetupActivities();                  // dormir, manger, fuir, voyager... (VillagerBrain)
            activities.Add(new TavernActivity(this)); // tenir l'auberge
        }

        // ================================================================== Passer derrière le comptoir

        // Le comptoir sépare son coin (à droite) de la salle : il passe par le fond, près de la cuisine.
        protected override IEnumerable<Vector3> InsideWaypoints(Vector3 from, Vector3 to)
        {
            if (inn == null || inn.building == null) yield break;
            Transform b = inn.building;
            Vector3 localFrom = b.InverseTransformPoint(from);
            Vector3 localTo = b.InverseTransformPoint(to);
            bool fromBehind = IsBehindCounter(localFrom);
            bool toBehind = IsBehindCounter(localTo);
            if (fromBehind == toBehind) yield break;

            Vector3 passage = b.TransformPoint(new Vector3(3.45f, 0f, -1.5f));   // le bout du comptoir, côté cuisine
            Vector3 hall = b.TransformPoint(new Vector3(1.9f, 0f, -1.5f));       // le même endroit, côté salle
            if (toBehind)
            {
                if (localFrom.x < 2.6f) yield return hall;
                yield return passage;
            }
            else
            {
                yield return passage;
                if (localTo.x < 2.6f) yield return hall;
            }
        }

        private static bool IsBehindCounter(Vector3 local) => local.x > 2.95f && local.z > -1f && local.z < 2.9f;

        // ================================================================== Clients (appelé par Inn)

        public bool Refuses(Component who) => TrustOf(who) <= -0.3f;

        public void OnServed(Component player, string what)
        {
            AddTrust(player, 0.03f);
            if (player != null) AttendTo(player.transform, 3f);
            Act(ActionType.Serve, player != null ? player.gameObject : null);
            // Un bavard glisse une rumeur en servant.
            Say(personality.IsTalkative && Random.value < 0.4f ? NPCLines.Rumor(this) : InnLines.Served(what));
        }

        public void OnRoomRented(Component player)
        {
            AddTrust(player, 0.03f);
            Say(InnLines.RoomRented());
        }

        public void OnPlayerSlept(Component player, bool night) => Say(night ? InnLines.GoodMorning() : InnLines.AfterNap());

        public void OnFoodBought(Component player, ItemData item)
        {
            AddTrust(player, 0.02f);
            if (Random.value < 0.4f) Say(InnLines.ThanksFood(item));
        }

        /// <summary>Un joueur a frappé quelqu'un dans son auberge (ou lui-même).</summary>
        public void OnBrawl(GameObject player)
        {
            AddTrust(player != null ? player.transform : null, -0.25f);
            if (player != null) AttendTo(player.transform, 4f);
            Act(ActionType.Point, player);
            Say(InnLines.Brawl());
            MessageLog.Add($"{npcName} n'apprécie pas la bagarre dans son auberge.", MessageLog.Warning);
        }

        protected override void OnHitByPlayer(GameObject player)
        {
            base.OnHitByPlayer(player);
            if (InsideInn) OnBrawl(player); // on le frappe, lui, dans son auberge
        }

        // ================================================================== Perception : le joueur

        protected override void PerceivePlayer(float distance)
        {
            // Garde-manger presque vide : il le crie aux passants.
            if (!ServiceOpen || inn == null || !inn.LowFood || distance <= 5f || distance >= 18f || Time.time < nextCallOut) return;
            nextCallOut = Time.time + Mathf.Lerp(120f, 45f, personality.talkative);
            Act(ActionType.CallOut);
            Say(InnLines.BuyingFood());
        }

        protected override string GreetLine()
        {
            GameObject p = Player.gameObject;
            var survival = p.GetComponent<SurvivalStats>();
            var health = p.GetComponent<Health>();

            if (Refuses(Player)) return InnLines.Refuse();
            if (survival != null && survival.Hunger < survival.maxHunger * 0.3f) return InnLines.YouLookHungry();
            if (health != null && health.Normalized < 0.5f) return InnLines.YouLookHurt();
            if (TrustOf(Player) >= 0.35f && Random.value < 0.5f) return InnLines.Regular(PlayerIdentity.NameOf(p));
            return base.GreetLine();
        }

        public override string WelcomeLine(string hello) => InnLines.Welcome(hello, inn);

        protected override string TakeCoverLine() => InnLines.TakeCover();

        protected override string RecoveredLine() =>
            NPCLines.Pick("Ça va mieux ! L'auberge rouvre ses portes.", $"Remis{E} sur pied ! Qui a faim ?");

        // ================================================================== Voyages (garde-manger)

        protected override bool NeedsSupplies() => inn != null && inn.LowFood;

        protected override float SupplyNeed(TravelDestination destination)
        {
            if (inn == null) return 0f;
            foreach (var item in destination.supplies)
                if (inn.Buys(item)) return 1f - inn.food / (float)inn.maxFood;
            return 0f;
        }

        protected override void FillCargo(TravelDestination destination)
        {
            foreach (var item in destination.supplies)
            {
                if (!inn.Buys(item)) continue;
                int per = item == inn.rawMeat ? inn.foodPerMeat : inn.foodPerBerries;
                int amount = Mathf.CeilToInt((inn.maxFood - inn.food) / (float)Mathf.Max(1, per));
                if (amount <= 0) continue;
                // Il l'achète au camp des chasseurs : la réserve de Rurik baisse d'autant (le reste vient des autres chasseurs du camp).
                HuntingCamp camp = HuntingCamp.Instance;
                if (camp != null && item == camp.meatItem) camp.TakeMeat(amount);
                cargo.TryGetValue(item, out int already);
                cargo[item] = already + amount;
                break; // une seule sorte suffit à remplir le garde-manger
            }
        }

        protected override string StoreCargo()
        {
            var names = new List<string>();
            foreach (var pair in cargo)
            {
                if (pair.Key == null || pair.Value <= 0) continue;
                int stored = inn.AddSupplies(pair.Key, pair.Value);
                if (stored > 0) names.Add($"{pair.Key.displayName} x{stored}");
            }
            cargo.Clear();
            return string.Join(", ", names);
        }

        protected override IEnumerator PrepareTrip(TravelDestination destination)
        {
            tavernState = TavernState.Closed;
            if (inn != null)
            {
                inn.ClearSeats();
                inn.SetLamps(false);
                inn.SetFire(false);
            }
            yield return WalkTo(counterSpot, false, 0.3f);
            FacingPoint = counterLookAt;
            yield return Do(ActionType.CloseStall); // ferme les volets
            yield return Do(ActionType.LoadCart);
            yield return Do(ActionType.Announce);
        }

        protected override string TripPlannedLine(TravelDestination destination) => InnLines.TripPlanned(destination.displayName);
        protected override string TripLogLine(TravelDestination destination) =>
            $"{npcName} part vers {destination.displayName} remplir son garde-manger. L'auberge est fermée jusqu'à son retour.";

        protected override IEnumerator GoUnload()
        {
            yield return WalkTo(kitchenSpot, false, 0.3f);
            FacingPoint = kitchenLookAt;
        }

        protected override IEnumerator AnnounceArrival(TravelDestination destination, string delivered)
        {
            Say(InnLines.BackFromTrip());
            MessageLog.Add(string.IsNullOrEmpty(delivered)
                               ? $"{npcName} est rentré{E} de {destination.displayName}."
                               : $"{npcName} est rentré{E} de {destination.displayName} avec : {delivered}. L'auberge rouvre !",
                           MessageLog.Good);
            yield break;
        }

        // ================================================================== Danger

        protected override void OnTakeCover()
        {
            if (tavernState == TavernState.Open || tavernState == TavernState.Preparing) tavernState = TavernState.Pause;
            if (inn != null) inn.ClearSeats();
        }

        // ================================================================== Soirée (après la fermeture)

        protected override IEnumerator CustomEvening()
        {
            // Il range la salle avant d'aller se coucher.
            yield return WalkTo(counterSpot, false, 0.3f);
            FacingPoint = counterLookAt;
            while (IsEvening)
            {
                Note = "range la salle";
                yield return Do(ActionType.Wipe);
                yield return WaitSeconds(Random.Range(4f, 8f));
            }
            Note = null;
        }

        // ================================================================== Le joueur lui parle [E]

        public override string Prompt => ServiceOpen ? $"Parler à {npcName} (auberge)" : $"Parler à {npcName}";

        protected override void OnTalk(PlayerInteractor player)
        {
            if (ServiceOpen && inn != null)
            {
                inn.Interact(player);
                return;
            }
            if (tavernState == TavernState.Pause) Say("Une petite minute, j'arrive !");
            else if (tavernState == TavernState.Preparing) Say("On ouvre dans un instant ! Le feu chauffe.");
            else Say(IdleTalkLine());
        }

        // ================================================================== Sauvegarde

        public override void CaptureState(NPCSave save)
        {
            base.CaptureState(save);
            if (inn != null) inn.Capture(save);
        }

        public override void RestoreState(NPCSave save)
        {
            tavernState = TavernState.Closed;
            base.RestoreState(save);
            if (inn != null) inn.Restore(save);
        }
    }
}
