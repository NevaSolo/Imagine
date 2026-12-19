using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Imagine.EditorTools
{
    /// <summary>
    /// Remplit d'eau les creux du terrain qui sont au-dessus du niveau de la mer (lacs de montagne).
    /// L'océan remplit déjà tout ce qui est sous 0 ; ici, on cherche les cuvettes plus haut, on calcule
    /// la hauteur où l'eau déborderait, et on pose une surface d'eau HDRP (type Pool) en forme de lac.
    /// On peut relancer le menu après avoir sculpté : les anciens lacs sont remplacés.
    /// </summary>
    public static class LakeWaterTool
    {
        private const string MeshFolder = "Assets/_IMAGINE/Terrain/Lacs";
        private const string RootName = "Lacs (eau)";
        private const float Cell = 16f;          // précision de la recherche des lacs (m)
        private const float MinAltitude = 80f;   // seulement les lacs au-dessus de cette hauteur (les montagnes et les collines)
        private const float MinDepth = 2f;       // un lac doit faire au moins 2 m de profondeur...
        private const int MinCells = 30;         // ... et au moins 30 cases de 16 m (≈ 7 700 m²)
        private const float BelowRim = 0.15f;    // l'eau est un peu sous le bord, pour ne pas déborder

        [MenuItem("IMAGINE/13. Remplir d'eau les lacs de montagne", priority = 13)]
        public static void FillFromMenu()
        {
            string result = Fill();
            EditorUtility.DisplayDialog("IMAGINE", result + "\n\nN'oublie pas d'enregistrer la scène (Ctrl+S).\n" +
                "Tu peux relancer ce menu après avoir sculpté : les lacs sont recalculés.", "Super !");
        }

        public static string Fill(float minAltitude = MinAltitude)
        {
            var terrains = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None);
            if (terrains.Length == 0) return "Aucun terrain dans la scène.";

            // ---- 1. Grille des hauteurs (une case tous les 16 m) sur tout le monde.
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            foreach (Terrain t in terrains)
            {
                Vector3 p = t.transform.position, s = t.terrainData.size;
                minX = Mathf.Min(minX, p.x); minZ = Mathf.Min(minZ, p.z);
                maxX = Mathf.Max(maxX, p.x + s.x); maxZ = Mathf.Max(maxZ, p.z + s.z);
            }
            int nx = Mathf.FloorToInt((maxX - minX) / Cell) + 1, nz = Mathf.FloorToInt((maxZ - minZ) / Cell) + 1;
            var h = new float[nx * nz];
            try
            {
                EditorUtility.DisplayProgressBar("IMAGINE", "Lecture du relief...", 0.1f);
                foreach (Terrain t in terrains)
                {
                    Vector3 p = t.transform.position, s = t.terrainData.size;
                    int x0 = Mathf.CeilToInt((p.x - minX) / Cell), x1 = Mathf.Min(nx - 1, Mathf.FloorToInt((p.x + s.x - minX) / Cell));
                    int z0 = Mathf.CeilToInt((p.z - minZ) / Cell), z1 = Mathf.Min(nz - 1, Mathf.FloorToInt((p.z + s.z - minZ) / Cell));
                    TerrainData d = t.terrainData;
                    for (int z = z0; z <= z1; z++)
                        for (int x = x0; x <= x1; x++)
                        {
                            float u = (minX + x * Cell - p.x) / s.x, v = (minZ + z * Cell - p.z) / s.z;
                            h[z * nx + x] = d.GetInterpolatedHeight(Mathf.Clamp01(u), Mathf.Clamp01(v)) + p.y;
                        }
                }

                // ---- 2. Niveau de l'eau : l'eau qui part du bord du monde et de la mer monte jusqu'à déborder (priority flood).
                EditorUtility.DisplayProgressBar("IMAGINE", "Recherche des lacs...", 0.4f);
                var w = new float[nx * nz];
                var done = new bool[nx * nz];
                var heap = new MinHeap(nx * 4 + nz * 4);
                for (int i = 0; i < nx * nz; i++)
                {
                    int x = i % nx, z = i / nx;
                    if (x == 0 || z == 0 || x == nx - 1 || z == nz - 1 || h[i] <= 0.3f)
                    {
                        w[i] = h[i]; done[i] = true; heap.Push(h[i], i);
                    }
                }
                while (heap.Count > 0)
                {
                    heap.Pop(out float level, out int i);
                    int x = i % nx, z = i / nx;
                    for (int k = 0; k < 4; k++)
                    {
                        int xx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), zz = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (xx < 0 || zz < 0 || xx >= nx || zz >= nz) continue;
                        int j = zz * nx + xx;
                        if (done[j]) continue;
                        done[j] = true;
                        w[j] = Mathf.Max(h[j], level);
                        heap.Push(w[j], j);
                    }
                }

                // ---- 3. Les lacs : groupes de cases sous l'eau, assez grands, assez profonds, assez hauts.
                EditorUtility.DisplayProgressBar("IMAGINE", "Création des lacs...", 0.7f);
                var label = new int[nx * nz];
                var lakes = new List<List<int>>();
                var stack = new Stack<int>();
                for (int i = 0; i < nx * nz; i++)
                {
                    if (label[i] != 0 || w[i] - h[i] <= 0.5f || w[i] < 1f) continue;
                    var cells = new List<int>();
                    float deepest = 0f;
                    label[i] = -1; stack.Push(i);
                    while (stack.Count > 0)
                    {
                        int c = stack.Pop();
                        cells.Add(c);
                        deepest = Mathf.Max(deepest, w[c] - h[c]);
                        int x = c % nx, z = c / nx;
                        for (int k = 0; k < 4; k++)
                        {
                            int xx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), zz = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                            if (xx < 0 || zz < 0 || xx >= nx || zz >= nz) continue;
                            int j = zz * nx + xx;
                            if (label[j] != 0 || w[j] - h[j] <= 0.5f || w[j] < 1f) continue;
                            label[j] = -1; stack.Push(j);
                        }
                    }
                    if (cells.Count >= MinCells && deepest >= MinDepth && w[i] >= minAltitude) lakes.Add(cells);
                }

                // ---- 4. Les anciens lacs s'en vont, les nouveaux arrivent.
                var old = GameObject.Find(RootName);
                if (old != null) Undo.DestroyObjectImmediate(old);
                if (AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.DeleteAsset(MeshFolder);
                AssetDatabase.CreateFolder("Assets/_IMAGINE/Terrain", "Lacs");

                var root = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(root, "Remplir les lacs");
                var renderers = new List<MeshRenderer>();
                float total = 0f;
                for (int l = 0; l < lakes.Count; l++)
                {
                    List<int> cells = lakes[l];
                    float level = w[cells[0]] - BelowRim;
                    // Le lac déborde d'une case sous le terrain du bord : pas de trou entre l'eau et la rive.
                    var set = new HashSet<int>(cells);
                    foreach (int c in cells)
                    {
                        int x = c % nx, z = c / nx;
                        for (int dz = -1; dz <= 1; dz++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int xx = x + dx, zz = z + dz;
                                if (xx < 0 || zz < 0 || xx >= nx || zz >= nz) continue;
                                int j = zz * nx + xx;
                                if (h[j] >= level) set.Add(j);
                            }
                    }
                    Vector3 center = Vector3.zero;
                    foreach (int c in cells) center += new Vector3(minX + (c % nx) * Cell, 0f, minZ + (c / nx) * Cell);
                    center /= cells.Count;
                    center.y = level;

                    Mesh mesh = BuildMesh(set, nx, minX, minZ, center);
                    mesh.name = "Lac_" + (l + 1);
                    AssetDatabase.CreateAsset(mesh, MeshFolder + "/" + mesh.name + ".asset");

                    var go = new GameObject("Lac " + (l + 1) + " (" + Mathf.RoundToInt(level) + " m)");
                    go.transform.SetParent(root.transform, false);
                    go.transform.position = center;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.enabled = false;                       // c'est la surface d'eau qui dessine ce maillage
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    renderers.Add(r);
                    total += cells.Count * Cell * Cell;
                }

                var water = root.AddComponent<WaterSurface>();
                water.surfaceType = WaterSurfaceType.Pool;
                water.geometryType = WaterGeometryType.Custom;
                water.meshRenderers = renderers;

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(root.scene);
                return lakes.Count + " lacs remplis d'eau (" + (total / 1e6f).ToString("0.0") + " km²), au-dessus de " + minAltitude + " m.";
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        /// <summary>Un carré de 16 m par case, sommets partagés, coordonnées autour du centre du lac.</summary>
        private static Mesh BuildMesh(HashSet<int> cells, int nx, float minX, float minZ, Vector3 center)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var corner = new Dictionary<long, int>();
            int Corner(int cx, int cz)
            {
                long key = ((long)cz << 32) | (uint)cx;
                if (!corner.TryGetValue(key, out int id))
                {
                    id = verts.Count;
                    corner[key] = id;
                    verts.Add(new Vector3(minX + (cx - 0.5f) * Cell - center.x, 0f, minZ + (cz - 0.5f) * Cell - center.z));
                }
                return id;
            }
            foreach (int c in cells)
            {
                int x = c % nx, z = c / nx;
                int a = Corner(x, z), b = Corner(x + 1, z), d = Corner(x, z + 1), e = Corner(x + 1, z + 1);
                tris.Add(a); tris.Add(d); tris.Add(e);
                tris.Add(a); tris.Add(e); tris.Add(b);
            }
            var mesh = new Mesh { indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            var normals = new Vector3[verts.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>File de priorité (la plus petite hauteur d'abord).</summary>
        private class MinHeap
        {
            private float[] keys;
            private int[] values;
            public int Count { get; private set; }
            public MinHeap(int capacity) { keys = new float[Mathf.Max(16, capacity)]; values = new int[keys.Length]; }

            public void Push(float key, int value)
            {
                if (Count == keys.Length) { System.Array.Resize(ref keys, Count * 2); System.Array.Resize(ref values, Count * 2); }
                int i = Count++;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (keys[p] <= key) break;
                    keys[i] = keys[p]; values[i] = values[p]; i = p;
                }
                keys[i] = key; values[i] = value;
            }

            public void Pop(out float key, out int value)
            {
                key = keys[0]; value = values[0];
                float k = keys[--Count]; int v = values[Count];
                int i = 0;
                while (true)
                {
                    int c = i * 2 + 1;
                    if (c >= Count) break;
                    if (c + 1 < Count && keys[c + 1] < keys[c]) c++;
                    if (keys[c] >= k) break;
                    keys[i] = keys[c]; values[i] = values[c]; i = c;
                }
                keys[i] = k; values[i] = v;
            }
        }
    }
}
