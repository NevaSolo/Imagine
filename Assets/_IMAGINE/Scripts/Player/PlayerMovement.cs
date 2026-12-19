using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Déplacement à la 3e personne avec un CharacterController.
    /// ZQSD/WASD : se déplacer (par rapport à la caméra) — Maj : courir — Espace : sauter.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Vitesses")]
        public float walkSpeed = 4f;
        public float sprintSpeed = 7f;
        [Tooltip("Vitesse en garde (clic droit), en part de la marche.")]
        public float guardSpeedFactor = 0.6f;
        private PlayerCombat combat;
        public float rotationSpeed = 12f;

        [Header("Saut & gravité")]
        public float jumpHeight = 1.2f;
        public float gravity = -20f;

        [Header("Endurance (phase 4)")]
        public float sprintStaminaPerSecond = 15f;
        public float jumpStaminaCost = 10f;

        [Tooltip("La caméra sert de référence : 'avant' = là où regarde la caméra.")]
        public Transform cameraTransform;

        private CharacterController controller;
        private Health health;
        private SurvivalStats survival;
        private PlayerBuffs buffs;
        private Vector3 velocity; // uniquement la vitesse verticale (saut / chute)
        private float airTime;    // temps passé en l'air (pour l'animation de réception)

        [Tooltip("Temps minimum en l'air pour jouer l'animation de réception (évite les faux 'Land' sur les bosses).")]
        public float minAirTimeForLand = 0.3f;

        public bool IsGrounded => controller.isGrounded;
        public float CurrentSpeed { get; private set; }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void Start()
        {
            health = GetComponent<Health>();
            survival = GetComponent<SurvivalStats>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            bool canControl = !UIState.MenuOpen && (health == null || !health.IsDead);

            // 1) Lecture des touches (ancien Input Manager : voir README pour l'activer).
            Vector2 input = Vector2.zero;
            bool sprint = false, jump = false;
            if (canControl)
            {
                // ZQSD (AZERTY), WASD (QWERTY) et les flèches fonctionnent tous.
                if (Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) input.y += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) input.y -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input.x += 1f;
                if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input.x -= 1f;
                sprint = Input.GetKey(KeyCode.LeftShift);
                jump = Input.GetButtonDown("Jump");
            }
            input = Vector2.ClampMagnitude(input, 1f);

            // En garde (clic droit) : pas de course, on avance à pas mesurés, face à la caméra (pas de côté, recul).
            if (combat == null) combat = GetComponent<PlayerCombat>();
            bool guarding = combat != null && combat.IsGuarding;
            if (guarding) sprint = false;

            // 2) Direction relative à la caméra (on ignore la hauteur).
            Vector3 forward = Vector3.forward, right = Vector3.right;
            if (cameraTransform != null)
            {
                forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
                right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            }
            Vector3 move = forward * input.y + right * input.x;

            // Courir et sauter coûtent de l'endurance (si le composant SurvivalStats est présent).
            if (survival != null)
            {
                if (sprint && move.sqrMagnitude > 0.01f) sprint = survival.DrainStamina(sprintStaminaPerSecond);
                else sprint = false;
                survival.IsSprinting = sprint;
                if (jump && controller.isGrounded) jump = survival.TryUseStamina(jumpStaminaCost);
            }
            float speed = guarding ? walkSpeed * guardSpeedFactor : sprint ? sprintSpeed : walkSpeed;
            if (buffs == null) buffs = GetComponent<PlayerBuffs>();
            if (buffs != null) speed *= buffs.SpeedMultiplier; // englué dans une toile...

            // 3) Le personnage se tourne vers sa direction de déplacement.
            if (guarding)
            {
                // En garde, on fait face à la caméra : le bouclier reste tourné vers l'adversaire.
                if (forward.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward), rotationSpeed * 0.5f * Time.deltaTime);
            }
            else if (move.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(move);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, rotationSpeed * Time.deltaTime);
            }

            // 4) Gravité et saut.
            if (controller.isGrounded && velocity.y < 0f) velocity.y = -2f; // reste "collé" au sol
            if (jump && controller.isGrounded)
            {
                velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                CharacterActions.Trigger(this, ActionType.Jump);
            }
            velocity.y += gravity * Time.deltaTime;

            // 5) Application du mouvement.
            controller.Move((move * speed + velocity) * Time.deltaTime);
            CurrentSpeed = move.magnitude * speed;

            // 6) Réception au sol après un saut ou une chute.
            if (controller.isGrounded)
            {
                if (airTime >= minAirTimeForLand) CharacterActions.Trigger(this, ActionType.Land);
                airTime = 0f;
            }
            else airTime += Time.deltaTime;
        }

        /// <summary>Téléporte le joueur (le CharacterController doit être coupé pendant l'opération).</summary>
        public void Teleport(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            velocity = Vector3.zero;
            airTime = 0f;
            controller.enabled = true;
        }
    }
}
