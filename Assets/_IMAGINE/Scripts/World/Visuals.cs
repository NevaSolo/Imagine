using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Outils pour fabriquer des visuels de prototype avec des formes simples (cubes, sphères...).
    /// Fonctionne avec tous les pipelines (ici HDRP), car on copie le matériau par défaut
    /// des primitives au lieu de chercher un shader par son nom.
    /// </summary>
    public static class Visuals
    {
        private static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();
        private static Material baseMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cache.Clear();
            baseMaterial = null;
        }

        /// <summary>Crée une forme simple colorée, enfant de "parent".</summary>
        public static GameObject Primitive(PrimitiveType type, string name, Transform parent,
                                           Vector3 localPosition, Vector3 localScale, Color color,
                                           bool keepCollider = true)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            SetColor(go.GetComponent<Renderer>(), color);

            // DestroyImmediate : le collider doit disparaître tout de suite (avant la 1re image).
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Applique une couleur à un Renderer (un seul matériau par couleur, partagé).</summary>
        public static void SetColor(Renderer renderer, Color color)
        {
            if (renderer == null) return;
            if (!cache.TryGetValue(color, out Material material) || material == null)
            {
                if (baseMaterial == null) baseMaterial = renderer.sharedMaterial;
                material = new Material(baseMaterial) { color = color };
                // HDRP : le matériau par défaut est assez brillant (sol « mouillé ») → surfaces mates.
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.15f);
                cache[color] = material;
            }
            renderer.sharedMaterial = material;
        }

        /// <summary>Change la couche (layer) d'un objet et de tous ses enfants.</summary>
        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
        }
    }
}
