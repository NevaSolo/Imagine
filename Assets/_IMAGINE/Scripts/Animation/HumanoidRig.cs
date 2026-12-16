using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Le "squelette" d'un personnage fait de formes simples : les pivots (articulations)
    /// que HumanoidAnimator fait tourner. Rempli par ModelFactory.BuildHumanoid.
    /// </summary>
    public class HumanoidRig : MonoBehaviour
    {
        [Tooltip("Haut du corps (se penche, respire).")]
        public Transform body;
        public Transform head;
        public Transform shoulderL, shoulderR;
        public Transform hipL, hipR;
        [Tooltip("Point d'accroche de l'objet tenu (main droite).")]
        public Transform handSocket;
        [Tooltip("Pièces d'armure, affichées quand une armure est équipée.")]
        public Transform armor;
    }
}
