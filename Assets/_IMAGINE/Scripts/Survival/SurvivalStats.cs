using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Faim, soif et endurance du joueur (phase 4).
    ///
    ///  - La faim et la soif baissent avec le temps (plus vite en courant).
    ///  - À 0 : on perd de la vie petit à petit.
    ///  - Bien nourri ET bien hydraté : la vie remonte doucement.
    ///  - L'endurance sert à courir, sauter et frapper. Vide = "épuisé" : il faut attendre
    ///    qu'elle remonte à 25 % pour recommencer.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class SurvivalStats : MonoBehaviour
    {
        [Header("Faim")]
        public float maxHunger = 100f;
        [Tooltip("Points perdus par seconde (0.08 ≈ 20 minutes pour tomber à 0).")]
        public float hungerDecay = 0.08f;

        [Header("Soif")]
        public float maxThirst = 100f;
        [Tooltip("Points perdus par seconde (0.11 ≈ 15 minutes pour tomber à 0).")]
        public float thirstDecay = 0.11f;

        [Header("Endurance")]
        public float maxStamina = 100f;
        public float staminaRegen = 20f;
        [Tooltip("Délai (s) après un effort avant que l'endurance remonte.")]
        public float staminaRegenDelay = 1f;

        [Header("Effets sur la vie")]
        [Tooltip("PV perdus par seconde quand la faim OU la soif est à 0 (doublé si les deux).")]
        public float starvationDamage = 1f;
        [Tooltip("PV regagnés par seconde quand on est bien nourri et hydraté.")]
        public float wellFedRegen = 0.5f;
        [Range(0f, 1f)] public float wellFedThreshold = 0.75f;

        // Multiplicateurs temporaires (bonus de l'auberge : voir PlayerBuffs). 1 = normal.
        [System.NonSerialized] public float hungerMultiplier = 1f;
        [System.NonSerialized] public float thirstMultiplier = 1f;
        [System.NonSerialized] public float staminaRegenMultiplier = 1f;

        public float Hunger { get; private set; }
        public float Thirst { get; private set; }
        public float Stamina { get; private set; }
        public bool IsExhausted { get; private set; }
        /// <summary>Mis à jour par PlayerMovement : courir fait perdre faim et soif plus vite.</summary>
        public bool IsSprinting { get; set; }

        private Health health;
        private float lastStaminaUse = -10f;
        private bool warnedHunger, warnedThirst;

        private void Awake()
        {
            health = GetComponent<Health>();
            Hunger = maxHunger;
            Thirst = maxThirst;
            Stamina = maxStamina;
        }

        private void Update()
        {
            if (health.IsDead) return;
            float dt = Time.deltaTime;
            float effort = IsSprinting ? 1.5f : 1f;

            Hunger = Mathf.Max(0f, Hunger - hungerDecay * hungerMultiplier * effort * dt);
            Thirst = Mathf.Max(0f, Thirst - thirstDecay * thirstMultiplier * effort * dt);

            // Conséquences sur la vie
            int starving = (Hunger <= 0f ? 1 : 0) + (Thirst <= 0f ? 1 : 0);
            if (starving > 0) health.Drain(starvationDamage * starving * dt);
            else if (Hunger >= maxHunger * wellFedThreshold && Thirst >= maxThirst * wellFedThreshold)
                health.Heal(wellFedRegen * dt);

            // Endurance
            if (Time.time - lastStaminaUse > staminaRegenDelay)
                Stamina = Mathf.Min(maxStamina, Stamina + staminaRegen * staminaRegenMultiplier * dt);
            if (IsExhausted && Stamina >= maxStamina * 0.25f) IsExhausted = false;

            Warnings();
        }

        private void Warnings()
        {
            if (!warnedHunger && Hunger < maxHunger * 0.25f)
            {
                warnedHunger = true;
                MessageLog.Add("Vous avez faim... Mangez des baies ou de la viande cuite.", MessageLog.Warning);
            }
            else if (Hunger > maxHunger * 0.3f) warnedHunger = false;

            if (!warnedThirst && Thirst < maxThirst * 0.25f)
            {
                warnedThirst = true;
                MessageLog.Add("Vous avez soif... Buvez au puits du village ou à l'étang.", MessageLog.Warning);
            }
            else if (Thirst > maxThirst * 0.3f) warnedThirst = false;
        }

        /// <summary>Effort ponctuel (sauter, frapper). Retourne false si pas assez d'endurance.</summary>
        public bool TryUseStamina(float amount)
        {
            if (IsExhausted || Stamina < amount) return false;
            Stamina -= amount;
            lastStaminaUse = Time.time;
            if (Stamina <= 0.5f) IsExhausted = true;
            return true;
        }

        /// <summary>Effort continu (courir) : à appeler chaque image. Retourne false si épuisé.</summary>
        public bool DrainStamina(float amountPerSecond)
        {
            if (IsExhausted) return false;
            Stamina = Mathf.Max(0f, Stamina - amountPerSecond * Time.deltaTime);
            lastStaminaUse = Time.time;
            if (Stamina <= 0f) IsExhausted = true;
            return true;
        }

        public void Eat(float hunger, float thirst)
        {
            Hunger = Mathf.Min(maxHunger, Hunger + hunger);
            Thirst = Mathf.Min(maxThirst, Thirst + thirst);
        }

        public bool NeedsFood => Hunger < maxHunger - 0.5f;
        public bool NeedsWater => Thirst < maxThirst - 0.5f;

        /// <summary>Après une mort : on revient avec au moins la moitié de faim/soif.</summary>
        public void RefillForRespawn()
        {
            Hunger = Mathf.Max(Hunger, maxHunger * 0.5f);
            Thirst = Mathf.Max(Thirst, maxThirst * 0.5f);
            Stamina = maxStamina;
            IsExhausted = false;
        }

        /// <summary>Utilisé par le chargement de sauvegarde.</summary>
        public void SetValues(float hunger, float thirst, float stamina)
        {
            Hunger = Mathf.Clamp(hunger, 0f, maxHunger);
            Thirst = Mathf.Clamp(thirst, 0f, maxThirst);
            Stamina = Mathf.Clamp(stamina, 0f, maxStamina);
            IsExhausted = false;
        }
    }
}
