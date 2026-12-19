using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Les vrais modèles 3D de personnages (Mixamo, rig Humanoid) utilisés à la place des formes simples.
    /// Fichier : Assets/_IMAGINE/Resources/CharacterModelLibrary.asset
    /// (menu IMAGINE > 5. Relier les personnages Mixamo pour le remplir).
    /// Une case vide = ce type de personnage garde les formes simples. Le jeu marche dans tous les cas.
    ///
    /// Le choix se fait d'après l'apparence (HumanoidLook) :
    ///   écailles / cornes → reptile ; oreilles d'elfe → elfe ; femme → femme ; sinon → homme.
    /// </summary>
    [CreateAssetMenu(menuName = "IMAGINE/Bibliothèque de personnages", fileName = "CharacterModelLibrary")]
    public class CharacterModelLibrary : ScriptableObject
    {
        public const string ResourcePath = "CharacterModelLibrary";

        [Tooltip("Hommes (humains, nains, orcs, féraux...).")]
        public GameObject male;
        [Tooltip("Femmes.")]
        public GameObject female;
        [Tooltip("Elfes et gobelins (oreilles pointues).")]
        public GameObject elf;
        [Tooltip("Drakéides (écailles, cornes).")]
        public GameObject reptile;

        [Tooltip("Les animations Mixamo (menu IMAGINE > 7. Relier les animations Mixamo). Vide = animation « à la main » (HumanoidAnimator).")]
        public RuntimeAnimatorController controller;
        [Tooltip("Le contrôleur a des clips d'attaque (poings, épée) : HumanoidAnimator n'ajoute plus ses coups « à la main ».")]
        public bool attackClips;

        [Tooltip("Taille du modèle pour une échelle de 1 (humain adulte), en mètres.")]
        public float baseHeight = 1.8f;

        private static CharacterModelLibrary cached;
        private static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { cached = null; loaded = false; }

        public static CharacterModelLibrary Instance
        {
            get
            {
                if (!loaded) { cached = Resources.Load<CharacterModelLibrary>(ResourcePath); loaded = true; }
                return cached;
            }
        }

        /// <summary>Le modèle à utiliser pour cette apparence, ou null (= formes simples).</summary>
        public static GameObject Pick(HumanoidLook look)
        {
            var lib = Instance;
            if (lib == null || look == null || look.primitiveOnly) return null;
            if ((look.scales || look.horns) && lib.reptile != null) return lib.reptile;
            if (look.ears == EarStyle.Elf && lib.elf != null) return lib.elf;
            if (look.feminine && lib.female != null) return lib.female;
            return lib.male != null ? lib.male : lib.female;
        }
    }
}
