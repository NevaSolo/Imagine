using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Une flèche en vol (tirée par le joueur avec un arc, voir PlayerCombat).
    ///
    /// Pas de Rigidbody : à chaque image, la flèche avance d'un petit segment et on lance un rayon
    /// le long de ce segment. Ainsi elle ne traverse jamais une cible, même très vite.
    /// Elle retombe un peu (gravité légère) : de loin, il faut viser un peu plus haut.
    ///
    /// Elle touche : quelque chose de vivant (IDamageable) → dégâts au nom du tireur.
    /// Elle rate   : elle se plante dans le décor et, une fois sur deux, on peut la ramasser.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        public float damage = 10f;
        public GameObject shooter;
        public Vector3 velocity;
        public float gravity = 4f;
        public float maxDistance = 45f;
        [Tooltip("Objet laissé au sol quand la flèche rate (la flèche elle-même). Vide = rien.")]
        public ItemData recoverItem;
        [Range(0f, 1f)] public float recoverChance = 0.5f;

        private float traveled;
        private readonly RaycastHit[] hits = new RaycastHit[8];

        /// <summary>Tire un projectile (une flèche) depuis « from ».</summary>
        public static Projectile Launch(Vector3 from, Vector3 velocity, float damage, GameObject shooter,
                                        ItemData recoverItem, float maxDistance)
        {
            var go = new GameObject("Flèche (en vol)");
            go.transform.position = from;
            go.transform.rotation = Quaternion.LookRotation(velocity);
            ModelFactory.BuildArrow(go.transform, new Color(0.85f, 0.85f, 0.8f));

            var projectile = go.AddComponent<Projectile>();
            projectile.velocity = velocity;
            projectile.damage = damage;
            projectile.shooter = shooter;
            projectile.recoverItem = recoverItem;
            projectile.maxDistance = maxDistance;
            return projectile;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 start = transform.position;
            velocity += Vector3.down * gravity * dt;
            Vector3 step = velocity * dt;
            float length = step.magnitude;
            if (length < 0.0001f) return;

            if (TryHit(start, step / length, length, out RaycastHit hit))
            {
                OnImpact(hit);
                return;
            }

            transform.position = start + step;
            transform.rotation = Quaternion.LookRotation(velocity);
            traveled += length;
            if (traveled > maxDistance + 15f) Destroy(gameObject); // perdue au loin
        }

        // Le premier obstacle sur le segment (on ignore le tireur et les zones « trigger »).
        private bool TryHit(Vector3 from, Vector3 direction, float length, out RaycastHit nearest)
        {
            nearest = default;
            int count = Physics.RaycastNonAlloc(from, direction, hits, length, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider col = hits[i].collider;
                if (col == null) continue;
                if (shooter != null && col.transform.IsChildOf(shooter.transform)) continue;
                if (hits[i].distance < best)
                {
                    best = hits[i].distance;
                    nearest = hits[i];
                }
            }
            return best < float.MaxValue;
        }

        private void OnImpact(RaycastHit hit)
        {
            var damageable = hit.collider.GetComponentInParent<IDamageable>();
            if (damageable != null && !damageable.IsDead)
            {
                damageable.TakeDamage(damage, shooter);
                Destroy(gameObject); // la flèche reste dans la bête : elle est perdue
                return;
            }

            // Ratée : plantée dans un arbre, un rocher, le sol...
            if (recoverItem != null && Random.value < recoverChance)
                WorldItem.Spawn(recoverItem, 1, hit.point + hit.normal * 0.2f + Vector3.up * 0.2f);
            Destroy(gameObject);
        }
    }
}
