using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Animation "procédurale" d'un personnage fait de formes simples : pas d'Animator ni de clips,
    /// on calcule chaque image l'angle des bras, des jambes et du buste.
    ///
    ///   - marche / course : les jambes et les bras se balancent selon la vitesse ;
    ///   - saut : jambes repliées ;
    ///   - attaque : coup de hache/épée (objet en main) ou coup de poing (mains nues) ;
    ///   - coup reçu : petit recul ; épuisé : dos voûté ; mort : tombe en arrière.
    ///
    /// À placer sur le modèle (enfant du joueur ou d'un PNJ). Il lit les composants du parent
    /// (Health, PlayerCombat, PlayerEquipment...) s'ils existent : un PNJ sans combat marche aussi.
    ///
    /// Plus tard, avec un vrai personnage (Mixamo...), on remplacera ce script par un Animator
    /// piloté par les mêmes informations (vitesse, au sol, attaque, mort).
    /// </summary>
    [RequireComponent(typeof(HumanoidRig))]
    public class HumanoidAnimator : MonoBehaviour
    {
        [Header("Marche")]
        [Tooltip("Distance parcourue (m) pendant un cycle complet (deux pas).")]
        public float strideLength = 1.5f;
        public float maxLegAngle = 45f;
        [Tooltip("Vitesse (m/s) à laquelle les jambes atteignent leur amplitude maximale.")]
        public float fullStrideSpeed = 6.5f;

        [Header("Attaque")]
        public float attackDuration = 0.32f;
        [Tooltip("Angle du bras droit au repos quand il tient un objet.")]
        public float holdArmAngle = -40f;
        [Tooltip("Modèle animé par des clips : de combien le bras qui tient un objet se lève vers l'avant (par-dessus le clip).")]
        public float holdOverlayAngle = -25f;

        private HumanoidRig rig;
        private Transform owner;
        private Health health;
        private PlayerCombat combat;
        private PlayerEquipment equipment;
        private CharacterController controller;
        private SurvivalStats survival;

        private Vector3 lastPosition, bodyBasePosition;
        private float speed, phase, flinch, death, airBlend;

        private void Start()
        {
            rig = GetComponent<HumanoidRig>();
            owner = transform.parent != null ? transform.parent : transform;

            health = owner.GetComponent<Health>();
            combat = owner.GetComponent<PlayerCombat>();
            equipment = owner.GetComponent<PlayerEquipment>();
            controller = owner.GetComponent<CharacterController>();
            survival = owner.GetComponent<SurvivalStats>();
            if (health != null) health.OnDamaged += OnDamaged;

            lastPosition = owner.position;
            if (rig.body != null && !rig.animated) bodyBasePosition = rig.body.localPosition;
        }

        private void OnDestroy()
        {
            if (health != null) health.OnDamaged -= OnDamaged;
        }

        private void OnDamaged(float amount, GameObject source) => flinch = 1f;

        // LateUpdate : après les déplacements de l'image (PlayerMovement, MonsterAI...).
        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || rig == null) return;
            if (rig.animated) { Overlay(); return; }

            // 1) Vitesse au sol, mesurée d'après le déplacement réel (marche pour tout le monde).
            Vector3 delta = owner.position - lastPosition;
            delta.y = 0f;
            lastPosition = owner.position;
            float instant = delta.magnitude / dt;
            if (instant > 25f) instant = 0f; // téléportation (réapparition, chargement)
            speed = Mathf.Lerp(speed, instant, 1f - Mathf.Exp(-12f * dt));

            phase = Mathf.Repeat(phase + speed / strideLength * 2f * Mathf.PI * dt, 2f * Mathf.PI);
            float move = Mathf.Clamp01(speed / fullStrideSpeed);
            float swing = Mathf.Sin(phase) * maxLegAngle * move;

            // 2) États
            bool dead = health != null && health.IsDead;
            death = Mathf.MoveTowards(death, dead ? 1f : 0f, dt * (dead ? 2.5f : 4f));
            bool airborne = !dead && controller != null && controller.enabled && !controller.isGrounded;
            airBlend = Mathf.MoveTowards(airBlend, airborne ? 1f : 0f, dt * 6f);
            flinch = Mathf.MoveTowards(flinch, 0f, dt * 5f);
            bool tired = survival != null && survival.IsExhausted;
            float alive = 1f - death;

            // 3) Jambes (repliées en l'air)
            float legL = Mathf.Lerp(swing, -40f, airBlend);
            float legR = Mathf.Lerp(-swing, 15f, airBlend);
            SetPitch(rig.hipL, legL * alive);
            SetPitch(rig.hipR, legR * alive);

            // 4) Bras : à l'opposé des jambes ; le bras droit reste tendu s'il tient un objet.
            bool holding = equipment != null && equipment.MainHand != null;
            float armL = Mathf.Lerp(-swing * 0.8f, -30f, airBlend);
            float armR = holding ? holdArmAngle + swing * 0.25f : Mathf.Lerp(swing * 0.8f, -30f, airBlend);

            float strike = 0f, twist = 0f;
            if (combat != null)
            {
                float t = (Time.time - combat.LastAttackTime) / attackDuration;
                if (t >= 0f && t < 1f)
                {
                    armR = holding ? ToolSwing(t, armR) : Punch(t, armR);
                    strike = Mathf.Sin(t * Mathf.PI);
                    if (!holding) twist = -20f * strike; // le buste suit le coup de poing
                }
            }
            SetArm(rig.shoulderL, armL * alive, -6f);
            SetArm(rig.shoulderR, armR * alive, 6f);

            // 5) Buste : penché en courant, en frappant, épuisé ; recule quand on est touché ; respire.
            if (rig.body != null)
            {
                float lean = move * 8f + (tired ? 14f : 0f) + strike * 10f - flinch * 14f;
                rig.body.localRotation = Quaternion.Euler(lean * alive, twist, 0f);
                float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.045f * move * (1f - airBlend);
                float breath = Mathf.Sin(Time.time * 2.2f) * 0.006f;
                rig.body.localPosition = bodyBasePosition + Vector3.up * (bob + breath - (tired ? 0.03f : 0f));
                if (rig.head != null)
                    rig.head.localRotation = Quaternion.Euler((-lean * 0.5f + (tired ? 12f : 0f)) * alive, 0f, 0f);
            }

            // 6) Mort : le personnage bascule en arrière (pieds comme charnière).
            float fall = Mathf.SmoothStep(0f, 1f, death);
            transform.localRotation = Quaternion.Euler(-90f * fall, 0f, 0f);
            transform.localPosition = Vector3.up * (0.13f * fall);
        }

        /// <summary>
        /// Modèle animé par des clips (Mixamo) : l'Animator a déjà posé le squelette (repos, marche, saut, mort...).
        /// On ajoute PAR-DESSUS ce qui n'a pas encore de clip : le bras qui tient un objet, le coup d'outil, le coup de poing.
        /// </summary>
        private void Overlay()
        {
            if (health != null && health.IsDead) return;
            var library = CharacterModelLibrary.Instance;
            if (library != null && library.attackClips) return; // les coups et la garde ont leurs clips
            Transform arm = rig.shoulderR;
            if (arm == null) return;
            Vector3 right = transform.right, up = transform.up;

            bool holding = equipment != null && equipment.MainHand != null;
            float rest = holding ? holdOverlayAngle : 0f;
            float angle = rest, twist = 0f;
            if (combat != null)
            {
                float t = (Time.time - combat.LastAttackTime) / attackDuration;
                if (t >= 0f && t < 1f)
                {
                    angle = holding ? ToolSwing(t, rest) : Punch(t, rest);
                    if (!holding) twist = -20f * Mathf.Sin(t * Mathf.PI);
                }
            }
            // Même convention que les articulations « à la main » : angle négatif = bras vers l'avant.
            if (Mathf.Abs(angle) > 0.01f) arm.rotation = Quaternion.AngleAxis(angle, right) * arm.rotation;
            if (rig.body != null && Mathf.Abs(twist) > 0.01f) rig.body.rotation = Quaternion.AngleAxis(twist, up) * rig.body.rotation;
        }

        // Coup avec un objet : le bras monte derrière l'épaule, s'abat vers l'avant, puis revient.
        // (Les angles dépassent 180° exprès : le bras passe PAR-DESSUS la tête.)
        private static float ToolSwing(float t, float rest)
        {
            if (t < 0.35f) return Mathf.Lerp(rest, 160f, Mathf.SmoothStep(0f, 1f, t / 0.35f));
            if (t < 0.7f) return Mathf.Lerp(160f, 350f, (t - 0.35f) / 0.35f);
            return Mathf.Lerp(-10f, rest, Mathf.SmoothStep(0f, 1f, (t - 0.7f) / 0.3f));
        }

        // Coup de poing : le bras se tend vers l'avant puis revient.
        private static float Punch(float t, float rest)
        {
            if (t < 0.35f) return Mathf.Lerp(rest, -95f, Mathf.SmoothStep(0f, 1f, t / 0.35f));
            return Mathf.Lerp(-95f, rest, Mathf.SmoothStep(0f, 1f, (t - 0.35f) / 0.65f));
        }

        private static void SetPitch(Transform t, float angle)
        {
            if (t != null) t.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }

        // side : écarte légèrement le bras du corps (négatif = bras gauche, positif = bras droit).
        private static void SetArm(Transform t, float angle, float side)
        {
            if (t != null) t.localRotation = Quaternion.Euler(angle, 0f, side);
        }
    }
}
