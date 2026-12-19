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

        [Tooltip("Monde vide : seulement le terrain, le joueur et l'interface (pas de village, d'arbres, de monstres...). " +
                 "Décoché : le monde de test complet d'avant revient. Voir docs/10_TERRAIN_TUTORIEL.pdf.")]
        public bool emptyWorld = true;
        [Tooltip("Monde vide : où apparaît le joueur (un objet vide placé dans la scène). Vide = au centre du terrain.")]
        public Transform playerSpawnPoint;
        [Tooltip("Afficher le menu principal au lancement (décoché : on arrive directement en jeu, pratique pour tester).")]
        public bool showMainMenu = true;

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
        private static readonly Vector3 VillageForge = new Vector3(-8f, 0f, 2f); // la forge du village (Tora y travaille)
        private static readonly Vector3 VillageInn = new Vector3(7.5f, 0f, 17.5f); // l'auberge (Gaspard), au nord-est de la place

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

        private Terrain[] sceneTerrains; // terrains posés à la main dans la scène (IMAGINE > 8), plusieurs si le monde a été agrandi
        private Vector3 spawn = PlayerSpawn;

        public void Build()
        {
            sceneTerrains = FindObjectsByType<Terrain>(FindObjectsSortMode.None);
            if (emptyWorld) { BuildEmpty(); return; }
            // Monde complet : il génère son propre terrain, ceux de la scène sont cachés pour ne pas se superposer.
            foreach (Terrain t in sceneTerrains) t.gameObject.SetActive(false);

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
            CreateWildHerbs();
            CreatePaths();
            CreateSurvivalSpots();
            CreatePlayer();
            CreateMonsters();
            CreateGame();
            CreateHUD();
            CreateManagers();
            CreateUniqueEvents();
            ground?.Apply();
            CreateBackdropForest();

            // Objets uniques restés au sol lors d'une partie précédente : ils reviennent à leur place.
            WorldState.RespawnGroundItems();
            RegisterLandmarks();

            MessageLog.Add("Bienvenue dans IMAGINE ! Vous n'avez rien... pour l'instant.", new Color(1f, 0.9f, 0.6f));
            MessageLog.Add("1) Ramassez du bois et des pierres au sol avec [E].");
            MessageLog.Add("2) Ouvrez la fabrication [C] : fabriquez une hache et une pioche.");
            MessageLog.Add("3) Surveillez faim et soif : baies, viande cuite au feu, eau du puits.");
            MessageLog.Add("4) Forêt à l'est, carrière au nord-ouest. Ruines au nord : TRÈS dangereuses (surtout la nuit).");
        }

        /// <summary>
        /// Monde vide : seulement le terrain (celui de la scène, sinon un terrain généré nu), le joueur,
        /// le cycle jour/nuit, la sauvegarde et l'interface. Le décor se place à la main dans la scène.
        /// </summary>
        private void BuildEmpty()
        {
            Random.InitState(seed);
            world = new GameObject("Monde (généré)").transform;
            var templates = new GameObject("Modèles de bâtiments (cachés)").transform;
            Content = GameContent.CreateDefault(templates);

            SetupLighting();
            if (sceneTerrains.Length == 0)
            {
                CreateGround();
                ground?.Apply();
            }

            // Le joueur apparaît au point choisi (ou au centre), posé sur le sol même s'il a été sculpté.
            Vector3 p = playerSpawnPoint != null ? playerSpawnPoint.position : PlayerSpawn;
            Terrain t = sceneTerrains.Length > 0 ? TerrainUnder(p) : ground?.Terrain;
            if (t != null) p.y = Mathf.Max(p.y, t.SampleHeight(p) + t.transform.position.y + 0.1f);
            spawn = p;

            CreatePlayer();
            CreateHUD();
            CreateManagers();
            WorldState.RespawnGroundItems();

            // Les régions posées dans la scène (IMAGINE > 11) apparaissent sur la carte du monde et la mini-carte.
            foreach (RegionMarker region in FindObjectsByType<RegionMarker>(FindObjectsSortMode.None))
                UI.WorldMap.Register(region.regionName, region.transform.position, region.kind);

            MessageLog.Add("Bienvenue dans IMAGINE ! Le monde est vide : à toi de le construire.", new Color(1f, 0.9f, 0.6f));
        }

        /// <summary>Le terrain de la scène qui est sous ce point (le monde peut être fait de plusieurs terrains côte à côte).</summary>
        private Terrain TerrainUnder(Vector3 p)
        {
            foreach (Terrain t in sceneTerrains)
            {
                Vector3 o = t.transform.position, size = t.terrainData.size;
                if (p.x >= o.x && p.x <= o.x + size.x && p.z >= o.z && p.z <= o.z + size.z) return t;
            }
            return sceneTerrains[0];
        }

        /// <summary>Les lieux de la carte du monde (M) et de la mini-carte : village, métiers, repaires dangereux.</summary>
        private static void RegisterLandmarks()
        {
            UI.WorldMap.Register("Village", VillageCenter, UI.WorldMap.Kind.Village);
            UI.WorldMap.Register("Forge", VillageForge, UI.WorldMap.Kind.Place);
            UI.WorldMap.Register("Auberge", VillageInn, UI.WorldMap.Kind.Place);
            UI.WorldMap.Register("Herboriste", HerbalistHouse, UI.WorldMap.Kind.Place);
            UI.WorldMap.Register("Camp des chasseurs", HuntersCamp, UI.WorldMap.Kind.Place);
            UI.WorldMap.Register("Maison de l'Ancien", ElderHouse, UI.WorldMap.Kind.Place);
            UI.WorldMap.Register("Arène des duels", DuelCircle, UI.WorldMap.Kind.Place);
            UI.WorldMap.Register("Forêt", ForestCenter, UI.WorldMap.Kind.Place);
            UI.WorldMap.Register("Carrière", QuarryCenter, UI.WorldMap.Kind.Place);
            UI.WorldMap.Register("Ruines", RuinsCenter, UI.WorldMap.Kind.Dungeon);
            UI.WorldMap.Register("Tanière de l'ours", BearDen, UI.WorldMap.Kind.Danger);
            UI.WorldMap.Register("Grotte aux araignées", SpiderCave, UI.WorldMap.Kind.Danger);
            UI.WorldMap.Register("Camp gobelin", GoblinCampPos, UI.WorldMap.Kind.Danger);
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
            House(village, new Vector3(13f, 0f, 10f));   // Brann, le bûcheron (voir CreateCommoners)
            House(village, new Vector3(-15f, 0f, -9f));
            House(village, new Vector3(15f, 0f, -10f));
            House(village, new Vector3(-4f, 0f, 16f));

            // Les marchands : chacun a son étal, sa maison, son stock, sa personnalité et ses routes.
            Merchant elva = CreateMerchant(village, ElvaSetup());
            Merchant armory = CreateMerchant(village, BorinSetup());

            // Stations de fabrication et feu de camp : ce sont les MÊMES bâtiments que le joueur peut construire.
            BuildingSystem.Spawn(Content.Workbench, new Vector3(-6f, 0f, -2f), Quaternion.Euler(0f, 90f, 0f), village);
            GameObject forge = BuildingSystem.Spawn(Content.Forge, VillageForge, Quaternion.identity, village);
            BuildingSystem.Spawn(Content.Campfire, new Vector3(0f, 0f, 3f), Quaternion.identity, village);

            // La forgeronne travaille à la forge du village et approvisionne l'armurerie de Borin.
            CreateBlacksmith(village, ToraSetup(), forge, armory);

            // L'auberge « Le Chaudron Fumant » et son aubergiste : manger, dormir, rumeurs. C'est aussi l'abri du village.
            CreateInn(village, GaspardSetup());

            // L'herboriste, à l'est : sa maison, son officine, son jardin. Elle fournit Elva en potions de soin.
            CreateHerbalist(village, YsoldeSetup(), elva);

            // Le chasseur, dans la forêt de l'est : son camp, son gibier. Il fournit l'auberge en viande et Borin en cuir.
            CreateHunter(village, RurikSetup(), armory);

            // L'Ancien, au nord de la place : le Livre du village, la cloche d'alarme, les clans, les duels, la fête.
            CreateElder(village, AldricSetup());

            // Les villageois : Hugo le fermier, Brann le bûcheron, Maëlle la lavandière et ses enfants Pip et Lune.
            CreateCommoners(village);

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

            // Vraie maison (Quaternius Medieval Village, voir WorldModelLibrary) : les formes ne gardent que leurs collisions.
            int variant = Mathf.Abs(Mathf.RoundToInt(position.x * 7f + position.z * 13f));
            if (WorldModelLibrary.TryBuildHouse(house, variant))
            {
                foreach (Transform child in house)
                {
                    if (child.name == "Maison modulaire") continue;
                    var r = child.GetComponent<Renderer>();
                    if (r != null) r.enabled = false;
                }
                house.Find("Murs").localScale = new Vector3(5.9f, 3f, 3.9f);
            }
        }

        // ------------------------------------------------------------------ Marchands

        /// <summary>
        /// Fiche d'un villageois qui a un métier : tout ce qui le distingue des autres.
        /// MerchantSetup (marchand) et SmithSetup (forgeron) y ajoutent ce qui est propre au métier.
        /// (Voir docs/07_PNJ_ET_MARCHAND.md.)
        /// </summary>
        private class VillagerSetup
        {
            public string id;                 // unique : sert à la sauvegarde
            public string name;               // « Elva »
            public string role = "Villageois";
            public bool feminine;
            public string raceId = "humain";
            public HumanoidLook look;
            public NPCPersonality personality = new NPCPersonality();
            public float maxHealth = 60f;

            public Vector3 housePosition;     // une des maisons du village (voir CreateVillage)
            public Vector3 wellSpot;          // où il se place pour boire (deux villageois ne se bousculent pas)
            public Vector3 campfireSpot;

            public List<TravelDestination> destinations = new List<TravelDestination>();
        }

        /// <summary>
        /// Fiche d'un marchand. Pour ajouter un marchand : écris une fonction comme ElvaSetup / BorinSetup,
        /// puis appelle CreateMerchant dans CreateVillage.
        /// </summary>
        private class MerchantSetup : VillagerSetup
        {
            public string shopName;           // titre de la boutique : « Marchande Elva »
            public Vector3 stallPosition;
            public float? stallYaw;           // null = le comptoir regarde la place
            public Color canopyColor = new Color(0.75f, 0.2f, 0.2f);
            public Color[] crateColors = { new Color(0.9f, 0.15f, 0.3f), new Color(0.52f, 0.52f, 0.5f), new Color(1f, 0.83f, 0.25f) };

            public List<Merchant.ShopEntry> stock = new List<Merchant.ShopEntry>();
        }

        /// <summary>Fiche d'un forgeron : son atelier autour de la forge du village, ce qu'il sait forger, sa réserve.</summary>
        private class SmithSetup : VillagerSetup
        {
            public string smithyName;         // « Forge de Tora »
            public List<SmithRecipe> recipes = new List<SmithRecipe>();
            public int fuel = 14, ore = 4, ingots = 3;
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

            setup.destinations.Add(new TravelDestination
            {
                id = "carriere",
                displayName = "la carrière",
                route = Route(P(-7f, 6f), P(-9f, 14f), P(-16f, 20f), P(-28f, 29f), P(-38f, 35f), P(-44f, 40f)),
                // Plus sûre : elle s'arrête à l'entrée de la carrière, loin des loups.
                safeRoute = Route(P(-7f, 6f), P(-9f, 14f), P(-16f, 20f), P(-28f, 29f), P(-35f, 31f)),
                hoursThere = 1.5f,
                supplies = new List<ItemData> { Content.IronIngot, Content.StonePickaxe },
            });
            setup.destinations.Add(new TravelDestination
            {
                id = "foret",
                displayName = "la forêt",
                route = Route(P(9f, 2f), P(18f, 4f), P(27f, 6f), P(37f, 6f)),
                safeRoute = Route(P(9f, 2f), P(18f, 4f), P(27f, 6f), P(34f, 6f)),
                hoursThere = 1.5f,
                supplies = new List<ItemData> { Content.StoneAxe, Content.CookedMeat },
            });
            setup.destinations.Add(new TravelDestination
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

            setup.destinations.Add(new TravelDestination
            {
                id = "carriere",
                displayName = "la carrière",
                // Courageux : il va jusqu'au cœur de la carrière, là où rôdent les loups.
                route = Route(P(-4f, 1f), P(-5f, 8f), P(-9f, 14f), P(-16f, 20f), P(-28f, 29f), P(-38f, 35f), P(-46f, 42f)),
                safeRoute = Route(P(-4f, 1f), P(-5f, 8f), P(-9f, 14f), P(-16f, 20f), P(-28f, 29f), P(-35f, 31f)),
                hoursThere = 2f,
                supplies = new List<ItemData> { Content.IronSword, Content.IronPickaxe },
            });
            setup.destinations.Add(new TravelDestination
            {
                id = "chasseurs",
                displayName = "le camp des chasseurs de la forêt",
                // Jusqu'à l'étal de Rurik (le camp des chasseurs, voir CreateHunter).
                route = Route(P(-4f, 1f), P(9f, 2f), P(18f, 4f), P(27f, 6f), P(37f, 5.5f)),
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
        private Merchant CreateMerchant(Transform parent, MerchantSetup setup)
        {
            Transform stall = MarketStall(parent, setup, out Merchant shop);

            var brain = CreateVillager<MerchantBrain>(parent, setup);
            brain.shop = shop;
            brain.stallSpot = stall.TransformPoint(new Vector3(0f, 0f, -0.9f)); // derrière le comptoir
            brain.stallLookAt = stall.position + stall.forward * 4f;            // vers la place
            brain.stallTransform = stall;                                       // pour contourner le comptoir
            return shop;
        }

        /// <summary>
        /// Le corps et l'identité communs à tous les villageois : contrôleur, vie, bulle de dialogue,
        /// modèle animé, maison, lieux du village, voyages. Le métier (TBrain) est ajouté par-dessus.
        /// </summary>
        private T CreateVillager<T>(Transform parent, VillagerSetup setup) where T : VillagerBrain
        {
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

            var brain = npc.AddComponent<T>();
            brain.npcId = setup.id;
            brain.npcName = setup.name;
            brain.role = setup.role;
            brain.feminine = setup.feminine;
            brain.raceId = setup.raceId;
            brain.personality = setup.personality;

            brain.homeDoor = door;
            brain.homeInside = setup.housePosition + Vector3.up * 0.1f;
            brain.wellSpot = setup.wellSpot;
            brain.campfireSpot = setup.campfireSpot;
            brain.villageCenter = VillageCenter;
            brain.destinations.AddRange(setup.destinations);
            return brain;
        }

        // ------------------------------------------------------------------ Forgeron

        /// <summary>Tora, forgeronne humaine : peu bavarde, honnête, très courageuse, très travailleuse.</summary>
        private SmithSetup ToraSetup()
        {
            var setup = new SmithSetup
            {
                id = "forgeronne_tora",
                name = "Tora",
                smithyName = "Forge de Tora",
                role = "Forgeronne",
                feminine = true,
                raceId = "humain",
                look = new HumanoidLook
                {
                    skin = new Color(0.72f, 0.52f, 0.38f),     // hâlée par le feu
                    shirt = new Color(0.3f, 0.3f, 0.32f),
                    pants = new Color(0.36f, 0.24f, 0.15f),    // tablier de cuir
                    shoes = new Color(0.2f, 0.15f, 0.1f),
                    hair = new Color(0.45f, 0.14f, 0.08f),     // roux sombre
                    feminine = true,
                    widthScale = 1.1f,                         // des bras de forgeronne
                    hairStyle = HairStyle.Ponytail,
                },
                personality = new NPCPersonality { talkative = 0.3f, greed = 0.45f, courage = 0.85f, diligence = 0.8f },
                maxHealth = 100f,
                housePosition = P(-13f, 9f),       // maison nord-ouest, à deux pas de la forge
                wellSpot = P(2.4f, 6f),            // côté ouest du puits (4, 6)
                campfireSpot = P(0f, 4.6f),        // côté nord du feu de camp (0, 3)
                fuel = 14,
                ore = 4,
                ingots = 3,
            };

            // Ce qu'elle sait forger (avec des lingots de fer). Elle en fournit aussi l'armurerie de Borin.
            setup.recipes.Add(new SmithRecipe { result = Content.IronSword, ingots = 3, fee = 25, hours = 2f });
            setup.recipes.Add(new SmithRecipe { result = Content.IronPickaxe, ingots = 3, fee = 20, hours = 1.5f });

            setup.destinations.Add(new TravelDestination
            {
                id = "foret",
                displayName = "la forêt",
                route = Route(P(-6f, 2f), P(0f, 0.5f), P(9f, 2f), P(18f, 4f), P(27f, 6f), P(36f, 6f)),
                safeRoute = Route(P(-6f, 2f), P(0f, 0.5f), P(9f, 2f), P(18f, 4f), P(27f, 6f)),
                hoursThere = 2f,                   // elle coupe son bois elle-même
                supplies = new List<ItemData> { Content.Wood },
            });
            setup.destinations.Add(new TravelDestination
            {
                id = "carriere",
                displayName = "la carrière",
                route = Route(P(-9f, 6f), P(-9f, 14f), P(-16f, 20f), P(-28f, 29f), P(-38f, 35f), P(-44f, 40f)),
                safeRoute = Route(P(-9f, 6f), P(-9f, 14f), P(-16f, 20f), P(-28f, 29f), P(-35f, 31f)),
                hoursThere = 2f,                   // elle pioche son minerai elle-même
                supplies = new List<ItemData> { Content.IronOre },
            });
            return setup;
        }

        /// <summary>
        /// Crée le forgeron et son atelier autour de la forge du village :
        /// l'enclume (où on passe commande), le baquet pour tremper, la réserve de bois.
        /// </summary>
        private void CreateBlacksmith(Transform parent, SmithSetup setup, GameObject forge, Merchant armory)
        {
            Vector3 f = forge.transform.position;
            var workshop = new GameObject(setup.smithyName).transform;
            workshop.SetParent(parent, false);

            // L'enclume, à l'ouest du foyer. Son collider est un « trigger » : on peut l'utiliser [E],
            // et la forgeronne ne s'y cogne pas en allant et venant.
            var anvil = new GameObject("Enclume").transform;
            anvil.SetParent(workshop, false);
            anvil.position = f + new Vector3(-2.6f, 0f, 0f);
            Visuals.Primitive(PrimitiveType.Cylinder, "Billot", anvil, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.3f, 0.5f), Wood, false);
            var anvilTop = Visuals.Primitive(PrimitiveType.Cube, "Enclume", anvil, new Vector3(0f, 0.72f, 0f), new Vector3(0.6f, 0.22f, 0.28f), new Color(0.22f, 0.22f, 0.24f));
            anvilTop.GetComponent<Collider>().isTrigger = true;
            Visuals.Primitive(PrimitiveType.Cube, "Bigorne", anvil, new Vector3(0.38f, 0.76f, 0f), new Vector3(0.18f, 0.1f, 0.12f), new Color(0.22f, 0.22f, 0.24f), false);

            // Baquet d'eau pour tremper les pièces.
            Vector3 barrel = f + new Vector3(-3.9f, 0f, -0.7f);
            Visuals.Primitive(PrimitiveType.Cylinder, "Baquet", workshop, barrel + new Vector3(0f, 0.35f, 0f), new Vector3(0.7f, 0.35f, 0.7f), new Color(0.42f, 0.28f, 0.16f));
            Visuals.Primitive(PrimitiveType.Cylinder, "Eau", workshop, barrel + new Vector3(0f, 0.71f, 0f), new Vector3(0.6f, 0.01f, 0.6f), new Color(0.2f, 0.35f, 0.5f), false);

            // Réserve de bois (combustible) derrière l'enclume.
            Vector3 woodPile = f + new Vector3(-2.4f, 0f, 1.6f);
            for (int i = 0; i < 4; i++)
            {
                var log = Visuals.Primitive(PrimitiveType.Cylinder, "Bûche", workshop, woodPile + new Vector3(-0.3f + (i % 2) * 0.6f, 0.15f + (i / 2) * 0.28f, 0f),
                                            new Vector3(0.26f, 0.5f, 0.26f), new Color(0.45f, 0.3f, 0.17f), false);
                log.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // La lueur du foyer (elle suit la chaleur de la forge).
            var glowGo = new GameObject("Lueur du foyer");
            glowGo.transform.SetParent(forge.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            Light glow = HdrpLighting.AddPointLight(glowGo, new Color(1f, 0.5f, 0.2f), 8f, 900f);

            // L'atelier (réserve, foyer, carnet de commandes) est sur l'enclume.
            var smithy = anvil.gameObject.AddComponent<Smithy>();
            smithy.smithyName = setup.smithyName;
            smithy.currency = Content.Gold;
            smithy.fuelItem = Content.Wood;
            smithy.oreItem = Content.IronOre;
            smithy.ingotItem = Content.IronIngot;
            smithy.fuel = setup.fuel;
            smithy.ore = setup.ore;
            smithy.ingots = setup.ingots;
            smithy.recipes = setup.recipes;
            smithy.supplyShop = armory;
            smithy.glow = glow;
            Transform embers = forge.transform.Find("Braises");
            if (embers != null) smithy.embers = embers.GetComponent<Renderer>();
            AddAnimationHooks(anvil.gameObject);

            var brain = CreateVillager<BlacksmithBrain>(parent, setup);
            brain.smithy = smithy;
            brain.defendsVillage = true;       // courageuse : elle défend le village avec son marteau
            brain.defendDamage = 12f;
            brain.workStartHour = 6.5f;         // une forge se lève tôt (le feu doit chauffer)
            brain.workEndHour = 17.5f;
            brain.sleepHour = 21f;
            brain.forgeSpot = f + new Vector3(-1.25f, 0f, 0f);     // devant le foyer
            brain.forgeLookAt = f;
            brain.anvilSpot = anvil.position + new Vector3(0f, 0f, -0.85f);
            brain.anvilLookAt = anvil.position;
            brain.quenchSpot = barrel + new Vector3(0.7f, 0f, 0f);
            brain.quenchLookAt = barrel;
            brain.storeSpot = woodPile + new Vector3(0f, 0f, -0.9f);
        }

        // ------------------------------------------------------------------ Auberge

        /// <summary>Fiche d'un aubergiste : son auberge, ses plats du jour, son garde-manger.</summary>
        private class InnSetup : VillagerSetup
        {
            public string innName;            // « Le Chaudron Fumant »
            public Vector3 position;
            public float yaw;                 // la porte (+Z local) regarde la place
            public List<InnDish> dishes = new List<InnDish>();
            public int food = 16;
        }

        /// <summary>Gaspard, aubergiste humain : très bavard, généreux, un peu peureux. Il dort dans son auberge.</summary>
        private InnSetup GaspardSetup()
        {
            var setup = new InnSetup
            {
                id = "aubergiste_gaspard",
                name = "Gaspard",
                innName = "Le Chaudron Fumant",
                role = "Aubergiste",
                feminine = false,
                raceId = "humain",
                look = new HumanoidLook
                {
                    skin = new Color(0.9f, 0.7f, 0.58f),       // joues rouges
                    shirt = new Color(0.88f, 0.85f, 0.78f),    // chemise claire...
                    pants = new Color(0.42f, 0.3f, 0.2f),      // ...et grand tablier brun
                    shoes = new Color(0.25f, 0.18f, 0.12f),
                    hair = new Color(0.4f, 0.38f, 0.36f),      // grisonnant
                    widthScale = 1.2f,                         // bon vivant
                    hairStyle = HairStyle.Short,
                    beard = true,
                },
                personality = new NPCPersonality { talkative = 0.9f, greed = 0.25f, courage = 0.3f, diligence = 0.6f },
                maxHealth = 70f,
                position = VillageInn,
                yaw = 180f,
                housePosition = VillageInn,         // il vit à l'auberge (sa chambre : voir CreateInn)
                wellSpot = P(5.6f, 6f),             // côté est du puits (4, 6)
                campfireSpot = P(1.8f, 4.2f),
                food = 16,
            };

            // Un plat différent chaque jour (bonus en plus de « Bien nourri »). Voir PlayerBuffs.
            setup.dishes.Add(new InnDish
            {
                displayName = "Ragoût du chasseur", buffId = "ragout", buffHours = 12f,
                description = "Viande mijotée : la vie remonte plus vite pendant 12 h.",
            });
            setup.dishes.Add(new InnDish
            {
                displayName = "Soupe aux herbes", buffId = "soupe", buffHours = 24f,
                description = "Elle cale : la faim et la soif baissent moins vite pendant 24 h.",
            });
            setup.dishes.Add(new InnDish
            {
                displayName = "Pain chaud au miel", buffId = "pain_miel", buffHours = 12f,
                description = "Plein d'énergie : l'endurance remonte plus vite pendant 12 h.",
            });
            setup.dishes.Add(new InnDish
            {
                displayName = "Omelette fermière", buffId = "omelette", buffHours = 12f,
                description = "Les œufs de Hugo, le lait de Brune : la vie et l'endurance remontent un peu plus vite pendant 12 h.",
            });

            // Garde-manger vide : il va acheter de la viande au camp des chasseurs (Rurik). D'habitude, c'est Rurik qui la lui livre.
            // Prudent, il s'arrête à l'entrée de la forêt par la route sûre.
            setup.destinations.Add(new TravelDestination
            {
                id = "chasseurs",
                displayName = "le camp des chasseurs",
                route = Route(P(9f, 10f), P(10f, 4f), P(18f, 4f), P(27f, 6f), P(37f, 5.5f)),
                safeRoute = Route(P(9f, 10f), P(10f, 4f), P(18f, 4f), P(27f, 6f), P(34f, 6f)),
                hoursThere = 1.5f,
                supplies = new List<ItemData> { Content.RawMeat },
            });
            return setup;
        }

        /// <summary>
        /// Construit l'auberge (salle 8 x 6 m : comptoir, cuisine, deux tables, portes des chambres) et son aubergiste.
        /// Repères en coordonnées locales : la porte est en +Z (vers la place), le comptoir à droite en entrant (+X)...
        /// vu de l'intérieur, la cuisine au fond derrière le comptoir, les tables à gauche, les chambres au fond.
        /// </summary>
        private void CreateInn(Transform parent, InnSetup setup)
        {
            var building = new GameObject(setup.innName).transform;
            building.SetParent(parent, false);
            building.position = setup.position;
            building.rotation = Quaternion.Euler(0f, setup.yaw, 0f);
            Vector3 L(float x, float z) => building.TransformPoint(new Vector3(x, 0f, z));

            Color plank = new Color(0.45f, 0.32f, 0.2f);
            Color stone = new Color(0.5f, 0.48f, 0.45f);

            // Murs (avec leurs colliders), porte de 2 m au milieu de la façade.
            Visuals.Primitive(PrimitiveType.Cube, "Mur du fond", building, new Vector3(0f, 1.5f, -3f), new Vector3(8f, 3f, 0.2f), Plaster);
            Visuals.Primitive(PrimitiveType.Cube, "Mur gauche", building, new Vector3(-4f, 1.5f, 0f), new Vector3(0.2f, 3f, 6.2f), Plaster);
            Visuals.Primitive(PrimitiveType.Cube, "Mur droit", building, new Vector3(4f, 1.5f, 0f), new Vector3(0.2f, 3f, 6.2f), Plaster);
            Visuals.Primitive(PrimitiveType.Cube, "Façade", building, new Vector3(-2.5f, 1.5f, 3f), new Vector3(3f, 3f, 0.2f), Plaster);
            Visuals.Primitive(PrimitiveType.Cube, "Façade", building, new Vector3(2.5f, 1.5f, 3f), new Vector3(3f, 3f, 0.2f), Plaster);
            Visuals.Primitive(PrimitiveType.Cube, "Linteau", building, new Vector3(0f, 2.6f, 3f), new Vector3(2.2f, 0.8f, 0.24f), Wood);
            foreach (var x in new[] { -3.95f, 3.95f })
                foreach (var z in new[] { -2.95f, 2.95f })
                    Visuals.Primitive(PrimitiveType.Cube, "Poutre d'angle", building, new Vector3(x, 1.5f, z), new Vector3(0.3f, 3f, 0.3f), Wood, false);
            foreach (var x in new[] { -2.5f, 2.5f })
                Visuals.Primitive(PrimitiveType.Cube, "Fenêtre", building, new Vector3(x, 1.7f, 3.11f), new Vector3(1f, 0.8f, 0.05f), new Color(0.95f, 0.8f, 0.45f), false);

            // Plancher et toit : sans collider (le toit s'efface quand le joueur entre, voir Inn.roof).
            Visuals.Primitive(PrimitiveType.Cube, "Plancher", building, new Vector3(0f, 0.02f, 0f), new Vector3(7.8f, 0.04f, 5.8f), plank, false);
            var roofs = new List<Renderer>();
            foreach (var side in new[] { -1f, 1f })
            {
                var pan = Visuals.Primitive(PrimitiveType.Cube, "Toit", building, new Vector3(0f, 3.75f, side * 1.65f), new Vector3(8.8f, 0.15f, 3.9f), Roof, false);
                pan.transform.localRotation = Quaternion.Euler(side * 22f, 0f, 0f);
                roofs.Add(pan.GetComponent<Renderer>());
            }
            foreach (var x in new[] { -4f, 4f })
            {
                var gable = Visuals.Primitive(PrimitiveType.Cube, "Pignon", building, new Vector3(x, 3f, 0f), new Vector3(0.2f, 1.1f, 2.1f), Plaster, false);
                gable.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
                roofs.Add(gable.GetComponent<Renderer>());
            }
            var chimney = Visuals.Primitive(PrimitiveType.Cube, "Cheminée", building, new Vector3(3f, 3.9f, -2.5f), new Vector3(0.6f, 1.6f, 0.6f), stone, false);
            roofs.Add(chimney.GetComponent<Renderer>());

            // Le comptoir (on y commande [E]) : à droite en entrant. L'aubergiste se tient derrière.
            var counter = new GameObject("Comptoir").transform;
            counter.SetParent(building, false);
            counter.localPosition = new Vector3(2.6f, 0f, 0.6f);
            Visuals.Primitive(PrimitiveType.Cube, "Comptoir", counter, new Vector3(0f, 0.55f, 0f), new Vector3(0.6f, 1.1f, 2.4f), Wood);
            Visuals.Primitive(PrimitiveType.Cube, "Plateau", counter, new Vector3(0f, 1.12f, 0f), new Vector3(0.75f, 0.05f, 2.5f), plank, false);
            Visuals.Primitive(PrimitiveType.Cylinder, "Chope", counter, new Vector3(-0.1f, 1.22f, 0.7f), new Vector3(0.12f, 0.08f, 0.12f), new Color(0.7f, 0.7f, 0.72f), false);
            // Le tonneau (on y tire à boire), derrière le comptoir.
            Visuals.Primitive(PrimitiveType.Cylinder, "Tonneau", building, new Vector3(3.55f, 0.45f, 2.3f), new Vector3(0.6f, 0.45f, 0.6f), new Color(0.42f, 0.28f, 0.16f));

            // La cuisine : un âtre de pierre et sa marmite, au fond derrière le comptoir.
            Visuals.Primitive(PrimitiveType.Cube, "Âtre", building, new Vector3(3f, 0.4f, -2.6f), new Vector3(1.4f, 0.8f, 0.6f), stone);
            var embers = Visuals.Primitive(PrimitiveType.Cube, "Braises de l'âtre", building, new Vector3(3f, 0.82f, -2.6f), new Vector3(0.9f, 0.05f, 0.4f), new Color(0.16f, 0.13f, 0.11f), false);
            Visuals.Primitive(PrimitiveType.Cylinder, "Marmite", building, new Vector3(3f, 1.02f, -2.6f), new Vector3(0.45f, 0.2f, 0.45f), new Color(0.15f, 0.15f, 0.16f), false);
            var hearthGo = new GameObject("Lueur de l'âtre");
            hearthGo.transform.SetParent(building, false);
            hearthGo.transform.localPosition = new Vector3(3f, 1.3f, -2.2f);
            Light hearthLight = HdrpLighting.AddPointLight(hearthGo, new Color(1f, 0.55f, 0.25f), 6f, 700f);

            // Deux tables et leurs tabourets. Sans collider : les clients se faufilent sans se cogner.
            foreach (var z in new[] { 1.2f, -1.4f })
            {
                Visuals.Primitive(PrimitiveType.Cube, "Table", building, new Vector3(-2.6f, 0.75f, z), new Vector3(1.1f, 0.08f, 1.1f), plank, false);
                Visuals.Primitive(PrimitiveType.Cylinder, "Pied de table", building, new Vector3(-2.6f, 0.37f, z), new Vector3(0.15f, 0.37f, 0.15f), plank, false);
            }

            // Les places : (siège, d'où l'aubergiste sert).
            var seats = new List<InnSeat>();
            void Seat(float x, float z, float tableZ, float serveX, float serveZ)
            {
                Visuals.Primitive(PrimitiveType.Cylinder, "Tabouret", building, new Vector3(x, 0.22f, z), new Vector3(0.4f, 0.22f, 0.4f), Wood, false);
                seats.Add(new InnSeat { spot = L(x, z), lookAt = L(-2.6f, tableZ) + Vector3.up, serveSpot = L(serveX, serveZ) });
            }
            Seat(-2.6f, 2.2f, 1.2f, -1.6f, 2.3f);     // table A, côté porte
            Seat(-1.7f, 1.2f, 1.2f, -0.9f, 1.2f);     // table A, côté salle
            Seat(-1.7f, -1.4f, -1.4f, -0.9f, -1.4f);  // table B, côté salle
            Seat(-2.6f, -2.3f, -1.4f, -1.6f, -2.4f);  // table B, côté chambres

            // Les portes des chambres, au fond.
            foreach (var x in new[] { -2.4f, -0.8f, 0.8f })
                Visuals.Primitive(PrimitiveType.Cube, "Porte de chambre", building, new Vector3(x, 1f, -2.88f), new Vector3(0.9f, 1.9f, 0.05f), Wood, false);

            // Les lanternes (allumées le soir par l'aubergiste), dont une au-dessus de la porte.
            var lamps = new List<Light>();
            foreach (var pos in new[] { new Vector3(0f, 2.6f, 0f), new Vector3(-2.6f, 2.6f, 0f), new Vector3(1.4f, 2.4f, 3.35f) })
            {
                var lamp = Visuals.Primitive(PrimitiveType.Cube, "Lanterne", building, pos, Vector3.one * 0.18f, new Color(1f, 0.85f, 0.5f), false);
                lamps.Add(HdrpLighting.AddPointLight(lamp, new Color(1f, 0.78f, 0.45f), 7f, 500f));
            }

            // L'enseigne au-dessus de la porte : une marmite fumante.
            Visuals.Primitive(PrimitiveType.Cube, "Enseigne", building, new Vector3(0f, 3.25f, 3.16f), new Vector3(1.8f, 0.5f, 0.06f), plank, false);
            Visuals.Primitive(PrimitiveType.Cylinder, "Marmite (enseigne)", building, new Vector3(0f, 3.25f, 3.21f), new Vector3(0.3f, 0.12f, 0.3f), new Color(0.15f, 0.15f, 0.16f), false)
                   .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Patch("Devant de l'auberge", L(0f, 5f), 5f, Dirt);

            // L'auberge (menu, chambres, garde-manger, rumeurs) est sur le comptoir.
            var inn = counter.gameObject.AddComponent<Inn>();
            inn.innName = setup.innName;
            inn.currency = Content.Gold;
            inn.building = building;
            inn.halfSize = new Vector2(3.9f, 2.9f);
            inn.doorOutside = L(0f, 4.3f);
            inn.doorInside = L(0f, 2.2f);
            inn.roomSpot = L(-0.8f, -2.4f);
            inn.seats = seats;
            inn.food = setup.food;
            inn.rawMeat = Content.RawMeat;
            inn.berries = Content.Berries;
            inn.vegetables = Content.Vegetables;
            inn.eggs = Content.Eggs;
            inn.milk = Content.Milk;
            inn.cookedMeat = Content.CookedMeat;
            inn.waterFlask = Content.WaterFlask;
            inn.dishes = setup.dishes;
            inn.lamps = lamps;
            inn.hearthEmbers = embers.GetComponent<Renderer>();
            inn.hearthLight = hearthLight;
            inn.roof = roofs;
            AddAnimationHooks(counter.gameObject);

            // L'aubergiste : il dort dans sa chambre, au fond de la salle.
            var brain = CreateVillager<InnkeeperBrain>(parent, setup);
            brain.inn = inn;
            brain.homeDoor = inn.roomSpot;
            brain.homeInside = inn.roomSpot + Vector3.up * 0.1f;
            brain.transform.position = inn.roomSpot + Vector3.up * 0.1f;
            brain.workStartHour = 8.5f;          // ouvre tard...
            brain.workEndHour = 22.5f;           // ...et ferme tard (il faut rester AVANT sleepHour)
            brain.sleepHour = 23f;
            brain.counterSpot = L(3.45f, 0.6f);
            brain.counterLookAt = L(0f, 0.6f) + Vector3.up;
            brain.kitchenSpot = L(3f, -1.7f);
            brain.kitchenLookAt = L(3f, -2.6f) + Vector3.up;
            brain.hallSpot = L(0f, 0f);
        }

        // ------------------------------------------------------------------ Herboriste

        /// <summary>Fiche d'un herboriste : sa maison (à l'est), son officine, ses remèdes, ses cueillettes.</summary>
        private class HerbSetup : VillagerSetup
        {
            public string apothecaryName;     // « Herboristerie d'Ysolde »
            public int leaves = 10, roots = 4, flowers = 1;
            public List<Merchant.ShopEntry> shelf = new List<Merchant.ShopEntry>();
            public List<HerbRecipe> recipes = new List<HerbRecipe>();
            public List<Vector3> gatherRoute = new List<Vector3>();
            public List<Vector3> moonRoute = new List<Vector3>();
        }

        private static readonly Vector3 HerbalistHouse = new Vector3(24f, 0f, 13f);
        private static readonly Vector3 HerbalistGarden = new Vector3(18.5f, 0f, 16f);

        /// <summary>Ysolde, herboriste elfe : calme, honnête, assez courageuse, très travailleuse.</summary>
        private HerbSetup YsoldeSetup()
        {
            // Une Elfe : on part d'un modèle féminin de la race et on l'habille de vert.
            HumanoidLook look;
            RaceData elf = RaceCatalog.Find("elfe");
            CharacterAppearance preset = elf != null ? elf.presets.Find(p => p.feminine) : null;
            if (preset != null)
            {
                CharacterAppearance appearance = preset.Clone();
                appearance.outfit = new Color(0.3f, 0.45f, 0.3f);   // robe vert mousse
                appearance.pants = new Color(0.35f, 0.27f, 0.18f);
                appearance.hair = new Color(0.85f, 0.75f, 0.45f);   // blond doré
                appearance.hairStyle = HairStyle.Long;
                look = appearance.ToLook(elf);
            }
            else
            {
                look = new HumanoidLook { feminine = true, dress = true, heightScale = 1.07f, widthScale = 0.92f, ears = EarStyle.Elf,
                                          shirt = new Color(0.3f, 0.45f, 0.3f), hairStyle = HairStyle.Long };
            }

            var setup = new HerbSetup
            {
                id = "herboriste_ysolde",
                name = "Ysolde",
                apothecaryName = "Herboristerie d'Ysolde",
                role = "Herboriste",
                feminine = true,
                raceId = "elfe",
                look = look,
                personality = new NPCPersonality { talkative = 0.35f, greed = 0.3f, courage = 0.6f, diligence = 0.8f },
                maxHealth = 55f,                    // une Elfe est fragile
                housePosition = HerbalistHouse,     // à l'est, au bord de la forêt
                wellSpot = P(2.9f, 4.9f),
                campfireSpot = P(-1.8f, 3.8f),
            };

            var c = Content;
            setup.shelf.Add(Sells(c.HealingPotion, 25, 3, 5));
            setup.shelf.Add(Sells(c.VigorTea, 14, 3, 6));
            setup.shelf.Add(Sells(c.Salve, 18, 2, 5));
            setup.shelf.Add(Sells(c.Antidote, 22, 2, 5));
            setup.shelf.Add(Sells(c.NightElixir, 60, 0, 2));

            // Ses préparations : feuilles d'argent, racines amères, fleurs de lune.
            setup.recipes.Add(new HerbRecipe { result = c.HealingPotion, leaves = 2, roots = 1, fee = 8, hours = 1f });
            setup.recipes.Add(new HerbRecipe { result = c.VigorTea, leaves = 3, fee = 5, hours = 0.5f });
            setup.recipes.Add(new HerbRecipe { result = c.Salve, leaves = 3, roots = 1, fee = 6, hours = 0.75f });
            setup.recipes.Add(new HerbRecipe { result = c.Antidote, leaves = 1, roots = 2, fee = 10, hours = 1f });
            setup.recipes.Add(new HerbRecipe { result = c.NightElixir, leaves = 2, flowers = 1, fee = 25, hours = 2f });

            // La cueillette du matin, à l'orée de la forêt (le dernier point est le lieu de cueillette).
            setup.gatherRoute = Route(P(18.5f, 7f), P(23f, 6.5f), P(27f, 8f));
            // Les nuits de pleine lune : vers les ruines du nord, là où pousse la fleur de lune.
            setup.moonRoute = Route(P(17f, 12f), P(14f, 22f), P(4f, 30f), P(1f, 45f), P(0f, 70f), P(0f, 86f));

            // Plus de racines : la carrière (elle s'arrête à l'entrée si elle est prudente).
            setup.destinations.Add(new TravelDestination
            {
                id = "carriere",
                displayName = "la carrière",
                route = Route(P(17f, 6f), P(10f, 4.5f), P(3f, 9.5f), P(-5f, 8f), P(-9f, 14f), P(-16f, 20f), P(-28f, 29f), P(-38f, 35f), P(-44f, 40f)),
                safeRoute = Route(P(17f, 6f), P(10f, 4.5f), P(3f, 9.5f), P(-5f, 8f), P(-9f, 14f), P(-16f, 20f), P(-28f, 29f), P(-35f, 31f)),
                hoursThere = 1.5f,
                supplies = new List<ItemData> { c.BitterRoot },
            });
            return setup;
        }

        /// <summary>
        /// Crée l'herboriste : sa maison, son officine devant la porte (établi, chaudron, séchoir, étagère sous un auvent),
        /// son jardin (feuilles d'argent, racines amères) et son cerveau (HerbalistBrain).
        /// </summary>
        private void CreateHerbalist(Transform parent, HerbSetup setup, Merchant elva)
        {
            House(parent, setup.housePosition);

            // L'officine, devant la porte, tournée vers la place (comme la maison).
            Vector3 toCenter = VillageCenter - setup.housePosition;
            toCenter.y = 0f;
            Vector3 forward = toCenter.normalized;
            Vector3 door = setup.housePosition + forward * 2.8f;
            var shop = new GameObject(setup.apothecaryName).transform;
            shop.SetParent(parent, false);
            shop.position = door + forward * 2.6f;
            shop.rotation = Quaternion.LookRotation(forward);
            Vector3 L(float x, float z) => shop.TransformPoint(new Vector3(x, 0f, z));

            Color leaf = new Color(0.35f, 0.55f, 0.3f);
            Color dark = new Color(0.4f, 0.26f, 0.14f);

            // L'établi (on y achète [E]) : mortier et fioles posés dessus.
            var table = new GameObject("Établi de l'herboriste").transform;
            table.SetParent(shop, false);
            Visuals.Primitive(PrimitiveType.Cube, "Plateau", table, new Vector3(0f, 0.85f, 0f), new Vector3(1.9f, 0.1f, 0.75f), Wood);
            Visuals.Primitive(PrimitiveType.Cube, "Pieds", table, new Vector3(0f, 0.4f, 0f), new Vector3(1.7f, 0.8f, 0.6f), dark);
            Visuals.Primitive(PrimitiveType.Cylinder, "Mortier", table, new Vector3(-0.5f, 0.97f, 0f), new Vector3(0.2f, 0.08f, 0.2f), new Color(0.6f, 0.6f, 0.58f), false);
            Color[] vials = { new Color(0.9f, 0.15f, 0.3f), new Color(0.35f, 0.8f, 0.55f), new Color(0.85f, 0.75f, 0.3f), new Color(0.45f, 0.5f, 0.95f) };
            for (int i = 0; i < vials.Length; i++)
                Visuals.Primitive(PrimitiveType.Cylinder, "Fiole", table, new Vector3(0.1f + i * 0.2f, 1.0f, 0.1f), new Vector3(0.08f, 0.08f, 0.08f), vials[i], false);

            // Le chaudron (il bouillonne et luit quand elle prépare un remède).
            Vector3 cauldron = new Vector3(-1.9f, 0f, -0.6f);
            Visuals.Primitive(PrimitiveType.Cylinder, "Chaudron", shop, cauldron + new Vector3(0f, 0.4f, 0f), new Vector3(0.8f, 0.35f, 0.8f), new Color(0.15f, 0.15f, 0.16f));
            var liquid = Visuals.Primitive(PrimitiveType.Cylinder, "Mixture", shop, cauldron + new Vector3(0f, 0.76f, 0f), new Vector3(0.68f, 0.01f, 0.68f), new Color(0.2f, 0.3f, 0.18f), false);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72f * Mathf.Deg2Rad;
                Visuals.Primitive(PrimitiveType.Sphere, "Pierre", shop, cauldron + new Vector3(Mathf.Cos(angle) * 0.45f, 0.06f, Mathf.Sin(angle) * 0.45f), Vector3.one * 0.2f, Rock, false);
            }
            var glowGo = new GameObject("Lueur du chaudron");
            glowGo.transform.SetParent(shop, false);
            glowGo.transform.localPosition = cauldron + new Vector3(0f, 1.1f, 0f);
            Light glow = HdrpLighting.AddPointLight(glowGo, new Color(0.5f, 1f, 0.45f), 4f, 300f);

            // Le séchoir (bouquets suspendus) et l'étagère de remèdes. Sans collider : elle passe autour sans se cogner.
            Vector3 rack = new Vector3(1.9f, 0f, -0.8f);
            foreach (var dx in new[] { -0.5f, 0.5f })
                Visuals.Primitive(PrimitiveType.Cylinder, "Montant", shop, rack + new Vector3(dx, 0.85f, 0f), new Vector3(0.06f, 0.85f, 0.06f), dark, false);
            Visuals.Primitive(PrimitiveType.Cylinder, "Perche", shop, rack + new Vector3(0f, 1.65f, 0f), new Vector3(0.05f, 0.55f, 0.05f), dark, false)
                   .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            for (int i = 0; i < 4; i++)
                Visuals.Primitive(PrimitiveType.Cube, "Bouquet", shop, rack + new Vector3(-0.36f + i * 0.24f, 1.42f, 0f), new Vector3(0.12f, 0.4f, 0.12f),
                                  i % 2 == 0 ? new Color(0.72f, 0.82f, 0.75f) : leaf, false);
            Visuals.Primitive(PrimitiveType.Cube, "Étagère", shop, new Vector3(0f, 1.1f, -1.5f), new Vector3(1.8f, 1.2f, 0.3f), dark, false);
            for (int i = 0; i < 6; i++)
                Visuals.Primitive(PrimitiveType.Cylinder, "Fiole", shop, new Vector3(-0.7f + i * 0.28f, 1.38f, -1.42f), new Vector3(0.09f, 0.09f, 0.09f), vials[i % vials.Length], false);

            // L'auvent (sans collider).
            foreach (var x in new[] { -2.6f, 2.6f })
                foreach (var z in new[] { -1.7f, 0.6f })
                    Visuals.Primitive(PrimitiveType.Cylinder, "Poteau", shop, new Vector3(x, 1.2f, z), new Vector3(0.1f, 1.2f, 0.1f), Wood, false);
            Visuals.Primitive(PrimitiveType.Cube, "Auvent", shop, new Vector3(0f, 2.45f, -0.55f), new Vector3(5.6f, 0.08f, 2.7f), new Color(0.3f, 0.42f, 0.28f), false);

            // L'officine (réserve, étagères, carnet de préparations) est sur l'établi.
            var apothecary = table.gameObject.AddComponent<Apothecary>();
            apothecary.apothecaryName = setup.apothecaryName;
            apothecary.currency = Content.Gold;
            apothecary.leafItem = Content.SilverLeaf;
            apothecary.rootItem = Content.BitterRoot;
            apothecary.flowerItem = Content.MoonFlower;
            apothecary.leaves = setup.leaves;
            apothecary.roots = setup.roots;
            apothecary.flowers = setup.flowers;
            apothecary.shelf = setup.shelf;
            apothecary.recipes = setup.recipes;
            apothecary.secretRemedies.Add(Content.NightElixir); // l'élixir de nuit s'achète, il ne se commande pas
            apothecary.teachable.AddRange(Content.LearnableRecipes);
            apothecary.herbalNotes.AddRange(new[]
            {
                "<b>Feuille d'argent</b> : à l'orée de la forêt, à l'est. Elle repousse en quelques heures. La base de presque tout.",
                "<b>Racine amère</b> : entre les rochers de la carrière, au nord-ouest. Gare aux loups des rochers : leur morsure empoisonne.",
                "<b>Fleur de lune</b> : au sud des ruines du nord, là où veille le golem. Elle ne s'ouvre que la nuit, et brille.",
                "Ne cueille pas dans mon jardin. Je le verrai.",
            });
            apothecary.cauldronLiquid = liquid.GetComponent<Renderer>();
            apothecary.cauldronGlow = glow;
            apothecary.supplyShop = elva;
            apothecary.supplyItem = Content.HealingPotion;
            AddAnimationHooks(table.gameObject);

            // Le jardin : feuilles d'argent et racines amères, derrière une petite clôture (sans collider).
            var garden = new GameObject("Jardin d'Ysolde").transform;
            garden.SetParent(parent, false);
            garden.position = HerbalistGarden;
            Patch("Terre du jardin", HerbalistGarden, 4.6f, new Color(0.36f, 0.27f, 0.18f), WorldTerrain.Paint.ForestFloor);
            for (int i = 0; i < 10; i++)
            {
                float t = i / 10f * 4f; // le tour du jardin (4 côtés)
                int side = Mathf.FloorToInt(t);
                float f = t - side;
                Vector3 post = side == 0 ? new Vector3(-2f + f * 4f, 0f, -1.5f) : side == 1 ? new Vector3(2f, 0f, -1.5f + f * 3f)
                             : side == 2 ? new Vector3(2f - f * 4f, 0f, 1.5f) : new Vector3(-2f, 0f, 1.5f - f * 3f);
                Visuals.Primitive(PrimitiveType.Cylinder, "Piquet", garden, post + new Vector3(0f, 0.35f, 0f), new Vector3(0.07f, 0.35f, 0.07f), dark, false);
            }
            var plants = new List<HerbPlant>();
            for (int i = 0; i < 6; i++)
            {
                Vector3 local = new Vector3(-1.2f + (i % 3) * 1.2f, 0f, i < 3 ? -0.6f : 0.6f);
                bool root = i >= 4;
                plants.Add(HerbPlantAt(garden, HerbalistGarden + local, root ? Content.BitterRoot : Content.SilverLeaf, root ? 12f : 6f));
            }

            var brain = CreateVillager<HerbalistBrain>(parent, setup);
            brain.apothecary = apothecary;
            brain.garden = plants;
            brain.workStartHour = 6.5f;           // elle cueille à l'aube
            brain.workEndHour = 18.5f;
            brain.sleepHour = 22.5f;              // après 21h30, une nuit de pleine lune, elle part aux ruines
            brain.counterSpot = L(0f, -0.85f);
            brain.counterLookAt = L(0f, 3f) + Vector3.up;
            brain.cauldronSpot = L(-1.05f, -0.95f);
            brain.cauldronLookAt = L(cauldron.x, cauldron.z) + Vector3.up * 0.5f;
            brain.rackSpot = L(1.25f, -1.3f);
            brain.rackLookAt = L(rack.x, rack.z) + Vector3.up;
            brain.gardenSpot = HerbalistGarden;
            brain.gatherRoute = setup.gatherRoute;
            brain.moonRoute = setup.moonRoute;
        }

        /// <summary>Plantes sauvages : feuilles d'argent à l'orée de la forêt, racines amères dans la carrière, fleurs de lune aux ruines.</summary>
        private void CreateWildHerbs()
        {
            var herbs = new GameObject("Plantes sauvages").transform;
            herbs.SetParent(world, false);
            // Un hasard à part : le reste du monde (forêt, buissons...) reste placé comme avant.
            Random.State before = Random.state;
            Random.InitState(seed + 7);

            var placed = new List<Vector3>();
            for (int attempt = 0; attempt < 200 && placed.Count < 10; attempt++)
            {
                var pos = new Vector3(Random.Range(21f, 31f), 0f, Random.Range(-4f, 18f));
                if (Mathf.Abs(pos.z - Mathf.Lerp(4f, 6f, (pos.x - 18f) / 9f)) < 2f) continue; // pas sur le chemin de la forêt
                if (!FarEnough(pos, placed, 2.5f)) continue;
                placed.Add(pos);
                HerbPlantAt(herbs, pos, Content.SilverLeaf, 6f);
            }

            placed.Clear();
            for (int attempt = 0; attempt < 200 && placed.Count < 7; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(8f, 15f);
                var pos = QuarryCenter + new Vector3(offset.x, 0f, offset.y);
                if (!FarEnough(pos, placed, 3f)) continue;
                placed.Add(pos);
                HerbPlantAt(herbs, pos, Content.BitterRoot, 12f);
            }

            // Fleurs de lune : au sud des ruines, juste hors de la vue du golem... de jour.
            for (int i = 0; i < 4; i++)
            {
                float angle = (250f + i * 13f) * Mathf.Deg2Rad;
                var pos = RuinsCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(21f, 24f);
                HerbPlantAt(herbs, pos, Content.MoonFlower, 24f, true);
            }
            Random.state = before;
        }

        /// <summary>Une plante à cueillir : une touffe (avec un collider « trigger » pour [E]) et ce qui se cueille.</summary>
        private HerbPlant HerbPlantAt(Transform parent, Vector3 position, ItemData herb, float regrowHours, bool nightOnly = false)
        {
            var plant = new GameObject(herb.displayName).transform;
            plant.SetParent(parent, false);
            plant.position = position;
            plant.rotation = Quaternion.Euler(0f, (position.x * 37f + position.z * 17f) % 360f, 0f); // sans toucher au hasard du monde

            var tuft = Visuals.Primitive(PrimitiveType.Sphere, "Touffe", plant, new Vector3(0f, 0.12f, 0f), new Vector3(0.6f, 0.25f, 0.6f), new Color(0.22f, 0.4f, 0.2f));
            tuft.GetComponent<Collider>().isTrigger = true;

            var parts = new List<GameObject>();
            if (herb == Content.MoonFlower)
            {
                parts.Add(Visuals.Primitive(PrimitiveType.Cylinder, "Tige", plant, new Vector3(0f, 0.35f, 0f), new Vector3(0.04f, 0.25f, 0.04f), new Color(0.3f, 0.5f, 0.35f), false));
                for (int i = 0; i < 5; i++)
                {
                    var petal = Visuals.Primitive(PrimitiveType.Cube, "Pétale", plant, new Vector3(0f, 0.62f, 0f), new Vector3(0.07f, 0.02f, 0.3f), herb.worldColor, false);
                    petal.transform.localRotation = Quaternion.Euler(15f, i * 72f, 0f);
                    parts.Add(petal);
                }
            }
            else
            {
                if (herb == Content.BitterRoot)
                    parts.Add(Visuals.Primitive(PrimitiveType.Sphere, "Racine", plant, new Vector3(0f, 0.1f, 0f), new Vector3(0.22f, 0.18f, 0.22f), herb.worldColor, false));
                Color c = herb == Content.SilverLeaf ? herb.worldColor : new Color(0.3f, 0.5f, 0.25f);
                for (int i = 0; i < 4; i++)
                {
                    var blade = Visuals.Primitive(PrimitiveType.Cube, "Feuille", plant, new Vector3(0f, 0.3f, 0f), new Vector3(0.08f, 0.02f, 0.4f), c, false);
                    blade.transform.localRotation = Quaternion.Euler(-35f, i * 90f + 45f, 0f);
                    parts.Add(blade);
                }
            }

            var component = plant.gameObject.AddComponent<HerbPlant>();
            component.herb = herb;
            component.minAmount = 1;
            component.maxAmount = herb == Content.MoonFlower ? 1 : 2;
            component.regrowHours = regrowHours;
            component.nightOnly = nightOnly;
            component.visuals = parts.ToArray();
            if (nightOnly)
            {
                var glowGo = new GameObject("Lueur");
                glowGo.transform.SetParent(plant, false);
                glowGo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                component.glow = HdrpLighting.AddPointLight(glowGo, new Color(0.6f, 0.7f, 1f), 3f, 120f);
            }
            return component;
        }

        // ------------------------------------------------------------------ Chasseur

        /// <summary>Fiche d'un chasseur : son camp dans la forêt, son étal, ses routes de chasse et de livraison.</summary>
        private class HunterSetup : VillagerSetup
        {
            public string campName;           // « Camp des chasseurs »
            public List<Merchant.ShopEntry> shelf = new List<Merchant.ShopEntry>();
            public List<Vector3> huntRoute = new List<Vector3>();
            public List<Vector3> trapSpots = new List<Vector3>();
            public List<Vector3> villageRoute = new List<Vector3>();
        }

        /// <summary>Le camp des chasseurs : dans la forêt de l'est, au bout du chemin (les loups ne sont pas loin).</summary>
        private static readonly Vector3 HuntersCamp = new Vector3(42f, 0f, 3f);

        /// <summary>Rurik, chasseur orc : solitaire, bourru mais juste, très courageux, travailleur.</summary>
        private HunterSetup RurikSetup()
        {
            // Un vrai Orc : on part d'un modèle masculin de la race et on l'habille de cuir et de vert sombre.
            HumanoidLook look;
            RaceData orc = RaceCatalog.Find("orc");
            CharacterAppearance preset = orc != null ? orc.presets.Find(p => !p.feminine) : null;
            if (preset != null)
            {
                CharacterAppearance appearance = preset.Clone();
                appearance.outfit = new Color(0.42f, 0.3f, 0.18f);  // veste de cuir
                appearance.pants = new Color(0.22f, 0.27f, 0.17f);  // vert forêt
                appearance.hair = new Color(0.1f, 0.09f, 0.08f);
                appearance.hairStyle = HairStyle.Ponytail;
                look = appearance.ToLook(orc);
            }
            else
            {
                look = new HumanoidLook { heightScale = 1.08f, widthScale = 1.2f, tusks = true, skin = new Color(0.45f, 0.58f, 0.35f),
                                          shirt = new Color(0.42f, 0.3f, 0.18f), pants = new Color(0.22f, 0.27f, 0.17f), hairStyle = HairStyle.Ponytail };
            }

            var setup = new HunterSetup
            {
                id = "chasseur_rurik",
                name = "Rurik",
                campName = "Camp des chasseurs",
                role = "Chasseur",
                feminine = false,
                raceId = "orc",
                look = look,
                personality = new NPCPersonality { talkative = 0.2f, greed = 0.4f, courage = 0.95f, diligence = 0.8f },
                maxHealth = 110f,                   // un Orc solide
                housePosition = HuntersCamp,        // il vit au camp (sa tente : voir CreateHunter)
            };

            var c = Content;
            setup.shelf.Add(Sells(c.Jerky, 12, 4, 10));
            setup.shelf.Add(Sells(c.HuntingBow, 45, 1, 2));
            setup.shelf.Add(Sells(c.Arrow, 8, 30, 60));          // prix d'un lot de 10
            setup.shelf.Add(Sells(c.TannedLeather, 16, 2, 8));

            // La chasse de l'aube : vers le nord du camp, là où broutent les cerfs.
            setup.huntRoute = Route(P(44f, 8f), P(42f, 14f), P(41f, 19f));
            setup.trapSpots = Route(P(36f, 13f), P(47f, 12f));
            // Les livraisons : le chemin de la forêt jusqu'à l'entrée du village.
            setup.villageRoute = Route(P(37.5f, 5f), P(27f, 6f), P(18f, 4f), P(10f, 3f));

            // Plus de gibier autour du camp : le cœur de la forêt, au-delà des loups (hors de la carte).
            setup.destinations.Add(new TravelDestination
            {
                id = "coeur_foret",
                displayName = "le cœur de la forêt",
                route = Route(P(46f, 6f), P(54f, 12f), P(62f, 12f), P(76f, 10f)),
                offMap = true,
                hoursThere = 3f,
                supplies = new List<ItemData> { c.RawMeat, c.Leather, c.Arrow },
            });
            return setup;
        }

        /// <summary>
        /// Crée le camp des chasseurs (tente, feu, séchoir à viande, cadres à peaux, table de découpe, trophées)
        /// et le chasseur (HunterBrain). Il livre la viande à l'auberge et le cuir à l'armurerie de Borin.
        /// </summary>
        private void CreateHunter(Transform parent, HunterSetup setup, Merchant armory)
        {
            // Le camp regarde le chemin du village (à l'ouest).
            Vector3 forward = VillageCenter - HuntersCamp;
            forward.y = 0f;
            forward.Normalize();
            var camp = new GameObject(setup.campName).transform;
            camp.SetParent(parent, false);
            camp.position = HuntersCamp;
            camp.rotation = Quaternion.LookRotation(forward);
            Vector3 L(float x, float z) => camp.TransformPoint(new Vector3(x, 0f, z));

            Patch("Sol du camp", HuntersCamp, 13f, Dirt, WorldTerrain.Paint.Stones);
            Color dark = new Color(0.4f, 0.26f, 0.14f);
            Color hideColor = new Color(0.62f, 0.44f, 0.28f);
            Color meatColor = new Color(0.45f, 0.2f, 0.15f);
            Color canvas = new Color(0.55f, 0.48f, 0.36f);

            // Le feu de camp au centre : le MÊME que celui du joueur (on y cuisine, on y fume la viande).
            BuildingSystem.Spawn(Content.Campfire, HuntersCamp, camp.rotation, camp);

            // La table de découpe (on y commerce [E]) : billot, couteau, une peau roulée.
            var table = new GameObject("Table de découpe").transform;
            table.SetParent(camp, false);
            table.localPosition = new Vector3(0f, 0f, 2.6f);
            Visuals.Primitive(PrimitiveType.Cube, "Plateau", table, new Vector3(0f, 0.8f, 0f), new Vector3(1.8f, 0.12f, 0.8f), Wood);
            Visuals.Primitive(PrimitiveType.Cube, "Tréteaux", table, new Vector3(0f, 0.37f, 0f), new Vector3(1.6f, 0.74f, 0.6f), dark);
            Visuals.Primitive(PrimitiveType.Cylinder, "Billot", table, new Vector3(-0.5f, 0.92f, 0f), new Vector3(0.4f, 0.06f, 0.4f), new Color(0.5f, 0.35f, 0.22f), false);
            Visuals.Primitive(PrimitiveType.Cube, "Couteau", table, new Vector3(-0.45f, 0.97f, 0.05f), new Vector3(0.03f, 0.01f, 0.25f), new Color(0.75f, 0.77f, 0.8f), false);
            Visuals.Primitive(PrimitiveType.Cylinder, "Peau roulée", table, new Vector3(0.4f, 0.95f, 0f), new Vector3(0.18f, 0.35f, 0.18f), hideColor, false)
                   .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Le séchoir à viande (fumée du feu) : les morceaux apparaissent selon la réserve.
            Vector3 rack = new Vector3(-2.4f, 0f, -0.4f);
            foreach (var dx in new[] { -0.6f, 0.6f })
                Visuals.Primitive(PrimitiveType.Cylinder, "Montant", camp, rack + new Vector3(dx, 0.9f, 0f), new Vector3(0.07f, 0.9f, 0.07f), dark, false);
            Visuals.Primitive(PrimitiveType.Cylinder, "Perche", camp, rack + new Vector3(0f, 1.7f, 0f), new Vector3(0.05f, 0.65f, 0.05f), dark, false)
                   .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var meatPieces = new List<Renderer>();
            for (int i = 0; i < 6; i++)
                meatPieces.Add(Visuals.Primitive(PrimitiveType.Cube, "Lanière de viande", camp, rack + new Vector3(-0.5f + i * 0.2f, 1.45f, 0f),
                                                 new Vector3(0.1f, 0.38f, 0.05f), meatColor, false).GetComponent<Renderer>());

            // Les cadres à peaux : une peau tendue par cadre (elles apparaissent quand il y en a à tanner).
            var hidePieces = new List<Renderer>();
            for (int f = 0; f < 2; f++)
            {
                Vector3 frame = new Vector3(2.4f + f * 1.3f, 0f, -0.6f - f * 0.5f);
                foreach (var dx in new[] { -0.55f, 0.55f })
                    Visuals.Primitive(PrimitiveType.Cylinder, "Montant", camp, frame + new Vector3(dx, 0.8f, 0f), new Vector3(0.06f, 0.8f, 0.06f), dark, false);
                foreach (var y in new[] { 0.35f, 1.5f })
                    Visuals.Primitive(PrimitiveType.Cylinder, "Traverse", camp, frame + new Vector3(0f, y, 0f), new Vector3(0.05f, 0.55f, 0.05f), dark, false)
                           .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                for (int h = 0; h < 2; h++)
                    hidePieces.Add(Visuals.Primitive(PrimitiveType.Cube, "Peau tendue", camp, frame + new Vector3(h == 0 ? -0.22f : 0.22f, 0.92f, 0f),
                                                     new Vector3(0.42f, 1f, 0.03f), hideColor, false).GetComponent<Renderer>());
            }

            // La tente (deux pans inclinés, comme un toit) : il y dort. Sa porte regarde le feu.
            Vector3 tent = new Vector3(0f, 0f, -4.2f);
            foreach (var side in new[] { -1f, 1f })
                Visuals.Primitive(PrimitiveType.Cube, "Toile", camp, tent + new Vector3(side * 0.75f, 0.95f, 0f), new Vector3(0.08f, 2.1f, 2.8f), canvas)
                       .transform.localRotation = Quaternion.Euler(0f, 0f, side * -35f);
            Visuals.Primitive(PrimitiveType.Cylinder, "Mât", camp, tent + new Vector3(0f, 0.9f, 1.45f), new Vector3(0.07f, 0.9f, 0.07f), dark, false);
            Visuals.Primitive(PrimitiveType.Cube, "Fourrure", camp, tent + new Vector3(0f, 0.05f, 0f), new Vector3(1.4f, 0.06f, 2.2f), new Color(0.42f, 0.4f, 0.38f), false);

            // Le tonneau d'eau, le bois à brûler, les trophées.
            Vector3 barrel = new Vector3(-2.2f, 0f, 2f);
            Visuals.Primitive(PrimitiveType.Cylinder, "Tonneau d'eau", camp, barrel + new Vector3(0f, 0.5f, 0f), new Vector3(0.7f, 0.5f, 0.7f), dark);
            Visuals.Primitive(PrimitiveType.Cylinder, "Eau", camp, barrel + new Vector3(0f, 1.01f, 0f), new Vector3(0.6f, 0.01f, 0.6f), new Color(0.3f, 0.5f, 0.7f), false);
            for (int i = 0; i < 4; i++)
                Visuals.Primitive(PrimitiveType.Cylinder, "Bûche", camp, new Vector3(2.4f, 0.15f + (i % 2) * 0.28f, 1.8f + (i / 2) * 0.3f - 0.15f),
                                  new Vector3(0.25f, 0.5f, 0.25f), new Color(0.45f, 0.3f, 0.18f), false)
                       .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Vector3 trophy = new Vector3(1.9f, 0f, -3.4f);
            Visuals.Primitive(PrimitiveType.Cylinder, "Poteau des trophées", camp, trophy + new Vector3(0f, 1.1f, 0f), new Vector3(0.12f, 1.1f, 0.12f), dark, false);
            Visuals.Primitive(PrimitiveType.Cube, "Crâne de loup", camp, trophy + new Vector3(0f, 2.15f, 0.08f), new Vector3(0.25f, 0.22f, 0.35f), new Color(0.92f, 0.9f, 0.82f), false);
            foreach (var side in new[] { -1f, 1f })
                Visuals.Primitive(PrimitiveType.Cube, "Bois de cerf", camp, trophy + new Vector3(side * 0.25f, 2.45f, 0f), new Vector3(0.05f, 0.5f, 0.05f), Content.Antler.worldColor, false)
                       .transform.localRotation = Quaternion.Euler(0f, 0f, side * -30f);

            // Le camp (réserve, étal, primes, carnet) est sur la table de découpe.
            var hunting = table.gameObject.AddComponent<HuntingCamp>();
            hunting.campName = setup.campName;
            hunting.currency = Content.Gold;
            hunting.meatItem = Content.RawMeat;
            hunting.hideItem = Content.Leather;
            hunting.fangItem = Content.Fang;
            hunting.antlerItem = Content.Antler;
            hunting.tannedItem = Content.TannedLeather;
            hunting.jerkyItem = Content.Jerky;
            hunting.arrowItem = Content.Arrow;
            hunting.shelf = setup.shelf;
            hunting.teachable.Add(Content.JerkyRecipe);
            hunting.dailyBounties.AddRange(new[]
            {
                new HuntBounty { target = "Loup", count = 3, reward = 30, trust = 0.05f, title = "Trois loups rôdent près de la route" },
                new HuntBounty { target = "Cerf", count = 1, reward = 18, trust = 0.04f, title = "Un cerf pour la marmite de Gaspard" },
                new HuntBounty { target = "Lièvre", count = 3, reward = 12, trust = 0.03f, title = "Trois lièvres (il faut un arc, ou de la patience)" },
                new HuntBounty { target = "Loup des rochers", count = 2, reward = 45, trust = 0.07f, title = "Deux loups des rochers, à la carrière (attention au poison)" },
                new HuntBounty { target = "Sanglier", count = 2, reward = 28, trust = 0.05f, title = "Deux sangliers qui retournent les collets (gare à la charge)" },
                new HuntBounty { target = "Ours", count = 1, reward = 70, trust = 0.1f, title = "L'ours de la tanière s'approche du camp : il faut l'abattre" },
            });
            hunting.battueBounty = new HuntBounty { target = "Loup", count = 2, reward = 30, trust = 0.08f, title = "Battue : deux loups autour du camp" };
            hunting.trackNotes.AddRange(new[]
            {
                "<b>Cerfs</b> : au nord du camp, entre les grands arbres. Ils broutent à l'aube et au crépuscule. Ils te sentent à 14 pas : approche à l'arc.",
                "<b>Lièvres</b> : partout à l'orée, près du chemin. Petits et rapides : vise bien.",
                "<b>Loups</b> : à l'est et au sud-est du camp. Leur peau et leurs crocs se vendent bien.",
                "<b>La nuit</b>, le gibier voit moins bien : on l'approche de plus près. Les loups, eux, voient mieux.",
                "Rapporte ce que tu tues. Une carcasse qui pourrit attire les loups... et je le saurai.",
            });
            hunting.inn = Inn.Instance;           // la viande pour Gaspard
            hunting.armory = armory;               // le cuir pour Borin
            hunting.armoryItem = Content.LeatherArmor;
            hunting.smokingMeat = meatPieces;
            hunting.stretchedHides = hidePieces;
            AddAnimationHooks(table.gameObject);

            var brain = CreateVillager<HunterBrain>(parent, setup);
            brain.camp = hunting;
            brain.bowItem = Content.HuntingBow;
            brain.homeDoor = L(tent.x, tent.z + 2.1f);
            brain.homeInside = L(tent.x, tent.z) + Vector3.up * 0.1f;
            brain.transform.position = brain.homeDoor + Vector3.up * 0.1f;
            brain.villageCenter = HuntersCamp;      // ce qu'il défend : son camp
            brain.villageRadius = 14f;
            brain.defendsVillage = true;
            brain.defendDamage = 16f;
            brain.workStartHour = 8f;               // il chasse avant (à l'aube)
            brain.workEndHour = 18f;
            brain.sleepHour = 22f;
            brain.counterSpot = L(0f, 1.7f);
            brain.counterLookAt = L(0f, 5f) + Vector3.up;
            brain.fireSpot = L(1.2f, 0.6f);
            brain.fireLookAt = HuntersCamp + Vector3.up * 0.3f;
            brain.campfireSpot = brain.fireSpot;
            brain.rackSpot = L(rack.x + 0.9f, rack.z + 0.4f);
            brain.rackLookAt = L(rack.x, rack.z) + Vector3.up;
            brain.frameSpot = L(2.9f, 0.6f);
            brain.frameLookAt = L(2.9f, -0.8f) + Vector3.up;
            brain.waterSpot = L(barrel.x + 0.8f, barrel.z - 0.4f);
            brain.wellSpot = brain.waterSpot;
            brain.huntRoute = setup.huntRoute;
            brain.trapSpots = setup.trapSpots;
            brain.villageRoute = setup.villageRoute;
        }

        // ------------------------------------------------------------------ L'Ancien

        /// <summary>La maison de l'Ancien : au nord de la place, au départ du sentier des ruines.</summary>
        private static readonly Vector3 ElderHouse = new Vector3(-4f, 0f, 16f);
        /// <summary>Le cercle de duel (sud-ouest de la place) et la cible du concours de tir (sud).</summary>
        private static readonly Vector3 DuelCircle = new Vector3(-9f, 0f, -15f);
        private static readonly Vector3 ArcheryRange = new Vector3(6f, 0f, -20f);

        /// <summary>Aldric, l'Ancien humain : très bavard, sage, pas avare, peureux, lent (il marche avec une canne).</summary>
        private VillagerSetup AldricSetup()
        {
            return new VillagerSetup
            {
                id = "ancien_aldric",
                name = "Aldric",
                role = "Ancien",
                feminine = false,
                raceId = "humain",
                look = new HumanoidLook
                {
                    skin = new Color(0.86f, 0.7f, 0.58f),
                    shirt = new Color(0.5f, 0.5f, 0.52f),      // robe grise
                    pants = new Color(0.42f, 0.42f, 0.44f),
                    shoes = new Color(0.3f, 0.24f, 0.18f),
                    hair = new Color(0.93f, 0.93f, 0.9f),      // cheveux et barbe blancs
                    dress = true,                              // une longue robe
                    beard = true,
                    heightScale = 0.95f,                       // un peu voûté
                    widthScale = 0.92f,
                    hairStyle = HairStyle.Long,
                },
                personality = new NPCPersonality { talkative = 0.9f, greed = 0.15f, courage = 0.2f, diligence = 0.5f },
                maxHealth = 45f,
                housePosition = ElderHouse,
                wellSpot = P(5.2f, 4.8f),          // côté sud-est du puits (4, 6)
                campfireSpot = P(0f, 1f),          // au sud du feu : il fait face à ceux qui l'écoutent
            };
        }

        /// <summary>
        /// Crée l'Ancien et son coin de village : le banc et les oiseaux, le pupitre avec le Livre du village,
        /// la cloche d'alarme ; sur la place : le cercle de duel, la cible de tir, le décor de la fête.
        /// </summary>
        private void CreateElder(Transform parent, VillagerSetup setup)
        {
            var corner = new GameObject("Coin de l'Ancien").transform;
            corner.SetParent(parent, false);
            Color dark = new Color(0.4f, 0.26f, 0.14f);
            Color bronze = new Color(0.72f, 0.5f, 0.2f);

            // Le banc, à gauche de la porte, tourné vers la place.
            Vector3 benchPos = P(-7.6f, 13.4f);
            var bench = new GameObject("Banc de l'Ancien").transform;
            bench.SetParent(corner, false);
            bench.position = benchPos;
            bench.rotation = Quaternion.LookRotation(Flat(VillageCenter - benchPos));
            Visuals.Primitive(PrimitiveType.Cube, "Assise", bench, new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 0.08f, 0.45f), Wood, false);
            Visuals.Primitive(PrimitiveType.Cube, "Dossier", bench, new Vector3(0f, 0.75f, -0.22f), new Vector3(1.6f, 0.5f, 0.06f), Wood, false);
            foreach (var x in new[] { -0.7f, 0.7f })
                Visuals.Primitive(PrimitiveType.Cube, "Pied", bench, new Vector3(x, 0.22f, 0f), new Vector3(0.08f, 0.44f, 0.4f), dark, false);

            // Les oiseaux (gris, ronds) : ils n'apparaissent que quand il leur jette des miettes.
            var birds = new List<Transform>();
            for (int i = 0; i < 4; i++)
            {
                var bird = new GameObject("Oiseau").transform;
                bird.SetParent(corner, false);
                bird.position = bench.TransformPoint(new Vector3(-0.6f + i * 0.4f, 0f, 1.2f));
                Visuals.Primitive(PrimitiveType.Sphere, "Corps", bird, new Vector3(0f, 0.09f, 0f), new Vector3(0.14f, 0.11f, 0.2f), new Color(0.55f, 0.56f, 0.6f), false);
                Visuals.Primitive(PrimitiveType.Sphere, "Tête", bird, new Vector3(0f, 0.17f, 0.08f), Vector3.one * 0.08f, new Color(0.45f, 0.46f, 0.5f), false);
                Visuals.Primitive(PrimitiveType.Cube, "Bec", bird, new Vector3(0f, 0.17f, 0.13f), new Vector3(0.02f, 0.02f, 0.05f), new Color(0.9f, 0.7f, 0.2f), false);
                bird.gameObject.AddComponent<PerchedBird>(); // il s'envole quand on approche (ou qu'un monstre rôde)
                AddAnimationHooks(bird.gameObject);
                birds.Add(bird);
            }

            // Le pupitre et le Livre du village (on le lit [E], même sans l'Ancien).
            Vector3 lecternPos = P(-5.4f, 12.2f);
            var lecternRoot = new GameObject("Pupitre - Livre du village").transform;
            lecternRoot.SetParent(corner, false);
            lecternRoot.position = lecternPos;
            lecternRoot.rotation = Quaternion.LookRotation(Flat(VillageCenter - lecternPos));
            Visuals.Primitive(PrimitiveType.Cylinder, "Pied", lecternRoot, new Vector3(0f, 0.5f, 0f), new Vector3(0.12f, 0.5f, 0.12f), dark, false);
            var top = Visuals.Primitive(PrimitiveType.Cube, "Plateau", lecternRoot, new Vector3(0f, 1.05f, 0f), new Vector3(0.7f, 0.06f, 0.5f), Wood);
            top.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            top.GetComponent<Collider>().isTrigger = true; // on le lit [E] ; l'Ancien ne s'y cogne pas
            foreach (var x in new[] { -0.16f, 0.16f })
            {
                var page = Visuals.Primitive(PrimitiveType.Cube, "Page", lecternRoot, new Vector3(x, 1.1f, 0.01f), new Vector3(0.3f, 0.03f, 0.4f), new Color(0.93f, 0.9f, 0.8f), false);
                page.transform.localRotation = Quaternion.Euler(-20f, 0f, x < 0f ? 4f : -4f);
            }
            var lectern = lecternRoot.gameObject.AddComponent<ElderLectern>();
            AddAnimationHooks(lecternRoot.gameObject);

            // La cloche d'alarme, au départ du sentier des ruines : deux poteaux, une traverse, la cloche.
            Vector3 bellPos = P(-1.9f, 11.6f);
            var bellRoot = new GameObject("Cloche d'alarme").transform;
            bellRoot.SetParent(corner, false);
            bellRoot.position = bellPos;
            bellRoot.rotation = Quaternion.LookRotation(Flat(VillageCenter - bellPos));
            foreach (var x in new[] { -0.6f, 0.6f })
                Visuals.Primitive(PrimitiveType.Cylinder, "Poteau", bellRoot, new Vector3(x, 1.4f, 0f), new Vector3(0.14f, 1.4f, 0.14f), dark);
            Visuals.Primitive(PrimitiveType.Cube, "Traverse", bellRoot, new Vector3(0f, 2.75f, 0f), new Vector3(1.5f, 0.14f, 0.18f), dark, false);
            var swing = new GameObject("Cloche").transform;
            swing.SetParent(bellRoot, false);
            swing.localPosition = new Vector3(0f, 2.68f, 0f);
            Visuals.Primitive(PrimitiveType.Cylinder, "Robe de la cloche", swing, new Vector3(0f, -0.28f, 0f), new Vector3(0.46f, 0.26f, 0.46f), bronze, false);
            Visuals.Primitive(PrimitiveType.Sphere, "Battant", swing, new Vector3(0f, -0.58f, 0f), Vector3.one * 0.1f, dark, false);
            Visuals.Primitive(PrimitiveType.Cylinder, "Corde", bellRoot, new Vector3(0f, 1.6f, 0.1f), new Vector3(0.03f, 0.55f, 0.03f), new Color(0.75f, 0.65f, 0.45f), false);
            var bell = bellRoot.gameObject.AddComponent<AlarmBell>();
            bell.villageCenter = VillageCenter;
            bell.bell = swing;
            bell.ropeSpot = bellRoot.TransformPoint(new Vector3(0f, 0f, 0.9f));
            AddAnimationHooks(bellRoot.gameObject);

            // Le cercle de duel : un rond de pierres sur la terre battue.
            Patch("Cercle de duel", DuelCircle, 11f, Dirt);
            var circle = new GameObject("Cercle de duel").transform;
            circle.SetParent(corner, false);
            circle.position = DuelCircle;
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f * Mathf.Deg2Rad;
                Visuals.Primitive(PrimitiveType.Cube, "Pierre", circle, new Vector3(Mathf.Cos(angle) * 5.2f, 0.12f, Mathf.Sin(angle) * 5.2f),
                                  new Vector3(0.45f, 0.25f, 0.35f), Rock, false);
            }
            var arena = circle.gameObject.AddComponent<DuelArena>();

            // La cible du concours de tir, tournée vers la place.
            var range = new GameObject("Cible de tir").transform;
            range.SetParent(corner, false);
            range.position = ArcheryRange;
            range.rotation = Quaternion.LookRotation(Flat(VillageCenter - ArcheryRange));
            foreach (var x in new[] { -0.6f, 0.6f })
                Visuals.Primitive(PrimitiveType.Cylinder, "Pied", range, new Vector3(x, 0.7f, -0.25f), new Vector3(0.08f, 0.7f, 0.08f), dark, false);
            var straw = Visuals.Primitive(PrimitiveType.Cylinder, "Botte de paille", range, new Vector3(0f, 1.3f, 0f), new Vector3(1.3f, 0.15f, 1.3f), new Color(0.85f, 0.75f, 0.4f));
            straw.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Color[] rings = { new Color(0.9f, 0.9f, 0.88f), new Color(0.2f, 0.35f, 0.75f), new Color(0.85f, 0.2f, 0.15f), new Color(0.95f, 0.8f, 0.2f) };
            for (int i = 0; i < rings.Length; i++)
            {
                float size = 1.1f - i * 0.27f;
                Visuals.Primitive(PrimitiveType.Cylinder, "Anneau", range, new Vector3(0f, 1.3f, 0.16f + i * 0.005f), new Vector3(size, 0.005f, size), rings[i], false)
                       .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            var target = range.gameObject.AddComponent<ArcheryTarget>();
            target.currency = Content.Gold;

            // Le décor de la fête (caché hors des jours de fête) : tables, bancs, guirlandes.
            var decorRoot = new GameObject("Décor de la fête").transform;
            decorRoot.SetParent(corner, false);
            var decor = decorRoot.gameObject.AddComponent<FestivalDecor>();
            foreach (var x in new[] { -3f, 3f })
            {
                var table = new GameObject("Table de fête").transform;
                table.SetParent(decorRoot, false);
                table.position = P(x, -10f);
                Visuals.Primitive(PrimitiveType.Cube, "Plateau", table, new Vector3(0f, 0.75f, 0f), new Vector3(3.2f, 0.08f, 0.9f), Wood, false);
                Visuals.Primitive(PrimitiveType.Cube, "Nappe", table, new Vector3(0f, 0.8f, 0f), new Vector3(3.3f, 0.02f, 0.95f), new Color(0.85f, 0.25f, 0.2f), false);
                foreach (var dx in new[] { -1.4f, 1.4f })
                    Visuals.Primitive(PrimitiveType.Cube, "Tréteau", table, new Vector3(dx, 0.37f, 0f), new Vector3(0.1f, 0.74f, 0.7f), dark, false);
                foreach (var dz in new[] { -0.8f, 0.8f })
                    Visuals.Primitive(PrimitiveType.Cube, "Banc", table, new Vector3(0f, 0.42f, dz), new Vector3(3f, 0.07f, 0.35f), Wood, false);
                for (int i = 0; i < 4; i++)
                    Visuals.Primitive(PrimitiveType.Cylinder, "Chope", table, new Vector3(-1.1f + i * 0.7f, 0.88f, (i % 2 == 0 ? 0.2f : -0.2f)), new Vector3(0.1f, 0.07f, 0.1f), dark, false);
                decor.pieces.Add(table.gameObject);
            }
            // Les guirlandes : des fanions de toutes les couleurs entre deux mâts.
            Color[] flags = { new Color(0.9f, 0.2f, 0.2f), new Color(0.95f, 0.8f, 0.2f), new Color(0.2f, 0.5f, 0.85f), new Color(0.3f, 0.7f, 0.3f) };
            var garland = new GameObject("Guirlande").transform;
            garland.SetParent(decorRoot, false);
            foreach (var x in new[] { -6.5f, 6.5f })
                Visuals.Primitive(PrimitiveType.Cylinder, "Mât", garland, P(x, -8f) + Vector3.up * 1.7f, new Vector3(0.1f, 1.7f, 0.1f), dark, false);
            for (int i = 0; i < 14; i++)
            {
                float x = -6f + i * 12f / 13f;
                float sag = 3.2f - Mathf.Sin(i / 13f * Mathf.PI) * 0.5f;
                Visuals.Primitive(PrimitiveType.Cube, "Fanion", garland, P(x, -8f) + Vector3.up * sag, new Vector3(0.3f, 0.35f, 0.02f), flags[i % flags.Length], false);
            }
            decor.pieces.Add(garland.gameObject);

            // L'Ancien lui-même.
            var brain = CreateVillager<ElderBrain>(parent, setup);
            brain.walkSpeed = 1.05f;              // à petits pas, avec sa canne
            brain.runSpeed = 2.3f;                // « courir », à son âge...
            brain.workStartHour = 9.5f;           // il se lève tard (vers 8h30)
            brain.workEndHour = 18f;
            brain.sleepHour = 22f;
            brain.defendsVillage = false;         // trop vieux : il sonne la cloche, les braves se battent
            brain.lectern = lectern;
            brain.bell = bell;
            brain.arena = arena;
            brain.lecternSpot = lecternRoot.TransformPoint(new Vector3(0f, 0f, -0.75f)); // derrière le pupitre
            brain.lecternLookAt = lecternPos + Vector3.up;
            brain.benchSpot = bench.TransformPoint(new Vector3(0f, 0f, 0.35f));
            brain.benchLookAt = bench.TransformPoint(new Vector3(0f, 0f, 4f)) + Vector3.up;
            brain.campfireCenter = new Vector3(0f, 0.5f, 3f);
            brain.birds = birds;
            lectern.elder = brain;
            arena.elder = brain;

            // Sa canne, dans la main droite.
            HumanoidRig rig = brain.GetComponentInChildren<HumanoidRig>();
            if (rig != null && rig.handSocket != null)
            {
                var cane = Visuals.Primitive(PrimitiveType.Cylinder, "Canne", rig.handSocket, new Vector3(0f, 0f, 0.42f), new Vector3(0.05f, 0.45f, 0.05f), dark, false);
                cane.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        // ------------------------------------------------------------------ Villageois (sans boutique)

        /// <summary>La maison et le champ de Hugo, au sud-est ; la maison de Maëlle et de ses enfants, à l'ouest.</summary>
        private static readonly Vector3 FarmerHouse = new Vector3(22f, 0f, -13f);
        private static readonly Vector3 FieldCenter = new Vector3(22f, 0f, -21.5f);
        private static readonly Vector3 WasherHouse = new Vector3(-19f, 0f, 0f);
        /// <summary>Brann habite la maison libre au nord-est de la place (la plus proche de la forêt).</summary>
        private static readonly Vector3 WoodcutterHouse = new Vector3(13f, 0f, 10f);

        /// <summary>
        /// Les villageois sans boutique (un seul cerveau : CommonerBrain, le métier change) :
        /// Hugo le fermier (champ, poules, chien), Brann le bûcheron (tas de bois),
        /// Maëlle la lavandière (baquet, corde à linge) et ses enfants Pip et Lune.
        /// </summary>
        private void CreateCommoners(Transform parent)
        {
            var root = new GameObject("Villageois").transform;
            root.SetParent(parent, false);
            Transform archery = FindFirstObjectByType<ArcheryTarget>()?.transform;
            Smithy smithy = FindFirstObjectByType<Smithy>();
            // Un hasard à part : le reste du monde (forêt, carrière...) reste placé comme avant.
            Random.State before = Random.state;
            Random.InitState(seed + 23);

            // ---- Hugo, le fermier
            House(root, FarmerHouse);
            VillageField field = CreateField(root);
            var hugo = CreateVillager<CommonerBrain>(root, new VillagerSetup
            {
                id = "fermier_hugo",
                name = "Hugo",
                role = "Fermier",
                look = new HumanoidLook
                {
                    skin = new Color(0.88f, 0.68f, 0.52f), shirt = new Color(0.72f, 0.66f, 0.45f), // chemise de lin
                    pants = new Color(0.35f, 0.3f, 0.22f), hair = new Color(0.55f, 0.4f, 0.22f), beard = true,
                    widthScale = 1.08f,
                },
                personality = new NPCPersonality { talkative = 0.55f, greed = 0.45f, courage = 0.3f, diligence = 0.85f },
                maxHealth = 60f,
                housePosition = FarmerHouse,
                wellSpot = P(5.15f, 7.15f),
                campfireSpot = P(-2.6f, 3f),
            });
            hugo.trade = CommonerTrade.Farmer;
            hugo.currency = Content.Gold;
            hugo.field = field;
            hugo.archeryTarget = archery;
            hugo.workStartHour = 7f;              // aux champs dès l'aube
            hugo.workEndHour = 18f;
            hugo.carryProp = HandProp(hugo, "Panier", PrimitiveType.Cylinder, new Vector3(0.35f, 0.12f, 0.35f), new Color(0.6f, 0.45f, 0.25f));
            foreach (var chicken in field.chickens) chicken.owner = hugo;

            // Son chien, Croc : il dort devant la porte de Hugo et aboie quand un monstre approche.
            Vector3 farmDoor = FarmerHouse + Flat(VillageCenter - FarmerHouse) * 2.8f;
            FarmAnimal dog = Dog(root, farmDoor + Vector3.Cross(Vector3.up, Flat(VillageCenter - FarmerHouse)) * 1.4f);
            dog.owner = hugo;
            dog.animalId = "croc";
            dog.properName = true;

            // La vache, l'âne d'Elva, le chat de l'auberge.
            CreateVillageAnimals(root, field, hugo);

            // ---- Brann, le bûcheron
            Woodpile pile = CreateWoodpile(root, P(17.5f, 8.5f));
            var brann = CreateVillager<CommonerBrain>(root, new VillagerSetup
            {
                id = "bucheron_brann",
                name = "Brann",
                role = "Bûcheron",
                look = new HumanoidLook
                {
                    skin = new Color(0.82f, 0.62f, 0.48f), shirt = new Color(0.55f, 0.18f, 0.14f),  // chemise à carreaux rouge
                    pants = new Color(0.25f, 0.24f, 0.2f), hair = new Color(0.3f, 0.18f, 0.1f), beard = true,
                    heightScale = 1.06f, widthScale = 1.18f,
                },
                personality = new NPCPersonality { talkative = 0.25f, greed = 0.5f, courage = 0.85f, diligence = 0.75f },
                maxHealth = 85f,
                housePosition = WoodcutterHouse,
                wellSpot = P(6.1f, 6.7f),
                campfireSpot = P(-2.4f, 1.2f),
            });
            brann.trade = CommonerTrade.Woodcutter;
            brann.currency = Content.Gold;
            brann.woodpile = pile;
            brann.woodpileSpot = P(16.2f, 7.6f);
            brann.smithy = smithy;
            brann.smithyDropSpot = P(-6.2f, 4f);
            brann.campfireLogSpot = P(2.4f, 4.4f);
            brann.archeryTarget = archery;
            brann.defendsVillage = true;           // la hache à la main, il affronte ce qui entre au village
            brann.defendDamage = 14f;
            pile.wood = Content.Wood;
            pile.currency = Content.Gold;
            brann.carryProp = HandProp(brann, "Fagot", PrimitiveType.Cylinder, new Vector3(0.3f, 0.45f, 0.3f), new Color(0.45f, 0.3f, 0.17f));

            // Ses coins de coupe, à l'orée de la forêt de l'est (ses propres arbres).
            var cut = new GameObject("Coupe de Brann").transform;
            cut.SetParent(root, false);
            foreach (var tree in new[] { P(26f, -2f), P(24.5f, -6.5f), P(29f, -5f) })
            {
                Tree(cut, tree);
                brann.chopTrees.Add(tree);
                brann.chopSpots.Add(tree + Flat(VillageCenter - tree) * 1.4f);
            }

            // ---- Maëlle, la lavandière (et la commère du village)
            House(root, WasherHouse);
            var maelle = CreateVillager<CommonerBrain>(root, new VillagerSetup
            {
                id = "lavandiere_maelle",
                name = "Maëlle",
                role = "Lavandière",
                feminine = true,
                look = new HumanoidLook
                {
                    feminine = true, dress = true, skin = new Color(0.93f, 0.76f, 0.62f),
                    shirt = new Color(0.36f, 0.48f, 0.6f), pants = new Color(0.3f, 0.34f, 0.42f),
                    hair = new Color(0.62f, 0.3f, 0.14f), hairStyle = HairStyle.Ponytail,
                },
                personality = new NPCPersonality { talkative = 0.95f, greed = 0.4f, courage = 0.45f, diligence = 0.6f },
                maxHealth = 55f,
                housePosition = WasherHouse,
                wellSpot = P(2.85f, 7.15f),
                campfireSpot = P(2.6f, 3f),
            });
            maelle.trade = CommonerTrade.Washer;
            maelle.currency = Content.Gold;
            maelle.archeryTarget = archery;
            maelle.carryProp = HandProp(maelle, "Seau", PrimitiveType.Cylinder, new Vector3(0.28f, 0.16f, 0.28f), new Color(0.5f, 0.38f, 0.25f));
            CreateLaundry(root, maelle);

            // ---- Pip et Lune, ses enfants (même maison)
            CommonerBrain pip = CreateChild(root, "enfant_pip", "Pip", false, P(1.9f, 6.7f), P(-0.9f, 5.4f), archery,
                                            new Color(0.75f, 0.55f, 0.2f), new Color(0.62f, 0.3f, 0.14f));
            CommonerBrain lune = CreateChild(root, "enfant_lune", "Lune", true, P(6f, 5.2f), P(0.9f, 5.4f), archery,
                                             new Color(0.55f, 0.35f, 0.6f), new Color(0.62f, 0.3f, 0.14f));
            pip.leader = true;
            pip.playmate = lune;
            lune.playmate = pip;
            pip.mother = maelle;
            lune.mother = maelle;
            maelle.children.Add(pip);
            maelle.children.Add(lune);
            Random.state = before;
        }

        private static Color Dim(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a);

        private CommonerBrain CreateChild(Transform parent, string id, string name, bool girl, Vector3 wellSpot, Vector3 storySpot,
                                          Transform archery, Color clothes, Color hair)
        {
            var child = CreateVillager<CommonerBrain>(parent, new VillagerSetup
            {
                id = id,
                name = name,
                role = "Enfant",
                feminine = girl,
                look = new HumanoidLook
                {
                    feminine = girl, dress = girl, skin = new Color(0.93f, 0.77f, 0.63f), shirt = clothes,
                    pants = new Color(0.35f, 0.3f, 0.25f), hair = hair, hairStyle = girl ? HairStyle.Long : HairStyle.Short,
                    heightScale = 0.62f, widthScale = 0.72f,
                },
                personality = new NPCPersonality { talkative = 0.8f, greed = 0.3f, courage = 0.25f, diligence = 0.5f },
                maxHealth = 30f,
                housePosition = WasherHouse,
                wellSpot = wellSpot,
                campfireSpot = storySpot,
            });
            child.trade = CommonerTrade.Child;
            child.archeryTarget = archery;
            child.storySpot = storySpot;
            child.playCenter = P(-13f, -3f);    // entre la maison de Maëlle et l'établi
            child.playRadius = 4.5f;
            child.workStartHour = 9f;             // les jeux commencent après le petit déjeuner
            child.workEndHour = 17.5f;
            child.sleepHour = 20.5f;              // couchés tôt
            child.walkSpeed = 1.9f;
            child.runSpeed = 4.6f;
            child.defendsVillage = false;
            return child;
        }

        /// <summary>Un objet porté dans la main (caché tant qu'il ne transporte rien).</summary>
        private static GameObject HandProp(NPCAgent npc, string name, PrimitiveType shape, Vector3 size, Color color)
        {
            HumanoidRig rig = npc.GetComponentInChildren<HumanoidRig>();
            if (rig == null || rig.handSocket == null) return null;
            var prop = Visuals.Primitive(shape, name, rig.handSocket, new Vector3(0f, -0.1f, 0.12f), size, color, false);
            prop.SetActive(false);
            return prop;
        }

        /// <summary>Le champ : 6 parcelles (3 × 2), le poulailler et ses poules, le panier au bord du champ.</summary>
        private VillageField CreateField(Transform parent)
        {
            var root = new GameObject("Champ de Hugo").transform;
            root.SetParent(parent, false);
            root.position = FieldCenter;
            Patch("Terre du champ", FieldCenter, 12f, Dirt, WorldTerrain.Paint.ForestFloor);
            var field = root.gameObject.AddComponent<VillageField>();
            field.produce = Content.Vegetables;
            field.currency = Content.Gold;
            Color dark = new Color(0.4f, 0.26f, 0.14f);

            // Les parcelles. État de départ : deux mûres, deux semées, une labourée, une en friche.
            FieldPlot.Stage[] stages = { FieldPlot.Stage.Ripe, FieldPlot.Stage.Sown, FieldPlot.Stage.Plowed,
                                         FieldPlot.Stage.Ripe, FieldPlot.Stage.Sown, FieldPlot.Stage.Fallow };
            float[] progress = { 1f, 0.6f, 0f, 1f, 0.25f, 0f };
            int index = 0;
            foreach (var z in new[] { 2f, -2f })
                foreach (var x in new[] { -3f, 0f, 3f })
                {
                    var plotRoot = new GameObject("Parcelle").transform;
                    plotRoot.SetParent(root, false);
                    plotRoot.localPosition = new Vector3(x, 0f, z);
                    var soil = Visuals.Primitive(PrimitiveType.Cube, "Terre", plotRoot, new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.06f, 3f), Dirt);
                    soil.GetComponent<Collider>().isTrigger = true; // on le récolte [E] ; on marche dessus
                    var plot = plotRoot.gameObject.AddComponent<FieldPlot>();
                    plot.field = field;
                    plot.soil = soil.GetComponent<Renderer>();
                    for (int row = 0; row < 2; row++)
                        for (int col = 0; col < 3; col++)
                        {
                            Vector3 local = new Vector3(-0.7f + col * 0.7f, 0f, -0.7f + row * 1.4f);
                            var sprout = Visuals.Primitive(PrimitiveType.Cylinder, "Plant", plotRoot, local + Vector3.up * 0.2f,
                                                           new Vector3(0.22f, 0.2f, 0.22f), new Color(0.3f, 0.6f, 0.2f), false);
                            plot.sprouts.Add(sprout.transform);
                            var crop = Visuals.Primitive(PrimitiveType.Sphere, "Légume", plotRoot, local + Vector3.up * 0.12f,
                                                         Vector3.one * 0.24f, col == 1 ? new Color(0.85f, 0.85f, 0.6f) : new Color(0.95f, 0.5f, 0.12f), false);
                            plot.crops.Add(crop);
                        }
                    plot.Restore(stages[index], progress[index], NPCAgent.Day);
                    field.plots.Add(plot);
                    index++;
                }

            // Le panier, au bord du champ côté maison.
            var basket = Visuals.Primitive(PrimitiveType.Cylinder, "Panier de légumes", root, new Vector3(-2f, 0.2f, 4.3f), new Vector3(0.6f, 0.2f, 0.6f), new Color(0.6f, 0.45f, 0.25f), false);
            Visuals.Primitive(PrimitiveType.Sphere, "Légumes", basket.transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 0.6f, 0.8f), new Color(0.95f, 0.5f, 0.12f), false);
            field.basketVisual = basket;

            // Le poulailler : une petite cabane sur pieds.
            Vector3 coop = P(27.5f, -17f);
            var coopRoot = new GameObject("Poulailler").transform;
            coopRoot.SetParent(root, false);
            coopRoot.position = coop;
            coopRoot.rotation = Quaternion.LookRotation(Flat(FieldCenter - coop));
            Visuals.Primitive(PrimitiveType.Cube, "Cabane", coopRoot, new Vector3(0f, 0.75f, 0f), new Vector3(1.4f, 0.9f, 1.1f), Wood);
            var coopRoof = Visuals.Primitive(PrimitiveType.Cube, "Toit", coopRoot, new Vector3(0f, 1.25f, 0f), new Vector3(1.1f, 1.1f, 1.3f), Roof, false);
            coopRoof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            foreach (var px in new[] { -0.6f, 0.6f })
                Visuals.Primitive(PrimitiveType.Cube, "Pied", coopRoot, new Vector3(px, 0.15f, 0f), new Vector3(0.08f, 0.3f, 0.08f), dark, false);
            var ramp = Visuals.Primitive(PrimitiveType.Cube, "Rampe", coopRoot, new Vector3(0f, 0.18f, 0.85f), new Vector3(0.35f, 0.04f, 0.8f), Wood, false);
            ramp.transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);
            field.coopSpot = coopRoot.TransformPoint(new Vector3(0f, 0f, 2.2f));
            Vector3 coopDoor = coopRoot.TransformPoint(new Vector3(0f, 0f, 1.3f)); // au pied de la rampe : les poules « rentrent » là

            // Le nid (on achète ou on prend les œufs [E]) : de la paille et des œufs visibles.
            var nest = Visuals.Primitive(PrimitiveType.Cylinder, "Nid", coopRoot, new Vector3(0.45f, 0.36f, 0.62f), new Vector3(0.4f, 0.06f, 0.4f), new Color(0.85f, 0.75f, 0.4f));
            nest.GetComponent<Collider>().isTrigger = true;
            for (int i = 0; i < 6; i++)
                field.nestVisuals.Add(Visuals.Primitive(PrimitiveType.Sphere, "Œuf", coopRoot,
                                                        new Vector3(0.33f + (i % 3) * 0.12f, 0.43f, 0.56f + (i / 3) * 0.12f),
                                                        new Vector3(0.07f, 0.09f, 0.07f), new Color(0.95f, 0.9f, 0.78f), false));
            var coopInteract = coopRoot.gameObject.AddComponent<ChickenCoop>();
            coopInteract.field = field;
            field.eggItem = Content.Eggs;
            field.milkItem = Content.Milk;

            Color[] feathers = { new Color(0.95f, 0.93f, 0.88f), new Color(0.6f, 0.35f, 0.18f), new Color(0.9f, 0.9f, 0.85f), new Color(0.25f, 0.2f, 0.18f), new Color(0.75f, 0.5f, 0.25f) };
            for (int i = 0; i < feathers.Length; i++)
            {
                FarmAnimal hen = Chicken(root, field.coopSpot + new Vector3(Random.Range(-1.5f, 1.5f), 0f, Random.Range(-1.5f, 1.5f)), field.coopSpot, coopDoor, feathers[i]);
                hen.animalId = $"poule_{i}";
                hen.nest = field;
                field.chickens.Add(hen);
            }
            field.chickens.Add(Rooster(root, field.coopSpot + new Vector3(1f, 0f, 0.5f), field.coopSpot, coopDoor));
            return field;
        }

        private FarmAnimal AnimalBody(Transform parent, string name, Vector3 position, float height, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position + Vector3.up * 0.1f;
            var controller = go.AddComponent<CharacterController>();
            controller.height = Mathf.Max(height, radius * 2f);
            controller.radius = radius;
            controller.center = new Vector3(0f, controller.height * 0.5f, 0f);
            go.AddComponent<Health>().SetMax(20f);
            AddAnimationHooks(go);
            var animal = go.AddComponent<FarmAnimal>();
            animal.displayName = name;
            animal.villageCenter = VillageCenter;
            return animal;
        }

        private FarmAnimal Chicken(Transform parent, Vector3 position, Vector3 home, Vector3 shelter, Color feathers)
        {
            FarmAnimal hen = AnimalBody(parent, "Poule", position, 0.4f, 0.15f);
            Transform t = hen.transform;
            Visuals.Primitive(PrimitiveType.Sphere, "Corps", t, new Vector3(0f, 0.2f, 0f), new Vector3(0.24f, 0.22f, 0.32f), feathers, false);
            Visuals.Primitive(PrimitiveType.Sphere, "Tête", t, new Vector3(0f, 0.36f, 0.13f), Vector3.one * 0.12f, feathers, false);
            Visuals.Primitive(PrimitiveType.Cube, "Crête", t, new Vector3(0f, 0.43f, 0.13f), new Vector3(0.02f, 0.05f, 0.07f), new Color(0.85f, 0.15f, 0.12f), false);
            Visuals.Primitive(PrimitiveType.Cube, "Bec", t, new Vector3(0f, 0.35f, 0.2f), new Vector3(0.03f, 0.03f, 0.05f), new Color(0.95f, 0.7f, 0.2f), false);
            Visuals.Primitive(PrimitiveType.Cube, "Queue", t, new Vector3(0f, 0.3f, -0.16f), new Vector3(0.06f, 0.14f, 0.08f), Dim(feathers, 0.85f), false);
            hen.kind = FarmAnimal.Kind.Chicken;
            hen.home = home;
            hen.shelter = shelter;
            hen.wanderRadius = 3.5f;
            hen.walkSpeed = 0.7f;
            hen.runSpeed = 2.4f;
            return hen;
        }

        private FarmAnimal Dog(Transform parent, Vector3 position)
        {
            FarmAnimal dog = AnimalBody(parent, "Croc", position, 0.7f, 0.25f);
            Transform t = dog.transform;
            Color fur = new Color(0.45f, 0.32f, 0.2f);
            Visuals.Primitive(PrimitiveType.Capsule, "Corps", t, new Vector3(0f, 0.42f, 0f), new Vector3(0.3f, 0.32f, 0.3f), fur, false)
                   .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Visuals.Primitive(PrimitiveType.Sphere, "Tête", t, new Vector3(0f, 0.62f, 0.36f), Vector3.one * 0.22f, fur, false);
            Visuals.Primitive(PrimitiveType.Cube, "Museau", t, new Vector3(0f, 0.58f, 0.5f), new Vector3(0.1f, 0.09f, 0.12f), Dim(fur, 0.8f), false);
            foreach (var x in new[] { -0.08f, 0.08f })
                Visuals.Primitive(PrimitiveType.Cube, "Oreille", t, new Vector3(x, 0.74f, 0.32f), new Vector3(0.05f, 0.1f, 0.04f), Dim(fur, 0.7f), false);
            foreach (var x in new[] { -0.1f, 0.1f })
                foreach (var z in new[] { -0.17f, 0.17f })
                    Visuals.Primitive(PrimitiveType.Cylinder, "Patte", t, new Vector3(x, 0.14f, z), new Vector3(0.07f, 0.14f, 0.07f), Dim(fur, 0.85f), false);
            var tail = Visuals.Primitive(PrimitiveType.Cylinder, "Queue", t, new Vector3(0f, 0.55f, -0.33f), new Vector3(0.04f, 0.12f, 0.04f), fur, false);
            tail.transform.localRotation = Quaternion.Euler(-40f, 0f, 0f);
            WorldModelLibrary.TryReplaceCreature(t, "chien", 0.6f, false, WorldModelLibrary.DirectChildren(t));
            dog.kind = FarmAnimal.Kind.Dog;
            dog.home = position;
            dog.walkSpeed = 1.6f;
            dog.runSpeed = 4.8f;
            return dog;
        }

        // ------------------------------------------------------------------ Animaux du village

        /// <summary>
        /// La vache de Hugo (enclos et étable, à l'est du champ), l'âne d'Elva (poteau près de l'étal, écurie près de sa maison,
        /// charrette pour les voyages) et le chat de l'auberge.
        /// </summary>
        private void CreateVillageAnimals(Transform parent, VillageField field, CommonerBrain hugo)
        {
            var root = new GameObject("Animaux du village").transform;
            root.SetParent(parent, false);
            Color dark = new Color(0.4f, 0.26f, 0.14f);

            // ---- Brune, la vache : un enclos (clôture décorative) et une étable.
            Vector3 pen = P(31f, -22f);
            Patch("Herbe de l'enclos", pen, 9f, Grass, WorldTerrain.Paint.Grass);
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f;
                Vector3 post = pen + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 4.4f;
                Visuals.Primitive(PrimitiveType.Cylinder, "Piquet", root, post + Vector3.up * 0.55f, new Vector3(0.1f, 0.55f, 0.1f), dark, false);
                float b = (i + 0.5f) * Mathf.PI * 2f / 14f;
                var rail = Visuals.Primitive(PrimitiveType.Cube, "Lisse", root, pen + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * 4.35f + Vector3.up * 0.8f,
                                             new Vector3(0.05f, 0.06f, 2f), Wood, false);
                rail.transform.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(b), 0f, Mathf.Cos(b)));
            }
            Vector3 stablePos = P(31f, -28.5f);
            Transform stable = SmallShed(root, "Étable", stablePos, new Vector3(3.4f, 2.2f, 2.6f), pen);
            FarmAnimal cow = Cow(root, pen);
            cow.home = pen;
            cow.shelter = stable.TransformPoint(new Vector3(0f, 0f, 1.9f));
            cow.owner = hugo;
            field.cow = cow;

            // ---- Pâquerette, l'âne d'Elva : un poteau près de l'étal, une écurie près de sa maison.
            MerchantBrain elva = null;
            foreach (var m in FindObjectsByType<MerchantBrain>(FindObjectsSortMode.None))
                if (m.npcName == "Elva") elva = m;
            Vector3 post2 = P(8.8f, -1f);
            Visuals.Primitive(PrimitiveType.Cylinder, "Poteau d'attache", root, post2 + Vector3.up * 0.6f, new Vector3(0.12f, 0.6f, 0.12f), dark);
            Vector3 stall2 = P(18.5f, -6.5f);
            Transform stall = SmallShed(root, "Écurie d'Elva", stall2, new Vector3(2.4f, 2f, 2.2f), VillageCenter);
            FarmAnimal donkey = Donkey(root, post2 + new Vector3(0.9f, 0f, 0.4f));
            donkey.home = post2 + new Vector3(0.9f, 0f, 0.4f);
            donkey.shelter = stall.TransformPoint(new Vector3(0f, 0f, 1.7f));
            donkey.owner = elva;

            // ---- Mistigri, le chat de l'auberge : l'âtre le jour, le village la nuit.
            Inn inn = FindFirstObjectByType<Inn>();
            InnkeeperBrain gaspard = FindFirstObjectByType<InnkeeperBrain>();
            if (inn != null && inn.building != null)
            {
                FarmAnimal cat = Cat(root, inn.DoorOutside);
                cat.insideSpot = inn.building.TransformPoint(new Vector3(2.2f, 0f, -1.4f)); // devant l'âtre
                cat.doorSpot = inn.DoorOutside;
                cat.home = P(5f, 10f);         // la nuit : entre l'auberge, le puits et le feu de camp
                cat.wanderRadius = 7f;
                cat.owner = gaspard;
            }
        }

        /// <summary>Un petit abri de bois (étable, écurie), la porte tournée vers « facing ».</summary>
        private Transform SmallShed(Transform parent, string name, Vector3 position, Vector3 size, Vector3 facing)
        {
            var shed = new GameObject(name).transform;
            shed.SetParent(parent, false);
            shed.position = position;
            shed.rotation = Quaternion.LookRotation(Flat(facing - position));
            Visuals.Primitive(PrimitiveType.Cube, "Murs", shed, new Vector3(0f, size.y * 0.5f, 0f), size, Wood);
            var roof = Visuals.Primitive(PrimitiveType.Cube, "Toit", shed, new Vector3(0f, size.y, 0f), new Vector3(size.x * 0.75f, size.x * 0.75f, size.z + 0.4f), Roof, false);
            roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Visuals.Primitive(PrimitiveType.Cube, "Porte", shed, new Vector3(0f, size.y * 0.4f, size.z * 0.5f + 0.01f), new Vector3(1.1f, size.y * 0.8f, 0.05f), new Color(0.3f, 0.2f, 0.12f), false);
            return shed;
        }

        private FarmAnimal Rooster(Transform parent, Vector3 position, Vector3 home, Vector3 shelter)
        {
            FarmAnimal rooster = Chicken(parent, position, home, shelter, new Color(0.75f, 0.35f, 0.15f));
            rooster.kind = FarmAnimal.Kind.Rooster;
            rooster.displayName = "Coq";
            rooster.animalId = "coq";
            rooster.gameObject.name = "Coq";
            rooster.transform.localScale = Vector3.one * 1.2f;
            Visuals.Primitive(PrimitiveType.Cube, "Grande crête", rooster.transform, new Vector3(0f, 0.46f, 0.12f), new Vector3(0.03f, 0.08f, 0.1f), new Color(0.9f, 0.12f, 0.1f), false);
            Visuals.Primitive(PrimitiveType.Cube, "Plumes de queue", rooster.transform, new Vector3(0f, 0.38f, -0.2f), new Vector3(0.05f, 0.24f, 0.1f), new Color(0.1f, 0.25f, 0.2f), false);
            return rooster;
        }

        private FarmAnimal Cow(Transform parent, Vector3 position)
        {
            FarmAnimal cow = AnimalBody(parent, "Brune", position, 1.4f, 0.5f);
            cow.GetComponent<Health>().SetMax(120f);
            Transform t = cow.transform;
            Color hide = new Color(0.45f, 0.28f, 0.16f), white = new Color(0.92f, 0.9f, 0.85f);
            Visuals.Primitive(PrimitiveType.Cube, "Corps", t, new Vector3(0f, 0.95f, 0f), new Vector3(0.75f, 0.7f, 1.6f), hide, false);
            Visuals.Primitive(PrimitiveType.Cube, "Tache", t, new Vector3(0.38f, 1f, 0.2f), new Vector3(0.02f, 0.4f, 0.5f), white, false);
            Visuals.Primitive(PrimitiveType.Cube, "Tête", t, new Vector3(0f, 1.15f, 0.95f), new Vector3(0.4f, 0.4f, 0.5f), hide, false);
            Visuals.Primitive(PrimitiveType.Cube, "Mufle", t, new Vector3(0f, 1.02f, 1.22f), new Vector3(0.32f, 0.22f, 0.12f), new Color(0.85f, 0.65f, 0.6f), false);
            foreach (var x in new[] { -0.18f, 0.18f })
                Visuals.Primitive(PrimitiveType.Cylinder, "Corne", t, new Vector3(x, 1.4f, 0.95f), new Vector3(0.05f, 0.08f, 0.05f), white, false);
            foreach (var x in new[] { -0.27f, 0.27f })
                foreach (var z in new[] { -0.6f, 0.6f })
                    Visuals.Primitive(PrimitiveType.Cylinder, "Patte", t, new Vector3(x, 0.3f, z), new Vector3(0.14f, 0.3f, 0.14f), hide, false);
            Visuals.Primitive(PrimitiveType.Sphere, "Pis", t, new Vector3(0f, 0.55f, -0.3f), new Vector3(0.28f, 0.16f, 0.28f), new Color(0.9f, 0.7f, 0.68f), false);
            WorldModelLibrary.TryReplaceCreature(t, "vache", 1.5f, false, WorldModelLibrary.DirectChildren(t));
            cow.kind = FarmAnimal.Kind.Cow;
            cow.animalId = "brune";
            cow.properName = true;
            cow.wanderRadius = 3f;
            cow.walkSpeed = 0.6f;
            cow.runSpeed = 2.2f;
            return cow;
        }

        private FarmAnimal Donkey(Transform parent, Vector3 position)
        {
            FarmAnimal donkey = AnimalBody(parent, "Pâquerette", position, 1.2f, 0.4f);
            donkey.GetComponent<Health>().SetMax(80f);
            Transform t = donkey.transform;
            Color coat = new Color(0.5f, 0.47f, 0.44f), belly = new Color(0.82f, 0.8f, 0.76f);
            Visuals.Primitive(PrimitiveType.Cube, "Corps", t, new Vector3(0f, 0.85f, 0f), new Vector3(0.5f, 0.55f, 1.2f), coat, false);
            Visuals.Primitive(PrimitiveType.Cube, "Ventre", t, new Vector3(0f, 0.6f, 0f), new Vector3(0.46f, 0.08f, 1f), belly, false);
            var neck = Visuals.Primitive(PrimitiveType.Cube, "Cou", t, new Vector3(0f, 1.15f, 0.6f), new Vector3(0.26f, 0.5f, 0.28f), coat, false);
            neck.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
            Visuals.Primitive(PrimitiveType.Cube, "Tête", t, new Vector3(0f, 1.32f, 0.88f), new Vector3(0.26f, 0.28f, 0.48f), coat, false);
            Visuals.Primitive(PrimitiveType.Cube, "Museau", t, new Vector3(0f, 1.26f, 1.12f), new Vector3(0.24f, 0.2f, 0.06f), belly, false);
            foreach (var x in new[] { -0.08f, 0.08f })
                Visuals.Primitive(PrimitiveType.Cube, "Oreille", t, new Vector3(x, 1.62f, 0.78f), new Vector3(0.06f, 0.3f, 0.05f), coat, false);
            foreach (var x in new[] { -0.17f, 0.17f })
                foreach (var z in new[] { -0.45f, 0.45f })
                    Visuals.Primitive(PrimitiveType.Cylinder, "Patte", t, new Vector3(x, 0.3f, z), new Vector3(0.1f, 0.3f, 0.1f), coat, false);

            WorldModelLibrary.TryReplaceCreature(t, "anesse", 1.6f, false, WorldModelLibrary.DirectChildren(t));

            // La charrette, attelée derrière (visible pendant les voyages seulement).
            var cart = new GameObject("Charrette").transform;
            cart.SetParent(t, false);
            cart.localPosition = new Vector3(0f, 0f, -1.9f);
            Visuals.Primitive(PrimitiveType.Cube, "Caisse", cart, new Vector3(0f, 0.75f, 0f), new Vector3(1.2f, 0.45f, 1.4f), Wood, false);
            Visuals.Primitive(PrimitiveType.Cube, "Chargement", cart, new Vector3(0f, 1.05f, 0f), new Vector3(1f, 0.2f, 1.2f), new Color(0.8f, 0.72f, 0.5f), false);
            foreach (var x in new[] { -0.68f, 0.68f })
            {
                var wheel = Visuals.Primitive(PrimitiveType.Cylinder, "Roue", cart, new Vector3(x, 0.45f, 0f), new Vector3(0.9f, 0.04f, 0.9f), new Color(0.3f, 0.2f, 0.12f), false);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Visuals.Primitive(PrimitiveType.Cube, "Brancard", cart, new Vector3(x * 0.45f, 0.75f, 1.1f), new Vector3(0.05f, 0.05f, 1.2f), Wood, false);
            }
            donkey.cart = cart.gameObject;

            donkey.kind = FarmAnimal.Kind.Donkey;
            donkey.animalId = "paquerette";
            donkey.properName = true;
            donkey.wanderRadius = 1.2f;
            donkey.walkSpeed = 1.6f;   // elle suit le pas d'Elva
            donkey.runSpeed = 4f;
            return donkey;
        }

        private FarmAnimal Cat(Transform parent, Vector3 position)
        {
            FarmAnimal cat = AnimalBody(parent, "Mistigri", position, 0.35f, 0.15f);
            Transform t = cat.transform;
            Color fur = new Color(0.3f, 0.28f, 0.26f), stripes = new Color(0.55f, 0.45f, 0.35f);
            Visuals.Primitive(PrimitiveType.Capsule, "Corps", t, new Vector3(0f, 0.2f, 0f), new Vector3(0.16f, 0.2f, 0.16f), fur, false)
                   .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Visuals.Primitive(PrimitiveType.Sphere, "Tête", t, new Vector3(0f, 0.3f, 0.22f), Vector3.one * 0.14f, fur, false);
            foreach (var x in new[] { -0.04f, 0.04f })
                Visuals.Primitive(PrimitiveType.Cube, "Oreille", t, new Vector3(x, 0.38f, 0.22f), new Vector3(0.03f, 0.05f, 0.02f), fur, false);
            Visuals.Primitive(PrimitiveType.Cube, "Rayure", t, new Vector3(0f, 0.28f, 0f), new Vector3(0.12f, 0.02f, 0.25f), stripes, false);
            var tail = Visuals.Primitive(PrimitiveType.Cylinder, "Queue", t, new Vector3(0f, 0.32f, -0.24f), new Vector3(0.03f, 0.14f, 0.03f), fur, false);
            tail.transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);
            cat.kind = FarmAnimal.Kind.Cat;
            cat.animalId = "mistigri";
            cat.properName = true;
            cat.walkSpeed = 0.9f;
            cat.runSpeed = 4.5f;
            return cat;
        }

        /// <summary>Le tas de bois de Brann : un abri de bois et ses bûches (le nombre visible suit le stock).</summary>
        private Woodpile CreateWoodpile(Transform parent, Vector3 position)
        {
            var root = new GameObject("Tas de bois de Brann").transform;
            root.SetParent(parent, false);
            root.position = position;
            root.rotation = Quaternion.LookRotation(Flat(VillageCenter - position));
            Color dark = new Color(0.4f, 0.26f, 0.14f);
            foreach (var x in new[] { -1.1f, 1.1f })
                Visuals.Primitive(PrimitiveType.Cube, "Montant", root, new Vector3(x, 0.8f, -0.3f), new Vector3(0.12f, 1.6f, 0.12f), dark, false);
            Visuals.Primitive(PrimitiveType.Cube, "Auvent", root, new Vector3(0f, 1.65f, -0.1f), new Vector3(2.6f, 0.08f, 1.1f), Wood, false);
            var hit = Visuals.Primitive(PrimitiveType.Cube, "Zone du tas", root, new Vector3(0f, 0.5f, -0.2f), new Vector3(2.2f, 1f, 0.9f), Wood);
            hit.GetComponent<Renderer>().enabled = false;   // seulement pour le [E] et pour bloquer le passage
            var pile = root.gameObject.AddComponent<Woodpile>();
            for (int layer = 0; layer < 4; layer++)
                for (int i = 0; i < 5; i++)
                {
                    var log = Visuals.Primitive(PrimitiveType.Cylinder, "Bûche", root,
                                                new Vector3(-0.8f + i * 0.4f + (layer % 2) * 0.2f, 0.18f + layer * 0.32f, -0.2f),
                                                new Vector3(0.3f, 0.4f, 0.3f), new Color(0.5f, 0.34f, 0.2f), false);
                    log.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    pile.logVisuals.Add(log);
                }
            // Le billot, devant le tas.
            Visuals.Primitive(PrimitiveType.Cylinder, "Billot", root, new Vector3(0.9f, 0.3f, 1f), new Vector3(0.5f, 0.3f, 0.5f), new Color(0.45f, 0.3f, 0.18f), false);
            return pile;
        }

        /// <summary>Le baquet de Maëlle (près du puits) et sa corde à linge (derrière sa maison).</summary>
        private void CreateLaundry(Transform parent, CommonerBrain washer)
        {
            var root = new GameObject("Lavoir de Maëlle").transform;
            root.SetParent(parent, false);
            Color dark = new Color(0.4f, 0.26f, 0.14f);

            Vector3 tub = P(1.8f, 9f);
            Visuals.Primitive(PrimitiveType.Cylinder, "Baquet", root, tub + Vector3.up * 0.3f, new Vector3(0.9f, 0.3f, 0.9f), Wood);
            Visuals.Primitive(PrimitiveType.Cylinder, "Eau savonneuse", root, tub + Vector3.up * 0.61f, new Vector3(0.8f, 0.01f, 0.8f), new Color(0.75f, 0.85f, 0.9f), false);
            Visuals.Primitive(PrimitiveType.Cube, "Planche à laver", root, tub + new Vector3(0.25f, 0.6f, 0f), new Vector3(0.05f, 0.5f, 0.35f), dark, false);
            washer.washSpot = tub + new Vector3(-0.3f, 0f, 0.8f);
            washer.washLookAt = tub + Vector3.up * 0.5f;

            // La corde à linge, derrière la maison (côté ouest).
            Vector3 a = P(-23.5f, -2.5f), b = P(-23.5f, 2.5f);
            foreach (var pole in new[] { a, b })
                Visuals.Primitive(PrimitiveType.Cylinder, "Poteau", root, pole + Vector3.up * 1f, new Vector3(0.08f, 1f, 0.08f), dark, false);
            Visuals.Primitive(PrimitiveType.Cube, "Corde", root, (a + b) * 0.5f + Vector3.up * 1.9f, new Vector3(0.02f, 0.02f, 5f), new Color(0.85f, 0.8f, 0.65f), false);
            Color[] cloths = { new Color(0.92f, 0.9f, 0.85f), new Color(0.55f, 0.65f, 0.8f), new Color(0.85f, 0.85f, 0.8f), new Color(0.75f, 0.4f, 0.35f) };
            for (int i = 0; i < cloths.Length; i++)
            {
                var cloth = Visuals.Primitive(PrimitiveType.Cube, "Linge", root, P(-23.5f, -1.8f + i * 1.2f) + Vector3.up * 1.55f,
                                              new Vector3(0.02f, 0.7f, 0.9f), cloths[i], false);
                washer.laundry.Add(cloth);
            }
            washer.lineSpot = P(-22.4f, 0f);
            washer.lineLookAt = P(-23.5f, 0f) + Vector3.up * 1.5f;
        }

        /// <summary>Le gibier de la forêt de l'est : des cerfs au nord du camp, des lièvres à l'orée (ils fuient, puis reviennent).</summary>
        private void CreateGame()
        {
            var game = new GameObject("Gibier").transform;
            game.SetParent(world, false);
            // Un hasard à part : le reste du monde reste placé comme avant.
            Random.State before = Random.state;
            Random.InitState(seed + 11);

            foreach (var home in new[] { P(38f, 20f), P(44f, 23f), P(48f, 17f), P(35f, 26f) })
                Deer(game, home);
            foreach (var home in new[] { P(34f, 17f), P(29f, -4f), P(37f, -9f), P(51f, 9f), P(46f, 27f), P(25f, 20f) })
                Hare(game, home + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f)));

            Random.state = before;
        }

        private GameAnimal Deer(Transform parent, Vector3 position)
        {
            GameAnimal deer = GameAnimalAt(parent, "Cerf", position, 1.6f, 0.45f, 60f);
            ModelFactory.BuildDeer(deer.transform, new Color(0.55f, 0.38f, 0.22f));
            deer.walkSpeed = 1.3f;
            deer.fleeSpeed = 8.5f;
            deer.wanderRadius = 9f;
            deer.homeRadius = 26f;
            deer.fearRadius = 14f;
            deer.respawnTime = 180f;
            deer.loot.Add(new MonsterAI.LootEntry { item = Content.RawMeat, min = 2, max = 3, chance = 1f });
            deer.loot.Add(new MonsterAI.LootEntry { item = Content.Leather, min = 1, max = 2, chance = 1f });
            deer.loot.Add(new MonsterAI.LootEntry { item = Content.Antler, min = 1, max = 1, chance = 0.5f });
            return deer;
        }

        private GameAnimal Hare(Transform parent, Vector3 position)
        {
            GameAnimal hare = GameAnimalAt(parent, "Lièvre", position, 0.45f, 0.2f, 12f);
            ModelFactory.BuildHare(hare.transform, new Color(0.6f, 0.5f, 0.38f));
            hare.walkSpeed = 1.1f;
            hare.fleeSpeed = 7.5f;
            hare.wanderRadius = 5f;
            hare.homeRadius = 16f;
            hare.fearRadius = 9f;
            hare.respawnTime = 90f;
            hare.loot.Add(new MonsterAI.LootEntry { item = Content.RawMeat, min = 1, max = 1, chance = 1f });
            hare.loot.Add(new MonsterAI.LootEntry { item = Content.Leather, min = 1, max = 1, chance = 0.25f });
            return hare;
        }

        private GameAnimal GameAnimalAt(Transform parent, string displayName, Vector3 position, float height, float radius, float maxHealth)
        {
            var go = new GameObject(displayName);
            go.transform.SetParent(parent, false);
            go.transform.position = position + Vector3.up * 0.1f;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            var controller = go.AddComponent<CharacterController>();
            controller.height = Mathf.Max(height, radius * 2f);
            controller.radius = radius;
            controller.center = new Vector3(0f, controller.height * 0.5f, 0f);

            go.AddComponent<Health>().SetMax(maxHealth);
            AddAnimationHooks(go);
            var animal = go.AddComponent<GameAnimal>();
            animal.displayName = displayName;
            return animal;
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
                if (NPCAgent.FlatDistance(pos, HerbalistHouse) < 7f) continue; // la maison de l'herboriste, à l'orée
                if (NPCAgent.FlatDistance(pos, HuntersCamp) < 9f) continue;     // le camp des chasseurs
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
                fenrir.speciesId = "fenrir";
                fenrir.packId = "";
                fenrir.fleeHealth = 0f;
                fenrir.specialMaxRange = 9f;
                fenrir.specialCooldown = 5f;
                fenrir.specialDamageMultiplier = 1.5f;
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
                guardian.speciesId = "gardien";
                guardian.specialRadius = 5f;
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

            // Grondefer, la Reine Tisseuse, la lune rouge.
            CreateNewUniqueEvents(root, templates);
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
            player.transform.position = spawn;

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
            player.AddComponent<PlayerBuffs>();   // bonus de l'auberge (après SurvivalStats : il en règle les multiplicateurs)
            player.AddComponent<Inventory>();
            var equipment = player.AddComponent<PlayerEquipment>();
            var movement = player.AddComponent<PlayerMovement>();
            player.AddComponent<PlayerInteractor>();
            player.AddComponent<PlayerCombat>();

            var crafting = player.AddComponent<CraftingSystem>();
            crafting.knownRecipes.AddRange(Content.Recipes);
            crafting.learnableRecipes.AddRange(Content.LearnableRecipes); // l'herboriste peut les apprendre

            var building = player.AddComponent<BuildingSystem>();
            building.buildings.AddRange(Content.Buildings);

            player.AddComponent<UniqueItemTracker>();

            var respawn = player.AddComponent<PlayerRespawn>();
            respawn.spawnPoint = spawn;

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
                // Avec le menu principal, c'est « Jouer » qui ouvre la création ; sinon, elle s'ouvre tout de suite.
                if (!showMainMenu) new GameObject("Création du personnage").AddComponent<CharacterCreator>();
            }

            // Caméra
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camObject = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camObject.AddComponent<Camera>();
                camObject.AddComponent<AudioListener>();
            }
            cam.farClipPlane = emptyWorld ? 25000f : 500f; // monde vide : ton terrain peut faire des kilomètres (montagnes visibles de loin)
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
            // Ceux de la forêt chassent en meute (le premier qui vous voit hurle et appelle les autres).
            foreach (var p in new[] { new Vector3(62f, 0f, 22f), new Vector3(66f, 0f, 2f), new Vector3(56f, 0f, -12f) })
                Wolf(monsters, p).packId = "foret";
            // Ceux de la carrière sont des loups des rochers : leur morsure peut empoisonner (voir PlayerBuffs).
            Venomous(Wolf(monsters, new Vector3(-42f, 0f, 54f)));
            Venomous(Wolf(monsters, new Vector3(-58f, 0f, 36f)));

            // Le gardien des ruines.
            Golem(monsters, RuinsCenter);

            // Sangliers, ours, araignées, gobelins, squelettes.
            CreateNewMonsters(monsters);
        }

        private static void Venomous(MonsterAI wolf)
        {
            wolf.displayName = "Loup des rochers";
            wolf.speciesId = "loup_rochers";
            wolf.packId = "carriere";
            wolf.poisonChance = 0.35f;
            wolf.poisonHours = 2f;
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
            ai.speciesId = "loup";
            ai.barHeight = 1.7f;
            ai.attackWindup = 0.35f;                          // il se ramasse avant de mordre
            ai.special = MonsterAI.SpecialAttack.Pounce;      // de loin, il bondit
            ai.specialMinRange = 3f;
            ai.specialMaxRange = 6.5f;
            ai.specialCooldown = 6f;
            ai.specialWindup = 0.4f;
            ai.specialDamageMultiplier = 1.3f;
            ai.fleeHealth = 0.2f;                             // très blessé, il s'enfuit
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
            ai.speciesId = "golem";
            ai.attackWindup = 0.7f;
            ai.special = MonsterAI.SpecialAttack.GroundSlam;  // il lève les bras et frappe le sol
            ai.specialRadius = 4f;
            ai.specialWindup = 1f;
            ai.specialCooldown = 8f;
            ai.specialDamageMultiplier = 1.2f;
            ai.knockbackForce = 5f;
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

        // ------------------------------------------------------------------ Nouveaux monstres

        /// <summary>La tanière de l'ours (fond de la forêt), la grotte des araignées (carrière), le camp des gobelins (route de la carrière).</summary>
        private static readonly Vector3 BearDen = new Vector3(54f, 0f, 32f);
        private static readonly Vector3 SpiderCave = new Vector3(-66f, 0f, 62f);
        private static readonly Vector3 GoblinCampPos = new Vector3(-36f, 0f, 22f);

        /// <summary>Le corps commun d'une bête : contrôleur, vie, IA, crochets d'animation.</summary>
        private MonsterAI Beast(Transform parent, string name, Vector3 position, float height, float radius, float maxHealth)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position + Vector3.up * 0.1f;
            var controller = go.AddComponent<CharacterController>();
            controller.height = Mathf.Max(height, radius * 2f);
            controller.radius = radius;
            controller.center = new Vector3(0f, controller.height * 0.5f, 0f);
            go.AddComponent<Health>().SetMax(maxHealth);
            var ai = go.AddComponent<MonsterAI>();
            AddAnimationHooks(go);
            ai.displayName = name;
            return ai;
        }

        /// <summary>Un monstre humanoïde (gobelin, squelette) : le même corps animé que les PNJ.</summary>
        private MonsterAI HumanoidMonster(Transform parent, string name, Vector3 position, HumanoidLook look, float maxHealth)
        {
            MonsterAI ai = Beast(parent, name, position, 1.75f * look.heightScale, 0.3f, maxHealth);
            HumanoidRig rig = ModelFactory.BuildHumanoid(ai.transform, look);
            rig.gameObject.AddComponent<HumanoidAnimator>();
            return ai;
        }

        private MonsterAI Boar(Transform parent, Vector3 position)
        {
            MonsterAI boar = Beast(parent, "Sanglier", position, 1f, 0.45f, 70f);
            var boarShapes = ModelFactory.BuildBoar(boar.transform, new Color(0.3f, 0.24f, 0.18f));
            WorldModelLibrary.TryReplaceCreature(boar.transform, "sanglier", 0.95f, false, new[] { boarShapes.transform });
            boar.speciesId = "sanglier";
            boar.barHeight = 1.5f;
            boar.temper = MonsterAI.Temper.Passive;   // il fouille la terre... sauf si on s'approche trop
            boar.provokeRadius = 4.5f;
            boar.moveSpeed = 1.5f;
            boar.chaseSpeed = 5.5f;
            boar.wanderRadius = 7f;
            boar.detectionRadius = 10f;
            boar.attackRange = 1.7f;
            boar.attackDamage = 10f;
            boar.attackCooldown = 1.4f;
            boar.attackWindup = 0.45f;
            boar.special = MonsterAI.SpecialAttack.Charge;
            boar.specialMinRange = 4f;
            boar.specialMaxRange = 14f;
            boar.specialCooldown = 7f;
            boar.specialWindup = 0.8f;   // il gratte le sol : c'est le moment de s'écarter
            boar.specialDamageMultiplier = 1.5f;
            boar.stunSeconds = 1.5f;
            boar.knockbackForce = 4f;
            boar.fleeHealth = 0.2f;
            boar.leashRadius = 25f;
            boar.respawnTime = 120f;
            boar.loot.Add(new MonsterAI.LootEntry { item = Content.RawMeat, min = 2, max = 3, chance = 1f });
            boar.loot.Add(new MonsterAI.LootEntry { item = Content.Leather, min = 1, max = 1, chance = 1f });
            boar.loot.Add(new MonsterAI.LootEntry { item = Content.BoarTusk, min = 1, max = 2, chance = 0.6f });
            return boar;
        }

        private MonsterAI Bear(Transform parent, Vector3 position)
        {
            MonsterAI bear = Beast(parent, "Ours", position, 1.8f, 0.7f, 260f);
            ModelFactory.BuildBear(bear.transform, new Color(0.32f, 0.22f, 0.14f));
            bear.speciesId = "ours";
            bear.barHeight = 2.6f;
            bear.temper = MonsterAI.Temper.Territorial; // il se dresse et grogne avant d'attaquer
            bear.detectionRadius = 16f;
            bear.provokeRadius = 7f;
            bear.warnSeconds = 3f;
            bear.moveSpeed = 1.2f;
            bear.chaseSpeed = 4.6f;
            bear.wanderRadius = 5f;
            bear.attackRange = 2.4f;
            bear.attackDamage = 24f;
            bear.attackCooldown = 1.8f;
            bear.attackWindup = 0.6f;
            bear.special = MonsterAI.SpecialAttack.GroundSlam;
            bear.specialRadius = 3f;
            bear.specialWindup = 0.9f;
            bear.specialCooldown = 9f;
            bear.specialDamageMultiplier = 1.3f;
            bear.knockbackForce = 5f;
            bear.leashRadius = 22f;
            bear.respawnTime = 240f;
            bear.nightDamageMultiplier = 1.2f;
            bear.loot.Add(new MonsterAI.LootEntry { item = Content.RawMeat, min = 4, max = 6, chance = 1f });
            bear.loot.Add(new MonsterAI.LootEntry { item = Content.BearPelt, min = 1, max = 1, chance = 1f });
            bear.loot.Add(new MonsterAI.LootEntry { item = Content.BearClaw, min = 1, max = 2, chance = 0.7f });
            bear.loot.Add(new MonsterAI.LootEntry { item = Content.Gold, min = 8, max = 18, chance = 1f });
            return bear;
        }

        private MonsterAI Spider(Transform parent, Vector3 position, float scale = 1f)
        {
            MonsterAI spider = Beast(parent, "Araignée géante", position, 0.9f * scale, 0.6f * scale, 55f);
            var spiderShapes = ModelFactory.BuildSpider(spider.transform, new Color(0.18f, 0.15f, 0.13f), new Color(0.9f, 0.15f, 0.1f), scale);
            WorldModelLibrary.TryReplaceCreature(spider.transform, "araignee", 1.8f * scale, true, new[] { spiderShapes.transform });
            spider.speciesId = "araignee";
            spider.barHeight = 1.4f * scale;
            spider.detectionRadius = 7f;             // embusquée : elle voit de près...
            spider.nightDetectionMultiplier = 1.8f;  // ... sauf la nuit
            spider.moveSpeed = 1.6f;
            spider.chaseSpeed = 5f;
            spider.wanderRadius = 3f;
            spider.attackRange = 1.7f;
            spider.attackDamage = 9f;
            spider.attackCooldown = 1.2f;
            spider.attackWindup = 0.35f;
            spider.poisonChance = 0.4f;
            spider.poisonHours = 1.5f;
            spider.special = MonsterAI.SpecialAttack.Web;
            spider.specialMinRange = 3f;
            spider.specialMaxRange = 10f;
            spider.specialCooldown = 8f;
            spider.specialWindup = 0.5f;
            spider.leashRadius = 18f;
            spider.respawnTime = 90f;
            spider.loot.Add(new MonsterAI.LootEntry { item = Content.Silk, min = 1, max = 2, chance = 1f });
            spider.loot.Add(new MonsterAI.LootEntry { item = Content.VenomGland, min = 1, max = 1, chance = 0.4f });
            spider.loot.Add(new MonsterAI.LootEntry { item = Content.Gold, min = 1, max = 4, chance = 0.8f });
            return spider;
        }

        private MonsterAI Goblin(Transform parent, Vector3 position, Vector3 camp)
        {
            var look = new HumanoidLook
            {
                skin = new Color(0.45f, 0.6f, 0.3f), shirt = new Color(0.4f, 0.3f, 0.2f), pants = new Color(0.3f, 0.25f, 0.18f),
                hair = new Color(0.12f, 0.1f, 0.08f), hairStyle = HairStyle.Shaved, ears = EarStyle.Elf,
                heightScale = 0.7f, widthScale = 0.85f,
            };
            MonsterAI goblin = HumanoidMonster(parent, "Gobelin", position, look, 35f);
            HumanoidRig rig = goblin.GetComponentInChildren<HumanoidRig>();
            if (rig != null && rig.handSocket != null)
                Visuals.Primitive(PrimitiveType.Cylinder, "Gourdin", rig.handSocket, new Vector3(0f, 0f, 0.3f), new Vector3(0.08f, 0.32f, 0.08f), new Color(0.35f, 0.24f, 0.14f), false)
                       .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            goblin.speciesId = "gobelin";
            goblin.barHeight = 1.7f;
            goblin.packId = "gobelins";        // toujours en bande
            goblin.moveSpeed = 1.8f;
            goblin.chaseSpeed = 5.2f;
            goblin.wanderRadius = 5f;
            goblin.detectionRadius = 11f;      // ils guettent la route
            goblin.attackRange = 1.7f;
            goblin.attackDamage = 6f;
            goblin.attackCooldown = 1.1f;
            goblin.attackWindup = 0.3f;
            goblin.fleeHealth = 0.35f;         // ils détalent quand ça tourne mal...
            goblin.fleeToHome = true;          // ... vers leur camp
            goblin.stealsCargo = true;         // un marchand rattrapé perd sa cargaison au profit du camp
            goblin.leashRadius = 30f;
            goblin.respawnTime = 180f;
            goblin.SetHome(camp + (position - camp) * 0.5f);
            goblin.loot.Add(new MonsterAI.LootEntry { item = Content.Gold, min = 3, max = 9, chance = 1f });
            goblin.loot.Add(new MonsterAI.LootEntry { item = Content.WoodenClub, min = 1, max = 1, chance = 0.15f });
            goblin.loot.Add(new MonsterAI.LootEntry { item = Content.Berries, min = 1, max = 3, chance = 0.4f });
            return goblin;
        }

        private MonsterAI Skeleton(Transform parent, Vector3 position)
        {
            Color bone = new Color(0.86f, 0.84f, 0.76f);
            var look = new HumanoidLook
            {
                skin = bone, shirt = Dim(bone, 0.85f), pants = Dim(bone, 0.75f), shoes = Dim(bone, 0.6f), hair = bone,
                eyes = new Color(0.3f, 0.95f, 1f), hairStyle = HairStyle.Shaved, widthScale = 0.72f,
                primitiveOnly = true, // pas encore de modèle de squelette : formes simples
            };
            MonsterAI skeleton = HumanoidMonster(parent, "Squelette gardien", position, look, 40f);
            HumanoidRig rig = skeleton.GetComponentInChildren<HumanoidRig>();
            if (rig != null && rig.handSocket != null)
                Visuals.Primitive(PrimitiveType.Cube, "Vieille lame", rig.handSocket, new Vector3(0f, 0f, 0.45f), new Vector3(0.06f, 0.02f, 0.8f), new Color(0.45f, 0.4f, 0.32f), false);
            skeleton.speciesId = "squelette";
            skeleton.barHeight = 2.1f;
            skeleton.nightOnly = true;       // ils sortent du sol à la nuit tombée
            skeleton.reviveOnce = true;      // abattus, ils se relèvent... si on ne les achève pas
            skeleton.moveSpeed = 1.2f;
            skeleton.chaseSpeed = 3.2f;
            skeleton.wanderRadius = 4f;
            skeleton.detectionRadius = 10f;
            skeleton.nightDetectionMultiplier = 1f;
            skeleton.attackRange = 1.8f;
            skeleton.attackDamage = 9f;
            skeleton.attackCooldown = 1.5f;
            skeleton.attackWindup = 0.5f;
            skeleton.leashRadius = 25f;
            skeleton.respawnTime = 150f;
            skeleton.regenPerSecond = 0f;
            skeleton.loot.Add(new MonsterAI.LootEntry { item = Content.Bone, min = 1, max = 3, chance = 1f });
            skeleton.loot.Add(new MonsterAI.LootEntry { item = Content.Gold, min = 2, max = 8, chance = 0.8f });
            skeleton.loot.Add(new MonsterAI.LootEntry { item = Content.Crystal, min = 1, max = 1, chance = 0.1f });
            return skeleton;
        }

        /// <summary>Sangliers dans la forêt, l'ours et sa tanière, la grotte et ses araignées, le camp gobelin, les squelettes des ruines.</summary>
        private void CreateNewMonsters(Transform monsters)
        {
            // Un hasard à part : le reste du monde reste placé comme avant.
            Random.State before = Random.state;
            Random.InitState(seed + 37);
            Color dark = new Color(0.25f, 0.22f, 0.2f);

            // ---- Sangliers (forêt de l'est)
            foreach (var p in new[] { P(36f, -8f), P(50f, -4f), P(54f, 16f) }) Boar(monsters, p);

            // ---- L'ours et sa tanière : un amas de rochers et une entrée sombre.
            var den = new GameObject("Tanière de l'ours").transform;
            den.SetParent(monsters, false);
            den.position = BearDen;
            den.rotation = Quaternion.LookRotation(Flat(ForestCenter - BearDen));
            Patch("Sol de la tanière", BearDen, 12f, new Color(0.3f, 0.25f, 0.18f), WorldTerrain.Paint.ForestFloor);
            for (int i = 0; i < 7; i++)
            {
                float a = (200f + i * 22f) * Mathf.Deg2Rad;
                var rock = Visuals.Primitive(PrimitiveType.Cube, "Rocher", den, new Vector3(Mathf.Sin(a) * 4f, 1.4f, Mathf.Cos(a) * 4f),
                                             new Vector3(Random.Range(2.2f, 3.2f), Random.Range(2.4f, 3.4f), Random.Range(2f, 3f)), Rock);
                rock.transform.localRotation = Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(0f, 90f), Random.Range(-8f, 8f));
            }
            Visuals.Primitive(PrimitiveType.Cube, "Entrée sombre", den, new Vector3(0f, 1f, -2.7f), new Vector3(1.8f, 1.8f, 0.4f), new Color(0.05f, 0.05f, 0.05f), false);
            for (int i = 0; i < 4; i++)
                Visuals.Primitive(PrimitiveType.Cube, "Os rongé", den, new Vector3(Random.Range(-2f, 2f), 0.05f, Random.Range(-1f, 2f)), new Vector3(0.35f, 0.06f, 0.06f), new Color(0.85f, 0.82f, 0.72f), false)
                       .transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 180f), 0f);
            Bear(monsters, BearDen + den.forward * 1.5f);

            // ---- La grotte des araignées, au bord de la carrière : deux parois, un plafond, un mur de toiles au fond.
            Transform cave = CreateSpiderCave(monsters);
            Spider(monsters, cave.TransformPoint(new Vector3(-1.4f, 0f, 0.5f)));
            Spider(monsters, cave.TransformPoint(new Vector3(1.4f, 0f, -1.5f)));
            Spider(monsters, cave.TransformPoint(new Vector3(0f, 0f, 4.5f)));

            // ---- Le camp des gobelins, à l'ouest de la route de la carrière.
            var campRoot = new GameObject("Camp des gobelins").transform;
            campRoot.SetParent(monsters, false);
            campRoot.position = GoblinCampPos;
            campRoot.rotation = Quaternion.LookRotation(Flat(P(-30f, 30f) - GoblinCampPos)); // l'ouverture regarde la route
            Patch("Terre du camp", GoblinCampPos, 12f, new Color(0.35f, 0.3f, 0.22f), WorldTerrain.Paint.ForestFloor);
            Color hide = new Color(0.45f, 0.36f, 0.25f);
            foreach (var t in new[] { new Vector3(-3f, 0f, -2f), new Vector3(3f, 0f, -2.5f), new Vector3(0f, 0f, -4f) })
            {
                var tent = Visuals.Primitive(PrimitiveType.Cube, "Tente", campRoot, t + Vector3.up * 0.7f, new Vector3(1.6f, 1.6f, 2.2f), hide);
                tent.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            Visuals.Primitive(PrimitiveType.Cylinder, "Foyer", campRoot, new Vector3(0f, 0.05f, 0.5f), new Vector3(1.2f, 0.05f, 1.2f), new Color(0.15f, 0.12f, 0.1f), false);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f * Mathf.Deg2Rad;
                if (Mathf.Cos(a) > 0.9f) continue; // l'ouverture, côté route
                Vector3 stake = new Vector3(Mathf.Sin(a) * 6.5f, 0.9f, Mathf.Cos(a) * 6.5f);
                var s = Visuals.Primitive(PrimitiveType.Cylinder, "Pieu", campRoot, stake, new Vector3(0.15f, 0.9f, 0.15f), dark, false);
                s.transform.localRotation = Quaternion.Euler(-12f * Mathf.Cos(a), 0f, 12f * Mathf.Sin(a));
            }
            GameObject chestGo = BuildingSystem.Spawn(Content.Chest, campRoot.TransformPoint(new Vector3(0f, 0f, -1.8f)), campRoot.rotation, campRoot);
            var chest = chestGo != null ? chestGo.GetComponentInChildren<StorageChest>() : null;
            if (chest != null)
            {
                chest.chestName = "Coffre des gobelins (butin volé)";
                if (chest.Storage != null)
                {
                    chest.Storage.Add(Content.Gold, 25);
                    chest.Storage.Add(Content.IronIngot, 1);
                    chest.Storage.Add(Content.Berries, 4);
                }
            }
            var camp = campRoot.gameObject.AddComponent<GoblinCamp>();
            camp.chest = chest;
            foreach (var g in new[] { new Vector3(-2f, 0f, 1.5f), new Vector3(2f, 0f, 1f), new Vector3(-1f, 0f, -0.5f), new Vector3(1.5f, 0f, -1f) })
                camp.goblins.Add(Goblin(monsters, campRoot.TransformPoint(g), GoblinCampPos));

            // ---- Les squelettes gardiens, autour des ruines (la nuit seulement).
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                Skeleton(monsters, RuinsCenter + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 10f);
            }

            Random.state = before;
        }

        private Transform spiderCave;

        /// <summary>La grotte : l'entrée regarde la carrière, le mur de toiles (et la Reine) au fond.</summary>
        private Transform CreateSpiderCave(Transform parent)
        {
            var cave = new GameObject("Grotte des araignées").transform;
            cave.SetParent(parent, false);
            cave.position = SpiderCave;
            cave.rotation = Quaternion.LookRotation(Flat(QuarryCenter - SpiderCave)); // +Z = l'entrée
            Patch("Sol de la grotte", SpiderCave, 16f, new Color(0.2f, 0.19f, 0.18f));
            Color cavern = new Color(0.32f, 0.31f, 0.3f);
            foreach (var x in new[] { -3.6f, 3.6f })
                Visuals.Primitive(PrimitiveType.Cube, "Paroi", cave, new Vector3(x, 2f, -3f), new Vector3(1.4f, 4f, 13f), cavern);
            Visuals.Primitive(PrimitiveType.Cube, "Fond", cave, new Vector3(0f, 2f, -9.8f), new Vector3(8.6f, 4f, 1.4f), cavern);
            Visuals.Primitive(PrimitiveType.Cube, "Plafond", cave, new Vector3(0f, 4.3f, -3f), new Vector3(8.6f, 0.8f, 13f), cavern);
            // Des toiles dans les coins.
            Color web = new Color(0.9f, 0.9f, 0.92f);
            for (int i = 0; i < 6; i++)
            {
                var strand = Visuals.Primitive(PrimitiveType.Cube, "Toile", cave, new Vector3(Random.Range(-2.6f, 2.6f), Random.Range(2.5f, 3.8f), Random.Range(-2f, 2.5f)),
                                               new Vector3(0.02f, 0.02f, Random.Range(1f, 2f)), web, false);
                strand.transform.localRotation = Quaternion.Euler(Random.Range(-40f, 40f), Random.Range(0f, 180f), 0f);
            }
            spiderCave = cave;
            return cave;
        }

        /// <summary>
        /// Les deux nouveaux monstres uniques (Grondefer : la piste des sangliers ; la Reine Tisseuse : le mur de toiles)
        /// et la meute des nuits de lune rouge.
        /// </summary>
        private void CreateNewUniqueEvents(Transform root, Transform templates)
        {
            Random.State before = Random.state;
            Random.InitState(seed + 41);

            // ── 3) GRONDEFER, le Roi Sanglier : il sort de sa bauge quand cinq sangliers ont été abattus.
            var trail = new GameObject("Événement - Piste de Grondefer").AddComponent<UniqueMonsterEvent>();
            trail.transform.SetParent(root, false);
            trail.uniqueMonsterId = "grondefer";
            trail.trigger = UniqueMonsterEvent.Trigger.Trail;
            trail.trailCreature = "Sanglier";
            trail.trailCount = 5;
            trail.trailHint = "Rurik a relevé des traces énormes près des souilles des sangliers... Quelque chose de gros s'agite dans la forêt de l'est.";
            trail.appearMessage = "Un grondement fait trembler la forêt de l'est : Grondefer, le Roi Sanglier, est sorti de sa bauge !";
            trail.spawnPositions.Add(P(58f, 8f));
            trail.spawnPositions.Add(P(46f, 26f));
            if (!WorldState.IsMonsterDefeated("grondefer"))
            {
                MonsterAI boss = Beast(templates, "Grondefer", Vector3.zero, 1.9f, 0.85f, 1100f);
                var bossShapes = ModelFactory.BuildBoar(boss.transform, new Color(0.18f, 0.14f, 0.12f), 1.9f);
                WorldModelLibrary.TryReplaceCreature(boss.transform, "grondefer", 0.95f * 1.9f, false, new[] { bossShapes.transform });
                boss.gameObject.name = "Modèle - Grondefer";
                boss.speciesId = "grondefer";
                boss.barHeight = 2.8f;
                boss.detectionRadius = 18f;
                boss.moveSpeed = 1.8f;
                boss.chaseSpeed = 6.2f;
                boss.attackRange = 2.6f;
                boss.attackDamage = 30f;
                boss.attackCooldown = 1.6f;
                boss.attackWindup = 0.55f;
                boss.special = MonsterAI.SpecialAttack.Charge;
                boss.specialMinRange = 5f;
                boss.specialMaxRange = 18f;
                boss.specialCooldown = 5f;
                boss.specialWindup = 1f;
                boss.chargeDistance = 20f;
                boss.specialDamageMultiplier = 1.6f;
                boss.knockbackForce = 6f;
                boss.stunSeconds = 3.5f;                       // il s'assomme contre les arbres...
                boss.stunnedDamageMultiplier = 3f;             // ... et ne se défend plus
                boss.stunMessage = "Grondefer s'écrase contre un obstacle ! Il est sonné : frappez !";
                boss.GetComponent<Health>().damageTakenMultiplier = 0.6f; // sa peau arrête presque tout
                boss.leashRadius = 45f;
                boss.nightDamageMultiplier = 1.2f;
                boss.loot.Add(new MonsterAI.LootEntry { item = Content.Gold, min = 220, max = 300, chance = 1f });
                boss.loot.Add(new MonsterAI.LootEntry { item = Content.BoarTusk, min = 3, max = 3, chance = 1f });
                boss.loot.Add(new MonsterAI.LootEntry { item = Content.RawMeat, min = 8, max = 10, chance = 1f });
                var unique = boss.gameObject.AddComponent<UniqueMonster>();
                unique.uniqueId = "grondefer";
                unique.title = "Grondefer, le Roi Sanglier";
                unique.uniqueReward = Content.GrondeferTusk;
                boss.gameObject.SetActive(false);
                trail.monsterTemplate = boss.gameObject;
            }

            // ── 4) La REINE TISSEUSE : derrière le mur de toiles, au fond de la grotte. Une torche pour le brûler.
            Transform cave = spiderCave;
            if (cave != null)
            {
                var wall = new GameObject("Mur de toiles").transform;
                wall.SetParent(cave, false);
                wall.localPosition = new Vector3(0f, 0f, -5f);
                var blocker = Visuals.Primitive(PrimitiveType.Cube, "Toiles serrées", wall, new Vector3(0f, 1.9f, 0f), new Vector3(5.8f, 3.8f, 0.3f), new Color(0.88f, 0.88f, 0.9f));
                blocker.GetComponent<Renderer>().enabled = false; // le passage est bouché ; on voit les fils
                for (int i = 0; i < 18; i++)
                {
                    var strand = Visuals.Primitive(PrimitiveType.Cube, "Fil", wall, new Vector3(Random.Range(-2.6f, 2.6f), Random.Range(0.3f, 3.6f), 0f),
                                                   new Vector3(Random.Range(1.5f, 3.5f), 0.03f, 0.03f), new Color(0.92f, 0.92f, 0.95f), false);
                    strand.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-70f, 70f));
                }
                var web = wall.gameObject.AddComponent<UniqueMonsterEvent>();
                web.uniqueMonsterId = "reine_tisseuse";
                web.trigger = UniqueMonsterEvent.Trigger.Offering;
                web.altarName = "Mur de toiles";
                web.offeringLabel = "Brûler avec";
                web.offering.Add(new ItemAmount(Content.Torch, 1));
                web.hideOnSpawn = wall.gameObject;
                web.appearMessage = "Les toiles s'embrasent... Dans l'ombre du fond de la grotte, la Reine Tisseuse descend du plafond !";
                web.spawnPositions.Add(cave.TransformPoint(new Vector3(0f, 0f, -7.5f)));

                if (!WorldState.IsMonsterDefeated("reine_tisseuse"))
                {
                    MonsterAI minion = Spider(templates, Vector3.zero, 0.55f);
                    minion.gameObject.name = "Modèle - Petite araignée";
                    minion.displayName = "Petite araignée";
                    minion.speciesId = "";
                    minion.GetComponent<Health>().SetMax(18f);
                    minion.attackDamage = 4f;
                    minion.special = MonsterAI.SpecialAttack.None;
                    minion.detectionRadius = 14f;
                    minion.loot.Clear();
                    minion.loot.Add(new MonsterAI.LootEntry { item = Content.Silk, min = 1, max = 1, chance = 0.5f });
                    minion.gameObject.SetActive(false);

                    MonsterAI queen = Spider(templates, Vector3.zero, 2.2f);
                    queen.gameObject.name = "Modèle - Reine Tisseuse";
                    queen.displayName = "La Reine Tisseuse";
                    queen.speciesId = "reine_tisseuse";
                    queen.GetComponent<Health>().SetMax(900f);
                    queen.barHeight = 3.2f;
                    queen.detectionRadius = 16f;
                    queen.chaseSpeed = 4.6f;
                    queen.attackRange = 2.6f;
                    queen.attackDamage = 26f;
                    queen.attackCooldown = 1.4f;
                    queen.attackWindup = 0.5f;
                    queen.poisonChance = 0.6f;
                    queen.poisonHours = 3f;
                    queen.special = MonsterAI.SpecialAttack.Drop;
                    queen.specialMinRange = 3f;
                    queen.specialMaxRange = 14f;
                    queen.specialCooldown = 11f;
                    queen.specialWindup = 0.6f;
                    queen.specialRadius = 2.8f;
                    queen.specialDamageMultiplier = 1.4f;
                    queen.minionTemplate = minion.gameObject;
                    queen.maxMinions = 3;
                    queen.summonCooldown = 16f;
                    queen.leashRadius = 22f;
                    queen.loot.Clear();
                    queen.loot.Add(new MonsterAI.LootEntry { item = Content.Gold, min = 200, max = 260, chance = 1f });
                    queen.loot.Add(new MonsterAI.LootEntry { item = Content.Silk, min = 6, max = 8, chance = 1f });
                    queen.loot.Add(new MonsterAI.LootEntry { item = Content.VenomGland, min = 3, max = 3, chance = 1f });
                    var unique = queen.gameObject.AddComponent<UniqueMonster>();
                    unique.uniqueId = "reine_tisseuse";
                    unique.title = "La Reine Tisseuse";
                    unique.uniqueReward = Content.VenomFang;
                    queen.gameObject.SetActive(false);
                    web.monsterTemplate = queen.gameObject;
                }
            }

            // ── 5) La meute des NUITS DE LUNE ROUGE : elle attaque le village.
            MonsterAI raidWolf = Wolf(templates, Vector3.zero);
            raidWolf.gameObject.name = "Modèle - Loup de la lune rouge";
            Recolor(raidWolf.gameObject, new Color(0.3f, 0.22f, 0.2f), new Color(1f, 0.25f, 0.2f));
            raidWolf.respawns = false;
            raidWolf.loot.RemoveAll(l => l.item == Content.Gold);
            raidWolf.gameObject.SetActive(false);
            var raid = new GameObject("Nuits de lune rouge").AddComponent<VillageRaid>();
            raid.transform.SetParent(root, false);
            raid.wolfTemplate = raidWolf.gameObject;
            raid.villageCenter = VillageCenter;
            raid.entryPoints.Add(P(32f, -4f));
            raid.entryPoints.Add(P(30f, 10f));
            raid.entryPoints.Add(P(34f, -14f));

            Random.state = before;
        }

        // ------------------------------------------------------------------ Interface

        private void CreateHUD()
        {
            var hud = new GameObject("Interface (HUD)").AddComponent<GameHUD>();
            hud.currency = Content.Gold;

            // L'interface « Or et cuir » (UI Toolkit) : menu principal, pause, options. Voir docs/09_INTERFACE.md.
            UI.ImagineUI.Create(showMainMenu);
        }
    }
}
