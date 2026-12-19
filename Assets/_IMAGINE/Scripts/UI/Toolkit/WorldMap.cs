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

        public const int Resolution = 384;           // pixels de l'image (le monde fait WorldTerrain.Size mètres)
        public static float WorldSize => WorldTerrain.Size;

        private static readonly List<Landmark> landmarks = new List<Landmark>();
        private static Texture2D texture;

        public static IReadOnlyList<Landmark> Landmarks => landmarks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            landmarks.Clear();
            texture = null;
        }

        public static void Register(string name, Vector3 position, Kind kind) =>
            landmarks.Add(new Landmark { name = name, position = position, kind = kind });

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
            var tex = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            Terrain terrain = Terrain.activeTerrain;
            TerrainData data = terrain != null ? terrain.terrainData : null;
            float[,,] alpha = null;
            if (data != null) alpha = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);

            // Couleurs « parchemin » des couches peintes (Grass, DriedGrass, ForestFloor, Stones).
            Color[] layerColors =
            {
                new Color(0.46f, 0.55f, 0.29f), new Color(0.66f, 0.6f, 0.38f),
                new Color(0.27f, 0.36f, 0.2f), new Color(0.55f, 0.53f, 0.48f),
            };
            Color tree = new Color(0.16f, 0.26f, 0.14f), water = new Color(0.25f, 0.45f, 0.62f), roof = new Color(0.55f, 0.3f, 0.2f);

            var pixels = new Color[Resolution * Resolution];
            float step = WorldSize / Resolution;
            for (int y = 0; y < Resolution; y++)
            {
                for (int x = 0; x < Resolution; x++)
                {
                    float wx = -WorldSize * 0.5f + (x + 0.5f) * step;
                    float wz = -WorldSize * 0.5f + (y + 0.5f) * step;
                    Color c = new Color(0.45f, 0.5f, 0.32f);
                    float ground = 0f;

                    if (data != null)
                    {
                        float u = Mathf.Clamp01((wx - terrain.transform.position.x) / data.size.x);
                        float v = Mathf.Clamp01((wz - terrain.transform.position.z) / data.size.z);
                        int ax = Mathf.Clamp((int)(u * data.alphamapWidth), 0, data.alphamapWidth - 1);
                        int ay = Mathf.Clamp((int)(v * data.alphamapHeight), 0, data.alphamapHeight - 1);
                        c = Color.black;
                        int layers = Mathf.Min(alpha.GetLength(2), layerColors.Length);
                        for (int l = 0; l < layers; l++) c += layerColors[l] * alpha[ay, ax, l];
                        c.a = 1f;
                        // Relief ombré : lumière du nord-ouest.
                        Vector3 n = data.GetInterpolatedNormal(u, v);
                        float shade = Mathf.Clamp(0.75f + Vector3.Dot(n, new Vector3(-0.5f, 0.75f, 0.45f).normalized) * 0.35f, 0.55f, 1.15f);
                        c *= shade;
                        float height = data.GetInterpolatedHeight(u, v);
                        c = Color.Lerp(c, new Color(0.82f, 0.8f, 0.74f), Mathf.InverseLerp(38f, 58f, height) * 0.6f); // sommets clairs
                        ground = terrain.transform.position.y + height;
                    }

                    // Ce qui est posé sur le sol : arbres, eau, bâtiments.
                    if (Physics.Raycast(new Vector3(wx, 200f, wz), Vector3.down, out RaycastHit hit, 400f,
                                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && !(hit.collider is TerrainCollider))
                    {
                        string kind = Classify(hit.collider.transform);
                        if (kind == "arbre") c = Color.Lerp(c, tree, 0.75f);
                        else if (kind == "eau") c = water;
                        else if (hit.point.y > ground + 1.4f) c = Color.Lerp(c, roof, 0.85f);
                    }
                    pixels[y * Resolution + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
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
