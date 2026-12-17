using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>Forme des oreilles (modèles en formes simples).</summary>
    public enum EarStyle { Human, Elf, Tall, Round, Cat }

    /// <summary>Forme de la queue (aucune pour la plupart des races).</summary>
    public enum TailStyle { None, Bushy, Thin, Short, Reptile }

    /// <summary>
    /// L'INSTINCT d'une race : de petits avantages et défauts NATURELS, toujours actifs.
    /// Ce ne sont PAS des pouvoirs : aucune capacité spéciale au départ. Les pouvoirs
    /// (rage, souffle de feu...) s'obtiendront plus tard par l'apprentissage.
    ///
    /// Chaque valeur est un multiplicateur : 1 = normal, 1.25 = +25 %, 0.9 = −10 %.
    /// (Sauf naturalArmor et nightVision : ce sont des valeurs ajoutées.)
    /// </summary>
    [Serializable]
    public class RaceInstinct
    {
        [Header("Corps")]
        public float maxHealth = 1f;
        [Tooltip("Réduction des dégâts ajoutée à celle de l'armure (0.08 = −8 % de dégâts).")]
        [Range(0f, 0.3f)] public float naturalArmor = 0f;
        public float moveSpeed = 1f;
        public float jumpHeight = 1f;
        public float maxStamina = 1f;
        public float staminaRegen = 1f;
        [Tooltip("Endurance dépensée en courant.")]
        public float sprintCost = 1f;

        [Header("Survie")]
        public float hungerRate = 1f;
        public float thirstRate = 1f;
        [Tooltip("Faim rendue par la viande.")]
        public float meatFood = 1f;
        [Tooltip("Faim rendue par les baies et les plantes.")]
        public float plantFood = 1f;

        [Header("Récolte")]
        public float woodYield = 1f;
        [Tooltip("Pierre et minerai.")]
        public float stoneYield = 1f;
        public float berryYield = 1f;

        [Header("Combat")]
        [Tooltip("Dégâts avec une arme ou un outil.")]
        public float meleeDamage = 1f;
        public float unarmedDamage = 1f;
        [Tooltip("Dégâts reçus en pleine nuit.")]
        public float nightDamageTaken = 1f;
        [Tooltip("Usure des outils et des armes.")]
        public float toolWear = 1f;
        [Tooltip("Chance de butin sur les monstres.")]
        public float lootChance = 1f;
        [Tooltip("Distance à laquelle les monstres vous repèrent.")]
        public float monsterDetection = 1f;

        [Header("Village")]
        public float buildCost = 1f;
        public float buyPrice = 1f;
        public float sellPrice = 1f;

        [Header("Sens")]
        [Tooltip("0 = vision normale, 1 = voit très bien dans la nuit.")]
        [Range(0f, 1f)] public float nightVision = 0f;

        /// <summary>Instinct "neutre" (aucun effet), utilisé quand il n'y a pas de race.</summary>
        public static readonly RaceInstinct Neutral = new RaceInstinct();

        public RaceInstinct Clone() => (RaceInstinct)MemberwiseClone();

        /// <summary>Un effet lisible pour l'écran de création : texte + avantage ou défaut.</summary>
        public struct Effect
        {
            public string text;
            public bool good;
        }

        /// <summary>Décrit automatiquement l'instinct (ex : « +25 % de pierre et de minerai »).</summary>
        public List<Effect> Describe()
        {
            var list = new List<Effect>();
            Percent(list, maxHealth, "de points de vie", true);
            if (naturalArmor > 0f) list.Add(new Effect { text = $"Armure naturelle : −{naturalArmor * 100f:0} % de dégâts subis", good = true });
            Percent(list, moveSpeed, "de vitesse", true);
            Percent(list, jumpHeight, "de hauteur de saut", true);
            Percent(list, maxStamina, "d'endurance maximale", true);
            Percent(list, staminaRegen, "de récupération d'endurance", true);
            Percent(list, sprintCost, "d'endurance dépensée en courant", false);
            Percent(list, hungerRate, "de vitesse de la faim", false);
            Percent(list, thirstRate, "de vitesse de la soif", false);
            Percent(list, meatFood, "de nourriture rendue par la viande", true);
            Percent(list, plantFood, "de nourriture rendue par les baies", true);
            Percent(list, woodYield, "de bois récolté", true);
            Percent(list, stoneYield, "de pierre et de minerai", true);
            Percent(list, berryYield, "de baies cueillies", true);
            Percent(list, meleeDamage, "de dégâts avec une arme", true);
            Percent(list, unarmedDamage, "de dégâts à mains nues", true);
            Percent(list, nightDamageTaken, "de dégâts subis la nuit", false);
            Percent(list, toolWear, "d'usure des outils et des armes", false);
            Percent(list, lootChance, "de butin sur les monstres", true);
            Percent(list, monsterDetection, "de distance de repérage par les monstres", false);
            Percent(list, buildCost, "de ressources pour construire", false);
            Percent(list, buyPrice, "sur les prix d'achat au marché", false);
            Percent(list, sellPrice, "sur les prix de vente au marché", true);
            if (nightVision > 0f)
                list.Add(new Effect { text = nightVision >= 0.9f ? "Voit dans la nuit (excellente vision nocturne)" : "Voit mieux dans la nuit", good = true });
            return list;
        }

        private static void Percent(List<Effect> list, float value, string label, bool higherIsBetter)
        {
            float delta = (value - 1f) * 100f;
            if (Mathf.Abs(delta) < 0.5f) return;
            string sign = delta > 0f ? "+" : "−";
            list.Add(new Effect { text = $"{sign}{Mathf.Abs(delta):0} % {label}", good = (delta > 0f) == higherIsBetter });
        }

        /// <summary>
        /// Multiplie une quantité entière en gardant les fractions "au hasard" :
        /// 2 × 1,25 = 2,5 → 2 ou 3 (une chance sur deux). En moyenne, le bonus est exact.
        /// </summary>
        public static int Scale(int amount, float multiplier)
        {
            float exact = amount * multiplier;
            int result = Mathf.FloorToInt(exact);
            if (UnityEngine.Random.value < exact - result) result++;
            return Mathf.Max(amount > 0 ? 1 : 0, result);
        }
    }

    /// <summary>
    /// Une RACE jouable (ScriptableObject) : son histoire, son instinct, son apparence et ses modèles par défaut.
    /// Les races du jeu sont créées par code dans RaceCatalog (comme les objets dans GameContent).
    /// Plus tard, tu pourras en créer dans l'éditeur : clic droit > Create > IMAGINE > Race.
    /// </summary>
    [CreateAssetMenu(menuName = "IMAGINE/Race", fileName = "Race_")]
    public class RaceData : ScriptableObject
    {
        [Header("Identité")]
        [Tooltip("Identifiant enregistré dans le profil du joueur : ne jamais le changer après la sortie du jeu.")]
        public string id = "humain";
        public string displayName = "Humain";
        [Tooltip("Famille (ex : « Feral ») : les races d'une même famille sont regroupées à l'écran. Vide = race seule.")]
        public string family = "";
        [TextArea(2, 5)] public string lore = "";

        [Header("Instinct (toujours actif, pas un pouvoir)")]
        public string instinctName = "Instinct";
        [TextArea(2, 4)] public string instinctText = "";
        public RaceInstinct instinct = new RaceInstinct();

        [Header("Apprentissages de prédilection (à débloquer plus tard)")]
        [Tooltip("Ce que cette race apprendra plus facilement. Rien n'est débloqué au départ.")]
        public List<string> affinities = new List<string>();

        [Header("Silhouette")]
        public float heightScale = 1f;
        public float widthScale = 1f;
        public EarStyle ears = EarStyle.Human;
        public TailStyle tail = TailStyle.None;
        [Tooltip("Couleur du bout de la queue (transparent = aucune).")]
        public Color tailTip = Color.clear;
        public bool snout;
        public bool tusks;
        public bool horns;
        public bool scales;
        public bool hasHair = true;
        public bool beardAllowed = true;
        public Color eyeColor = new Color(0.1f, 0.1f, 0.12f);

        [Header("Couleurs possibles")]
        [Tooltip("Teintes de peau (ou de fourrure / d'écailles).")]
        public List<Color> skinTones = new List<Color>();
        public List<Color> hairColors = new List<Color>();

        [Header("Modèles par défaut (2 masculins, 2 féminins)")]
        public List<CharacterAppearance> presets = new List<CharacterAppearance>();

        [Header("Noms au hasard")]
        public string[] namePrefixes = { "Al", "Ber", "Cor" };
        public string[] nameSuffixes = { "ric", "an", "ine" };

        /// <summary>« Feral (Loup) » ou simplement « Nain ».</summary>
        public string FullName => string.IsNullOrEmpty(family) ? displayName : $"{family} ({displayName})";
    }
}
