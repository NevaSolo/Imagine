using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// Le cerveau du chasseur (voir docs/07_PNJ_ET_MARCHAND.md, partie « Rurik le chasseur »).
    /// La vie commune (dormir, manger, fuir, voyager, saluer...) est dans VillagerBrain ;
    /// ici, seulement ce qui fait le CHASSEUR :
    ///
    ///   Aube        : la chasse (pister, s'approcher, viser, tirer, dépecer), puis relever ses pièges.
    ///   Journée     : au camp, tanner les peaux, fumer la viande, tailler des flèches ;
    ///                 livrer la viande à l'auberge et le cuir à l'armurerie.
    ///   Garde       : il défend son camp contre les loups ; trop de loups autour → une « battue ».
    ///                 Un monstre unique ? Il le signale, mais ne l'affronte jamais seul.
    ///   Soir        : à son feu de camp... et parfois une bière à l'auberge.
    ///   Plus rien   : sans gibier ni viande, il part au cœur de la forêt (annulé si on lui en vend).
    ///   Joueurs     : respecte ceux qui abattent un monstre unique, remarque peaux et crocs,
    ///                 aime qu'on rapporte sa chasse, grogne devant une carcasse abandonnée,
    ///                 se fâche si on se bat dans son camp.
    /// </summary>
    public partial class HunterBrain : VillagerBrain
    {
        public enum HuntState { Camp, Hunting, Battue, Delivering, Away }

        [Header("Camp")]
        public HuntingCamp camp;
        [Tooltip("Derrière la table de découpe : c'est là que les clients le trouvent.")]
        public Vector3 counterSpot;
        public Vector3 counterLookAt;
        [Tooltip("Au feu de camp (fumage, repas, soirée).")]
        public Vector3 fireSpot;
        public Vector3 fireLookAt;
        [Tooltip("Devant le séchoir à viande.")]
        public Vector3 rackSpot;
        public Vector3 rackLookAt;
        [Tooltip("Devant les cadres à peaux.")]
        public Vector3 frameSpot;
        public Vector3 frameLookAt;
        [Tooltip("Le tonneau d'eau du camp (il ne va pas au puits du village).")]
        public Vector3 waterSpot;

        [Header("Chasse")]
        [Tooltip("Le chemin du terrain de chasse (le dernier point = là où il commence à pister).")]
        public List<Vector3> huntRoute = new List<Vector3>();
        [Tooltip("Ses collets (il les relève après la chasse).")]
        public List<Vector3> trapSpots = new List<Vector3>();
        public float huntRadius = 24f;
        [Tooltip("Il tire d'ici (le gibier ne le remarque pas : il sait se faire discret).")]
        public float aimDistance = 13f;
        public float bowDamage = 18f;
        [Tooltip("L'arc qu'il porte (pour les animations).")]
        public ItemData bowItem;

        [Header("Livraisons")]
        [Tooltip("Le chemin du camp jusqu'au village (auberge, armurerie).")]
        public List<Vector3> villageRoute = new List<Vector3>();

        // ------------------------------------------------------------------ État public

        public HuntState State => huntState;

        public bool AtCamp => camp != null && !Hidden && FlatDistance(transform.position, camp.Center) < 9f;

        /// <summary>On peut commercer avec lui : il est réveillé, au camp, et pas en train de se battre ou de chasser.</summary>
        public bool ServiceOpen =>
            AtCamp && !Sleeping && !Injured && !Traveling && !Sheltering && !Defending && !Exposed &&
            huntState != HuntState.Hunting && huntState != HuntState.Battue;

        public string ClosedReason
        {
            get
            {
                if (Traveling) return $"{npcName} est parti{E} {TripDestinationName ?? "en voyage"}";
                if (Injured) return $"{npcName} est blessé{E} et se repose sous sa tente";
                if (Defending || huntState == HuntState.Battue) return $"{npcName} chasse les loups autour du camp";
                if (Sheltering) return $"{npcName} s'est mis{E} à l'abri";
                switch (huntState)
                {
                    case HuntState.Hunting: return $"{npcName} est à la chasse, de retour dans la matinée";
                    case HuntState.Delivering: return $"{npcName} est parti{E} livrer le village";
                    case HuntState.Away: return $"{npcName} est parti{E} {awayReason}";
                }
                if (Sleeping || Hidden) return $"{npcName} dort sous sa tente. Revenez à l'aube !";
                return $"{npcName} n'est pas au camp";
            }
        }

        protected override ItemData Currency => camp != null ? camp.currency : null;
        protected override bool AtWorkplace => AtCamp;
        protected override bool UsesInn => false;               // il mange à son feu (l'auberge : certains soirs seulement)
        protected override Vector3 MealSpot => fireSpot;
        protected override Vector3 DrinkSpot => waterSpot;

        // ------------------------------------------------------------------ Interne

        private HuntState huntState = HuntState.Camp;
        private string awayReason = "";
        private float nextCallOut;
        private int noGameStreak;
        private int battueKills;
        private int battueKillsDay = -1;
        private int uniqueReportDay = -1;
        private float nextUniqueWarning;
        private readonly HashSet<string> respected = new HashSet<string>();
        private readonly Dictionary<string, int> wastedBy = new Dictionary<string, int>();
        private readonly Dictionary<string, string> wastedKind = new Dictionary<string, string>();
        private readonly HashSet<HuntOrder> announcedOrders = new HashSet<HuntOrder>();

        // ================================================================== Mise en place

        protected override void Start()
        {
            base.Start();
            if (camp != null) camp.brain = this;
            nextCallOut = Time.time + Random.Range(20f, 45f);
        }

        protected override void SetupActivities()
        {
            base.SetupActivities();                   // dormir, manger, fuir, voyager, défendre... (VillagerBrain)
            activities.Add(new HuntActivity(this));     // la chasse de l'aube
            activities.Add(new CampWorkActivity(this)); // le camp : tanner, fumer, flèches, livraisons
            activities.Add(new BattueActivity(this));   // trop de loups autour du camp
        }

        public bool Refuses(Component who) => TrustOf(who) <= -0.3f;

        /// <summary>Il ne combat jamais seul un monstre unique (il le signale, il recule).</summary>
        public override bool WillFight(MonsterAI monster) => monster != null && monster.GetComponent<UniqueMonster>() == null;

        // ================================================================== Réflexion

        protected override void Plan()
        {
            base.Plan();
            if (camp == null) return;
            camp.ForgetOldBounties();

            if (battueKillsDay != Day)
            {
                battueKillsDay = Day;
                battueKills = 0;
            }

            // Trop de loups autour du camp : battue !
            if (!Sleeping && !Hidden && !Traveling && camp.TryStartBattue())
            {
                SayIfPlayerNear(HuntLines.BattueStart(), 30f);
                // 🌐 En multijoueur : annoncé aux joueurs proches du camp et du village.
                MessageLog.Add($"{npcName} annonce une battue : {camp.WolvesNearCamp()} loups rôdent autour du camp des chasseurs. Prime pour qui l'aide !",
                               new Color(0.95f, 0.75f, 0.45f));
            }

            ReportUniqueMonster();
        }

        // Un monstre unique dans sa forêt : il prévient (une fois par jour), et recule s'il s'approche.
        private void ReportUniqueMonster()
        {
            foreach (var monster in MonsterAI.All)
            {
                if (monster == null || monster.IsDead) continue;
                var unique = monster.GetComponent<UniqueMonster>();
                if (unique == null || FlatDistance(monster.transform.position, camp.Center) > 70f) continue;

                if (uniqueReportDay != Day && !Sleeping && !Hidden)
                {
                    uniqueReportDay = Day;
                    SayIfPlayerNear(HuntLines.UniqueSpotted(unique.title), 25f);
                    MessageLog.Add($"{npcName} a repéré {unique.title} dans la forêt de l'est. Il ne l'affrontera pas seul.",
                                   new Color(0.95f, 0.75f, 0.45f));
                }
                if (Time.time >= nextUniqueWarning && !Hidden && FlatDistance(monster.transform.position, transform.position) < 20f)
                {
                    nextUniqueWarning = Time.time + 20f;
                    Say(HuntLines.WontFightUnique(unique.title), 2.5f);
                }
                return;
            }
        }

        // ================================================================== Clients (appelé par HuntingCamp)

        public void OnSold(Component player, ItemData item)
        {
            AddTrust(player, 0.02f);
            if (player != null) AttendTo(player.transform, 3f);
            if (item != null && item.isRanged) Say(HuntLines.SoldBow());
            else if (Random.value < 0.4f) Say(HuntLines.Sold(item));
        }

        /// <summary>Un joueur lui vend sa chasse : il aime qu'on rapporte ce qu'on tue.</summary>
        public void OnBought(Component player, ItemData item)
        {
            bool trophy = camp != null && (item == camp.antlerItem || item == camp.fangItem);
            AddTrust(player, trophy ? 0.04f : 0.025f);
            if (trophy) Say(HuntLines.BoughtTrophy(item));
            else if (Random.value < 0.4f) Say(HuntLines.Bought(item));
        }

        public void OnOrderPlaced(Component player, HuntOrder order)
        {
            AddTrust(player, 0.02f);
            if (player != null) AttendTo(player.transform, 3f);
            Say(HuntLines.OrderTaken(order));
        }

        public void OnOrderCollected(Component player, HuntOrder order)
        {
            AddTrust(player, 0.01f);
            Say(HuntLines.OrderCollected(order));
        }

        public void OnBountyAccepted(Component player, HuntBounty bounty)
        {
            AddTrust(player, 0.01f);
            Say(HuntLines.BountyAccepted(bounty));
        }

        public void OnBountyClaimed(Component player, HuntBounty bounty)
        {
            AddTrust(player, bounty.trust);
            if (player != null) AttendTo(player.transform, 3f);
            Act(ActionType.Trade, player != null ? player.gameObject : null);
            Say(HuntLines.BountyClaimed(bounty));
            // Une battue réussie entre dans le Livre du village (voir VillageChronicle).
            if (bounty.battue && player != null)
                VillageChronicle.Record(ChronicleKind.Battue,
                    $"{PlayerIdentity.NameOf(player.gameObject)} a aidé {npcName} à chasser les loups du camp des chasseurs (battue).",
                    player.gameObject, $"battue:{Day}:{PlayerIdOf(player)}");
        }

        public void OnRecipeTaught(Component player, RecipeData recipe)
        {
            AddTrust(player, 0.02f);
            Say(HuntLines.RecipeTaught(recipe));
        }

        // ================================================================== Ce qui se passe dans la forêt

        /// <summary>Une bête est morte (signalé par le camp, voir HuntRecords).</summary>
        public void OnBeastKilled(string kind, GameObject killer, bool nearCamp)
        {
            if (killer == gameObject && camp != null && kind == camp.battueBounty.target) battueKills++;

            // Un joueur abat un loup près du camp pendant la battue : il apprécie.
            if (killer != null && killer.CompareTag("Player") && nearCamp && camp != null && camp.BattueActive &&
                kind == camp.battueBounty.target && !Hidden && DistanceToPlayer < 35f)
                Say(NPCLines.Pick("Bien tiré !", "Un de moins.", "Hm. Tu sais te battre."), 2.5f);
        }

        /// <summary>Un joueur a laissé pourrir sa chasse : il le saura (et il le dira).</summary>
        public void OnGameWasted(string kind, GameObject killer, Vector3 where)
        {
            if (killer == null) return;
            string id = PlayerIdOf(killer.transform);
            if (id == null) return;
            wastedBy.TryGetValue(id, out int count);
            wastedBy[id] = count + 1;
            wastedKind[id] = kind;
            AddTrust(id, -0.04f);
            MessageLog.Add($"Une carcasse de {kind.ToLower()} pourrit dans la forêt. {npcName} n'aimera pas ça.", MessageLog.Warning);
        }

        /// <summary>Quelqu'un se bat dans son camp.</summary>
        public void OnCampFight(GameObject player)
        {
            if (player == null || Hidden) return;
            AddTrust(player.transform, -0.15f);
            AttendTo(player.transform, 4f);
            Act(ActionType.Point, player);
            Say(HuntLines.CampFight(), 3f);
            MessageLog.Add($"{npcName} vous a vu frapper quelqu'un dans son camp. Il est furieux.", MessageLog.Warning);
        }

        protected override void OnHitByPlayer(GameObject player)
        {
            base.OnHitByPlayer(player);
            if (player == null) return;
            AddTrust(player.transform, -0.05f); // frapper un Orc dans son propre camp...
            Say(HuntLines.HitByPlayer(), 2.5f);
        }

        // ================================================================== Perception : le joueur

        protected override void PerceivePlayer(float distance)
        {
            if (camp == null || !ServiceOpen || distance <= 6f || distance >= 20f || Time.time < nextCallOut) return;
            if (camp.BattueActive && !camp.HasAccepted(Player, true))
            {
                nextCallOut = Time.time + 60f;
                Act(ActionType.CallOut);
                Say(HuntLines.BattueCall());
            }
            else if (camp.LowMeat || camp.LowHides)
            {
                nextCallOut = Time.time + Mathf.Lerp(180f, 80f, personality.talkative);
                Act(ActionType.CallOut);
                Say(HuntLines.BuyingMeat(camp.LowMeat, camp.LowHides));
            }
        }

        protected override string GreetLine()
        {
            GameObject p = Player.gameObject;
            string id = PlayerIdOf(Player);
            string playerName = PlayerIdentity.NameOf(p);

            if (Refuses(Player)) return HuntLines.Refuse();

            // Une carcasse abandonnée : il ne laisse pas passer.
            if (id != null && wastedBy.TryGetValue(id, out int wasted) && wasted > 0)
            {
                wastedBy[id] = 0;
                return HuntLines.Wasted(wastedKind.TryGetValue(id, out string kind) ? kind : "bête");
            }

            if (camp != null)
            {
                if (camp.DoneCountFor(Player) > 0) return HuntLines.BountyDone();
                if (camp.ReadyCountFor(Player) > 0) return HuntLines.OrderWaiting();
            }

            // Un monstre unique abattu par ce joueur : le respect d'un chasseur (une fois par exploit).
            foreach (var record in WorldState.DefeatedMonsters)
            {
                if (record.defeatedBy != playerName || respected.Contains(record.monsterId)) continue;
                respected.Add(record.monsterId);
                AddTrust(Player, 0.05f);
                return HuntLines.RespectUnique(record.monsterTitle);
            }

            if (camp != null && camp.BattueActive && !camp.HasAccepted(Player, true)) return HuntLines.BattueCall();

            // Il sent le gibier que porte le joueur.
            var inventory = p.GetComponent<Inventory>();
            if (inventory != null && camp != null && Random.value < 0.5f)
            {
                foreach (var item in new[] { camp.antlerItem, camp.fangItem, camp.hideItem })
                    if (item != null && inventory.Has(item, 1)) return HuntLines.YouCarry(item);
            }

            var equipment = p.GetComponent<PlayerEquipment>();
            if (equipment != null && equipment.MainHand != null && equipment.MainHand.isRanged && Random.value < 0.4f)
                return HuntLines.YourBow();

            return base.GreetLine();
        }

        public override string WelcomeLine(string hello) => HuntLines.Welcome(hello);

        protected override string RecoveredLine() =>
            NPCLines.Pick("Les Orcs guérissent vite. Je reprends la chasse.", "Debout. Le camp ne se garde pas tout seul.");

        protected override string TakeCoverLine() => NPCLines.Pick("À la tente !", "Pas celui-là. Je recule.");

        // ================================================================== Voyages (le cœur de la forêt)

        protected override bool NeedsSupplies() =>
            camp != null && ((camp.LowMeat && camp.LowHides && noGameStreak >= 1) || camp.quiver <= 0);

        protected override float SupplyNeed(TravelDestination destination)
        {
            if (camp == null) return 0f;
            float need = 0f;
            foreach (var item in destination.supplies)
            {
                if (camp.Buys(item)) need += 1f - camp.FillOf(item);
                else if (item == camp.arrowItem) need += 1f - camp.quiver / (float)Mathf.Max(1, camp.maxQuiver);
            }
            return need;
        }

        protected override void FillCargo(TravelDestination destination)
        {
            foreach (var item in destination.supplies)
            {
                int amount;
                if (item == camp.arrowItem) amount = camp.maxQuiver - camp.quiver;       // il taille des flèches là-bas
                else if (camp.Buys(item)) amount = Mathf.Min(4, camp.MaxOf(item) - camp.StockOf(item));
                else continue;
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
                int added = camp.AddSupplies(pair.Key, pair.Value);
                if (added > 0) names.Add($"{pair.Key.displayName} x{added}");
            }
            cargo.Clear();
            noGameStreak = 0;
            return string.Join(", ", names);
        }

        protected override IEnumerator PrepareTrip(TravelDestination destination)
        {
            huntState = HuntState.Camp;
            yield return WalkTo(counterSpot, false, 0.3f);
            FacingPoint = counterLookAt;
            yield return Do(ActionType.LoadCart); // son sac et ses lances
            yield return Do(ActionType.Announce);
        }

        protected override string TripPlannedLine(TravelDestination destination) => HuntLines.TripPlanned(destination.displayName);
        protected override string TripLogLine(TravelDestination destination) =>
            $"{npcName} part vers {destination.displayName} : plus de gibier autour du camp. Le camp des chasseurs est fermé jusqu'à son retour.";

        protected override IEnumerator GoUnload()
        {
            yield return WalkTo(rackSpot, false, 0.3f);
            FacingPoint = rackLookAt;
        }

        protected override IEnumerator AnnounceArrival(TravelDestination destination, string delivered)
        {
            Say(HuntLines.BackFromTrip());
            MessageLog.Add(string.IsNullOrEmpty(delivered)
                               ? $"{npcName} est rentré{E} de {destination.displayName}."
                               : $"{npcName} est rentré{E} de {destination.displayName} avec : {delivered}.",
                           MessageLog.Good);
            yield break;
        }

        // ================================================================== Danger

        protected override void OnTakeCover()
        {
            if (huntState != HuntState.Away) huntState = HuntState.Camp;
        }

        // ================================================================== Le joueur lui parle [E]

        public override string Prompt => ServiceOpen ? $"Parler à {npcName} (camp des chasseurs)" : $"Parler à {npcName}";

        protected override void OnTalk(PlayerInteractor player)
        {
            if (ServiceOpen && camp != null)
            {
                camp.Interact(player);
                return;
            }
            switch (huntState)
            {
                case HuntState.Hunting: Say("Chut ! Tu vas faire fuir le gibier. Au camp, plus tard."); break;
                case HuntState.Battue: Say("Pas le moment ! Les loups !"); break;
                case HuntState.Delivering: Say("Je livre le village. Au camp, plus tard."); break;
                case HuntState.Away: Say($"Pas maintenant, je vais {awayReason}."); break;
                default: Say(IdleTalkLine()); break;
            }
        }

        // ================================================================== Sauvegarde

        public override void CaptureState(NPCSave save)
        {
            base.CaptureState(save);
            if (camp != null) camp.Capture(save);
        }

        public override void RestoreState(NPCSave save)
        {
            huntState = HuntState.Camp;
            base.RestoreState(save);
            if (camp != null) camp.Restore(save);
        }
    }
}
