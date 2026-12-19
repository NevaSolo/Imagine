using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Pont entre le jeu et l'ANIMATOR d'Unity (pour les vrais modèles animés : Mixamo, Asset Store...).
    ///
    /// Il transmet à l'Animator :
    ///   - chaque action (CharacterActions) sous forme de TRIGGER du même nom : "Pickup", "Eat", "Die"...
    ///   - l'état continu à chaque image : Speed, Grounded, Dead, Exhausted, HoldingItem, WeaponType.
    ///
    /// Un paramètre qui n'existe pas dans l'Animator Controller est simplement ignoré :
    /// on peut ajouter les animations petit à petit. Sans Animator (modèles en formes simples),
    /// ce script ne fait rien. Liste complète des paramètres : docs/05_ANIMATIONS.md.
    /// </summary>
    [RequireComponent(typeof(CharacterActions))]
    public class AnimatorBridge : MonoBehaviour
    {
        /// <summary>Type d'arme en main, pour choisir la bonne posture (paramètre int "WeaponType").</summary>
        public enum WeaponAnimType { None = 0, OneHanded = 1, Axe = 2, Pickaxe = 3, Dagger = 4, Club = 5 }

        [Tooltip("L'Animator du modèle (trouvé automatiquement dans les enfants si vide).")]
        public Animator animator;

        // Noms des paramètres continus (à créer dans l'Animator Controller).
        public const string SpeedParam = "Speed";             // float, m/s
        public const string GroundedParam = "Grounded";       // bool
        public const string DeadParam = "Dead";               // bool
        public const string ExhaustedParam = "Exhausted";     // bool
        public const string HoldingItemParam = "HoldingItem"; // bool
        public const string WeaponTypeParam = "WeaponType";   // int (WeaponAnimType)
        public const string MoveRateParam = "MoveRate";       // float : vitesse de lecture de la marche / course (pieds qui ne glissent pas)
        public const string VariantParam = "Variant";         // int 0 à VariantCount - 1, tiré au hasard avant chaque action (quel clip jouer)
        public const string ArmedParam = "Armed";             // bool : une arme en main (épée, dague, massue) → garde et attaques « épée et bouclier »
        public const string GuardingParam = "Guarding";       // bool : en garde (clic droit maintenu) → bouclier levé, pas de côté
        public const string MoveXParam = "MoveX";             // float, m/s : vitesse vers la droite du personnage (pas de côté)
        public const string MoveZParam = "MoveZ";             // float, m/s : vitesse vers l'avant du personnage (négative : recule)
        public const string TurnRateParam = "TurnRate";       // float, degrés/s : rotation sur place (positif : vers la droite)
        public const int VariantCount = 12;

        private HumanoidRig rig;
        private bool isMonster;
        // Les triggers posés et pas encore consommés (action impossible à ce moment : mort, en l'air...) : on les efface,
        // sinon l'Animator les jouerait bien plus tard, au mauvais moment.
        private readonly List<(string name, int frame)> pendingTriggers = new List<(string, int)>();

        [Tooltip("Temps en l'air (s) avant d'annoncer « pas au sol » : les pentes et les marches ne font pas tressauter l'animation.")]
        public float airborneDelay = 0.2f;
        private float airTime;
        // Après un saut : « en l'air » tout de suite (sans le délai ci-dessus), jusqu'au vrai retour au sol.
        // Sans ça, un saut court (en sprint) ne passait jamais « en l'air » et la réception partait en plein vol.
        private float jumpTime = -1f;
        private bool jumpLeftGround;
        private float nextSearch;

        private CharacterActions actions;
        private Health health;
        private CharacterController controller;
        private PlayerEquipment equipment;
        private SurvivalStats survival;
        private PlayerCombat combat;
        private StrikeRootMotion strike;
        private Vector3 localVelocity;
        private float lastYaw, turnRate;

        private readonly HashSet<string> parameters = new HashSet<string>();
        private RuntimeAnimatorController cachedController;
        private Vector3 lastPosition;
        private float speed;

        private void Awake()
        {
            // Abonnement dans Awake : on ne rate pas une action jouée dès l'apparition (Spawn).
            actions = GetComponent<CharacterActions>();
            actions.OnAction += HandleAction;
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void Start()
        {
            health = GetComponent<Health>();
            controller = GetComponent<CharacterController>();
            equipment = GetComponent<PlayerEquipment>();
            survival = GetComponent<SurvivalStats>();
            combat = GetComponent<PlayerCombat>();
            lastYaw = transform.eulerAngles.y;
            isMonster = GetComponent<MonsterAI>() != null;
            lastPosition = transform.position;
        }

        private void OnDestroy()
        {
            if (actions != null) actions.OnAction -= HandleAction;
        }

        private void HandleAction(CharacterActions.ActionEvent e)
        {
            if (!Ready()) return;
            string trigger = e.type.ToString();
            if (!parameters.Contains(trigger)) return;
            SetInt(VariantParam, Random.Range(0, VariantCount)); // un clip au hasard parmi ceux de l'action
            animator.SetTrigger(trigger);
            pendingTriggers.Add((trigger, Time.frameCount));
            if (e.type == ActionType.Jump) { jumpTime = Time.time; jumpLeftGround = false; }
        }

        // La mort n'est pas un trigger dans le contrôleur Mixamo (c'est le bool Dead) : on tire sa variante en mourant.
        private bool wasDead;

        private void Update()
        {
            if (!Ready()) return;

            // Vitesse au sol, mesurée d'après le déplacement réel.
            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                Vector3 delta = transform.position - lastPosition;
                // Le pas en avant d'une frappe n'est pas une marche : sinon la frappe s'interromprait pour « marcher ».
                if (strike == null || strike.gameObject != animator.gameObject) strike = animator.GetComponent<StrikeRootMotion>();
                if (strike != null) delta -= strike.ConsumePush();
                delta.y = 0f;
                float instant = delta.magnitude / dt;
                if (instant > 25f) instant = 0f; // téléportation
                float k = 1f - Mathf.Exp(-12f * dt);
                speed = Mathf.Lerp(speed, instant, k);
                // La même vitesse vue du personnage : de côté, en avant, en arrière (pour les pas de côté en garde).
                Vector3 local = instant > 0f ? transform.InverseTransformDirection(delta / dt) : Vector3.zero;
                localVelocity = Vector3.Lerp(localVelocity, local, k);
                // Vitesse de rotation (pour les pivots sur place).
                float yaw = transform.eulerAngles.y;
                float rate = Mathf.DeltaAngle(lastYaw, yaw) / dt;
                if (Mathf.Abs(rate) > 2000f) rate = 0f; // téléportation, réapparition
                turnRate = Mathf.Lerp(turnRate, rate, 1f - Mathf.Exp(-8f * dt));
                lastYaw = yaw;
            }
            lastPosition = transform.position;

            SetFloat(SpeedParam, speed);
            SetFloat(MoveXParam, localVelocity.x);
            SetFloat(MoveZParam, localVelocity.z);
            SetFloat(TurnRateParam, turnRate);
            SetBool(GuardingParam, combat != null && combat.IsGuarding);
            // La marche (1,5 m/s) et la course (5,5 m/s) sont jouées plus vite ou plus lentement selon la vitesse réelle.
            SetFloat(MoveRateParam, Mathf.Clamp(speed / Mathf.Clamp(speed, 1.5f, 5.5f), 0.7f, 1.5f));
            bool grounded = controller == null || !controller.enabled || controller.isGrounded;
            airTime = grounded ? 0f : airTime + dt;
            bool groundedParam = airTime < airborneDelay;
            if (jumpTime >= 0f)
            {
                if (!grounded) jumpLeftGround = true;
                float since = Time.time - jumpTime;
                // Fin du saut : retombé au sol, ou jamais décollé (saut refusé), ou sécurité.
                if ((jumpLeftGround && grounded) || (!jumpLeftGround && since > 0.3f) || since > 3f) jumpTime = -1f;
                else groundedParam = false;
            }
            SetBool(GroundedParam, groundedParam);
            bool dead = health != null && health.IsDead;
            if (dead && !wasDead) SetInt(VariantParam, Random.Range(0, VariantCount));
            wasDead = dead;
            SetBool(DeadParam, dead);
            SetBool(ExhaustedParam, survival != null && survival.IsExhausted);
            var weapon = WeaponTypeOf(equipment != null ? equipment.MainHand : null);
            bool armed = IsArmed(weapon);
            SetInt(WeaponTypeParam, (int)weapon);
            SetBool(ArmedParam, armed);
            // Un monstre armé (épée dans la main) « tient » aussi quelque chose : il frappe avec, pas aux poings.
            SetBool(HoldingItemParam, armed || (equipment != null && equipment.MainHand != null));

            for (int i = pendingTriggers.Count - 1; i >= 0; i--)
            {
                if (Time.frameCount - pendingTriggers[i].frame < 3) continue;
                animator.ResetTrigger(pendingTriggers[i].name);
                pendingTriggers.RemoveAt(i);
            }
        }

        /// <summary>
        /// Une arme en main : épée, dague, massue (pas les outils : hache, pioche).
        /// Les monstres humanoïdes (gobelins) n'ont pas d'équipement : armés s'ils tiennent quelque chose (gourdin, lame).
        /// </summary>
        private bool IsArmed(WeaponAnimType weapon)
        {
            if (equipment != null)
                return weapon == WeaponAnimType.OneHanded || weapon == WeaponAnimType.Dagger || weapon == WeaponAnimType.Club;
            if (!isMonster) return false;
            if (rig == null) rig = GetComponentInChildren<HumanoidRig>();
            return rig != null && rig.handSocket != null && rig.handSocket.childCount > 0;
        }

        public static WeaponAnimType WeaponTypeOf(ItemData item)
        {
            if (item == null) return WeaponAnimType.None;
            switch (ModelFactory.ResolveShape(item))
            {
                case ItemShape.Axe: return WeaponAnimType.Axe;
                case ItemShape.Pickaxe: return WeaponAnimType.Pickaxe;
                case ItemShape.Dagger: return WeaponAnimType.Dagger;
                case ItemShape.Club: return WeaponAnimType.Club;
                default: return WeaponAnimType.OneHanded;
            }
        }

        // ------------------------------------------------------------------ Paramètres "sûrs"

        private bool Ready()
        {
            // Le modèle peut être reconstruit (création du personnage, changement d'apparence) : on retrouve son Animator.
            if ((animator == null || !animator.isActiveAndEnabled) && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 0.5f; // beaucoup d'objets n'ont pas d'Animator : on ne cherche pas à chaque image
                animator = GetComponentInChildren<Animator>();
            }
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) return false;

            // On (re)lit la liste des paramètres si le controller a changé.
            if (cachedController != animator.runtimeAnimatorController)
            {
                cachedController = animator.runtimeAnimatorController;
                parameters.Clear();
                foreach (var p in animator.parameters) parameters.Add(p.name);
            }
            return true;
        }

        private void SetTrigger(string name) { if (parameters.Contains(name)) animator.SetTrigger(name); }
        private void SetFloat(string name, float v) { if (parameters.Contains(name)) animator.SetFloat(name, v); }
        private void SetBool(string name, bool v) { if (parameters.Contains(name)) animator.SetBool(name, v); }
        private void SetInt(string name, int v) { if (parameters.Contains(name)) animator.SetInteger(name, v); }
    }
}
