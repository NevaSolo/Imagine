using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Génère une scène de test JOUABLE au lancement (Play), sans aucun asset :
    ///   - un village (maisons, marché, établi, forge, feu de camp) ;
    ///   - une forêt à l'est (arbres, rochers, loups) ;
    ///   - une carrière au nord-ouest (minerai de fer, loups) ;
    ///   - des ruines au nord, très loin (cristaux gardés par un Golem très puissant) ;
    ///   - le joueur, la caméra et l'interface.
    ///
    /// Utilisation : un GameObject vide + ce script dans une scène, puis Play.
    /// (Le menu IMAGINE > Créer la scène de test le fait pour toi.)
    ///
    /// Quand tu construiras ton vrai monde (Terrain, modèles 3D, prefabs), tu n'auras plus
    /// besoin de ce script : il sert d'exemple de COMMENT assembler les composants.
    /// </summary>
    public class TestSceneBuilder : MonoBehaviour
    {
        public int seed = 12345;
        public bool buildOnAwake = true;

        public GameContent Content { get; private set; }

        private Transform world;
        private EnvironmentPalette palette; // décor Book of the Dead (peut être absent)
        private WorldTerrain ground;        // null = sol simple (plan vert)

        // Emplacements des zones
        private static readonly Vector3 VillageCenter = Vector3.zero;
        private static readonly Vector3 ForestCenter = new Vector3(45f, 0f, 10f);
        private static readonly Vector3 QuarryCenter = new Vector3(-50f, 0f, 45f);
        private static readonly Vector3 RuinsCenter = new Vector3(0f, 0f, 115f);
        private static readonly Vector3 PlayerSpawn = new Vector3(0f, 0.1f, -6f);

        // Couleurs
        private static readonly Color Grass = new Color(0.32f, 0.5f, 0.25f);
        private static readonly Color Dirt = new Color(0.5f, 0.42f, 0.3f);
        private static readonly Color Plaster = new Color(0.85f, 0.8f, 0.68f);
        private static readonly Color Roof = new Color(0.55f, 0.22f, 0.15f);
        private static readonly Color Wood = new Color(0.55f, 0.36f, 0.2f);
        private static readonly Color Rock = new Color(0.52f, 0.52f, 0.5f);
        private static readonly Color AncientStone = new Color(0.45f, 0.5f, 0.55f);

        private void Awake()
        {
            if (buildOnAwake) Build();
        }

        public void Build()
        {
            Random.InitState(seed);
            world = new GameObject("Monde (généré)").transform;
            var templates = new GameObject("Modèles de bâtiments (cachés)").transform;

            Content = GameContent.CreateDefault(templates);

            SetupLighting();
            CreateGround();
            CreateVillage();
            CreateForest();
            CreateQuarry();
            CreateRuins();
            CreatePaths();
            CreateSurvivalSpots();
            CreatePlayer();
            CreateMonsters();
            CreateHUD();
            CreateManagers();
            CreateUniqueEvents();
            ground?.Apply();
            CreateBackdropForest();

            // Objets uniques restés au sol lors d'une partie précédente : ils reviennent à leur place.
            WorldState.RespawnGroundItems();

            MessageLog.Add("Bienvenue dans IMAGINE ! Vous n'avez rien... pour l'instant.", new Color(1f, 0.9f, 0.6f));
            MessageLog.Add("1) Ramassez du bois et des pierres au sol avec [E].");
            MessageLog.Add("2) Ouvrez la fabrication [C] : fabriquez une hache et une pioche.");
            MessageLog.Add("3) Surveillez faim et soif : baies, viande cuite au feu, eau du puits.");
            MessageLog.Add("4) Forêt à l'est, carrière au nord-ouest. Ruines au nord : TRÈS dangereuses (surtout la nuit).");
        }

        // ------------------------------------------------------------------ Environnement

        private void SetupLighting()
        {
            if (FindFirstObjectByType<Light>() == null)
            {
                // HDRP : intensité en lux. Ciel, exposition et brouillard sont gérés par DayNightCycle.
                var sun = new GameObject("Soleil").AddComponent<Light>();
                HdrpLighting.Setup(sun, LightType.Directional, UnityEngine.Rendering.LightUnit.Lux, 100000f);
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                sun.shadows = LightShadows.Soft;
            }
        }

        private void CreateGround()
        {
            palette = EnvironmentPalette.Load();
            if (palette != null && palette.HasTerrain)
            {
                ground = new WorldTerrain(palette, world, seed); // vrai terrain texturé + collines au bord
                return;
            }
            Visuals.Primitive(PrimitiveType.Plane, "Sol", world, Vector3.zero, new Vector3(30f, 1f, 30f), Grass); // 300 x 300 m
        }

        private void Patch(string name, Vector3 center, float diameter, Color color,
                           WorldTerrain.Paint paint = WorldTerrain.Paint.Stones)
        {
            if (ground != null) { ground.PaintCircle(center, diameter * 0.5f, paint); return; }
            Visuals.Primitive(PrimitiveType.Cylinder, name, world, center + Vector3.up * 0.01f,
                              new Vector3(diameter, 0.01f, diameter), color, false);
        }

        private void PathSegment(Vector3 from, Vector3 to, float width = 3f)
        {
            if (ground != null) { ground.PaintPath(from, to, width, WorldTerrain.Paint.Stones); return; }
            Vector3 delta = to - from;
            var path = Visuals.Primitive(PrimitiveType.Cube, "Chemin", world, (from + to) * 0.5f + Vector3.up * 0.012f,
                                         new Vector3(width, 0.02f, delta.magnitude), Dirt, false);
            path.transform.rotation = Quaternion.LookRotation(delta);
        }

        private void CreatePaths()
        {
            PathSegment(VillageCenter, ForestCenter + new Vector3(-18f, 0f, -4f));
            PathSegment(VillageCenter, QuarryCenter + new Vector3(12f, 0f, -10f));
            PathSegment(VillageCenter + new Vector3(0f, 0f, 12f), RuinsCenter + new Vector3(0f, 0f, -14f), 2f);

            Sign(new Vector3(9f, 0f, 4f), ForestCenter);
            Sign(new Vector3(-8f, 0f, 9f), QuarryCenter);
            Sign(new Vector3(2.5f, 0f, 20f), RuinsCenter);
        }

        private void Sign(Vector3 position, Vector3 pointTowards)
        {
            var sign = new GameObject("Panneau").transform;
            sign.SetParent(world, false);
            sign.position = position;
            Vector3 dir = pointTowards - position;
            dir.y = 0f;
            sign.rotation = Quaternion.LookRotation(dir);
            Visuals.Primitive(PrimitiveType.Cylinder, "Poteau", sign, new Vector3(0, 0.9f, 0), new Vector3(0.12f, 0.9f, 0.12f), Wood);
            Visuals.Primitive(PrimitiveType.Cube, "Flèche", sign, new Vector3(0, 1.6f, 0.4f), new Vector3(0.1f, 0.3f, 1f), new Color(0.7f, 0.5f, 0.3f), false);
        }

        // ------------------------------------------------------------------ Village

        private void CreateVillage()
        {
            var village = new GameObject("Village").transform;
            village.SetParent(world, false);

            Patch("Place du village", VillageCenter, 26f, Dirt);

            // Maisons, orientées vers la place.
            House(village, new Vector3(-13f, 0f, 9f));
            House(village, new Vector3(13f, 0f, 10f));
            House(village, new Vector3(-15f, 0f, -9f));
            House(village, new Vector3(15f, 0f, -10f));
            House(village, new Vector3(-4f, 0f, 16f));

            // Les marchands : chacun a son étal, sa maison, son stock, sa personnalité et ses routes.
            CreateMerchant(village, ElvaSetup());
            CreateMerchant(village, BorinSetup());

            // Stations de fabrication et feu de camp : ce sont les MÊMES bâtiments que le joueur peut construire.
            BuildingSystem.Spawn(Content.Workbench, new Vector3(-6f, 0f, -2f), Quaternion.Euler(0f, 90f, 0f), village);
            BuildingSystem.Spawn(Content.Forge, new Vector3(-8f, 0f, 2f), Quaternion.identity, village);
            BuildingSystem.Spawn(Content.Campfire, new Vector3(0f, 0f, 3f), Quaternion.identity, village);

            // Branches et cailloux au sol : de quoi fabriquer ses premiers outils.
            for (int i = 0; i < 14; i++)
                WorldItem.Spawn(Content.Wood, 1, new Vector3(Random.Range(-9f, 9f), 0.3f, Random.Range(-22f, -5f)));
            for (int i = 0; i < 12; i++)
                WorldItem.Spawn(Content.Stone, 1, new Vector3(Random.Range(-9f, 9f), 0.3f, Random.Range(-22f, -5f)));
        }

        private void House(Transform parent, Vector3 position)
        {
            var house = new GameObject("Maison").transform;
            house.SetParent(parent, false);
            house.position = position;
            Vector3 toCenter = VillageCenter - position;
            toCenter.y = 0f;
            house.rotation = Quaternion.LookRotation(toCenter); // la porte (+Z) regarde la place

            Visuals.Primitive(PrimitiveType.Cube, "Murs", house, new Vector3(0, 1.5f, 0), new Vector3(5f, 3f, 4f), Plaster);
            var roof = Visuals.Primitive(PrimitiveType.Cube, "Toit", house, new Vector3(0, 3f, 0), new Vector3(3.6f, 3.6f, 4.4f), Roof);
            roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f); // cube tourné à 45° = toit à deux pentes
            Visuals.Primitive(PrimitiveType.Cube, "Porte", house, new Vector3(0, 1f, 2.01f), new Vector3(1f, 2f, 0.05f), Wood, false);
            Visuals.Primitive(PrimitiveType.Cube, "Fenêtre", house, new Vector3(1.6f, 1.8f, 2.01f), new Vector3(0.8f, 0.7f, 0.05f), new Color(0.6f, 0.8f, 0.95f), false);
        }

        // ------------------------------------------------------------------ Marchands

        /// <summary>
        /// Fiche d'un marchand : tout ce qui le distingue des autres.
        /// Pour ajouter un marchand : écris une fonction comme ElvaSetup / BorinSetup, puis appelle CreateMerchant.
        /// (Voir docs/07_PNJ_ET_MARCHAND.md.)
        /// </summary>
        private class MerchantSetup
        {
            public string id;                 // unique : sert à la sauvegarde
            public string name;               // « Elva »
            public string shopName;           // titre de la boutique : « Marchande Elva »
            public string role = "Marchand";
            public bool feminine;
            public string raceId = "humain";
            public HumanoidLook look;
            public NPCPersonality personality = new NPCPersonality();
            public float maxHealth = 60f;

            public Vector3 housePosition;     // une des maisons du village (voir CreateVillage)
            public Vector3 stallPosition;
            public float? stallYaw;           // null = le comptoir regarde la place
            public Color canopyColor = new Color(0.75f, 0.2f, 0.2f);
            public Color[] crateColors = { new Color(0.9f, 0.15f, 0.3f), new Color(0.52f, 0.52f, 0.5f), new Color(1f, 0.83f, 0.25f) };

            public Vector3 wellSpot;          // où il se place pour boire (deux marchands ne se bousculent pas)
            public Vector3 campfireSpot;

            public List<Merchant.ShopEntry> stock = new List<Merchant.ShopEntry>();
            public List<MerchantDestination> destinations = new List<MerchantDestination>();
        }

        private static List<Vector3> Route(params Vector3[] points) => new List<Vector3>(points);
        private static Vector3 P(float x, float z) => new Vector3(x, 0f, z);

        private static Merchant.ShopEntry Sells(ItemData item, int price, int quantity, int maxQuantity) =>
            new Merchant.ShopEntry { item = item, price = price, quantity = quantity, maxQuantity = maxQuantity };

        /// <summary>Elva, marchande humaine : bavarde, plutôt généreuse, un peu peureuse, travailleuse.</summary>
        private MerchantSetup ElvaSetup()
        {
            var setup = new MerchantSetup
            {
                id = "marchande_elva",
                name = "Elva",
                shopName = "Marchande Elva",
                role = "Marchande",
                feminine = true,
                raceId = "humain",
                look = new HumanoidLook
                {
                    skin = new Color(0.8f, 0.6f, 0.45f),
                    shirt = new Color(0.45f, 0.28f, 0.6f),
                    pants = new Color(0.3f, 0.2f, 0.35f),
                    shoes = new Color(0.25f, 0.18f, 0.12f),
                    hair = new Color(0.55f, 0.35f, 0.15f),
                    dress = true,
                    feminine = true,
                    hairStyle = HairStyle.Ponytail,
                },
                personality = new NPCPersonality { talkative = 0.75f, greed = 0.35f, courage = 0.4f, diligence = 0.7f },
                housePosition = P(15f, -10f),     // maison sud-est
                stallPosition = P(6f, -2f),
                stallYaw = -90f,
                wellSpot = P(4f, 4.4f),           // devant le puits (4, 6)
                campfireSpot = P(1.6f, 1.6f),     // près du feu de camp (0, 3)
            };

            // Potions, outils, provisions (voir GameContent.CreateShop).
            setup.stock = Content.ShopStock.ConvertAll(e => Sells(e.item, e.price, e.quantity, e.maxQuantity));

            setup.destinations.Add(new MerchantDestination
            {
                id = "carriere",
                displayName = "la carrière",
                route = Route(P(-7f, 6f), P(-9f, 14f), P(-16f, 20f), P(-28f, 29f), P(-38f, 35f), P(-44f, 40f)),
                // Plus sûre : elle s'arrête à l'entrée de la carrière, loin des loups.
                safeRoute = Route(P(-7f, 6f), P(-9f, 14f), P(-16f, 20f), P(-28f, 29f), P(-35f, 31f)),
                hoursThere = 1.5f,
                supplies = new List<ItemData> { Content.IronIngot, Content.StonePickaxe },
            });
            setup.destinations.Add(new MerchantDestination
            {
                id = "foret",
                displayName = "la forêt",
                route = Route(P(9f, 2f), P(18f, 4f), P(27f, 6f), P(38f, 6f), P(46f, 4f)),
                safeRoute = Route(P(9f, 2f), P(18f, 4f), P(27f, 6f), P(34f, 6f)),
                hoursThere = 1.5f,
                supplies = new List<ItemData> { Content.StoneAxe, Content.CookedMeat },
            });
            setup.destinations.Add(new MerchantDestination
            {
                id = "village_lointain",
                displayName = "le village de Brumeval",
                route = Route(P(2f, -8f), P(0f, -30f), P(0f, -70f), P(0f, -115f)),
                offMap = true,   // hors de la carte : elle disparaît au bout de la route
                hoursThere = 4f,
                supplies = new List<ItemData> { Content.HealingPotion, Content.WaterFlask, Content.CookedMeat },
            });
            return setup;
        }

        /// <summary>Borin, armurier nain : solitaire, avare, courageux, assez travailleur. Il va chercher son fer AU FOND de la carrière.</summary>
        private MerchantSetup BorinSetup()
        {
            // Un vrai Nain : on part du premier modèle de la race (petit, large, barbu) et on lui met un tablier de cuir.
            HumanoidLook look;
            RaceData dwarf = RaceCatalog.Find("nain");
            if (dwarf != null && dwarf.presets.Count > 0)
            {
                CharacterAppearance appearance = dwarf.presets[0].Clone();
                appearance.outfit = new Color(0.36f, 0.24f, 0.15f); // tablier de forgeron
                appearance.pants = new Color(0.22f, 0.2f, 0.2f);
                look = appearance.ToLook(dwarf);
            }
            else
            {
                look = new HumanoidLook { heightScale = 0.84f, widthScale = 1.2f, beard = true, shirt = new Color(0.36f, 0.24f, 0.15f) };
            }

            var setup = new MerchantSetup
            {
                id = "armurier_borin",
                name = "Borin",
                shopName = "Armurerie de Borin",
                role = "Armurier",
                feminine = false,
                raceId = "nain",
                look = look,
                personality = new NPCPersonality { talkative = 0.25f, greed = 0.75f, courage = 0.85f, diligence = 0.6f },
                maxHealth = 90f,                   // un Nain encaisse mieux les coups
                housePosition = P(-15f, -9f),      // maison sud-ouest, près de la forge
                stallPosition = P(-9.5f, -4.5f),   // à côté de l'établi et de la forge
                canopyColor = new Color(0.3f, 0.32f, 0.36f),
                crateColors = new[] { new Color(0.55f, 0.57f, 0.6f), new Color(0.45f, 0.3f, 0.18f), new Color(0.35f, 0.36f, 0.38f) },
                wellSpot = P(4f, 7.6f),            // de l'autre côté du puits
                campfireSpot = P(-1.6f, 1.8f),
            };

            setup.stock.Add(Sells(Content.WoodenClub, 15, 3, 4));
            setup.stock.Add(Sells(Content.IronSword, 75, 1, 3));
            setup.stock.Add(Sells(Content.IronPickaxe, 60, 1, 3));
            setup.stock.Add(Sells(Content.LeatherArmor, 45, 2, 3));

            setup.destinations.Add(new MerchantDestination
            {
                id = "carriere",
                displayName = "la carrière",
                // Courageux : il va jusqu'au cœur de la carrière, là où rôdent les loups.
                route = Route(P(-4f, 1f), P(-5f, 8f), P(-9f, 14f), P(-16f, 20f), P(-28f, 29f), P(-38f, 35f), P(-46f, 42f)),
                safeRoute = Route(P(-4f, 1f), P(-5f, 8f), P(-9f, 14f), P(-16f, 20f), P(-28f, 29f), P(-35f, 31f)),
                hoursThere = 2f,
                supplies = new List<ItemData> { Content.IronSword, Content.IronPickaxe },
            });
            setup.destinations.Add(new MerchantDestination
            {
                id = "chasseurs",
                displayName = "le camp des chasseurs de la forêt",
                route = Route(P(-4f, 1f), P(9f, 2f), P(18f, 4f), P(27f, 6f), P(38f, 6f), P(46f, 4f)),
                safeRoute = Route(P(-4f, 1f), P(9f, 2f), P(18f, 4f), P(27f, 6f), P(34f, 6f)),
                hoursThere = 1.5f,
                supplies = new List<ItemData> { Content.LeatherArmor, Content.WoodenClub },
            });
            return setup;
        }

        /// <summary>Construit l'étal du marchand (comptoir, poteaux, toile, caisses) et sa boutique.</summary>
        private Transform MarketStall(Transform parent, MerchantSetup setup, out Merchant merchant)
        {
            var stall = new GameObject($"Étal de {setup.name}").transform;
            stall.SetParent(parent, false);
            stall.position = setup.stallPosition;
            Vector3 toCenter = VillageCenter - setup.stallPosition;
            toCenter.y = 0f;
            stall.rotation = setup.stallYaw.HasValue
                ? Quaternion.Euler(0f, setup.stallYaw.Value, 0f)
                : Quaternion.LookRotation(toCenter); // comptoir tourné vers la place

            Visuals.Primitive(PrimitiveType.Cube, "Comptoir", stall, new Vector3(0, 0.5f, 0), new Vector3(3f, 1f, 1f), Wood);
            foreach (var x in new[] { -1.4f, 1.4f })
                foreach (var z in new[] { -1f, 0.6f })
                    Visuals.Primitive(PrimitiveType.Cylinder, "Poteau", stall, new Vector3(x, 1.25f, z), new Vector3(0.1f, 1.25f, 0.1f), Wood);
            Visuals.Primitive(PrimitiveType.Cube, "Toile", stall, new Vector3(0, 2.55f, -0.2f), new Vector3(3.4f, 0.1f, 2.2f), setup.canopyColor, false);
            // Marchandises
            float[] crateX = { -0.8f, 0.2f, 0.9f };
            for (int i = 0; i < crateX.Length; i++)
                Visuals.Primitive(PrimitiveType.Cube, "Caisse", stall, new Vector3(crateX[i], 1.15f, 0), Vector3.one * 0.3f,
                                  setup.crateColors[i % setup.crateColors.Length], false);

            merchant = stall.gameObject.AddComponent<Merchant>();
            merchant.merchantName = setup.shopName;
            merchant.currency = Content.Gold;
            merchant.stock = setup.stock; // liste propre à ce marchand : chacun a ses quantités
            AddAnimationHooks(stall.gameObject);
            return stall;
        }

        /// <summary>
        /// Crée un marchand complet : son étal, son corps (modèle animé) et son cerveau (MerchantBrain).
        /// Il vit sa journée tout seul : voir MerchantBrain et docs/07_PNJ_ET_MARCHAND.md.
        /// </summary>
        private void CreateMerchant(Transform parent, MerchantSetup setup)
        {
            Transform stall = MarketStall(parent, setup, out Merchant shop);

            var npc = new GameObject($"{setup.name} ({setup.role.ToLower()})");
            npc.transform.SetParent(parent, false);

            // Porte de la maison : les maisons regardent la place (voir House).
            Vector3 toCenter = VillageCenter - setup.housePosition;
            toCenter.y = 0f;
            Vector3 door = setup.housePosition + toCenter.normalized * 2.8f;
            npc.transform.position = door + Vector3.up * 0.1f;

            // Le corps : plus petit pour un Nain (le modèle est déjà mis à l'échelle de sa race).
            float size = setup.look != null ? setup.look.heightScale : 1f;
            var controller = npc.AddComponent<CharacterController>();
            controller.height = 1.75f * size;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.88f * size, 0f);

            var health = npc.AddComponent<Health>();
            health.SetMax(setup.maxHealth);
            AddAnimationHooks(npc);
            var speech = npc.AddComponent<NPCSpeech>();
            speech.bubbleHeight = 2.15f * size;

            // Le modèle (respire, marche et court grâce à HumanoidAnimator).
            HumanoidRig rig = ModelFactory.BuildHumanoid(npc.transform, setup.look ?? new HumanoidLook());
            rig.gameObject.AddComponent<HumanoidAnimator>();

            var brain = npc.AddComponent<MerchantBrain>();
            brain.npcId = setup.id;
            brain.npcName = setup.name;
            brain.role = setup.role;
            brain.feminine = setup.feminine;
            brain.raceId = setup.raceId;
            brain.personality = setup.personality;

            brain.homeDoor = door;
            brain.homeInside = setup.housePosition + Vector3.up * 0.1f;
            brain.shop = shop;
            brain.stallSpot = stall.TransformPoint(new Vector3(0f, 0f, -0.9f)); // derrière le comptoir
            brain.stallLookAt = stall.position + stall.forward * 4f;            // vers la place
            brain.stallTransform = stall;                                       // pour contourner le comptoir
            brain.wellSpot = setup.wellSpot;
            brain.campfireSpot = setup.campfireSpot;
            brain.villageCenter = VillageCenter;
            brain.destinations.AddRange(setup.destinations);
        }

        // ------------------------------------------------------------------ Forêt

        private void CreateForest()
        {
            var forest = new GameObject("Forêt").transform;
            forest.SetParent(world, false);
            if (ground != null) ground.PaintCircle(ForestCenter, 27f, WorldTerrain.Paint.ForestFloor, 0.9f);

            var placed = new List<Vector3>();
            for (int attempt = 0; attempt < 400 && placed.Count < 45; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * 24f;
                Vector3 pos = ForestCenter + new Vector3(offset.x, 0f, offset.y);
                if (!FarEnough(pos, placed, 3.5f)) continue;
                placed.Add(pos);

                if (placed.Count % 6 == 0) StoneRock(forest, pos);
                else Tree(forest, pos);
            }
        }

        /// <summary>
        /// Grande forêt décorative sur les collines du bord (non récoltable) : le monde semble continuer.
        /// Seulement si le pack Book of the Dead est là.
        /// </summary>
        private void CreateBackdropForest()
        {
            if (ground == null || palette == null || !palette.HasTrees) return;
            var backdrop = new GameObject("Forêt du bord (décor)").transform;
            backdrop.SetParent(world, false);

            var placed = new List<Vector3>();
            float half = WorldTerrain.Size * 0.5f - 6f;
            for (int attempt = 0; attempt < 3000 && placed.Count < 260; attempt++)
            {
                var pos = new Vector3(Random.Range(-half, half), 0f, Random.Range(-half, half));
                float edge = Mathf.Max(Mathf.Abs(pos.x), Mathf.Abs(pos.z));
                if (edge < WorldTerrain.FlatRadius - 8f) continue;   // pas dans la zone de jeu
                if (!FarEnough(pos, placed, 7f)) continue;
                placed.Add(pos);

                pos.y = ground.HeightAt(pos) - 0.3f; // un peu enfoncé : pas de racines en l'air sur les pentes
                var tree = new GameObject("Pin (décor)").transform;
                tree.SetParent(backdrop, false);
                tree.position = pos;
                tree.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                tree.localScale = Vector3.one * Random.Range(0.9f, 1.3f);
                EnvironmentPalette.PlaceModel(palette.RandomBackdropTree(), tree);
            }
        }

        private static bool FarEnough(Vector3 pos, List<Vector3> others, float minDistance)
        {
            foreach (var other in others)
                if (Vector3.Distance(pos, other) < minDistance) return false;
            return true;
        }

        private void Tree(Transform parent, Vector3 position)
        {
            var tree = new GameObject("Arbre").transform;
            tree.SetParent(parent, false);
            tree.position = position;
            tree.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            GameObject prefab = palette != null && palette.HasTrees ? palette.RandomHarvestTree() : null;
            if (prefab != null)
            {
                // Vrai pin (Book of the Dead). Sa collision sert à la fois à bloquer et à être frappé.
                tree.localScale = Vector3.one * Random.Range(0.85f, 1.15f);
                EnvironmentPalette.PlaceModel(prefab, tree);
                if (tree.GetComponentInChildren<Collider>() == null)
                {
                    var trunk = tree.gameObject.AddComponent<CapsuleCollider>();
                    trunk.center = new Vector3(0f, 2f, 0f);
                    trunk.radius = 0.4f;
                    trunk.height = 4f;
                }
            }
            else
            {
                tree.localScale = Vector3.one * Random.Range(0.8f, 1.3f);
                Visuals.Primitive(PrimitiveType.Cylinder, "Tronc", tree, new Vector3(0, 2f, 0), new Vector3(0.5f, 2f, 0.5f), new Color(0.4f, 0.27f, 0.16f));
                Color leaves = Color.Lerp(new Color(0.15f, 0.4f, 0.15f), new Color(0.3f, 0.55f, 0.2f), Random.value);
                Visuals.Primitive(PrimitiveType.Sphere, "Feuillage", tree, new Vector3(0, 5f, 0), Vector3.one * 3.2f, leaves, false);
                Visuals.Primitive(PrimitiveType.Sphere, "Feuillage", tree, new Vector3(0.7f, 4.2f, 0.3f), Vector3.one * 2.2f, leaves, false);
            }

            var node = tree.gameObject.AddComponent<ResourceNode>();
            node.displayName = "Arbre";
            node.resource = Content.Wood;
            node.bestTool = ToolType.Axe;
            node.allowBareHands = true;
            node.minPerHit = 2;
            node.maxPerHit = 3;
            node.hitsToDeplete = 6;
            node.respawnTime = 60f;
        }

        private void StoneRock(Transform parent, Vector3 position)
        {
            var rock = new GameObject("Rocher").transform;
            rock.SetParent(parent, false);
            rock.position = position;
            rock.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            rock.localScale = Vector3.one * Random.Range(0.9f, 1.3f);

            Visuals.Primitive(PrimitiveType.Sphere, "Pierre", rock, new Vector3(0, 0.4f, 0), new Vector3(1.6f, 1.1f, 1.4f), Rock);

            var node = rock.gameObject.AddComponent<ResourceNode>();
            node.displayName = "Rocher";
            node.resource = Content.Stone;
            node.bestTool = ToolType.Pickaxe;
            node.allowBareHands = true;
            node.minPerHit = 2;
            node.maxPerHit = 3;
            node.hitsToDeplete = 5;
            node.respawnTime = 90f;
        }

        // ------------------------------------------------------------------ Carrière

        private void CreateQuarry()
        {
            var quarry = new GameObject("Carrière").transform;
            quarry.SetParent(world, false);
            Patch("Sol de la carrière", QuarryCenter, 34f, new Color(0.45f, 0.43f, 0.4f));

            var placed = new List<Vector3>();
            for (int attempt = 0; attempt < 300 && placed.Count < 14; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * 14f;
                Vector3 pos = QuarryCenter + new Vector3(offset.x, 0f, offset.y);
                if (!FarEnough(pos, placed, 3.5f)) continue;
                placed.Add(pos);

                if (placed.Count % 3 == 0) StoneRock(quarry, pos);
                else IronOreVein(quarry, pos);
            }

            // Gros blocs décoratifs (non récoltables) autour de la carrière.
            for (int i = 0; i < 10; i++)
            {
                float angle = i * 36f * Mathf.Deg2Rad;
                Vector3 pos = QuarryCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 18f;
                var block = Visuals.Primitive(PrimitiveType.Cube, "Bloc", quarry, pos + Vector3.up * 1.5f,
                                              new Vector3(Random.Range(3f, 5f), Random.Range(2.5f, 4.5f), Random.Range(3f, 5f)), Rock);
                block.transform.rotation = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(0f, 360f), Random.Range(-8f, 8f));
            }
        }

        private void IronOreVein(Transform parent, Vector3 position)
        {
            var vein = new GameObject("Filon de fer").transform;
            vein.SetParent(parent, false);
            vein.position = position;
            vein.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            Visuals.Primitive(PrimitiveType.Sphere, "Roche", vein, new Vector3(0, 0.5f, 0), new Vector3(1.8f, 1.3f, 1.6f), new Color(0.38f, 0.34f, 0.32f));
            Color ore = new Color(0.8f, 0.45f, 0.2f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.6f, 1.1f), Random.Range(-0.6f, 0.6f));
                Visuals.Primitive(PrimitiveType.Cube, "Minerai", vein, p, Vector3.one * 0.25f, ore, false);
            }

            var node = vein.gameObject.AddComponent<ResourceNode>();
            node.displayName = "Filon de fer";
            node.resource = Content.IronOre;
            node.bestTool = ToolType.Pickaxe;
            node.requiredTier = 1;        // pioche en pierre minimum
            node.allowBareHands = false;
            node.minPerHit = 1;
            node.maxPerHit = 2;
            node.hitsToDeplete = 4;
            node.respawnTime = 120f;
        }

        // ------------------------------------------------------------------ Ruines (zone dangereuse)

        private void CreateRuins()
        {
            var ruins = new GameObject("Ruines anciennes").transform;
            ruins.SetParent(world, false);
            Patch("Dallage", RuinsCenter, 30f, new Color(0.5f, 0.52f, 0.55f));

            // Colonnes brisées en cercle
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f * Mathf.Deg2Rad;
                Vector3 pos = RuinsCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 13f;
                float height = Random.Range(1.5f, 6f);
                Visuals.Primitive(PrimitiveType.Cylinder, "Colonne", ruins, pos + Vector3.up * height * 0.5f,
                                  new Vector3(1.2f, height * 0.5f, 1.2f), AncientStone);
            }

            // Cristaux
            for (int i = 0; i < 5; i++)
            {
                float angle = (i * 72f + 20f) * Mathf.Deg2Rad;
                CrystalCluster(ruins, RuinsCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 7f);
            }
        }

        private void CrystalCluster(Transform parent, Vector3 position)
        {
            var cluster = new GameObject("Cristaux").transform;
            cluster.SetParent(parent, false);
            cluster.position = position;

            Color crystal = new Color(0.3f, 0.9f, 1f);
            Visuals.Primitive(PrimitiveType.Cube, "Socle", cluster, new Vector3(0, 0.3f, 0), new Vector3(1.2f, 0.6f, 1.2f), AncientStone);
            for (int i = 0; i < 4; i++)
            {
                var shard = Visuals.Primitive(PrimitiveType.Cube, "Éclat", cluster,
                                              new Vector3(Random.Range(-0.3f, 0.3f), 1f, Random.Range(-0.3f, 0.3f)),
                                              new Vector3(0.25f, Random.Range(0.8f, 1.6f), 0.25f), crystal, false);
                shard.transform.localRotation = Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(0f, 90f), Random.Range(-25f, 25f));
            }

            var node = cluster.gameObject.AddComponent<ResourceNode>();
            node.displayName = "Cristal ancien";
            node.resource = Content.Crystal;
            node.bestTool = ToolType.Pickaxe;
            node.requiredTier = 2;        // pioche en FER obligatoire
            node.allowBareHands = false;
            node.minPerHit = 1;
            node.maxPerHit = 1;
            node.hitsToDeplete = 3;
            node.respawnTime = 180f;
        }

        // ------------------------------------------------------------------ Survie (phase 4)

        private void CreateSurvivalSpots()
        {
            var survival = new GameObject("Survie").transform;
            survival.SetParent(world, false);

            // Puits au village
            var well = new GameObject("Puits").transform;
            well.SetParent(survival, false);
            well.position = new Vector3(4f, 0f, 6f);
            Visuals.Primitive(PrimitiveType.Cylinder, "Margelle", well, new Vector3(0, 0.45f, 0), new Vector3(1.6f, 0.45f, 1.6f), Rock);
            Visuals.Primitive(PrimitiveType.Cylinder, "Eau", well, new Vector3(0, 0.91f, 0), new Vector3(1.2f, 0.01f, 1.2f), new Color(0.2f, 0.4f, 0.7f), false);
            foreach (var x in new[] { -0.75f, 0.75f })
                Visuals.Primitive(PrimitiveType.Cube, "Montant", well, new Vector3(x, 1.4f, 0), new Vector3(0.12f, 1.9f, 0.12f), Wood);
            Visuals.Primitive(PrimitiveType.Cube, "Toit", well, new Vector3(0, 2.4f, 0), new Vector3(1.9f, 0.1f, 1f), Roof, false);
            well.gameObject.AddComponent<WaterSource>().sourceName = "Puits";

            // Étang près de la forêt (collider en trigger : on peut marcher dessus et boire)
            var pond = Visuals.Primitive(PrimitiveType.Cylinder, "Étang", survival, new Vector3(28f, 0.02f, -10f),
                                         new Vector3(9f, 0.02f, 7f), new Color(0.2f, 0.45f, 0.65f));
            pond.GetComponent<Collider>().isTrigger = true;
            pond.AddComponent<WaterSource>().sourceName = "Étang";

            // Buissons de baies autour du village et à l'orée de la forêt
            var bushes = new List<Vector3>();
            for (int attempt = 0; attempt < 200 && bushes.Count < 16; attempt++)
            {
                Vector3 pos = attempt % 2 == 0
                    ? new Vector3(Random.Range(-25f, 25f), 0f, Random.Range(-30f, -14f))       // sud du village
                    : ForestCenter + new Vector3(Random.Range(-30f, -20f), 0f, Random.Range(-15f, 20f)); // orée de la forêt
                if (!FarEnough(pos, bushes, 4f)) continue;
                bushes.Add(pos);
                BerryBush(survival, pos);
            }
        }

        private void BerryBush(Transform parent, Vector3 position)
        {
            var bush = new GameObject("Buisson de baies").transform;
            bush.SetParent(parent, false);
            bush.position = position;

            Visuals.Primitive(PrimitiveType.Sphere, "Feuillage", bush, new Vector3(0, 0.5f, 0), new Vector3(1.4f, 1f, 1.4f), new Color(0.2f, 0.45f, 0.2f));
            var berries = new GameObject[6];
            for (int i = 0; i < berries.Length; i++)
            {
                float angle = i * 60f * Mathf.Deg2Rad;
                berries[i] = Visuals.Primitive(PrimitiveType.Sphere, "Baie", bush,
                    new Vector3(Mathf.Cos(angle) * 0.62f, Random.Range(0.4f, 0.8f), Mathf.Sin(angle) * 0.62f),
                    Vector3.one * 0.14f, new Color(0.75f, 0.1f, 0.35f), false);
            }

            var component = bush.gameObject.AddComponent<BerryBush>();
            component.berry = Content.Berries;
            component.berryVisuals = berries;
        }

        // ------------------------------------------------------------------ Monstres uniques & événements

        private void CreateUniqueEvents()
        {
            var root = new GameObject("Événements uniques").transform;
            root.SetParent(world, false);
            var templates = new GameObject("Modèles de monstres uniques (cachés)").transform;
            templates.SetParent(root, false);

            // ── 1) FENRIR, le Loup d'Ombre : apparaît certaines nuits, quelque part dans la forêt.
            if (!WorldState.IsMonsterDefeated("fenrir"))
            {
                MonsterAI fenrir = Wolf(templates, Vector3.zero);
                fenrir.gameObject.name = "Modèle - Fenrir";
                fenrir.transform.localScale = Vector3.one * 1.8f;
                Recolor(fenrir.gameObject, new Color(0.08f, 0.07f, 0.12f), new Color(0.7f, 0.3f, 1f));
                fenrir.GetComponent<Health>().SetMax(450f);
                fenrir.displayName = "Fenrir";
                fenrir.barHeight = 3.2f;
                fenrir.chaseSpeed = 6.8f;          // presque aussi rapide qu'un joueur qui court
                fenrir.detectionRadius = 22f;
                fenrir.attackRange = 2.8f;
                fenrir.attackDamage = 22f;
                fenrir.attackCooldown = 1.1f;
                fenrir.leashRadius = 60f;
                fenrir.nightDamageMultiplier = 1.2f;
                fenrir.loot.Clear();
                fenrir.loot.Add(new MonsterAI.LootEntry { item = Content.Gold, min = 150, max = 200, chance = 1f });
                fenrir.loot.Add(new MonsterAI.LootEntry { item = Content.Leather, min = 8, max = 10, chance = 1f });

                var unique = fenrir.gameObject.AddComponent<UniqueMonster>();
                unique.uniqueId = "fenrir";
                unique.title = "Fenrir, le Loup d'Ombre";
                unique.uniqueReward = Content.FenrirFang;
                fenrir.gameObject.SetActive(false); // c'est un MODÈLE : l'événement le fait apparaître

                var nightEvent = new GameObject("Événement - Nuit de Fenrir").AddComponent<UniqueMonsterEvent>();
                nightEvent.transform.SetParent(root, false);
                nightEvent.uniqueMonsterId = "fenrir";
                nightEvent.monsterTemplate = fenrir.gameObject;
                nightEvent.trigger = UniqueMonsterEvent.Trigger.Night;
                nightEvent.firstDay = 2;
                nightEvent.chancePerNight = 0.35f;
                nightEvent.appearMessage = "Un hurlement glacé déchire la nuit... Fenrir, le Loup d'Ombre, rôde quelque part dans la forêt.";
                nightEvent.dawnMessage = "Avec l'aube, l'ombre de Fenrir se dissipe... Reviendra-t-il une autre nuit ?";
                // Plusieurs cachettes possibles au fond de la forêt : il faut le chercher.
                nightEvent.spawnPositions.Add(ForestCenter + new Vector3(18f, 0f, 16f));
                nightEvent.spawnPositions.Add(ForestCenter + new Vector3(20f, 0f, -14f));
                nightEvent.spawnPositions.Add(ForestCenter + new Vector3(-4f, 0f, 22f));
                nightEvent.spawnPositions.Add(ForestCenter + new Vector3(10f, 0f, 2f));
            }

            // ── 2) Le GARDIEN DE CRISTAL : dort sous un autel caché, très loin, au sud-ouest.
            //    On ne le réveille qu'avec une offrande de 3 cristaux anciens (pris près du Golem).
            var altarPos = new Vector3(-118f, 0f, -112f);
            HiddenAltar(root, altarPos); // l'autel porte l'événement (altarEvents)
            if (!WorldState.IsMonsterDefeated("gardien_cristal"))
            {
                MonsterAI guardian = Golem(templates, Vector3.zero);
                guardian.gameObject.name = "Modèle - Gardien de Cristal";
                guardian.transform.localScale = Vector3.one * 1.3f;
                Recolor(guardian.gameObject, new Color(0.35f, 0.85f, 0.95f), Color.white);
                guardian.GetComponent<Health>().SetMax(1400f);
                guardian.displayName = "Gardien de Cristal";
                guardian.barHeight = 6.5f;
                guardian.chaseSpeed = 3.6f;
                guardian.detectionRadius = 25f;
                guardian.attackRange = 4f;
                guardian.attackDamage = 45f;
                guardian.attackCooldown = 2f;
                guardian.leashRadius = 35f;
                guardian.loot.Clear();
                guardian.loot.Add(new MonsterAI.LootEntry { item = Content.Gold, min = 300, max = 400, chance = 1f });
                guardian.loot.Add(new MonsterAI.LootEntry { item = Content.Crystal, min = 5, max = 8, chance = 1f });

                var unique = guardian.gameObject.AddComponent<UniqueMonster>();
                unique.uniqueId = "gardien_cristal";
                unique.title = "Le Gardien de Cristal";
                unique.uniqueReward = Content.GuardianBlade;
                guardian.gameObject.SetActive(false);

                altarEvents.monsterTemplate = guardian.gameObject;
            }
        }

        private UniqueMonsterEvent altarEvents;

        /// <summary>Autel caché derrière un cercle de rochers, sans chemin pour y mener.</summary>
        private void HiddenAltar(Transform parent, Vector3 position)
        {
            var area = new GameObject("Autel oublié").transform;
            area.SetParent(parent, false);
            area.position = position;

            Patch("Terre sombre", position, 34f, new Color(0.18f, 0.2f, 0.17f), WorldTerrain.Paint.ForestFloor);

            // Cercle de gros rochers avec une seule ouverture étroite (au nord-est).
            for (int i = 0; i < 16; i++)
            {
                if (i == 2) continue; // l'ouverture
                float angle = i * 22.5f * Mathf.Deg2Rad;
                Vector3 pos = position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 14f;
                var rock = Visuals.Primitive(PrimitiveType.Cube, "Rocher", area, Vector3.zero,
                                             new Vector3(Random.Range(5f, 7f), Random.Range(5f, 8f), Random.Range(4f, 6f)), Rock);
                rock.transform.position = pos + Vector3.up * 2.5f;
                rock.transform.rotation = Quaternion.Euler(Random.Range(-6f, 6f), angle * Mathf.Rad2Deg + 90f, Random.Range(-6f, 6f));
            }

            // L'autel
            var altar = new GameObject("Autel").transform;
            altar.SetParent(area, false);
            altar.position = position;
            Color dark = new Color(0.2f, 0.22f, 0.26f);
            Visuals.Primitive(PrimitiveType.Cube, "Socle", altar, new Vector3(0, 0.4f, 0), new Vector3(3f, 0.8f, 2f), dark);
            Visuals.Primitive(PrimitiveType.Cube, "Table", altar, new Vector3(0, 1.1f, 0), new Vector3(2.2f, 0.6f, 1.2f), AncientStone);
            for (int i = 0; i < 3; i++)
                Visuals.Primitive(PrimitiveType.Cube, "Emplacement", altar, new Vector3(-0.7f + i * 0.7f, 1.45f, 0),
                                  new Vector3(0.2f, 0.1f, 0.2f), new Color(0.3f, 0.9f, 1f), false);
            foreach (var x in new[] { -2.5f, 2.5f })
                foreach (var z in new[] { -2f, 2f })
                    Visuals.Primitive(PrimitiveType.Cube, "Obélisque", altar, new Vector3(x, 2f, z), new Vector3(0.6f, 4f, 0.6f), dark);

            altarEvents = altar.gameObject.AddComponent<UniqueMonsterEvent>();
            altarEvents.uniqueMonsterId = "gardien_cristal";
            altarEvents.trigger = UniqueMonsterEvent.Trigger.Offering;
            altarEvents.altarName = "Autel oublié";
            altarEvents.offering.Add(new ItemAmount(Content.Crystal, 3));
            altarEvents.appearMessage = "La terre tremble... Le Gardien de Cristal s'éveille de son sommeil millénaire !";
            altarEvents.spawnPositions.Add(position + new Vector3(0f, 0f, 7f));
        }

        /// <summary>Repeint un monstre : les yeux d'une couleur, le reste d'une autre.</summary>
        private static void Recolor(GameObject monster, Color body, Color eyes)
        {
            foreach (var r in monster.GetComponentsInChildren<Renderer>(true))
                Visuals.SetColor(r, r.gameObject.name == "Œil" ? eyes : body);
        }

        private void CreateManagers()
        {
            // Cycle jour/nuit et sauvegarde : des "gestionnaires" globaux, sur leurs propres objets.
            new GameObject("Cycle jour-nuit").AddComponent<DayNightCycle>();
            new GameObject("Système de sauvegarde").AddComponent<SaveSystem>();
        }

        /// <summary>
        /// Prépare un personnage pour les animations : CharacterActions annonce ses actions,
        /// AnimatorBridge les transmettra à un Animator le jour où un vrai modèle animé sera ajouté.
        /// (Voir docs/05_ANIMATIONS.md.)
        /// </summary>
        private static void AddAnimationHooks(GameObject character)
        {
            if (character.GetComponent<CharacterActions>() == null) character.AddComponent<CharacterActions>();
            if (character.GetComponent<AnimatorBridge>() == null) character.AddComponent<AnimatorBridge>();
        }

        // ------------------------------------------------------------------ Joueur

        private void CreatePlayer()
        {
            var player = new GameObject("Joueur");
            player.tag = "Player";
            player.transform.position = PlayerSpawn;

            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);

            // Couche "Ignore Raycast" (n°2) : la caméra et la visée de construction passent à travers le joueur.
            // (Le modèle, construit plus bas par PlayerAppearance, prend la même couche.)
            player.layer = 2;

            var health = player.AddComponent<Health>();
            health.SetMax(100f);
            player.AddComponent<PlayerIdentity>(); // le pseudo vient du profil (écran de création)
            AddAnimationHooks(player);
            player.AddComponent<SurvivalStats>();
            player.AddComponent<Inventory>();
            var equipment = player.AddComponent<PlayerEquipment>();
            var movement = player.AddComponent<PlayerMovement>();
            player.AddComponent<PlayerInteractor>();
            player.AddComponent<PlayerCombat>();

            var crafting = player.AddComponent<CraftingSystem>();
            crafting.knownRecipes.AddRange(Content.Recipes);

            var building = player.AddComponent<BuildingSystem>();
            building.buildings.AddRange(Content.Buildings);

            player.AddComponent<UniqueItemTracker>();

            var respawn = player.AddComponent<PlayerRespawn>();
            respawn.spawnPoint = PlayerSpawn;

            var held = player.AddComponent<HeldItemVisual>();
            held.equipment = equipment;

            // Personnage : pseudo, race (instinct) et apparence viennent du PROFIL.
            // Pas encore de profil (première partie) → apparence par défaut + écran de création.
            player.AddComponent<PlayerRace>();
            var appearance = player.AddComponent<PlayerAppearance>();
            PlayerProfile profile = ProfileStore.Load();
            if (profile != null)
            {
                PlayerAppearance.ApplyProfile(player, profile);
            }
            else
            {
                RaceData race = RaceCatalog.Default;
                appearance.Rebuild(race.presets[0].ToLook(race));
                new GameObject("Création du personnage").AddComponent<CharacterCreator>();
            }

            // Caméra
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camObject = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camObject.AddComponent<Camera>();
                camObject.AddComponent<AudioListener>();
            }
            cam.farClipPlane = 500f;
            var follow = cam.GetComponent<PlayerCamera>();
            if (follow == null) follow = cam.gameObject.AddComponent<PlayerCamera>();
            follow.target = player.transform;
            movement.cameraTransform = cam.transform;
        }

        // ------------------------------------------------------------------ Monstres

        private void CreateMonsters()
        {
            var monsters = new GameObject("Monstres").transform;
            monsters.SetParent(world, false);

            // Loups : à la lisière de la forêt et dans la carrière.
            Wolf(monsters, new Vector3(62f, 0f, 22f));
            Wolf(monsters, new Vector3(66f, 0f, 2f));
            Wolf(monsters, new Vector3(56f, 0f, -12f));
            Wolf(monsters, new Vector3(-42f, 0f, 54f));
            Wolf(monsters, new Vector3(-58f, 0f, 36f));

            // Le gardien des ruines.
            Golem(monsters, RuinsCenter);
        }

        private MonsterAI Wolf(Transform parent, Vector3 position)
        {
            var wolf = new GameObject("Loup");
            wolf.transform.SetParent(parent, false);
            wolf.transform.position = position + Vector3.up * 0.1f;

            var controller = wolf.AddComponent<CharacterController>();
            controller.height = 1.2f;
            controller.radius = 0.45f;
            controller.center = new Vector3(0f, 0.6f, 0f);

            // Modèle simple avec pattes animées (voir ModelFactory, LegSwingAnimator).
            ModelFactory.BuildWolf(wolf.transform, new Color(0.42f, 0.4f, 0.38f), Color.red);

            var health = wolf.AddComponent<Health>();
            health.SetMax(45f);

            var ai = wolf.AddComponent<MonsterAI>();
            AddAnimationHooks(wolf);
            ai.displayName = "Loup";
            ai.barHeight = 1.7f;
            ai.moveSpeed = 2f;
            ai.chaseSpeed = 5.5f;   // plus rapide que la marche, moins que la course
            ai.detectionRadius = 9f;
            ai.attackRange = 1.9f;
            ai.attackDamage = 7f;
            ai.attackCooldown = 1.3f;
            ai.leashRadius = 25f;
            ai.respawnTime = 45f;
            ai.loot.Add(new MonsterAI.LootEntry { item = Content.Leather, min = 1, max = 2, chance = 1f });
            ai.loot.Add(new MonsterAI.LootEntry { item = Content.RawMeat, min = 1, max = 2, chance = 1f });
            ai.loot.Add(new MonsterAI.LootEntry { item = Content.Fang, min = 1, max = 1, chance = 0.6f });
            ai.loot.Add(new MonsterAI.LootEntry { item = Content.Gold, min = 2, max = 6, chance = 1f });
            return ai;
        }

        private MonsterAI Golem(Transform parent, Vector3 position)
        {
            var golem = new GameObject("Golem ancien");
            golem.transform.SetParent(parent, false);
            golem.transform.position = position + Vector3.up * 0.1f;

            var controller = golem.AddComponent<CharacterController>();
            controller.height = 4.4f;
            controller.radius = 1.1f;
            controller.center = new Vector3(0f, 2.2f, 0f);

            // Modèle simple : jambes et bras animés, bras levés pour frapper.
            ModelFactory.BuildGolem(golem.transform, new Color(0.36f, 0.42f, 0.34f), AncientStone, new Color(0.3f, 0.95f, 1f));

            var health = golem.AddComponent<Health>();
            health.SetMax(500f);

            var ai = golem.AddComponent<MonsterAI>();
            AddAnimationHooks(golem);
            ai.displayName = "Golem ancien (très dangereux)";
            ai.barHeight = 5f;
            ai.moveSpeed = 1.5f;
            ai.chaseSpeed = 3.2f;
            ai.wanderRadius = 4f;
            ai.detectionRadius = 12f;
            ai.attackRange = 3.2f;
            ai.attackDamage = 35f;
            ai.attackCooldown = 2.2f;
            ai.leashRadius = 18f;
            ai.respawnTime = 300f;
            ai.loot.Add(new MonsterAI.LootEntry { item = Content.Crystal, min = 2, max = 3, chance = 1f });
            ai.loot.Add(new MonsterAI.LootEntry { item = Content.Gold, min = 40, max = 70, chance = 1f });
            ai.loot.Add(new MonsterAI.LootEntry { item = Content.IronIngot, min = 2, max = 3, chance = 0.5f });
            return ai;
        }

        // ------------------------------------------------------------------ Interface

        private void CreateHUD()
        {
            var hud = new GameObject("Interface (HUD)").AddComponent<GameHUD>();
            hud.currency = Content.Gold;
        }
    }
}
