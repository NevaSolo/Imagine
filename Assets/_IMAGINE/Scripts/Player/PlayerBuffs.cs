using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>Un bonus temporaire (repas de l'auberge, nuit de repos...).</summary>
    [Serializable]
    public class Buff
    {
        public string id;
        public string displayName;
        [Tooltip("Fin du bonus, en heures de jeu depuis le jour 1 (voir NPCAgent.Now).")]
        public float until;
        [Tooltip("Vie rendue par seconde.")]
        public float healthRegen;
        public float staminaRegen = 1f;   // multiplicateur
        public float hungerRate = 1f;     // multiplicateur (moins de 1 = on a faim moins vite)
        public float thirstRate = 1f;
        [Tooltip("Vision nocturne (0 à 1) : la nuit paraît plus claire.")]
        public float nightVision;
        [Tooltip("Multiplicateur de la distance à laquelle les monstres vous repèrent (moins de 1 = plus discret).")]
        public float detection = 1f;
        public float moveSpeed = 1f;      // multiplicateur (la toile d'araignée ralentit)
        [Tooltip("Un mauvais effet (poison) : affiché en rouge.")]
        public bool harmful;

        public float HoursLeft => Mathf.Max(0f, until - NPCAgent.Now);
    }

    /// <summary>
    /// Les bonus temporaires du joueur : « Bien nourri », « Reposé », plats du jour de l'auberge,
    /// remèdes de l'herboriste... et un mauvais effet : le POISON (morsure des loups des rochers).
    /// Ils durent un certain nombre d'heures de JEU et sont enregistrés avec la partie.
    ///
    /// Le poison fait perdre de la vie, mais ne tue pas : il s'arrête à PoisonFloor points.
    /// L'antidote le guérit (et protège quelques heures) ; l'herboriste aussi.
    ///
    /// Pour ajouter un bonus : ajoute un cas dans Create().
    /// </summary>
    public class PlayerBuffs : MonoBehaviour
    {
        private readonly List<Buff> active = new List<Buff>();
        private Health health;
        private SurvivalStats survival;

        public IReadOnlyList<Buff> Active => active;

        /// <summary>Le catalogue des bonus (id → effets).</summary>
        public static Buff Create(string id)
        {
            switch (id)
            {
                case "bien_nourri": return new Buff { id = id, displayName = "Bien nourri", healthRegen = 0.25f };
                case "repose": return new Buff { id = id, displayName = "Reposé", staminaRegen = 1.3f };
                case "ragout": return new Buff { id = id, displayName = "Ragoût du chasseur", healthRegen = 0.5f };
                case "soupe": return new Buff { id = id, displayName = "Soupe aux herbes", hungerRate = 0.7f, thirstRate = 0.8f };
                case "pain_miel": return new Buff { id = id, displayName = "Pain chaud au miel", staminaRegen = 1.5f };
                case "omelette": return new Buff { id = id, displayName = "Omelette fermière", healthRegen = 0.3f, staminaRegen = 1.2f };
                // Remèdes de l'herboriste
                case "vigueur": return new Buff { id = id, displayName = "Vigueur", staminaRegen = 1.5f };
                case "onguent": return new Buff { id = id, displayName = "Onguent", healthRegen = 0.4f };
                case "antidote": return new Buff { id = id, displayName = "Protégé du poison" };
                case "elixir_nuit": return new Buff { id = id, displayName = "Élixir de nuit", nightVision = 0.8f, detection = 0.5f };
                // Mauvais effets
                case "poison": return new Buff { id = id, displayName = "Empoisonné", healthRegen = -0.6f, harmful = true };
                case "toile": return new Buff { id = id, displayName = "Englué", moveSpeed = 0.45f, harmful = true };
                default: return null;
            }
        }

        public static PlayerBuffs Of(Component who) => who != null ? who.GetComponentInParent<PlayerBuffs>() : null;

        private void Awake()
        {
            health = GetComponent<Health>();
            survival = GetComponent<SurvivalStats>();
        }

        /// <summary>Donne (ou prolonge) un bonus pour tant d'heures de jeu.</summary>
        public void Add(string id, float hours)
        {
            Buff buff = Create(id);
            if (buff == null) return;
            buff.until = NPCAgent.Now + hours;
            active.RemoveAll(b => b.id == id); // le même bonus ne se cumule pas : il repart à zéro
            active.Add(buff);
            Apply();
        }

        public bool Has(string id) => active.Exists(b => b.id == id);

        /// <summary>Le poison s'arrête à ce nombre de points de vie : il affaiblit, il ne tue pas.</summary>
        public const float PoisonFloor = 10f;

        public bool IsPoisoned => Has("poison");

        /// <summary>Vision nocturne donnée par les bonus (l'élixir de nuit). Lue par PlayerRace.</summary>
        public float NightVision
        {
            get
            {
                float best = 0f;
                foreach (var b in active) best = Mathf.Max(best, b.nightVision);
                return best;
            }
        }

        /// <summary>Distance de repérage des monstres (1 = normale). Lue par MonsterAI.</summary>
        public float DetectionMultiplier
        {
            get
            {
                float m = 1f;
                foreach (var b in active) m *= b.detection;
                return m;
            }
        }

        /// <summary>Vitesse de marche (1 = normale). Lue par PlayerMovement.</summary>
        public float SpeedMultiplier
        {
            get
            {
                float m = 1f;
                foreach (var b in active) m *= b.moveSpeed;
                return m;
            }
        }

        /// <summary>Empoisonne le joueur (sauf s'il a pris un antidote). Retourne true s'il l'est.</summary>
        public bool Poison(float hours)
        {
            if (Has("antidote")) return false;
            bool already = IsPoisoned;
            Add("poison", hours);
            if (!already) MessageLog.Add("Vous êtes empoisonné ! Un antidote, ou l'herboriste, vous guérira.", MessageLog.Bad);
            return true;
        }

        /// <summary>Retire un bonus (ou le poison). Retourne true s'il était actif.</summary>
        public bool Remove(string id)
        {
            if (active.RemoveAll(b => b.id == id) == 0) return false;
            Apply();
            return true;
        }

        private void Update()
        {
            if (active.Count == 0) return;
            float now = NPCAgent.Now;
            if (active.RemoveAll(b => b.until <= now) > 0) Apply();

            if (health == null || health.IsDead) return;
            float regen = 0f;
            foreach (var b in active) regen += b.healthRegen;
            if (regen > 0f && health.Current < health.Max) health.Heal(regen * Time.deltaTime);
            // Le poison ronge la vie, sans jamais tuer.
            else if (regen < 0f && health.Current > PoisonFloor)
                health.Drain(Mathf.Min(-regen * Time.deltaTime, health.Current - PoisonFloor));
        }

        // Les bonus se multiplient entre eux (repas + repos = encore mieux).
        private void Apply()
        {
            if (survival == null) return;
            float stamina = 1f, hunger = 1f, thirst = 1f;
            foreach (var b in active)
            {
                stamina *= b.staminaRegen;
                hunger *= b.hungerRate;
                thirst *= b.thirstRate;
            }
            survival.staminaRegenMultiplier = stamina;
            survival.hungerMultiplier = hunger;
            survival.thirstMultiplier = thirst;
        }

        // ------------------------------------------------------------------ Sauvegarde

        public void Capture(List<BuffSave> into)
        {
            into.Clear();
            foreach (var b in active) into.Add(new BuffSave { id = b.id, until = b.until });
        }

        public void Restore(List<BuffSave> saved)
        {
            active.Clear();
            if (saved != null)
            {
                foreach (var s in saved)
                {
                    Buff buff = Create(s.id);
                    if (buff == null) continue;
                    buff.until = s.until;
                    active.Add(buff);
                }
            }
            Apply();
        }
    }
}
