using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Le centre d'une région du monde (Cité d'IMAGINE, Forêt d'Émeraude, Royaume Glacial...).
    /// Dans la vue Scene : une grande colonne de couleur visible de loin, et le nom de la région (bouton Gizmos allumé).
    /// En jeu : la colonne disparaît, et la région apparaît sur la carte du monde (M) et la mini-carte.
    /// Créé par IMAGINE > 11. Construire le monde d'après la carte ; on peut en ajouter, les déplacer ou les renommer.
    /// </summary>
    public class RegionMarker : MonoBehaviour
    {
        public string regionName = "Nouvelle région";
        [Tooltip("Niveaux conseillés ou rôle, affiché sous le nom (ex. « Niv. 10-30 »).")]
        public string level = "";
        public UI.WorldMap.Kind kind = UI.WorldMap.Kind.Place;

        private void Awake()
        {
            if (Application.isPlaying)
                foreach (Transform child in transform) Destroy(child.gameObject);
        }

        public static Color ColorOf(UI.WorldMap.Kind kind)
        {
            Color c = UI.WorldMap.ColorOf(kind);
            return new Color(c.r, c.g, c.b, 1f);
        }

        /// <summary>La colonne visible de loin dans la vue Scene (16 m de large, 600 m de haut).</summary>
        public void BuildPillar()
        {
            Transform old = transform.Find("Colonne");
            if (old != null) DestroyImmediate(old.gameObject);
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "Colonne";
            pillar.transform.SetParent(transform, false);
            pillar.transform.localPosition = new Vector3(0f, 300f, 0f);
            pillar.transform.localScale = new Vector3(16f, 300f, 16f);
            DestroyImmediate(pillar.GetComponent<Collider>());
            var r = pillar.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var shader = Shader.Find("HDRP/Unlit");
            if (shader != null)
            {
                var mat = new Material(shader) { name = "Repère " + regionName };
                mat.SetColor("_UnlitColor", ColorOf(kind));
                r.sharedMaterial = mat;
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = ColorOf(kind);
            Gizmos.DrawWireSphere(transform.position, 80f);
#if UNITY_EDITOR
            UnityEditor.Handles.Label(transform.position + Vector3.up * 620f,
                                      regionName + (string.IsNullOrEmpty(level) ? "" : "\n" + level));
#endif
        }
    }
}
