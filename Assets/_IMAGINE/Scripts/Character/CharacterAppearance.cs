using System;
using UnityEngine;

namespace Imagine
{
    /// <summary>Coiffures disponibles. ⚠️ Ajouter les nouvelles À LA FIN (le numéro est sauvegardé).</summary>
    public enum HairStyle { Short, Long, Ponytail, Shaved }

    /// <summary>
    /// L'apparence choisie par le joueur (enregistrée dans son profil).
    /// Les traits de la race (oreilles, queue, cornes...) ne sont PAS ici : ils viennent de RaceData.
    /// </summary>
    [Serializable]
    public class CharacterAppearance
    {
        [Tooltip("Nom du modèle par défaut dont on est parti (ex : « Homme 1 »).")]
        public string presetName = "";
        [Tooltip("Genre : coché = Femme, décoché = Homme.")]
        public bool feminine;
        public Color skin = new Color(0.93f, 0.76f, 0.6f);
        public Color hair = new Color(0.2f, 0.14f, 0.1f);
        public HairStyle hairStyle = HairStyle.Short;
        public bool beard;
        [Tooltip("Tenue de départ : une simple tunique de toile.")]
        public Color outfit = new Color(0.72f, 0.66f, 0.52f);
        public Color pants = new Color(0.36f, 0.3f, 0.24f);
        [Tooltip("Petit ajustement de taille (0,94 à 1,06), en plus de la taille de la race.")]
        [Range(0.94f, 1.06f)] public float height = 1f;
        [Tooltip("Carrure : 0,9 = mince, 1 = normale, 1,1 = robuste (en plus de la carrure de la race).")]
        [Range(0.9f, 1.1f)] public float build = 1f;
        [Tooltip("Couleur des yeux (transparent = couleur habituelle de la race).")]
        public Color eyes = Color.clear;

        public const float MinHeight = 0.94f, MaxHeight = 1.06f;
        public const float MinBuild = 0.9f, MaxBuild = 1.1f;

        public string GenderName => feminine ? "Femme" : "Homme";

        public CharacterAppearance Clone() => (CharacterAppearance)MemberwiseClone();

        /// <summary>Assemble l'apparence et les traits de la race pour ModelFactory.</summary>
        public HumanoidLook ToLook(RaceData race)
        {
            var look = new HumanoidLook
            {
                skin = skin,
                hair = hair,
                shirt = outfit,
                pants = pants,
                shoes = new Color(0.3f, 0.21f, 0.13f),
                dress = false,
                feminine = feminine,
                hairStyle = hairStyle,
                beard = beard,
                // Une femme est en moyenne un peu plus petite et plus fine.
                heightScale = Mathf.Clamp(height, MinHeight, MaxHeight) * (feminine ? 0.97f : 1f),
                widthScale = Mathf.Clamp(build, MinBuild, MaxBuild) * (feminine ? 0.95f : 1f),
            };

            if (race != null)
            {
                look.heightScale *= race.heightScale;
                look.widthScale *= race.widthScale;
                look.ears = race.ears;
                look.tail = race.tail;
                look.tailTip = race.tailTip;
                look.snout = race.snout;
                look.tusks = race.tusks;
                look.horns = race.horns;
                look.scales = race.scales;
                look.eyes = race.eyeColor;
                if (!race.hasHair) look.hairStyle = HairStyle.Shaved;
                if (!race.beardAllowed) look.beard = false;
            }
            if (eyes.a > 0f) look.eyes = eyes; // couleur choisie par le joueur
            return look;
        }
    }
}
