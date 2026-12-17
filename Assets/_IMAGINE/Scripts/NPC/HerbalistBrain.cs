using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// Le cerveau de l'herboriste (voir docs/07_PNJ_ET_MARCHAND.md, partie « Ysolde l'herboriste »).
    /// La vie commune (dormir, manger, fuir, voyager, saluer...) est dans VillagerBrain ;
    /// ici, seulement ce qui fait l'HERBORISTE :
    ///
    ///   Journée     : cueillette du matin à l'orée de la forêt, jardin (arroser, récolter), chaudron
    ///                 (broyer, remuer, mettre en fiole), étagères, livraison de potions à la marchande.
    ///   Soins       : elle va soigner les villageois blessés chez eux (convalescence divisée par deux),
    ///                 et soigne les joueurs à son officine (gratuit pour un mourant).
    ///   Pleine lune : la nuit, elle part cueillir la fleur de lune près des ruines du golem. Risqué !
    ///   Plantes     : elle rachète les plantes ; sans racines, elle part à la carrière.
    ///   Joueurs     : remarque le poison et les blessures, s'émerveille devant une fleur de lune,
    ///                 n'aime pas qu'on pille son jardin.
    /// </summary>
    public partial class HerbalistBrain : VillagerBrain
    {
        public enum HerbState { Closed, Gathering, Working, Pause, Away }

        [Header("Herboristerie")]
        public Apothecary apothecary;
        [Tooltip("Derrière l'établi : c'est là que les clients la trouvent.")]
        public Vector3 counterSpot;
        public Vector3 counterLookAt;
        [Tooltip("Devant le chaudron.")]
        public Vector3 cauldronSpot;
        public Vector3 cauldronLookAt;
        [Tooltip("Devant le séchoir (où elle range les plantes).")]
        public Vector3 rackSpot;
        public Vector3 rackLookAt;
        [Tooltip("Au milieu de son jardin.")]
        public Vector3 gardenSpot;
        public List<HerbPlant> garden = new List<HerbPlant>();

        [Header("Cueillettes")]
        [Tooltip("Le chemin de la cueillette du matin (orée de la forêt). Le dernier point est le lieu de cueillette.")]
        public List<Vector3> gatherRoute = new List<Vector3>();
        [Tooltip("Le chemin de la fleur de lune (ruines du nord), les nuits de pleine lune.")]
        public List<Vector3> moonRoute = new List<Vector3>();
        public float gatherRadius = 16f;

        // ------------------------------------------------------------------ État public

        public HerbState State
        {
            get
            {
                if (Traveling || Injured || Sheltering) return HerbState.Closed;
                return herbState;
            }
        }

        public bool AtCounter => !Hidden && FlatDistance(transform.position, counterSpot) < 4.5f;

        /// <summary>On peut acheter, se faire soigner, commander : elle travaille à son officine.</summary>
        public bool ServiceOpen => State == HerbState.Working && AtCounter;

        /// <summary>Elle remue le chaudron (il bouillonne et luit).</summary>
        public bool Brewing { get; private set; }

        public float WorkSpeed => 0.8f + 0.4f * personality.diligence;

        public string ClosedReason
        {
            get
            {
                if (Traveling) return $"{npcName} est parti{E} chercher des plantes ({TripDestinationName ?? "en voyage"})";
                if (Injured) return $"{npcName} est blessé{E} et se repose";
                if (Sheltering) return $"{npcName} s'est mis{E} à l'abri";
                switch (herbState)
                {
                    case HerbState.Gathering: return $"{npcName} est parti{E} cueillir à l'orée de la forêt, de retour bientôt";
                    case HerbState.Away: return $"{npcName} est parti{E} {awayReason}";
                    case HerbState.Pause: return "De retour bientôt";
                    case HerbState.Working: return $"{npcName} n'est pas à son établi";
                }
                if (Sleeping) return $"{npcName} dort. Revenez demain matin !";
                return $"L'herboristerie est fermée (ouverte de {HourText(WorkStart)} à {HourText(WorkEnd)})";
            }
        }

        protected override ItemData Currency => apothecary != null ? apothecary.currency : null;
        protected override bool AtWorkplace => AtCounter;

        // ------------------------------------------------------------------ Interne

        private HerbState herbState = HerbState.Closed;
        private string awayReason = "";
        private float nextCallOut;

        // ================================================================== Mise en place

        protected override void Start()
        {
            base.Start();
            if (apothecary != null) apothecary.brain = this;
            foreach (var plant in garden)
                if (plant != null) plant.owner = this;
            nextCallOut = Time.time + Random.Range(20f, 45f);
        }

        protected override void SetupActivities()
        {
            base.SetupActivities();                    // dormir, manger, fuir, voyager... (VillagerBrain)
            activities.Add(new HerbalWorkActivity(this)); // tenir l'officine
            activities.Add(new CareActivity(this));       // soigner les villageois blessés
            activities.Add(new MoonflowerActivity(this)); // la cueillette de pleine lune
        }

        public bool Refuses(Component who) => TrustOf(who) <= -0.3f;

        // ================================================================== Clients (appelé par Apothecary)

        public void OnRemedySold(Component player, ItemData item)
        {
            AddTrust(player, 0.02f);
            if (player != null) AttendTo(player.transform, 3f);
            if (Random.value < 0.5f) Say(HerbLines.RemedySold(item));
        }

        public void OnPlayerHealed(Component player, bool poisoned, bool free)
        {
            AddTrust(player, free ? 0.02f : 0.03f);
            if (player != null) AttendTo(player.transform, 4f);
            Act(ActionType.Treat, player != null ? player.gameObject : null);
            Say(HerbLines.Healed(poisoned, free));
        }

        public void OnOrderPlaced(Component player, HerbOrder order)
        {
            AddTrust(player, 0.03f);
            if (player != null) AttendTo(player.transform, 3f);
            Say(HerbLines.OrderTaken(order, apothecary.ReadyEstimate(order)));
        }

        public void OnOrderCollected(Component player, HerbOrder order)
        {
            AddTrust(player, 0.02f);
            Say(HerbLines.OrderCollected(order));
        }

        public void OnOrderReady(HerbOrder order)
        {
            if (Player == null || PlayerIdOf(Player) != order.ownerId) return;
            if (DistanceToPlayer < 25f)
            {
                Act(ActionType.Announce);
                Say(HerbLines.OrderReady(order));
            }
            MessageLog.Add($"{order.Title} : c'est prêt chez {npcName} !", MessageLog.Good);
        }

        public void OnHerbBought(Component player, ItemData item)
        {
            // Un cueilleur fidèle devient un habitué (meilleurs prix, recettes).
            AddTrust(player, item == apothecary.flowerItem ? 0.06f : 0.02f);
            if (item == apothecary.flowerItem) Say(HerbLines.ThanksMoonflower());
            else if (Random.value < 0.35f) Say(HerbLines.ThanksHerb(item));
        }

        public void OnRecipeTaught(Component player, RecipeData recipe)
        {
            AddTrust(player, 0.02f);
            Say(HerbLines.RecipeTaught(recipe));
        }

        /// <summary>Un joueur a cueilli dans son jardin. Si elle le voit, elle se fâche.</summary>
        public void OnGardenPicked(Component player)
        {
            if (player == null || Hidden || Sleeping || FlatDistance(transform.position, player.transform.position) > 20f) return;
            AddTrust(player, -0.12f);
            AttendTo(player.transform, 4f);
            Act(ActionType.Point, player.gameObject);
            Say(HerbLines.GardenPicked());
            MessageLog.Add($"{npcName} vous a vu cueillir dans son jardin. Elle n'apprécie pas.", MessageLog.Warning);
        }

        // ================================================================== Perception : le joueur

        protected override void PerceivePlayer(float distance)
        {
            if (!ServiceOpen || apothecary == null || !apothecary.Low || distance <= 6f || distance >= 18f || Time.time < nextCallOut) return;
            nextCallOut = Time.time + Mathf.Lerp(150f, 60f, personality.talkative);
            Act(ActionType.CallOut);
            Say(HerbLines.BuyingHerbs(apothecary.LowLeaves, apothecary.LowRoots));
        }

        protected override string GreetLine()
        {
            GameObject p = Player.gameObject;
            var buffs = p.GetComponent<PlayerBuffs>();
            var health = p.GetComponent<Health>();
            var inventory = p.GetComponent<Inventory>();

            if (Refuses(Player)) return HerbLines.Refuse();
            if (buffs != null && buffs.IsPoisoned) return HerbLines.YouArePoisoned();
            if (health != null && health.Normalized < 0.5f) return HerbLines.YouAreHurt();
            if (apothecary != null && apothecary.ReadyCountFor(Player) > 0) return HerbLines.OrderWaiting();
            if (inventory != null && apothecary != null)
            {
                if (apothecary.flowerItem != null && inventory.Has(apothecary.flowerItem, 1)) return HerbLines.YouHaveMoonflower();
                if (apothecary.rootItem != null && inventory.Has(apothecary.rootItem, 3) && Random.value < 0.5f) return HerbLines.YouHaveRoots();
            }
            return base.GreetLine();
        }

        public override string WelcomeLine(string hello) => HerbLines.Welcome(hello);

        protected override string RecoveredLine() =>
            NPCLines.Pick("Mes propres remèdes m'ont remise sur pied. L'herboristerie rouvre.", "Ça va mieux. Qui a besoin de soins ?");

        // ================================================================== Voyages (les racines)

        protected override bool NeedsSupplies() => apothecary != null && apothecary.LowRoots;

        protected override float SupplyNeed(TravelDestination destination)
        {
            if (apothecary == null) return 0f;
            float need = 0f;
            foreach (var item in destination.supplies)
                if (apothecary.Buys(item)) need += 1f - apothecary.FillOf(item);
            return need;
        }

        protected override void FillCargo(TravelDestination destination)
        {
            foreach (var item in destination.supplies)
            {
                if (!apothecary.Buys(item)) continue;
                int amount = Mathf.Max(0, apothecary.MaxOf(item) - apothecary.StockOf(item));
                if (amount <= 0) continue;
                cargo.TryGetValue(item, out int already);
                cargo[item] = already + amount;
            }
        }

        protected override string StoreCargo()
        {
            var names = new List<string>();
            foreach (var pair in cargo)
            {
                if (pair.Key == null || pair.Value <= 0) continue;
                int added = apothecary.AddSupplies(pair.Key, pair.Value);
                if (added > 0) names.Add($"{pair.Key.displayName} x{added}");
            }
            cargo.Clear();
            return string.Join(", ", names);
        }

        protected override IEnumerator PrepareTrip(TravelDestination destination)
        {
            herbState = HerbState.Closed;
            Brewing = false;
            yield return WalkTo(counterSpot, false, 0.3f);
            FacingPoint = counterLookAt;
            yield return Do(ActionType.CloseStall);
            yield return Do(ActionType.LoadCart); // ses paniers
            yield return Do(ActionType.Announce);
        }

        protected override string TripPlannedLine(TravelDestination destination) => HerbLines.TripPlanned(destination.displayName);
        protected override string TripLogLine(TravelDestination destination) =>
            $"{npcName} part vers {destination.displayName} chercher des racines. L'herboristerie est fermée jusqu'à son retour.";

        protected override IEnumerator GoUnload()
        {
            yield return WalkTo(rackSpot, false, 0.3f);
            FacingPoint = rackLookAt;
        }

        protected override IEnumerator AnnounceArrival(TravelDestination destination, string delivered)
        {
            Say(HerbLines.BackFromTrip());
            MessageLog.Add(string.IsNullOrEmpty(delivered)
                               ? $"{npcName} est rentré{E} de {destination.displayName}."
                               : $"{npcName} est rentré{E} de {destination.displayName} avec : {delivered}.",
                           MessageLog.Good);
            yield break;
        }

        // ================================================================== Danger

        protected override void OnTakeCover()
        {
            Brewing = false;
            if (herbState != HerbState.Closed) herbState = HerbState.Pause;
        }

        // ================================================================== Le joueur lui parle [E]

        public override string Prompt => ServiceOpen ? $"Parler à {npcName} (herboristerie)" : $"Parler à {npcName}";

        protected override void OnTalk(PlayerInteractor player)
        {
            if (ServiceOpen && apothecary != null)
            {
                apothecary.Interact(player);
                return;
            }
            switch (herbState)
            {
                case HerbState.Pause: Say("Je reviens à mon établi dans un instant."); break;
                case HerbState.Away: Say($"Pas maintenant, je vais {awayReason}."); break;
                case HerbState.Gathering: Say("Chut... Je cueille. Repasse à mon établi tout à l'heure."); break;
                default: Say(IdleTalkLine()); break;
            }
        }

        // ================================================================== Sauvegarde

        public override void CaptureState(NPCSave save)
        {
            base.CaptureState(save);
            if (apothecary != null) apothecary.Capture(save);
        }

        public override void RestoreState(NPCSave save)
        {
            herbState = HerbState.Closed;
            Brewing = false;
            base.RestoreState(save);
            if (apothecary != null) apothecary.Restore(save);
        }
    }
}
