using System;
using System.Collections.Generic;
using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Les vrais modèles 3D des animaux, des bêtes et des maisons du village (packs gratuits Quaternius).
    /// Fichier : Assets/_IMAGINE/Resources/WorldModelLibrary.asset
    /// (menu IMAGINE > 6. Relier les animaux, les ennemis et le village pour le remplir).
    /// Une case vide = cette chose garde les formes simples. Le jeu marche dans tous les cas.
    /// </summary>
    [CreateAssetMenu(menuName = "IMAGINE/Bibliothèque du monde", fileName = "WorldModelLibrary")]
    public class WorldModelLibrary : ScriptableObject
    {
        public const string ResourcePath = "WorldModelLibrary";

        [Serializable]
        public class Creature
        {
            [Tooltip("Identifiant utilisé par le code : vache, anesse, chien, sanglier, araignee...")]
            public string key;
            public GameObject prefab;
            [Tooltip("Couleur multipliée sur les matériaux (blanc = couleurs d'origine).")]
            public Color tint = Color.white;
            [Tooltip("Rotation ajoutée si le modèle ne regarde pas vers l'avant (+Z).")]
            public float yawOffset;
        }

        [Header("Animaux et bêtes (FBX avec animations, type Legacy)")]
        public List<Creature> creatures = new List<Creature>();

        [Header("Maison modulaire (pièces de 2 m, murs de 3 m)")]
        public GameObject wallStraight;
        public GameObject wallDoor;
        public GameObject wallWindow;
        public GameObject wallBack;
        public GameObject corner;
        [Tooltip("Toit 6 x 4 : faîtage selon Z, pivot sur un pignon.")]
        public GameObject roof6x4;
        [Tooltip("Pignon de 6 m (face décorée vers +Z).")]
        public GameObject gable6;
        public GameObject door;
        public GameObject chimney;

        [Header("Objets du village")]
        public GameObject crate;
        public GameObject wagon;
        public GameObject fence;

        private static WorldModelLibrary cached;
        private static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { cached = null; loaded = false; }

        public static WorldModelLibrary Instance
        {
            get
            {
                if (!loaded) { cached = Resources.Load<WorldModelLibrary>(ResourcePath); loaded = true; }
                return cached;
            }
        }

        public static Creature FindCreature(string key)
        {
            var lib = Instance;
            if (lib == null) return null;
            foreach (var c in lib.creatures)
                if (c != null && c.prefab != null && c.key == key) return c;
            return null;
        }

        public bool HasHouseKit =>
            wallStraight != null && wallDoor != null && wallWindow != null && corner != null && roof6x4 != null && gable6 != null;

        // ------------------------------------------------------------------ Créatures

        /// <summary>
        /// Remplace les formes simples d'une créature par le vrai modèle (s'il existe).
        /// "shapes" : les formes à cacher (elles sont rangées, désactivées, sous l'objet "Formes simples").
        /// "size" : la taille voulue en mètres, en hauteur ou (sizeIsWidth) en envergure / longueur.
        /// Renvoie le modèle, ou null si rien n'a été remplacé.
        /// </summary>
        public static Transform TryReplaceCreature(Transform root, string key, float size, bool sizeIsWidth, IEnumerable<Transform> shapes)
        {
            Creature entry = FindCreature(key);
            if (entry == null) return null;

            var holder = new GameObject("Modèle (" + key + ")").transform;
            holder.SetParent(root, false);
            holder.localRotation = Quaternion.Euler(0f, entry.yawOffset, 0f);

            GameObject model = Instantiate(entry.prefab, holder);
            model.name = entry.prefab.name;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = entry.prefab.transform.localRotation;

            // Taille : d'après les maillages, posés au sol, centrés.
            Bounds b = LocalBounds(holder, model);
            float current = sizeIsWidth ? Mathf.Max(b.size.x, b.size.z) : b.size.y;
            float scale = current > 0.001f ? size / current : 1f;
            holder.localScale = Vector3.one * scale;
            Vector3 offset = new Vector3(-b.center.x, -b.min.y, -b.center.z) * scale;
            holder.localPosition = holder.localRotation * offset;

            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                if (r is SkinnedMeshRenderer skinned) skinned.updateWhenOffscreen = true;
                if (entry.tint != Color.white)
                {
                    var mats = r.materials; // copies propres à ce modèle
                    foreach (var m in mats)
                    {
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * entry.tint);
                        if (m.HasProperty("_Color")) m.SetColor("_Color", m.GetColor("_Color") * entry.tint);
                    }
                    r.materials = mats;
                }
            }
            foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);

            // Les formes simples : rangées et désactivées (leurs scripts ne les rallument pas).
            if (shapes != null)
            {
                var stash = new GameObject("Formes simples").transform;
                stash.SetParent(root, false);
                var list = new List<Transform>(shapes);
                foreach (var s in list) if (s != null && s != holder) s.SetParent(stash, true);
                stash.gameObject.SetActive(false);
            }

            var anim = model.GetComponentInChildren<Animation>();
            if (anim != null)
            {
                var clips = holder.gameObject.AddComponent<CreatureClipAnimator>();
                clips.Setup(anim);
                // Le corps reste visible le temps de l'animation de mort (sinon MonsterAI le cache aussitôt).
                var ai = root.GetComponentInParent<MonsterAI>();
                if (ai != null && clips.DeathLength > 0f) ai.deathAnimationTime = Mathf.Max(ai.deathAnimationTime, clips.DeathLength + 0.3f);
            }
            return holder;
        }

        /// <summary>Les enfants directs de root (formes simples) sauf ceux nommés dans "keep".</summary>
        public static List<Transform> DirectChildren(Transform root, params string[] keep)
        {
            var list = new List<Transform>();
            foreach (Transform child in root)
                if (Array.IndexOf(keep, child.name) < 0) list.Add(child);
            return list;
        }

        private static Bounds LocalBounds(Transform space, GameObject model)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            var b = new Bounds();
            bool first = true;
            foreach (var r in renderers)
            {
                Mesh mesh = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null) continue;
                Bounds mb = mesh.bounds;
                // Les huit coins du maillage, ramenés dans l'espace de "space".
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(i % 2 == 0 ? mb.min.x : mb.max.x, (i / 2) % 2 == 0 ? mb.min.y : mb.max.y, i < 4 ? mb.min.z : mb.max.z);
                    Vector3 p = space.InverseTransformPoint(r.transform.TransformPoint(corner));
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        // ------------------------------------------------------------------ Maison

        /// <summary>
        /// Construit une maison modulaire de 6 x 4 m sous "house" (porte vers +Z, murs de 3 m).
        /// Renvoie false si les pièces manquent (la maison garde alors ses formes simples).
        /// </summary>
        public static bool TryBuildHouse(Transform house, int variant)
        {
            var lib = Instance;
            if (lib == null || !lib.HasHouseKit) return false;

            var kit = new GameObject("Maison modulaire").transform;
            kit.SetParent(house, false);

            void Put(GameObject prefab, Vector3 pos, float yaw)
            {
                if (prefab == null) return;
                var g = Instantiate(prefab, kit);
                g.name = prefab.name;
                g.transform.localPosition = pos;
                g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * prefab.transform.localRotation;
                foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            }

            bool doorLeft = variant % 2 == 1;
            // Façade (+Z) : porte au milieu, fenêtre d'un côté.
            Put(lib.wallWindow, new Vector3(doorLeft ? 2f : -2f, 0f, 2f), 0f);
            Put(lib.wallDoor, new Vector3(0f, 0f, 2f), 0f);
            Put(variant % 3 == 2 ? lib.wallWindow : lib.wallStraight, new Vector3(doorLeft ? -2f : 2f, 0f, 2f), 0f);
            Put(lib.door, new Vector3(0.53f, 0f, 1.9f), 0f);
            // Arrière.
            foreach (var x in new[] { -2f, 0f, 2f })
                Put(x == 0f && lib.wallBack != null ? lib.wallBack : lib.wallStraight, new Vector3(x, 0f, -2f), 180f);
            // Côtés.
            foreach (var z in new[] { -1f, 1f })
            {
                Put(z > 0f && variant % 2 == 0 ? lib.wallWindow : lib.wallStraight, new Vector3(3f, 0f, z), 90f);
                Put(z < 0f && variant % 2 == 1 ? lib.wallWindow : lib.wallStraight, new Vector3(-3f, 0f, z), -90f);
            }
            foreach (var x in new[] { -3f, 3f })
                foreach (var z in new[] { -2f, 2f })
                    Put(lib.corner, new Vector3(x, 0f, z), 0f);
            // Toit (pivot sur le pignon : on le recentre) et pignons.
            Put(lib.roof6x4, new Vector3(0f, 3f, -2.35f), 0f);
            Put(lib.gable6, new Vector3(0f, 3f, 2f), 0f);
            Put(lib.gable6, new Vector3(0f, 3f, -2f), 180f);
            if (variant % 2 == 0) Put(lib.chimney, new Vector3(-1.6f, 4.5f, -1f), 0f);
            return true;
        }

        /// <summary>Pose un objet du village (caisse, charrette, barrière), sans collision propre.</summary>
        public static GameObject PlaceProp(GameObject prefab, Transform parent, Vector3 position, float yaw)
        {
            if (prefab == null) return null;
            var g = Instantiate(prefab, parent);
            g.name = prefab.name;
            g.transform.position = position;
            g.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * prefab.transform.localRotation;
            return g;
        }
    }
}
