using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>
    /// Le cerveau de l'Ancien (voir docs/07_PNJ_ET_MARCHAND.md, partie « Aldric, l'Ancien »).
    /// La vie commune (dormir, manger, boire, fuir, saluer...) est dans VillagerBrain ;
    /// ici, seulement ce qui fait l'ANCIEN. Il est vieux et lent (canne), bavard, sage, pas avare, peureux.
    ///
    ///   Matin       : il se lève tard, écrit dans le Livre du village (à son pupitre).
    ///   Fin de matinée : le tour du village, à petits pas : il s'arrête chez chacun pour prendre des nouvelles.
    ///   Midi        : il mange à l'auberge (activité commune « Manger »).
    ///   Après-midi  : sur son banc, il nourrit les oiseaux et reçoit les visiteurs.
    ///   Soir        : au feu de camp, il raconte des légendes (de VRAIS indices sur le monde).
    ///   Danger      : un monstre au village ? Il sonne la cloche d'alarme, puis s'abrite.
    ///   La semaine  : il annonce la fête la veille ; le jour même, il inscrit au concours de tir.
    ///   Services    : le Livre (chroniques, légendes, réputation, clans, duels) — voir ElderLectern et GameHUD.
    ///   Réactions   : une arme unique, un départ vers les ruines à la nuit, un villageois sauvé,
    ///                 une mauvaise réputation (sermon), un clan (salut par son nom), un voyageur en retard.
    /// </summary>
    public partial class ElderBrain : VillagerBrain
    {
        [Header("Lieux de l'Ancien")]
        public ElderLectern lectern;
        public AlarmBell bell;
        public DuelArena arena;
        [Tooltip("Devant le pupitre (écrire, lire le Livre).")]
        public Vector3 lecternSpot;
        public Vector3 lecternLookAt;
        [Tooltip("Son banc, devant sa maison (oiseaux, visiteurs).")]
        public Vector3 benchSpot;
        public Vector3 benchLookAt;
        [Tooltip("Le feu de camp (il le regarde en racontant).")]
        public Vector3 campfireCenter;
        [Tooltip("Les oiseaux qui viennent picorer (affichés quand il les nourrit).")]
        public List<Transform> birds = new List<Transform>();

        [Header("Journée")]
        [Tooltip("Il ne va pas plus loin que ça du centre pour son tour du village.")]
        public float tourRadius = 32f;

        // ------------------------------------------------------------------ État public

        /// <summary>Il est au village, éveillé, disponible (fonder un clan, arbitrer, raconter).</summary>
        public bool ServiceOpen =>
            !Hidden && !Sleeping && !Injured && !Sheltering && !Exposed && !ringing &&
            FlatDistance(transform.position, villageCenter) < tourRadius + 10f;

        public string ClosedReason
        {
            get
            {
                if (Injured) return $"{npcName} est souffrant et se repose";
                if (ringing || AlarmBell.Alarm) return $"{npcName} sonne l'alarme";
                if (Sheltering) return $"{npcName} s'est mis à l'abri";
                if (Sleeping || Hidden) return $"{npcName} dort. Il se lève tard (vers {HourText(WakeHour)})";
                return $"{npcName} n'est pas là";
            }
        }

        /// <summary>Les nouvelles du jour, recueillies pendant son tour du village.</summary>
        public IReadOnlyList<string> TodayNews => news;
        public int NewsDay => newsDay;

        protected override bool AtWorkplace => !Hidden && FlatDistance(transform.position, lecternSpot) < 6f;

        // ------------------------------------------------------------------ Interne

        private bool ringing;
        private bool chronicleSynced;
        private int festivalAnnounced = -1;
        private int festivalOpenedDay = -1;
        private int wroteDay = -1;
        private int tourDay = -1;
        private int newsDay = -1;
        private readonly List<string> news = new List<string>();
        private readonly Queue<ChronicleEntry> toAnnounce = new Queue<ChronicleEntry>();
        private readonly HashSet<string> heardLegends = new HashSet<string>();     // « idJoueur|idLégende »
        private readonly HashSet<string> pendingThanks = new HashSet<string>();    // idJoueur → remerciement à faire
        private readonly Dictionary<string, string> pendingThanksName = new Dictionary<string, string>();
        private readonly HashSet<string> seenUnique = new HashSet<string>();      // « idJoueur|idObjet »
        private readonly HashSet<string> congratulated = new HashSet<string>();   // clés des pages déjà saluées
        private readonly HashSet<string> askedToFind = new HashSet<string>();     // « idPNJ|jour »
        private int ruinsWarningNight = -1;
        private Coroutine storyRoutine;

        // ================================================================== Mise en place

        protected override void Start()
        {
            base.Start();
            if (lectern != null) lectern.elder = this;
            if (arena != null) arena.elder = this;
            ShowBirds(false);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            VillageChronicle.Recorded += OnChronicle;
            VillagerBrain.Rescued += OnRescued;
            AlarmBell.Rung += OnBellRung;
            VillageFestival.Finished += OnContestFinished;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            VillageChronicle.Recorded -= OnChronicle;
            VillagerBrain.Rescued -= OnRescued;
            AlarmBell.Rung -= OnBellRung;
            VillageFestival.Finished -= OnContestFinished;
        }

        protected override void SetupActivities()
        {
            base.SetupActivities();                      // dormir, manger, fuir, soirée... (VillagerBrain)
            activities.Add(new RingBellActivity(this));  // un monstre au village : la cloche !
            activities.Add(new ArbitrateActivity(this)); // arbitrer un duel d'entraînement
            activities.Add(new WriteActivity(this));     // le Livre du village (matin, et à chaque nouvelle)
            activities.Add(new TourActivity(this));      // le tour du village, à petits pas
            activities.Add(new BenchActivity(this));     // le banc, les oiseaux, les visiteurs
        }

        // Ses repas et ses soirées : l'auberge à midi (il est bavard), le feu de camp le soir pour raconter.
        protected override Vector3 MealSpot => benchSpot;
        protected override bool HostsEvening => true;
        protected override string RecoveredLine() => ElderLines.Recovered();
        protected override string TakeCoverLine() => ElderLines.TakeCover();
        public override string WelcomeLine(string hello) => ElderLines.Welcome(hello);

        // ================================================================== Réflexion

        protected override void Plan()
        {
            base.Plan();

            // Le Livre recopie l'état du monde (au premier passage, on n'annonce pas le passé).
            VillageChronicle.SyncWorld(chronicleSynced);
            chronicleSynced = true;

            if (Sleeping || Hidden || Injured) return;

            // La fête : annoncée la veille, ouverte le matin.
            if (VillageFestival.Tomorrow && Hour >= 10f && festivalAnnounced != Day + 1)
            {
                festivalAnnounced = Day + 1;
                SayIfPlayerNear(ElderLines.FestivalTomorrow(), 30f);
                // 🌐 En multijoueur : annoncé à tous les joueurs du village.
                MessageLog.Add($"{npcName} annonce : demain, jour {Day + 1}, c'est la fête du village ! Tables sur la place, prix réduits, concours de tir.",
                               new Color(1f, 0.85f, 0.4f));
            }
            if (VillageFestival.Today && festivalOpenedDay != Day)
            {
                festivalOpenedDay = Day;
                SayIfPlayerNear(ElderLines.FestivalToday(), 30f);
                MessageLog.Add($"C'est jour de fête au village ! -{Mathf.RoundToInt(VillageFestival.Discount * 100f)} % chez tous les villageois, " +
                               $"concours de tir de {HourText(VillageFestival.ContestFrom)} à {HourText(VillageFestival.ContestTo)}, veillée au feu de camp.",
                               new Color(1f, 0.85f, 0.4f));
                VillageChronicle.Add(ChronicleKind.Festival, $"Fête du village (jour {Day}).", "", "", $"fete:{Day}", false);
            }

            WatchTravelers();
        }

        // Un villageois appelle à l'aide sur la route, ou ne rentre pas : il demande au joueur d'aller voir.
        private void WatchTravelers()
        {
            if (Player == null || DistanceToPlayer > 20f) return;
            foreach (var npc in All)
            {
                if (!(npc is VillagerBrain v) || v == this || !v.Traveling) continue;
                bool help = v.CallingForHelp;
                if (!help && !v.TripOverdue) continue;
                string key = $"{v.npcId}|{Day}|{(help ? "aide" : "retard")}";
                if (askedToFind.Contains(key)) continue;
                askedToFind.Add(key);
                AttendTo(Player, 4f);
                Act(ActionType.Worry);
                Say(ElderLines.FindThem(v, !help), 4f);
                MessageLog.Add(help
                                   ? $"{npcName} : « {v.npcName} appelle à l'aide sur la route de {v.TripDestinationName} ! »"
                                   : $"{npcName} s'inquiète : {v.npcName} n'est pas rentré{v.E} de {v.TripDestinationName}. Allez voir ?",
                               MessageLog.Warning);
                return;
            }
        }

        // ================================================================== Ce qui arrive au village

        private void OnChronicle(ChronicleEntry entry)
        {
            if (entry == null) return;
            // Les grands événements sont annoncés quand il écrit (WriteActivity) ; on en garde 6 au plus.
            if (toAnnounce.Count < 6) toAnnounce.Enqueue(entry);
            ThinkNow();
        }

        public bool HasNewsToWrite => toAnnounce.Count > 0;

        private void OnRescued(VillagerBrain villager, GameObject player)
        {
            string id = PlayerIdOf(player != null ? player.transform : null);
            if (id == null) return;
            pendingThanks.Add(id);
            pendingThanksName[id] = villager.npcName;
        }

        private void OnBellRung(GameObject who, bool real)
        {
            if (who == null || who == gameObject || !who.CompareTag("Player") || Hidden) return;
            if (DistanceToPlayer > 35f) return;
            Say(real ? ElderLines.ThanksAlarm() : ElderLines.FalseAlarm(), 3f);
        }

        private void OnContestFinished(VillageFestival.Attempt attempt, bool won)
        {
            if (Hidden || DistanceToPlayer > 40f) return;
            Act(won ? ActionType.Cheer : ActionType.LeanOnCane);
            Say(won ? ElderLines.ContestWon(attempt.playerName) : ElderLines.ContestLost(), 3f);
        }

        // ================================================================== Perception : le joueur

        protected override void PerceivePlayer(float distance)
        {
            // Il part vers les ruines alors que la nuit tombe : l'Ancien le prévient (une fois par nuit).
            bool night = Hour >= 18.5f || Hour < 6f;
            if (!night || Hidden || Sleeping || distance > 30f || Player == null) return;
            int nightId = Hour >= 18.5f ? Day : Day - 1;
            if (ruinsWarningNight == nightId) return;
            Vector3 p = Player.position;
            if (p.z > 18f && p.z < 60f && Mathf.Abs(p.x) < 8f)
            {
                ruinsWarningNight = nightId;
                AttendTo(Player, 4f);
                Act(ActionType.CallOut);
                Say(ElderLines.RuinsWarning(), 4f);
            }
        }

        protected override string GreetLine()
        {
            GameObject p = Player.gameObject;
            string id = PlayerIdOf(Player);
            string playerName = PlayerIdentity.NameOf(p);

            // Réputation : sermon, ou méfiance de tout le village.
            ReputationRank rank = VillageReputation.RankOf(id);
            if (rank == ReputationRank.Unwanted) return ElderLines.VillageDistrusts(playerName);
            if (rank == ReputationRank.Disliked) return ElderLines.Sermon(playerName);

            // Il a sauvé un villageois : merci au nom de tout le village.
            if (id != null && pendingThanks.Remove(id))
            {
                VillageReputation.AddToAll(Player, 0.02f);
                Act(ActionType.Bless, p);
                return ElderLines.ThanksForVillage(pendingThanksName.TryGetValue(id, out string who) ? who : "l'un des nôtres");
            }

            // Un exploit écrit dans le Livre à son nom : il le félicite (une fois).
            if (id != null)
            {
                foreach (var entry in VillageChronicle.Pages)
                {
                    if (entry.whoId != id || (entry.kind != (int)ChronicleKind.Monster && entry.kind != (int)ChronicleKind.Legendary)) continue;
                    if (!congratulated.Add(entry.key)) continue;
                    return ElderLines.Congratulate(playerName, entry.text);
                }
            }

            // Une arme unique en main : il l'a vue dans sa jeunesse...
            var equipment = p.GetComponent<PlayerEquipment>();
            if (id != null && equipment != null && equipment.MainHand != null && equipment.MainHand.isUnique &&
                seenUnique.Add($"{id}|{equipment.MainHand.id}"))
                return ElderLines.UniqueWeapon(equipment.MainHand);

            ClanRecord clan = ClanRegistry.ClanOf(id);
            if (clan != null && Random.value < 0.6f) return ElderLines.ClanGreet(playerName, clan.name);
            if (rank == ReputationRank.Hero && Random.value < 0.5f) return ElderLines.HeroGreet(playerName);
            if (VillageFestival.Tomorrow) return ElderLines.FestivalTomorrow();
            if (VillageFestival.Today && VillageFestival.ContestOpen) return ElderLines.FestivalToday();

            var race = p.GetComponent<PlayerRace>();
            return NPCLines.Greet(this, playerName, TrustOf(Player), race != null && race.Race != null ? race.Race.id : null);
        }

        protected override string IdleTalkLine()
        {
            if (Injured) return "Mes vieux os... Reviens demain, mon enfant.";
            if (news.Count > 0 && newsDay == Day && Random.value < 0.6f) return "Les nouvelles du jour : " + news[Random.Range(0, news.Count)];
            return NPCLines.Rumor(this);
        }

        // ================================================================== Les services (appelés par le Livre / GameHUD)

        /// <summary>Un visiteur ouvre le Livre près de lui.</summary>
        public void OnVisitor(Component player)
        {
            if (player == null) return;
            AttendTo(player.transform, 5f);
            Act(ActionType.Greet, player.gameObject);
            Say(ElderLines.Visitor(), 3f);
        }

        public bool HasHeard(Component player, ElderLegend legend) =>
            legend != null && heardLegends.Contains($"{PlayerIdOf(player)}|{legend.id}");

        public bool CanHear(Component player, ElderLegend legend) =>
            legend != null && VillageReputation.RankOf(player) >= legend.minRank;

        /// <summary>Pourquoi il ne raconte pas cette légende maintenant (null = il la raconte).</summary>
        public string LegendProblem(Component player, ElderLegend legend)
        {
            if (legend == null) return "?";
            if (!CanHear(player, legend)) return $"titre requis : « {VillageReputation.Title(legend.minRank)} »";
            if (!ServiceOpen) return ClosedReason;
            if (storyRoutine != null) return $"{npcName} raconte déjà une histoire";
            if (FlatDistance(player.transform.position, transform.position) > 8f) return $"approchez-vous de {npcName}";
            return null;
        }

        public bool TellLegend(Component player, ElderLegend legend)
        {
            if (LegendProblem(player, legend) != null) return false;
            storyRoutine = StartCoroutine(TellRoutine(legend, player));
            return true;
        }

        private IEnumerator TellRoutine(ElderLegend legend, Component listener)
        {
            Act(ActionType.TellStory);
            Say(ElderLines.StoryStart(legend), 3.5f);
            yield return WaitSeconds(3.5f);
            foreach (var line in legend.lines)
            {
                if (Hidden) break;
                if (Random.value < 0.5f) Act(ActionType.TellStory);
                Say(line, 4.5f);
                yield return WaitSeconds(4.5f);
            }
            if (!Hidden)
            {
                Say(ElderLines.StoryEnd(), 3f);
                Learn(listener, legend);
            }
            storyRoutine = null;
        }

        /// <summary>Le joueur a entendu la légende : elle s'écrit dans son onglet « Légendes ».</summary>
        public void Learn(Component listener, ElderLegend legend)
        {
            string id = PlayerIdOf(listener);
            if (id == null || legend == null || !heardLegends.Add($"{id}|{legend.id}")) return;
            MessageLog.Add($"Légende apprise : « {legend.title} » — {legend.summary}", new Color(0.8f, 0.75f, 1f));
            AddTrust(id, 0.01f);
        }

        /// <summary>Fonder un clan : il bénit, inscrit au registre, écrit dans le Livre.</summary>
        public string FoundClanProblem(Component player, string name, string motto, ItemData gold)
        {
            if (!ServiceOpen) return ClosedReason;
            if (FlatDistance(player.transform.position, transform.position) > 8f) return $"approchez-vous de {npcName}";
            return ClanRegistry.FoundProblem(player, gold) ?? ClanRegistry.NameProblem(name) ?? ClanRegistry.MottoProblem(motto);
        }

        public bool FoundClan(Component player, string name, string motto, int color, ItemData gold)
        {
            string problem = FoundClanProblem(player, name, motto, gold);
            ClanRecord clan = problem == null ? ClanRegistry.Found(player, name, motto, color, gold, out problem) : null;
            if (clan == null)
            {
                MessageLog.Add($"Impossible de fonder le clan : {problem}.", MessageLog.Warning);
                return false;
            }
            AttendTo(player.transform, 5f);
            Act(ActionType.Bless, player.gameObject);
            Say(ElderLines.ClanBlessed(clan.name, clan.motto), 5f);
            AddTrust(player, 0.03f);
            VillageChronicle.Record(ChronicleKind.Clan,
                $"{clan.founderName} fonde le clan « {clan.name} »{(string.IsNullOrEmpty(clan.motto) ? "" : $", devise : « {clan.motto} »")}.",
                player.gameObject, "clan:" + clan.id);
            // 🌐 En multijoueur : annoncé à tous les joueurs.
            MessageLog.Add($"Le clan « {clan.name} » est fondé ! {npcName} l'a béni et inscrit au registre. -{ClanRegistry.FoundingFee} or.",
                           MessageLog.Good);
            return true;
        }

        public void LeaveClan(Component player)
        {
            ClanRecord clan = ClanRegistry.ClanOf(player);
            if (clan == null || !ClanRegistry.RemoveMember(PlayerIdOf(player))) return;
            if (!Hidden) Say(ElderLines.ClanLeft(clan.name), 3f);
            MessageLog.Add($"Vous avez quitté le clan « {clan.name} ».", MessageLog.Warning);
        }

        /// <summary>Le concours de tir de la fête.</summary>
        public string ContestProblem(Component player)
        {
            if (!ServiceOpen) return ClosedReason;
            return VillageFestival.ContestProblem(player);
        }

        public bool RegisterContest(Component player)
        {
            if (ContestProblem(player) != null || VillageFestival.Register(player) == null) return false;
            Act(ActionType.Bless, player.gameObject);
            Say(ElderLines.ContestRegistered(VillageFestival.RurikScore(Day)), 4f);
            return true;
        }

        // ================================================================== Le joueur lui parle [E]

        public override string Prompt => ServiceOpen ? $"Parler à {npcName} (Livre du village)" : $"Parler à {npcName}";

        protected override void OnTalk(PlayerInteractor player)
        {
            if (ServiceOpen && lectern != null)
            {
                OnVisitor(player);
                if (GameHUD.Instance != null) GameHUD.Instance.OpenElder(lectern);
                return;
            }
            Say(ringing ? "La cloche ! Vite, à l'abri !" : IdleTalkLine());
        }

        // ================================================================== Les oiseaux

        private void ShowBirds(bool show)
        {
            foreach (var bird in birds)
                if (bird != null) bird.gameObject.SetActive(show);
        }

        // ================================================================== Sauvegarde

        public override void CaptureState(NPCSave save)
        {
            base.CaptureState(save);
            save.festivalAnnounced = festivalAnnounced;
            save.notes.Clear();
            foreach (var key in heardLegends) save.notes.Add("legende:" + key);
            foreach (var id in pendingThanks)
                save.notes.Add($"merci:{id}|{(pendingThanksName.TryGetValue(id, out string n) ? n : "")}");
            foreach (var key in seenUnique) save.notes.Add("unique:" + key);
            foreach (var key in congratulated) save.notes.Add("bravo:" + key);
            foreach (var key in VillageFestival.TriedKeys) save.notes.Add("concours:" + key);
        }

        public override void RestoreState(NPCSave save)
        {
            ringing = false;
            ShowBirds(false);
            if (storyRoutine != null) StopCoroutine(storyRoutine);
            storyRoutine = null;
            base.RestoreState(save);

            festivalAnnounced = save.festivalAnnounced;
            heardLegends.Clear();
            pendingThanks.Clear();
            pendingThanksName.Clear();
            seenUnique.Clear();
            congratulated.Clear();
            var tried = new List<string>();
            if (save.notes == null) return;
            foreach (var note in save.notes)
            {
                if (string.IsNullOrEmpty(note)) continue;
                int colon = note.IndexOf(':');
                if (colon < 0) continue;
                string kind = note.Substring(0, colon), value = note.Substring(colon + 1);
                switch (kind)
                {
                    case "legende": heardLegends.Add(value); break;
                    case "unique": seenUnique.Add(value); break;
                    case "bravo": congratulated.Add(value); break;
                    case "concours": tried.Add(value); break;
                    case "merci":
                        int bar = value.IndexOf('|');
                        string id = bar >= 0 ? value.Substring(0, bar) : value;
                        pendingThanks.Add(id);
                        pendingThanksName[id] = bar >= 0 ? value.Substring(bar + 1) : "";
                        break;
                }
            }
            VillageFestival.RestoreTried(tried);
        }
    }
}
