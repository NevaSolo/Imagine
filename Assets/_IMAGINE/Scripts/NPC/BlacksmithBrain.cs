using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// Le cerveau du forgeron (voir docs/07_PNJ_ET_MARCHAND.md, partie « Tora la forgeronne »).
    /// La vie commune (dormir, manger, fuir, voyager, saluer...) est dans VillagerBrain ;
    /// ici, seulement ce qui fait le FORGERON :
    ///
    ///   Journée     : se lever tôt, allumer la forge (≈ 1 h pour qu'elle chauffe), forger, couvrir les braises le soir.
    ///   Commandes   : réparer, forger sur commande, fondre le minerai (le carnet est dans Smithy).
    ///                 Il appelle le joueur quand sa commande est prête.
    ///   Atelier     : sans commande, il forge ce qui manque à l'armurerie (Borin) et va la livrer,
    ///                 ou fond sa propre réserve de minerai.
    ///   Matières    : il rachète bois et minerai aux joueurs ; s'il en manque, il part en chercher (forêt, carrière).
    ///   Danger      : courageux, il défend le village avec son marteau (voir VillagerBrain.defendsVillage).
    ///   Joueurs     : remarque l'usure de ton équipement, s'intéresse à tes exploits.
    /// </summary>
    public partial class BlacksmithBrain : VillagerBrain
    {
        public enum ForgeState { Closed, Heating, Working, Pause, Delivering }

        [Header("Forge")]
        public Smithy smithy;
        [Tooltip("Où il se tient pour attiser le feu (devant le foyer).")]
        public Vector3 forgeSpot;
        public Vector3 forgeLookAt;
        [Tooltip("Où il se tient pour marteler (devant l'enclume). C'est là que les clients le trouvent.")]
        public Vector3 anvilSpot;
        public Vector3 anvilLookAt;
        [Tooltip("Où il trempe les pièces (devant le baquet d'eau).")]
        public Vector3 quenchSpot;
        public Vector3 quenchLookAt;
        [Tooltip("Où il range le bois et le minerai rapportés de voyage.")]
        public Vector3 storeSpot;

        // ------------------------------------------------------------------ État public

        public ForgeState State
        {
            get
            {
                if (Traveling || Injured || Sheltering) return ForgeState.Closed;
                return forgeState;
            }
        }

        public bool AtAnvil => !Hidden && FlatDistance(transform.position, anvilSpot) < 3.5f;

        /// <summary>On peut passer commande : il travaille à la forge (même pendant qu'elle chauffe).</summary>
        public bool ServiceOpen => (State == ForgeState.Working || State == ForgeState.Heating) && AtAnvil;

        /// <summary>Il entretient le feu (la forge chauffe et brûle du bois). Pendant une livraison, le feu reste allumé.</summary>
        public bool FireTended => State == ForgeState.Working || State == ForgeState.Heating || State == ForgeState.Delivering;

        /// <summary>Heures de travail abattues par heure de jeu (un travailleur va plus vite).</summary>
        public float WorkSpeed => 0.8f + 0.4f * personality.diligence;

        public string Title => feminine ? "Forgeronne" : "Forgeron";

        public string ClosedReason
        {
            get
            {
                if (Traveling) return $"{npcName} est parti{E} chercher des matériaux ({TripDestinationName ?? "en voyage"})";
                if (Injured) return $"{npcName} est blessé{E} et se repose";
                if (Sheltering) return $"{npcName} s'est mis{E} à l'abri";
                if (forgeState == ForgeState.Pause) return "De retour bientôt";
                if (forgeState == ForgeState.Delivering) return $"{npcName} livre l'armurerie, de retour dans un instant";
                if (forgeState == ForgeState.Working || forgeState == ForgeState.Heating) return $"{npcName} n'est pas à l'enclume";
                if (Sleeping) return $"{npcName} dort. Revenez demain matin !";
                return $"La forge est fermée (ouverte de {HourText(WorkStart)} à {HourText(WorkEnd)})";
            }
        }

        protected override ItemData Currency => smithy != null ? smithy.currency : null;
        protected override bool AtWorkplace => AtAnvil;

        // ------------------------------------------------------------------ Interne

        private ForgeState forgeState = ForgeState.Closed;
        private float nextCallOut;

        // ================================================================== Mise en place

        protected override void Start()
        {
            base.Start();
            if (smithy != null) smithy.brain = this;
            nextCallOut = Time.time + Random.Range(15f, 40f);
        }

        protected override void SetupActivities()
        {
            base.SetupActivities();                 // dormir, manger, fuir, défendre, voyager... (VillagerBrain)
            activities.Add(new ForgeActivity(this)); // travailler à la forge
        }

        // ================================================================== Commandes (appelé par Smithy)

        public void OnOrderPlaced(Component player, SmithOrder order)
        {
            AddTrust(player, 0.03f);
            if (player != null) AttendTo(player.transform, 3f);
            Say(SmithLines.OrderTaken(order, smithy.ReadyEstimate(order)));
        }

        public void OnOrderCollected(Component player, SmithOrder order)
        {
            AddTrust(player, 0.02f);
            if (player != null) AttendTo(player.transform, 3f);
            Say(SmithLines.OrderCollected(order));
        }

        public void OnMaterialBought(Component player, ItemData item)
        {
            AddTrust(player, 0.02f);
            if (Random.value < 0.4f) Say(SmithLines.ThanksMaterial(item));
        }

        /// <summary>Une commande est terminée : il prévient le joueur s'il est dans les parages.</summary>
        public void OnOrderReady(SmithOrder order)
        {
            if (Player == null) return;
            if (PlayerIdOf(Player) != order.ownerId) return; // 🌐 en multijoueur : prévenir CE joueur-là
            if (DistanceToPlayer < 25f)
            {
                Act(ActionType.Announce);
                Say(SmithLines.OrderReady(order));
            }
            MessageLog.Add($"{order.Title} : c'est prêt à la forge de {npcName} !", MessageLog.Good);
        }

        // ================================================================== Perception : le joueur

        protected override void PerceivePlayer(float distance)
        {
            // Il manque de bois ou de minerai : il le crie aux passants.
            if (!AtAnvil || !FireTended || distance <= 7f || distance >= 20f || Time.time < nextCallOut) return;
            if (smithy == null || (!smithy.LowFuel && !smithy.LowMetal)) return;
            nextCallOut = Time.time + Mathf.Lerp(120f, 45f, personality.talkative);
            Act(ActionType.CallOut);
            Say(SmithLines.BuyingMaterials(smithy.LowFuel, smithy.LowMetal));
        }

        protected override string GreetLine()
        {
            GameObject p = Player.gameObject;

            // Une commande l'attend ?
            if (smithy != null && smithy.ReadyCountFor(Player) > 0) return SmithLines.OrderWaiting();

            // Son équipement est très usé ? Un forgeron le remarque tout de suite.
            var equipment = p.GetComponent<PlayerEquipment>();
            InventorySlot worn = MostWorn(equipment);
            if (worn != null) return SmithLines.WornGear(worn.item);

            // Un exploit ? Elle aimerait travailler un morceau de ce monstre.
            string playerName = PlayerIdentity.NameOf(p);
            if (Random.value < 0.3f)
            {
                foreach (var record in WorldState.DefeatedMonsters)
                    if (record.defeatedBy == playerName) return SmithLines.ExploitComment(record);
            }
            return base.GreetLine();
        }

        // L'objet équipé le plus usé (sous 25 %), ou null.
        private static InventorySlot MostWorn(PlayerEquipment equipment)
        {
            if (equipment == null) return null;
            InventorySlot worst = null;
            float worstRatio = 0.25f;
            foreach (var slot in new[] { equipment.MainHandSlot, equipment.ArmorSlot })
            {
                if (slot == null || slot.IsEmpty || !slot.item.HasDurability) continue;
                float ratio = slot.durability / (float)slot.item.maxDurability;
                if (ratio < worstRatio)
                {
                    worstRatio = ratio;
                    worst = slot;
                }
            }
            return worst;
        }

        public override string WelcomeLine(string hello) =>
            NPCLines.Pick($"{hello}. Bienvenue à la forge. Attention, ça brûle.",
                          $"{hello} ! Quelque chose à réparer ?",
                          "Approche, mais pas trop près du feu.",
                          $"{hello}. Si c'est en fer, je peux le faire.");

        // ================================================================== Voyages (bois et minerai)

        protected override bool NeedsSupplies() => smithy != null && (smithy.LowFuel || smithy.LowMetal);

        protected override float SupplyNeed(TravelDestination destination)
        {
            if (smithy == null) return 0f;
            float need = 0f;
            foreach (var item in destination.supplies)
                if (smithy.Buys(item)) need += 1f - smithy.FillOf(item);
            return need;
        }

        protected override void FillCargo(TravelDestination destination)
        {
            foreach (var item in destination.supplies)
            {
                if (!smithy.Buys(item)) continue;
                int amount = Mathf.Max(0, smithy.MaxOf(item) - smithy.StockOf(item));
                if (amount <= 0) continue;
                cargo.TryGetValue(item, out int already);
                cargo[item] = already + amount;
            }
        }

        protected override string StoreCargo()
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (var pair in cargo)
            {
                if (pair.Key == null || pair.Value <= 0) continue;
                int added = smithy.AddSupplies(pair.Key, pair.Value);
                if (added > 0) names.Add($"{pair.Key.displayName} x{added}");
            }
            cargo.Clear();
            return string.Join(", ", names);
        }

        // Couvrir les braises et prendre les paniers.
        protected override IEnumerator PrepareTrip(TravelDestination destination)
        {
            forgeState = ForgeState.Closed;
            yield return WalkTo(forgeSpot, false, 0.3f);
            FacingPoint = forgeLookAt;
            yield return Do(ActionType.CoverFire);
            yield return Do(ActionType.LoadCart);
            yield return Do(ActionType.Announce);
        }

        protected override string TripPlannedLine(TravelDestination destination) => SmithLines.TripPlanned(destination.displayName, smithy);
        protected override string TripLogLine(TravelDestination destination) =>
            $"{npcName} part vers {destination.displayName} chercher de quoi faire tourner la forge. Les commandes attendront son retour.";

        protected override IEnumerator GoUnload()
        {
            yield return WalkTo(storeSpot, false, 0.4f);
            FacingPoint = null;
        }

        protected override IEnumerator AnnounceArrival(TravelDestination destination, string delivered)
        {
            Say(SmithLines.BackFromTrip());
            MessageLog.Add(string.IsNullOrEmpty(delivered)
                               ? $"{npcName} est rentré{E} de {destination.displayName}."
                               : $"{npcName} est rentré{E} de {destination.displayName} avec : {delivered}. La forge va rallumer !",
                           MessageLog.Good);
            yield break;
        }

        // ================================================================== Danger

        protected override void OnTakeCover()
        {
            if (forgeState != ForgeState.Closed) forgeState = ForgeState.Pause;
        }

        protected override string RecoveredLine() =>
            NPCLines.Pick("Ça va mieux. La forge va reprendre !", $"Remis{E} sur pied ! Vos commandes avancent de nouveau.");

        // ================================================================== Le joueur lui parle [E]

        public override string Prompt => ServiceOpen ? $"Parler à {npcName} (forge)" : $"Parler à {npcName}";

        protected override void OnTalk(PlayerInteractor player)
        {
            if (ServiceOpen && smithy != null)
            {
                smithy.Interact(player);
                return;
            }
            if (forgeState == ForgeState.Pause) Say("Je reviens à l'enclume dans un instant !");
            else if (forgeState == ForgeState.Delivering) Say("Je livre Borin, j'en ai pour une minute.");
            else Say(IdleTalkLine());
        }

        // ================================================================== Sauvegarde

        public override void CaptureState(NPCSave save)
        {
            base.CaptureState(save);
            if (smithy != null) smithy.Capture(save);
        }

        public override void RestoreState(NPCSave save)
        {
            forgeState = ForgeState.Closed;
            base.RestoreState(save);
            if (smithy != null) smithy.Restore(save);
        }
    }
}
