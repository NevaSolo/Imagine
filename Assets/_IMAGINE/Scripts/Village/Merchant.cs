using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// L'étal du marchand : vend des objets et rachète les ressources
    /// (la monnaie est un objet "Pièce d'or" stocké dans l'inventaire).
    ///
    /// Stock réel : chaque article a une quantité. Quand il n'en reste plus → « Rupture de stock ».
    /// Le prix suit le stock : rare = plus cher, abondant = moins cher.
    /// Les ressources vendues par les joueurs remplissent le stock (s'il vend cet article).
    ///
    /// Le marchand lui-même (sa journée, ses voyages, ses humeurs) est dans MerchantBrain.
    /// Sans MerchantBrain, l'étal reste toujours ouvert (comme avant).
    /// Plus tard : un vrai marché entre joueurs (hôtel des ventes) côté serveur.
    /// </summary>
    public class Merchant : MonoBehaviour, IInteractable
    {
        [Serializable]
        public class ShopEntry
        {
            public ItemData item;
            [Tooltip("Prix de base, quand le stock est normal.")]
            public int price = 10;
            [Tooltip("Quantité disponible en ce moment.")]
            public int quantity = 5;
            [Tooltip("Quantité quand l'étal est plein (après un réapprovisionnement).")]
            public int maxQuantity = 8;

            public bool InStock => quantity > 0;
            public float Fill => maxQuantity > 0 ? Mathf.Clamp01(quantity / (float)maxQuantity) : 1f;
        }

        public string merchantName = "Marchande";
        public ItemData currency;
        public List<ShopEntry> stock = new List<ShopEntry>();
        [Tooltip("Le marchand rachète à ce pourcentage de la valeur de l'objet.")]
        [Range(0f, 1f)] public float sellRatio = 0.5f;

        [Header("Prix selon le stock")]
        [Tooltip("Multiplicateur du prix quand il ne reste presque rien.")]
        public float scarcePriceFactor = 1.4f;
        [Tooltip("Multiplicateur du prix quand l'étal est plein.")]
        public float fullPriceFactor = 0.9f;

        /// <summary>Le marchand (PNJ) qui tient cet étal. Null = étal toujours ouvert.</summary>
        [NonSerialized] public MerchantBrain brain;

        /// <summary>Appelé quand une quantité change (achat, vente, arrivage).</summary>
        public event Action OnStockChanged;

        public bool IsOpen => brain == null || brain.StallOpen;
        public string ClosedReason => brain != null ? brain.ClosedReason : "";

        public string Prompt => IsOpen ? $"Parler à {merchantName} (marché)" : $"Marché fermé — {ClosedReason}";
        public bool CanInteract => true;

        // ------------------------------------------------------------------ Stock

        public ShopEntry EntryFor(ItemData item) => item == null ? null : stock.Find(e => e.item == item);

        /// <summary>Remplissage global de l'étal (0 = vide, 1 = plein).</summary>
        public float StockRatio
        {
            get
            {
                int quantity = 0, max = 0;
                foreach (var e in stock)
                {
                    if (e.item == null) continue;
                    quantity += Mathf.Min(e.quantity, e.maxQuantity);
                    max += e.maxQuantity;
                }
                return max > 0 ? quantity / (float)max : 1f;
            }
        }

        /// <summary>Nombre d'articles en rupture de stock.</summary>
        public int EmptyCount => stock.FindAll(e => e.item != null && e.quantity <= 0).Count;

        /// <summary>Ajoute de la marchandise (retour de voyage). Ne dépasse pas la quantité max.</summary>
        public void Restock(ItemData item, int amount)
        {
            var entry = EntryFor(item);
            if (entry == null || amount <= 0) return;
            entry.quantity = Mathf.Min(entry.maxQuantity, entry.quantity + amount);
            OnStockChanged?.Invoke();
        }

        // ------------------------------------------------------------------ Interaction

        public void Interact(PlayerInteractor player)
        {
            if (!IsOpen)
            {
                MessageLog.Add($"Marché fermé : {ClosedReason}.", MessageLog.Warning);
                return;
            }
            CharacterActions.Trigger(player, ActionType.Talk, gameObject);   // le joueur parle...
            Component face = brain != null ? (Component)brain : this;
            CharacterActions.Trigger(face, ActionType.Greet, player.gameObject); // ...le marchand salue
            if (GameHUD.Instance != null) GameHUD.Instance.OpenShop(this);
        }

        // ------------------------------------------------------------------ Prix

        /// <summary>
        /// Prix d'achat pour ce client : prix de base × stock (rare = cher) × instinct de race
        /// (Humain moins cher, Orc plus cher) × humeur du marchand (avare, confiance...).
        /// </summary>
        public int BuyPrice(ShopEntry entry, Component buyer = null)
        {
            float scarcity = Mathf.Lerp(scarcePriceFactor, fullPriceFactor, entry.Fill);
            float mood = brain != null ? brain.PriceFactorFor(buyer) : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(entry.price * scarcity * PlayerRace.Of(buyer).buyPrice * mood));
        }

        // Les objets uniques ne se vendent pas : ils sont trop précieux (et le marchand ne pourrait pas les revendre).
        public bool CanSell(ItemData item) => item != null && item != currency && item.value > 0 && !item.isUnique;

        public int SellPrice(ItemData item, Component seller = null)
        {
            // Il rachète moins cher ce dont il a déjà plein.
            var entry = EntryFor(item);
            float abundance = entry != null && entry.quantity >= entry.maxQuantity ? 0.6f : 1f;
            float mood = brain != null ? brain.SellFactorFor(seller) : 1f;
            return Mathf.Max(1, Mathf.FloorToInt(item.value * sellRatio * PlayerRace.Of(seller).sellPrice * abundance * mood));
        }

        // ------------------------------------------------------------------ Achat / vente

        public bool Buy(ShopEntry entry, Inventory inventory)
        {
            if (entry == null || entry.item == null) return false;
            if (!IsOpen)
            {
                MessageLog.Add($"Marché fermé : {ClosedReason}.", MessageLog.Warning);
                return false;
            }
            if (!entry.InStock)
            {
                MessageLog.Add($"Rupture de stock : {entry.item.displayName}.", MessageLog.Warning);
                if (brain != null) brain.OnStockOut(entry.item);
                return false;
            }

            int price = BuyPrice(entry, inventory);
            if (!inventory.Has(currency, price))
            {
                MessageLog.Add("Pas assez d'or.", MessageLog.Warning);
                return false;
            }

            inventory.Remove(currency, price);
            if (inventory.Add(entry.item, 1) > 0)
            {
                inventory.Add(currency, price); // remboursement
                MessageLog.Add("Inventaire plein !", MessageLog.Bad);
                return false;
            }

            entry.quantity--;
            OnStockChanged?.Invoke();
            MessageLog.Add($"Acheté : {entry.item.displayName} (-{price} or)", MessageLog.Good);
            CharacterActions.Trigger(brain != null ? (Component)brain : this, ActionType.Trade, inventory.gameObject, entry.item);
            if (brain != null) brain.OnPlayerTrade(inventory, entry.item, true);
            return true;
        }

        public bool Sell(ItemData item, Inventory inventory)
        {
            if (!IsOpen)
            {
                MessageLog.Add($"Marché fermé : {ClosedReason}.", MessageLog.Warning);
                return false;
            }
            if (!CanSell(item)) return false;

            int price = SellPrice(item, inventory); // calculé AVANT d'ajouter l'objet au stock
            if (!inventory.Remove(item, 1)) return false;
            inventory.Add(currency, price);

            // Si c'est un article de l'étal, il le remet en vente (dans la limite de la place).
            var entry = EntryFor(item);
            if (entry != null && entry.quantity < entry.maxQuantity)
            {
                entry.quantity++;
                OnStockChanged?.Invoke();
            }

            MessageLog.Add($"Vendu : {item.displayName} (+{price} or)", MessageLog.Good);
            CharacterActions.Trigger(brain != null ? (Component)brain : this, ActionType.Trade, inventory.gameObject, item);
            if (brain != null) brain.OnPlayerTrade(inventory, item, false);
            return true;
        }

        // ------------------------------------------------------------------ Sauvegarde

        public void CaptureStock(List<StockSave> into)
        {
            into.Clear();
            foreach (var e in stock)
                if (e.item != null) into.Add(new StockSave { itemId = e.item.id, quantity = e.quantity });
        }

        public void RestoreStock(List<StockSave> saved)
        {
            if (saved == null) return;
            foreach (var s in saved)
            {
                var entry = stock.Find(e => e.item != null && e.item.id == s.itemId);
                if (entry != null) entry.quantity = Mathf.Clamp(s.quantity, 0, entry.maxQuantity);
            }
            OnStockChanged?.Invoke();
        }
    }
}
