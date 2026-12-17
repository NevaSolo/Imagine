using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Tout le contenu du prototype (objets, recettes, bâtiments, boutique) créé PAR CODE,
    /// pour que la scène de test fonctionne sans préparer un seul asset.
    ///
    /// Quand tu seras à l'aise : crée les mêmes objets en assets (Create > IMAGINE > ...)
    /// et glisse-les dans les composants du joueur via l'Inspector. C'est la méthode "normale"
    /// dans Unity, et elle permet de tout équilibrer sans toucher au code.
    /// </summary>
    public class GameContent
    {
        // Ressources
        public ItemData Wood, Stone, IronOre, IronIngot, Leather, Fang, Crystal, Gold;
        // Outils & armes
        public ItemData StoneAxe, StonePickaxe, WoodenClub, IronSword, IronPickaxe;
        // Armure & consommables
        public ItemData LeatherArmor, Bandage, HealingPotion;
        // Nourriture & boisson (phase 4)
        public ItemData Berries, RawMeat, CookedMeat, WaterFlask;
        public ItemData Vegetables, Eggs, Milk;
        // Armes UNIQUES (un seul exemplaire au monde)
        public ItemData FenrirFang, GuardianBlade;
        // Herboristerie : plantes et remèdes (Ysolde, voir Apothecary)
        public ItemData SilverLeaf, BitterRoot, MoonFlower;
        public ItemData VigorTea, Salve, Antidote, NightElixir;
        // Chasse : arc, flèches, produits du camp des chasseurs (Rurik, voir HuntingCamp)
        public ItemData HuntingBow, Arrow, Jerky, TannedLeather, Antler, ReinforcedArmor;
        // Monstres (voir CreateMonsterLoot)
        public ItemData BoarTusk, BearPelt, BearClaw, Silk, VenomGland, Bone, Torch, BearCoat, GrondeferTusk, VenomFang;

        // Bâtiments
        public BuildingData WoodFloor, WoodWall, Campfire, Workbench, Forge, Chest;

        public readonly List<ItemData> Items = new List<ItemData>();
        public readonly List<RecipeData> Recipes = new List<RecipeData>();
        /// <summary>Recettes que le joueur ne connaît PAS au départ : l'herboriste ou le chasseur peuvent les lui apprendre.</summary>
        public readonly List<RecipeData> LearnableRecipes = new List<RecipeData>();
        public RecipeData TeaRecipe, SalveRecipe, JerkyRecipe;
        public readonly List<BuildingData> Buildings = new List<BuildingData>();
        public readonly List<Merchant.ShopEntry> ShopStock = new List<Merchant.ShopEntry>();

        private static readonly Color WoodColor = new Color(0.55f, 0.36f, 0.2f);
        private static readonly Color DarkWoodColor = new Color(0.4f, 0.26f, 0.14f);
        private static readonly Color StoneColor = new Color(0.55f, 0.55f, 0.55f);
        private static readonly Color IronColor = new Color(0.75f, 0.77f, 0.8f);

        public static GameContent CreateDefault(Transform templateRoot)
        {
            var content = new GameContent();
            content.CreateItems();
            content.CreateRecipes();
            content.CreateBuildings(templateRoot);
            content.CreateShop();
            content.RegisterAll();
            return content;
        }

        // ------------------------------------------------------------------ Objets

        private void CreateItems()
        {
            Wood = Item("bois", "Bois", "Coupé dans les arbres de la forêt.", ItemCategory.Resource, WoodColor, 2);
            Stone = Item("pierre", "Pierre", "Ramassée au sol ou extraite des rochers.", ItemCategory.Resource, StoneColor, 1);
            IronOre = Item("minerai_fer", "Minerai de fer", "Se trouve dans la carrière, loin du village. Pioche requise.",
                           ItemCategory.Resource, new Color(0.72f, 0.42f, 0.25f), 6);
            IronIngot = Item("lingot_fer", "Lingot de fer", "Fondu à la forge.", ItemCategory.Resource, IronColor, 15);
            Leather = Item("cuir", "Cuir", "Récupéré sur les loups.", ItemCategory.Resource, new Color(0.45f, 0.3f, 0.2f), 5);
            Fang = Item("croc", "Croc de loup", "Un trophée. Utile pour l'armure.", ItemCategory.Resource, new Color(0.95f, 0.93f, 0.85f), 4);
            Crystal = Item("cristal", "Cristal ancien", "Ressource rare gardée par le Golem. Pioche en fer requise. Les anciens racontent qu'un autel, " +
                           "caché tout au sud-ouest au-delà des rochers, en réclame trois...",
                           ItemCategory.Resource, new Color(0.3f, 0.9f, 1f), 40);
            Gold = Item("or", "Pièce d'or", "La monnaie du village.", ItemCategory.Currency, new Color(1f, 0.83f, 0.25f), 0, 9999);

            // Formes simples utilisées au sol et en main (voir ModelFactory).
            Wood.shape = ItemShape.Log;
            Stone.shape = ItemShape.Rock;
            IronOre.shape = ItemShape.Ore;
            IronIngot.shape = ItemShape.Ingot;
            Leather.shape = ItemShape.Hide;
            Fang.shape = ItemShape.Fang;
            Crystal.shape = ItemShape.Crystal;

            // Le dernier nombre = durabilité (nombre de coups avant de casser).
            StoneAxe = Tool("hache_pierre", "Hache en pierre", ToolType.Axe, 1, 9f, 1.8f, 0.7f, StoneColor, 8, 60);
            StonePickaxe = Tool("pioche_pierre", "Pioche en pierre", ToolType.Pickaxe, 1, 8f, 1.8f, 0.75f, StoneColor, 8, 60);
            IronPickaxe = Tool("pioche_fer", "Pioche en fer", ToolType.Pickaxe, 2, 14f, 1.9f, 0.65f, IronColor, 40, 200);

            WoodenClub = Weapon("massue_bois", "Massue en bois", 14f, 2f, 0.85f, DarkWoodColor, 10, 80);
            IronSword = Weapon("epee_fer", "Épée en fer", 28f, 2.3f, 0.6f, IronColor, 50, 220);

            LeatherArmor = Item("armure_cuir", "Armure de cuir", "Réduit les dégâts reçus de 25 %.",
                                ItemCategory.Armor, new Color(0.5f, 0.33f, 0.2f), 30, 1);
            LeatherArmor.armor = 0.25f;
            LeatherArmor.maxDurability = 100; // coups reçus

            Bandage = Item("bandage", "Bandage", "Rend 20 PV.", ItemCategory.Consumable, new Color(0.95f, 0.95f, 0.9f), 3, 20);
            Bandage.healAmount = 20f;
            HealingPotion = Item("potion_soin", "Potion de soin", "Rend 60 PV.", ItemCategory.Consumable, new Color(0.9f, 0.15f, 0.3f), 15, 10);
            HealingPotion.healAmount = 60f;

            // Nourriture & boisson
            Berries = Item("baies", "Baies sauvages", "Un petit en-cas cueilli dans les buissons.",
                           ItemCategory.Consumable, new Color(0.7f, 0.1f, 0.35f), 1, 40);
            Berries.hungerRestore = 10f;
            Berries.thirstRestore = 3f;
            RawMeat = Item("viande_crue", "Viande crue", "À cuire sur un feu de camp.",
                           ItemCategory.Consumable, new Color(0.85f, 0.35f, 0.35f), 3, 20);
            RawMeat.hungerRestore = 6f;
            CookedMeat = Item("viande_cuite", "Viande cuite", "Nourrissante. Rend aussi un peu de vie.",
                              ItemCategory.Consumable, new Color(0.55f, 0.3f, 0.15f), 8, 20);
            CookedMeat.hungerRestore = 35f;
            CookedMeat.healAmount = 10f;
            WaterFlask = Item("gourde_eau", "Gourde d'eau", "De l'eau pour la route.",
                              ItemCategory.Consumable, new Color(0.3f, 0.6f, 0.95f), 4, 10);
            WaterFlask.thirstRestore = 45f;
            Vegetables = Item("legumes", "Légumes du champ", "Carottes, choux et navets du champ de Hugo. L'auberge en fait sa soupe.",
                              ItemCategory.Consumable, new Color(0.9f, 0.5f, 0.15f), 2, 30);
            Vegetables.hungerRestore = 14f;
            Vegetables.thirstRestore = 4f;
            Eggs = Item("oeufs", "Œufs frais", "Pondus par les poules de Hugo. Gaspard en fait des omelettes.",
                        ItemCategory.Consumable, new Color(0.95f, 0.9f, 0.78f), 3, 24);
            Eggs.hungerRestore = 12f;
            Milk = Item("lait", "Lait de Brune", "Le lait de la vache de Hugo, trait le matin.",
                        ItemCategory.Consumable, new Color(0.97f, 0.97f, 0.94f), 4, 10);
            Milk.hungerRestore = 8f;
            Milk.thirstRestore = 25f;

            WoodenClub.shape = ItemShape.Club;
            Bandage.shape = ItemShape.Bandage;
            Berries.shape = ItemShape.Berries;
            Vegetables.shape = ItemShape.Berries;
            Eggs.shape = ItemShape.Berries;
            Milk.shape = ItemShape.Flask;
            RawMeat.shape = ItemShape.Meat;
            CookedMeat.shape = ItemShape.Meat;
            WaterFlask.shape = ItemShape.Flask;

            // Armes uniques : incassables (maxDurability = 0), impossibles à fabriquer ou acheter.
            FenrirFang = Weapon("unique_croc_fenrir", "Croc de Fenrir", 38f, 2.1f, 0.4f, new Color(0.45f, 0.15f, 0.75f), 0, 0);
            FenrirFang.isUnique = true;
            FenrirFang.shape = ItemShape.Dagger;
            FenrirFang.description = "Une dague taillée dans le croc du Loup d'Ombre. Frappe aussi vite que l'éclair.";
            FenrirFang.lore = "Fenrir ne chassait que les nuits sans lune. Celui qui porte son croc ne craint plus l'obscurité.";

            GuardianBlade = Weapon("unique_lame_gardien", "Lame du Gardien de Cristal", 65f, 2.7f, 0.75f, new Color(0.35f, 0.95f, 1f), 0, 0);
            GuardianBlade.isUnique = true;
            GuardianBlade.description = "Une épée de cristal vivant, arrachée au Gardien de l'autel oublié.";
            GuardianBlade.lore = "Forgée avant le village, avant les rois. Elle ne choisit qu'un seul porteur.";

            CreateHerbs();
            CreateHunting();
            CreateMonsterLoot();
        }

        // L'arc, les flèches et ce que produit le camp des chasseurs.
        /// <summary>Le butin des nouveaux monstres, la torche, le manteau d'ours et les deux armes uniques.</summary>
        private void CreateMonsterLoot()
        {
            BoarTusk = Item("defense_sanglier", "Défense de sanglier", "Une défense recourbée. Un trophée de chasse, et de quoi armer une lance.",
                            ItemCategory.Resource, new Color(0.93f, 0.9f, 0.8f), 6);
            BoarTusk.shape = ItemShape.Fang;
            BearPelt = Item("peau_ours", "Peau d'ours", "Épaisse et chaude. On en fait un manteau qui arrête les griffes.",
                            ItemCategory.Resource, new Color(0.3f, 0.2f, 0.12f), 20, 10);
            BearPelt.shape = ItemShape.Hide;
            BearClaw = Item("griffe_ours", "Griffe d'ours", "Longue comme un doigt. Un trophée.",
                            ItemCategory.Resource, new Color(0.15f, 0.13f, 0.12f), 8);
            BearClaw.shape = ItemShape.Fang;
            Silk = Item("soie_araignee", "Soie d'araignée", "Plus solide que la corde. Torches, bandages...",
                        ItemCategory.Resource, new Color(0.92f, 0.92f, 0.95f), 4);
            VenomGland = Item("glande_venin", "Glande à venin", "Prise sur une araignée géante. Les herboristes en font des antidotes... ou des poisons.",
                              ItemCategory.Resource, new Color(0.45f, 0.75f, 0.3f), 10, 20);
            VenomGland.shape = ItemShape.Herb;
            Bone = Item("os", "Vieil os", "Un os jauni, ramassé dans les ruines.", ItemCategory.Resource, new Color(0.88f, 0.86f, 0.78f), 1);
            Bone.shape = ItemShape.Fang;
            Torch = Item("torche", "Torche", "Du bois et de la soie d'araignée enduite de résine. Brûle ce qui doit l'être.",
                         ItemCategory.Resource, new Color(0.95f, 0.55f, 0.2f), 3, 10);
            Torch.shape = ItemShape.Log;

            BearCoat = Item("manteau_ours", "Manteau en peau d'ours", "Lourd mais solide. Réduit les dégâts reçus de 40 %.",
                            ItemCategory.Armor, new Color(0.32f, 0.22f, 0.14f), 110, 1);
            BearCoat.armor = 0.4f;
            BearCoat.maxDurability = 200;
            BearCoat.shape = ItemShape.Armor;

            // Armes uniques des deux nouveaux monstres légendaires.
            GrondeferTusk = Weapon("unique_defense_grondefer", "Défense de Grondefer", 52f, 3.2f, 1f, new Color(0.95f, 0.9f, 0.75f), 0, 0);
            GrondeferTusk.isUnique = true;
            GrondeferTusk.shape = ItemShape.Sword;
            GrondeferTusk.knockback = 6f;
            GrondeferTusk.description = "Une lance taillée dans la défense du Roi Sanglier. Chaque coup renverse.";
            GrondeferTusk.lore = "Grondefer brisait les chênes d'un coup de tête. Sa défense a gardé cette force.";
            VenomFang = Weapon("unique_croc_venin", "Croc-Venin", 30f, 2f, 0.45f, new Color(0.45f, 0.85f, 0.3f), 0, 0);
            VenomFang.isUnique = true;
            VenomFang.shape = ItemShape.Dagger;
            VenomFang.poisonDamage = 5f;
            VenomFang.poisonSeconds = 6f;
            VenomFang.description = "Une dague taillée dans le crochet de la Reine Tisseuse. Sa blessure empoisonne.";
            VenomFang.lore = "Le venin ne sèche jamais sur sa lame.";
        }

        private void CreateHunting()
        {
            Arrow = Item("fleche", "Flèche", "Munition de l'arc. Une flèche ratée peut se ramasser... une fois sur deux.",
                         ItemCategory.Resource, new Color(0.85f, 0.85f, 0.8f), 1, 99);
            Arrow.shape = ItemShape.Arrow;

            // Arme à distance : moins de dégâts et plus lente qu'une épée, mais on touche de loin (gibier qui fuit, loups).
            HuntingBow = Weapon("arc_chasse", "Arc de chasse", 22f, 2f, 1.1f, new Color(0.5f, 0.33f, 0.18f), 40, 150);
            HuntingBow.description = "Arme à distance : 22 dégâts par flèche. Clic gauche : tirer vers le centre de l'écran (consomme une flèche).";
            HuntingBow.isRanged = true;
            HuntingBow.ammo = Arrow;
            HuntingBow.projectileSpeed = 38f;
            HuntingBow.maxRange = 45f;
            HuntingBow.shape = ItemShape.Bow;

            Jerky = Item("viande_sechee", "Viande séchée", "Fumée au camp des chasseurs. Très nourrissante, se garde longtemps : idéale pour les longues routes.",
                         ItemCategory.Consumable, new Color(0.45f, 0.2f, 0.15f), 9, 30);
            Jerky.hungerRestore = 30f;
            Jerky.healAmount = 5f;
            Jerky.shape = ItemShape.Meat;

            TannedLeather = Item("cuir_tanne", "Cuir tanné", "Une peau grattée, tannée et assouplie par le chasseur. Bien plus solide que le cuir brut.",
                                 ItemCategory.Resource, new Color(0.62f, 0.44f, 0.28f), 12);
            TannedLeather.shape = ItemShape.Hide;

            Antler = Item("bois_cerf", "Bois de cerf", "Un trophée de chasse. Le chasseur le rachète bien.",
                          ItemCategory.Resource, new Color(0.82f, 0.74f, 0.6f), 10);
            Antler.shape = ItemShape.Fang;

            ReinforcedArmor = Item("armure_cuir_renforcee", "Armure de cuir renforcée", "Cuir tanné renforcé de crocs et de bois de cerf. Réduit les dégâts reçus de 35 %.",
                                   ItemCategory.Armor, new Color(0.55f, 0.38f, 0.22f), 70, 1);
            ReinforcedArmor.armor = 0.35f;
            ReinforcedArmor.maxDurability = 160;
        }

        // Plantes à cueillir et remèdes de l'herboriste (les bonus sont dans PlayerBuffs.Create).
        private void CreateHerbs()
        {
            SilverLeaf = Item("feuille_argent", "Feuille d'argent", "Pousse à l'orée de la forêt. La base de presque tous les remèdes.",
                              ItemCategory.Resource, new Color(0.72f, 0.82f, 0.75f), 3);
            BitterRoot = Item("racine_amere", "Racine amère", "Pousse entre les rochers de la carrière, là où rôdent les loups.",
                              ItemCategory.Resource, new Color(0.55f, 0.35f, 0.2f), 6);
            MoonFlower = Item("fleur_lune", "Fleur de lune", "Rare. Ne s'ouvre que la nuit, près des ruines du nord.",
                              ItemCategory.Resource, new Color(0.75f, 0.8f, 1f), 25);
            SilverLeaf.shape = ItemShape.Herb;
            BitterRoot.shape = ItemShape.Herb;
            MoonFlower.shape = ItemShape.Herb;

            VigorTea = Item("tisane_vigueur", "Tisane de vigueur", "Endurance +50 % de récupération pendant 12 h.",
                            ItemCategory.Consumable, new Color(0.85f, 0.75f, 0.3f), 10, 10);
            VigorTea.thirstRestore = 20f;
            VigorTea.buffId = "vigueur";
            VigorTea.buffHours = 12f;
            VigorTea.shape = ItemShape.Flask;

            Salve = Item("onguent", "Onguent", "Rend 15 PV, puis la vie remonte doucement pendant 6 h.",
                         ItemCategory.Consumable, new Color(0.6f, 0.8f, 0.5f), 14, 10);
            Salve.healAmount = 15f;
            Salve.buffId = "onguent";
            Salve.buffHours = 6f;
            Salve.shape = ItemShape.Bandage;

            Antidote = Item("antidote", "Antidote", "Guérit le poison et en protège pendant 4 h.",
                            ItemCategory.Consumable, new Color(0.35f, 0.8f, 0.55f), 18, 10);
            Antidote.curesPoison = true;
            Antidote.buffId = "antidote";
            Antidote.buffHours = 4f;
            Antidote.shape = ItemShape.Potion;

            NightElixir = Item("elixir_nuit", "Élixir de nuit", "Pendant 8 h : on voit mieux la nuit et les monstres vous repèrent deux fois moins loin.",
                               ItemCategory.Consumable, new Color(0.45f, 0.5f, 0.95f), 45, 5);
            NightElixir.buffId = "elixir_nuit";
            NightElixir.buffHours = 8f;
            NightElixir.shape = ItemShape.Potion;
        }

        private ItemData Item(string id, string name, string description, ItemCategory category,
                              Color color, int value, int maxStack = 99)
        {
            var item = ScriptableObject.CreateInstance<ItemData>();
            item.name = id;
            item.id = id;
            item.displayName = name;
            item.description = description;
            item.category = category;
            item.worldColor = color;
            item.value = value;
            item.maxStack = maxStack;
            Items.Add(item);
            return item;
        }

        private ItemData Tool(string id, string name, ToolType tool, int tier, float damage, float range,
                              float cooldown, Color color, int value, int durability)
        {
            var item = Item(id, name, $"{ItemData.ToolName(tool)} de niveau {tier}.", ItemCategory.Tool, color, value, 1);
            item.maxDurability = durability;
            item.toolType = tool;
            item.toolTier = tier;
            item.damage = damage;
            item.attackRange = range;
            item.attackCooldown = cooldown;
            return item;
        }

        private ItemData Weapon(string id, string name, float damage, float range, float cooldown, Color color, int value, int durability)
        {
            var item = Item(id, name, $"Arme : {damage} dégâts.", ItemCategory.Weapon, color, value, 1);
            item.maxDurability = durability;
            item.damage = damage;
            item.attackRange = range;
            item.attackCooldown = cooldown;
            return item;
        }

        // ------------------------------------------------------------------ Recettes

        private void CreateRecipes()
        {
            // À la main : le tout début de la progression.
            Recipe(StoneAxe, 1, CraftingStationType.None, A(Wood, 3), A(Stone, 2));
            Recipe(StonePickaxe, 1, CraftingStationType.None, A(Wood, 3), A(Stone, 3));
            Recipe(WoodenClub, 1, CraftingStationType.None, A(Wood, 6));
            Recipe(Bandage, 2, CraftingStationType.None, A(Leather, 1));

            // Forge et établi : nécessitent d'aller au village (ou d'en construire).
            Recipe(IronIngot, 1, CraftingStationType.Forge, A(IronOre, 2), A(Wood, 1));
            Recipe(IronSword, 1, CraftingStationType.Workbench, A(IronIngot, 3), A(Wood, 2));
            Recipe(IronPickaxe, 1, CraftingStationType.Workbench, A(IronIngot, 3), A(Wood, 2));
            Recipe(LeatherArmor, 1, CraftingStationType.Workbench, A(Leather, 6), A(Fang, 2));

            // Cuisine (phase 4) : au feu de camp.
            Recipe(CookedMeat, 1, CraftingStationType.Campfire, A(RawMeat, 1), A(Wood, 1));

            // Chasse : des flèches à la main, l'arc et l'armure renforcée à l'établi.
            Recipe(Arrow, 4, CraftingStationType.None, A(Wood, 1), A(Stone, 1));
            Recipe(HuntingBow, 1, CraftingStationType.Workbench, A(Wood, 4), A(TannedLeather, 1));
            Recipe(ReinforcedArmor, 1, CraftingStationType.Workbench, A(TannedLeather, 4), A(Fang, 2), A(Antler, 1));

            // Butin des monstres.
            Recipe(Torch, 1, CraftingStationType.None, A(Wood, 1), A(Silk, 1));
            Recipe(Bandage, 3, CraftingStationType.None, A(Silk, 2));
            Recipe(BearCoat, 1, CraftingStationType.Workbench, A(BearPelt, 2), A(Leather, 2), A(BearClaw, 1));

            // Herboristerie : le joueur ne les connaît pas, l'herboriste les lui apprend (voir Apothecary.Teach).
            TeaRecipe = Recipe(VigorTea, 1, CraftingStationType.Campfire, A(SilverLeaf, 3), A(WaterFlask, 1));
            SalveRecipe = Recipe(Salve, 1, CraftingStationType.Workbench, A(SilverLeaf, 2), A(BitterRoot, 1));
            // Chasse : le chasseur apprend à fumer la viande au feu de camp (voir HuntingCamp.Teach).
            JerkyRecipe = Recipe(Jerky, 2, CraftingStationType.Campfire, A(RawMeat, 2), A(Wood, 1));
            foreach (var r in new[] { TeaRecipe, SalveRecipe, JerkyRecipe })
            {
                Recipes.Remove(r);
                LearnableRecipes.Add(r);
            }
        }

        private RecipeData Recipe(ItemData result, int amount, CraftingStationType station, params ItemAmount[] ingredients)
        {
            var recipe = ScriptableObject.CreateInstance<RecipeData>();
            recipe.name = "Recette_" + result.id;
            recipe.result = result;
            recipe.resultAmount = amount;
            recipe.requiredStation = station;
            recipe.ingredients = new List<ItemAmount>(ingredients);
            Recipes.Add(recipe);
            return recipe;
        }

        private static ItemAmount A(ItemData item, int amount) => new ItemAmount(item, amount);

        // ------------------------------------------------------------------ Bâtiments

        private void CreateBuildings(Transform templateRoot)
        {
            // Chaque bâtiment a un "modèle" caché (désactivé) qu'on duplique quand on construit.
            // Le pivot de chaque modèle est AU SOL.

            // Sol en bois
            var floor = NewTemplate("Sol en bois", templateRoot);
            Visuals.Primitive(PrimitiveType.Cube, "Plancher", floor.transform, new Vector3(0, 0.1f, 0), new Vector3(2, 0.2f, 2), WoodColor);
            WoodFloor = Building("sol_bois", "Sol en bois", floor, new Vector3(2, 0.2f, 2), A(Wood, 3));

            // Mur en bois
            var wall = NewTemplate("Mur en bois", templateRoot);
            Visuals.Primitive(PrimitiveType.Cube, "Planches", wall.transform, new Vector3(0, 1.25f, 0), new Vector3(2, 2.5f, 0.2f), WoodColor);
            WoodWall = Building("mur_bois", "Mur en bois", wall, new Vector3(2, 2.5f, 0.2f), A(Wood, 4));

            // Feu de camp (avec une vraie lumière !)
            var fire = NewTemplate("Feu de camp", templateRoot);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f * Mathf.Deg2Rad;
                Visuals.Primitive(PrimitiveType.Sphere, "Pierre", fire.transform,
                                  new Vector3(Mathf.Cos(angle) * 0.5f, 0.1f, Mathf.Sin(angle) * 0.5f), Vector3.one * 0.3f, StoneColor);
            }
            var log1 = Visuals.Primitive(PrimitiveType.Cube, "Bûche", fire.transform, new Vector3(0, 0.12f, 0), new Vector3(0.8f, 0.12f, 0.12f), DarkWoodColor, false);
            log1.transform.localRotation = Quaternion.Euler(0, 45, 0);
            var log2 = Visuals.Primitive(PrimitiveType.Cube, "Bûche", fire.transform, new Vector3(0, 0.12f, 0), new Vector3(0.8f, 0.12f, 0.12f), DarkWoodColor, false);
            log2.transform.localRotation = Quaternion.Euler(0, -45, 0);
            Visuals.Primitive(PrimitiveType.Cube, "Flammes", fire.transform, new Vector3(0, 0.35f, 0), new Vector3(0.25f, 0.4f, 0.25f), new Color(1f, 0.55f, 0.1f), false);
            var lightGo = new GameObject("Lumière");
            lightGo.transform.SetParent(fire.transform, false);
            lightGo.transform.localPosition = new Vector3(0, 1f, 0);
            HdrpLighting.AddPointLight(lightGo, new Color(1f, 0.6f, 0.25f), 10f, 1200f); // lumens (HDRP)
            fire.AddComponent<CraftingStation>().type = CraftingStationType.Campfire; // on y cuisine
            Campfire = Building("feu_camp", "Feu de camp", fire, new Vector3(1.3f, 0.5f, 1.3f), A(Wood, 2), A(Stone, 5));

            // Établi (station de fabrication)
            var bench = NewTemplate("Établi", templateRoot);
            Visuals.Primitive(PrimitiveType.Cube, "Plateau", bench.transform, new Vector3(0, 0.9f, 0), new Vector3(1.6f, 0.12f, 0.8f), WoodColor);
            foreach (var x in new[] { -0.7f, 0.7f })
                foreach (var z in new[] { -0.3f, 0.3f })
                    Visuals.Primitive(PrimitiveType.Cube, "Pied", bench.transform, new Vector3(x, 0.42f, z), new Vector3(0.1f, 0.84f, 0.1f), DarkWoodColor);
            Visuals.Primitive(PrimitiveType.Cube, "Outils", bench.transform, new Vector3(0.3f, 1f, 0), new Vector3(0.4f, 0.08f, 0.15f), IronColor, false);
            bench.AddComponent<CraftingStation>().type = CraftingStationType.Workbench;
            Workbench = Building("etabli", "Établi", bench, new Vector3(1.6f, 1f, 0.8f), A(Wood, 6), A(Stone, 2));

            // Forge (station de fabrication)
            var forge = NewTemplate("Forge", templateRoot);
            Visuals.Primitive(PrimitiveType.Cube, "Foyer", forge.transform, new Vector3(0, 0.6f, 0), new Vector3(1.5f, 1.2f, 1.5f), new Color(0.3f, 0.3f, 0.32f));
            Visuals.Primitive(PrimitiveType.Cube, "Braises", forge.transform, new Vector3(0, 1.22f, 0), new Vector3(0.9f, 0.06f, 0.9f), new Color(1f, 0.4f, 0.05f), false);
            Visuals.Primitive(PrimitiveType.Cylinder, "Cheminée", forge.transform, new Vector3(0.5f, 1.9f, 0.5f), new Vector3(0.35f, 0.7f, 0.35f), new Color(0.25f, 0.25f, 0.27f), false);
            forge.AddComponent<CraftingStation>().type = CraftingStationType.Forge;
            Forge = Building("forge", "Forge", forge, new Vector3(1.5f, 1.5f, 1.5f), A(Stone, 10), A(Wood, 4));

            CreateChest(templateRoot);
        }

        private void CreateChest(Transform templateRoot)
        {
            // Coffre (phase 4) : un Inventory + StorageChest sur le modèle.
            var chest = NewTemplate("Coffre", templateRoot);
            Visuals.Primitive(PrimitiveType.Cube, "Caisse", chest.transform, new Vector3(0, 0.35f, 0), new Vector3(1.2f, 0.7f, 0.7f), WoodColor);
            Visuals.Primitive(PrimitiveType.Cube, "Couvercle", chest.transform, new Vector3(0, 0.75f, 0), new Vector3(1.25f, 0.12f, 0.75f), DarkWoodColor, false);
            Visuals.Primitive(PrimitiveType.Cube, "Serrure", chest.transform, new Vector3(0, 0.6f, 0.36f), new Vector3(0.15f, 0.18f, 0.04f), IronColor, false);
            chest.AddComponent<Inventory>().Resize(16);
            chest.AddComponent<StorageChest>().chestName = "Coffre";
            Chest = Building("coffre", "Coffre", chest, new Vector3(1.25f, 0.8f, 0.75f), A(Wood, 8), A(Stone, 2));
        }

        private void RegisterAll()
        {
            // Pour que la sauvegarde retrouve chaque objet/bâtiment par son id.
            foreach (var item in Items) ContentRegistry.Register(item);
            foreach (var b in Buildings) ContentRegistry.Register(b);
        }

        private static GameObject NewTemplate(string name, Transform root)
        {
            var go = new GameObject("Modèle - " + name);
            go.transform.SetParent(root, false);
            go.SetActive(false); // désactivé : invisible et ses scripts ne tournent pas
            return go;
        }

        private BuildingData Building(string id, string name, GameObject template, Vector3 size, params ItemAmount[] cost)
        {
            var data = ScriptableObject.CreateInstance<BuildingData>();
            data.name = "Batiment_" + id;
            data.id = id;
            data.displayName = name;
            data.prefab = template;
            data.size = size;
            data.cost = new List<ItemAmount>(cost);
            Buildings.Add(data);
            return data;
        }

        // ------------------------------------------------------------------ Boutique

        private void CreateShop()
        {
            // Stock réel : quantité de départ / quantité quand l'étal est plein.
            // Le marchand repart chercher de la marchandise quand il en manque trop (voir MerchantBrain).
            ShopStock.Add(new Merchant.ShopEntry { item = HealingPotion, price = 25, quantity = 3, maxQuantity = 5 });
            ShopStock.Add(new Merchant.ShopEntry { item = StoneAxe, price = 12, quantity = 2, maxQuantity = 4 });
            ShopStock.Add(new Merchant.ShopEntry { item = StonePickaxe, price = 12, quantity = 2, maxQuantity = 4 });
            ShopStock.Add(new Merchant.ShopEntry { item = IronIngot, price = 30, quantity = 3, maxQuantity = 6 });
            ShopStock.Add(new Merchant.ShopEntry { item = WaterFlask, price = 6, quantity = 5, maxQuantity = 8 });
            ShopStock.Add(new Merchant.ShopEntry { item = CookedMeat, price = 12, quantity = 4, maxQuantity = 8 });
        }
    }
}
