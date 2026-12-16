using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Affiche l'objet tenu en main (un simple bâton coloré pour le prototype)
    /// et l'anime quand le joueur frappe. Plus tard : vrai modèle 3D + Animator.
    /// </summary>
    public class HeldItemVisual : MonoBehaviour
    {
        public PlayerEquipment equipment;
        public PlayerCombat combat;
        [Tooltip("Point de rotation (l'épaule).")]
        public Transform pivot;
        public Renderer itemRenderer;
        public float swingDuration = 0.25f;

        private void Start()
        {
            if (equipment != null) equipment.OnChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (equipment != null) equipment.OnChanged -= Refresh;
        }

        private void Refresh()
        {
            if (itemRenderer == null || equipment == null) return;
            ItemData item = equipment.MainHand;
            itemRenderer.enabled = item != null;
            if (item != null) Visuals.SetColor(itemRenderer, item.worldColor);
        }

        private void Update()
        {
            if (pivot == null || combat == null) return;

            float t = (Time.time - combat.LastAttackTime) / swingDuration;
            // Bras levé (-70°) puis abaissé (+50°) pendant le coup ; au repos : 20°.
            float angle = t < 1f ? Mathf.Lerp(-70f, 50f, t) : 20f;
            pivot.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
