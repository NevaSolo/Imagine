using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Détecte ce qui est autour du joueur :
    ///  - l'objet interactif le plus proche (touche [E]) ;
    ///  - la ressource la plus proche (pour afficher une aide "Clic gauche : frapper").
    /// Sert aussi de "carte d'identité" du joueur : les autres scripts y trouvent
    /// son inventaire, son équipement, etc.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public float radius = 2.5f;
        public KeyCode interactKey = KeyCode.E;

        public IInteractable Current { get; private set; }
        public ResourceNode NearbyResource { get; private set; }

        public Inventory Inventory { get; private set; }
        public PlayerEquipment Equipment { get; private set; }
        public Health Health { get; private set; }

        private readonly Collider[] buffer = new Collider[32];

        private void Awake()
        {
            Inventory = GetComponent<Inventory>();
        }

        private void Start()
        {
            Equipment = GetComponent<PlayerEquipment>();
            Health = GetComponent<Health>();
        }

        private void Update()
        {
            Scan();

            if (UIState.MenuOpen || (Health != null && Health.IsDead)) return;
            if (Current != null && Input.GetKeyDown(interactKey)) Current.Interact(this);
        }

        private void Scan()
        {
            Current = null;
            NearbyResource = null;
            float bestScore = float.MaxValue, bestResourceScore = float.MaxValue;

            Vector3 origin = transform.position + Vector3.up;
            int count = Physics.OverlapSphereNonAlloc(origin, radius, buffer, ~0, QueryTriggerInteraction.Collide);

            for (int i = 0; i < count; i++)
            {
                Collider col = buffer[i];
                if (col.transform.IsChildOf(transform)) continue; // soi-même

                // Score = distance, avec une pénalité pour ce qui est derrière le joueur.
                Vector3 toTarget = col.bounds.ClosestPoint(origin) - origin;
                float score = toTarget.magnitude;
                if (Vector3.Dot(transform.forward, toTarget) < 0f) score += 1f;

                var interactable = col.GetComponentInParent<IInteractable>();
                if (interactable != null)
                {
                    if (interactable.CanInteract && score < bestScore)
                    {
                        bestScore = score;
                        Current = interactable;
                    }
                    continue;
                }

                var resource = col.GetComponentInParent<ResourceNode>();
                if (resource != null && !resource.IsDepleted && score < bestResourceScore)
                {
                    bestResourceScore = score;
                    NearbyResource = resource;
                }
            }
        }
    }
}
