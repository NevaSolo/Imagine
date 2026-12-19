using System.Collections.Generic;
using UnityEngine;

namespace Imagine.UI
{
    /// <summary>
    /// LA CARTE DU MONDE : une image vue du ciel, dessinée une fois au lancement d'après le terrain
    /// (herbe, herbe sèche, sous-bois, cailloux, relief ombré), les arbres, l'eau et les bâtiments,
    /// plus les lieux notables (village, camps, repaires dangereux) enregistrés par TestSceneBuilder.
    /// Sert à la mini-carte boussole du HUD et à l'écran « Carte du monde » (touche M).
    /// </summary>
    public static class WorldMap
    {
        public enum Kind { Village, Place, Danger, Dungeon }

        public struct Landmark
        {
            public string name;
            public Vector3 position;
            public Kind kind;
        }

        /// <summary>Pixels de l'image : plus pour un grand monde fait de plusieurs terrains.</summary>
        public static int Resolution => WorldSize > 2000f ? 768 : 384;

        /// <summary>
        /// Largeur du monde (m), centré sur (0, 0) : celle des terrains de la scène s'il y en a
        /// (le monde dessiné à la main peut faire 16 km), sinon celle du terrain de test généré.
        /// </summary>
        public static float WorldSize
        {
            get
            {
                if (worldSize > 0f) return worldSize;
                float half = 0f;
                foreach (Terrain t in Terrain.activeTerrains)
                {
                    Vector3 o = t.transform.position, s = t.terrainData.size;
                    half = Mathf.Max(half, Mathf.Abs(o.x), Mathf.Abs(o.z), Mathf.Abs(o.x + s.x), Mathf.Abs(o.z + s.z));
                }
                worldSize = half > 0f ? half * 2f : WorldTerrain.Size;
                return worldSize;
            }
        }
        private static float worldSize;

        private static readonly List<Landmark> landmarks = new List<Landmark>();
        private static Texture2D texture;

        public static IReadOnlyList<Landmark> Landmarks => landmarks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            landmarks.Clear();
            texture = null;
            worldSize = 0f;
        }

        public static void Register(string name, Vector3 position, Kind kind) =>
            landmarks.Add(new Landmark { name = name, position = position, kind = kind });

        /// <summary>La clé de l'icône du skin pour ce genre de lieu (null : un simple point de couleur).</summary>
        public static string IconOf(Kind kind)
        {
            switch (kind)
            {
                case Kind.Village: return "map_village";
                case Kind.Danger: return "map_danger";
                case Kind.Dungeon: return "map_dungeon";
                default: return null;
            }
        }

        public static Color ColorOf(Kind kind)
        {
            switch (kind)
            {
                case Kind.Village: return new Color(0.45f, 0.7f, 1f);
                case Kind.Danger: return new Color(0.9f, 0.22f, 0.18f);
                case Kind.Dungeon: return new Color(0.75f, 0.55f, 0.95f);
                default: return new Color(0.95f, 0.85f, 0.55f);
            }
        }

        /// <summary>Position dans le monde → coordonnées 0..1 de l'image (0,0 = coin sud-ouest, y vers le nord).</summary>
        public static Vector2 ToUV(Vector3 world) =>
            new Vector2(world.x / WorldSize + 0.5f, world.z / WorldSize + 0.5f);

        /// <summary>L'image de la carte (fabriquée au premier appel).</summary>
        public static Texture2D Texture
        {
            get
            {
                if (texture == null) texture = Bake();
                return texture;
            }
        }

