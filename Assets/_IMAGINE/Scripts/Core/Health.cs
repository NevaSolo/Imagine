using System;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Points de vie réutilisables : on met ce composant sur le joueur ET sur les monstres.
    /// Les autres scripts "écoutent" ses événements (OnDied, OnDamaged...) au lieu de
    /// vérifier la vie à chaque image.
    /// </summary>
    public class Health : MonoBehaviour, IDamageable
    {
        [SerializeField] private float maxHealth = 100f;

        [Tooltip("Réduction des dégâts : 0 = aucune, 0.3 = -30 %. Modifiée par l'armure équipée.")]
        [Range(0f, 0.9f)] public float armor = 0f;

        [Tooltip("Multiplicateur des dégâts reçus (1 = normal). Utilisé par l'instinct de race (ex : Drakéide la nuit).")]
        public float damageTakenMultiplier = 1f;

        /// <summary>Réduction selon la source du coup (la garde du joueur, parée de face). Null : aucune.</summary>
        [System.NonSerialized] public System.Func<GameObject, float> incomingDamageScale;

        [Tooltip("Ne peut pas mourir : la vie ne descend jamais sous 1 (PNJ importants comme le marchand).")]
        public bool cannotDie = false;

        [Tooltip("Les joueurs ne peuvent pas le blesser (villageois, enfants, animaux du village).")]
        public bool protectedFromPlayers = false;

        public float Max => maxHealth;
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;
        public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;

        /// <summary>Appelé à chaque coup reçu : (dégâts réellement subis, attaquant).</summary>
        public event Action<float, GameObject> OnDamaged;
        /// <summary>Appelé une seule fois quand la vie tombe à 0.</summary>
        public event Action OnDied;
        /// <summary>Appelé à chaque changement de vie (utile pour l'interface).</summary>
        public event Action OnChanged;
        /// <summary>Un joueur a tenté de frapper un personnage protégé (aucun dégât) : (le joueur).</summary>
        public event Action<GameObject> OnProtectedHit;

        private float MinHealth => cannotDie ? 1f : 0f;

        private void Awake()
        {
            Current = maxHealth;
        }

        /// <summary>Change la vie maximale (utile quand on crée un monstre par code).</summary>
        public void SetMax(float value, bool refill = true)
        {
            maxHealth = Mathf.Max(1f, value);
            Current = refill ? maxHealth : Mathf.Min(Current, maxHealth);
            OnChanged?.Invoke();
        }

        public void TakeDamage(float amount, GameObject source)
        {
            if (IsDead || amount <= 0f) return;
            if (protectedFromPlayers && source != null && source.CompareTag("Player"))
            {
                OnProtectedHit?.Invoke(source);
                return;
            }

            float finalDamage = amount * Mathf.Max(0f, damageTakenMultiplier) * (1f - Mathf.Clamp01(armor));
            if (incomingDamageScale != null) finalDamage *= Mathf.Max(0f, incomingDamageScale(source)); // la garde du joueur
            Current = Mathf.Max(MinHealth, Current - finalDamage);

            OnDamaged?.Invoke(finalDamage, source);
            OnChanged?.Invoke();

            if (IsDead) OnDied?.Invoke();
        }

        /// <summary>
        /// Perte de vie "naturelle" (faim, soif...) : ignore l'armure et ne compte pas comme un coup
        /// (n'use pas l'armure, ne déclenche pas OnDamaged).
        /// </summary>
        public void Drain(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Max(MinHealth, Current - amount);
            OnChanged?.Invoke();
            if (IsDead) OnDied?.Invoke();
        }

        /// <summary>Fixe la vie directement (chargement d'une sauvegarde).</summary>
        public void SetCurrent(float value)
        {
            Current = Mathf.Clamp(value, 1f, maxHealth);
            OnChanged?.Invoke();
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            OnChanged?.Invoke();
        }

        public void ResetHealth()
        {
            Current = maxHealth;
            OnChanged?.Invoke();
        }
    }
}
