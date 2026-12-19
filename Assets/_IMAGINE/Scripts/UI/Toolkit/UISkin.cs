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
    ///   images entières (sans découpe) : logo (menu principal), portrait_ring, minimap_ring,
    ///   separator (filet étiré) + separator_gem (losange au centre),
    ///   icônes : icon_hunger, icon_thirst, icon_stamina, icon_coin,
    ///   carte : map_you, map_village, map_dungeon, map_danger (map_monster en réserve),
    ///   map_frame (cadre 9-slice au centre transparent, posé sur la carte du monde), compass (rose des vents),
    ///   construction : build_structure, build_defense, build_decoration, build_special (onglets),
    ///   création du personnage : portrait_frame (+ _hover, _selected) — cadre 9-slice au centre transparent, posé sur les portraits.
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
            if (string.IsNullOrEmpty(key)) return false;
            Load();
            return entries.ContainsKey(key);
        }

        public static bool TryGet(string key, out Entry entry)
        {
            entry = default;
            if (string.IsNullOrEmpty(key)) return false;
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
        /// Pose un cadre du skin (centre transparent : portrait_frame, map_frame) par-dessus l'élément.
        /// Retourne false si l'image manque (l'appelant garde alors son liseré).
        /// </summary>
        public static bool AddFrame(VisualElement host, string key = "portrait_frame")
        {
            if (!Has(key)) return false;
            var frame = new VisualElement { pickingMode = PickingMode.Ignore };
            frame.style.position = Position.Absolute;
            frame.style.left = 0; frame.style.top = 0; frame.style.right = 0; frame.style.bottom = 0;
            Apply(frame, key);
            host.Add(frame);
            return true;
        }

        /// <summary>
        /// Dessine une image du skin en 9-slice dans l'ancienne interface (IMGUI, OnGUI) : bulles, invite, aide, barres.
        /// k : l'échelle des bords (en plus de celle du nom de fichier) ; les bords rétrécissent si le rectangle est trop petit.
        /// </summary>
        public static bool DrawGUI(Rect r, string key, float k = 0.66f, Color? tint = null)
        {
            if (!TryGet(key, out var e)) return false;
            Texture2D t = e.texture;
            float tw = t.width, th = t.height;
            float L = e.left * e.scale * k, R = e.right * e.scale * k, T = e.top * e.scale * k, B = e.bottom * e.scale * k;
            float sx = Mathf.Min(1f, r.width / Mathf.Max(0.01f, L + R)), sy = Mathf.Min(1f, r.height / Mathf.Max(0.01f, T + B));
            L *= sx; R *= sx; T *= sy; B *= sy;
            float[] xs = { r.x, r.x + L, r.xMax - R, r.xMax };
            float[] ys = { r.y, r.y + T, r.yMax - B, r.yMax };
            float[] us = { 0f, e.left / tw, 1f - e.right / tw, 1f };
            float[] fy = { 0f, e.top / th, 1f - e.bottom / th, 1f }; // depuis le haut de l'image
            Color old = GUI.color;
            if (tint.HasValue) GUI.color = tint.Value * old;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    var pos = new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]);
                    if (pos.width <= 0f || pos.height <= 0f) continue;
                    var tc = new Rect(us[i], 1f - fy[j + 1], us[i + 1] - us[i], fy[j + 1] - fy[j]); // coordonnées de texture : origine en bas
                    GUI.DrawTextureWithTexCoords(pos, t, tc);
                }
            GUI.color = old;
            return true;
        }

        /// <summary>Une icône carrée (image entière) de la taille donnée, ou null si le skin ne l'a pas.</summary>
        public static VisualElement Icon(string key, float size)
        {
            if (!Has(key)) return null;
            var v = new VisualElement { pickingMode = PickingMode.Ignore };
            v.style.width = size; v.style.height = size;
            v.style.flexShrink = 0;
            ApplyImage(v, key);
            return v;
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
