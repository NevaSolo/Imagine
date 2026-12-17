using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Animation simple des monstres faits de formes : les pattes (et les bras) se balancent
    /// quand ils se déplacent, le corps rebondit, la queue remue, et ils "attaquent"
    /// (coup de tête en avant, ou bras levés pour le golem).
    ///
    /// À placer sur la racine du monstre (avec MonsterAI). Rempli par ModelFactory.
    /// </summary>
    public class LegSwingAnimator : MonoBehaviour
    {
        [Serializable]
        public class Limb
        {
            public Transform pivot;
            [Tooltip("Décalage dans le cycle (0 à 1) : 0.5 = à l'opposé.")]
            [Range(0f, 1f)] public float phaseOffset;
            public float amplitude = 30f;
            [Tooltip("Bras : se lève pendant l'attaque.")]
            public bool isArm;
        }

        public List<Limb> limbs = new List<Limb>();
        public Transform body;
        public Transform head;
        public Transform tail;

        [Header("Déplacement")]
        [Tooltip("Distance (m) parcourue pendant un cycle complet de pattes.")]
        public float strideLength = 1.5f;
        [Tooltip("Vitesse à laquelle les pattes atteignent leur amplitude maximale.")]
        public float fullSpeed = 5f;
        public float bobHeight = 0.05f;

        [Header("Attaque")]
        public float attackDuration = 0.45f;
        [Tooltip("La tête plonge de cet angle pendant l'attaque (morsure).")]
        public float headAttackAngle = 25f;
        [Tooltip("Le corps avance de cette distance pendant l'attaque.")]
        public float lungeDistance = 0.25f;

        private MonsterAI ai;
        private Vector3 lastPosition, bodyBase;
        private Quaternion headBase, tailBase;
        private float speed, phase;

        private void Start()
        {
            ai = GetComponentInParent<MonsterAI>(); // le modèle peut être sur un enfant mis à l'échelle
            lastPosition = transform.position;
            if (body != null) bodyBase = body.localPosition;
            if (head != null) headBase = head.localRotation;
            if (tail != null) tailBase = tail.localRotation;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            lastPosition = transform.position;
            float instant = delta.magnitude / dt;
            if (instant > 25f) instant = 0f; // réapparition
            speed = Mathf.Lerp(speed, instant, 1f - Mathf.Exp(-12f * dt));

            phase = Mathf.Repeat(phase + speed / strideLength * dt, 1f); // en "tours" (0 à 1)
            float move = Mathf.Clamp01(speed / fullSpeed);

            float attack = 0f;
            if (ai != null)
            {
                float t = (Time.time - ai.LastAttackTime) / attackDuration;
                if (t >= 0f && t < 1f) attack = Mathf.Sin(t * Mathf.PI);
            }

            foreach (var limb in limbs)
            {
                if (limb.pivot == null) continue;
                float angle = Mathf.Sin((phase + limb.phaseOffset) * 2f * Mathf.PI) * limb.amplitude * move;
                if (limb.isArm) angle = Mathf.Lerp(angle, -110f, attack); // bras levés vers l'avant
                limb.pivot.localRotation = Quaternion.Euler(angle, 0f, 0f);
            }

            if (body != null)
            {
                float bob = Mathf.Abs(Mathf.Sin(phase * 2f * Mathf.PI)) * bobHeight * move;
                body.localPosition = bodyBase + Vector3.up * bob + Vector3.forward * (lungeDistance * attack);
            }
            if (head != null) head.localRotation = headBase * Quaternion.Euler(headAttackAngle * attack, 0f, 0f);
            if (tail != null)
                tail.localRotation = tailBase * Quaternion.Euler(0f, Mathf.Sin(Time.time * (4f + 8f * move)) * 20f, 0f);
        }
    }
}
