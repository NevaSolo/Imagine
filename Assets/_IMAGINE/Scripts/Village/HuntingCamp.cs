using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    public enum HuntOrderKind
    {
        Tan,    // le joueur apporte des peaux → cuir tanné
        Smoke,  // le joueur apporte de la viande crue → viande séchée
    }

    /// <summary>Une peau à tanner ou de la viande à fumer, déposée par un joueur au camp.</summary>
    [Serializable]
    public class HuntOrder
    {
        public HuntOrderKind kind;
        public ItemData input;
        public ItemData result;
        public int amount = 1;
        public string ownerId = "";
        public string ownerName = "";
        [Tooltip("Heures de jeu (depuis le jour 1) où ce sera prêt.")]
        public float readyAt;

        public bool Ready => NPCAgent.Now >= readyAt;
        public string Title => $"{(kind == HuntOrderKind.Tan ? "Tannage" : "Fumage")} : {(result != null ? result.displayName : "?")} x{amount}";
    }

    /// <summary>Une prime de chasse (« 3 loups », « un cerf »...). Chaque joueur a sa propre copie et son compteur.</summary>
    [Serializable]
    public class HuntBounty
    {
        [Tooltip("Nom affiché de la bête à abattre, exactement (« Loup », « Loup des rochers », « Cerf », « Lièvre »).")]
        public string target = "Loup";
        public int count = 3;
        public int reward = 25;
        [Range(0f, 0.3f)] public float trust = 0.05f;
        [Tooltip("Texte du tableau : « Trois loups rôdent près de la route ».")]
        public string title = "";

        // Remplis quand la prime est affichée / acceptée.
        public bool battue;
        public int day;
        public string ownerId = "";
        public string ownerName = "";
        public int progress;

        public bool Done => progress >= count;
        public string Label => string.IsNullOrEmpty(title) ? $"{count} × {target}" : title;

        public HuntBounty CopyFor(string playerId, string playerName, int forDay, bool isBattue) => new HuntBounty
        {
            target = target, count = count, reward = reward, trust = trust, title = title,
            battue = isBattue, day = forDay, ownerId = playerId, ownerName = playerName, progress = 0,
        };
    }

    /// <summary>
    /// Le camp des chasseurs, dans la forêt de l'est : la tente, le feu, le séchoir à viande, les cadres à peaux,
    /// la table de découpe et l'étal du chasseur.
    ///
    ///   Acheter      : viande séchée, arc, flèches (par 10), cuir tanné.
    ///   Vendre       : il rachète viande crue, peaux, crocs et bois de cerf (plus cher quand il en manque).
    ///   Tanner/Fumer : le joueur dépose peaux ou viande ; c'est prêt quelques heures plus tard (le temps passe tout seul).
    ///   Primes       : une prime par jour, et une « battue » quand trop de loups rôdent autour du camp.
    ///   Pistes       : où trouver le gibier, à quelle heure ; avec de la confiance, il apprend à fumer la viande.
    ///
    /// Le chasseur lui-même (sa journée, ses gestes, ses répliques) est dans HunterBrain.
    /// </summary>
    public class HuntingCamp : MonoBehaviour, IInteractable
    {
        public string campName = "Camp des chasseurs";
        public ItemData currency;

        [Header("Réserve (ce que le chasseur rapporte ou rachète)")]
        public ItemData meatItem;      // viande crue
        public ItemData hideItem;      // cuir brut (peaux)
        public ItemData fangItem;
        public ItemData antlerItem;
        public int meat = 4;
        public int maxMeat = 12;
        public int hides = 2;
        public int maxHides = 8;
        public int fangs = 0;
        public int maxFangs = 8;
        public int antlers = 0;
        public int maxAntlers = 4;
        [Tooltip("Les flèches de son carquois (pour SA chasse). Il en fabrique au camp.")]
        public int quiver = 12;
        public int maxQuiver = 20;

        [Header("Produits (l'étal)")]
        public ItemData tannedItem;
        public ItemData jerkyItem;
        public ItemData arrowItem;
        [Tooltip("Ce qu'on peut acheter (quantité / maximum / prix). Les flèches : quantité en flèches, prix par lot.")]
        public List<Merchant.ShopEntry> shelf = new List<Merchant.ShopEntry>();
        public int arrowBundle = 10;

        [Header("Tanner / fumer (pour les joueurs)")]
        public float tanHours = 4f;
        public float smokeHours = 3f;
        public int tanFee = 4;          // par peau
        public int smokeFee = 2;        // par morceau
        public int maxOrdersPerPlayer = 3;
        public int maxPerOrder = 5;

        [Header("Primes")]
        [Tooltip("Une prime par jour, à tour de rôle.")]
        public List<HuntBounty> dailyBounties = new List<HuntBounty>();
        public HuntBounty battueBounty = new HuntBounty { target = "Loup", count = 2, reward = 30, trust = 0.08f };
        [Tooltip("Rayon autour du camp où les loups comptent pour la battue.")]
        public float battueRadius = 24f;
        public int battueWolves = 2;

        [Header("Pistes")]
        [TextArea] public List<string> trackNotes = new List<string>();
        public List<RecipeData> teachable = new List<RecipeData>();
        public int teachPrice = 15;
        [Range(0f, 1f)] public float teachTrust = 0.25f;
        [Range(0f, 1f)] public float liveTracksTrust = 0.1f;

        [Header("Livraisons")]
        [Tooltip("L'auberge qu'il approvisionne en viande (Gaspard n'a plus besoin de venir).")]
        public Inn inn;
        [Range(0f, 1f)] public float innRefillBelow = 0.6f;
        public int keepMeat = 2;
        [Tooltip("L'armurerie qu'il approvisionne en cuir (Borin en fait des armures).")]
        public Merchant armory;
        public ItemData armoryItem;
        public int tannedPerArmor = 3;

        [Header("Décor")]
        public List<Renderer> smokingMeat = new List<Renderer>();
        public List<Renderer> stretchedHides = new List<Renderer>();
        public Light fireLight;

        [NonSerialized] public HunterBrain brain;

        public static HuntingCamp Instance { get; private set; }

        public readonly List<HuntOrder> orders = new List<HuntOrder>();
        /// <summary>Les primes acceptées par les joueurs (en cours ou à réclamer).</summary>
        public readonly List<HuntBounty> bounties = new List<HuntBounty>();
        public int BattueDay { get; private set; } = -10;

        public event Action OnChanged;

        public bool IsOpen => brain == null || brain.ServiceOpen;
        public string ClosedReason => brain != null ? brain.ClosedReason : "";
        public string HunterName => brain != null ? brain.npcName : campName;
        public Vector3 Center => transform.position;

        public string Prompt => IsOpen ? $"{campName} (gibier, arcs, primes)" : $"{campName} — {ClosedReason}";
        public bool CanInteract => true;

        // ================================================================== Mise en place

        private void Awake() => Instance = this;

        private void OnEnable()
        {
            HuntRecords.Killed += OnBeastKilled;
            HuntRecords.Wasted += OnGameWasted;
        }

        private void OnDisable()
        {
            HuntRecords.Killed -= OnBeastKilled;
            HuntRecords.Wasted -= OnGameWasted;
            if (Instance == this) Instance = null;
        }

        private void Start() => RefreshVisuals();

        private void Changed()
        {
            RefreshVisuals();
            OnChanged?.Invoke();
        }

        // Le séchoir montre la viande qui fume, les cadres montrent les peaux tendues.
        private void RefreshVisuals()
        {
            int smoking = Mathf.Min(smokingMeat.Count, Mathf.CeilToInt(meat * 0.5f) + orders.FindAll(o => o.kind == HuntOrderKind.Smoke && !o.Ready).Count);
            for (int i = 0; i < smokingMeat.Count; i++)
                if (smokingMeat[i] != null) smokingMeat[i].enabled = i < smoking;
            int stretched = Mathf.Min(stretchedHides.Count, hides + orders.FindAll(o => o.kind == HuntOrderKind.Tan && !o.Ready).Count);
            for (int i = 0; i < stretchedHides.Count; i++)
                if (stretchedHides[i] != null) stretchedHides[i].enabled = i < stretched;
        }

        // ================================================================== Interaction

        public void Interact(PlayerInteractor player)
        {
            if (!IsOpen)
            {
                MessageLog.Add($"{campName} : {ClosedReason}.", MessageLog.Warning);
                return;
            }
            if (brain != null && brain.Refuses(player))
            {
                brain.Say(HuntLines.Refuse());
                return;
            }
            CharacterActions.Trigger(player, ActionType.Talk, gameObject);
            if (brain != null)
            {
                brain.AttendTo(player.transform, 4f);
                CharacterActions.Trigger(brain, ActionType.Greet, player.gameObject);
            }
            if (GameHUD.Instance != null) GameHUD.Instance.OpenHuntingCamp(this);
        }

        private bool CheckOpen()
        {
            if (IsOpen) return true;
            MessageLog.Add($"{campName} : {ClosedReason}.", MessageLog.Warning);
            return false;
        }

        private bool Refuse(string text)
        {
            MessageLog.Add(text, MessageLog.Warning);
            if (brain != null) brain.Say(text);
            return false;
        }

        private bool Pay(Inventory inventory, int price)
        {
            if (price <= 0) return true;
            if (inventory.Has(currency, price))
            {
                inventory.Remove(currency, price);
                return true;
            }
            MessageLog.Add("Pas assez d'or.", MessageLog.Warning);
            return false;
        }

        private float Mood(Component who) => brain != null ? brain.PriceFactorFor(who) : 1f;
        private float SellMood(Component who) => brain != null ? brain.SellFactorFor(who) : 1f;
        private static string IdOf(Component who) => NPCAgent.PlayerIdOf(who) ?? "joueur";
        private Component Self => brain != null ? (Component)brain : this;
        private static string Lower(ItemData item) => item != null ? item.displayName.ToLower() : "?";

        // ================================================================== Acheter (l'étal)

        public Merchant.ShopEntry ShelfEntry(ItemData item) => item == null ? null : shelf.Find(e => e.item == item);

        /// <summary>Combien on en reçoit en un achat (les flèches se vendent par lots).</summary>
        public int BundleOf(ItemData item) => item == arrowItem ? Mathf.Max(1, arrowBundle) : 1;

        public int BuyAmount(Merchant.ShopEntry entry) => Mathf.Min(entry.quantity, BundleOf(entry.item));

        public int BuyPrice(Merchant.ShopEntry entry, Component who)
        {
            float part = BuyAmount(entry) / (float)BundleOf(entry.item); // un lot incomplet coûte moins cher
            return Mathf.Max(1, Mathf.CeilToInt(entry.price * Mathf.Max(part, 0.1f) * Mood(who)));
        }

        public bool Buy(Merchant.ShopEntry entry, Inventory inventory)
        {
            if (entry == null || inventory == null || !CheckOpen()) return false;
            int amount = BuyAmount(entry);
            if (amount <= 0) return Refuse(HuntLines.OutOfStock(entry.item));
            int price = BuyPrice(entry, inventory);
            if (!Pay(inventory, price)) return false;
            int left = inventory.Add(entry.item, amount);
            if (left >= amount)
            {
                inventory.Add(currency, price);
                MessageLog.Add("Inventaire plein !", MessageLog.Bad);
                return false;
            }
            if (left > 0) WorldItem.Spawn(entry.item, left, inventory.transform.position + inventory.transform.forward + Vector3.up * 0.5f);
            entry.quantity -= amount;
            Changed();
            MessageLog.Add($"Acheté au camp des chasseurs : {entry.item.displayName}{(amount > 1 ? $" x{amount}" : "")} (-{price} or)", MessageLog.Good);
            CharacterActions.Trigger(Self, ActionType.Trade, inventory.gameObject, entry.item);
            if (brain != null) brain.OnSold(inventory, entry.item);
            return true;
        }

        // ================================================================== Vendre (il rachète le gibier)

        public bool Buys(ItemData item) =>
            item != null && (item == meatItem || item == hideItem || item == fangItem || item == antlerItem);

        public int StockOf(ItemData item) =>
            item == null ? 0 : item == meatItem ? meat : item == hideItem ? hides : item == fangItem ? fangs : item == antlerItem ? antlers : 0;

        public int MaxOf(ItemData item) =>
            item == null ? 0 : item == meatItem ? maxMeat : item == hideItem ? maxHides : item == fangItem ? maxFangs : item == antlerItem ? maxAntlers : 0;

        public float FillOf(ItemData item)
        {
            int max = MaxOf(item);
            return max > 0 ? Mathf.Clamp01(StockOf(item) / (float)max) : 1f;
        }

        /// <summary>Range du gibier (chasse, voyage, achat). Retourne la quantité vraiment rangée.</summary>
        public int AddSupplies(ItemData item, int amount)
        {
            if (amount <= 0 || item == null) return 0;
            if (item == arrowItem)
            {
                int before = quiver;
                quiver = Mathf.Min(maxQuiver, quiver + amount);
                Changed();
                return quiver - before;
            }
            if (!Buys(item)) return 0;
            int had = StockOf(item);
            if (item == meatItem) meat = Mathf.Min(maxMeat, meat + amount);
            else if (item == hideItem) hides = Mathf.Min(maxHides, hides + amount);
            else if (item == fangItem) fangs = Mathf.Min(maxFangs, fangs + amount);
            else antlers = Mathf.Min(maxAntlers, antlers + amount);
            Changed();
            return StockOf(item) - had;
        }

        public int SellPrice(ItemData item, Component who) =>
            Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, item.value) * Mathf.Lerp(1.6f, 0.7f, FillOf(item)) *
                                          SellMood(who) * PlayerRace.Of(who).sellPrice));

        public bool Sell(ItemData item, Inventory inventory)
        {
            if (inventory == null || !Buys(item) || !CheckOpen()) return false;
            if (StockOf(item) >= MaxOf(item)) return Refuse(HuntLines.Enough(item));
            if (!inventory.Has(item, 1)) return false;
            int price = SellPrice(item, inventory); // calculé AVANT de ranger
            inventory.Remove(item, 1);
            inventory.Add(currency, price);
            AddSupplies(item, 1);
            MessageLog.Add($"Vendu au camp des chasseurs : {item.displayName} (+{price} or)", MessageLog.Good);
            CharacterActions.Trigger(Self, ActionType.Trade, inventory.gameObject, item);
            if (brain != null) brain.OnBought(inventory, item);
            return true;
        }

        // ================================================================== Tanner / fumer (pour les joueurs)

        public ItemData InputOf(HuntOrderKind kind) => kind == HuntOrderKind.Tan ? hideItem : meatItem;
        public ItemData ResultOf(HuntOrderKind kind) => kind == HuntOrderKind.Tan ? tannedItem : jerkyItem;
        public float HoursOf(HuntOrderKind kind) => kind == HuntOrderKind.Tan ? tanHours : smokeHours;

        public List<HuntOrder> OrdersOf(Component who)
        {
            string id = IdOf(who);
            return orders.FindAll(o => o.ownerId == id);
        }

        public int ReadyCountFor(Component who) => OrdersOf(who).FindAll(o => o.Ready).Count;

        /// <summary>Combien il en prendrait (tout ce que le joueur a, jusqu'à maxPerOrder).</summary>
        public int OrderAmount(HuntOrderKind kind, Inventory inventory) =>
            inventory != null ? Mathf.Min(maxPerOrder, inventory.Count(InputOf(kind))) : 0;

        public string OrderProblem(HuntOrderKind kind, Inventory inventory)
        {
            if (ResultOf(kind) == null || InputOf(kind) == null) return "Je ne fais pas ça.";
            if (OrdersOf(inventory).Count >= maxOrdersPerPlayer)
                return $"J'ai déjà {maxOrdersPerPlayer} affaires à toi sur mes cadres. Reprends-les d'abord.";
            if (OrderAmount(kind, inventory) <= 0) return $"Apporte-moi d'abord {Lower(InputOf(kind))}.";
            return null;
        }

        public int OrderPrice(HuntOrderKind kind, int amount, Component who) =>
            Mathf.Max(1, Mathf.RoundToInt((kind == HuntOrderKind.Tan ? tanFee : smokeFee) * amount * Mood(who)));

        public bool Commission(HuntOrderKind kind, Inventory inventory)
        {
            if (inventory == null || !CheckOpen()) return false;
            string problem = OrderProblem(kind, inventory);
            if (problem != null) return Refuse(problem);
            int amount = OrderAmount(kind, inventory);
            int price = OrderPrice(kind, amount, inventory);
            if (!Pay(inventory, price)) return false;
            inventory.Remove(InputOf(kind), amount);

            var order = new HuntOrder
            {
                kind = kind,
                input = InputOf(kind),
                result = ResultOf(kind),
                amount = amount,
                ownerId = IdOf(inventory),
                ownerName = PlayerIdentity.NameOf(inventory.gameObject),
                readyAt = NPCAgent.Now + HoursOf(kind),
            };
            orders.Add(order);
            Changed();
            MessageLog.Add($"{HunterName} prend {amount} × {Lower(order.input)} (-{price} or). Prêt vers {NPCAgent.HourText(order.readyAt % 24f)}.",
                           MessageLog.Good);
            CharacterActions.Trigger(Self, ActionType.Trade, inventory.gameObject, order.input);
            if (brain != null) brain.OnOrderPlaced(inventory, order);
            return true;
        }

        public bool Collect(HuntOrder order, Inventory inventory)
        {
            if (order == null || inventory == null || !order.Ready || order.ownerId != IdOf(inventory) || !CheckOpen()) return false;
            int left = inventory.Add(order.result, order.amount);
            if (left >= order.amount)
            {
                MessageLog.Add("Inventaire plein !", MessageLog.Bad);
                return false;
            }
            if (left > 0) WorldItem.Spawn(order.result, left, inventory.transform.position + inventory.transform.forward + Vector3.up * 0.5f);
            orders.Remove(order);
            Changed();
            MessageLog.Add($"Récupéré au camp des chasseurs : {order.result.displayName} x{order.amount}", MessageLog.Good);
            if (brain != null) brain.OnOrderCollected(inventory, order);
            return true;
        }

        /// <summary>Une commande vient d'être prête (le chasseur prévient). Appelé par le chasseur quand il passe aux cadres.</summary>
        public HuntOrder NextFreshlyReady(ICollection<HuntOrder> announced)
        {
            foreach (var o in orders)
                if (o.Ready && !announced.Contains(o)) return o;
            return null;
        }

        public bool HasPendingOrder(HuntOrderKind kind) => orders.Exists(o => o.kind == kind && !o.Ready);

        // ================================================================== Primes

        public HuntBounty TodayBounty => dailyBounties.Count > 0 ? dailyBounties[NPCAgent.Day % dailyBounties.Count] : null;

        public bool BattueActive => BattueDay == NPCAgent.Day;

        public List<HuntBounty> BountiesOf(Component who)
        {
            string id = IdOf(who);
            return bounties.FindAll(b => b.ownerId == id);
        }

        public bool HasAccepted(Component who, bool battue)
        {
            string id = IdOf(who);
            int day = NPCAgent.Day;
            return bounties.Exists(b => b.ownerId == id && b.battue == battue && b.day == day);
        }

        public int DoneCountFor(Component who) => BountiesOf(who).FindAll(b => b.Done).Count;

        public string AcceptProblem(bool battue, Component who)
        {
            if (battue ? !BattueActive : TodayBounty == null) return "Pas de prime pour l'instant.";
            if (HasAccepted(who, battue)) return "Tu l'as déjà prise.";
            return null;
        }

        public bool Accept(bool battue, Inventory inventory)
        {
            if (inventory == null || !CheckOpen()) return false;
            string problem = AcceptProblem(battue, inventory);
            if (problem != null) return Refuse(problem);
            HuntBounty template = battue ? battueBounty : TodayBounty;
            var bounty = template.CopyFor(IdOf(inventory), PlayerIdentity.NameOf(inventory.gameObject), NPCAgent.Day, battue);
            bounties.Add(bounty);
            Changed();
            MessageLog.Add($"Prime acceptée : {bounty.Label} ({bounty.reward} or).", MessageLog.Good);
            if (brain != null) brain.OnBountyAccepted(inventory, bounty);
            return true;
        }

        public bool Claim(HuntBounty bounty, Inventory inventory)
        {
            if (bounty == null || inventory == null || !bounty.Done || bounty.ownerId != IdOf(inventory) || !CheckOpen()) return false;
            bounties.Remove(bounty);
            inventory.Add(currency, bounty.reward);
            Changed();
            MessageLog.Add($"Prime réclamée : {bounty.Label} (+{bounty.reward} or)", MessageLog.Good);
            if (brain != null) brain.OnBountyClaimed(inventory, bounty);
            return true;
        }

        // Une bête est morte quelque part : est-ce qu'elle compte pour une prime ?
        private void OnBeastKilled(string kind, GameObject killer, Vector3 where)
        {
            bool nearCamp = NPCAgent.FlatDistance(where, Center) < battueRadius + 8f;
            if (brain != null) brain.OnBeastKilled(kind, killer, nearCamp);
            if (killer == null || !killer.CompareTag("Player")) return;

            string id = NPCAgent.PlayerIdOf(killer.transform);
            bool changed = false;
            foreach (var b in bounties)
            {
                if (b.Done || b.ownerId != id || b.target != kind) continue;
                if (b.battue && (!nearCamp || b.day != NPCAgent.Day)) continue; // la battue : autour du camp, le jour même
                b.progress++;
                changed = true;
                if (b.Done) MessageLog.Add($"Prime remplie : {b.Label} ! Allez voir {HunterName} au camp des chasseurs.", MessageLog.Good);
                else MessageLog.Add($"Prime : {b.Label} ({b.progress}/{b.count})", new Color(0.9f, 0.8f, 0.55f));
            }
            if (changed) Changed();
        }

        private void OnGameWasted(string kind, GameObject killer, Vector3 where)
        {
            if (brain != null) brain.OnGameWasted(kind, killer, where);
        }

        /// <summary>Les loups vivants autour du camp (pour la battue).</summary>
        public int WolvesNearCamp()
        {
            int count = 0;
            foreach (var m in MonsterAI.All)
                if (m != null && !m.IsDead && m.displayName == battueBounty.target &&
                    NPCAgent.FlatDistance(m.transform.position, Center) < battueRadius) count++;
            return count;
        }

        /// <summary>Trop de loups autour du camp : le chasseur déclare une battue (au plus une tous les deux jours).</summary>
        public bool TryStartBattue()
        {
            if (BattueActive || NPCAgent.Day - BattueDay < 2) return false;
            if (WolvesNearCamp() < battueWolves) return false;
            BattueDay = NPCAgent.Day;
            Changed();
            return true;
        }

        // Les vieilles primes non remplies sont oubliées (une prime du jour ne vaut que ce jour-là).
        public void ForgetOldBounties()
        {
            int removed = bounties.RemoveAll(b => !b.Done && b.day < NPCAgent.Day);
            if (removed > 0) Changed();
        }

        // ================================================================== Pistes : apprendre une recette

        public string TeachProblem(RecipeData recipe, Inventory inventory)
        {
            var crafting = inventory != null ? inventory.GetComponent<CraftingSystem>() : null;
            if (recipe == null || crafting == null) return "Rien à t'apprendre.";
            if (crafting.Knows(recipe)) return "Tu sais déjà faire.";
            if (brain != null && brain.TrustOf(inventory) < teachTrust) return "Je ne te connais pas assez. Chasse un peu, rapporte ce que tu tues. On verra.";
            return null;
        }

        public bool Teach(RecipeData recipe, Inventory inventory)
        {
            if (inventory == null || !CheckOpen()) return false;
            string problem = TeachProblem(recipe, inventory);
            if (problem != null) return Refuse(problem);
            if (!Pay(inventory, teachPrice)) return false;
            inventory.GetComponent<CraftingSystem>().Learn(recipe);
            MessageLog.Add($"Recette apprise : {recipe.DisplayName} ({RecipeData.StationName(recipe.requiredStation)}). Voir [C] Fabrication.",
                           MessageLog.Good);
            if (brain != null) brain.OnRecipeTaught(inventory, recipe);
            Changed();
            return true;
        }

        /// <summary>Ce qu'il a vu dans la forêt ce matin (le gibier vivant, les loups autour du camp).</summary>
        public string LiveTracks()
        {
            int deer = 0, hares = 0;
            foreach (var a in GameAnimal.All)
            {
                if (a == null || a.IsDead) continue;
                if (a.displayName == "Cerf") deer++;
                else if (a.displayName == "Lièvre") hares++;
            }
            return HuntLines.LiveTracks(deer, hares, WolvesNearCamp());
        }

        // ================================================================== Le travail du chasseur

        /// <summary>Tanne une peau de sa réserve (pour l'étal). Retourne true s'il l'a fait.</summary>
        public bool TanOne()
        {
            var entry = ShelfEntry(tannedItem);
            if (hides <= 0 || entry == null || entry.quantity >= entry.maxQuantity) return false;
            hides--;
            entry.quantity++;
            Changed();
            return true;
        }

        /// <summary>Fume deux morceaux de sa réserve (il garde de quoi livrer l'auberge).</summary>
        public bool SmokeSome()
        {
            var entry = ShelfEntry(jerkyItem);
            if (meat <= keepMeat || entry == null || entry.quantity >= entry.maxQuantity) return false;
            int amount = Mathf.Min(2, meat - keepMeat, entry.maxQuantity - entry.quantity);
            meat -= amount;
            entry.quantity += amount;
            Changed();
            return true;
        }

        public bool NeedsArrows => quiver < maxQuiver / 2 || (ShelfEntry(arrowItem) is Merchant.ShopEntry e && e.quantity < e.maxQuantity / 2);

        /// <summary>Taille des flèches : d'abord son carquois, puis l'étal.</summary>
        public void MakeArrows(int amount)
        {
            int forQuiver = Mathf.Min(amount, maxQuiver - quiver);
            quiver += Mathf.Max(0, forQuiver);
            int rest = amount - Mathf.Max(0, forQuiver);
            var entry = ShelfEntry(arrowItem);
            if (rest > 0 && entry != null) entry.quantity = Mathf.Min(entry.maxQuantity, entry.quantity + rest);
            Changed();
        }

        /// <summary>Range le gibier qu'il a dépecé.</summary>
        public string StoreGame(string kind)
        {
            var parts = new List<string>();
            if (kind == "Cerf")
            {
                Add(meatItem, 3, parts);
                Add(hideItem, 1, parts);
                if (UnityEngine.Random.value < 0.5f) Add(antlerItem, 1, parts);
            }
            else Add(meatItem, 1, parts); // lièvre
            return string.Join(", ", parts);
        }

        private void Add(ItemData item, int amount, List<string> parts)
        {
            int stored = AddSupplies(item, amount);
            if (stored > 0) parts.Add($"{item.displayName} x{stored}");
        }

        // --- L'auberge

        public bool InnNeedsMeat => inn != null && meat >= 2 && inn.food < inn.maxFood * innRefillBelow;

        /// <summary>Livre la viande à l'auberge. Retourne le texte livré (vide = rien).</summary>
        public string DeliverToInn()
        {
            if (inn == null || meat <= 0) return "";
            int give = Mathf.Min(meat, Mathf.CeilToInt((inn.maxFood - inn.food) / (float)Mathf.Max(1, inn.foodPerMeat)));
            int stored = give > 0 ? inn.AddSupplies(meatItem, give) : 0;
            meat -= stored;
            Changed();
            return stored > 0 ? $"{meatItem.displayName} x{stored}" : "";
        }

        /// <summary>Gaspard est venu chercher sa viande lui-même. Retourne ce qu'il a pris.</summary>
        public int TakeMeat(int amount)
        {
            int taken = Mathf.Clamp(amount, 0, meat);
            meat -= taken;
            if (taken > 0) Changed();
            return taken;
        }

        // --- L'armurerie

        public bool ArmoryNeedsLeather
        {
            get
            {
                var tanned = ShelfEntry(tannedItem);
                var entry = armory != null ? armory.EntryFor(armoryItem) : null;
                return entry != null && tanned != null && tanned.quantity >= tannedPerArmor && entry.quantity < entry.maxQuantity;
            }
        }

        /// <summary>Le cuir tanné de quoi faire une armure de plus à l'armurerie. Retourne true s'il a livré.</summary>
        public bool DeliverToArmory()
        {
            if (!ArmoryNeedsLeather) return false;
            ShelfEntry(tannedItem).quantity -= tannedPerArmor;
            armory.Restock(armoryItem, 1);
            Changed();
            return true;
        }

        // --- Besoins

        public bool LowMeat => meat < 2;
        public bool LowHides => hides < 1;
        public bool LowQuiver => quiver < 3;

        // ================================================================== Sauvegarde

        private const string QuiverId = "carquois";
        private const string BattueId = "battue";

        public void Capture(NPCSave save)
        {
            save.stock.Clear();
            foreach (var item in new[] { meatItem, hideItem, fangItem, antlerItem })
                if (item != null) save.stock.Add(new StockSave { itemId = "reserve:" + item.id, quantity = StockOf(item) });
            save.stock.Add(new StockSave { itemId = QuiverId, quantity = quiver });
            foreach (var e in shelf)
                if (e.item != null) save.stock.Add(new StockSave { itemId = e.item.id, quantity = e.quantity });

            save.orders.Clear();
            foreach (var o in orders)
            {
                if (o.input == null) continue;
                save.orders.Add(new SmithOrderSave
                {
                    kind = (int)o.kind, itemId = o.input.id, amount = o.amount,
                    ownerId = o.ownerId, ownerName = o.ownerName, workTotal = o.readyAt,
                });
            }
            // Les primes acceptées voyagent dans le même carnet (kind 100 = prime du jour, 101 = battue).
            foreach (var b in bounties)
            {
                save.orders.Add(new SmithOrderSave
                {
                    kind = b.battue ? 101 : 100, itemId = b.target, amount = b.count, durability = b.progress,
                    ownerId = b.ownerId, ownerName = b.ownerName + "|" + b.title, workTotal = b.day, workLeft = b.reward,
                });
            }

            save.crate.Clear();
            save.crate.Add(new StockSave { itemId = BattueId, quantity = BattueDay });
        }

        public void Restore(NPCSave save)
        {
            if (save.stock != null)
            {
                foreach (var s in save.stock)
                {
                    if (string.IsNullOrEmpty(s.itemId)) continue;
                    if (s.itemId == QuiverId) { quiver = Mathf.Clamp(s.quantity, 0, maxQuiver); continue; }
                    if (s.itemId.StartsWith("reserve:"))
                    {
                        string id = s.itemId.Substring("reserve:".Length);
                        if (meatItem != null && id == meatItem.id) meat = Mathf.Clamp(s.quantity, 0, maxMeat);
                        else if (hideItem != null && id == hideItem.id) hides = Mathf.Clamp(s.quantity, 0, maxHides);
                        else if (fangItem != null && id == fangItem.id) fangs = Mathf.Clamp(s.quantity, 0, maxFangs);
                        else if (antlerItem != null && id == antlerItem.id) antlers = Mathf.Clamp(s.quantity, 0, maxAntlers);
                        continue;
                    }
                    var e = shelf.Find(x => x.item != null && x.item.id == s.itemId);
                    if (e != null) e.quantity = Mathf.Clamp(s.quantity, 0, e.maxQuantity);
                }
            }

            orders.Clear();
            bounties.Clear();
            if (save.orders != null)
            {
                foreach (var s in save.orders)
                {
                    if (s.kind >= 100)
                    {
                        string[] names = (s.ownerName ?? "").Split('|');
                        bounties.Add(new HuntBounty
                        {
                            battue = s.kind == 101, target = s.itemId ?? "", count = Mathf.Max(1, s.amount), progress = s.durability,
                            ownerId = s.ownerId ?? "", ownerName = names[0], title = names.Length > 1 ? names[1] : "",
                            day = Mathf.RoundToInt(s.workTotal), reward = Mathf.RoundToInt(s.workLeft),
                            trust = s.kind == 101 ? battueBounty.trust : 0.05f,
                        });
                        continue;
                    }
                    var kind = (HuntOrderKind)s.kind;
                    if (InputOf(kind) == null || InputOf(kind).id != s.itemId) continue;
                    orders.Add(new HuntOrder
                    {
                        kind = kind, input = InputOf(kind), result = ResultOf(kind), amount = Mathf.Max(1, s.amount),
                        ownerId = s.ownerId ?? "", ownerName = s.ownerName ?? "", readyAt = s.workTotal,
                    });
                }
            }

            if (save.crate != null)
            {
                var battue = save.crate.Find(c => c.itemId == BattueId);
                if (battue != null) BattueDay = battue.quantity;
            }
            Changed();
        }
    }
}