        private static Texture2D Bake()
        {
            int res = Resolution;
            float size = WorldSize;
            var tex = new Texture2D(res, res, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            Terrain[] terrains = Terrain.activeTerrains;

            // Couleurs « parchemin » des couches peintes, dans l'ordre des couches du terrain :
            // Herbe, Herbe sèche, Sol forestier, Cailloux, Neige, Sable, Cendre volcanique, Boue.
            Color[] layerColors =
            {
                new Color(0.46f, 0.55f, 0.29f), new Color(0.66f, 0.6f, 0.38f),
                new Color(0.27f, 0.36f, 0.2f), new Color(0.55f, 0.53f, 0.48f),
                new Color(0.93f, 0.94f, 0.96f), new Color(0.84f, 0.71f, 0.47f),
                new Color(0.2f, 0.18f, 0.18f), new Color(0.33f, 0.33f, 0.22f),
            };
            Color tree = new Color(0.16f, 0.26f, 0.14f), water = new Color(0.25f, 0.45f, 0.62f), roof = new Color(0.55f, 0.3f, 0.2f);
            Color deep = new Color(0.13f, 0.27f, 0.45f);

            var pixels = new Color[res * res];
            float step = size / res;
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float wx = -size * 0.5f + (x + 0.5f) * step;
                    float wz = -size * 0.5f + (y + 0.5f) * step;
                    Color c = new Color(0.45f, 0.5f, 0.32f);
                    float ground = 0f;

                    Terrain terrain = TerrainAt(terrains, wx, wz);
                    if (terrain != null)
                    {
                        TerrainData data = terrain.terrainData;
                        float u = Mathf.Clamp01((wx - terrain.transform.position.x) / data.size.x);
                        float v = Mathf.Clamp01((wz - terrain.transform.position.z) / data.size.z);
                        c = Color.black;
                        // Les poids des couches sont rangés 4 par 4 dans les « alphamap textures » (R, G, B, A).
                        for (int t = 0; t < data.alphamapTextureCount; t++)
                        {
                            Color w = data.GetAlphamapTexture(t).GetPixelBilinear(u, v);
                            for (int k = 0; k < 4; k++)
                            {
                                int l = t * 4 + k;
                                if (l < layerColors.Length) c += layerColors[l] * w[k];
                            }
                        }
                        c.a = 1f;
                        // Relief ombré : lumière du nord-ouest.
                        Vector3 n = data.GetInterpolatedNormal(u, v);
                        float shade = Mathf.Clamp(0.75f + Vector3.Dot(n, new Vector3(-0.5f, 0.75f, 0.45f).normalized) * 0.35f, 0.55f, 1.15f);
                        c *= shade;
                        ground = terrain.transform.position.y + data.GetInterpolatedHeight(u, v);
                        float peaks = size > 20000f ? Mathf.InverseLerp(550f, 1400f, ground) : size > 2000f ? Mathf.InverseLerp(300f, 700f, ground) : Mathf.InverseLerp(38f, 58f, ground);
                        c = Color.Lerp(c, new Color(0.82f, 0.8f, 0.74f), peaks * 0.6f); // sommets clairs
                        if (ground < -0.3f) c = Color.Lerp(water, deep, Mathf.InverseLerp(0f, -60f, ground)); // la mer
                    }
                    else if (terrains.Length > 0) c = deep; // au-delà des terrains : le large

                    // Ce qui est posé sur le sol : arbres, eau, bâtiments.
                    if (Physics.Raycast(new Vector3(wx, ground + 120f, wz), Vector3.down, out RaycastHit hit, 240f,
                                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && !(hit.collider is TerrainCollider))
                    {
                        string kind = Classify(hit.collider.transform);
                        if (kind == "arbre") c = Color.Lerp(c, tree, 0.75f);
                        else if (kind == "eau") c = water;
                        else if (hit.point.y > ground + 1.4f) c = Color.Lerp(c, roof, 0.85f);
                    }
                    pixels[y * res + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Terrain TerrainAt(Terrain[] terrains, float x, float z)
        {
            foreach (Terrain t in terrains)
            {
                Vector3 o = t.transform.position, s = t.terrainData.size;
                if (x >= o.x && x <= o.x + s.x && z >= o.z && z <= o.z + s.z) return t;
            }
            return null;
        }

        private static string Classify(Transform t)
        {
            for (int i = 0; t != null && i < 6; i++, t = t.parent)
            {
                string n = t.name;
                if (n.Contains("Arbre") || n.Contains("Pin") || n.Contains("Tree") || n.Contains("Sapin")) return "arbre";
                if (n.Contains("Étang") || n.StartsWith("Eau") || t.GetComponent<WaterSource>() != null) return "eau";
            }
            return null;
        }
    }
}
