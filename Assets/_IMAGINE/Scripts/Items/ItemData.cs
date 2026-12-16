using UnityEngine;

namespace Imagine
{
    public enum ItemCategory
    {
        Resource,    // bois, pierre, minerai...
        Tool,        // hache, pioche (sert aussi d'arme faible)
        Weapon,      // épée, massue...
        Armor,       // armure
        Consumable,  // potion, bandage
        Currency     // pièces d'or
    }

    public enum ToolType
    {
        None,
        Axe,      // hache : arbres
        Pickaxe   // pioche : pierres, minerais
    }

    /// <summary>
    /// Forme simple (faite de cubes, sphères, cylindres) utilisée pour montrer l'objet
    /// au sol et en main, tant qu'il n'a pas de vrai modèle 3D. Voir ModelFactory.
    /// </summary>
    public enum ItemShape
    {
        Auto,       // choisie d'après la catégorie (outil, arme, armure...)
        Cube,
        Log, Rock, Ore, Ingot, Hide, Fang, Crystal, Coin,   // ressources
        Potion, Bandage, Berries, Meat, Flask,              // consommables
        Axe, Pickaxe, Sword, Dagger, Club,                  // outils et armes
        Armor
    }

    /// <summary>
    /// Définition d'un objet du jeu (ScriptableObject).
    /// C'est une "fiche" partagée : 50 morceaux de bois dans l'inventaire pointent tous
    /// vers LA MÊME fiche "Bois". On ne duplique jamais ces données.
    ///
    /// Créer un objet dans Unity : clic droit dans le dossier Project >
    /// Create > IMAGINE > Objet.
    /// </summary>
    [CreateAssetMenu(menuName = "IMAGINE/Objet", fileName = "Objet_")]
    public class ItemData : ScriptableObject
    {
        [Header("Général")]
        public string id = "nouvel_objet";
        public string displayName = "Nouvel objet";
        [TextArea] public string description;
        public Sprite icon;
        public ItemCategory category = ItemCategory.Resource;
        [Min(1)] public int maxStack = 99;
        [Tooltip("Valeur de base en pièces d'or (utilisée par le marché).")]
        [Min(0)] public int value = 1;
        [Tooltip("Couleur utilisée quand l'objet est posé au sol (prototype sans modèle 3D).")]
        public Color worldColor = Color.white;

        [Header("Apparence")]
        [Tooltip("Forme simple utilisée tant qu'il n'y a pas de vrai modèle 3D (Auto = d'après la catégorie).")]
        public ItemShape shape = ItemShape.Auto;
        [Tooltip("Vrai modèle 3D (optionnel) : remplace la forme simple, en main et au sol.\n" +
                 "Pour un outil ou une arme : origine = point de prise en main, manche vers le haut (+Y).")]
        public GameObject modelPrefab;

        [Header("Outil / Arme")]
        public ToolType toolType = ToolType.None;
        [Tooltip("Niveau de l'outil : 1 = pierre, 2 = fer, 3 = ...")]
        [Min(0)] public int toolTier = 0;
        [Min(0)] public float damage = 0f;
        [Min(0)] public float attackRange = 0f;
        [Tooltip("Temps (secondes) entre deux coups.")]
        [Min(0)] public float attackCooldown = 0f;

        [Header("Armure")]
        [Range(0f, 0.9f)] public float armor = 0f;

        [Header("Durabilité (phase 4)")]
        [Tooltip("0 = incassable. Sinon : nombre d'utilisations (coups donnés, ou coups reçus pour une armure).")]
        [Min(0)] public int maxDurability = 0;

        [Header("Consommable")]
        [Min(0)] public float healAmount = 0f;
        [Tooltip("Points de faim rendus (phase 4).")]
        [Min(0)] public float hungerRestore = 0f;
        [Tooltip("Points de soif rendus (phase 4).")]
        [Min(0)] public float thirstRestore = 0f;

        [Header("Objet unique (légendaire)")]
        [Tooltip("Un seul exemplaire dans tout le monde / serveur. Ne peut être ni vendu, ni jeté, ni fabriqué.")]
        public bool isUnique = false;
        [Tooltip("Petite histoire de l'objet, affichée dans l'inventaire.")]
        [TextArea] public string lore;

        public bool IsEquippable =>
            category == ItemCategory.Tool || category == ItemCategory.Weapon || category == ItemCategory.Armor;

        public bool HasDurability => maxDurability > 0;

        /// <summary>Un objet qui s'use ne s'empile pas : chaque exemplaire a sa propre usure.</summary>
        public int StackLimit => HasDurability ? 1 : Mathf.Max(1, maxStack);

        public static string ToolName(ToolType type)
        {
            switch (type)
            {
                case ToolType.Axe: return "hache";
                case ToolType.Pickaxe: return "pioche";
                default: return "outil";
            }
        }
    }
}
