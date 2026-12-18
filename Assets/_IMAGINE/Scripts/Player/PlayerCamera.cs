using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Caméra orbitale à la 3e personne.
    /// Souris : tourner — Molette : zoom. La caméra se rapproche si un mur est entre elle et le joueur.
    /// (Plus tard, tu pourras la remplacer par Cinemachine, l'outil de caméra officiel d'Unity.)
    /// </summary>
    public class PlayerCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 targetOffset = new Vector3(0f, 1.6f, 0f);

        [Header("Distance")]
        public float distance = 5f;
        public float minDistance = 1.5f;
        public float maxDistance = 10f;

        [Header("Rotation")]
        public float sensitivity = 3f;
        [Tooltip("Inverser l'axe vertical de la souris (réglé dans Options > Gameplay).")]
        public bool invertY;
        public float minPitch = -30f;
        public float maxPitch = 70f;

        [Header("Collisions")]
        public float collisionRadius = 0.25f;

        private float yaw;
        private float pitch = 15f;

        private void Start()
        {
            if (target != null) yaw = target.eulerAngles.y;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (!UIState.MenuOpen)
            {
                yaw += Input.GetAxis("Mouse X") * sensitivity;
                pitch -= Input.GetAxis("Mouse Y") * sensitivity * (invertY ? -1f : 1f);
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
                distance = Mathf.Clamp(distance - Input.GetAxis("Mouse ScrollWheel") * 5f, minDistance, maxDistance);
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + targetOffset;
            Vector3 direction = rotation * Vector3.back;

            // Évite que la caméra traverse les murs / arbres.
            // DefaultRaycastLayers ignore la couche "Ignore Raycast" où se trouve le joueur.
            float finalDistance = distance;
            if (Physics.SphereCast(pivot, collisionRadius, direction, out RaycastHit hit, distance,
                                   Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                finalDistance = Mathf.Max(0.3f, hit.distance - 0.05f);
            }

            transform.SetPositionAndRotation(pivot + direction * finalDistance, rotation);
        }
    }
}
