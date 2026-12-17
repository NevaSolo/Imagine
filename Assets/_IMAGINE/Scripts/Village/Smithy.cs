using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    public enum SmithOrderKind
    {
        Repair,  // réparer l'objet d'un joueur
        Forge,   // forger un objet commandé par un joueur
        Smelt,   // fondre le minerai d'un joueur (ou celui de l'atelier)
        Supply,  // forger pour l'armurerie (Borin)
    }

    /// <summary>Un objet que la forge sait fabriquer.</summary>
    [Serializable]
    public class SmithRecipe
    {
        public ItemData result;
        [Tooltip("Lingots de fer nécessaires.")]
        public int ingots = 3;
        [Tooltip("Prix de la façon (main-d'œuvre), en or.")]
        public int fee = 20;
        [Tooltip("Heures de JEU de travail à l'enclume.")]
        public float hours = 2f;
    }

    /// <summary>Une commande dans le carnet de la forge.</summary>
    [Serializable]
    public class SmithOrder
    {
        public SmithOrderKind kind;
        public ItemData item;
        public int amount = 1;
        [Tooltip("Réparation : usure de l'objet quand il a été déposé.")]
        public int durability = -1;
        [Tooltip("Joueur qui a passé la commande (vide = travail de l'atelier).")]
        public string ownerId = "";
        public string ownerName = "";
        public float workTotal;
        public float workLeft;

        public bool ForPlayer => !string.IsNullOrEmpty(ownerId);
        public bool Ready => workLeft <= 0f;
        public bool Started => workLeft < workTotal - 0.001f;
        public float Progress => workTotal > 0f ? Mathf.Clamp01(1f - workLeft / workTotal) : 1f;

        public string Title
        {
            get
            {
                string name = item != null ? item.displayName : "?";
                switch (kind)
                {
                    case SmithOrderKind.Repair: return $"Réparation : {name}";
                    case SmithOrderKind.Forge: return $"Commande : {name}";
                    case SmithOrderKind.Smelt: return $"Fonte : {name} x{amount}";
                    default: return $"Pour l'armurerie : {name}";
                }
            }
        }
    }

    /// <summary>
    /// L'atelier du forgeron (sur l'enclume) : la réserve de matières, le foyer et le carnet de commandes.
    ///
    ///   Réparer     : le joueur dépose un objet usé et paie ; il le récupère remis à neuf (≈ 15 min à 1 h de jeu).
    ///   Commander   : le joueur apporte les lingots (ou paie ceux de l'atelier) + la façon ; prêt après X heures.
    ///   Fondre      : 3 minerais de fer → 1 lingot (le 3e minerai est la part de la forgeronne).
    ///   Acheter     : la forge rachète bois, minerai et lingots (plus cher quand elle en manque).
    ///
    /// Les commandes n'avancent QUE quand la forge est chaude et que le forgeron travaille à l'enclume :
    /// s'il est blessé, en voyage ou à court de bois, elles prennent du retard.
    /// Le forgeron lui-même (sa journée, ses gestes, ses répliques) est dans BlacksmithBrain.
    /// </summary>
    public class Smithy : MonoBehaviour, IInteractable
    {
        public string smithyName = "Forge";
        public ItemData currency;

        [Header("Matières (réserve de l'atelier)")]
        [Tooltip("Combustible (du bois : le charbon de bois est fait sur place).")]
        public ItemData fuelItem;
        public ItemData oreItem;
        public ItemData ingotItem;
        public int fuel = 14;
        public int maxFuel = 24;
        public int ore = 4;
        public int maxOre = 12;
        public int ingots = 3;
        public int maxIngots = 8;
        [Tooltip("Bois brûlé par heure de JEU quand le feu est entretenu.")]
        public float fuelPerHour = 0.5f;

        [Header("Services")]
        public List<SmithRecipe> recipes = new List<SmithRecipe>();
        [Tooltip("Fonte : minerais apportés pour UN lingot rendu (au-delà de 2, c'est la part de la forge).")]
        public int oreForOneIngot = 3;
        public float smeltHours = 0.5f;
        [Tooltip("Prix d'une réparation complète, en part de la valeur de l'objet.")]
        [Range(0.1f, 1f)] public float repairCostRatio = 0.45f;
        [Tooltip("Heures de JEU pour réparer un objet presque cassé.")]
        public float repairHoursMax = 1f;
        public int maxOrdersPerPlayer = 3;
        [Tooltip("Confiance nécessaire pour qu'il accepte de toucher à un objet unique.")]
        [Range(0f, 1f)] public float uniqueTrustNeeded = 0.6f;

        [Header("Foyer")]
        [Range(0f, 1f)] public float heat;
        [Tooltip("Chaleur gagnée par heure de JEU quand on attise le feu.")]
        public float heatUpPerHour = 1.2f;
        public float coolDownPerHour = 0.35f;
        [Tooltip("Les braises (changent de couleur avec la chaleur).")]
        public Renderer embers;
        [Tooltip("La lueur du foyer (optionnelle).")]
        public Light glow;
        public float glowLumens = 900f;

        [Header("Armurerie approvisionnée")]
        [Tooltip("Optionnel : l'étal que la forge approvisionne en armes et outils (Borin l'armurier).")]
        public Merchant supplyShop;

        /// <summary>Le forgeron (PNJ) qui tient cette forge. Null = forge toujours ouverte, feu toujours chaud.</summary>
        [NonSerialized] public BlacksmithBrain brain;

        /// <summary>Le carnet de commandes, dans l'ordre de passage.</summary>
        public readonly List<SmithOrder> orders = new List<SmithOrder>();
        /// <summary>Objets forgés pour l'armurerie, en attente de livraison.</summary>
        public readonly List<ItemData> crate = new List<ItemData>();

        /// <summary>Appelé quand la réserve ou le carnet change.</summary>
        public event Action OnChanged;

        public bool IsHot => heat >= 0.75f;
        public bool IsOpen => brain == null || brain.ServiceOpen;
        public string ClosedReason => brain != null ? brain.ClosedReason : "";
        public string SmithName => brain != null ? brain.npcName : smithyName;

        public string Prompt => IsOpen ? $"{smithyName} (réparer, commander, fondre)" : $"{smithyName} fermée — {ClosedReason}";
        public bool CanInteract => true;

        private float lastNow, fuelUsed;
        private int shownHeat = -1;

        // ================================================================== Foyer

        private void Start()
        {
            lastNow = NPCAgent.Now;
            RefreshFire(true);
        }

        private void Update()
        {
            float now = NPCAgent.Now;
            float hours = Mathf.Clamp(now - lastNow, 0f, 1f);
            lastNow = now;
            if (hours <= 0f) return;

            // Le feu monte quand on l'entretient (et qu'il reste du bois), sinon il retombe doucement.
            bool tended = (brain == null || brain.FireTended) && fuel > 0;
            heat = Mathf.Clamp01(heat + (tended ? heatUpPerHour : -coolDownPerHour) * hours);
            if (tended)
            {
                fuelUsed += fuelPerHour * hours;
                if (fuelUsed >= 1f)
                {
                    fuelUsed -= 1f;
                    fuel = Mathf.Max(0, fuel - 1);
                    Changed();
                }
            }
            RefreshFire(false);
        }

        // On ne change la couleur que par paliers (un matériau par couleur, partagé : voir Visuals.SetColor).
        private void RefreshFire(bool force)
        {
            int level = Mathf.RoundToInt(heat * 5f);
            if (!force && level == shownHeat) return;
            shownHeat = level;
            if (embers != null)
                Visuals.SetColor(embers, Color.Lerp(new Color(0.16f, 0.13f, 0.11f), new Color(1f, 0.45f, 0.08f), level / 5f));
            if (glow != null)
            {
                glow.enabled = level > 0;
                glow.intensity = glowLumens * level / 5f;
            }
        }

        // ================================================================== Interaction

        public void Interact(PlayerInteractor player)
        {
            if (!IsOpen)
            {
                MessageLog.Add($"{smithyName} fermée : {ClosedReason}.", MessageLog.Warning);
                return;
            }
            CharacterActions.Trigger(player, ActionType.Talk, gameObject);
            if (brain != null)
            {
                brain.AttendTo(player.transform, 4f);
                CharacterActions.Trigger(brain, ActionType.Greet, player.gameObject);
            }
            if (GameHUD.Instance != null) GameHUD.Instance.OpenSmithy(this);
        }

        private bool CheckOpen()
        {
            if (IsOpen) return true;
            MessageLog.Add($"{smithyName} fermée : {ClosedReason}.", MessageLog.Warning);
            return false;
        }

        /// <summary>Refus dit à voix haute par le forgeron (et affiché).</summary>
        private bool Refuse(string text)
        {
            MessageLog.Add(text, MessageLog.Warning);
            if (brain != null) brain.Say(text);
            return false;
        }

        private void Changed() => OnChanged?.Invoke();

        private float Mood(Component who) => brain != null ? brain.PriceFactorFor(who) : 1f;
        private float SellMood(Component who) => brain != null ? brain.SellFactorFor(who) : 1f;
        private static string IdOf(Component who) => NPCAgent.PlayerIdOf(who) ?? "joueur";

        public List<SmithOrder> OrdersOf(Component who)
        {
            string id = IdOf(who);
            return orders.FindAll(o => o.ForPlayer && o.ownerId == id);
        }

        public int ReadyCountFor(Component who) => OrdersOf(who).FindAll(o => o.Ready).Count;

        private SmithOrder NewOrder(SmithOrderKind kind, ItemData item, float hours, Component owner)
        {
            return new SmithOrder
            {
                kind = kind,
                item = item,
                amount = 1,
                ownerId = owner != null ? IdOf(owner) : "",
                ownerName = owner != null ? PlayerIdentity.NameOf(owner.gameObject) : "",
                workTotal = hours,
                workLeft = hours,
            };
        }

        /// <summary>Les commandes des joueurs passent avant le travail de l'atelier.</summary>
        private void AddPlayerOrder(SmithOrder order, Component who, int price)
        {
            int index = orders.FindIndex(o => !o.ForPlayer);
            if (index < 0) orders.Add(order);
            else orders.Insert(index, order);
            Changed();

            MessageLog.Add($"{SmithName} prend votre commande ({order.Title}){(price > 0 ? $" : -{price} or" : "")}. {ReadyEstimate(order)}.",
                           MessageLog.Good);
            CharacterActions.Trigger(brain != null ? (Component)brain : this, ActionType.Trade, who.gameObject, order.item);
            if (brain != null) brain.OnOrderPlaced(who, order);
        }

        // ================================================================== Réparer

        /// <summary>Pourquoi cet objet ne peut pas être réparé (null = il peut l'être).</summary>
        public string RepairProblem(InventorySlot slot, Component who)
        {
            if (slot == null || slot.IsEmpty) return "Rien à réparer.";
            if (!slot.item.HasDurability) return "Cet objet ne s'use pas.";
            if (slot.durability >= slot.item.maxDurability) return "Il est comme neuf !";
            if (slot.item.isUnique && (brain == null || brain.TrustOf(who) < uniqueTrustNeeded))
                return "Une arme légendaire... Je n'ose pas y toucher. Pas encore.";
            if (OrdersOf(who).Count >= maxOrdersPerPlayer)
                return $"Tu as déjà {maxOrdersPerPlayer} commandes chez moi. Viens d'abord les chercher !";
            return null;
        }

        public int RepairPrice(InventorySlot slot, Component who)
        {
            float missing = 1f - slot.durability / (float)slot.item.maxDurability;
            float price = Mathf.Max(1, slot.item.value) * repairCostRatio * missing * Mood(who) * (slot.item.isUnique ? 3f : 1f);
            return Mathf.Max(2, Mathf.RoundToInt(price));
        }

        public bool Repair(int slotIndex, Inventory inventory)
        {
            if (!CheckOpen() || inventory == null || slotIndex < 0 || slotIndex >= inventory.Slots.Count) return false;
            InventorySlot slot = inventory.Slots[slotIndex];
            string problem = RepairProblem(slot, inventory);
            if (problem != null) return Refuse(problem);

            int price = RepairPrice(slot, inventory);
            if (!inventory.Has(currency, price))
            {
                MessageLog.Add("Pas assez d'or.", MessageLog.Warning);
                return false;
            }

            ItemData item = slot.item;
            float missing = 1f - slot.durability / (float)item.maxDurability;
            inventory.Remove(currency, price);
            InventorySlot taken = inventory.TakeSlot(slotIndex); // l'objet est confié à la forge (il est déséquipé)
            if (taken == null)
            {
                inventory.Add(currency, price);
                return false;
            }

            SmithOrder order = NewOrder(SmithOrderKind.Repair, item, Mathf.Lerp(0.25f, repairHoursMax, missing), inventory);
            order.durability = taken.durability;
            AddPlayerOrder(order, inventory, price);
            return true;
        }

        // ================================================================== Commander

        /// <summary>Prix d'un lingot de la réserve, pour un joueur qui n'en a pas assez.</summary>
        public int IngotPrice(Component who) =>
            ingotItem != null ? Mathf.Max(1, Mathf.RoundToInt(ingotItem.value * 1.5f * Mood(who))) : 0;

        /// <summary>Lingots qui manquent au joueur (la forge les fournit contre de l'or).</summary>
        public int MissingIngots(SmithRecipe recipe, Inventory inventory) =>
            Mathf.Max(0, recipe.ingots - inventory.Count(ingotItem));

        public string ForgeProblem(SmithRecipe recipe, Inventory inventory)
        {
            if (recipe == null || recipe.result == null) return "Je ne sais pas faire ça.";
            if (OrdersOf(inventory).Count >= maxOrdersPerPlayer)
                return $"Tu as déjà {maxOrdersPerPlayer} commandes chez moi. Viens d'abord les chercher !";
            int missing = MissingIngots(recipe, inventory);
            if (missing > ingots)
                return $"Il te manque {missing} lingot(s) de fer et je n'en ai que {ingots} en réserve.";
            return null;
        }

        public int ForgePrice(SmithRecipe recipe, Inventory inventory) =>
            Mathf.Max(1, Mathf.RoundToInt(recipe.fee * Mood(inventory))) + MissingIngots(recipe, inventory) * IngotPrice(inventory);

        public bool Commission(SmithRecipe recipe, Inventory inventory)
        {
            if (!CheckOpen() || inventory == null) return false;
            string problem = ForgeProblem(recipe, inventory);
            if (problem != null) return Refuse(problem);

            int price = ForgePrice(recipe, inventory);
            if (!inventory.Has(currency, price))
            {
                MessageLog.Add("Pas assez d'or.", MessageLog.Warning);
                return false;
            }

            int fromPlayer = Mathf.Min(recipe.ingots, inventory.Count(ingotItem));
            int fromSmithy = recipe.ingots - fromPlayer;
            inventory.Remove(currency, price);
            if (fromPlayer > 0) inventory.Remove(ingotItem, fromPlayer);
            ingots -= fromSmithy;

            AddPlayerOrder(NewOrder(SmithOrderKind.Forge, recipe.result, recipe.hours, inventory), inventory, price);
            return true;
        }

        // ================================================================== Fondre

        public string SmeltProblem(Inventory inventory)
        {
            if (oreItem == null || ingotItem == null) return "Je ne fonds pas de minerai ici.";
            if (inventory.Count(oreItem) < oreForOneIngot) return $"Il me faut {oreForOneIngot} {oreItem.displayName.ToLower()} pour un lingot.";
            if (WaitingSmelt(inventory) == null && OrdersOf(inventory).Count >= maxOrdersPerPlayer)
                return $"Tu as déjà {maxOrdersPerPlayer} commandes chez moi. Viens d'abord les chercher !";
            return null;
        }

        // Une fonte pas encore commencée : on y ajoute le nouveau lingot au lieu d'ouvrir une autre commande.
        private SmithOrder WaitingSmelt(Component who)
        {
            string id = IdOf(who);
            return orders.Find(o => o.kind == SmithOrderKind.Smelt && o.ownerId == id && !o.Started && !o.Ready);
        }

        public bool Smelt(Inventory inventory)
        {
            if (!CheckOpen() || inventory == null) return false;
            string problem = SmeltProblem(inventory);
            if (problem != null) return Refuse(problem);

            inventory.Remove(oreItem, oreForOneIngot);
            ore = Mathf.Min(maxOre, ore + Mathf.Max(0, oreForOneIngot - 2)); // la part de la forge

            SmithOrder waiting = WaitingSmelt(inventory);
            if (waiting != null)
            {
                waiting.amount++;
                waiting.workTotal += smeltHours;
                waiting.workLeft += smeltHours;
                Changed();
                MessageLog.Add($"{SmithName} fondra {waiting.amount} lingots pour vous. {ReadyEstimate(waiting)}.", MessageLog.Good);
                return true;
            }
            AddPlayerOrder(NewOrder(SmithOrderKind.Smelt, ingotItem, smeltHours, inventory), inventory, 0);
            return true;
        }

        // ================================================================== Racheter des matières aux joueurs

        public bool Buys(ItemData item) => item != null && (item == fuelItem || item == oreItem || item == ingotItem);

        public int StockOf(ItemData item) =>
            item == null ? 0 : item == fuelItem ? fuel : item == oreItem ? ore : item == ingotItem ? ingots : 0;

        public int MaxOf(ItemData item) =>
            item == null ? 0 : item == fuelItem ? maxFuel : item == oreItem ? maxOre : item == ingotItem ? maxIngots : 0;

        public float FillOf(ItemData item)
        {
            int max = MaxOf(item);
            return max > 0 ? Mathf.Clamp01(StockOf(item) / (float)max) : 1f;
        }

        private void AddStock(ItemData item, int amount)
        {
            if (item == fuelItem) fuel = Mathf.Min(maxFuel, fuel + amount);
            else if (item == oreItem) ore = Mathf.Min(maxOre, ore + amount);
            else if (item == ingotItem) ingots = Mathf.Min(maxIngots, ingots + amount);
        }

        /// <summary>Range des matières rapportées de voyage. Retourne la quantité vraiment rangée (la réserve a une limite).</summary>
        public int AddSupplies(ItemData item, int amount)
        {
            if (!Buys(item) || amount <= 0) return 0;
            int before = StockOf(item);
            AddStock(item, amount);
            Changed();
            return StockOf(item) - before;
        }

        /// <summary>Ce que la forge paie pour une unité : plus cher quand elle en manque.</summary>
        public int MaterialPrice(ItemData item, Component who) =>
            Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, item.value) * Mathf.Lerp(1.6f, 0.7f, FillOf(item)) *
                                          SellMood(who) * PlayerRace.Of(who).sellPrice));

        public bool SellMaterial(ItemData item, Inventory inventory)
        {
            if (!CheckOpen() || inventory == null || !Buys(item)) return false;
            if (StockOf(item) >= MaxOf(item)) return Refuse($"J'ai assez de {item.displayName.ToLower()} pour l'instant.");
            if (!inventory.Has(item, 1)) return false;

            int price = MaterialPrice(item, inventory); // calculé AVANT d'ajouter à la réserve
            inventory.Remove(item, 1);
            inventory.Add(currency, price);
            AddStock(item, 1);
            Changed();
            MessageLog.Add($"Vendu à la forge : {item.displayName} (+{price} or)", MessageLog.Good);
            CharacterActions.Trigger(brain != null ? (Component)brain : this, ActionType.Trade, inventory.gameObject, item);
            if (brain != null) brain.OnMaterialBought(inventory, item);
            return true;
        }

        // ================================================================== Récupérer une commande

        public bool Collect(SmithOrder order, Inventory inventory)
        {
            if (order == null || inventory == null || !order.Ready || order.ownerId != IdOf(inventory)) return false;
            if (!CheckOpen()) return false;

            int durability = order.kind == SmithOrderKind.Repair ? order.item.maxDurability : -1;
            int left = inventory.Add(order.item, order.amount, durability);
            if (left >= order.amount)
            {
                MessageLog.Add("Inventaire plein !", MessageLog.Bad);
                return false;
            }
            if (left > 0) WorldItem.Spawn(order.item, left, inventory.transform.position + inventory.transform.forward + Vector3.up * 0.5f);

            orders.Remove(order);
            Changed();
            MessageLog.Add($"Récupéré à la forge : {order.item.displayName}{(order.amount > 1 ? $" x{order.amount}" : "")}", MessageLog.Good);
            if (brain != null) brain.OnOrderCollected(inventory, order);
            return true;
        }

        /// <summary>« Prête vers 14h30 », « prête demain »...</summary>
        public string ReadyEstimate(SmithOrder order)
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
            float when = NPCAgent.Hour + hours + 0.25f; // + le temps de chauffer et d'aller et venir
            return brain.IsWorkTime && when < brain.WorkEnd ? $"Prête vers {NPCAgent.HourText(when)}" : "Prête demain";
        }

        // ================================================================== Le travail du forgeron

        /// <summary>La prochaine commande à travailler : d'abord celles des joueurs, puis le travail de l'atelier.</summary>
        public SmithOrder NextOrder()
        {
            foreach (var o in orders)
                if (o.ForPlayer && !o.Ready) return o;
            foreach (var o in orders)
                if (!o.ForPlayer && !o.Ready) return o;
            return null;
        }

        /// <summary>Le forgeron a travaillé tant d'heures sur cette commande.</summary>
        public void Work(SmithOrder order, float hours)
        {
            if (order == null || order.Ready || hours <= 0f) return;
            order.workLeft = Mathf.Max(0f, order.workLeft - hours);
            if (order.Ready) Finish(order);
            Changed();
        }

        private void Finish(SmithOrder order)
        {
            if (order.ForPlayer)
            {
                if (brain != null) brain.OnOrderReady(order);
                return;
            }
            // Travail de l'atelier : le lingot va dans la réserve, l'arme dans la caisse pour l'armurerie.
            orders.Remove(order);
            if (order.kind == SmithOrderKind.Smelt) ingots = Mathf.Min(maxIngots, ingots + order.amount);
            else if (order.kind == SmithOrderKind.Supply && order.item != null) crate.Add(order.item);
        }

        /// <summary>
        /// Personne n'attend : l'atelier se donne du travail. D'abord ce qui manque à l'armurerie,
        /// sinon fondre sa propre réserve de minerai. Retourne false s'il n'y a rien à faire.
        /// </summary>
        public bool PlanOwnWork()
        {
            if (orders.Exists(o => !o.ForPlayer && !o.Ready)) return true;

            SmithRecipe recipe = SupplyRecipe();
            if (recipe != null)
            {
                ingots -= recipe.ingots;
                orders.Add(NewOrder(SmithOrderKind.Supply, recipe.result, recipe.hours, null));
                Changed();
                return true;
            }
            if (ore >= 2 && ingots < maxIngots && ingotItem != null)
            {
                ore -= 2;
                orders.Add(NewOrder(SmithOrderKind.Smelt, ingotItem, smeltHours, null));
                Changed();
                return true;
            }
            return false;
        }

        /// <summary>L'objet qui manque le plus à l'armurerie (en comptant ce qui attend déjà dans la caisse).</summary>
        public SmithRecipe SupplyRecipe()
        {
            if (supplyShop == null) return null;
            SmithRecipe best = null;
            float lowest = 0.99f;
            foreach (var recipe in recipes)
            {
                if (recipe == null || recipe.result == null || ingots < recipe.ingots) continue;
                var entry = supplyShop.EntryFor(recipe.result);
                if (entry == null || entry.maxQuantity <= 0) continue;
                int waiting = crate.FindAll(i => i == recipe.result).Count;
                float fill = (entry.quantity + waiting) / (float)entry.maxQuantity;
                if (fill < lowest)
                {
                    lowest = fill;
                    best = recipe;
                }
            }
            return best;
        }

        /// <summary>La caisse contient au moins un objet qui a de la place sur l'étal de l'armurerie.</summary>
        public bool HasDelivery =>
            supplyShop != null && crate.Exists(item =>
            {
                var entry = supplyShop.EntryFor(item);
                return entry != null && entry.quantity < entry.maxQuantity;
            });

        /// <summary>Range la caisse sur l'étal de l'armurerie. Retourne la liste lisible des objets livrés.</summary>
        public string Deliver()
        {
            if (supplyShop == null) return "";
            var names = new List<string>();
            for (int i = crate.Count - 1; i >= 0; i--)
            {
                ItemData item = crate[i];
                var entry = supplyShop.EntryFor(item);
                if (entry == null || entry.quantity >= entry.maxQuantity) continue; // pas de place : il la garde
                supplyShop.Restock(item, 1);
                crate.RemoveAt(i);
                names.Add(item.displayName);
            }
            Changed();
            return string.Join(", ", names);
        }

        // ================================================================== Besoins de l'atelier

        public bool LowFuel => fuel <= Mathf.CeilToInt(maxFuel * 0.25f);
        public bool LowMetal => ore < 2 && ingots < 3;

        // ================================================================== Sauvegarde

        public void Capture(NPCSave save)
        {
            save.stock.Clear();
            if (fuelItem != null) save.stock.Add(new StockSave { itemId = fuelItem.id, quantity = fuel });
            if (oreItem != null) save.stock.Add(new StockSave { itemId = oreItem.id, quantity = ore });
            if (ingotItem != null) save.stock.Add(new StockSave { itemId = ingotItem.id, quantity = ingots });

            save.orders.Clear();
            foreach (var o in orders)
            {
                if (o.item == null) continue;
                save.orders.Add(new SmithOrderSave
                {
                    kind = (int)o.kind,
                    itemId = o.item.id,
                    amount = o.amount,
                    durability = o.durability,
                    ownerId = o.ownerId,
                    ownerName = o.ownerName,
                    workTotal = o.workTotal,
                    workLeft = o.workLeft,
                });
            }

            save.crate.Clear();
            foreach (var item in crate)
                if (item != null) save.crate.Add(new StockSave { itemId = item.id, quantity = 1 });
            save.heat = heat;
        }

        public void Restore(NPCSave save)
        {
            if (save.stock != null)
            {
                foreach (var s in save.stock)
                {
                    if (fuelItem != null && s.itemId == fuelItem.id) fuel = Mathf.Clamp(s.quantity, 0, maxFuel);
                    else if (oreItem != null && s.itemId == oreItem.id) ore = Mathf.Clamp(s.quantity, 0, maxOre);
                    else if (ingotItem != null && s.itemId == ingotItem.id) ingots = Mathf.Clamp(s.quantity, 0, maxIngots);
                }
            }

            orders.Clear();
            if (save.orders != null)
            {
                foreach (var s in save.orders)
                {
                    ItemData item = ContentRegistry.GetItem(s.itemId);
                    if (item == null) continue;
                    orders.Add(new SmithOrder
                    {
                        kind = (SmithOrderKind)s.kind,
                        item = item,
                        amount = Mathf.Max(1, s.amount),
                        durability = s.durability,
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

            heat = Mathf.Clamp01(save.heat);
            lastNow = NPCAgent.Now;
            RefreshFire(true);
            Changed();
        }
    }
}
