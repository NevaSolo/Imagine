using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// Une destination de réapprovisionnement du marchand (carrière, forêt, village lointain...).
    /// </summary>
    [Serializable]
    public class MerchantDestination
    {
        public string id = "destination";
        [Tooltip("Nom dans les phrases : « la carrière », « le village de Brumeval »...")]
        public string displayName = "la carrière";
        [Tooltip("Route depuis le village jusqu'à la destination (le dernier point = sur place).")]
        public List<Vector3> route = new List<Vector3>();
        [Tooltip("Optionnel : route plus longue mais plus sûre (choisie par un marchand peureux).")]
        public List<Vector3> safeRoute = new List<Vector3>();
        [Tooltip("Coché : la destination est hors de la carte, il disparaît au bout de la route.")]
        public bool offMap;
        [Tooltip("Heures de JEU passées sur place (négocier, charger).")]
        public float hoursThere = 1.5f;
        [Tooltip("Objets qu'on trouve là-bas.")]
        public List<ItemData> supplies = new List<ItemData>();
    }

    /// <summary>
    /// Le cerveau du marchand : il vit sa journée tout seul (voir docs/07_PNJ_ET_MARCHAND.md).
    ///
    ///   Journée     : se lève, ouvre l'étal, travaille, mange, boit au puits, ferme, soirée, dort.
    ///   Stock       : quantités réelles ; quand il manque trop d'objets, il annonce un voyage pour le lendemain.
    ///   Voyage      : prépare la charrette, suit la route, charge sur place, rentre, annonce l'arrivage.
    ///   Danger      : se met à l'abri au village ; sur la route, il fuit et appelle à l'aide.
    ///                 Rattrapé, il perd une partie de sa marchandise et rentre blessé (il ne meurt jamais).
    ///   Joueurs     : salue, interpelle les clients fidèles, commente l'équipement et les exploits,
    ///                 remercie, se méfie des joueurs mal vus, récompense celui qui le sauve.
    ///   Personnalité: change les horaires, les prix, la route, le courage... (NPCPersonality).
    ///
    /// La boutique elle-même (achat / vente) reste dans Merchant, sur l'étal.
    /// </summary>
    public partial class MerchantBrain : NPCAgent
    {
        public enum StallState { Closed, Open, Pause, Danger, Traveling, Injured }

        [Header("Marché")]
        public Merchant shop;
        [Tooltip("Où il se tient derrière le comptoir.")]
        public Vector3 stallSpot;
        [Tooltip("Ce qu'il regarde depuis l'étal (la place).")]
        public Vector3 stallLookAt;
        [Tooltip("L'étal (pour contourner le comptoir : on ne passe pas à travers !). Son avant (+Z) regarde les clients.")]
        public Transform stallTransform;

        [Header("Lieux du village")]
        public Vector3 wellSpot;
        public Vector3 campfireSpot;
        public Vector3 villageCenter;

        [Header("Horaires (ajustés par la personnalité)")]
        public float baseOpenHour = 7.5f;
        public float baseCloseHour = 18f;
        public float sleepHour = 21.5f;

        [Header("Réapprovisionnement")]
        [Tooltip("Il part quand le stock total passe sous ce seuil (ajusté par la personnalité)...")]
        [Range(0f, 1f)] public float restockThreshold = 0.35f;
        [Tooltip("... ou quand autant d'objets sont en rupture.")]
        public int emptyItemsToTravel = 2;
        public List<MerchantDestination> destinations = new List<MerchantDestination>();

        [Header("Danger")]
        [Tooltip("Sous cette part de vie, il est « rattrapé » : il perd une partie de sa marchandise et rentre blessé.")]
        [Range(0.1f, 0.9f)] public float knockdownHealth = 0.35f;
        [Tooltip("Durée de la convalescence, en JOURS de jeu.")]
        public float injuryDays = 1f;
        public float fearRadiusBrave = 7f;
        public float fearRadiusFearful = 15f;

        // ------------------------------------------------------------------ État public

        public StallState State { get; private set; } = StallState.Closed;
        public bool AtStall => !Hidden && FlatDistance(transform.position, stallSpot) < 1.6f;
        /// <summary>On peut acheter et vendre : l'étal est ouvert ET le marchand est derrière.</summary>
        public bool StallOpen => State == StallState.Open && AtStall;
        public string Title => feminine ? "Marchande" : "Marchand";

        public string PlannedDestinationName => plannedTripDay >= 0 && plannedDestination != null ? plannedDestination.displayName : null;

        /// <summary>Pourquoi le marché est fermé (affiché au joueur).</summary>
        public string ClosedReason
        {
            get
            {
                switch (State)
                {
                    case StallState.Traveling:
                        return $"{npcName} est en voyage vers {(tripDestination != null ? tripDestination.displayName : "un autre village")}";
                    case StallState.Injured:
                        return $"{npcName} est blessé{E} et se repose";
                    case StallState.Danger:
                        return $"{npcName} s'est mis{E} à l'abri";
                    case StallState.Pause:
                        return "De retour bientôt";
                    case StallState.Open:
                        return $"{npcName} n'est pas à son étal";
                }
                if (Sleeping) return $"{npcName} dort. Revenez demain matin !";
                return $"Le marché est fermé (ouvert de {HourText(OpenHour)} à {HourText(CloseHour)})";
            }
        }

        // Horaires : un marchand travailleur ouvre plus tôt et ferme plus tard.
        public float OpenHour => baseOpenHour - (personality.diligence - 0.5f) * 2f;
        public float CloseHour => baseCloseHour + (personality.diligence - 0.5f) * 2f;
        public float WakeHour => OpenHour - 1f;
        public bool IsSleepTime => IsBetween(Hour, sleepHour, WakeHour);
        public bool IsOpenTime => IsBetween(Hour, OpenHour, CloseHour);
        public bool IsEvening => IsBetween(Hour, CloseHour, sleepHour);
        public float FearRadius => Mathf.Lerp(fearRadiusFearful, fearRadiusBrave, personality.courage);

        // ------------------------------------------------------------------ Interne

        private enum TripPhase { Prepare, Outbound, AtDestination, Return, Unload }

        private int plannedTripDay = -1;
        private MerchantDestination plannedDestination;
        private bool tripInProgress;
        private TripPhase tripPhase;
        private int tripWaypoint;
        private MerchantDestination tripDestination;
        private List<Vector3> tripRoute;
        private readonly Dictionary<ItemData, int> cargo = new Dictionary<ItemData, int>();

        private bool fleeing;
        private bool pendingDangerComment;
        private float nextCallForHelpLog;

        // Joueur proche (salut, au revoir)
        private bool playerNear, greetedThisVisit;
        private float lastGreetTime = -999f, nextCallOut;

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
            if (shop != null) shop.brain = this;
            Health.cannotDie = true;            // le marchand ne meurt jamais
            Health.protectedFromPlayers = true; // personne ne peut l'attaquer au village
            nextCallOut = Time.time + Random.Range(10f, 30f);
        }

        protected override void SetupActivities()
        {
            sleepActivity = new SleepActivity(this);
            recoverActivity = new RecoverActivity(this);
            tripActivity = new TripActivity(this);

            activities.Add(new FleeActivity(this));
            activities.Add(recoverActivity);
            activities.Add(sleepActivity);
            activities.Add(tripActivity);
            activities.Add(new WorkActivity(this));
            activities.Add(new EatActivity(this));
            activities.Add(new DrinkActivity(this));
            activities.Add(new EveningActivity(this));
            activities.Add(new IdleActivity(this));
        }

        protected override bool KeepsHidden(NPCActivity activity) =>
            activity == sleepActivity || activity == recoverActivity || activity == tripActivity;

        // ================================================================== Contourner le comptoir

        // Le comptoir sépare l'arrière de l'étal (où se tient le marchand) du reste du village :
        // pour passer de l'un à l'autre, on fait le tour par le côté le plus proche.
        protected override IEnumerable<Vector3> Waypoints(Vector3 from, Vector3 to)
        {
            if (stallTransform == null) yield break;

            Vector3 localFrom = stallTransform.InverseTransformPoint(from);
            Vector3 localTo = stallTransform.InverseTransformPoint(to);
            bool fromBehind = IsBehindCounter(localFrom);
            bool toBehind = IsBehindCounter(localTo);
            if (fromBehind == toBehind) yield break;

            Vector3 outside = fromBehind ? localTo : localFrom;
            float side = outside.x >= 0f ? 2.6f : -2.6f;
            Vector3 back = stallTransform.TransformPoint(new Vector3(side, 0f, -1.9f));
            Vector3 front = stallTransform.TransformPoint(new Vector3(side, 0f, 1.3f));
            bool outsideIsInFront = outside.z > -0.6f;

            if (fromBehind)
            {
                yield return back;
                if (outsideIsInFront) yield return front;
            }
            else
            {
                if (outsideIsInFront) yield return front;
                yield return back;
            }
        }

        private static bool IsBehindCounter(Vector3 local) => local.z < -0.6f && local.z > -3f && Mathf.Abs(local.x) < 2f;

        // ================================================================== Prix (personnalité + confiance)

        /// <summary>Multiplicateur du prix d'ACHAT pour ce client.</summary>
        public float PriceFactorFor(Component buyer)
        {
            float trust = TrustOf(buyer);
            float factor = 1f + (personality.greed - 0.5f) * 0.3f;   // avare : jusqu'à +15 %, généreux : -15 %
            factor -= 0.1f * Mathf.Clamp01(trust);                     // client fidèle : jusqu'à -10 %
            if (trust <= -0.2f) factor += 0.2f;                        // client mal vu : +20 %

            // Généreux : petit coup de pouce aux débutants (presque pas d'or).
            if (personality.IsGenerous && shop != null && shop.currency != null && buyer != null)
            {
                var inventory = buyer.GetComponentInParent<Inventory>();
                if (inventory != null && inventory.Count(shop.currency) < 20) factor -= 0.1f;
            }
            return Mathf.Max(0.5f, factor);
        }

        /// <summary>Multiplicateur du prix de RACHAT (ce que le joueur gagne en vendant).</summary>
        public float SellFactorFor(Component seller)
        {
            float trust = TrustOf(seller);
            float factor = 1f - (personality.greed - 0.5f) * 0.3f + 0.05f * Mathf.Clamp01(trust);
            if (trust <= -0.2f) factor -= 0.15f;
            return Mathf.Max(0.3f, factor);
        }

        /// <summary>Appelé par Merchant après chaque achat / vente du joueur.</summary>
        public void OnPlayerTrade(Component player, ItemData item, bool playerBought)
        {
            AddTrust(player, 0.03f);
            if (player != null) AttendTo(player.transform, 3f);
            if (Random.value < 0.5f) Say(NPCLines.ThanksTrade(playerBought));
        }

        public void OnStockOut(ItemData item) => Say(NPCLines.StockOut(item));

        // ================================================================== Réflexion : prévoir un voyage

        protected override void Plan()
        {
            if (shop == null || tripInProgress || Injured || plannedTripDay >= 0) return;
            if (!NeedsRestock()) return;

            MerchantDestination destination = ChooseDestination();
            if (destination == null) return;

            // Il prévient la veille : il partira le lendemain à l'aube.
            plannedDestination = destination;
            plannedTripDay = Day + 1;
            SayIfPlayerNear(NPCLines.TripPlanned(destination.displayName));
            // 🌐 La rumeur se répand dans le village (en multijoueur : message à tous les joueurs proches du village).
            MessageLog.Add($"Rumeur : {npcName} partira demain matin vers {destination.displayName} chercher de la marchandise.",
                           new Color(0.85f, 0.8f, 1f));
        }

        public bool NeedsRestock()
        {
            // Un avare attend que la moitié de ses articles soient épuisés ; un travailleur part plus tôt.
            int emptyNeeded = personality.IsGreedy ? Mathf.Max(emptyItemsToTravel, shop.stock.Count / 2) : emptyItemsToTravel;
            float threshold = restockThreshold + (personality.diligence - 0.5f) * 0.3f - (personality.greed - 0.5f) * 0.3f;
            return shop.EmptyCount >= emptyNeeded || shop.StockRatio < threshold;
        }

        /// <summary>La destination qui remplira le plus son étal.</summary>
        private MerchantDestination ChooseDestination()
        {
            MerchantDestination best = null;
            float bestNeed = 0f;
            foreach (var destination in destinations)
            {
                if (destination == null || destination.route.Count == 0) continue;
                float need = 0f;
                foreach (var item in destination.supplies)
                {
                    var entry = shop.EntryFor(item);
                    if (entry != null) need += 1f - entry.Fill;
                }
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
            tripDestination = plannedDestination ?? ChooseDestination();
            tripInProgress = tripDestination != null;
            if (!tripInProgress) return;

            bool safe = personality.IsFearful && tripDestination.safeRoute.Count > 0;
            tripRoute = safe ? tripDestination.safeRoute : tripDestination.route;
            tripPhase = TripPhase.Prepare;
            tripWaypoint = 0;
            cargo.Clear();
        }

        private void EndTrip()
        {
            tripInProgress = false;
            plannedTripDay = -1;
            plannedDestination = null;
            Exposed = false;
            if (State == StallState.Traveling) State = StallState.Closed;
        }

        private void FillCargo(MerchantDestination destination)
        {
            foreach (var item in destination.supplies)
            {
                var entry = shop.EntryFor(item);
                if (entry == null) continue;
                int amount = Mathf.Max(0, entry.maxQuantity - entry.quantity);
                if (amount <= 0) continue;
                cargo.TryGetValue(item, out int already);
                cargo[item] = already + amount;
            }
        }

        /// <summary>Range la marchandise rapportée sur l'étal. Retourne la liste lisible des objets.</summary>
        private string DeliverCargo()
        {
            var names = new List<string>();
            foreach (var pair in cargo)
            {
                if (pair.Key == null || pair.Value <= 0) continue;
                shop.Restock(pair.Key, pair.Value);
                names.Add($"{pair.Key.displayName} x{pair.Value}");
            }
            cargo.Clear();
            return string.Join(", ", names);
        }

        // ================================================================== Danger : rattrapé par un monstre

        protected override void OnHurt(float amount, GameObject source)
        {
            if (Injured || Health.Normalized > knockdownHealth) return;
            Knockdown();
        }

        private void Knockdown()
        {
            InjuredUntil = Now + injuryDays * 24f;
            string where = tripInProgress && tripDestination != null ? $" sur la route de {tripDestination.displayName}" : "";

            // Une partie de la marchandise tombe sur la route : les joueurs peuvent la ramasser (et la lui revendre !).
            var dropped = new List<ItemData>(cargo.Keys);
            foreach (var item in dropped)
            {
                int lost = Mathf.CeilToInt(cargo[item] * 0.5f);
                cargo[item] -= lost;
                for (int i = 0; i < lost; i++)
                {
                    Vector2 offset = Random.insideUnitCircle * 2f;
                    WorldItem.Spawn(item, 1, transform.position + new Vector3(offset.x, 0.4f, offset.y));
                }
            }

            // Il abandonne le voyage ; ce qui reste dans la charrette sera rangé après sa guérison.
            tripInProgress = false;
            plannedTripDay = -1;
            plannedDestination = null;
            fleeing = false;
            Exposed = false; // il rentre au village : les monstres le laissent
            State = StallState.Injured;

            Act(ActionType.Hurt);
            Say(NPCLines.Knocked());
            MessageLog.Add($"{npcName} a été attaqué{E}{where} ! Une partie de sa marchandise est tombée. {(feminine ? "Elle" : "Il")} rentre blessé{E}.",
                           MessageLog.Bad);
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
            if (shop != null && shop.currency != null && inventory != null)
            {
                int left = inventory.Add(shop.currency, gold);
                if (left > 0) WorldItem.Spawn(shop.currency, left, killer.transform.position + Vector3.up * 0.5f);
            }
            AddTrust(killer.transform, 0.3f);
            AttendTo(killer.transform, 4f);
            Say(NPCLines.RescueThanks(PlayerIdentity.NameOf(killer), gold));
            MessageLog.Add($"{npcName} vous remercie de l'avoir sauvé{E} : +{gold} or.", MessageLog.Good);
        }

        // ================================================================== Perception : le joueur

        protected override void Perceive()
        {
            TrackAttackers();
            if (Player == null || fleeing || State == StallState.Danger) return;

            float distance = DistanceToPlayer;
            bool canChat = !Sleeping && (CurrentActivity == null || CurrentActivity.CanInterrupt || AtStall);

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

            // Un joueur passe près de l'étal ouvert : un bavard l'interpelle.
            if (StallOpen && distance > 7f && distance < 18f && Time.time >= nextCallOut)
            {
                nextCallOut = Time.time + Mathf.Lerp(90f, 30f, personality.talkative);
                if (Random.value < 0.3f + personality.talkative * 0.6f)
                {
                    Act(ActionType.CallOut);
                    Say(NPCLines.CallOut(shop));
                }
            }
        }

        private string GreetLine()
        {
            GameObject p = Player.gameObject;
            string playerName = PlayerIdentity.NameOf(p);
            float trust = TrustOf(Player);

            if (pendingDangerComment)
            {
                pendingDangerComment = false;
                return NPCLines.DangerComment();
            }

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

        // ================================================================== Le joueur lui parle [E]

        public override string Prompt => StallOpen ? $"Parler à {npcName} (marché)" : $"Parler à {npcName}";

        protected override void OnTalk(PlayerInteractor player)
        {
            if (StallOpen && shop != null)
            {
                shop.Interact(player);
                return;
            }
            switch (State)
            {
                case StallState.Traveling:
                    Say($"Je n'ai pas le temps, je suis en route pour {(tripDestination != null ? tripDestination.displayName : "un autre village")} !");
                    break;
                case StallState.Injured:
                    Say("Aïe... Laisse-moi me reposer. Le marché rouvrira bientôt.");
                    break;
                case StallState.Pause:
                    Say("Je fais une pause ! Je reviens à l'étal dans un instant.");
                    break;
                default:
                    if (!IsOpenTime) Say(Random.value < 0.6f ? NPCLines.Night() : NPCLines.Rumor(this));
                    else Say(NPCLines.Rumor(this));
                    break;
            }
        }

        // ================================================================== Sauvegarde

        public override void CaptureState(NPCSave save)
        {
            base.CaptureState(save);
            save.plannedTripDay = plannedTripDay;
            save.plannedDestination = plannedDestination != null ? plannedDestination.id : "";
            if (shop != null) shop.CaptureStock(save.stock);
        }

        public override void RestoreState(NPCSave save)
        {
            // Un voyage en cours n'est pas repris : on remet le marchand chez lui.
            tripInProgress = false;
            tripDestination = null;
            cargo.Clear();
            fleeing = false;
            State = StallState.Closed;

            base.RestoreState(save);

            plannedTripDay = save.plannedTripDay;
            plannedDestination = destinations.Find(d => d != null && d.id == save.plannedDestination);
            if (plannedDestination == null) plannedTripDay = -1;
            if (shop != null) shop.RestoreStock(save.stock);
        }
    }
}
