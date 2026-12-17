using System;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Personnalité d'un PNJ : quelques traits chiffrés (0 à 1) qui changent son comportement
    /// SANS intelligence artificielle. Deux marchands avec des traits différents ne vivent pas pareil.
    ///
    ///   talkative  : 0 = solitaire   → 1 = bavard      (rumeurs, crie pour attirer les clients, feu du soir)
    ///   greed      : 0 = généreux    → 1 = avare       (prix, récompenses, attend la rupture pour voyager)
    ///   courage    : 0 = peureux     → 1 = courageux   (fuite, route choisie, heure de départ)
    ///   diligence  : 0 = paresseux   → 1 = travailleur (heures d'ouverture, part plus tôt se réapprovisionner)
    /// </summary>
    [Serializable]
    public class NPCPersonality
    {
        [Range(0f, 1f)] public float talkative = 0.5f;
        [Range(0f, 1f)] public float greed = 0.5f;
        [Range(0f, 1f)] public float courage = 0.5f;
        [Range(0f, 1f)] public float diligence = 0.5f;

        public bool IsTalkative => talkative >= 0.6f;
        public bool IsGreedy => greed >= 0.65f;
        public bool IsGenerous => greed <= 0.35f;
        public bool IsBrave => courage >= 0.65f;
        public bool IsFearful => courage <= 0.35f;
        public bool IsHardWorking => diligence >= 0.65f;

        /// <summary>Résumé lisible (affichage debug [F3]).</summary>
        public string Describe()
        {
            string Trait(float v, string low, string high) => v >= 0.65f ? high : v <= 0.35f ? low : null;
            var parts = new System.Collections.Generic.List<string>();
            void Add(string t) { if (t != null) parts.Add(t); }
            Add(Trait(talkative, "solitaire", "bavard"));
            Add(Trait(greed, "généreux", "avare"));
            Add(Trait(courage, "peureux", "courageux"));
            Add(Trait(diligence, "paresseux", "travailleur"));
            return parts.Count > 0 ? string.Join(", ", parts) : "équilibré";
        }
    }
}
