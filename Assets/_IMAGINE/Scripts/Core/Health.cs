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

            float finalDamage = amount * Mathf.Max(0f, damageTakenMultiplier) * (1f - Mathf.Clamp01(armor));
            Current = Mathf.Max(0f, Current - finalDamage);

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
            Current = Mathf.Max(0f, Current - amount);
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
