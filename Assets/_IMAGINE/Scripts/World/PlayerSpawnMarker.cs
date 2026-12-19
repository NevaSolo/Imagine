using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Repère du point d'apparition du joueur, visible seulement dans la vue Scene (pas dans le jeu) :
    /// une silhouette de 1,80 m, pour voir où le joueur arrive et juger la taille du décor.
    /// Le joueur lui-même n'est créé qu'au lancement (Play).
    /// </summary>
    public class PlayerSpawnMarker : MonoBehaviour
    {
        public const float Height = 1.8f;
        private const float Radius = 0.35f;

        private void Awake()
        {
            // En jeu, la silhouette disparaît : le vrai joueur prend sa place.
            if (Application.isPlaying)
                foreach (Transform child in transform) Destroy(child.gameObject);
        }

        /// <summary>Crée la silhouette (capsule orange de 1,80 m) sous le repère, si elle n'existe pas.</summary>
        public void BuildSilhouette()
        {
            if (transform.Find("Silhouette") != null) return;
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Silhouette";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, Height * 0.5f, 0f);
            body.transform.localScale = new Vector3(Radius * 2f, Height * 0.5f, Radius * 2f);
            Object.DestroyImmediate(body.GetComponent<Collider>()); // ne gêne ni le joueur ni les clics
            var r = body.GetComponent<Renderer>();
            var shader = Shader.Find("HDRP/Lit");
            if (shader != null)
            {
                var mat = new Material(shader) { name = "Repère joueur" };
                mat.SetColor("_BaseColor", new Color(1f, 0.6f, 0.1f));
                r.sharedMaterial = mat;
            }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void OnDrawGizmos()
        {
            Vector3 p = transform.position;
            Gizmos.color = new Color(1f, 0.75f, 0.2f, 0.9f);
            // Corps et tête
            Gizmos.DrawWireCube(p + Vector3.up * 0.65f, new Vector3(Radius * 1.6f, 1.3f, Radius));
            Gizmos.DrawWireSphere(p + Vector3.up * 1.58f, 0.2f);
            Gizmos.color = new Color(1f, 0.75f, 0.2f, 0.35f);
            Gizmos.DrawCube(p + Vector3.up * 0.65f, new Vector3(Radius * 1.6f, 1.3f, Radius));
            Gizmos.DrawSphere(p + Vector3.up * 1.58f, 0.2f);
            // Direction du regard (+Z)
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(p + Vector3.up * 1.2f, p + Vector3.up * 1.2f + transform.forward * 0.8f);
            // Grand trait vertical : retrouver le repère de loin
            Gizmos.color = new Color(1f, 0.75f, 0.2f, 0.5f);
            Gizmos.DrawLine(p, p + Vector3.up * 25f);
#if UNITY_EDITOR
            UnityEditor.Handles.Label(p + Vector3.up * 2.3f, "Joueur (point d'apparition)");
#endif
        }
    }
}
