using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Annuaire du contenu : retrouve un objet ou un bâtiment à partir de son "id" (texte).
    ///
    /// Pourquoi ? Une sauvegarde ne peut pas contenir l'objet Unity "Hache en pierre" lui-même,
    /// seulement son identifiant "hache_pierre". Au chargement, on demande à l'annuaire :
    /// « donne-moi l'objet dont l'id est hache_pierre ».
    ///
    /// ⚠️ Ne change JAMAIS l'id d'un objet déjà sorti : les anciennes sauvegardes ne le retrouveraient plus.
    /// </summary>
    public static class ContentRegistry
    {
        private static readonly Dictionary<string, ItemData> items = new Dictionary<string, ItemData>();
        private static readonly Dictionary<string, BuildingData> buildings = new Dictionary<string, BuildingData>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            items.Clear();
            buildings.Clear();
        }

        public static void Register(ItemData item)
        {
            if (item == null || string.IsNullOrEmpty(item.id)) return;
            if (items.TryGetValue(item.id, out var existing) && existing != item)
                Debug.LogWarning($"[IMAGINE] Deux objets ont le même id « {item.id} » : {existing.name} et {item.name}");
            items[item.id] = item;
        }

        public static void Register(BuildingData building)
        {
            if (building == null || string.IsNullOrEmpty(building.id)) return;
            buildings[building.id] = building;
        }

        public static ItemData GetItem(string id) =>
            !string.IsNullOrEmpty(id) && items.TryGetValue(id, out var item) ? item : null;

        public static BuildingData GetBuilding(string id) =>
            !string.IsNullOrEmpty(id) && buildings.TryGetValue(id, out var b) ? b : null;
    }
}
