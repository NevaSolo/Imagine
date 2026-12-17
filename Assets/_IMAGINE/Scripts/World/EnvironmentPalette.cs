using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Liste des éléments de décor « réalistes » (terrain, arbres) utilisés par la scène de test.
    /// Le fichier est dans Assets/_IMAGINE/Resources/EnvironmentPalette.asset et pointe vers le pack
    /// Book of the Dead (Asset Store). Si le pack n'est pas importé, les références sont vides et
    /// la scène retombe sur les formes simples : le jeu marche dans les deux cas.
    /// (Menu IMAGINE > 4. Relier le décor Book of the Dead pour le (re)remplir.)
    /// </summary>
    [CreateAssetMenu(menuName = "IMAGINE/Palette de décor", fileName = "EnvironmentPalette")]
    public class EnvironmentPalette : ScriptableObject
    {
        public const string ResourcePath = "EnvironmentPalette";

        [Header("Terrain (textures peintes)")]
        public TerrainLayer grass;
        public TerrainLayer driedGrass;
        public TerrainLayer forestFloor;
        public TerrainLayer stones;
        [Tooltip("Taille (m) d'une répétition de texture : plus grand = moins de motif répété.")]
        public float tileSize = 4f;

        [Header("Arbres")]
        [Tooltip("Arbres récoltables de la forêt (taille moyenne).")]
        public GameObject[] harvestTrees;
        [Tooltip("Grands arbres décoratifs autour du monde (non récoltables).")]
        public GameObject[] backdropTrees;

        public bool HasTerrain => grass != null && driedGrass != null && forestFloor != null && stones != null;
        public bool HasTrees => harvestTrees != null && System.Array.Exists(harvestTrees, t => t != null);

        public static EnvironmentPalette Load() => Resources.Load<EnvironmentPalette>(ResourcePath);

        public GameObject RandomHarvestTree() => RandomFrom(harvestTrees);
        public GameObject RandomBackdropTree() => RandomFrom(backdropTrees) ?? RandomHarvestTree();

        private static GameObject RandomFrom(GameObject[] list)
        {
            if (list == null || list.Length == 0) return null;
            for (int tries = 0; tries < 8; tries++)
            {
                var pick = list[Random.Range(0, list.Length)];
                if (pick != null) return pick;
            }
            return System.Array.Find(list, t => t != null);
        }

        /// <summary>
        /// Place un modèle (prefab) pour que le bas de son tronc soit pile sur "parent".
        /// Les prefabs Book of the Dead ne sont pas centrés sur leur origine : on mesure et on décale.
        /// </summary>
        public static GameObject PlaceModel(GameObject prefab, Transform parent)
        {
            var model = Instantiate(prefab, parent);
            model.name = prefab.name;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            // Le niveau de détail 0 (le plus précis) donne la forme réelle de l'arbre.
            Renderer[] renderers = null;
            var lod = model.GetComponentInChildren<LODGroup>();
            if (lod != null && lod.lodCount > 0) renderers = lod.GetLODs()[0].renderers;
            if (renderers == null || renderers.Length == 0) renderers = model.GetComponentsInChildren<Renderer>();

            bool found = false;
            Bounds bounds = default;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                if (!found) { bounds = r.bounds; found = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (found)
            {
                // Le tronc : la collision en capsule si le prefab en a une, sinon le centre du modèle.
                Vector3 trunk = bounds.center;
                var capsule = model.GetComponentInChildren<CapsuleCollider>();
                if (capsule != null) trunk = capsule.bounds.center;
                Vector3 baseCenter = new Vector3(trunk.x, bounds.min.y, trunk.z);
                model.transform.position += parent.position - baseCenter;
            }
            return model;
        }
    }
}
