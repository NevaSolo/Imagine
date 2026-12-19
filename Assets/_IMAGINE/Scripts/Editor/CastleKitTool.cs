using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Imagine.EditorTools
{
    /// <summary>
    /// Le kit de château RenderCrate (Assets/Art/RenderCrate_Castle, hors Git comme Book of the Dead) :
    /// - IMAGINE > 15 : prépare le kit pour HDRP (matériaux, un prefab par pièce, collisions, disparition au loin).
    /// - IMAGINE > 16 : construit les remparts de la Cité le long du tracé (WorldSource/cite.json) : murs, tours, portes.
    /// - IMAGINE > Château : pierre ... : change la pierre de toutes les pièces (4 variantes).
    /// </summary>
    public static class CastleKitTool
    {
        private const string Kit = "Assets/Art/RenderCrate_Castle";
        private const string Models = Kit + "/Modeles";
        private const string Mats = Kit + "/Materiaux";
        private const string Prefabs = Kit + "/Prefabs";
        private const string RampartsRoot = "Remparts de la Cité";

        private static readonly string[] Parts = { "Walls", "Towers", "Structures" };
        private static readonly (string fbx, string folder, float cull)[] Files =
        {
            ("RenderCrate-Castle_Walls", "Murs", 0.012f),
            ("RenderCrate-Castle_Towers", "Tours", 0.008f),
            ("RenderCrate-Castles", "Batiments", 0.006f),
            ("RenderCrate-Castle_Components", "Elements", 0.03f),
        };

        // Les pièces choisies pour les remparts (modifiables).
        public static string WallPiece = "Castle_Wall_A_Straight";   // 30 m de long, 14 m de haut
        public static string CornerTower = "Castle_Tower_Round_D";    // 9 m de large, 28 m de haut
        public static string GateTower = "Castle_Tower_Wide_B";       // 15 m de large, 21 m de haut
        private const float WallLength = 30f;
        private const float GateHalfGap = 16f;   // les deux tours d'une porte, de part et d'autre de la route

        // ------------------------------------------------------------------ 15. Préparer

        [MenuItem("IMAGINE/15. Préparer le kit de château (RenderCrate)", priority = 15)]
        public static void PrepareFromMenu()
        {
            if (!AssetDatabase.IsValidFolder(Models))
            {
                EditorUtility.DisplayDialog("IMAGINE", "Le kit RenderCrate n'est pas dans " + Models + ".", "OK");
                return;
            }
            string r = Prepare("Ancien");
            EditorUtility.DisplayDialog("IMAGINE", r + "\n\nLes pièces sont dans " + Prefabs + " : glisse-les dans la scène.", "Super !");
        }

        public static string Prepare(string variation)
        {
            // 1. Réglages des textures : cartes normales, Mask Map linéaire.
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Kit + "/Textures" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                    bool normal = path.EndsWith("_Normal.png"), mask = path.EndsWith("_MaskMap.png");
                    TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    if (ti.textureType == type && ti.sRGBTexture == !mask && ti.maxTextureSize == 2048) continue;
                    ti.textureType = type;
                    ti.sRGBTexture = !mask && !normal;
                    ti.maxTextureSize = 2048;
                    ti.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }

            // 2. Trois matériaux HDRP (murs, tours, bâtiments) partagés par toutes les pièces.
            if (!AssetDatabase.IsValidFolder(Mats)) AssetDatabase.CreateFolder(Kit, "Materiaux");
            var materials = new Dictionary<string, Material>();
            foreach (string part in Parts)
            {
                string path = Mats + "/Castle_" + part + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(Shader.Find("HDRP/Lit")) { name = "Castle_" + part };
                    AssetDatabase.CreateAsset(m, path);
                }
                materials[part] = m;
            }
            SetVariation(variation);

            // 3. Les FBX utilisent ces matériaux.
            foreach (var f in Files)
            {
                string path = Models + "/" + f.fbx + ".fbx";
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                if (imp == null) continue;
                foreach (string part in Parts)
                    imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Castle_" + part), materials[part]);
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                imp.SaveAndReimport();
            }

            // 4. Un prefab par pièce, pivot au pied, avec collisions et disparition au loin.
            int count = 0;
            foreach (var f in Files)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/" + f.fbx + ".fbx");
                if (src == null) continue;
                string folder = Prefabs + "/" + f.folder;
                EnsureFolder(folder);
                int i = 0, n = src.transform.childCount;
                foreach (Transform child in src.transform)
                {
                    EditorUtility.DisplayProgressBar("IMAGINE", f.folder + " : " + child.name, (float)i++ / n);
                    if (child.GetComponentsInChildren<MeshFilter>().Length == 0) continue;
                    MakePrefab(child.gameObject, folder + "/" + child.name + ".prefab", f.cull);
                    count++;
                }
            }
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            return count + " pièces prêtes (pierre « " + variation + " »).";
        }

        private static void MakePrefab(GameObject piece, string path, float cull)
        {
            GameObject inst = Object.Instantiate(piece);
            inst.name = piece.name;
            Renderer[] rs = inst.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            var root = new GameObject(piece.name);
            root.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
            inst.transform.SetParent(root.transform, true);
            root.transform.position = Vector3.zero;
            foreach (MeshFilter mf in inst.GetComponentsInChildren<MeshFilter>())
            {
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
            }
            foreach (Transform t in root.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            var lod = root.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(cull, rs) });
            lod.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        // ------------------------------------------------------------------ La pierre

        [MenuItem("IMAGINE/Château : pierre/Ancienne (mousse, usée)")] private static void StoneOld() => SetVariationMenu("Ancien");
        [MenuItem("IMAGINE/Château : pierre/Claire")] private static void StoneLight() => SetVariationMenu("Clair");
        [MenuItem("IMAGINE/Château : pierre/Sombre")] private static void StoneDark() => SetVariationMenu("Sombre");
        [MenuItem("IMAGINE/Château : pierre/Brune")] private static void StoneBrown() => SetVariationMenu("Brun");

        private static void SetVariationMenu(string v)
        {
            SetVariation(v);
            AssetDatabase.SaveAssets();
        }

        public static void SetVariation(string variation)
        {
            foreach (string part in Parts)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + "/Castle_" + part + ".mat");
                if (m == null) continue;
                string tex = Kit + "/Textures/" + variation + "/" + part + "_";
                m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex + "BaseColor.png"));
                m.SetColor("_BaseColor", Color.white);
                m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex + "Normal.png"));
                m.SetFloat("_NormalScale", 1f);
                m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex + "MaskMap.png"));
                m.SetFloat("_MetallicRemapMin", 0f); m.SetFloat("_MetallicRemapMax", 1f);
                m.SetFloat("_SmoothnessRemapMin", 0f); m.SetFloat("_SmoothnessRemapMax", 1f);
                m.SetFloat("_AORemapMin", 0f); m.SetFloat("_AORemapMax", 1f);
                m.enableInstancing = true;
                HDMaterial.ValidateMaterial(m);
                EditorUtility.SetDirty(m);
            }
        }

        // ------------------------------------------------------------------ 16. Les remparts

        [System.Serializable] private class Pt { public float x, y; }
        [System.Serializable] private class Plan { public int width, height; public float metersPerPixel; public Pt[] wall, gates; }

        [MenuItem("IMAGINE/16. Construire les remparts de la Cité", priority = 16)]
        public static void BuildRampartsFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Murs/" + WallPiece + ".prefab") == null)
            {
                EditorUtility.DisplayDialog("IMAGINE", "Lance d'abord IMAGINE > 15. Préparer le kit de château.", "OK");
                return;
            }
            if (!File.Exists("WorldSource/cite.json"))
            {
                EditorUtility.DisplayDialog("IMAGINE", "Le plan de la Cité n'est pas lu : lance python docs/maquettes/make_city.py puis IMAGINE > 14.", "OK");
                return;
            }
            string r = BuildRamparts();
            EditorUtility.DisplayDialog("IMAGINE", r + "\n\nTout est rangé dans « " + RampartsRoot + " » : déplace, remplace ou supprime les pièces comme tu veux.\n" +
                                                   "N'oublie pas d'enregistrer (Ctrl+S).", "Super !");
        }

        public static string BuildRamparts()
        {
            var plan = JsonUtility.FromJson<Plan>(File.ReadAllText("WorldSource/cite.json"));
            Vector3 center = Vector3.zero;
            foreach (RegionMarker m in Object.FindObjectsByType<RegionMarker>(FindObjectsSortMode.None))
                if (m.regionName == "Cité d'IMAGINE") center = m.transform.position;
            Vector3 W(float px, float py) => new Vector3(center.x + (px - plan.width * 0.5f) * plan.metersPerPixel, 0f,
                                                         center.z + (plan.height * 0.5f - py) * plan.metersPerPixel);

            var pts = new List<Vector3>();
            foreach (Pt p in plan.wall) pts.Add(W(p.x, p.y));
            pts = Simplify(pts, 18f);
            var gates = new List<Vector3>();
            foreach (Pt g in plan.gates) gates.Add(W(g.x, g.y));

            var wallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Murs/" + WallPiece + ".prefab");
            var towerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Tours/" + CornerTower + ".prefab");
            var gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Tours/" + GateTower + ".prefab");

            var old = GameObject.Find(RampartsRoot);
            if (old != null) Undo.DestroyObjectImmediate(old);
            var root = new GameObject(RampartsRoot);
            Undo.RegisterCreatedObjectUndo(root, "Remparts");
            var wallsGo = new GameObject("Murs"); wallsGo.transform.SetParent(root.transform);
            var towersGo = new GameObject("Tours"); towersGo.transform.SetParent(root.transform);
            var gatesGo = new GameObject("Portes"); gatesGo.transform.SetParent(root.transform);

            // Chaque porte coupe le côté de rempart le plus proche.
            int n = pts.Count;
            var cuts = new List<(int edge, float t)>();
            foreach (Vector3 g in gates)
            {
                int best = 0; float bestD = float.MaxValue, bestT = 0f;
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = pts[i], b = pts[(i + 1) % n];
                    Vector3 ab = b - a;
                    float t = Mathf.Clamp(Vector3.Dot(g - a, ab) / ab.sqrMagnitude, 0f, 1f) * ab.magnitude;
                    float d = Vector3.Distance(g, a + ab.normalized * t);
                    if (d < bestD) { bestD = d; best = i; bestT = t; }
                }
                cuts.Add((best, bestT));
            }

            int walls = 0, towers = 0;
            var gateTowerPos = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                Vector3 a = pts[i], b = pts[(i + 1) % n];
                float L = Vector3.Distance(a, b);
                Vector3 dir = (b - a) / Mathf.Max(L, 0.001f);
                // Les morceaux de ce côté, entre les portes.
                var spans = new List<(float s0, float s1)> { (0f, L) };
                foreach (var c in cuts)
                {
                    if (c.edge != i) continue;
                    float g0 = c.t - GateHalfGap, g1 = c.t + GateHalfGap;
                    var next = new List<(float, float)>();
                    foreach (var s in spans)
                    {
                        if (g1 <= s.s0 || g0 >= s.s1) { next.Add(s); continue; }
                        if (g0 > s.s0) next.Add((s.s0, g0));
                        if (g1 < s.s1) next.Add((g1, s.s1));
                    }
                    spans = next;
                    Vector3 gc = a + dir * c.t;
                    var gate = new GameObject("Porte");
                    gate.transform.SetParent(gatesGo.transform);
                    gate.transform.position = new Vector3(gc.x, Ground(gc), gc.z);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector3 p = gc + dir * (GateHalfGap * side);
                        Place(gatePrefab, gate.transform, p, dir, 1f, -0.5f);
                        gateTowerPos.Add(p);
                    }
                }
                foreach (var s in spans)
                {
                    float l = s.s1 - s.s0;
                    if (l < 3f) continue;
                    int count = Mathf.Max(1, Mathf.RoundToInt(l / WallLength));
                    float pl = l / count;
                    for (int k = 0; k < count; k++)
                    {
                        Vector3 c = a + dir * (s.s0 + pl * (k + 0.5f));
                        Place(wallPrefab, wallsGo.transform, c, dir, pl / WallLength, -0.8f, pl);
                        walls++;
                    }
                }
            }
            // Une tour à chaque angle (sauf collée à une porte).
            foreach (Vector3 p in pts)
            {
                bool nearGate = false;
                foreach (Vector3 g in gateTowerPos) if (Vector3.Distance(p, g) < 14f) nearGate = true;
                if (nearGate) continue;
                Place(towerPrefab, towersGo.transform, p, Vector3.forward, 1f, -0.5f);
                towers++;
            }
            EditorSceneManager.MarkSceneDirty(root.scene);
            return walls + " morceaux de mur, " + towers + " tours, " + gates.Count + " portes.";
        }

        private static void Place(GameObject prefab, Transform parent, Vector3 p, Vector3 dir, float stretch, float sink, float length = 0f)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            float y = Ground(p);
            if (length > 0f)      // un mur posé sur une pente : il suit le point le plus bas
                y = Mathf.Min(y, Ground(p - dir * length * 0.5f), Ground(p + dir * length * 0.5f));
            go.transform.position = new Vector3(p.x, y + sink, p.z);
            go.transform.rotation = Quaternion.Euler(0f, -Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg, 0f);
            go.transform.localScale = new Vector3(stretch, 1f, 1f);
        }

        private static float Ground(Vector3 p)
        {
            foreach (Terrain t in Terrain.activeTerrains)
            {
                Vector3 o = t.transform.position, s = t.terrainData.size;
                if (p.x >= o.x && p.x <= o.x + s.x && p.z >= o.z && p.z <= o.z + s.z) return t.SampleHeight(p) + o.y;
            }
            return 0f;
        }

        /// <summary>Simplifie le tracé (Douglas-Peucker) : des côtés plus longs, une tour à chaque vrai angle.</summary>
        private static List<Vector3> Simplify(List<Vector3> closed, float tol)
        {
            var open = new List<Vector3>(closed) { closed[0] };
            var keep = new bool[open.Count];
            keep[0] = keep[open.Count - 1] = true;
            void Rdp(int i0, int i1)
            {
                float best = 0f; int idx = -1;
                Vector3 a = open[i0], b = open[i1], ab = b - a;
                for (int i = i0 + 1; i < i1; i++)
                {
                    float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(open[i] - a, ab) / ab.sqrMagnitude) : 0f;
                    float d = Vector3.Distance(open[i], a + ab * t);
                    if (d > best) { best = d; idx = i; }
                }
                if (idx >= 0 && best > tol) { keep[idx] = true; Rdp(i0, idx); Rdp(idx, i1); }
            }
            int far = 0;
            for (int i = 1; i < open.Count - 1; i++) if (Vector3.Distance(open[i], open[0]) > Vector3.Distance(open[far], open[0])) far = i;
            keep[far] = true;
            Rdp(0, far); Rdp(far, open.Count - 1);
            var res = new List<Vector3>();
            for (int i = 0; i < open.Count - 1; i++) if (keep[i]) res.Add(open[i]);
            return res;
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
