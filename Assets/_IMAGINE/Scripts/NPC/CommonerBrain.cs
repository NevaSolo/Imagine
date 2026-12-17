using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Imagine
{
    /// <summary>Le métier d'un villageois « simple » (sans boutique). Voir CommonerBrain.</summary>
    public enum CommonerTrade { Farmer, Woodcutter, Washer, Child }

    /// <summary>
    /// Le cerveau GÉNÉRIQUE des villageois sans boutique (voir docs/07_PNJ_ET_MARCHAND.md, partie « Les villageois »).
    /// La vie commune (dormir, manger à l'auberge, fuir, défendre, saluer...) est dans VillagerBrain ;
    /// ici, le métier choisi par « trade » :
    ///
    ///   Fermier     (Hugo)   : nourrit ses poules, laboure, sème, arrose, récolte ; livre ses légumes à l'auberge.
    ///                          On peut l'aider à récolter (il paie) ; se servir sans lui, c'est voler.
    ///   Bûcheron    (Brann)  : coupe du bois à l'orée de la forêt (exposé aux loups), remplit son tas,
    ///                          livre la forge de Tora quand elle manque, porte les bûches du feu de camp le soir.
    ///   Lavandière  (Maëlle) : lave au puits, étend le linge, porte l'eau à l'auberge ;
    ///                          la commère du village : elle répand les nouvelles (le Livre de l'Ancien, les vols...).
    ///   Enfant      (Pip, Lune) : jouent à chat, imitent les duels, suivent un héros,
    ///                          écoutent les histoires d'Aldric le soir et rentrent en courant quand le chien aboie.
    ///
    /// Tous : viennent regarder les duels et le concours de tir de la fête.
    /// Ajouter un villageois = une fiche dans TestSceneBuilder (pas de nouveau code).
    /// </summary>
    public partial class CommonerBrain : VillagerBrain
    {
        [Header("Métier")]
        public CommonerTrade trade = CommonerTrade.Farmer;
        public ItemData currency;
        [Tooltip("Ce qu'il porte dans les bras (panier, fagot, seaux) : visible seulement pendant les livraisons.")]
        public GameObject carryProp;

        [Header("Fermier")]
        public VillageField field;

        [Header("Bûcheron")]
        public Woodpile woodpile;
        [Tooltip("Devant le tas de bois.")]
        public Vector3 woodpileSpot;
        public Smithy smithy;
        [Tooltip("Où il pose le bois pour la forge.")]
        public Vector3 smithyDropSpot;
        [Tooltip("Où il pose les bûches du feu de camp.")]
        public Vector3 campfireLogSpot;
        [Tooltip("Ses coins de coupe, à l'orée de la forêt (il s'y expose aux loups).")]
        public List<Vector3> chopSpots = new List<Vector3>();
        [Tooltip("L'arbre qu'il abat depuis chaque coin de coupe (même ordre).")]
        public List<Vector3> chopTrees = new List<Vector3>();

        [Header("Lavandière")]
        public Vector3 washSpot;
        public Vector3 washLookAt;
        public Vector3 lineSpot;
        public Vector3 lineLookAt;
        [Tooltip("Le linge étendu (visible quand il sèche).")]
        public List<GameObject> laundry = new List<GameObject>();
        public List<CommonerBrain> children = new List<CommonerBrain>();

        [Header("Enfant")]
        public CommonerBrain playmate;
        public CommonerBrain mother;
        [Tooltip("Celui qui mène le jeu (il court devant, il gagne les duels pour rire).")]
        public bool leader;
        public Vector3 playCenter;
        public float playRadius = 4.5f;
        [Tooltip("Sa place au feu de camp, face à l'Ancien qui raconte.")]
        public Vector3 storySpot;

        [Header("Spectacles")]
        public Transform archeryTarget;

        // ------------------------------------------------------------------ État public

        public bool IsChild => trade == CommonerTrade.Child;

        /// <summary>Le fermier travaille à son champ : un joueur qui récolte l'AIDE (au lieu de le voler).</summary>
        public bool WatchesField =>
            trade == CommonerTrade.Farmer && field != null && !Hidden && !Sleeping && !Injured &&
            CurrentActivity is FarmActivity && FlatDistance(transform.position, field.Center) < 16f;

        protected override ItemData Currency => currency;
        protected override bool UsesInn => !IsChild;                       // les enfants mangent à la maison
        protected override Vector3 MealSpot => IsChild ? homeDoor : base.MealSpot;
        protected override System.Collections.IEnumerator CustomEvening() => IsChild ? ChildEvening() : null;

        // ------------------------------------------------------------------ Interne

        private int chickensFedDay = -1, forgeDeliveredDay = -1, waterDay = -1, laundryDay = -1, smallFireDay = -1;
        private float lastDeliveryAt = -99f;
        private bool laundryOut;
        private int carriedLogs, waterUses;
        private float nextFollowAllowed, nextKidsCall;
        private readonly HashSet<string> told = new HashSet<string>(); // « clé|idJoueur » : nouvelles déjà racontées

        // ================================================================== Les nouvelles du village (la commère)

        /// <summary>Une nouvelle qui circule au village (un exploit, un vol...).</summary>
        public class Gossip
        {
            public string key;
            public string text;
            public string whoId;
            public int day;
        }

        private static readonly List<Gossip> gossip = new List<Gossip>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGossip() => gossip.Clear();

        /// <summary>Une nouvelle se répand (la lavandière la racontera à qui veut l'entendre).</summary>
        public static void Spread(string key, string text, string whoId)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (string.IsNullOrEmpty(key)) key = text;
            if (gossip.Exists(g => g.key == key)) return;
            gossip.Add(new Gossip { key = key, text = text, whoId = whoId ?? "", day = Day });
            if (gossip.Count > 30) gossip.RemoveAt(0);
        }

        private void OnChronicle(ChronicleEntry entry)
        {
            if (entry != null) Spread("livre:" + (entry.key ?? entry.text), entry.text, entry.whoId);
        }

        // ================================================================== Mise en place

        protected override void Start()
        {
            base.Start();
            if (field != null && trade == CommonerTrade.Farmer) field.farmer = this;
            if (woodpile != null && trade == CommonerTrade.Woodcutter) woodpile.woodcutter = this;
            if (IsChild) defendsVillage = false;
            SetCarry(false);
            SetLaundry(false);

            if (trade == CommonerTrade.Washer)
            {
                VillageChronicle.Recorded += OnChronicle;
                FarmAnimal.Barked += OnDogBarked;
                // Les dernières pages du Livre : elle les connaît déjà.
                var pages = VillageChronicle.Pages;
                for (int i = Mathf.Max(0, pages.Count - 6); i < pages.Count; i++) OnChronicle(pages[i]);
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            VillageChronicle.Recorded -= OnChronicle;
            FarmAnimal.Barked -= OnDogBarked;
        }

        protected override void SetupActivities()
        {
            base.SetupActivities(); // dormir, manger, fuir, défendre, soirée... (VillagerBrain)
            activities.Add(new WatchDuelActivity(this));
            activities.Add(new WatchContestActivity(this));
            switch (trade)
            {
                case CommonerTrade.Farmer: activities.Add(new FarmActivity(this)); break;
                case CommonerTrade.Woodcutter: activities.Add(new WoodcutActivity(this)); break;
                case CommonerTrade.Washer: activities.Add(new WashActivity(this)); break;
                case CommonerTrade.Child:
                    activities.Add(new PlayActivity(this));
                    activities.Add(new FollowHeroActivity(this));
                    activities.Add(new RunHomeActivity(this));
                    break;
            }
        }

        protected override bool KeepsHidden(NPCActivity activity) => activity is RunHomeActivity || base.KeepsHidden(activity);

        // ================================================================== Accessoires

        public void SetCarry(bool carrying)
        {
            if (carryProp != null) carryProp.SetActive(carrying);
        }

        private void SetLaundry(bool hung)
        {
            foreach (var cloth in laundry)
                if (cloth != null) cloth.SetActive(hung);
        }

        // ================================================================== Réflexion

        protected override void Plan()
        {
            base.Plan();

            // Au matin, le fermier découvre qu'on s'est servi dans son champ pendant la nuit.
            if (trade == CommonerTrade.Farmer && field != null && field.StolenUnseen > 0 && !Sleeping && !Hidden && IsWorkTime &&
                FlatDistance(transform.position, field.Center) < 20f)
            {
                int plots = field.StolenUnseen;
                field.StolenUnseen = 0;
                Act(ActionType.Worry);
                SayIfPlayerNear(CommonerLines.TheftDiscovered(plots), 25f);
                MessageLog.Add($"{npcName} découvre que son champ a été pillé.", MessageLog.Warning);
                Spread($"pillage:{Day}", $"Quelqu'un a pillé le champ de {npcName}. Personne n'a rien vu...", "");
            }
        }

        protected override void Perceive()
        {
            base.Perceive();

            // Le bûcheron revenu au village n'est plus une proie (il l'était à l'orée de la forêt).
            if (Exposed && trade == CommonerTrade.Woodcutter && !(CurrentActivity is WoodcutActivity) &&
                !(CurrentActivity is FleeActivity) && FlatDistance(transform.position, villageCenter) < villageRadius - 6f)
                Exposed = false;

            // Le soir, au feu de camp : sans les bûches de Brann, le feu est maigre (on le remarque).
            if (IsEvening && smallFireDay != Day && Woodpile.Instance != null && !Woodpile.Instance.CampfireFedToday &&
                FlatDistance(transform.position, campfireSpot) < 3f && Hour > WorkEnd + 0.5f)
            {
                smallFireDay = Day;
                SayIfPlayerNear(CommonerLines.SmallFire(), 12f);
            }
        }

        // ================================================================== Le joueur

        protected override string GreetLine()
        {
            GameObject p = Player.gameObject;
            string playerName = PlayerIdentity.NameOf(p);
            bool hero = VillageReputation.RankOf(Player) == ReputationRank.Hero;
            float r = Random.value;

            switch (trade)
            {
                case CommonerTrade.Farmer:
                    if (field != null && r < 0.5f && IsWorkTime) return CommonerLines.FarmerGreet(playerName, field.RipeCount());
                    break;
                case CommonerTrade.Woodcutter:
                    if (woodpile != null && r < 0.45f) return CommonerLines.WoodcutterGreet(playerName, woodpile.Full);
                    break;
                case CommonerTrade.Washer:
                    string news = GossipFor(p, true);
                    if (news != null) return news;
                    if (r < 0.4f) return CommonerLines.WasherGreet(playerName);
                    break;
                case CommonerTrade.Child:
                    if (r < 0.7f || hero) return CommonerLines.ChildGreet(playerName, hero);
                    break;
            }
            return base.GreetLine();
        }

        protected override void OnTalk(PlayerInteractor player)
        {
            if (Hidden || Sleeping) return;
            bool hero = VillageReputation.RankOf(player) == ReputationRank.Hero;

            switch (trade)
            {
                case CommonerTrade.Farmer:
                    Say(IsWorkTime && field != null ? CommonerLines.FarmerTalk(field.RipeCount(), field.Basket) : IdleTalkLine());
                    return;
                case CommonerTrade.Woodcutter:
                    Say(woodpile != null
                            ? CommonerLines.WoodcutterTalk(woodpile.logs, woodpile.maxLogs, smithy != null && smithy.LowFuel)
                            : IdleTalkLine());
                    return;
                case CommonerTrade.Washer:
                    Say(GossipFor(player.gameObject, false) ?? CommonerLines.GossipRumor(this));
                    return;
                case CommonerTrade.Child:
                    Say(CommonerLines.ChildTalk(hero));
                    return;
            }
            Say(IdleTalkLine());
        }

        /// <summary>
        /// Ce que la commère raconte à ce joueur : d'abord ce qu'on dit de LUI, puis la dernière nouvelle
        /// qu'il n'a pas encore entendue de sa bouche (null = rien de neuf).
        /// </summary>
        private string GossipFor(GameObject player, bool onlyAboutPlayer)
        {
            string id = PlayerIdOf(player != null ? player.transform : null);
            if (string.IsNullOrEmpty(id)) return null;
            string playerName = PlayerIdentity.NameOf(player);

            for (int i = gossip.Count - 1; i >= 0; i--)
            {
                Gossip g = gossip[i];
                if (g.whoId != id || !told.Add($"{g.key}|{id}")) continue;
                return CommonerLines.GossipAboutYou(playerName, g.text);
            }
            if (onlyAboutPlayer) return null;
            for (int i = gossip.Count - 1; i >= 0; i--)
            {
                Gossip g = gossip[i];
                if (Day - g.day > 5 || !told.Add($"{g.key}|{id}")) continue;
                return CommonerLines.GossipNews(g.text);
            }
            return null;
        }

        /// <summary>Une nouvelle au hasard (pour les bavardages au puits).</summary>
        private string AnyGossip()
        {
            if (gossip.Count == 0 || Random.value < 0.35f) return CommonerLines.GossipRumor(this);
            return CommonerLines.GossipNews(gossip[Random.Range(Mathf.Max(0, gossip.Count - 6), gossip.Count)].text);
        }

        // ================================================================== Réactions (appelées par le champ, le tas de bois, les bêtes)

        /// <summary>Un joueur a récolté une parcelle pendant que le fermier travaillait : il paie le coup de main.</summary>
        public void OnPlayerHelped(PlayerInteractor player, int amount)
        {
            int pay = field != null ? field.helpPay : 3;
            var inventory = player.GetComponent<Inventory>();
            if (currency != null && inventory != null)
            {
                int left = inventory.Add(currency, pay);
                if (left > 0) WorldItem.Spawn(currency, left, player.transform.position + Vector3.up * 0.5f);
            }
            AddTrust(player, 0.04f);
            AttendTo(player.transform, 3f);
            Act(ActionType.Wave, player.gameObject);
            string playerName = PlayerIdentity.NameOf(player.gameObject);
            Say(CommonerLines.HelpThanks(playerName, pay));
            MessageLog.Add($"Vous aidez {npcName} à récolter ({amount} légumes dans son panier) : +{pay} or.", MessageLog.Good);
            Spread($"aide:{PlayerIdOf(player)}:{Day}", $"{playerName} a aidé {npcName} aux champs. Brave petit.", PlayerIdOf(player));
        }

        /// <summary>Quelqu'un a vu un joueur voler à la ferme (« des légumes dans le champ », « des œufs dans le poulailler ») : tout le village le saura.</summary>
        public static void OnFieldTheft(GameObject player, VillagerBrain witness, CommonerBrain farmer, string what)
        {
            if (player == null || witness == null) return;
            string playerName = PlayerIdentity.NameOf(player);
            string id = PlayerIdOf(player.transform);
            string farmerName = farmer != null ? farmer.npcName : "du fermier";

            witness.AttendTo(player.transform, 4f);
            witness.Act(ActionType.Point, player);
            bool eggs = what != null && what.Contains("œufs");
            witness.Say(witness == farmer ? (eggs ? AnimalLines.EggTheftSeen(playerName) : CommonerLines.TheftSeen(playerName))
                                          : CommonerLines.TheftWitness(playerName, farmerName));
            witness.AddTrust(player.transform, -0.2f);
            if (farmer != null && farmer != witness) farmer.AddTrust(player.transform, -0.3f);
            else if (farmer != null) farmer.AddTrust(player.transform, -0.1f);
            VillageReputation.AddToAll(player.transform, -0.04f);

            MessageLog.Add($"{witness.npcName} vous a vu voler {what} de {farmerName} ! Le village va l'apprendre.", MessageLog.Bad);
            Spread($"vol:{id}:{Day}:{(eggs ? "oeufs" : "champ")}", $"{playerName} a volé {what} de {farmerName}.", id);
        }

        /// <summary>Un joueur a vendu du bois sur son tas.</summary>
        public void OnWoodBrought(PlayerInteractor player, int amount)
        {
            AddTrust(player, 0.02f * Mathf.Min(amount, 5));
            if (Hidden || Sleeping || FlatDistance(transform.position, player.transform.position) > 20f) return;
            AttendTo(player.transform, 3f);
            Say(CommonerLines.WoodThanks(PlayerIdentity.NameOf(player.gameObject), amount));
        }

        // La mère appelle ses enfants quand le chien aboie.
        private void OnDogBarked(FarmAnimal dog, MonsterAI threat)
        {
            if (children.Count < 2 || Hidden || Sleeping || Time.time < nextKidsCall) return;
            if (FlatDistance(transform.position, dog.transform.position) > 40f) return;
            nextKidsCall = Time.time + 60f;
            Act(ActionType.CallOut);
            Say(CommonerLines.CallKids(children[0].npcName, children[1].npcName), 2.5f);
        }

        // ================================================================== Sauvegarde

        public override void CaptureState(NPCSave save)
        {
            base.CaptureState(save);
            save.notes.Clear();
            save.notes.Add($"jours:{chickensFedDay}:{forgeDeliveredDay}:{waterDay}:{laundryDay}");
            if (trade == CommonerTrade.Farmer && field != null) field.Capture(save.notes);
            foreach (var animal in FarmAnimal.All)
                if (animal != null && animal.owner == this) animal.Capture(save.notes);
            if (trade == CommonerTrade.Woodcutter && woodpile != null)
            {
                save.notes.Add($"tas:{woodpile.logs}");
                save.notes.Add($"feu:{woodpile.CampfireFedDay}");
            }
            foreach (var key in told) save.notes.Add("dit:" + key);
        }

        public override void RestoreState(NPCSave save)
        {
            carriedLogs = 0;
            SetCarry(false);
            base.RestoreState(save);

            told.Clear();
            foreach (var note in save.notes)
            {
                if (note.StartsWith("dit:")) { told.Add(note.Substring(4)); continue; }
                string[] parts = note.Split(':');
                if (parts[0] == "jours" && parts.Length > 4)
                {
                    int.TryParse(parts[1], out chickensFedDay);
                    int.TryParse(parts[2], out forgeDeliveredDay);
                    int.TryParse(parts[3], out waterDay);
                    int.TryParse(parts[4], out laundryDay);
                }
                else if (parts[0] == "tas" && parts.Length > 1 && woodpile != null && int.TryParse(parts[1], out int logs)) woodpile.SetLogs(logs);
                else if (parts[0] == "feu" && parts.Length > 1 && woodpile != null && int.TryParse(parts[1], out int fed)) woodpile.CampfireFedDay = fed;
            }
            if (trade == CommonerTrade.Farmer && field != null) field.Restore(save.notes);
            foreach (var animal in FarmAnimal.All)
                if (animal != null && animal.owner == this) animal.Restore(save.notes);

            // Le linge : rentré au chargement (elle l'étendra à nouveau si la journée n'est pas finie).
            laundryOut = false;
            SetLaundry(false);
        }
    }
}
