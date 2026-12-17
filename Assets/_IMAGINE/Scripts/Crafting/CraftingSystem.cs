using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Fabrication d'objets à partir de recettes. Se place sur le joueur.
    /// Vérifie : 1) les ingrédients dans l'inventaire  2) la proximité de la bonne station.
    /// </summary>
    [RequireComponent(typeof(Inventory))]
    public class CraftingSystem : MonoBehaviour
    {
        public List<RecipeData> knownRecipes = new List<RecipeData>();

        private Inventory inventory;

        private void Awake()
        {
            inventory = GetComponent<Inventory>();
        }

        public bool HasStation(RecipeData recipe) =>
            recipe.requiredStation == CraftingStationType.None ||
            CraftingStation.IsNear(recipe.requiredStation, transform.position);

        public bool HasIngredients(RecipeData recipe)
        {
            foreach (var ingredient in recipe.ingredients)
                if (!inventory.Has(ingredient.item, ingredient.amount)) return false;
            return true;
        }

        public bool CanCraft(RecipeData recipe) => recipe != null && HasStation(recipe) && HasIngredients(recipe);

        public int CountOwned(ItemData item) => inventory.Count(item);

        public bool Craft(RecipeData recipe)
        {
            if (recipe == null) return false;

            if (!HasStation(recipe))
            {
                MessageLog.Add($"Il faut être près d'un(e) {RecipeData.StationName(recipe.requiredStation)}.", MessageLog.Warning);
                return false;
            }
            if (!HasIngredients(recipe))
            {
                MessageLog.Add("Ingrédients insuffisants.", MessageLog.Warning);
                return false;
            }

            foreach (var ingredient in recipe.ingredients)
                inventory.Remove(ingredient.item, ingredient.amount);

            int left = inventory.Add(recipe.result, recipe.resultAmount);
            if (left > 0)
            {
                // Inventaire plein : l'objet tombe au sol plutôt que d'être perdu.
                WorldItem.Spawn(recipe.result, left, transform.position + transform.forward + Vector3.up * 0.3f);
                MessageLog.Add("Inventaire plein : l'objet est posé au sol.", MessageLog.Warning);
            }

            MessageLog.Add($"Fabriqué : {recipe.DisplayName} x{recipe.resultAmount}", MessageLog.Good);
            CharacterActions.Trigger(this, CraftAnimation(recipe.requiredStation), null, recipe.result);
            return true;
        }

        /// <summary>Le geste dépend de l'endroit : à la main, à l'établi, à la forge ou au feu de camp.</summary>
        public static ActionType CraftAnimation(CraftingStationType station)
        {
            switch (station)
            {
                case CraftingStationType.Workbench: return ActionType.CraftWorkbench;
                case CraftingStationType.Forge: return ActionType.Smith;
                case CraftingStationType.Campfire: return ActionType.Cook;
                default: return ActionType.Craft;
            }
        }
    }
}
