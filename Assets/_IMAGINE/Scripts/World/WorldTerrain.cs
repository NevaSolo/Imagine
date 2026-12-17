using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Terrain Unity généré par code pour la scène de test :
    ///   - plat (hauteur 0) dans toute la zone de jeu, pour que bâtiments et objets restent posés ;
    ///   - des collines qui montent sur les bords (le monde a l'air de continuer) ;
    ///   - des textures peintes : herbe partout, sol forestier, chemins et places en cailloux.
    /// </summary>
    public class WorldTerrain
    {
        public enum Paint { Grass = 0, DriedGrass = 1, ForestFloor = 2, Stones = 3 }

        public const float Size = 400f;        // 400 x 400 m, centré sur (0, 0)
        public const float MaxHeight = 60f;
        public const float FlatRadius = 140f;  // au-delà, les collines commencent
        private const int HeightRes = 513;
        private const int AlphaRes = 512;

        public Terrain Terrain { get; private set; }
        private readonly TerrainData data;
        private readonly float[,,] alphas;
        private bool dirty;

        public WorldTerrain(EnvironmentPalette palette, Transform parent, int seed)
        {
            data = new TerrainData
            {
                heightmapResolution = HeightRes,
                alphamapResolution = AlphaRes,
                size = new Vector3(Size, MaxHeight, Size),
            };

            var layers = new TerrainLayer[4];
            layers[(int)Paint.Grass] = Copy(palette.grass, palette.tileSize);
            layers[(int)Paint.DriedGrass] = Copy(palette.driedGrass, palette.tileSize);
            layers[(int)Paint.ForestFloor] = Copy(palette.forestFloor, palette.tileSize);
            layers[(int)Paint.Stones] = Copy(palette.stones, palette.tileSize);
            data.terrainLayers = layers;

            data.SetHeights(0, 0, BuildHeights(seed));

            // Herbe partout, avec des touches d'herbe sèche (bruit) pour casser la répétition.
            alphas = new float[AlphaRes, AlphaRes, layers.Length];
            float ox = seed * 0.37f, oz = seed * 0.71f;
            for (int z = 0; z < AlphaRes; z++)
                for (int x = 0; x < AlphaRes; x++)
                {
                    float n = Mathf.PerlinNoise(ox + x * 0.025f, oz + z * 0.025f);
                    float dried = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.75f, n)) * 0.8f;
                    Vector3 w = AlphaToWorld(x, z);
                    float hill = HillFactor(w.x, w.z);
                    dried = Mathf.Max(dried, hill * 0.6f);
                    alphas[z, x, (int)Paint.Grass] = 1f - dried;
                    alphas[z, x, (int)Paint.DriedGrass] = dried;
                }
            dirty = true;

            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terrain";
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-Size * 0.5f, 0f, -Size * 0.5f);
            Terrain = go.GetComponent<Terrain>();
            Terrain.drawInstanced = true;
            Terrain.heightmapPixelError = 4f;
            Terrain.basemapDistance = 120f;
        }

        private static TerrainLayer Copy(TerrainLayer source, float tile)
        {
            // Copie : on change la taille de répétition sans toucher au fichier d'origine.
            var layer = Object.Instantiate(source);
            layer.tileSize = Vector2.one * Mathf.Max(tile * (source.tileSize.x > 2f ? 1.5f : 1f), 0.5f);
            return layer;
        }

        // ------------------------------------------------------------------ Relief

        /// <summary>0 dans la zone de jeu, 1 sur les hauteurs du bord.</summary>
        private static float HillFactor(float x, float z)
        {
            // Distance « carrée arrondie » : les coins montent aussi.
            float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 4f) + Mathf.Pow(Mathf.Abs(z), 4f), 0.25f);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FlatRadius, Size * 0.5f, d));
        }

        private static float[,] BuildHeights(int seed)
        {
            var heights = new float[HeightRes, HeightRes];
            float ox = 100f + seed * 0.13f, oz = 50f + seed * 0.29f;
            for (int z = 0; z < HeightRes; z++)
                for (int x = 0; x < HeightRes; x++)
                {
                    float wx = (float)x / (HeightRes - 1) * Size - Size * 0.5f;
                    float wz = (float)z / (HeightRes - 1) * Size - Size * 0.5f;
                    float hill = HillFactor(wx, wz);
                    if (hill <= 0f) continue;
                    float n = Mathf.PerlinNoise(ox + wx * 0.02f, oz + wz * 0.02f) * 0.7f
                            + Mathf.PerlinNoise(ox + wx * 0.07f, oz + wz * 0.07f) * 0.3f;
                    heights[z, x] = hill * (0.35f + 0.65f * n); // 0..1 de MaxHeight
                }
            return heights;
        }

        // ------------------------------------------------------------------ Peinture

        /// <summary>Peint un disque (bord adouci) avec une texture.</summary>
        public void PaintCircle(Vector3 center, float radius, Paint paint, float strength = 1f)
        {
            float soft = Mathf.Max(1.5f, radius * 0.25f);
            PaintWhere(center, radius + soft, p =>
            {
                float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(center.x, center.z));
                return Mathf.Clamp01((radius + soft - d) / soft) * Noise(p) * strength;
            }, paint);
        }

        /// <summary>Peint un chemin entre deux points.</summary>
        public void PaintPath(Vector3 from, Vector3 to, float width, Paint paint)
        {
            Vector2 a = new Vector2(from.x, from.z), b = new Vector2(to.x, to.z);
            float half = width * 0.5f, soft = 1.2f;
            PaintWhere((from + to) * 0.5f, Vector2.Distance(a, b) * 0.5f + half + soft, p =>
            {
                Vector2 q = new Vector2(p.x, p.z);
                float t = Mathf.Clamp01(Vector2.Dot(q - a, b - a) / Mathf.Max(0.01f, (b - a).sqrMagnitude));
                float d = Vector2.Distance(q, a + (b - a) * t);
                return Mathf.Clamp01((half + soft - d) / soft) * Mathf.Lerp(0.75f, 1f, Noise(p));
            }, paint);
        }

        private void PaintWhere(Vector3 center, float radius, System.Func<Vector3, float> weight, Paint paint)
        {
            int layer = (int)paint, layerCount = alphas.GetLength(2);
            WorldToAlpha(center - new Vector3(radius, 0, radius), out int x0, out int z0);
            WorldToAlpha(center + new Vector3(radius, 0, radius), out int x1, out int z1);
            for (int z = Mathf.Max(0, z0); z <= Mathf.Min(AlphaRes - 1, z1); z++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(AlphaRes - 1, x1); x++)
                {
                    float w = Mathf.Clamp01(weight(AlphaToWorld(x, z)));
                    if (w <= 0f) continue;
                    // On mélange : la nouvelle texture prend la part "w", les autres se partagent le reste.
                    for (int l = 0; l < layerCount; l++)
                        alphas[z, x, l] = l == layer ? alphas[z, x, l] * (1f - w) + w : alphas[z, x, l] * (1f - w);
                }
            dirty = true;
        }

        private static float Noise(Vector3 p) =>
            Mathf.Lerp(0.6f, 1f, Mathf.PerlinNoise(p.x * 0.15f + 7.3f, p.z * 0.15f + 3.1f));

        private static Vector3 AlphaToWorld(int x, int z) =>
            new Vector3((x + 0.5f) / AlphaRes * Size - Size * 0.5f, 0f, (z + 0.5f) / AlphaRes * Size - Size * 0.5f);

        private static void WorldToAlpha(Vector3 w, out int x, out int z)
        {
            x = Mathf.FloorToInt((w.x + Size * 0.5f) / Size * AlphaRes);
            z = Mathf.FloorToInt((w.z + Size * 0.5f) / Size * AlphaRes);
        }

        /// <summary>Envoie la peinture au terrain (à appeler une fois, après toutes les zones).</summary>
        public void Apply()
        {
            if (!dirty) return;
            data.SetAlphamaps(0, 0, alphas);
            dirty = false;
        }

        /// <summary>Hauteur du sol à cette position (0 dans la zone de jeu).</summary>
        public float HeightAt(Vector3 world) => Terrain.SampleHeight(world) + Terrain.transform.position.y;
    }
}
