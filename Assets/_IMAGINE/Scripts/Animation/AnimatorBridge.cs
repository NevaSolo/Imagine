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

        private CharacterActions actions;
        private Health health;
        private CharacterController controller;
        private PlayerEquipment equipment;
        private SurvivalStats survival;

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
            lastPosition = transform.position;
        }

        private void OnDestroy()
        {
            if (actions != null) actions.OnAction -= HandleAction;
        }

        private void HandleAction(CharacterActions.ActionEvent e)
        {
            if (!Ready()) return;
            SetTrigger(e.type.ToString());
        }

        private void Update()
        {
            if (!Ready()) return;

            // Vitesse au sol, mesurée d'après le déplacement réel.
            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                Vector3 delta = transform.position - lastPosition;
                delta.y = 0f;
                float instant = delta.magnitude / dt;
                if (instant > 25f) instant = 0f; // téléportation
                speed = Mathf.Lerp(speed, instant, 1f - Mathf.Exp(-12f * dt));
            }
            lastPosition = transform.position;

            SetFloat(SpeedParam, speed);
            SetBool(GroundedParam, controller == null || !controller.enabled || controller.isGrounded);
            SetBool(DeadParam, health != null && health.IsDead);
            SetBool(ExhaustedParam, survival != null && survival.IsExhausted);
            SetBool(HoldingItemParam, equipment != null && equipment.MainHand != null);
            SetInt(WeaponTypeParam, (int)WeaponTypeOf(equipment != null ? equipment.MainHand : null));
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
