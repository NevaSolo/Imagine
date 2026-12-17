using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    public enum HerbOrderKind
    {
        Player,  // commandé par un joueur (il a apporté les plantes)
        Shelf,   // pour remplir les étagères de l'herboriste
        Supply,  // potions de soin pour l'étal de la marchande (Elva)
    }

    /// <summary>Un remède que l'herboriste sait préparer.</summary>
    [Serializable]
    public class HerbRecipe
    {
        public ItemData result;
        public int leaves;
        public int roots;
        public int flowers;
        [Tooltip("Prix de la préparation (main-d'œuvre), quand un joueur apporte les plantes.")]
        public int fee = 6;
        [Tooltip("Heures de JEU au chaudron.")]
        public float hours = 1f;
    }

    /// <summary>Une préparation dans le carnet de l'herboriste.</summary>
    [Serializable]
    public class HerbOrder
    {
        public HerbOrderKind kind;
        public HerbRecipe recipe;
        public int amount = 1;
        public string ownerId = "";
        public string ownerName = "";
        public float workTotal;
        public float workLeft;

        public ItemData Item => recipe != null ? recipe.result : null;
        public bool ForPlayer => kind == HerbOrderKind.Player;
        public bool Ready => workLeft <= 0f;
        public float Progress => workTotal > 0f ? Mathf.Clamp01(1f - workLeft / workTotal) : 1f;

        public string Title
        {
            get
            {
                string name = Item != null ? Item.displayName : "?";
                switch (kind)
                {
                    case HerbOrderKind.Player: return $"Commande : {name}";
                    case HerbOrderKind.Shelf: return $"Pour les étagères : {name}";
                    default: return $"Pour la marchande : {name}";
                }
            }
        }
    }

    /// <summary>
    /// L'officine de l'herboriste (sur son établi) : la réserve de plantes, les étagères de remèdes,
    /// le chaudron et le carnet de préparations.
    ///
    ///   Remèdes  : acheter ce qui est sur les étagères (stock limité, refait au chaudron).
    ///   Soins    : l'herboriste vous soigne sur place (gratuit sous 20 % de vie) et guérit le poison.
    ///   Commander: le joueur apporte les plantes, elle prépare le remède (prêt quelques heures plus tard).
    ///   Vendre   : elle rachète les plantes (plus cher quand elle en manque).
    ///   Herbier  : où pousse chaque plante ; avec assez de confiance, elle apprend une recette au joueur.
    ///
    /// Les préparations n'avancent QUE quand l'herboriste travaille au chaudron.
    /// L'herboriste elle-même (sa journée, ses gestes, ses répliques) est dans HerbalistBrain.
    /// </summary>
    public class Apothecary : MonoBehaviour, IInteractable
    {
        public string apothecaryName = "Herboristerie";
        public ItemData currency;

        [Header("Plantes (réserve)")]
        public ItemData leafItem;
        public ItemData rootItem;
        public ItemData flowerItem;
        public int leaves = 10;
        public int maxLeaves = 20;
        public int roots = 4;
        public int maxRoots = 10;
        public int flowers = 1;
        public int maxFlowers = 4;

        [Header("Remèdes")]
        public List<HerbRecipe> recipes = new List<HerbRecipe>();
        [Tooltip("Les étagères : ce qu'on peut acheter tout de suite (quantité / maximum / prix).")]
        public List<Merchant.ShopEntry> shelf = new List<Merchant.ShopEntry>();
        [Tooltip("Ces remèdes restent un secret : ils ne se commandent pas (ils s'achètent seulement).")]
        public List<ItemData> secretRemedies = new List<ItemData>();
        public int maxOrdersPerPlayer = 3;

        [Header("Soins")]
        [Tooltip("Prix d'un point de vie soigné.")]
        public float healPricePerPoint = 0.25f;
        public int poisonCurePrice = 8;
        [Tooltip("Sous cette part de vie, elle soigne gratuitement.")]
        [Range(0f, 1f)] public float freeHealBelow = 0.2f;

        [Header("Herbier")]
        [Tooltip("Les recettes qu'elle peut apprendre au joueur (fabriquées ensuite par lui-même).")]
        public List<RecipeData> teachable = new List<RecipeData>();
        public int teachPrice = 20;
        [Range(0f, 1f)] public float teachTrust = 0.3f;
        [TextArea] public List<string> herbalNotes = new List<string>();

        [Header("Chaudron")]
        public Renderer cauldronLiquid;
        public Light cauldronGlow;
        public float glowLumens = 300f;

        [Header("Étal approvisionné")]
        [Tooltip("Optionnel : l'étal qu'elle approvisionne en potions de soin (la marchande Elva).")]
        public Merchant supplyShop;
        public ItemData supplyItem;

        [NonSerialized] public HerbalistBrain brain;

        public readonly List<HerbOrder> orders = new List<HerbOrder>();
        /// <summary>Potions préparées pour l'étal de la marchande, en attente de livraison.</summary>
        public readonly List<ItemData> crate = new List<ItemData>();

        public event Action OnChanged;

        public bool IsOpen => brain == null || brain.ServiceOpen;
        public string ClosedReason => brain != null ? brain.ClosedReason : "";
        public string HerbalistName => brain != null ? brain.npcName : apothecaryName;

        public string Prompt => IsOpen ? $"{apothecaryName} (remèdes, soins, plantes)" : $"{apothecaryName} fermée — {ClosedReason}";
        public bool CanInteract => true;

        private bool shownBrewing;

        // ================================================================== Chaudron

        private void Start() => RefreshCauldron(true);

        private void Update() => RefreshCauldron(false);

        private void RefreshCauldron(bool force)
        {
            bool brewing = brain != null && brain.Brewing;
            if (!force && brewing == shownBrewing) return;
            shownBrewing = brewing;
            if (cauldronLiquid != null)
                Visuals.SetColor(cauldronLiquid, brewing ? new Color(0.45f, 0.85f, 0.35f) : new Color(0.2f, 0.3f, 0.18f));
            if (cauldronGlow != null)
            {
                cauldronGlow.enabled = brewing;
                cauldronGlow.intensity = glowLumens;
            }
        }

        // ================================================================== Interaction

        public void Interact(PlayerInteractor player)
        {
            if (!IsOpen)
            {
                MessageLog.Add($"{apothecaryName} fermée : {ClosedReason}.", MessageLog.Warning);
                return;
            }
            if (brain != null && brain.Refuses(player))
            {
                brain.Say(HerbLines.Refuse());
                return;
            }
            CharacterActions.Trigger(player, ActionType.Talk, gameObject);
            if (brain != null)
            {
                brain.AttendTo(player.transform, 4f);
                CharacterActions.Trigger(brain, ActionType.Greet, player.gameObject);
            }
            if (GameHUD.Instance != null) GameHUD.Instance.OpenApothecary(this);
        }

        private bool CheckOpen()
        {
            if (IsOpen) return true;
            MessageLog.Add($"{apothecaryName} fermée : {ClosedReason}.", MessageLog.Warning);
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

        private void Changed() => OnChanged?.Invoke();

        private float Mood(Component who) => brain != null ? brain.PriceFactorFor(who) : 1f;
        private float SellMood(Component who) => brain != null ? brain.SellFactorFor(who) : 1f;
        private static string IdOf(Component who) => NPCAgent.PlayerIdOf(who) ?? "joueur";
        private Component Self => brain != null ? (Component)brain : this;

        // ================================================================== Remèdes (étagères)

        public Merchant.ShopEntry ShelfEntry(ItemData item) => item == null ? null : shelf.Find(e => e.item == item);

        public int RemedyPrice(Merchant.ShopEntry entry, Component who) =>
            Mathf.Max(1, Mathf.RoundToInt(entry.price * Mood(who)));

        public bool BuyRemedy(Merchant.ShopEntry entry, Inventory inventory)
        {
            if (entry == null || inventory == null || !CheckOpen()) return false;
            if (entry.quantity <= 0) return Refuse(HerbLines.OutOfStock(entry.item));
            int price = RemedyPrice(entry, inventory);
            if (!Pay(inventory, price)) return false;
            if (inventory.Add(entry.item, 1) > 0)
            {
                inventory.Add(currency, price);
                MessageLog.Add("Inventaire plein !", MessageLog.Bad);
                return false;
            }
            entry.quantity--;
            Changed();
            MessageLog.Add($"Acheté à l'herboristerie : {entry.item.displayName} (-{price} or)", MessageLog.Good);
            CharacterActions.Trigger(Self, ActionType.Trade, inventory.gameObject, entry.item);
            if (brain != null) brain.OnRemedySold(inventory, entry.item);
            return true;
        }

        // ================================================================== Soins

        /// <summary>Pourquoi elle ne peut pas soigner (null = elle peut).</summary>
        public string HealProblem(Component who)
        {
            var health = who != null ? who.GetComponentInParent<Health>() : null;
            var buffs = PlayerBuffs.Of(who);
            bool poisoned = buffs != null && buffs.IsPoisoned;
            if (health == null) return "Rien à soigner.";
            if (!poisoned && health.Current >= health.Max - 0.5f) return "Tu te portes comme un charme !";
            return null;
        }

        public int HealPrice(Component who)
        {
            var health = who.GetComponentInParent<Health>();
            var buffs = PlayerBuffs.Of(who);
            if (health == null) return 0;
            if (health.Normalized < freeHealBelow) return 0; // on ne fait pas payer un mourant
            float missing = health.Max - health.Current;
            int price = Mathf.RoundToInt(missing * healPricePerPoint * Mood(who));
            if (buffs != null && buffs.IsPoisoned) price += poisonCurePrice;
            return Mathf.Max(price > 0 ? 2 : 0, price);
        }

        public bool Heal(Inventory inventory)
        {
            if (inventory == null || !CheckOpen()) return false;
            string problem = HealProblem(inventory);
            if (problem != null) return Refuse(problem);
            int price = HealPrice(inventory);
            if (!Pay(inventory, price)) return false;

            var health = inventory.GetComponent<Health>();
            var buffs = PlayerBuffs.Of(inventory);
            bool poisoned = buffs != null && buffs.Remove("poison");
            if (health != null) health.Heal(health.Max);
            MessageLog.Add($"{HerbalistName} vous soigne{(poisoned ? " et chasse le poison" : "")}{(price > 0 ? $" (-{price} or)" : " (gratuitement)")}.",
                           MessageLog.Good);
            if (brain != null) brain.OnPlayerHealed(inventory, poisoned, price == 0);
            return true;
        }

        // ================================================================== Commander

        public List<HerbOrder> OrdersOf(Component who)
        {
            string id = IdOf(who);
            return orders.FindAll(o => o.ForPlayer && o.ownerId == id);
        }

        public int ReadyCountFor(Component who) => OrdersOf(who).FindAll(o => o.Ready).Count;

        /// <summary>Les remèdes qu'un joueur peut commander (les secrets s'achètent seulement).</summary>
        public List<HerbRecipe> OrderableRecipes() => recipes.FindAll(r => r.result != null && !secretRemedies.Contains(r.result));

        public HerbRecipe RecipeFor(ItemData item) => recipes.Find(r => r.result == item);

        public static string IngredientsText(HerbRecipe r, Apothecary a)
        {
            var parts = new List<string>();
            if (r.leaves > 0) parts.Add($"{r.leaves} {Lower(a.leafItem)}");
            if (r.roots > 0) parts.Add($"{r.roots} {Lower(a.rootItem)}");
            if (r.flowers > 0) parts.Add($"{r.flowers} {Lower(a.flowerItem)}");
            return string.Join(" + ", parts);
        }

        private static string Lower(ItemData item) => item != null ? item.displayName.ToLower() : "?";

        public string OrderProblem(HerbRecipe recipe, Inventory inventory)
        {
            if (recipe == null || recipe.result == null) return "Je ne sais pas préparer ça.";
            if (OrdersOf(inventory).Count >= maxOrdersPerPlayer)
                return $"Tu as déjà {maxOrdersPerPlayer} préparations chez moi. Viens d'abord les chercher !";
            if (!inventory.Has(leafItem, recipe.leaves) || !inventory.Has(rootItem, recipe.roots) || !inventory.Has(flowerItem, recipe.flowers))
                return $"Il me faut : {IngredientsText(recipe, this)}.";
            return null;
        }

        public int OrderPrice(HerbRecipe recipe, Component who) => Mathf.Max(1, Mathf.RoundToInt(recipe.fee * Mood(who)));

        public bool Commission(HerbRecipe recipe, Inventory inventory)
        {
            if (inventory == null || !CheckOpen()) return false;
            string problem = OrderProblem(recipe, inventory);
            if (problem != null) return Refuse(problem);
            int price = OrderPrice(recipe, inventory);
            if (!Pay(inventory, price)) return false;

            if (recipe.leaves > 0) inventory.Remove(leafItem, recipe.leaves);
            if (recipe.roots > 0) inventory.Remove(rootItem, recipe.roots);
            if (recipe.flowers > 0) inventory.Remove(flowerItem, recipe.flowers);

            var order = NewOrder(HerbOrderKind.Player, recipe, inventory);
            int index = orders.FindIndex(o => !o.ForPlayer); // les joueurs passent avant les étagères
            if (index < 0) orders.Add(order);
            else orders.Insert(index, order);
            Changed();

            MessageLog.Add($"{HerbalistName} prépare votre {Lower(recipe.result)} (-{price} or). {ReadyEstimate(order)}.", MessageLog.Good);
            CharacterActions.Trigger(Self, ActionType.Trade, inventory.gameObject, recipe.result);
            if (brain != null) brain.OnOrderPlaced(inventory, order);
            return true;
        }

        private HerbOrder NewOrder(HerbOrderKind kind, HerbRecipe recipe, Component owner) => new HerbOrder
        {
            kind = kind,
            recipe = recipe,
            amount = 1,
            ownerId = owner != null ? IdOf(owner) : "",
            ownerName = owner != null ? PlayerIdentity.NameOf(owner.gameObject) : "",
            workTotal = recipe.hours,
            workLeft = recipe.hours,
        };

        public bool Collect(HerbOrder order, Inventory inventory)
        {
            if (order == null || inventory == null || !order.Ready || order.ownerId != IdOf(inventory) || !CheckOpen()) return false;
            int left = inventory.Add(order.Item, order.amount);
            if (left >= order.amount)
            {
                MessageLog.Add("Inventaire plein !", MessageLog.Bad);
                return false;
            }
            if (left > 0) WorldItem.Spawn(order.Item, left, inventory.transform.position + inventory.transform.forward + Vector3.up * 0.5f);
            orders.Remove(order);
            Changed();
            MessageLog.Add($"Récupéré à l'herboristerie : {order.Item.displayName}", MessageLog.Good);
            if (brain != null) brain.OnOrderCollected(inventory, order);
            return true;
        }

        /// <summary>« Prête vers 14h30 », « prête demain »...</summary>
        public string ReadyEstimate(HerbOrder order)
        {
            if (order.Ready) return "Prête !";
            float hours = 0f;
            foreach (var o in orders)
            {
                if (!o.Ready && (o.ForPlayer || o == order)) hours += o.workLeft;
                if (o == order) break;
            }
            hours /= brain != null ? brain.WorkSpeed : 1f;
            if (brain == null) return $"Prête dans {Mathf.CeilToInt(hours * 60f)} min";
            float when = NPCAgent.Hour + hours + 0.25f;
            return brain.IsWorkTime && when < brain.WorkEnd ? $"Prête vers {NPCAgent.HourText(when)}" : "Prête demain";
        }

        // ================================================================== Racheter des plantes

        public bool Buys(ItemData item) => item != null && (item == leafItem || item == rootItem || item == flowerItem);

        public int StockOf(ItemData item) =>
            item == null ? 0 : item == leafItem ? leaves : item == rootItem ? roots : item == flowerItem ? flowers : 0;

        public int MaxOf(ItemData item) =>
            item == null ? 0 : item == leafItem ? maxLeaves : item == rootItem ? maxRoots : item == flowerItem ? maxFlowers : 0;

        public float FillOf(ItemData item)
        {
            int max = MaxOf(item);
            return max > 0 ? Mathf.Clamp01(StockOf(item) / (float)max) : 1f;
        }

        /// <summary>Range des plantes (cueillies ou rapportées de voyage). Retourne la quantité vraiment rangée.</summary>
        public int AddSupplies(ItemData item, int amount)
        {
            if (!Buys(item) || amount <= 0) return 0;
            int before = StockOf(item);
            if (item == leafItem) leaves = Mathf.Min(maxLeaves, leaves + amount);
            else if (item == rootItem) roots = Mathf.Min(maxRoots, roots + amount);
            else flowers = Mathf.Min(maxFlowers, flowers + amount);
            Changed();
            return StockOf(item) - before;
        }

        public int HerbPrice(ItemData item, Component who) =>
            Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, item.value) * Mathf.Lerp(1.6f, 0.7f, FillOf(item)) *
                                          SellMood(who) * PlayerRace.Of(who).sellPrice));

        public bool SellHerb(ItemData item, Inventory inventory)
        {
            if (inventory == null || !Buys(item) || !CheckOpen()) return false;
            if (StockOf(item) >= MaxOf(item)) return Refuse($"J'ai assez de {item.displayName.ToLower()} pour l'instant, merci.");
            if (!inventory.Has(item, 1)) return false;
            int price = HerbPrice(item, inventory); // calculé AVANT de ranger la plante
            inventory.Remove(item, 1);
            inventory.Add(currency, price);
            AddSupplies(item, 1);
            MessageLog.Add($"Vendu à l'herboristerie : {item.displayName} (+{price} or)", MessageLog.Good);
            CharacterActions.Trigger(Self, ActionType.Trade, inventory.gameObject, item);
            if (brain != null) brain.OnHerbBought(inventory, item);
            return true;
        }

        // ================================================================== Herbier : apprendre une recette

        public string TeachProblem(RecipeData recipe, Inventory inventory)
        {
            var crafting = inventory != null ? inventory.GetComponent<CraftingSystem>() : null;
            if (recipe == null || crafting == null) return "Je ne peux rien t'apprendre.";
            if (crafting.Knows(recipe)) return "Tu la connais déjà.";
            if (brain != null && brain.TrustOf(inventory) < teachTrust) return "Je ne connais pas encore assez ton cœur pour te confier mes secrets.";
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

        // ================================================================== Le travail de l'herboriste

        public bool CanBrew(HerbRecipe r) => r != null && leaves >= r.leaves && roots >= r.roots && flowers >= r.flowers;

        private void TakeIngredients(HerbRecipe r)
        {
            leaves -= r.leaves;
            roots -= r.roots;
            flowers -= r.flowers;
        }

        public HerbOrder NextOrder()
        {
            foreach (var o in orders)
                if (o.ForPlayer && !o.Ready) return o;
            foreach (var o in orders)
                if (!o.ForPlayer && !o.Ready) return o;
            return null;
        }

        public void Work(HerbOrder order, float hours)
        {
            if (order == null || order.Ready || hours <= 0f) return;
            order.workLeft = Mathf.Max(0f, order.workLeft - hours);
            if (order.Ready) Finish(order);
            Changed();
        }

        private void Finish(HerbOrder order)
        {
            if (order.ForPlayer)
            {
                if (brain != null) brain.OnOrderReady(order);
                return;
            }
            orders.Remove(order);
            if (order.kind == HerbOrderKind.Supply) crate.Add(order.Item);
            else
            {
                var entry = ShelfEntry(order.Item);
                if (entry != null) entry.quantity = Mathf.Min(entry.maxQuantity, entry.quantity + order.amount);
            }
        }

        /// <summary>
        /// Personne n'attend : l'officine se donne du travail. D'abord les potions de soin de la marchande
        /// (si son étal en manque), sinon l'étagère la plus vide. Retourne false s'il n'y a rien à faire.
        /// </summary>
        public bool PlanOwnWork()
        {
            if (orders.Exists(o => !o.ForPlayer && !o.Ready)) return true;

            HerbRecipe supply = RecipeFor(supplyItem);
            if (supplyShop != null && CanBrew(supply))
            {
                var entry = supplyShop.EntryFor(supplyItem);
                int waiting = crate.FindAll(i => i == supplyItem).Count;
                if (entry != null && entry.quantity + waiting < entry.maxQuantity)
                {
                    TakeIngredients(supply);
                    orders.Add(NewOrder(HerbOrderKind.Supply, supply, null));
                    Changed();
                    return true;
                }
            }

            HerbRecipe best = null;
            float lowest = 0.99f;
            foreach (var e in shelf)
            {
                HerbRecipe r = RecipeFor(e.item);
                if (e.maxQuantity <= 0 || !CanBrew(r)) continue;
                float fill = e.quantity / (float)e.maxQuantity;
                if (fill < lowest)
                {
                    lowest = fill;
                    best = r;
                }
            }
            if (best == null) return false;
            TakeIngredients(best);
            orders.Add(NewOrder(HerbOrderKind.Shelf, best, null));
            Changed();
            return true;
        }

        public bool HasDelivery =>
            supplyShop != null && crate.Exists(item =>
            {
                var entry = supplyShop.EntryFor(item);
                return entry != null && entry.quantity < entry.maxQuantity;
            });

        public string Deliver()
        {
            if (supplyShop == null) return "";
            int count = 0;
            ItemData delivered = null;
            for (int i = crate.Count - 1; i >= 0; i--)
            {
                var entry = supplyShop.EntryFor(crate[i]);
                if (entry == null || entry.quantity >= entry.maxQuantity) continue;
                supplyShop.Restock(crate[i], 1);
                delivered = crate[i];
                crate.RemoveAt(i);
                count++;
            }
            Changed();
            return count > 0 ? $"{delivered.displayName} x{count}" : "";
        }

        // ================================================================== Besoins

        public bool LowLeaves => leaves < 4;
        public bool LowRoots => roots < 2;
        public bool LowFlowers => flowers < 1;
        public bool Low => LowLeaves || LowRoots;

        // ================================================================== Sauvegarde

        public void Capture(NPCSave save)
        {
            save.stock.Clear();
            if (leafItem != null) save.stock.Add(new StockSave { itemId = leafItem.id, quantity = leaves });
            if (rootItem != null) save.stock.Add(new StockSave { itemId = rootItem.id, quantity = roots });
            if (flowerItem != null) save.stock.Add(new StockSave { itemId = flowerItem.id, quantity = flowers });
            foreach (var e in shelf)
                if (e.item != null) save.stock.Add(new StockSave { itemId = e.item.id, quantity = e.quantity });

            save.orders.Clear();
            foreach (var o in orders)
            {
                if (o.Item == null) continue;
                save.orders.Add(new SmithOrderSave
                {
                    kind = (int)o.kind,
                    itemId = o.Item.id,
                    amount = o.amount,
                    ownerId = o.ownerId,
                    ownerName = o.ownerName,
                    workTotal = o.workTotal,
                    workLeft = o.workLeft,
                });
            }

            save.crate.Clear();
            foreach (var item in crate)
                if (item != null) save.crate.Add(new StockSave { itemId = item.id, quantity = 1 });
        }

        public void Restore(NPCSave save)
        {
            if (save.stock != null)
            {
                foreach (var s in save.stock)
                {
                    if (leafItem != null && s.itemId == leafItem.id) leaves = Mathf.Clamp(s.quantity, 0, maxLeaves);
                    else if (rootItem != null && s.itemId == rootItem.id) roots = Mathf.Clamp(s.quantity, 0, maxRoots);
                    else if (flowerItem != null && s.itemId == flowerItem.id) flowers = Mathf.Clamp(s.quantity, 0, maxFlowers);
                    else
                    {
                        var e = shelf.Find(x => x.item != null && x.item.id == s.itemId);
                        if (e != null) e.quantity = Mathf.Clamp(s.quantity, 0, e.maxQuantity);
                    }
                }
            }

            orders.Clear();
            if (save.orders != null)
            {
                foreach (var s in save.orders)
                {
                    HerbRecipe recipe = recipes.Find(r => r.result != null && r.result.id == s.itemId);
                    if (recipe == null) continue;
                    orders.Add(new HerbOrder
                    {
                        kind = (HerbOrderKind)s.kind,
                        recipe = recipe,
                        amount = Mathf.Max(1, s.amount),
                        ownerId = s.ownerId ?? "",
                        ownerName = s.ownerName ?? "",
                        workTotal = s.workTotal,
                        workLeft = s.workLeft,
                    });
                }
            }

            crate.Clear();
            if (save.crate != null)
            {
                foreach (var s in save.crate)
                {
                    ItemData item = ContentRegistry.GetItem(s.itemId);
                    for (int i = 0; item != null && i < Mathf.Max(1, s.quantity); i++) crate.Add(item);
                }
            }
            Changed();
        }
    }
}
