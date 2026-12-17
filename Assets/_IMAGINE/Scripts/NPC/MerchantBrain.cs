using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// Le cerveau du marchand (voir docs/07_PNJ_ET_MARCHAND.md).
    /// La vie commune (dormir, manger, fuir, voyager, saluer...) est dans VillagerBrain ;
    /// ici, seulement ce qui fait le MARCHAND :
    ///
    ///   Étal        : ouvrir, tenir l'étal, petites occupations, pause, fermer.
    ///   Stock       : quantités réelles ; quand il manque trop d'objets, il annonce un voyage pour le lendemain.
    ///   Voyage      : il ferme l'étal, prépare la charrette, rapporte ce qui manque et annonce l'arrivage.
    ///   Clients     : interpelle les passants, remercie, prix selon la personnalité et la confiance.
    ///
    /// La boutique elle-même (achat / vente) reste dans Merchant, sur l'étal.
    /// </summary>
    public partial class MerchantBrain : VillagerBrain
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

        [Header("Réapprovisionnement")]
        [Tooltip("Il part quand le stock total passe sous ce seuil (ajusté par la personnalité)...")]
        [Range(0f, 1f)] public float restockThreshold = 0.35f;
        [Tooltip("... ou quand autant d'objets sont en rupture.")]
        public int emptyItemsToTravel = 2;

        // ------------------------------------------------------------------ État public

        /// <summary>État de l'étal (les voyages, blessures et dangers passent avant l'état ouvert / fermé).</summary>
        public StallState State
        {
            get
            {
                if (Traveling) return StallState.Traveling;
                if (Injured) return StallState.Injured;
                if (Sheltering) return StallState.Danger;
                return stallState;
            }
        }

        public bool AtStall => !Hidden && FlatDistance(transform.position, stallSpot) < 1.6f;
        /// <summary>On peut acheter et vendre : l'étal est ouvert ET le marchand est derrière.</summary>
        public bool StallOpen => State == StallState.Open && AtStall;
        public string Title => feminine ? "Marchande" : "Marchand";

        // Les horaires de l'étal sont ceux du travail.
        public float OpenHour => WorkStart;
        public float CloseHour => WorkEnd;

        /// <summary>Pourquoi le marché est fermé (affiché au joueur).</summary>
        public string ClosedReason
        {
            get
            {
                switch (State)
                {
                    case StallState.Traveling:
                        return $"{npcName} est en voyage vers {TripDestinationName ?? "un autre village"}";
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

        protected override ItemData Currency => shop != null ? shop.currency : null;
        protected override bool AtWorkplace => AtStall;

        // ------------------------------------------------------------------ Interne

        private StallState stallState = StallState.Closed; // Closed, Open ou Pause
        private float nextCallOut;

        // ================================================================== Mise en place

        protected override void Start()
        {
            base.Start();
            if (shop != null) shop.brain = this;
            nextCallOut = Time.time + Random.Range(10f, 30f);
        }

        protected override void SetupActivities()
        {
            base.SetupActivities();             // dormir, manger, fuir, voyager... (VillagerBrain)
            activities.Add(new WorkActivity(this)); // tenir l'étal
        }

        // ================================================================== Contourner le comptoir

        // Le comptoir sépare l'arrière de l'étal (où se tient le marchand) du reste du village :
        // pour passer de l'un à l'autre, on fait le tour par le côté le plus proche.
        protected override IEnumerable<Vector3> OutsideWaypoints(Vector3 from, Vector3 to)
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

        // ================================================================== Clients

        /// <summary>Appelé par Merchant après chaque achat / vente du joueur.</summary>
        public void OnPlayerTrade(Component player, ItemData item, bool playerBought)
        {
            AddTrust(player, 0.03f);
            if (player != null) AttendTo(player.transform, 3f);
            if (Random.value < 0.5f) Say(NPCLines.ThanksTrade(playerBought));
        }

        public void OnStockOut(ItemData item) => Say(NPCLines.StockOut(item));

        public override string WelcomeLine(string hello) =>
            NPCLines.Pick($"{hello}, voyageur !",
                          "Bienvenue au marché !",
                          "Approche, approche ! J'ai de tout... ou presque.",
                          $"{hello} ! Belle journée pour faire des affaires.");

        // Un joueur passe près de l'étal ouvert : un bavard l'interpelle.
        protected override void PerceivePlayer(float distance)
        {
            if (!StallOpen || distance <= 7f || distance >= 18f || Time.time < nextCallOut) return;
            nextCallOut = Time.time + Mathf.Lerp(90f, 30f, personality.talkative);
            if (Random.value < 0.3f + personality.talkative * 0.6f)
            {
                Act(ActionType.CallOut);
                Say(NPCLines.CallOut(shop));
            }
        }

        // ================================================================== Voyages (réapprovisionnement)

        protected override bool NeedsSupplies()
        {
            if (shop == null) return false;
            // Un avare attend que la moitié de ses articles soient épuisés ; un travailleur part plus tôt.
            int emptyNeeded = personality.IsGreedy ? Mathf.Max(emptyItemsToTravel, shop.stock.Count / 2) : emptyItemsToTravel;
            float threshold = restockThreshold + (personality.diligence - 0.5f) * 0.3f - (personality.greed - 0.5f) * 0.3f;
            return shop.EmptyCount >= emptyNeeded || shop.StockRatio < threshold;
        }

        /// <summary>Ce qui manque sur l'étal parmi ce qu'on trouve à cette destination.</summary>
        protected override float SupplyNeed(TravelDestination destination)
        {
            if (shop == null) return 0f;
            float need = 0f;
            foreach (var item in destination.supplies)
            {
                var entry = shop.EntryFor(item);
                if (entry != null) need += 1f - entry.Fill;
            }
            return need;
        }

        protected override void FillCargo(TravelDestination destination)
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
        protected override string StoreCargo()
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

        // Fermer l'étal, charger la charrette, atteler l'animal (ajouté plus tard avec les animaux).
        protected override IEnumerator PrepareTrip(TravelDestination destination)
        {
            yield return WalkTo(stallSpot, false, 0.3f);
            FacingPoint = stallLookAt;
            stallState = StallState.Closed;
            yield return Do(ActionType.CloseStall);
            yield return Do(ActionType.LoadCart);
            yield return Do(ActionType.HarnessAnimal);
            yield return Do(ActionType.Announce);
        }

        protected override string TripLogLine(TravelDestination destination) =>
            $"{npcName} part vers {destination.displayName}. Le marché est fermé pendant son voyage.";

        protected override IEnumerator GoUnload()
        {
            yield return WalkTo(stallSpot, false, 0.3f);
            FacingPoint = stallLookAt;
        }

        protected override IEnumerator AnnounceArrival(TravelDestination destination, string delivered)
        {
            yield return Do(ActionType.Announce);
            Say(NPCLines.NewArrival(E));
            MessageLog.Add(string.IsNullOrEmpty(delivered)
                               ? $"{npcName} est rentré{E} de {destination.displayName}."
                               : $"Nouvel arrivage chez {npcName} : {delivered} !",
                           MessageLog.Good);
        }

        // ================================================================== Danger

        // Un monstre approche : il ferme l'étal en urgence.
        protected override void OnTakeCover()
        {
            if (stallState == StallState.Open || stallState == StallState.Pause)
            {
                stallState = StallState.Closed;
                Act(ActionType.CloseStall);
            }
        }

        protected override string RecoveredLine() =>
            NPCLines.Pick("Je me sens mieux. Le marché va rouvrir !", $"Remis{E} sur pied ! Merci de votre patience.");

        // ================================================================== Le joueur lui parle [E]

        public override string Prompt => StallOpen ? $"Parler à {npcName} (marché)" : $"Parler à {npcName}";

        protected override void OnTalk(PlayerInteractor player)
        {
            if (StallOpen && shop != null)
            {
                shop.Interact(player);
                return;
            }
            if (State == StallState.Pause) Say("Je fais une pause ! Je reviens à l'étal dans un instant.");
            else Say(IdleTalkLine());
        }

        // ================================================================== Sauvegarde

        public override void CaptureState(NPCSave save)
        {
            base.CaptureState(save);
            if (shop != null) shop.CaptureStock(save.stock);
        }

        public override void RestoreState(NPCSave save)
        {
            stallState = StallState.Closed;
            base.RestoreState(save);
            if (shop != null) shop.RestoreStock(save.stock);
        }
    }
}
