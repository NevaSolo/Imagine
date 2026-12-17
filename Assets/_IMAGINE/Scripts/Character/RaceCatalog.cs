using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Toutes les races jouables, créées par code (comme GameContent pour les objets).
    ///
    ///   Humain · Elfe · Nain · Orc · Feral (Loup, Renard, Ours, Chat) · Drakéide
    ///
    /// RAPPEL DE CONCEPTION : au départ, AUCUN pouvoir. Chaque race n'a que son INSTINCT
    /// (petits avantages et défauts naturels). Les capacités spéciales listées dans
    /// « affinities » s'obtiendront plus tard par l'apprentissage.
    ///
    /// Ajouter une race : copier un bloc ci-dessous, changer l'id (unique, jamais modifié ensuite).
    /// </summary>
    public static class RaceCatalog
    {
        /// <summary>Tuniques de toile du départ (communes à toutes les races).</summary>
        public static readonly Color[] OutfitColors =
        {
            new Color(0.72f, 0.66f, 0.52f), // toile écrue
            new Color(0.45f, 0.32f, 0.2f),  // brun
            new Color(0.36f, 0.42f, 0.28f), // vert mousse
            new Color(0.38f, 0.45f, 0.55f), // bleu délavé
            new Color(0.5f, 0.5f, 0.48f),   // gris
            new Color(0.55f, 0.28f, 0.22f), // rouge brique
        };

        public static readonly Color[] PantsColors =
        {
            new Color(0.36f, 0.3f, 0.24f),
            new Color(0.28f, 0.27f, 0.25f),
            new Color(0.3f, 0.25f, 0.2f),
        };

        /// <summary>Couleurs d'yeux proposées (en plus de la couleur habituelle de la race).</summary>
        public static readonly Color[] EyeColors =
        {
            new Color(0.1f, 0.1f, 0.12f),   // noir
            new Color(0.35f, 0.22f, 0.12f), // brun
            new Color(0.5f, 0.4f, 0.2f),    // noisette
            new Color(0.25f, 0.55f, 0.3f),  // vert
            new Color(0.3f, 0.5f, 0.8f),    // bleu
            new Color(0.55f, 0.6f, 0.65f),  // gris
            new Color(0.9f, 0.65f, 0.15f),  // ambre
        };

        /// <summary>Ordre d'affichage des familles à l'écran de création.</summary>
        public static readonly string[] FamilyOrder = { "Humain", "Elfe", "Nain", "Orc", "Feral", "Drakéide" };

        private static List<RaceData> all;

        // Les races sont recréées à chaque lancement (utile si le rechargement du domaine est désactivé).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all = null;

        public static IReadOnlyList<RaceData> All
        {
            get
            {
                if (all == null) all = Create();
                return all;
            }
        }

        public static RaceData Default => All[0];

        /// <summary>Retrouve une race par son id (null si inconnue).</summary>
        public static RaceData Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var r in All) if (r.id == id) return r;
            return null;
        }

        /// <summary>Nom de famille affiché : « Feral » pour les Ferals, sinon le nom de la race.</summary>
        public static string FamilyOf(RaceData race) => string.IsNullOrEmpty(race.family) ? race.displayName : race.family;

        /// <summary>Les races d'une famille (4 totems pour « Feral », une seule pour les autres).</summary>
        public static List<RaceData> InFamily(string family)
        {
            var list = new List<RaceData>();
            foreach (var r in All) if (FamilyOf(r) == family) list.Add(r);
            return list;
        }

        // ================================================================== Création

        private static List<RaceData> Create()
        {
            var list = new List<RaceData>();

            // ---------------------------------------------------------------- Humain
            var human = Race("humain", "Humain", "",
                "Venus des plaines, les Humains ont fondé le village central. Ni les plus forts ni les plus agiles, " +
                "ils survivent par l'entraide, le commerce et leur talent de bâtisseurs.",
                "Instinct du bâtisseur",
                "Les Humains savent tirer le meilleur de peu : ils construisent avec économie, marchandent bien " +
                "et prennent soin de leurs outils.");
            human.instinct.buildCost = 0.85f;
            human.instinct.buyPrice = 0.9f;
            human.instinct.sellPrice = 1.1f;
            human.instinct.toolWear = 0.85f;
            human.affinities.AddRange(new[] { "Commerce et négoce", "Architecture (bâtiments avancés)", "Diplomatie et commandement de clan" });
            human.skinTones.AddRange(new[] { C(0.96f, 0.82f, 0.7f), C(0.93f, 0.76f, 0.6f), C(0.78f, 0.58f, 0.42f), C(0.6f, 0.42f, 0.3f), C(0.42f, 0.28f, 0.2f) });
            human.hairColors.AddRange(new[] { C(0.12f, 0.09f, 0.07f), C(0.35f, 0.22f, 0.12f), C(0.6f, 0.42f, 0.2f), C(0.85f, 0.7f, 0.45f), C(0.55f, 0.22f, 0.1f), C(0.6f, 0.6f, 0.58f) });
            human.namePrefixes = new[] { "Al", "Ber", "Cor", "Ed", "Gar", "Hal", "Jo", "Mar", "Ro", "Thi", "El", "Ma", "Li", "Ca" };
            human.nameSuffixes = new[] { "ric", "an", "win", "ard", "ette", "ine", "as", "on", "is", "elle" };
            Presets(human, (false, 1, 1, HairStyle.Short, false, 0), (false, 3, 0, HairStyle.Short, true, 1),
                           (true, 0, 3, HairStyle.Long, false, 3), (true, 4, 0, HairStyle.Ponytail, false, 2));
            list.Add(human);

            // ---------------------------------------------------------------- Elfe
            var elf = Race("elfe", "Elfe", "",
                "Peuple ancien des forêts profondes, les Gardiens Sylvestres prennent à la nature " +
                "sans jamais la blesser. Ils se méfient des cités et de leur fumée.",
                "Instinct sylvestre",
                "La forêt leur parle : ils récoltent davantage, reprennent vite leur souffle et se déplacent " +
                "sans bruit. Mais leur corps est fragile.");
            elf.instinct.woodYield = 1.25f;
            elf.instinct.berryYield = 1.25f;
            elf.instinct.staminaRegen = 1.2f;
            elf.instinct.monsterDetection = 0.8f;
            elf.instinct.maxHealth = 0.9f;
            elf.affinities.AddRange(new[] { "Tir à l'arc", "Herboristerie et potions", "Discrétion" });
            elf.heightScale = 1.07f; elf.widthScale = 0.92f;
            elf.ears = EarStyle.Elf;
            elf.beardAllowed = false;
            elf.eyeColor = C(0.2f, 0.5f, 0.3f);
            elf.skinTones.AddRange(new[] { C(0.97f, 0.9f, 0.82f), C(0.95f, 0.86f, 0.7f), C(0.88f, 0.8f, 0.72f), C(0.7f, 0.6f, 0.5f) });
            elf.hairColors.AddRange(new[] { C(0.95f, 0.9f, 0.75f), C(0.85f, 0.75f, 0.45f), C(0.8f, 0.8f, 0.85f), C(0.3f, 0.18f, 0.1f), C(0.12f, 0.1f, 0.1f) });
            elf.namePrefixes = new[] { "Ae", "Ela", "Fae", "Ili", "Lú", "Syl", "Tha", "Ny", "Elo", "Ari" };
            elf.nameSuffixes = new[] { "rion", "wen", "dil", "thas", "riel", "lith", "nor", "ëa" };
            Presets(elf, (false, 0, 0, HairStyle.Long, false, 2), (false, 3, 3, HairStyle.Ponytail, false, 1),
                         (true, 1, 1, HairStyle.Long, false, 2), (true, 2, 2, HairStyle.Long, false, 3));
            list.Add(elf);

            // ---------------------------------------------------------------- Nain
            var dwarf = Race("nain", "Nain", "",
                "Mineurs et forgerons des montagnes, les Fils de la Roche sont têtus, robustes " +
                "et fiers de tout ce qui sort de leurs mains.",
                "Instinct de la roche",
                "Ils lisent la pierre comme un livre et encaissent les coups. Courts sur pattes, " +
                "ils ne courent ni ne sautent bien.");
            dwarf.instinct.stoneYield = 1.25f;
            dwarf.instinct.maxHealth = 1.15f;
            dwarf.instinct.moveSpeed = 0.92f;
            dwarf.instinct.jumpHeight = 0.85f;
            dwarf.affinities.AddRange(new[] { "Forge de maître (objets plus solides)", "Minage profond", "Ingénierie" });
            dwarf.heightScale = 0.84f; dwarf.widthScale = 1.2f;
            dwarf.skinTones.AddRange(new[] { C(0.95f, 0.78f, 0.68f), C(0.88f, 0.66f, 0.52f), C(0.7f, 0.5f, 0.36f), C(0.52f, 0.36f, 0.26f) });
            dwarf.hairColors.AddRange(new[] { C(0.55f, 0.22f, 0.1f), C(0.3f, 0.18f, 0.1f), C(0.12f, 0.09f, 0.07f), C(0.75f, 0.6f, 0.35f), C(0.6f, 0.6f, 0.58f) });
            dwarf.namePrefixes = new[] { "Bal", "Dur", "Gim", "Thor", "Brom", "Kar", "Dag", "Hel", "Grun", "Bru" };
            dwarf.nameSuffixes = new[] { "din", "grim", "ok", "rik", "dra", "na", "bur", "ga" };
            Presets(dwarf, (false, 1, 0, HairStyle.Short, true, 1), (false, 2, 4, HairStyle.Shaved, true, 4),
                           (true, 0, 0, HairStyle.Ponytail, false, 5), (true, 3, 2, HairStyle.Long, false, 1));
            list.Add(dwarf);

            // ---------------------------------------------------------------- Orc
            var orc = Race("orc", "Orc", "",
                "Guerriers nomades des steppes, les Orcs vivent en clans où la force fait la loi " +
                "et où l'honneur se gagne au combat.",
                "Instinct guerrier",
                "Nés pour la lutte, ils frappent fort, même à mains nues. Les marchands se méfient d'eux " +
                "et leur grand corps a toujours faim.");
            orc.instinct.meleeDamage = 1.15f;
            orc.instinct.unarmedDamage = 1.5f;
            orc.instinct.maxHealth = 1.1f;
            orc.instinct.buyPrice = 1.15f;
            orc.instinct.hungerRate = 1.15f;
            orc.affinities.AddRange(new[] { "Rage du guerrier", "Armes lourdes", "Cri d'intimidation" });
            orc.heightScale = 1.08f; orc.widthScale = 1.18f;
            orc.tusks = true;
            orc.eyeColor = C(0.75f, 0.55f, 0.1f);
            orc.skinTones.AddRange(new[] { C(0.42f, 0.55f, 0.3f), C(0.35f, 0.45f, 0.28f), C(0.5f, 0.52f, 0.4f), C(0.45f, 0.47f, 0.45f), C(0.3f, 0.36f, 0.25f) });
            orc.hairColors.AddRange(new[] { C(0.08f, 0.08f, 0.08f), C(0.2f, 0.15f, 0.1f), C(0.4f, 0.12f, 0.1f) });
            orc.namePrefixes = new[] { "Gra", "Mok", "Urz", "Thr", "Gor", "Zug", "Kra", "Ruk", "Bol", "Sha" };
            orc.nameSuffixes = new[] { "k", "gash", "thak", "nok", "ga", "rak", "zag", "ur" };
            Presets(orc, (false, 0, 0, HairStyle.Ponytail, false, 1), (false, 3, 1, HairStyle.Shaved, true, 4),
                         (true, 1, 0, HairStyle.Long, false, 5), (true, 2, 2, HairStyle.Ponytail, false, 1));
            list.Add(orc);

            // ---------------------------------------------------------------- Feral (4 totems)
            const string feralLore = "Ni humains ni bêtes, les Ferals vivent selon l'instinct de leur animal totem. ";

            var wolf = Feral("feral_loup", "Loup", feralLore + "Les Loups sont des traqueurs qui ne lâchent jamais une piste.",
                "Instinct de meute", "Infatigable traqueur, il court longtemps sans s'essouffler.");
            wolf.instinct.sprintCost = 0.8f;
            wolf.instinct.maxStamina = 1.1f;
            wolf.instinct.maxHealth = 0.95f;
            wolf.affinities.AddRange(new[] { "Pistage (flair)", "Hurlement de meute", "Course d'endurance" });
            wolf.ears = EarStyle.Tall; wolf.snout = true; wolf.tail = TailStyle.Bushy;
            wolf.eyeColor = C(0.85f, 0.65f, 0.15f);
            wolf.skinTones.AddRange(new[] { C(0.45f, 0.43f, 0.4f), C(0.3f, 0.29f, 0.28f), C(0.6f, 0.55f, 0.48f), C(0.5f, 0.38f, 0.26f), C(0.88f, 0.86f, 0.82f) });
            wolf.hairColors.AddRange(new[] { C(0.2f, 0.2f, 0.2f), C(0.35f, 0.33f, 0.3f), C(0.85f, 0.85f, 0.82f), C(0.4f, 0.3f, 0.2f) });
            Presets(wolf, (false, 0, 0, HairStyle.Short, false, 1), (false, 1, 1, HairStyle.Shaved, false, 4),
                          (true, 4, 2, HairStyle.Long, false, 3), (true, 3, 3, HairStyle.Ponytail, false, 0));
            list.Add(wolf);

            var fox = Feral("feral_renard", "Renard", feralLore + "Les Renards, rusés et curieux, se faufilent partout.",
                "Instinct rusé", "Discret et malin, il passe inaperçu et trouve toujours quelque chose sur ses proies.");
            fox.instinct.lootChance = 1.3f;
            fox.instinct.monsterDetection = 0.7f;
            fox.instinct.maxHealth = 0.85f;
            fox.affinities.AddRange(new[] { "Pièges", "Crochetage", "Esquive" });
            fox.ears = EarStyle.Tall; fox.snout = true; fox.tail = TailStyle.Bushy;
            fox.tailTip = C(0.95f, 0.93f, 0.9f);
            fox.eyeColor = C(0.8f, 0.55f, 0.1f);
            fox.skinTones.AddRange(new[] { C(0.8f, 0.42f, 0.15f), C(0.7f, 0.3f, 0.1f), C(0.85f, 0.6f, 0.35f), C(0.4f, 0.35f, 0.33f), C(0.92f, 0.9f, 0.86f) });
            fox.hairColors.AddRange(new[] { C(0.6f, 0.25f, 0.08f), C(0.95f, 0.93f, 0.9f), C(0.2f, 0.15f, 0.1f) });
            Presets(fox, (false, 0, 0, HairStyle.Short, false, 2), (false, 3, 2, HairStyle.Short, false, 4),
                         (true, 1, 0, HairStyle.Long, false, 0), (true, 2, 1, HairStyle.Ponytail, false, 3));
            list.Add(fox);

            var bear = Feral("feral_ours", "Ours", feralLore + "Les Ours sont des colosses solitaires et paisibles... tant qu'on ne les provoque pas.",
                "Instinct du colosse", "Une force brute et un cuir épais. Omnivore, il adore les baies, mais il est lent et toujours affamé.");
            bear.instinct.maxHealth = 1.25f;
            bear.instinct.unarmedDamage = 1.6f;
            bear.instinct.berryYield = 1.5f;
            bear.instinct.naturalArmor = 0.05f;
            bear.instinct.moveSpeed = 0.9f;
            bear.instinct.hungerRate = 1.25f;
            bear.instinct.plantFood = 1f; // omnivore : les baies le nourrissent normalement
            bear.affinities.AddRange(new[] { "Charge dévastatrice", "Résistance au froid", "Pêche à mains nues" });
            bear.heightScale = 1.1f; bear.widthScale = 1.25f;
            bear.ears = EarStyle.Round; bear.snout = true; bear.tail = TailStyle.Short;
            bear.eyeColor = C(0.15f, 0.1f, 0.06f);
            bear.skinTones.AddRange(new[] { C(0.4f, 0.26f, 0.15f), C(0.25f, 0.17f, 0.1f), C(0.55f, 0.4f, 0.25f), C(0.12f, 0.1f, 0.09f), C(0.9f, 0.88f, 0.82f) });
            bear.hairColors.AddRange(new[] { C(0.2f, 0.13f, 0.08f), C(0.1f, 0.08f, 0.07f), C(0.5f, 0.35f, 0.2f) });
            Presets(bear, (false, 0, 0, HairStyle.Shaved, false, 1), (false, 3, 1, HairStyle.Short, false, 4),
                          (true, 2, 2, HairStyle.Short, false, 2), (true, 4, 0, HairStyle.Ponytail, false, 0));
            list.Add(bear);

            var cat = Feral("feral_chat", "Chat", feralLore + "Les Chats, indépendants et curieux, vont où bon leur semble.",
                "Instinct félin", "Souple et vif, il saute haut et voit dans le noir. Fragile, il a souvent soif.");
            cat.instinct.jumpHeight = 1.3f;
            cat.instinct.moveSpeed = 1.08f;
            cat.instinct.nightVision = 1f;
            cat.instinct.maxHealth = 0.85f;
            cat.instinct.thirstRate = 1.15f;
            cat.affinities.AddRange(new[] { "Escalade", "Acrobaties", "Attaque surprise" });
            cat.heightScale = 0.96f; cat.widthScale = 0.92f;
            cat.ears = EarStyle.Cat; cat.tail = TailStyle.Thin;
            cat.eyeColor = C(0.35f, 0.75f, 0.2f);
            cat.skinTones.AddRange(new[] { C(0.9f, 0.55f, 0.25f), C(0.2f, 0.2f, 0.22f), C(0.6f, 0.6f, 0.62f), C(0.92f, 0.9f, 0.86f), C(0.75f, 0.62f, 0.45f) });
            cat.hairColors.AddRange(new[] { C(0.7f, 0.4f, 0.15f), C(0.12f, 0.12f, 0.14f), C(0.85f, 0.85f, 0.82f), C(0.5f, 0.4f, 0.3f) });
            Presets(cat, (false, 0, 0, HairStyle.Short, false, 0), (false, 1, 1, HairStyle.Short, false, 4),
                         (true, 3, 2, HairStyle.Long, false, 3), (true, 4, 3, HairStyle.Ponytail, false, 5));
            list.Add(cat);

            // ---------------------------------------------------------------- Drakéide
            var drake = Race("drakeide", "Drakéide", "",
                "Rares descendants des dragons anciens, les Héritiers des Dragons portent des écailles et des cornes. " +
                "Les légendes disent qu'ils sentent la présence des monstres uniques.",
                "Instinct draconique",
                "Leurs écailles les protègent et la nuit ne les effraie pas. Leur sang chaud réclame beaucoup d'eau, " +
                "et leur grand corps s'essouffle plus vite.");
            drake.instinct.naturalArmor = 0.08f;
            drake.instinct.nightDamageTaken = 0.85f;
            drake.instinct.thirstRate = 1.25f;
            drake.instinct.maxStamina = 0.9f;
            drake.affinities.AddRange(new[] { "Souffle de feu", "Cœur de braise (cuisiner sans feu)", "Sens des légendes (pressentir les monstres uniques)" });
            drake.heightScale = 1.08f; drake.widthScale = 1.08f;
            drake.horns = true; drake.scales = true; drake.tail = TailStyle.Reptile;
            drake.hasHair = false; drake.beardAllowed = false;
            drake.eyeColor = C(0.95f, 0.75f, 0.15f);
            drake.skinTones.AddRange(new[] { C(0.62f, 0.18f, 0.12f), C(0.6f, 0.42f, 0.2f), C(0.18f, 0.45f, 0.3f), C(0.15f, 0.14f, 0.16f), C(0.88f, 0.84f, 0.74f) });
            drake.hairColors.Add(C(0.1f, 0.1f, 0.1f));
            drake.namePrefixes = new[] { "Ky", "Vor", "Zar", "Rha", "Sye", "Drae", "Ixa", "Tor", "Vel", "Azh" };
            drake.nameSuffixes = new[] { "thrax", "nyx", "goth", "vash", "rys", "ziir", "kar", "thas" };
            Presets(drake, (false, 0, 0, HairStyle.Shaved, false, 1), (false, 3, 0, HairStyle.Shaved, false, 4),
                           (true, 2, 0, HairStyle.Shaved, false, 0), (true, 4, 0, HairStyle.Shaved, false, 5));
            list.Add(drake);

            return list;
        }

        // ================================================================== Aides

        private static RaceData Race(string id, string name, string family, string lore, string instinctName, string instinctText)
        {
            var r = ScriptableObject.CreateInstance<RaceData>();
            r.name = "Race - " + name;
            r.id = id;
            r.displayName = name;
            r.family = family;
            r.lore = lore;
            r.instinctName = instinctName;
            r.instinctText = instinctText;
            r.instinct = new RaceInstinct();
            return r;
        }

        /// <summary>Traits communs à tous les Ferals : carnivores et nyctalopes.</summary>
        private static RaceData Feral(string id, string totem, string lore, string instinctName, string instinctText)
        {
            var r = Race(id, totem, "Feral", lore, instinctName,
                instinctText + " Comme tous les Ferals : carnivore et meilleure vue la nuit.");
            r.instinct.meatFood = 1.3f;
            r.instinct.plantFood = 0.7f;
            r.instinct.nightVision = 0.5f;
            r.beardAllowed = false;
            r.namePrefixes = new[] { "Fen", "Ru", "Kai", "Ash", "Mi", "Tor", "Lyn", "Vex", "Bri", "Sha" };
            r.nameSuffixes = new[] { "ra", "ko", "wyn", "ka", "rr", "li", "sha", "ro" };
            return r;
        }

        /// <summary>
        /// Les 4 modèles par défaut : (féminin, n° de peau, n° de cheveux, coiffure, barbe, n° de tunique).
        /// Deux modèles Homme et deux modèles Femme ; le joueur peut ensuite tout retoucher.
        /// </summary>
        private static void Presets(RaceData race, params (bool feminine, int skin, int hair, HairStyle style, bool beard, int outfit)[] presets)
        {
            int m = 0, f = 0;
            foreach (var p in presets)
            {
                race.presets.Add(new CharacterAppearance
                {
                    presetName = p.feminine ? $"Femme {++f}" : $"Homme {++m}",
                    feminine = p.feminine,
                    skin = race.skinTones[Mathf.Clamp(p.skin, 0, race.skinTones.Count - 1)],
                    hair = race.hairColors[Mathf.Clamp(p.hair, 0, race.hairColors.Count - 1)],
                    hairStyle = race.hasHair ? p.style : HairStyle.Shaved,
                    beard = p.beard && race.beardAllowed,
                    outfit = OutfitColors[Mathf.Clamp(p.outfit, 0, OutfitColors.Length - 1)],
                    pants = PantsColors[(m + f) % PantsColors.Length],
                    height = 1f,
                });
            }
        }

        private static Color C(float r, float g, float b) => new Color(r, g, b);
    }
}
