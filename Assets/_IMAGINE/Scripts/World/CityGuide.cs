using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Un repère de chantier (tracé des remparts, d'un quartier, emplacement d'une porte ou d'un bâtiment).
    /// Visible dans la vue Scene pour t'aider à construire ; il disparaît tout seul quand le jeu démarre.
    /// Créé par IMAGINE > 14. Poser les fondations de la Cité ; tu peux le déplacer, le supprimer, en dupliquer.
    /// </summary>
    public class CityGuide : MonoBehaviour
    {
        [Tooltip("Texte affiché au-dessus du repère dans la vue Scene (bouton Gizmos allumé).")]
        public string label = "";
        [TextArea] public string note = "";
        public Color color = Color.white;
        [Tooltip("Hauteur du texte au-dessus du repère (m).")]
        public float labelHeight = 60f;

        private void Awake()
        {
            if (Application.isPlaying) Destroy(gameObject);
        }

        private void OnDrawGizmos()
        {
            if (string.IsNullOrEmpty(label)) return;
#if UNITY_EDITOR
            var style = new GUIStyle(UnityEditor.EditorStyles.boldLabel) { fontSize = 13 };
            style.normal.textColor = color;
            UnityEditor.Handles.Label(transform.position + Vector3.up * labelHeight, label, style);
#endif
        }
    }
}
