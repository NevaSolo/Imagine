using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// Le « skin » de l'interface : de vraies images (PNG) découpées en 9 parties (9-slice) à la place des cadres dessinés.
    ///
    /// Déposer les PNG dans <c>Assets/_IMAGINE/Resources/UI/Skin/</c>, nommés d'après l'élément qu'ils habillent :
    ///   panel, banner, separator,
    ///   button, button_hover, button_pressed,
    ///   button_primary, button_primary_hover, button_primary_pressed,
    ///   slot, slot_hover, slot_selected,
    ///   tab, tab_hover, tab_selected (onglets), row, row_hover, row_selected (lignes de liste), inset (encadrés),
    ///   HUD : hotbar_slot (+ _selected), gauge (cadre des jauges, intérieur transparent), gauge_fill (reflet en gris, teinté),
    ///   images entières (sans découpe) : logo (menu principal), portrait_ring, minimap_ring.
    /// Une image absente garde le dessin actuel ; une variante absente (_hover, _pressed...) reprend l'image de base.
    ///
    /// Les marges de découpe (en pixels de l'image) se donnent dans le nom, après « @ » :
    ///   panel@48.png            48 px de chaque côté
    ///   banner@60x20.png        60 à gauche et à droite, 20 en haut et en bas
    ///   slot@12,14,12,10.png    gauche, haut, droite, bas
    ///   panel@96s0.5.png        « s » : échelle d'affichage des bords (une image peinte en grand, affichée à moitié)
    /// Sans « @ », la découpe vaut un tiers du plus petit côté de l'image.
    /// Ctrl+F12 en jeu recharge le dossier (les écrans rouverts prennent les nouvelles images).
    /// </summary>
    public static class UISkin
    {
        public const string Folder = "UI/Skin";

        public struct Entry
        {
            public Texture2D texture;
            public int left, top, right, bottom;
            public float scale;
        }

        private static Dictionary<string, Entry> entries;
        private static readonly Regex Spec = new Regex(@"^(?<key>[^@]+)(@(?<a>\d+)(x(?<b>\d+)|,(?<t>\d+),(?<r>\d+),(?<bo>\d+))?(s(?<s>[\d.]+))?)?$");

        /// <summary>Le nombre d'images du skin trouvées (0 : interface entièrement dessinée).</summary>
        public static int Count { get { Load(); return entries.Count; } }

        /// <summary>Oublie les images chargées : la prochaine demande relit le dossier.</summary>
        public static void Reload() => entries = null;

        public static bool Has(string key)
        {
            Load();
            return entries.ContainsKey(key);
        }

        public static bool TryGet(string key, out Entry entry)
        {
            Load();
            return entries.TryGetValue(key, out entry);
        }

        /// <summary>
        /// Habille l'élément avec l'image <paramref name="key"/> (ou <paramref name="fallback"/> si elle manque).
        /// Retourne false si aucune des deux n'existe : l'élément garde alors son dessin.
        /// </summary>
        public static bool Apply(VisualElement element, string key, string fallback = null)
        {
            if (!TryGet(key, out var e) && (fallback == null || !TryGet(fallback, out e))) return false;
            var s = element.style;
            s.backgroundImage = new StyleBackground(e.texture);
            s.backgroundColor = Color.clear;
            s.unitySliceLeft = e.left;
            s.unitySliceTop = e.top;
            s.unitySliceRight = e.right;
            s.unitySliceBottom = e.bottom;
            s.unitySliceScale = e.scale;
            return true;
        }

        /// <summary>Comme <see cref="Apply"/>, et retire la bordure dessinée (l'image porte déjà son cadre).</summary>
        public static bool ApplyBox(VisualElement element, string key, string fallback = null)
        {
            if (!Apply(element, key, fallback)) return false;
            var s = element.style;
            s.borderLeftWidth = 0f; s.borderRightWidth = 0f; s.borderTopWidth = 0f; s.borderBottomWidth = 0f;
            return true;
        }

        /// <summary>Retire l'image du skin (retour au fond normal).</summary>
        public static void Clear(VisualElement element)
        {
            element.style.backgroundImage = StyleKeyword.Null;
            element.style.backgroundColor = StyleKeyword.Null;
        }

        /// <summary>
        /// Pose une image entière (sans découpe : logo, anneau), ajustée à l'élément sans déformation.
        /// Retourne false si elle n'existe pas.
        /// </summary>
        public static bool ApplyImage(VisualElement element, string key)
        {
            if (!TryGet(key, out var e)) return false;
            var s = element.style;
            s.backgroundImage = new StyleBackground(e.texture);
            s.backgroundColor = Color.clear;
            s.unitySliceLeft = 0; s.unitySliceTop = 0; s.unitySliceRight = 0; s.unitySliceBottom = 0;
            s.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            return true;
        }

        private static void Load()
        {
            if (entries != null) return;
            entries = new Dictionary<string, Entry>();
            foreach (var tex in Resources.LoadAll<Texture2D>(Folder))
            {
                var m = Spec.Match(tex.name);
                if (!m.Success) continue;
                string key = m.Groups["key"].Value.Trim().ToLowerInvariant();
                int third = Mathf.Max(1, Mathf.Min(tex.width, tex.height) / 3);
                var e = new Entry { texture = tex, left = third, top = third, right = third, bottom = third, scale = 1f };
                if (m.Groups["a"].Success)
                {
                    int a = int.Parse(m.Groups["a"].Value);
                    e.left = e.right = e.top = e.bottom = a;
                    if (m.Groups["b"].Success) e.top = e.bottom = int.Parse(m.Groups["b"].Value);
                    else if (m.Groups["t"].Success)
                    {
                        e.top = int.Parse(m.Groups["t"].Value);
                        e.right = int.Parse(m.Groups["r"].Value);
                        e.bottom = int.Parse(m.Groups["bo"].Value);
                    }
                }
                if (m.Groups["s"].Success && float.TryParse(m.Groups["s"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float sc) && sc > 0f)
                    e.scale = sc;
                // La découpe ne peut pas dépasser l'image.
                e.left = Mathf.Min(e.left, tex.width / 2); e.right = Mathf.Min(e.right, tex.width / 2);
                e.top = Mathf.Min(e.top, tex.height / 2); e.bottom = Mathf.Min(e.bottom, tex.height / 2);
                entries[key] = e;
            }
        }
    }
}
