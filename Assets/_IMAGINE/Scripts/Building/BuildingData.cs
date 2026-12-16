using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Définition d'un bâtiment constructible (ScriptableObject).
    /// Créer dans Unity : clic droit > Create > IMAGINE > Bâtiment.
    ///
    /// IMPORTANT pour le prefab : son point d'origine (pivot) doit être AU SOL,
    /// au centre de la base. Sinon le bâtiment s'enfonce ou flotte.
    /// </summary>
    [CreateAssetMenu(menuName = "IMAGINE/Bâtiment", fileName = "Batiment_")]
    public class BuildingData : ScriptableObject
    {
        [Tooltip("Identifiant unique utilisé par la sauvegarde. Ne jamais le changer après publication.")]
        public string id = "nouveau_batiment";
        public string displayName = "Nouveau bâtiment";
        [TextArea] public string description;
        public GameObject prefab;
        [Tooltip("Taille (largeur, hauteur, profondeur) pour vérifier qu'il y a la place.")]
        public Vector3 size = Vector3.one;
        public bool snapToGrid = true;
        public List<ItemAmount> cost = new List<ItemAmount>();

        public string CostText
        {
            get
            {
                var parts = new List<string>();
                foreach (var c in cost)
                    if (c.item != null) parts.Add($"{c.amount} {c.item.displayName}");
                return string.Join(", ", parts);
            }
        }
    }
}
