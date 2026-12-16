using System;
using UnityEngine;

namespace Imagine
{
    /// <summary>Une case de l'inventaire : un objet, sa quantité et son usure (ou vide).</summary>
    [Serializable]
    public class InventorySlot
    {
        public ItemData item;
        public int amount;
        [Tooltip("Usure restante (uniquement pour les objets qui s'usent).")]
        public int durability;

        public bool IsEmpty => item == null || amount <= 0;

        public void Clear()
        {
            item = null;
            amount = 0;
            durability = 0;
        }
    }
}
