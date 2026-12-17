using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// La race du joueur et son INSTINCT.
    ///
    /// Deux façons d'appliquer l'instinct :
    ///   1) les valeurs "de base" (PV max, vitesse, saut, endurance, faim, soif) sont modifiées
    ///      une fois, dans Apply() ;
    ///   2) les autres systèmes DEMANDENT le bonus au moment où ils en ont besoin :
    ///      PlayerRace.Of(joueur).woodYield (récolte), .buyPrice (marché), .monsterDetection (monstres)...
    ///
    /// Sans race (ou sans ce composant), tout reste "normal" (RaceInstinct.Neutral).
    /// </summary>
    public class PlayerRace : MonoBehaviour
    {
        [Tooltip("Lu au lancement par le générateur de scène, ou choisi à l'écran de création.")]
        [SerializeField] private RaceData race;

        public RaceData Race => race;
        public RaceInstinct Instinct => race != null && race.instinct != null ? race.instinct : RaceInstinct.Neutral;

        // Valeurs de base, retenues avant la première modification (pour pouvoir changer de race sans cumuler).
        private bool baseCaptured;
        private float baseMaxHealth, baseWalk, baseSprint, baseJump, baseSprintCost;
        private float baseMaxStamina, baseStaminaRegen, baseHungerDecay, baseThirstDecay;

        private Health health;

        /// <summary>L'instinct de l'objet donné (ou de son parent), ou l'instinct neutre.</summary>
        public static RaceInstinct Of(Component who)
        {
            if (who == null) return RaceInstinct.Neutral;
            var r = who.GetComponentInParent<PlayerRace>();
            return r != null ? r.Instinct : RaceInstinct.Neutral;
        }

        public static RaceInstinct Of(GameObject who) => who != null ? Of(who.transform) : RaceInstinct.Neutral;

        /// <summary>Donne une race au joueur et applique son instinct.</summary>
        public void Apply(RaceData newRace)
        {
            race = newRace;
            RaceInstinct i = Instinct;

            health = GetComponent<Health>();
            var survival = GetComponent<SurvivalStats>();
            var movement = GetComponent<PlayerMovement>();
            CaptureBase(survival, movement);

            if (health != null)
            {
                bool wasFull = health.Current >= health.Max - 0.01f;
                health.SetMax(baseMaxHealth * i.maxHealth, wasFull);
            }

            if (survival != null)
            {
                survival.maxStamina = baseMaxStamina * i.maxStamina;
                survival.staminaRegen = baseStaminaRegen * i.staminaRegen;
                survival.hungerDecay = baseHungerDecay * i.hungerRate;
                survival.thirstDecay = baseThirstDecay * i.thirstRate;
                survival.SetValues(survival.Hunger, survival.Thirst, Mathf.Min(survival.Stamina, survival.maxStamina));
            }

            if (movement != null)
            {
                movement.walkSpeed = baseWalk * i.moveSpeed;
                movement.sprintSpeed = baseSprint * i.moveSpeed;
                movement.jumpHeight = baseJump * i.jumpHeight;
                movement.sprintStaminaPerSecond = baseSprintCost * i.sprintCost;
            }

            // Armure naturelle : additionnée à celle de l'armure portée.
            var equipment = GetComponent<PlayerEquipment>();
            if (equipment != null) equipment.RefreshStats();
        }

        private void CaptureBase(SurvivalStats survival, PlayerMovement movement)
        {
            if (baseCaptured) return;
            baseCaptured = true;
            baseMaxHealth = health != null ? health.Max : 100f;
            if (survival != null)
            {
                baseMaxStamina = survival.maxStamina;
                baseStaminaRegen = survival.staminaRegen;
                baseHungerDecay = survival.hungerDecay;
                baseThirstDecay = survival.thirstDecay;
            }
            if (movement != null)
            {
                baseWalk = movement.walkSpeed;
                baseSprint = movement.sprintSpeed;
                baseJump = movement.jumpHeight;
                baseSprintCost = movement.sprintStaminaPerSecond;
            }
        }

        private void Update()
        {
            RaceInstinct i = Instinct;
            float night = DayNightCycle.NightFactor;

            // Dégâts reçus la nuit (Drakéide : moins).
            if (health == null) health = GetComponent<Health>();
            if (health != null) health.damageTakenMultiplier = Mathf.Lerp(1f, i.nightDamageTaken, night);

            // Vision nocturne : la nuit paraît plus claire (exposition de la caméra).
            // (L'élixir de nuit de l'herboriste fait mieux, le temps qu'il dure.)
            var buffs = PlayerBuffs.Of(this);
            DayNightCycle.NightVision = Mathf.Max(i.nightVision, buffs != null ? buffs.NightVision : 0f);
        }
    }
}
