using System;

namespace Imagine
{
    /// <summary>
    /// Un objet + une quantité. Utilisé pour les ingrédients des recettes
    /// et le coût des bâtiments. [Serializable] = visible et modifiable dans l'Inspector.
    /// </summary>
    [Serializable]
    public class ItemAmount
    {
        public ItemData item;
        public int amount = 1;

        public ItemAmount() { }

        public ItemAmount(ItemData item, int amount)
        {
            this.item = item;
            this.amount = amount;
        }
    }
}
