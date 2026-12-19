using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Le pas en avant des frappes : les clips d'attaque Mixamo avancent (jusqu'à 3,6 m pour « Attack 1 »), mais le jeu
    /// ignore d'habitude ce déplacement. Pendant une frappe portée à l'arrêt (états tagués « Strike » par
    /// MixamoAnimationLinker), on rend ce pas au personnage, réduit de moitié environ, à travers son CharacterController
    /// (il ne traverse donc ni murs ni adversaires). Les coups de poing n'avancent pas dans leur clip : petite poussée.
    /// Posé automatiquement par PlayerCombat sur le modèle animé du joueur.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class StrikeRootMotion : MonoBehaviour
    {
        public const string StrikeTag = "Strike";
        public const string PunchTag = "Punch";

        [Tooltip("Part du pas du clip rendue au joueur (1 = tout le pas de Mixamo).")]
        [Range(0f, 1f)] public float scale = 0.45f;
        [Tooltip("Pas en avant (m) d'un coup de poing, dans le premier tiers du coup.")]
        public float punchStep = 0.35f;

        private Animator animator;
        private CharacterController controller;
        private Vector3 pushed;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            controller = GetComponentInParent<CharacterController>();
        }

        private void OnAnimatorMove()
        {
            if (animator == null || controller == null || !controller.enabled || !controller.gameObject.activeInHierarchy) return;

            // Pendant l'entrée dans la frappe, c'est l'état suivant qui compte.
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (animator.IsInTransition(0))
            {
                var next = animator.GetNextAnimatorStateInfo(0);
                if (next.IsTag(StrikeTag) || next.IsTag(PunchTag)) state = next;
            }

            Vector3 step = Vector3.zero;
            if (state.IsTag(StrikeTag))
            {
                step = animator.deltaPosition * scale;
            }
            else if (state.IsTag(PunchTag))
            {
                float t = state.normalizedTime % 1f;
                float duration = Mathf.Max(0.05f, state.length * 0.33f);
                if (t < 0.33f) step = controller.transform.forward * (punchStep / duration * Time.deltaTime);
            }
            step.y = 0f;
            if (step.sqrMagnitude < 1e-8f) return;

            // On n'avance que vers l'avant du personnage (un clip qui recule en fin de coup ne le ramène pas en arrière).
            Vector3 forward = controller.transform.forward;
            float along = Vector3.Dot(step, forward);
            if (along <= 0f) return;
            step = forward * along;

            controller.Move(step);
            pushed += step;
        }

        /// <summary>Le déplacement dû aux frappes depuis le dernier appel (AnimatorBridge le retire de la vitesse mesurée).</summary>
        public Vector3 ConsumePush()
        {
            var p = pushed;
            pushed = Vector3.zero;
            return p;
        }
    }
}
