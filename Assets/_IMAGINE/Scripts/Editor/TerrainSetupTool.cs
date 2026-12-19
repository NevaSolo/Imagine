using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Imagine.EditorTools
{
    /// <summary>
    /// IMAGINE > 8. Créer le terrain modifiable : pose dans la scène ouverte un VRAI terrain Unity,
    /// enregistré dans Assets/_IMAGINE/Terrain, que l'on sculpte et peint à la main
    /// (montagnes, textures, arbres, herbe). Voir docs/10_TERRAIN_TUTORIEL.pdf.
    ///
    /// Le terrain est plat, à 20 m au-dessus de son point le plus bas : on peut creuser des lacs
    /// et des rivières. Il est descendu de 20 m pour que le sol plat reste à la hauteur 0 du monde.
    /// </summary>
    public static class TerrainSetupTool
    {
        private const string Folder = "Assets/_IMAGINE/Terrain";
        private const string LayerFolder = Folder + "/Couches";
        private const string DataPath = Folder + "/Terrain_IMAGINE.asset";

        public const float Size = 1000f;       // 1 km x 1 km, centré sur (0, 0)
        public const float MaxHeight = 300f;   // hauteur maximale des montagnes
        public const float BaseLevel = 20f;    // profondeur que l'on peut creuser sous le sol plat
        private const int HeightRes = 1025;    // ≈ 1 point de relief par mètre
        private const int AlphaRes = 1024;     // ≈ 1 pixel de texture par mètre
        private const int DetailRes = 1024;    // herbe : ≈ 1 case par mètre

        [MenuItem("IMAGINE/8. Créer le terrain modifiable", priority = 8)]
        public static void CreateFromMenu()
        {
            var existing = Object.FindFirstObjectByType<Terrain>();
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                EditorGUIUtility.PingObject(existing.gameObject);
                EditorUtility.DisplayDialog("IMAGINE", "Il y a déjà un terrain dans la scène : « " + existing.name + " ».", "OK");
                return;
            }
            if (File.Exists(DataPath) &&
                !EditorUtility.DisplayDialog("IMAGINE",
                    "Un terrain enregistré existe déjà (" + DataPath + ").\n\nLe remettre dans la scène tel quel, ou en créer un neuf (l'ancien est remplacé) ?",
                    "Remettre l'existant", "Créer un neuf"))
            {
                CreateTerrain(true);
            }
            else
            {
                CreateTerrain(false);
            }
            EditorUtility.DisplayDialog("IMAGINE",
                "Terrain créé !\n\nSélectionne « Terrain » dans la Hierarchy : les outils (sculpter, peindre, arbres, herbe) sont dans l'Inspector.\n\nN'oublie pas d'enregistrer la scène (Ctrl+S).",
                "Super !");
        }

        /// <summary>Crée le terrain (ou remet celui déjà enregistré) dans la scène ouverte. Renvoie son GameObject.</summary>
        public static GameObject CreateTerrain(bool reuseExisting)
        {
            TerrainData data = reuseExisting ? AssetDatabase.LoadAssetAtPath<TerrainData>(DataPath) : null;
            if (data == null) data = NewTerrainData();

            GameObject go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terrain";
            go.transform.position = new Vector3(-Size * 0.5f, -BaseLevel, -Size * 0.5f);
            var terrain = go.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 4f;
            terrain.basemapDistance = 150f;
            terrain.treeDistance = 800f;
            terrain.treeBillboardDistance = 120f;
            terrain.detailObjectDistance = 120f;
            go.GetComponent<TerrainCollider>().enabled = true;

            Undo.RegisterCreatedObjectUndo(go, "Créer le terrain");
            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;
            return go;
        }

        private static TerrainData NewTerrainData()
        {
            EnsureFolder(Folder);
            EnsureFolder(LayerFolder);

            var data = new TerrainData
            {
                heightmapResolution = HeightRes,
                alphamapResolution = AlphaRes,
                baseMapResolution = 1024,
            };
            data.SetDetailResolution(DetailRes, 32);
            data.size = new Vector3(Size, MaxHeight, Size);

            // Tout le terrain au niveau du sol (BaseLevel au-dessus du fond).
            var heights = new float[HeightRes, HeightRes];
            float level = BaseLevel / MaxHeight;
            for (int z = 0; z < HeightRes; z++)
                for (int x = 0; x < HeightRes; x++)
                    heights[z, x] = level;
            data.SetHeights(0, 0, heights);

            // Les 4 textures Book of the Dead, copiées dans Assets/_IMAGINE/Terrain/Couches (on peut les régler sans toucher au pack).
            var palette = EnvironmentPalette.Load();
            if (palette != null && palette.HasTerrain)
            {
                data.terrainLayers = new[]
                {
                    SaveLayer(palette.grass, "Herbe", palette.tileSize),
                    SaveLayer(palette.driedGrass, "Herbe sèche", palette.tileSize),
                    SaveLayer(palette.forestFloor, "Sol forestier", palette.tileSize),
                    SaveLayer(palette.stones, "Cailloux", palette.tileSize),
                };
                // Première couche (herbe) partout : c'est la couleur de départ.
                var alphas = new float[AlphaRes, AlphaRes, 4];
                for (int z = 0; z < AlphaRes; z++)
                    for (int x = 0; x < AlphaRes; x++)
                        alphas[z, x, 0] = 1f;
                data.SetAlphamaps(0, 0, alphas);
            }

            if (AssetDatabase.LoadAssetAtPath<TerrainData>(DataPath) != null) AssetDatabase.DeleteAsset(DataPath);
            AssetDatabase.CreateAsset(data, DataPath);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static TerrainLayer SaveLayer(TerrainLayer source, string name, float tile)
        {
            string path = LayerFolder + "/" + name + ".terrainlayer";
            var existing = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (existing != null) return existing; // déjà là (peut-être réglé à la main) : on le garde

            var layer = Object.Instantiate(source);
            layer.name = name;
            layer.tileSize = Vector2.one * Mathf.Max(tile * (source.tileSize.x > 2f ? 1.5f : 1f), 0.5f);
            AssetDatabase.CreateAsset(layer, path);
            return layer;
        }

        // ------------------------------------------------------------------ Le monde d'après la carte

        private const string WorldFolder = Folder + "/Monde";
        private const string SourceFolder = "WorldSource"; // à la racine du projet (écrit par docs/maquettes/make_world.py)

        [System.Serializable] private class RegionInfo { public string id, name, level, kind; public float x, z; }
        [System.Serializable]
        private class WorldInfo
        {
            public float world, tile, baseY, height;
            public int tiles, heightRes, alphaRes;
            public string[] layers;
            public RegionInfo[] regions;
        }

        [MenuItem("IMAGINE/11. Construire le monde d'après la carte (32 km)", priority = 11)]
        public static void BuildWorldFromMenu()
        {
            string meta = Path.Combine(SourceFolder, "monde.json");
            if (!File.Exists(meta))
            {
                EditorUtility.DisplayDialog("IMAGINE",
                    "Les fichiers du monde n'existent pas encore.\n\nLance d'abord, dans un terminal, à la racine du projet :\n" +
                    "python docs/maquettes/make_world.py", "OK");
                return;
            }
            var info = JsonUtility.FromJson<WorldInfo>(File.ReadAllText(meta));
            if (!EditorUtility.DisplayDialog("IMAGINE",
                    "Remplacer les terrains de la scène par le monde d'après la carte ?\n\n" +
                    info.tiles * info.tiles + " terrains de " + (info.tile / 1000f) + " km (" + (info.world / 1000f) + " km × " + (info.world / 1000f) + " km), enregistrés dans " + WorldFolder + ".\n" +
                    "Les terrains déjà dans ce dossier sont remplacés (le relief que tu y as sculpté serait perdu).",
                    "Construire", "Annuler"))
                return;
            BuildWorld();
            EditorUtility.DisplayDialog("IMAGINE", "Le monde est construit !\n\nN'oublie pas d'enregistrer la scène (Ctrl+S).", "Super !");
        }

        public static string BuildWorld()
        {
            var info = JsonUtility.FromJson<WorldInfo>(File.ReadAllText(Path.Combine(SourceFolder, "monde.json")));
            EnsureFolder(WorldFolder);
            TerrainLayer[] layers = WorldLayers();

            // Les anciens terrains de la scène s'en vont.
            foreach (Terrain old in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None))
                Undo.DestroyObjectImmediate(old.gameObject);
            var oldRegions = GameObject.Find("Régions");
            if (oldRegions != null) Undo.DestroyObjectImmediate(oldRegions);
            var oldWorld = GameObject.Find("Monde (terrains)");
            if (oldWorld != null) Undo.DestroyObjectImmediate(oldWorld);

            var root = new GameObject("Monde (terrains)");
            Undo.RegisterCreatedObjectUndo(root, "Construire le monde");
            int n = info.tiles, hr = info.heightRes, ar = info.alphaRes, layerCount = info.layers.Length;
            var tiles = new Terrain[n, n];
            try
            {
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        EditorUtility.DisplayProgressBar("IMAGINE", "Terrain " + (j * n + i + 1) + " / " + (n * n), (j * n + i) / (float)(n * n));
                        var data = new TerrainData { heightmapResolution = hr, alphamapResolution = ar, baseMapResolution = 512 };
                        data.SetDetailResolution(Mathf.RoundToInt(info.tile / 2f), 32);   // herbe : 1 case tous les 2 m
                        data.size = new Vector3(info.tile, info.height, info.tile);
                        data.terrainLayers = layers;

                        byte[] hb = File.ReadAllBytes(Path.Combine(SourceFolder, "h_" + i + "_" + j + ".raw"));
                        var heights = new float[hr, hr];
                        for (int z = 0, k = 0; z < hr; z++)
                            for (int x = 0; x < hr; x++, k += 2)
                                heights[z, x] = (hb[k] | (hb[k + 1] << 8)) / 65535f;
                        data.SetHeights(0, 0, heights);

                        byte[] sb = File.ReadAllBytes(Path.Combine(SourceFolder, "s_" + i + "_" + j + ".raw"));
                        var alphas = new float[ar, ar, layerCount];
                        for (int z = 0, k = 0; z < ar; z++)
                            for (int x = 0; x < ar; x++)
                            {
                                float sum = 0f;
                                for (int l = 0; l < layerCount; l++) sum += sb[k + l];
                                for (int l = 0; l < layerCount; l++) alphas[z, x, l] = sum > 0 ? sb[k + l] / sum : (l == 0 ? 1f : 0f);
                                k += layerCount;
                            }
                        data.SetAlphamaps(0, 0, alphas);

                        string path = WorldFolder + "/Terrain_" + i + "_" + j + ".asset";
                        if (AssetDatabase.LoadAssetAtPath<TerrainData>(path) != null) AssetDatabase.DeleteAsset(path);
                        AssetDatabase.CreateAsset(data, path);

                        GameObject go = Terrain.CreateTerrainGameObject(data);
                        go.name = "Terrain (" + i + ", " + j + ")";
                        go.transform.SetParent(root.transform, false);
                        go.transform.position = new Vector3(-info.world * 0.5f + i * info.tile, info.baseY, -info.world * 0.5f + j * info.tile);
                        var t = go.GetComponent<Terrain>();
                        t.groupingID = 0;
                        t.allowAutoConnect = true;
                        t.drawInstanced = true;
                        t.heightmapPixelError = 5f;
                        t.basemapDistance = 400f;
                        t.treeDistance = 3000f;
                        t.treeBillboardDistance = 150f;
                        t.detailObjectDistance = 120f;
                        tiles[i, j] = t;
                    }
            }
            finally { EditorUtility.ClearProgressBar(); }

            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    tiles[i, j].SetNeighbors(i > 0 ? tiles[i - 1, j] : null, j < n - 1 ? tiles[i, j + 1] : null,
                                             i < n - 1 ? tiles[i + 1, j] : null, j > 0 ? tiles[i, j - 1] : null);

            // Les régions : une colonne de couleur au centre de chacune.
            var regionsRoot = new GameObject("Régions");
            Undo.RegisterCreatedObjectUndo(regionsRoot, "Construire le monde");
            Vector3 city = Vector3.zero;
            foreach (RegionInfo r in info.regions)
            {
                var go = new GameObject(r.name + (string.IsNullOrEmpty(r.level) ? "" : " (" + r.level + ")"));
                go.transform.SetParent(regionsRoot.transform, false);
                Vector3 p = new Vector3(r.x, 0f, r.z);
                p.y = HeightAt(tiles, info, p);
                go.transform.position = p;
                var marker = go.AddComponent<RegionMarker>();
                marker.regionName = r.name;
                marker.level = r.level;
                marker.kind = (UI.WorldMap.Kind)System.Enum.Parse(typeof(UI.WorldMap.Kind), r.kind);
                marker.BuildPillar();
                if (r.id == "cite") city = p;
            }

            // Le joueur apparaît dans la Cité d'IMAGINE, au centre du monde.
            var spawn = Object.FindFirstObjectByType<PlayerSpawnMarker>();
            if (spawn != null)
            {
                Undo.RecordObject(spawn.transform, "Construire le monde");
                Vector3 p = city + new Vector3(0f, 0f, -60f);
                p.y = HeightAt(tiles, info, p);
                spawn.transform.position = p;
            }

            AssetDatabase.SaveAssets();
            // Unity remet parfois la peinture à zéro en enregistrant les terrains : on la recharge une fois tout en place.
            ReloadWorldPaint();
            EditorSceneManager.MarkSceneDirty(root.scene);
            return n * n + " terrains, " + info.regions.Length + " régions";
        }

        private static float HeightAt(Terrain[,] tiles, WorldInfo info, Vector3 p)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt((p.x + info.world * 0.5f) / info.tile), 0, info.tiles - 1);
            int j = Mathf.Clamp(Mathf.FloorToInt((p.z + info.world * 0.5f) / info.tile), 0, info.tiles - 1);
            Terrain t = tiles[i, j];
            return t.SampleHeight(p) + t.transform.position.y;
        }

        private const string PackLayers = "Assets/TerrainSampleAssets/TerrainLayers/";

        /// <summary>
        /// Les 8 textures du monde (dans cet ordre : make_world.py peint les mêmes).
        /// Herbe, Herbe sèche, Sol forestier : Book of the Dead. Roche, Neige, Sable, Cendre, Boue : le
        /// « Terrain Sample Asset Pack » d'Unity s'il est importé, sinon des copies teintées de Book of the Dead.
        /// </summary>
        private static TerrainLayer[] WorldLayers()
        {
            var palette = EnvironmentPalette.Load();
            EnsureFolder(LayerFolder);
            var l = new TerrainLayer[8];
            l[0] = SaveLayer(palette.grass, "Herbe", palette.tileSize);
            l[1] = SaveLayer(palette.driedGrass, "Herbe sèche", palette.tileSize);
            l[2] = SaveLayer(palette.forestFloor, "Sol forestier", palette.tileSize);
            l[3] = FromPack("Rock_TerrainLayer", "Roche") ?? SaveLayer(palette.stones, "Cailloux", palette.tileSize);
            l[4] = FromPack("Snow_TerrainLayer", "Neige") ?? TintedLayer(palette.stones, "Neige", palette.tileSize, new Vector4(2.1f, 2.15f, 2.3f, 1f), 0.65f);
            l[5] = FromPack("Sand_TerrainLayer", "Sable") ?? TintedLayer(palette.stones, "Sable", palette.tileSize * 1.5f, new Vector4(1.75f, 1.35f, 0.85f, 1f), 0.1f);
            l[6] = FromPack("Black_Sand_TerrainLayer", "Cendre volcanique") ?? TintedLayer(palette.stones, "Cendre volcanique", palette.tileSize, new Vector4(0.33f, 0.3f, 0.3f, 1f), 0.15f);
            l[7] = FromPack("Muddy_TerrainLayer", "Boue") ?? TintedLayer(palette.forestFloor, "Boue", palette.tileSize, new Vector4(0.55f, 0.55f, 0.4f, 1f), 0.55f);
            return l;
        }

        /// <summary>Copie (dans Couches/) d'une texture du Terrain Sample Asset Pack, ou null si le pack n'est pas là.</summary>
        private static TerrainLayer FromPack(string packName, string name)
        {
            var pack = AssetDatabase.LoadAssetAtPath<TerrainLayer>(PackLayers + packName + ".terrainlayer");
            if (pack == null) return null;
            string path = LayerFolder + "/" + name + ".terrainlayer";
            var existing = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (existing != null)
            {
                if (existing.diffuseTexture == pack.diffuseTexture) return existing; // déjà la bonne (réglages gardés)
                EditorUtility.CopySerialized(pack, existing);                        // même fichier : les terrains suivent
                existing.name = name;
                EditorUtility.SetDirty(existing);
                return existing;
            }
            var layer = Object.Instantiate(pack);
            layer.name = name;
            AssetDatabase.CreateAsset(layer, path);
            return layer;
        }

        /// <summary>
        /// Relit la peinture d'origine des textures (WorldSource/s_*.raw) sur les terrains « Terrain (i, j) ».
        /// Attention : efface la peinture faite à la main.
        /// </summary>
        public static int ReloadWorldPaint()
        {
            var info = JsonUtility.FromJson<WorldInfo>(File.ReadAllText(Path.Combine(SourceFolder, "monde.json")));
            int ar = info.alphaRes, layerCount = info.layers.Length, done = 0;
            foreach (Terrain t in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None))
            {
                var m = System.Text.RegularExpressions.Regex.Match(t.name, @"Terrain \((\d+), (\d+)\)");
                if (!m.Success) continue;
                string file = Path.Combine(SourceFolder, "s_" + m.Groups[1].Value + "_" + m.Groups[2].Value + ".raw");
                if (!File.Exists(file) || t.terrainData.alphamapLayers != layerCount) continue;
                byte[] sb = File.ReadAllBytes(file);
                var alphas = new float[ar, ar, layerCount];
                for (int z = 0, k = 0; z < ar; z++)
                    for (int x = 0; x < ar; x++)
                    {
                        float sum = 0f;
                        for (int l = 0; l < layerCount; l++) sum += sb[k + l];
                        for (int l = 0; l < layerCount; l++) alphas[z, x, l] = sum > 0 ? sb[k + l] / sum : (l == 0 ? 1f : 0f);
                        k += layerCount;
                    }
                t.terrainData.SetAlphamaps(0, 0, alphas);
                EditorUtility.SetDirty(t.terrainData);
                done++;
            }
            AssetDatabase.SaveAssets();
            return done;
        }

        /// <summary>Remet les 8 textures du monde sur tous les terrains de la scène (après avoir importé le pack).</summary>
        [MenuItem("IMAGINE/12. Mettre à jour les textures du monde", priority = 12)]
        public static void UpdateWorldLayers()
        {
            TerrainLayer[] layers = WorldLayers();
            foreach (Terrain t in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None))
            {
                if (t.terrainData.terrainLayers.Length != layers.Length) continue;
                // Changer la liste des couches efface la peinture : on garde les poids et on les remet après.
                var d = t.terrainData;
                float[,,] weights = d.GetAlphamaps(0, 0, d.alphamapWidth, d.alphamapHeight);
                d.terrainLayers = layers;
                d.SetAlphamaps(0, 0, weights);
                EditorUtility.SetDirty(d);
            }
            AssetDatabase.SaveAssets();
        }

        private static TerrainLayer TintedLayer(TerrainLayer source, string name, float tile, Vector4 tint, float smoothness)
        {
            string path = LayerFolder + "/" + name + ".terrainlayer";
            var existing = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (existing != null) return existing; // déjà là (peut-être remplacé par une vraie texture) : on le garde
            var layer = Object.Instantiate(source);
            layer.name = name;
            layer.tileSize = Vector2.one * Mathf.Max(tile * (source.tileSize.x > 2f ? 1.5f : 1f), 0.5f);
            layer.diffuseRemapMin = Vector4.zero;
            layer.diffuseRemapMax = tint;
            layer.smoothness = smoothness;
            AssetDatabase.CreateAsset(layer, path);
            return layer;
        }

        // ------------------------------------------------------------------ Agrandir le monde

        [MenuItem("IMAGINE/10. Agrandir le terrain (une rangée de terrains autour)", priority = 10)]
        public static void ExpandFromMenu()
        {
            var tiles = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None);
            if (tiles.Length == 0)
            {
                EditorUtility.DisplayDialog("IMAGINE", "Il n'y a pas encore de terrain : utilise d'abord IMAGINE > 8.", "OK");
                return;
            }
            Vector3 size = tiles[0].terrainData.size;
            if (!EditorUtility.DisplayDialog("IMAGINE",
                    "Ajouter une rangée de terrains plats tout autour du monde actuel ?\n\n" +
                    "Chaque nouveau terrain fait " + size.x + " m × " + size.z + " m, avec les mêmes textures et les mêmes réglages. " +
                    "Ils sont enregistrés dans " + Folder + ".\n\n(Ctrl + Z pour annuler.)",
                    "Agrandir", "Annuler"))
                return;
            int added = Expand(tiles, true).Count;
            EditorSceneManager.MarkSceneDirty(tiles[0].gameObject.scene);
            EditorUtility.DisplayDialog("IMAGINE", added + " terrains ajoutés.\n\nN'oublie pas d'enregistrer la scène (Ctrl+S).", "Super !");
        }

        /// <summary>
        /// Ajoute un terrain plat de même taille sur chaque case libre autour des terrains donnés (8 directions).
        /// Les terrains voisins partagent le même Grouping ID : Unity les relie (pas de trou entre eux, pinceaux qui débordent).
        /// </summary>
        public static System.Collections.Generic.List<Terrain> Expand(Terrain[] tiles, bool saveAssets)
        {
            var added = new System.Collections.Generic.List<Terrain>();
            Terrain model = tiles[0];
            TerrainData src = model.terrainData;
            Vector3 size = src.size;
            Vector3 origin = model.transform.position;

            var occupied = new System.Collections.Generic.HashSet<Vector2Int>();
            foreach (Terrain t in tiles) occupied.Add(Cell(t.transform.position, origin, size));
            var free = new System.Collections.Generic.HashSet<Vector2Int>();
            foreach (Vector2Int c in occupied)
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var n = new Vector2Int(c.x + dx, c.y + dz);
                        if (!occupied.Contains(n)) free.Add(n);
                    }

            Transform parent = model.transform.parent;
            foreach (Vector2Int c in free)
            {
                TerrainData data = FlatCopy(src);
                if (saveAssets)
                {
                    EnsureFolder(Folder);
                    string path = AssetDatabase.GenerateUniqueAssetPath(Folder + "/Terrain_IMAGINE_" + c.x + "_" + c.y + ".asset");
                    AssetDatabase.CreateAsset(data, path);
                }
                GameObject go = Terrain.CreateTerrainGameObject(data);
                go.name = "Terrain (" + c.x + ", " + c.y + ")";
                go.transform.SetParent(parent, false);
                go.transform.position = origin + new Vector3(c.x * size.x, 0f, c.y * size.z);
                var terrain = go.GetComponent<Terrain>();
                CopySettings(model, terrain);
                Undo.RegisterCreatedObjectUndo(go, "Agrandir le terrain");
                added.Add(terrain);
            }
            foreach (Terrain t in tiles) { t.groupingID = model.groupingID; t.allowAutoConnect = true; }
            Terrain.SetConnectivityDirty();
            if (saveAssets) AssetDatabase.SaveAssets();
            return added;
        }

        private static Vector2Int Cell(Vector3 pos, Vector3 origin, Vector3 size) =>
            new Vector2Int(Mathf.RoundToInt((pos.x - origin.x) / size.x), Mathf.RoundToInt((pos.z - origin.z) / size.z));

        /// <summary>Même taille, mêmes résolutions et mêmes textures ; sol plat au niveau de départ, couvert de la 1re texture.</summary>
        private static TerrainData FlatCopy(TerrainData src)
        {
            var data = new TerrainData
            {
                heightmapResolution = src.heightmapResolution,
                alphamapResolution = src.alphamapResolution,
                baseMapResolution = src.baseMapResolution,
            };
            data.SetDetailResolution(src.detailResolution, src.detailResolutionPerPatch);
            data.size = src.size;
            data.terrainLayers = src.terrainLayers;
            data.treePrototypes = src.treePrototypes;
            data.detailPrototypes = src.detailPrototypes;

            int r = data.heightmapResolution;
            var heights = new float[r, r];
            float level = BaseLevel / src.size.y;
            for (int z = 0; z < r; z++) for (int x = 0; x < r; x++) heights[z, x] = level;
            data.SetHeights(0, 0, heights);

            int layers = data.terrainLayers.Length;
            if (layers > 0)
            {
                int a = data.alphamapResolution;
                var alphas = new float[a, a, layers];
                for (int z = 0; z < a; z++) for (int x = 0; x < a; x++) alphas[z, x, 0] = 1f;
                data.SetAlphamaps(0, 0, alphas);
            }
            return data;
        }

        private static void CopySettings(Terrain from, Terrain to)
        {
            to.groupingID = from.groupingID;
            to.allowAutoConnect = true;
            to.drawInstanced = from.drawInstanced;
            to.heightmapPixelError = from.heightmapPixelError;
            to.basemapDistance = from.basemapDistance;
            to.treeDistance = from.treeDistance;
            to.treeBillboardDistance = from.treeBillboardDistance;
            to.detailObjectDistance = from.detailObjectDistance;
            to.detailObjectDensity = from.detailObjectDensity;
            to.materialTemplate = from.materialTemplate;
        }

        // ------------------------------------------------------------------ Herbe et plantes

        private const string VegetationFolder = Folder + "/Vegetation_BotD";
        private const string VegetationSource = "Assets/Art/Environment/_ExternalContent/Quixel/Forest-quixel";
        private static readonly string[] VegetationKinds = { "Meadow_Grass", "Dead_Grass", "Clover", "Fern", "Dead_Plant" };

        /// <summary>
        /// L'outil « Paint Details » du terrain veut un prefab SIMPLE : un seul maillage, à la racine, debout.
        /// Les herbes de Book of the Dead ont des niveaux de détail (LOD) et sont couchées (rotation -90°) :
        /// on en fait une version simple et debout dans Assets/_IMAGINE/Terrain/Vegetation_BotD.
        /// (Ce dossier contient des maillages du pack : il n'est pas mis dans Git, comme Assets/Art.)
        /// </summary>
        [MenuItem("IMAGINE/9. Préparer l'herbe et les plantes pour le terrain", priority = 9)]
        public static void PrepareVegetationFromMenu()
        {
            int count = PrepareVegetation();
            if (count == 0)
                EditorUtility.DisplayDialog("IMAGINE", "Aucune herbe trouvée : le pack Book of the Dead est-il importé ?\n(" + VegetationSource + ")", "OK");
            else
            {
                EditorUtility.DisplayDialog("IMAGINE",
                    count + " herbes et plantes prêtes dans\n" + VegetationFolder + "\n\nTerrain > Paint Details > Edit Details > Add Detail Mesh : choisis-en une là-dedans.",
                    "Super !");
                EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Object>(VegetationFolder));
            }
        }

        public static int PrepareVegetation()
        {
            if (!AssetDatabase.IsValidFolder(VegetationSource)) return 0;
            EnsureFolder(VegetationFolder + "/Maillages");
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { VegetationSource }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path);
                if (file.Contains("baked") || System.Array.FindIndex(VegetationKinds, k => file.StartsWith(k)) < 0) continue;

                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var lod = source.GetComponent<LODGroup>();
                Renderer renderer = lod != null ? lod.GetLODs()[0].renderers[0] : source.GetComponentInChildren<MeshRenderer>();
                var filter = renderer != null ? renderer.GetComponent<MeshFilter>() : null;
                if (filter == null || filter.sharedMesh == null) continue;

                // Position, rotation et taille du maillage par rapport au prefab, « cuites » dans une copie du maillage.
                Matrix4x4 m = Matrix4x4.Scale(source.transform.localScale);
                var chain = new System.Collections.Generic.List<Transform>();
                for (Transform t = renderer.transform; t != source.transform; t = t.parent) chain.Insert(0, t);
                foreach (Transform t in chain) m *= Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale);

                string name = file.Replace("_Prefab", "");
                Mesh mesh = BakeMesh(filter.sharedMesh, m, name);
                string meshPath = VegetationFolder + "/Maillages/" + name + ".asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(meshPath) != null) AssetDatabase.DeleteAsset(meshPath);
                AssetDatabase.CreateAsset(mesh, meshPath);

                var go = new GameObject(name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                PrefabUtility.SaveAsPrefabAsset(go, VegetationFolder + "/" + name + ".prefab");
                Object.DestroyImmediate(go);
                count++;
            }
            AssetDatabase.SaveAssets();
            return count;
        }

        private static Mesh BakeMesh(Mesh source, Matrix4x4 m, string name)
        {
            Mesh mesh = Object.Instantiate(source);
            mesh.name = name;
            Matrix4x4 n = m.inverse.transpose;
            var v = mesh.vertices; for (int i = 0; i < v.Length; i++) v[i] = m.MultiplyPoint3x4(v[i]);
            var no = mesh.normals; for (int i = 0; i < no.Length; i++) no[i] = n.MultiplyVector(no[i]).normalized;
            var ta = mesh.tangents;
            for (int i = 0; i < ta.Length; i++)
            {
                Vector3 t = m.MultiplyVector(new Vector3(ta[i].x, ta[i].y, ta[i].z)).normalized;
                ta[i] = new Vector4(t.x, t.y, t.z, ta[i].w);
            }
            mesh.vertices = v;
            if (no.Length > 0) mesh.normals = no;
            if (ta.Length > 0) mesh.tangents = ta;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
