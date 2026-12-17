using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Marchand du village : vend quelques objets et rachète les ressources
    /// (la monnaie est un objet "Pièce d'or" stocké dans l'inventaire).
    /// Plus tard : un vrai marché entre joueurs (hôtel des ventes) côté serveur.
    /// </summary>
    public class Merchant : MonoBehaviour, IInteractable
    {
        [Serializable]
        public class ShopEntry
        {
            public ItemData item;
            public int price = 10;
        }

        public string merchantName = "Marchande";
        public ItemData currency;
        public List<ShopEntry> stock = new List<ShopEntry>();
        [Tooltip("Le marchand rachète à ce pourcentage de la valeur de l'objet.")]
        [Range(0f, 1f)] public float sellRatio = 0.5f;

        public string Prompt => $"Parler à {merchantName} (marché)";
        public bool CanInteract => true;

        public void Interact(PlayerInteractor player)
        {
            CharacterActions.Trigger(player, ActionType.Talk, gameObject);   // le joueur parle...
            CharacterActions.Trigger(this, ActionType.Greet, player.gameObject); // ...le marchand salue
            if (GameHUD.Instance != null) GameHUD.Instance.OpenShop(this);
        }

        public bool Buy(ShopEntry entry, Inventory inventory)
        {
            if (entry == null || entry.item == null) return false;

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

            MessageLog.Add($"Acheté : {entry.item.displayName} (-{price} or)", MessageLog.Good);
            CharacterActions.Trigger(this, ActionType.Trade, inventory.gameObject, entry.item);
            return true;
        }

        // Les objets uniques ne se vendent pas : ils sont trop précieux (et le marchand ne pourrait pas les revendre).
        public bool CanSell(ItemData item) => item != null && item != currency && item.value > 0 && !item.isUnique;

        /// <summary>Prix d'achat pour ce client (l'instinct de race change les prix : Humain moins cher, Orc plus cher).</summary>
        public int BuyPrice(ShopEntry entry, Component buyer = null) =>
            Mathf.Max(1, Mathf.RoundToInt(entry.price * PlayerRace.Of(buyer).buyPrice));

        public int SellPrice(ItemData item, Component seller = null) =>
            Mathf.Max(1, Mathf.FloorToInt(item.value * sellRatio * PlayerRace.Of(seller).sellPrice));

        public bool Sell(ItemData item, Inventory inventory)
        {
            if (!CanSell(item) || !inventory.Remove(item, 1)) return false;

            int price = SellPrice(item, inventory);
            inventory.Add(currency, price);
            MessageLog.Add($"Vendu : {item.displayName} (+{price} or)", MessageLog.Good);
            CharacterActions.Trigger(this, ActionType.Trade, inventory.gameObject, item);
            return true;
        }
    }
}
