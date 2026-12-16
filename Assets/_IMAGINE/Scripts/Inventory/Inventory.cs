using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Inventaire à cases avec piles (stacks).
    /// Utilisé par le joueur ET par les coffres (phase 4).
    /// Toute la logique (ajout, retrait, comptage) est ici ; l'interface se contente
    /// d'afficher et d'écouter l'événement OnChanged.
    /// </summary>
    public class Inventory : MonoBehaviour
    {
        [SerializeField, Min(1)] private int size = 24;
        [SerializeField] private List<InventorySlot> slots = new List<InventorySlot>();

        public int Size => size;

        public IReadOnlyList<InventorySlot> Slots
        {
            get { EnsureSize(); return slots; }
        }

        /// <summary>Déclenché à chaque modification de l'inventaire.</summary>
        public event Action OnChanged;

        private void Awake() => EnsureSize();

        private void EnsureSize()
        {
            while (slots.Count < size) slots.Add(new InventorySlot());
        }

        /// <summary>Change le nombre de cases (à faire avant le lancement, ex : sur un modèle de coffre).</summary>
        public void Resize(int newSize)
        {
            size = Mathf.Max(1, newSize);
            while (slots.Count > size) slots.RemoveAt(slots.Count - 1);
            EnsureSize();
        }

        /// <summary>
        /// Ajoute des objets. Retourne la quantité qui n'a PAS pu être ajoutée (0 = tout est rentré).
        /// durability : usure de l'objet ajouté (-1 = neuf). Ignoré pour les objets qui ne s'usent pas.
        /// </summary>
        public int Add(ItemData item, int amount, int durability = -1)
        {
            if (item == null || amount <= 0) return amount;
            EnsureSize();
            int limit = item.StackLimit;

            // 1) On complète d'abord les piles existantes du même objet (sauf objets qui s'usent).
            if (!item.HasDurability)
            {
                foreach (var slot in slots)
                {
                    if (amount <= 0) break;
                    if (slot.item == item && slot.amount < limit)
                    {
                        int added = Mathf.Min(amount, limit - slot.amount);
                        slot.amount += added;
                        amount -= added;
                    }
                }
            }

            // 2) Puis on remplit les cases vides.
            foreach (var slot in slots)
            {
                if (amount <= 0) break;
                if (slot.IsEmpty)
                {
                    int added = Mathf.Min(amount, limit);
                    slot.item = item;
                    slot.amount = added;
                    slot.durability = item.HasDurability
                        ? (durability > 0 ? Mathf.Min(durability, item.maxDurability) : item.maxDurability)
                        : 0;
                    amount -= added;
                }
            }

            OnChanged?.Invoke();
            return amount;
        }

        /// <summary>Nombre total d'un objet (toutes cases confondues).</summary>
        public int Count(ItemData item)
        {
            if (item == null) return 0;
            int total = 0;
            foreach (var slot in slots)
                if (slot.item == item) total += slot.amount;
            return total;
        }

        public bool Has(ItemData item, int amount = 1) => Count(item) >= amount;

        /// <summary>Retire des objets. Ne retire RIEN s'il n'y en a pas assez (retourne false).</summary>
        public bool Remove(ItemData item, int amount)
        {
            if (item == null || amount <= 0 || !Has(item, amount)) return false;

            // On vide en partant de la fin pour garder les premières cases remplies.
            for (int i = slots.Count - 1; i >= 0 && amount > 0; i--)
            {
                var slot = slots[i];
                if (slot.item != item) continue;

                int removed = Mathf.Min(amount, slot.amount);
                slot.amount -= removed;
                amount -= removed;
                if (slot.amount <= 0) slot.Clear();
            }

            OnChanged?.Invoke();
            return true;
        }

        /// <summary>Retire une quantité d'une case précise (ex : manger la nourriture sur laquelle on a cliqué).</summary>
        public bool RemoveFromSlot(int index, int amount)
        {
            if (!IsValid(index) || slots[index].IsEmpty || slots[index].amount < amount) return false;
            slots[index].amount -= amount;
            if (slots[index].amount <= 0) slots[index].Clear();
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>Vide une case et retourne ce qu'elle contenait (pour jeter au sol ou transférer).</summary>
        public InventorySlot TakeSlot(int index)
        {
            EnsureSize();
            if (!IsValid(index) || slots[index].IsEmpty) return null;

            var s = slots[index];
            var copy = new InventorySlot { item = s.item, amount = s.amount, durability = s.durability };
            s.Clear();
            OnChanged?.Invoke();
            return copy;
        }

        /// <summary>Remplit directement une case (utilisé par le chargement de sauvegarde).</summary>
        public void SetSlot(int index, ItemData item, int amount, int durability)
        {
            EnsureSize();
            if (!IsValid(index)) return;
            var s = slots[index];
            if (item == null || amount <= 0) { s.Clear(); }
            else
            {
                s.item = item;
                s.amount = Mathf.Min(amount, item.StackLimit);
                s.durability = item.HasDurability ? Mathf.Clamp(durability, 1, item.maxDurability) : 0;
            }
            OnChanged?.Invoke();
        }

        /// <summary>
        /// Déplace le contenu d'une case vers un autre inventaire (coffre ↔ joueur).
        /// Ce qui ne rentre pas reste dans la case d'origine.
        /// </summary>
        public void TransferSlotTo(int index, Inventory target)
        {
            if (target == null || target == this) return;
            InventorySlot taken = TakeSlot(index);
            if (taken == null) return;

            int left = target.Add(taken.item, taken.amount, taken.durability);
            if (left > 0)
            {
                SetSlot(index, taken.item, left, taken.durability);
                MessageLog.Add("Plus de place !", MessageLog.Warning);
            }
        }

        public void ClearAll()
        {
            EnsureSize();
            foreach (var s in slots) s.Clear();
            OnChanged?.Invoke();
        }

        /// <summary>Prévient l'interface qu'une case a changé (ex : usure d'un outil).</summary>
        public void NotifyChanged() => OnChanged?.Invoke();

        private bool IsValid(int index) => index >= 0 && index < slots.Count;
    }
}
