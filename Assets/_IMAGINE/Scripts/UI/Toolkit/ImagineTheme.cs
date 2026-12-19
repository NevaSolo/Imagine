using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// LA CHARTE GRAPHIQUE v3 « Bronze et charbon » (maquette docs/pdf : panneaux charbon, cadres de bronze patiné), en code (voir docs/IMAGINE_Charte_graphique.pdf et docs/09_INTERFACE.md).
    ///
    ///   Couleurs  : celles de la charte v1 (thème Nuit) + trois ors « métal » pour les cadres et les reliefs.
    ///   Polices   : Cormorant Garamond (titres, en capitales espacées) et Alegreya Sans (interface),
    ///               rangées dans Assets/_IMAGINE/Resources/UI/Fonts (licence OFL : libres de redistribution).
    ///   Textures  : les dégradés (or, cuir, boutons) et les ombres sont FABRIQUÉS par le code : aucune image à préparer.
    ///               Le jour où le kit d'images arrive (cadres ornés, cuir), il remplacera ces textures.
    /// </summary>
    public static class ImagineTheme
    {
        // ================================================================== Couleurs

        public static readonly Color Fond = Hex("#12100d");
        public static readonly Color Surface = Hex("#1a1713");
        public static readonly Color Relief = Hex("#25201a");
        public static readonly Color Trait = Hex("#3d352b");
        public static readonly Color Encre = Hex("#ebdfc6");
        public static readonly Color EncreDouce = Hex("#a89c86");
        /// <summary>L'or « lumière » : texte important, sélection, focus.</summary>
        public static readonly Color Or = Hex("#e8c27c");
        /// <summary>L'or « métal » des cadres et des liserés.</summary>
        public static readonly Color OrAncien = Hex("#a87f48");
        public static readonly Color OrPale = Hex("#f2ddb0");
        public static readonly Color OrProfond = Hex("#4a3218");
        /// <summary>Texte posé sur un aplat d'or.</summary>
        public static readonly Color OnBlason = Hex("#f8ebcb");
        public static readonly Color VieOk = Hex("#8aff8a");
        public static readonly Color Alerte = Hex("#ff9a6a");
        public static readonly Color Legendaire = Hex("#c58aff");

        public static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        // ================================================================== Espacements (charte : espace-1 à espace-5)

        public const float Espace1 = 4f, Espace2 = 8f, Espace3 = 16f, Espace4 = 32f, Espace5 = 64f;

        // ================================================================== Polices

        private static Font title, titleItalic, text, textMedium, textBold;

        public static Font TitleFont => title != null ? title : title = LoadFont("CormorantGaramond-SemiBold");
        public static Font TitleItalicFont => titleItalic != null ? titleItalic : titleItalic = LoadFont("CormorantGaramond-MediumItalic");
        public static Font TextFont => text != null ? text : text = LoadFont("AlegreyaSans-Regular");
        public static Font TextMediumFont => textMedium != null ? textMedium : textMedium = LoadFont("AlegreyaSans-Medium");
        public static Font TextBoldFont => textBold != null ? textBold : textBold = LoadFont("AlegreyaSans-Bold");

        private static Font LoadFont(string file)
        {
            var font = Resources.Load<Font>("UI/Fonts/" + file);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); // police de secours
            return font;
        }

        /// <summary>Applique une police à un élément (et à ses enfants, par héritage).</summary>
        public static void SetFont(VisualElement element, Font font)
        {
            if (element == null || font == null) return;
            element.style.unityFont = font;
            element.style.unityFontDefinition = FontDefinition.FromFont(font);
        }

        /// <summary>Un titre : Cormorant Garamond, en capitales espacées.</summary>
        public static Label TitleLabel(string text, float size, Color color, float spacing = 3f)
        {
            var label = new Label(text); // casse normale, comme les maquettes (« Création du personnage »)
            SetFont(label, TitleFont);
            label.style.fontSize = size;
            label.style.color = color;
            label.style.letterSpacing = spacing;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.pickingMode = PickingMode.Ignore;
            return label;
        }

        /// <summary>Un texte d'interface : Alegreya Sans.</summary>
        public static Label TextLabel(string text, float size, Color color, Font font = null)
        {
            var label = new Label(text);
            SetFont(label, font != null ? font : TextFont);
            label.style.fontSize = size;
            label.style.color = color;
            label.style.whiteSpace = WhiteSpace.Normal;
            label.pickingMode = PickingMode.Ignore;
            return label;
        }

        /// <summary>Une ombre portée sous le texte (lisible sur un fond peint).</summary>
        public static void TextShadow(VisualElement element, float blur = 6f, float alpha = 0.85f)
        {
            element.style.textShadow = new TextShadow { offset = new Vector2(0f, 2f), blurRadius = blur, color = new Color(0f, 0f, 0f, alpha) };
        }

        // ================================================================== Textures fabriquées

        private static Texture2D gold, goldHover, panel, button, buttonHover, buttonPressed, shadeLeft, shadeBottom, vignette, selected, leather;

        /// <summary>
        /// Le CUIR des panneaux : un grain (bruit de Perlin à deux échelles), plus clair en haut, assombri sur les bords.
        /// Fabriqué une fois au lancement (512 × 512).
        /// </summary>
        public static Texture2D Leather
        {
            get
            {
                if (leather != null) return leather;
                const int size = 512;
                leather = NewTexture(size, size);
                var pixels = new Color[size * size];
                Color top = Hex("#201c18"), bottom = Hex("#0d0b09");
                for (int y = 0; y < size; y++)
                {
                    float v = (y + 0.5f) / size; // 0 = bas de la texture
                    Color baseColor = Color.Lerp(bottom, top, Mathf.SmoothStep(0f, 1f, v));
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size;
                        float grain = Mathf.PerlinNoise(x * 0.045f, y * 0.045f) * 0.55f + Mathf.PerlinNoise(x * 0.21f + 37f, y * 0.21f + 11f) * 0.3f
                                    + Mathf.PerlinNoise(x * 0.9f + 91f, y * 0.9f + 53f) * 0.15f;
                        float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                        float vignetteK = Mathf.Lerp(0.72f, 1f, Mathf.SmoothStep(0f, 0.18f, edge));
                        float k = (0.88f + grain * 0.24f) * vignetteK;
                        pixels[y * size + x] = new Color(baseColor.r * k, baseColor.g * k, baseColor.b * k, 0.94f);
                    }
                }
                leather.SetPixels(pixels);
                leather.Apply();
                return leather;
            }
        }

        /// <summary>L'or massif du bouton principal : reflet clair en haut, or profond en bas.</summary>
        public static Texture2D Gold => gold != null ? gold : gold = Vertical(
            (0f, Hex("#c3955a")), (0.18f, Hex("#9c6f38")), (0.5f, Hex("#7c5428")), (0.82f, Hex("#5a3b1b")), (1f, Hex("#3b2611")));

        public static Texture2D GoldHover => goldHover != null ? goldHover : goldHover = Vertical(
            (0f, Hex("#dcae6c")), (0.2f, Hex("#b4844a")), (0.5f, Hex("#926434")), (0.85f, Hex("#694622")), (1f, Hex("#462d14")));

        /// <summary>Le cuir sombre des panneaux.</summary>
        public static Texture2D Panel => panel != null ? panel : panel = Vertical(
            (0f, Hex("#221e19")), (0.45f, Hex("#181512")), (1f, Hex("#0f0d0b")));

        public static Texture2D Button => button != null ? button : button = Vertical(
            (0f, Hex("#2c2620")), (0.5f, Hex("#1f1b16")), (1f, Hex("#15120f")));

        public static Texture2D ButtonHover => buttonHover != null ? buttonHover : buttonHover = Vertical(
            (0f, Hex("#3e3326")), (0.5f, Hex("#2b231a")), (1f, Hex("#1c1712")));

        public static Texture2D ButtonPressed => buttonPressed != null ? buttonPressed : buttonPressed = Vertical(
            (0f, Hex("#17130f")), (1f, Hex("#2a231b")));

        /// <summary>La ligne sélectionnée d'une liste : un voile d'or qui s'éteint vers la droite.</summary>
        public static Texture2D Selected => selected != null ? selected : selected = Horizontal(
            (0f, WithAlpha(Hex("#c8914a"), 0.42f)), (0.6f, WithAlpha(Hex("#c8914a"), 0.16f)), (1f, WithAlpha(Hex("#c8914a"), 0.03f)));

        /// <summary>Ombre à gauche de l'écran (menu principal posé sur le monde).</summary>
        public static Texture2D ShadeLeft => shadeLeft != null ? shadeLeft : shadeLeft = Horizontal(
            (0f, new Color(0.03f, 0.025f, 0.02f, 0.92f)), (0.45f, new Color(0.03f, 0.025f, 0.02f, 0.6f)), (1f, new Color(0f, 0f, 0f, 0f)));

        /// <summary>Ombre en bas de l'écran.</summary>
        public static Texture2D ShadeBottom => shadeBottom != null ? shadeBottom : shadeBottom = Vertical(
            (0f, new Color(0f, 0f, 0f, 0f)), (0.6f, new Color(0f, 0f, 0f, 0.35f)), (1f, new Color(0.02f, 0.015f, 0.01f, 0.9f)));

        /// <summary>Vignette : les bords de l'écran assombris.</summary>
        public static Texture2D Vignette
        {
            get
            {
                if (vignette != null) return vignette;
                const int size = 128;
                vignette = NewTexture(size, size);
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                        float d = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.45f) / 0.95f);
                        pixels[y * size + x] = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 0.8f, d));
                    }
                vignette.SetPixels(pixels);
                vignette.Apply();
                return vignette;
            }
        }

        /// <summary>Dégradé vertical (0 = haut, 1 = bas).</summary>
        private static Texture2D Vertical(params (float t, Color c)[] stops)
        {
            const int h = 64;
            var tex = NewTexture(1, h);
            for (int y = 0; y < h; y++)
                tex.SetPixel(0, y, Sample(stops, 1f - (y + 0.5f) / h)); // la ligne 0 d'une texture est en bas
            tex.Apply();
            return tex;
        }

        /// <summary>Dégradé horizontal (0 = gauche, 1 = droite).</summary>
        private static Texture2D Horizontal(params (float t, Color c)[] stops)
        {
            const int w = 64;
            var tex = NewTexture(w, 1);
            for (int x = 0; x < w; x++) tex.SetPixel(x, 0, Sample(stops, (x + 0.5f) / w));
            tex.Apply();
            return tex;
        }

        private static Color Sample((float t, Color c)[] stops, float t)
        {
            if (t <= stops[0].t) return stops[0].c;
            for (int i = 1; i < stops.Length; i++)
                if (t <= stops[i].t)
                    return Color.Lerp(stops[i - 1].c, stops[i].c, Mathf.InverseLerp(stops[i - 1].t, stops[i].t, t));
            return stops[stops.Length - 1].c;
        }

        private static Texture2D NewTexture(int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };

        // ================================================================== Images (optionnelles)

        /// <summary>
        /// Une image de Resources/UI/... si elle existe (fond du menu principal, cadres ornés plus tard), sinon null.
        /// Le jeu marche dans tous les cas : sans image, l'interface est dessinée par le code.
        /// </summary>
        public static Texture2D OptionalImage(string path) => Resources.Load<Texture2D>("UI/" + path);

        // ================================================================== Raccourcis de mise en page

        public static void Fill(VisualElement e)
        {
            e.style.position = Position.Absolute;
            e.style.left = 0; e.style.top = 0; e.style.right = 0; e.style.bottom = 0;
        }

        public static void Padding(VisualElement e, float v) => Padding(e, v, v);

        public static void Padding(VisualElement e, float vertical, float horizontal)
        {
            e.style.paddingTop = vertical; e.style.paddingBottom = vertical;
            e.style.paddingLeft = horizontal; e.style.paddingRight = horizontal;
        }

        public static void Border(VisualElement e, float width, Color color)
        {
            e.style.borderTopWidth = width; e.style.borderBottomWidth = width;
            e.style.borderLeftWidth = width; e.style.borderRightWidth = width;
            e.style.borderTopColor = color; e.style.borderBottomColor = color;
            e.style.borderLeftColor = color; e.style.borderRightColor = color;
        }

        public static void Radius(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = r; e.style.borderTopRightRadius = r;
            e.style.borderBottomLeftRadius = r; e.style.borderBottomRightRadius = r;
        }

        public static void Background(VisualElement e, Texture2D texture)
        {
            e.style.backgroundImage = texture != null ? new StyleBackground(texture) : new StyleBackground(StyleKeyword.None);
        }
    }
}
