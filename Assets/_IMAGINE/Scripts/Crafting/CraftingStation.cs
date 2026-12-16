using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Station de fabrication (établi, forge...). Les recettes avancées exigent d'être à côté.
    /// [E] devant la station ouvre directement le menu de fabrication.
    /// </summary>
    public class CraftingStation : MonoBehaviour, IInteractable
    {
        public CraftingStationType type = CraftingStationType.Workbench;
        public float useRadius = 4f;

        // Liste de toutes les stations actives de la scène (pour savoir si le joueur est près d'une).
        private static readonly List<CraftingStation> all = new List<CraftingStation>();

        public string Prompt => $"Utiliser : {RecipeData.StationName(type)}";
        public bool CanInteract => true;

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        public void Interact(PlayerInteractor player)
        {
            if (GameHUD.Instance != null) GameHUD.Instance.Open(GameHUD.Panel.Crafting);
        }

        public static bool IsNear(CraftingStationType type, Vector3 position)
        {
            foreach (var station in all)
            {
                if (station.type == type &&
                    Vector3.Distance(station.transform.position, position) <= station.useRadius)
                    return true;
            }
            return false;
        }
    }
}
