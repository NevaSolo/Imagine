using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Imagine.EditorTools
{
    /// <summary>
    /// IMAGINE > 14 : pose les fondations de la Cité d'IMAGINE d'après le plan vu du dessus (docs/maquettes/cite_plan.png).
    /// Les calques sont lus dans WorldSource/cite_*.raw, écrits par « python docs/maquettes/make_city.py ».
    /// - Le sol : la ville aplanie (6 m), la butte du Palais (+10 m), la baie et les canaux creusés sous la mer
    ///   (l'océan les remplit), la piste de l'arène, les rues pavées, les parcs, les champs autour.
    /// - Les repères de chantier (dossier « Cité d'IMAGINE (fondations) ») : remparts, tours, portes, monuments.
    ///   Visibles dans la vue Scene, ils disparaissent en jeu.
    /// Le centre du plan est posé sur le repère de région « Cité d'IMAGINE » ; le nord du plan est le nord du monde.
    /// </summary>
    public static class CityFoundationTool
    {
        private const string CityRegion = "Cité d'IMAGINE";
        private const string RootName = "Cité d'IMAGINE (fondations)";
        private const string Source = "WorldSource";
        private const float Base = 6f;          // hauteur des rues (m au-dessus de la mer)
        private const float PalaceRise = 10f;   // la butte du Palais
        private const float WaterDepth = -4f;   // fond de la baie et des canaux
        private const float Fade = 400f;        // raccord avec le relief autour du plan (m)

        [System.Serializable] private class Pt { public float x, y; }
        [System.Serializable] private class Landmark { public string name, note; public float x, y, radius; }
        [System.Serializable] private class Arena { public float x, y, radius; }
        [System.Serializable]
        private class Plan
        {
            public int width, height;
            public float metersPerPixel;
            public Pt[] wall, gates;
            public Landmark[] landmarks;
            public Arena arena;
            public Pt spawn;
        }

        private class Layers
        {
            public Plan plan;
            public byte[] water, roads, parks, fields, inside, palace;
            public float halfW, halfH;
        }

        // ------------------------------------------------------------------ Menu

        [MenuItem("IMAGINE/14. Poser les fondations de la Cité", priority = 14)]
        public static void BuildFromMenu()
        {
            if (!File.Exists(Path.Combine(Source, "cite.json")))
            {
                EditorUtility.DisplayDialog("IMAGINE", "Le plan de la Cité n'est pas encore lu.\n\nLance d'abord, dans un terminal, à la racine du projet :\n" +
                                                       "python docs/maquettes/make_city.py", "OK");
                return;
            }
            if (!EditorUtility.DisplayDialog("IMAGINE",
                    "Poser les fondations de la Cité d'IMAGINE d'après le plan ?\n\n" +
                    "• Le sol est aplani, la butte du Palais montée, la baie, les canaux et l'arène creusés, les rues pavées.\n" +
                    "• Des repères de chantier (remparts, tours, portes, monuments) sont ajoutés.\n\n" +
                    "Le relief et la peinture déjà faits à cet endroit sont remplacés (Ctrl+Z pour annuler).",
                    "Poser les fondations", "Annuler"))
                return;
            string r = Build();
            EditorUtility.DisplayDialog("IMAGINE", r + "\n\nN'oublie pas d'enregistrer la scène (Ctrl+S).", "Super !");
        }

        public static string Build()
        {
            Layers L = Load();
            Vector3 center = FindCityCenter();
            float reachX = L.halfW + Fade, reachZ = L.halfH + Mathf.Max(Fade, BayReach + 200f);
            int touched = 0;
            try
            {
                foreach (Terrain t in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None))
                {
                    Vector3 p = t.transform.position, s = t.terrainData.size;
                    if (p.x > center.x + reachX || p.x + s.x < center.x - reachX || p.z > center.z + reachZ || p.z + s.z < center.z - reachZ) continue;
                    EditorUtility.DisplayProgressBar("IMAGINE", "Sol de la Cité : " + t.name, 0.2f + 0.2f * touched);
                    Undo.RegisterCompleteObjectUndo(t.terrainData, "Fondations de la Cité");
                    Sculpt(L, t, center, reachX, reachZ);
                    Paint(L, t, center, reachX, reachZ);
                    EditorUtility.SetDirty(t.terrainData);
                    touched++;
                }
                EditorUtility.DisplayProgressBar("IMAGINE", "Repères de chantier...", 0.9f);
                int guides = BuildGuides(L, center);
                MoveSpawn(L, center);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                return "Fondations posées sur " + touched + " terrain(s) : " + L.plan.wall.Length + " points de remparts, " +
                       L.plan.gates.Length + " portes, " + guides + " repères de chantier.";
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        private static Layers Load()
        {
            var L = new Layers { plan = JsonUtility.FromJson<Plan>(File.ReadAllText(Path.Combine(Source, "cite.json"))) };
            byte[] Read(string n) => File.ReadAllBytes(Path.Combine(Source, "cite_" + n + ".raw"));
            L.water = Read("eau"); L.roads = Read("rues"); L.parks = Read("parcs");
            L.fields = Read("champs"); L.inside = Read("interieur"); L.palace = Read("palais");
            L.halfW = L.plan.width * L.plan.metersPerPixel * 0.5f;
            L.halfH = L.plan.height * L.plan.metersPerPixel * 0.5f;
            return L;
        }

        private static Vector3 FindCityCenter()
        {
            foreach (RegionMarker m in Object.FindObjectsByType<RegionMarker>(FindObjectsSortMode.None))
                if (m.regionName == CityRegion) return m.transform.position;
            return Vector3.zero;
        }

        // ------------------------------------------------------------------ Lecture du plan

        /// <summary>Pixel du plan (x vers la droite, y vers le bas) → position locale (m, x est, z nord).</summary>
        private static Vector2 PxToLocal(Layers L, float px, float py) =>
            new Vector2((px - L.plan.width * 0.5f) * L.plan.metersPerPixel, (L.plan.height * 0.5f - py) * L.plan.metersPerPixel);

        /// <summary>Valeur 0..1 d'un calque à une position locale (bords du plan prolongés).</summary>
        private static float Sample(Layers L, byte[] layer, Vector2 p)
        {
            int w = L.plan.width, h = L.plan.height;
            float u = Mathf.Clamp(p.x / L.plan.metersPerPixel + w * 0.5f - 0.5f, 0f, w - 1.001f);
            float v = Mathf.Clamp(p.y / L.plan.metersPerPixel + h * 0.5f - 0.5f, 0f, h - 1.001f);   // ligne 0 = sud
            int x = (int)u, y = (int)v;
            float tx = u - x, ty = v - y;
            float a = layer[y * w + x], b = layer[y * w + x + 1], c = layer[(y + 1) * w + x], d = layer[(y + 1) * w + x + 1];
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty) / 255f;
        }

        private static float Smooth(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Distance (m) au bord du plan, positive dehors.</summary>
        private static float Outside(Layers L, Vector2 p) => Mathf.Max(Mathf.Abs(p.x) - L.halfW, Mathf.Abs(p.y) - L.halfH);

        /// <summary>
        /// L'eau du plan. Au nord, la baie continue au-delà du bord du plan et se referme en arrondi
        /// (le plan s'arrête au milieu de la baie).
        /// </summary>
        private static float Water(Layers L, Vector2 p)
        {
            float w = Sample(L, L.water, p);
            if (p.y <= L.halfH) return w;
            float bx = (p.x - BayCenterX) / BayHalfWidth, bz = (p.y - L.halfH) / BayReach;
            // Au-delà du plan : un arc de baie régulier (sans prolonger les îles du plan en longues bandes de terre).
            float bay = Smooth(1.0f, 0.85f, Mathf.Sqrt(bx * bx + bz * bz));
            return Mathf.Lerp(w, bay, Smooth(0f, 120f, p.y - L.halfH));
        }

        private const float BayCenterX = -65f, BayHalfWidth = 950f, BayReach = 650f;   // la baie hors du plan (m)

        private static float Target(Layers L, Vector2 p, out float weight)
        {
            float o = Outside(L, p);
            float water = Water(L, p);
            weight = Mathf.Max(Smooth(Fade, 0f, o), Smooth(0.02f, 0.45f, water));
            if (weight <= 0f) return 0f;
            float h = Base + PalaceRise * Smooth(0.05f, 0.95f, Sample(L, L.palace, p));
            Vector2 arena = PxToLocal(L, L.plan.arena.x, L.plan.arena.y);
            float ar = L.plan.arena.radius * L.plan.metersPerPixel;
            h -= 3f * Smooth(ar + 8f, ar, Vector2.Distance(p, arena));
            return Mathf.Lerp(h, WaterDepth, Smooth(0.3f, 0.7f, water));
        }

        private static void Sculpt(Layers L, Terrain t, Vector3 center, float reachX, float reachZ)
        {
            TerrainData d = t.terrainData;
            Vector3 pos = t.transform.position, size = d.size;
            int res = d.heightmapResolution;
            float step = size.x / (res - 1);
            int x0 = Mathf.Clamp(Mathf.FloorToInt((center.x - reachX - pos.x) / step), 0, res - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((center.x + reachX - pos.x) / step), 0, res - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((center.z - reachZ - pos.z) / step), 0, res - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((center.z + reachZ - pos.z) / step), 0, res - 1);
            int w = x1 - x0 + 1, hgt = z1 - z0 + 1;
            if (w <= 1 || hgt <= 1) return;
            float[,] hs = d.GetHeights(x0, z0, w, hgt);
            for (int z = 0; z < hgt; z++)
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(pos.x + (x0 + x) * step - center.x, pos.z + (z0 + z) * step - center.z);
                    float target = Target(L, p, out float weight);
                    if (weight <= 0f) continue;
                    float cur = hs[z, x] * size.y + pos.y;
                    hs[z, x] = Mathf.Clamp01((Mathf.Lerp(cur, target, weight) - pos.y) / size.y);
                }
            d.SetHeights(x0, z0, hs);
        }

        // ------------------------------------------------------------------ La peinture

        private static int LayerIndex(TerrainData d, string name)
        {
            TerrainLayer[] layers = d.terrainLayers;
            for (int i = 0; i < layers.Length; i++)
                if (layers[i] != null && layers[i].name == name) return i;
            return -1;
        }

        private static void Paint(Layers L, Terrain t, Vector3 center, float reachX, float reachZ)
        {
            TerrainData d = t.terrainData;
            // Plus de finesse dans la ville : un point de peinture tous les 4 m (au lieu de 8) pour les rues.
            if (d.alphamapResolution < 1024)
            {
                int oldRes = d.alphamapResolution, n = d.alphamapLayers;
                float[,,] old = d.GetAlphamaps(0, 0, oldRes, oldRes);
                d.alphamapResolution = 1024;
                int nr = d.alphamapResolution;
                var up = new float[nr, nr, n];
                for (int z = 0; z < nr; z++)
                    for (int x = 0; x < nr; x++)
                    {
                        float fx = x * (oldRes - 1f) / (nr - 1f), fz = z * (oldRes - 1f) / (nr - 1f);
                        int ix = Mathf.Min((int)fx, oldRes - 2), iz = Mathf.Min((int)fz, oldRes - 2);
                        float tx = fx - ix, tz = fz - iz;
                        for (int l = 0; l < n; l++)
                            up[z, x, l] = Mathf.Lerp(Mathf.Lerp(old[iz, ix, l], old[iz, ix + 1, l], tx),
                                                     Mathf.Lerp(old[iz + 1, ix, l], old[iz + 1, ix + 1, l], tx), tz);
                    }
                d.SetAlphamaps(0, 0, up);
            }

            int grass = LayerIndex(d, "Herbe"), dry = LayerIndex(d, "Herbe sèche"), soil = LayerIndex(d, "Sol forestier"),
                rock = LayerIndex(d, "Roche"), sand = LayerIndex(d, "Sable");
            if (grass < 0 || rock < 0) return;
            Vector3 pos = t.transform.position, size = d.size;
            int res = d.alphamapResolution, n2 = d.alphamapLayers;
            float cell = size.x / res;
            int x0 = Mathf.Clamp(Mathf.FloorToInt((center.x - reachX - pos.x) / cell), 0, res - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt((center.x + reachX - pos.x) / cell), 0, res - 1);
            int z0 = Mathf.Clamp(Mathf.FloorToInt((center.z - reachZ - pos.z) / cell), 0, res - 1);
            int z1 = Mathf.Clamp(Mathf.CeilToInt((center.z + reachZ - pos.z) / cell), 0, res - 1);
            int w = x1 - x0 + 1, hgt = z1 - z0 + 1;
            if (w <= 1 || hgt <= 1) return;
            float[,,] a = d.GetAlphamaps(x0, z0, w, hgt);
            var want = new float[n2];
            Vector2 arena = PxToLocal(L, L.plan.arena.x, L.plan.arena.y);
            float ar = L.plan.arena.radius * L.plan.metersPerPixel;
            for (int z = 0; z < hgt; z++)
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(pos.x + (x0 + x + 0.5f) * cell - center.x, pos.z + (z0 + z + 0.5f) * cell - center.z);
                    float o = Outside(L, p);
                    float bay = p.y > L.halfH ? Smooth(0.02f, 0.4f, Water(L, p)) : 0f;
                    float k = Mathf.Max(Smooth(150f, 0f, o), bay);   // dans le plan : on repeint ; autour : on raccorde
                    if (k <= 0f) continue;
                    float nx = (x0 + x + 0.5f) / res, nz = (z0 + z + 0.5f) / res;
                    if (o > 0f && d.GetSteepness(nx, nz) > 15f) continue;   // la roche naturelle des pentes reste

                    float inside = Sample(L, L.inside, p), road = Sample(L, L.roads, p), park = Sample(L, L.parks, p);
                    float field = Sample(L, L.fields, p), water = Water(L, p);
                    for (int l = 0; l < n2; l++) want[l] = 0f;
                    // Dehors : prairie ; les champs : herbe sèche.
                    want[grass] = 1f - field;
                    if (dry >= 0) want[dry] += field;
                    // Dedans : terre battue des pâtés de maisons (sous les futurs bâtiments), parcs en herbe.
                    float plots = inside * (1f - park);
                    for (int l = 0; l < n2; l++) want[l] *= 1f - plots;
                    if (soil >= 0) want[soil] += plots * 0.45f;
                    if (dry >= 0) want[dry] += plots * 0.35f;
                    want[grass] += plots * 0.2f;
                    // Rues pavées, fond de l'eau en sable, piste de l'arène en sable.
                    float paved = Smooth(0.3f, 0.65f, road);
                    for (int l = 0; l < n2; l++) want[l] = Mathf.Lerp(want[l], l == rock ? 1f : 0f, paved);
                    int bed = sand >= 0 ? sand : rock;
                    float wet = Smooth(0.25f, 0.6f, water);
                    for (int l = 0; l < n2; l++) want[l] = Mathf.Lerp(want[l], l == bed ? 1f : 0f, wet);
                    float track = Smooth(ar + 2f, ar - 2f, Vector2.Distance(p, arena));
                    for (int l = 0; l < n2; l++) want[l] = Mathf.Lerp(want[l], l == bed ? 1f : 0f, track);

                    float sum = 0f;
                    for (int l = 0; l < n2; l++) { a[z, x, l] = Mathf.Lerp(a[z, x, l], want[l], k); sum += a[z, x, l]; }
                    if (sum > 0f) for (int l = 0; l < n2; l++) a[z, x, l] /= sum;
                }
            d.SetAlphamaps(x0, z0, a);
            d.SetBaseMapDirty();
        }

        // ------------------------------------------------------------------ Les repères de chantier

        private static Terrain TerrainAt(Vector3 p)
        {
            foreach (Terrain t in Terrain.activeTerrains)
            {
                Vector3 o = t.transform.position, s = t.terrainData.size;
                if (p.x >= o.x && p.x <= o.x + s.x && p.z >= o.z && p.z <= o.z + s.z) return t;
            }
            return null;
        }

        private static float Ground(Vector3 p)
        {
            Terrain t = TerrainAt(p);
            return t != null ? t.SampleHeight(p) + t.transform.position.y : 0f;
        }

        private static Material Unlit(Color c, string name)
        {
            var shader = Shader.Find("HDRP/Unlit");
            var m = new Material(shader != null ? shader : Shader.Find("Standard")) { name = name };
            m.SetColor("_UnlitColor", c);
            m.SetColor("_Color", c);
            return m;
        }

        private static GameObject Guide(Transform parent, string name, Vector3 pos, string label, string note, Color color, float labelHeight = 60f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var g = go.AddComponent<CityGuide>();
            g.label = label;
            g.note = note;
            g.color = color;
            g.labelHeight = labelHeight;
            return go;
        }

        /// <summary>Un ruban posé sur le sol le long d'une ligne (tracé de chantier).</summary>
        private static void Ribbon(GameObject owner, List<Vector3> line, float width, bool closed, Color color)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            int n = line.Count;
            Vector3 origin = owner.transform.position;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = line[closed ? (i - 1 + n) % n : Mathf.Max(i - 1, 0)], b = line[closed ? (i + 1) % n : Mathf.Min(i + 1, n - 1)];
                Vector3 dir = b - a; dir.y = 0f; dir.Normalize();
                Vector3 side = new Vector3(-dir.z, 0f, dir.x) * (width * 0.5f);
                foreach (Vector3 q in new[] { line[i] - side, line[i] + side })
                    verts.Add(new Vector3(q.x, Ground(q) + 0.6f, q.z) - origin);
            }
            int segs = closed ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                int a = i * 2, b = ((i + 1) % n) * 2;
                tris.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
            var mesh = new Mesh { name = owner.name };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var visual = new GameObject("Tracé");
            visual.transform.SetParent(owner.transform, false);
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = visual.AddComponent<MeshRenderer>();
            r.sharedMaterial = Unlit(color, "Tracé " + owner.name);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void Post(GameObject owner, Vector3 pos, float radius, float height, Color color)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            c.name = "Piquet";
            Object.DestroyImmediate(c.GetComponent<Collider>());
            c.transform.SetParent(owner.transform, false);
            c.transform.position = new Vector3(pos.x, Ground(pos) + height * 0.5f, pos.z);
            c.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            var r = c.GetComponent<MeshRenderer>();
            r.sharedMaterial = Unlit(color, "Piquet " + owner.name);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Vector3 World(Layers L, Vector3 center, float px, float py)
        {
            Vector2 l = PxToLocal(L, px, py);
            return new Vector3(center.x + l.x, 0f, center.z + l.y);
        }

        private static string Compass(Vector2 dir)
        {
            string[] names = { "Est", "Nord-Est", "Nord", "Nord-Ouest", "Ouest", "Sud-Ouest", "Sud", "Sud-Est" };
            float a = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            return names[((Mathf.RoundToInt(a / 45f) % 8) + 8) % 8];
        }

        private static int BuildGuides(Layers L, Vector3 center)
        {
            var old = GameObject.Find(RootName);
            if (old != null) Undo.DestroyObjectImmediate(old);
            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Fondations de la Cité");
            root.transform.position = new Vector3(center.x, Base, center.z);
            int count = 0;
            Color stone = new Color(0.85f, 0.8f, 0.7f), gold = new Color(1f, 0.78f, 0.25f), white = Color.white;

            // Remparts : le tracé, une tour à chaque angle marqué et au moins tous les 140 m.
            var wallPts = new List<Vector3>();
            foreach (Pt p in L.plan.wall) wallPts.Add(World(L, center, p.x, p.y));
            var walls = Guide(root.transform, "Remparts (tracé)", wallPts[0] + Vector3.up * Base, "Remparts",
                              "Le tour de la ville d'après le plan. Murs de 10 à 15 m ; une tour à chaque angle.", stone, 40f);
            Ribbon(walls, wallPts, 8f, true, stone);
            count++;
            var towers = Guide(root.transform, "Tours (emplacements)", walls.transform.position, "", "Une tour à chaque angle des remparts.", stone);
            var gatesW = new List<Vector3>();
            foreach (Pt g in L.plan.gates) gatesW.Add(World(L, center, g.x, g.y));
            float sinceLast = 0f;
            for (int i = 0; i < wallPts.Count; i++)
            {
                Vector3 prev = wallPts[(i - 1 + wallPts.Count) % wallPts.Count], cur = wallPts[i], next = wallPts[(i + 1) % wallPts.Count];
                Vector3 d1 = cur - prev, d2 = next - cur;
                float turn = Vector3.Angle(new Vector3(d1.x, 0, d1.z), new Vector3(d2.x, 0, d2.z));
                sinceLast += d1.magnitude;
                bool nearGate = false;
                foreach (Vector3 g in gatesW) if (Vector3.Distance(new Vector3(g.x, 0, g.z), new Vector3(cur.x, 0, cur.z)) < 50f) nearGate = true;
                if (!nearGate && (turn > 28f || sinceLast > 140f))
                {
                    Post(towers, cur, 7f, 4f, stone);
                    sinceLast = 0f;
                }
            }
            count++;

            // Portes : là où les routes traversent les remparts.
            var used = new Dictionary<string, int>();
            foreach (Vector3 g in gatesW)
            {
                string dir = Compass(new Vector2(g.x - center.x, g.z - center.z));
                used.TryGetValue(dir, out int k);
                used[dir] = k + 1;
                string name = "Porte " + dir + (k > 0 ? " " + (k + 1) : "");
                var go = Guide(root.transform, name, new Vector3(g.x, Ground(g), g.z), name, "Porte fortifiée : deux tours de part et d'autre de la route.", gold, 50f);
                Vector3 c2 = new Vector3(center.x, 0f, center.z);
                Vector3 radial = (new Vector3(g.x, 0f, g.z) - c2).normalized;
                Vector3 along = new Vector3(-radial.z, 0f, radial.x);
                Post(go, g + along * 16f, 7f, 30f, gold);
                Post(go, g - along * 16f, 7f, 30f, gold);
                count++;
            }

            // Monuments : un cercle au sol, un piquet et une note.
            var monuments = new GameObject("Monuments et quartiers");
            monuments.transform.SetParent(root.transform, false);
            foreach (Landmark m in L.plan.landmarks)
            {
                Vector3 p = World(L, center, m.x, m.y);
                var go = Guide(monuments.transform, m.name, new Vector3(p.x, Ground(p), p.z), m.name, m.note, white, 70f);
                var ring = new List<Vector3>();
                float r = m.radius * L.plan.metersPerPixel;
                for (int i = 0; i < 64; i++)
                {
                    float a = i * Mathf.PI * 2f / 64f;
                    ring.Add(p + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                }
                Ribbon(go, ring, 3f, true, white);
                Post(go, p, 4f, 40f, gold);
                count++;
            }
            return count;
        }

        private static void MoveSpawn(Layers L, Vector3 center)
        {
            var spawn = Object.FindFirstObjectByType<PlayerSpawnMarker>();
            if (spawn == null || L.plan.spawn == null) return;
            Undo.RecordObject(spawn.transform, "Fondations de la Cité");
            Vector3 p = World(L, center, L.plan.spawn.x, L.plan.spawn.y);
            p.y = Ground(p);
            spawn.transform.position = p;
        }
    }
}
