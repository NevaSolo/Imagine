using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    public enum CraftingStationType
    {
        None,       // fabrication à la main, n'importe où
        Workbench,  // établi
        Forge,      // forge
        Campfire    // feu de camp : cuisine (phase 4). Toujours ajouter les nouvelles valeurs À LA FIN.
    }

    /// <summary>
    /// Une recette de fabrication (ScriptableObject).
    /// Créer dans Unity : clic droit > Create > IMAGINE > Recette.
    /// </summary>
    [CreateAssetMenu(menuName = "IMAGINE/Recette", fileName = "Recette_")]
    public class RecipeData : ScriptableObject
    {
        public ItemData result;
        [Min(1)] public int resultAmount = 1;
        public List<ItemAmount> ingredients = new List<ItemAmount>();
        public CraftingStationType requiredStation = CraftingStationType.None;

        public string DisplayName => result != null ? result.displayName : name;

        public static string StationName(CraftingStationType type)
        {
            switch (type)
            {
                case CraftingStationType.Workbench: return "Établi";
                case CraftingStationType.Forge: return "Forge";
                case CraftingStationType.Campfire: return "Feu de camp";
                default: return "À la main";
            }
        }
    }
}
