using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    // Les briques de l'interface « Or et cuir ». Tout est dessiné par le code (dégradés + traits dorés) :
    // aucun asset à préparer. Chaque brique se manipule à la souris, au clavier (Tab, flèches, Entrée) et à la manette.

    /// <summary>Petits dessins dorés (losanges, traits) partagés par les briques.</summary>
    internal static class Ornament
    {
        public static void Diamond(Painter2D p, Vector2 c, float r, Color fill)
        {
            p.fillColor = fill;
            p.BeginPath();
            p.MoveTo(new Vector2(c.x, c.y - r));
            p.LineTo(new Vector2(c.x + r, c.y));
            p.LineTo(new Vector2(c.x, c.y + r));
            p.LineTo(new Vector2(c.x - r, c.y));
            p.ClosePath();
            p.Fill();
        }

        public static void Line(Painter2D p, Vector2 a, Vector2 b, Color color, float width)
        {
            p.strokeColor = color;
            p.lineWidth = width;
            p.BeginPath();
            p.MoveTo(a);
            p.LineTo(b);
            p.Stroke();
        }

        public static void Rect(Painter2D p, Rect r, Color color, float width)
        {
            p.strokeColor = color;
            p.lineWidth = width;
            p.BeginPath();
            p.MoveTo(new Vector2(r.xMin, r.yMin));
            p.LineTo(new Vector2(r.xMax, r.yMin));
            p.LineTo(new Vector2(r.xMax, r.yMax));
            p.LineTo(new Vector2(r.xMin, r.yMax));
            p.ClosePath();
            p.Stroke();
        }

        /// <summary>
        /// Une ombre portée douce autour d'un rectangle (anneaux de plus en plus transparents), décalée vers le bas :
        /// l'élément semble posé AU-DESSUS du décor.
        /// </summary>
        public static void Shadow(Painter2D p, Rect r, float spread, float strength, float offsetY = 4f)
        {
            for (float i = 1f; i <= spread; i += 2f)
            {
                float t = 1f - i / spread;
                var ring = new Rect(r.x - i, r.y - i + offsetY, r.width + i * 2f, r.height + i * 2f);
                Rect(p, ring, new Color(0f, 0f, 0f, strength * t * t * 0.5f), 2.2f);
            }
        }

        /// <summary>Un biseau : bords haut et gauche éclairés, bas et droite dans l'ombre (ou l'inverse pour un creux).</summary>
        public static void Bevel(Painter2D p, Rect r, Color light, Color dark, float width)
        {
            Line(p, new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin), light, width);
            Line(p, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), light, width);
            Line(p, new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), dark, width);
            Line(p, new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax), dark, width);
        }

        /// <summary>Une ombre intérieure (un creux) : des filets sombres qui s'estompent vers l'intérieur.</summary>
        public static void InnerShadow(Painter2D p, Rect r, int depth, float strength)
        {
            for (int i = 0; i < depth; i++)
            {
                float t = 1f - i / (float)depth;
                var inset = new Rect(r.x + i, r.y + i, r.width - i * 2f, r.height - i * 2f);
                Line(p, new Vector2(inset.xMin, inset.yMin), new Vector2(inset.xMax, inset.yMin), new Color(0f, 0f, 0f, strength * t), 1f);
                Line(p, new Vector2(inset.xMin, inset.yMin), new Vector2(inset.xMin, inset.yMax), new Color(0f, 0f, 0f, strength * t * 0.7f), 1f);
            }
        }

        /// <summary>Un coin ciselé : équerre d'or en relief, losange et petite perle.</summary>
        public static void Corner(Painter2D p, Vector2 c, float sx, float sy, float length)
        {
            Line(p, c + new Vector2(0f, sy * length), c, ImagineTheme.OrProfond, 5f);
            Line(p, c, c + new Vector2(sx * length, 0f), ImagineTheme.OrProfond, 5f);
            Line(p, c + new Vector2(0f, sy * length), c, ImagineTheme.OrAncien, 3f);
            Line(p, c, c + new Vector2(sx * length, 0f), ImagineTheme.OrAncien, 3f);
            Line(p, c + new Vector2(-sx * 0.6f, sy * (length - 2f)), c + new Vector2(-sx * 0.6f, -sy * 0.6f), ImagineTheme.WithAlpha(ImagineTheme.OrPale, 0.8f), 1f);
            Line(p, c + new Vector2(-sx * 0.6f, -sy * 0.6f), c + new Vector2(sx * (length - 2f), -sy * 0.6f), ImagineTheme.WithAlpha(ImagineTheme.OrPale, 0.8f), 1f);
            Diamond(p, c, 9f, ImagineTheme.OrProfond);
            Diamond(p, c, 6.5f, ImagineTheme.Or);
            Diamond(p, c + new Vector2(-1.5f, -1.5f), 2.5f, ImagineTheme.OrPale);
            p.fillColor = ImagineTheme.OrAncien;
            p.BeginPath();
            p.Arc(c + new Vector2(sx * (length + 6f), 0f), 2.5f, Angle.Degrees(0f), Angle.Degrees(360f));
            p.Fill();
            p.BeginPath();
            p.Arc(c + new Vector2(0f, sy * (length + 6f)), 2.5f, Angle.Degrees(0f), Angle.Degrees(360f));
            p.Fill();
        }

        /// <summary>Redessine l'élément quand sa taille change (les ornements suivent).</summary>
        public static void RepaintOnResize(VisualElement e) => e.RegisterCallback<GeometryChangedEvent>(_ => e.MarkDirtyRepaint());
    }

    // ====================================================================== Panneau orné

    /// <summary>
    /// Un panneau de cuir sombre, cerclé d'un double liseré d'or, avec un losange à chaque coin.
    /// Mettre le contenu dans <see cref="Content"/>.
    /// </summary>
    public class OrnatePanel : VisualElement
    {
        public VisualElement Content { get; }

        private readonly bool skinned;

        public OrnatePanel()
        {
            // Une image « panel » dans le skin remplace le cuir et le cadre dessinés.
            skinned = UISkin.Apply(this, "panel");
            if (!skinned) ImagineTheme.Background(this, ImagineTheme.Leather);
            ImagineTheme.Padding(this, 28f, 34f);
            style.flexDirection = FlexDirection.Column;
            // Une ombre douce autour : un cadre noir translucide, juste derrière.
            Content = new VisualElement { name = "contenu" };
            Content.style.flexGrow = 1;
            Add(Content);
            generateVisualContent += Draw;
            Ornament.RepaintOnResize(this);
        }

        private void Draw(MeshGenerationContext mgc)
        {
            float w = resolvedStyle.width, h = resolvedStyle.height;
            if (skinned || float.IsNaN(w) || w < 20f) return;
            var p = mgc.painter2D;
            p.lineJoin = LineJoin.Miter;
            var outer = new Rect(0f, 0f, w, h);

            // Posé au-dessus du monde : une ombre portée.
            Ornament.Shadow(p, outer, 26f, 0.85f, 8f);
            // Ombre intérieure : le cuir est enchâssé dans le cadre.
            Ornament.InnerShadow(p, new Rect(6f, 6f, w - 12f, h - 12f), 10, 0.28f);
            // Le cadre de métal : bord sombre, bande d'or, biseau (lumière en haut à gauche), filet intérieur.
            Ornament.Rect(p, new Rect(0.75f, 0.75f, w - 1.5f, h - 1.5f), new Color(0.04f, 0.03f, 0.02f, 1f), 1.5f);
            Ornament.Rect(p, new Rect(3.5f, 3.5f, w - 7f, h - 7f), ImagineTheme.OrProfond, 5f);
            Ornament.Rect(p, new Rect(3.5f, 3.5f, w - 7f, h - 7f), ImagineTheme.OrAncien, 2.5f);
            Ornament.Bevel(p, new Rect(1.8f, 1.8f, w - 3.6f, h - 3.6f), ImagineTheme.WithAlpha(ImagineTheme.OrPale, 0.75f), ImagineTheme.WithAlpha(ImagineTheme.OrProfond, 0.9f), 1f);
            Ornament.Bevel(p, new Rect(6.3f, 6.3f, w - 12.6f, h - 12.6f), new Color(0f, 0f, 0f, 0.6f), ImagineTheme.WithAlpha(ImagineTheme.OrPale, 0.35f), 1f);
            Ornament.Rect(p, new Rect(11f, 11f, w - 22f, h - 22f), ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.28f), 1f);
            // Les coins ciselés.
            float len = Mathf.Min(46f, Mathf.Min(w, h) * 0.16f);
            Ornament.Corner(p, new Vector2(4f, 4f), 1f, 1f, len);
            Ornament.Corner(p, new Vector2(w - 4f, 4f), -1f, 1f, len);
            Ornament.Corner(p, new Vector2(4f, h - 4f), 1f, -1f, len);
            Ornament.Corner(p, new Vector2(w - 4f, h - 4f), -1f, -1f, len);
            // Un fleuron au milieu du bas.
            Ornament.Diamond(p, new Vector2(w * 0.5f, h - 4f), 8f, ImagineTheme.OrProfond);
            Ornament.Diamond(p, new Vector2(w * 0.5f, h - 4f), 5.5f, ImagineTheme.Or);
            Ornament.Line(p, new Vector2(w * 0.5f - 34f, h - 4f), new Vector2(w * 0.5f - 12f, h - 4f), ImagineTheme.OrPale, 1.5f);
            Ornament.Line(p, new Vector2(w * 0.5f + 12f, h - 4f), new Vector2(w * 0.5f + 34f, h - 4f), ImagineTheme.OrPale, 1.5f);
        }
    }

    // ====================================================================== Cartouche de titre

    /// <summary>Le cartouche doré des titres (« Options », « Menu pause ») : un bandeau à pointes, losanges aux bouts.</summary>
    public class TitleBanner : VisualElement
    {
        private readonly bool skinned;

        public TitleBanner(string text, float fontSize = 26f)
        {
            style.alignSelf = Align.Center;
            style.flexDirection = FlexDirection.Row;
            style.justifyContent = Justify.Center;
            ImagineTheme.Padding(this, 9f, 50f);
            style.marginBottom = ImagineTheme.Espace3;
            style.marginLeft = 80f;   // la place des ailes, de chaque côté
            style.marginRight = 80f;
            var label = ImagineTheme.TitleLabel(text, fontSize, ImagineTheme.OrPale, 4f);
            ImagineTheme.TextShadow(label, 4f, 0.7f);
            Add(label);
            skinned = UISkin.Apply(this, "banner");
            generateVisualContent += Draw;
            Ornament.RepaintOnResize(this);
        }

        private void Draw(MeshGenerationContext mgc)
        {
            float w = resolvedStyle.width, h = resolvedStyle.height;
            if (skinned || float.IsNaN(w) || w < 20f) return;
            var p = mgc.painter2D;
            p.lineJoin = LineJoin.Miter;
            float tip = h * 0.5f, mid = h * 0.5f;

            // Les ailes : un filet d'or qui part de chaque pointe, perles et losanges.
            foreach (float side in new[] { -1f, 1f })
            {
                float x0 = side < 0f ? 0f : w;
                Ornament.Line(p, new Vector2(x0 + side * 4f, mid), new Vector2(x0 + side * 74f, mid), ImagineTheme.OrProfond, 3f);
                Ornament.Line(p, new Vector2(x0 + side * 4f, mid - 0.5f), new Vector2(x0 + side * 74f, mid - 0.5f), ImagineTheme.OrAncien, 1.5f);
                Ornament.Diamond(p, new Vector2(x0 + side * 40f, mid), 5f, ImagineTheme.Or);
                Ornament.Diamond(p, new Vector2(x0 + side * 76f, mid), 3f, ImagineTheme.OrAncien);
            }

            // Le bandeau, posé en relief.
            Vector2[] shape =
            {
                new Vector2(0f, mid), new Vector2(tip, 0f), new Vector2(w - tip, 0f),
                new Vector2(w, mid), new Vector2(w - tip, h), new Vector2(tip, h),
            };
            Polygon(p, shape, new Vector2(0f, 5f), new Color(0f, 0f, 0f, 0.55f)); // ombre portée
            Polygon(p, shape, Vector2.zero, ImagineTheme.Relief);
            // Reflet : la moitié haute, plus claire.
            p.fillColor = ImagineTheme.WithAlpha(ImagineTheme.OrPale, 0.07f);
            p.BeginPath();
            p.MoveTo(new Vector2(tip * 0.5f, mid * 0.5f));
            p.LineTo(new Vector2(tip, 2f));
            p.LineTo(new Vector2(w - tip, 2f));
            p.LineTo(new Vector2(w - tip * 0.5f, mid * 0.5f));
            p.LineTo(new Vector2(w - tip * 0.5f, mid));
            p.LineTo(new Vector2(tip * 0.5f, mid));
            p.ClosePath();
            p.Fill();
            // Le cadre de métal (sombre, or, reflet).
            Outline(p, shape, ImagineTheme.OrProfond, 4.5f);
            Outline(p, shape, ImagineTheme.OrAncien, 2f);
            Ornament.Line(p, new Vector2(tip + 1f, 1f), new Vector2(w - tip - 1f, 1f), ImagineTheme.WithAlpha(ImagineTheme.OrPale, 0.85f), 1f);
            Ornament.Line(p, new Vector2(tip + 6f, 6f), new Vector2(w - tip - 6f, 6f), ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.4f), 1f);
            Ornament.Line(p, new Vector2(tip + 6f, h - 6f), new Vector2(w - tip - 6f, h - 6f), ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.4f), 1f);
            Ornament.Diamond(p, new Vector2(tip * 0.72f, mid), 5f, ImagineTheme.OrProfond);
            Ornament.Diamond(p, new Vector2(tip * 0.72f, mid), 3.5f, ImagineTheme.Or);
            Ornament.Diamond(p, new Vector2(w - tip * 0.72f, mid), 5f, ImagineTheme.OrProfond);
            Ornament.Diamond(p, new Vector2(w - tip * 0.72f, mid), 3.5f, ImagineTheme.Or);
        }

        private static void Polygon(Painter2D p, Vector2[] pts, Vector2 offset, Color fill)
        {
            p.fillColor = fill;
            p.BeginPath();
            p.MoveTo(pts[0] + offset);
            for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i] + offset);
            p.ClosePath();
            p.Fill();
        }

        private static void Outline(Painter2D p, Vector2[] pts, Color color, float width)
        {
            p.strokeColor = color;
            p.lineWidth = width;
            p.BeginPath();
            p.MoveTo(pts[0]);
            for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
            p.ClosePath();
            p.Stroke();
        }
    }

    // ====================================================================== Séparateur

    /// <summary>Un filet doré avec un losange au milieu (sous le logo, entre deux blocs).</summary>
    public class OrnamentLine : VisualElement
    {
        private readonly float diamond;

        public OrnamentLine(float width = 420f, float diamondSize = 7f)
        {
            diamond = diamondSize;
            style.width = width;
            style.height = diamondSize * 2f + 4f;
            style.alignSelf = Align.Center;
            pickingMode = PickingMode.Ignore;
            // Le skin : le filet « separator » étiré sur toute la largeur, le losange « separator_gem » au centre.
            skinned = UISkin.ApplyImage(this, "separator");
            if (skinned)
            {
                style.backgroundSize = new BackgroundSize(Length.Percent(100f), Length.Percent(100f));
                float g = Mathf.Max(11f, diamondSize * 2.4f);
                style.height = Mathf.Max(diamondSize * 2f + 4f, g);
                var gem = UISkin.Icon("separator_gem", g);
                if (gem != null)
                {
                    gem.style.position = Position.Absolute;
                    gem.style.left = Length.Percent(50f);
                    gem.style.top = Length.Percent(50f);
                    gem.style.translate = new Translate(Length.Percent(-50f), Length.Percent(-50f));
                    Add(gem);
                }
            }
            generateVisualContent += Draw;
            Ornament.RepaintOnResize(this);
        }

        private readonly bool skinned;

        private void Draw(MeshGenerationContext mgc)
        {
            float w = resolvedStyle.width, h = resolvedStyle.height;
            if (skinned || float.IsNaN(w)) return;
            var p = mgc.painter2D;
            float y = h * 0.5f;
            Ornament.Line(p, new Vector2(0f, y), new Vector2(w * 0.5f - diamond - 4f, y), ImagineTheme.OrAncien, 1.2f);
            Ornament.Line(p, new Vector2(w * 0.5f + diamond + 4f, y), new Vector2(w, y), ImagineTheme.OrAncien, 1.2f);
            Ornament.Diamond(p, new Vector2(w * 0.5f, y), diamond, ImagineTheme.OrProfond);
            Ornament.Diamond(p, new Vector2(w * 0.5f, y), diamond * 0.62f, ImagineTheme.Or);
            Ornament.Diamond(p, new Vector2(2f, y), 2.5f, ImagineTheme.OrAncien);
            Ornament.Diamond(p, new Vector2(w - 2f, y), 2.5f, ImagineTheme.OrAncien);
        }
    }

    // ====================================================================== Bouton

    /// <summary>
    /// Le bouton de la charte. Principal : or massif, texte sombre, losanges de chaque côté (« Jouer »).
    /// Secondaire : cuir sombre et liseré d'or (« Options »). Survol et focus (clavier, manette) l'éclairent.
    /// </summary>
    public class ImagineButton : VisualElement
    {
        public enum Kind { Primary, Secondary }

        private readonly Label label;
        private readonly Kind kind;
        private Action onClick;
        private bool hover, focused, pressed;

        public string Text
        {
            get => label.text;
            set => label.text = value;
        }

        public ImagineButton(string text, Action onClick, Kind kind = Kind.Secondary, float height = 50f, float fontSize = 22f)
        {
            this.kind = kind;
            this.onClick = onClick;
            focusable = true;
            tabIndex = 0;
            style.height = height;
            style.minWidth = 160f;
            style.justifyContent = Justify.Center;
            style.alignItems = Align.Center;
            style.marginBottom = 10f;
            ImagineTheme.Padding(this, 0f, 34f);
            ImagineTheme.Radius(this, 3f);

            label = ImagineTheme.TextLabel(text, fontSize, ImagineTheme.Encre, ImagineTheme.TextMediumFont);
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            if (kind == Kind.Primary)
            {
                ImagineTheme.SetFont(label, ImagineTheme.TitleFont);
                label.style.fontSize = fontSize + 4f;
                label.style.letterSpacing = 1.5f;
                // Texte gravé dans l'or : un reflet clair juste en dessous.
                // Texte crème sur la plaque de bronze, légèrement ombré ; un contour fin épaissit la Cormorant.
                label.style.textShadow = new TextShadow { offset = new Vector2(0f, 1.5f), blurRadius = 2f, color = new Color(0f, 0f, 0f, 0.7f) };
                label.style.unityTextOutlineWidth = 0.08f;
                label.style.unityTextOutlineColor = ImagineTheme.OnBlason;
                label.style.letterSpacing = 0.5f;
            }
            else ImagineTheme.TextShadow(label, 2f, 0.8f);
            Add(label);

            this.AddManipulator(new Clickable(Fire));
            RegisterCallback<PointerEnterEvent>(_ => { hover = true; Refresh(); });
            RegisterCallback<PointerLeaveEvent>(_ => { hover = false; pressed = false; Refresh(); });
            RegisterCallback<PointerDownEvent>(_ => { pressed = true; Refresh(); }, TrickleDown.TrickleDown);
            RegisterCallback<PointerUpEvent>(_ => { pressed = false; Refresh(); }, TrickleDown.TrickleDown);
            RegisterCallback<FocusInEvent>(_ => { focused = true; Refresh(); });
            RegisterCallback<FocusOutEvent>(_ => { focused = false; Refresh(); });
            RegisterCallback<NavigationSubmitEvent>(_ => Fire());
            generateVisualContent += Draw;
            Ornament.RepaintOnResize(this);
            Refresh();
        }

        public void SetAction(Action action) => onClick = action;

        /// <summary>Active ou grise le bouton (un bouton grisé ne répond plus).</summary>
        public void SetAvailable(bool available)
        {
            SetEnabled(available);
            focusable = available;
            style.opacity = available ? 1f : 0.4f;
        }

        private void Fire()
        {
            if (!enabledInHierarchy) return;
            onClick?.Invoke();
        }

        private bool skinned;

        private void Refresh()
        {
            bool lit = hover || focused;
            // Le skin : button[_primary][_hover|_pressed] ; une variante absente reprend l'image de base.
            string baseKey = kind == Kind.Primary ? "button_primary" : "button";
            string key = baseKey + (pressed ? "_pressed" : lit ? "_hover" : "");
            skinned = UISkin.Apply(this, key, pressed && UISkin.Has(baseKey + "_hover") ? baseKey + "_hover" : baseKey);
            if (skinned)
            {
                label.style.color = kind == Kind.Primary ? ImagineTheme.OnBlason : lit ? ImagineTheme.Or : ImagineTheme.Encre;
            }
            else if (kind == Kind.Primary)
            {
                ImagineTheme.Background(this, pressed ? ImagineTheme.Gold : lit ? ImagineTheme.GoldHover : ImagineTheme.Gold);
                label.style.color = ImagineTheme.OnBlason;
            }
            else
            {
                ImagineTheme.Background(this, pressed ? ImagineTheme.ButtonPressed : lit ? ImagineTheme.ButtonHover : ImagineTheme.Button);
                label.style.color = lit ? ImagineTheme.Or : ImagineTheme.Encre;
            }
            style.scale = new Scale(pressed ? new Vector3(0.98f, 0.98f, 1f) : Vector3.one);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext mgc)
        {
            float w = resolvedStyle.width, h = resolvedStyle.height;
            if (float.IsNaN(w) || w < 10f) return;
            var p = mgc.painter2D;
            bool lit = hover || focused;
            var all = new Rect(0f, 0f, w, h);
            if (skinned)
            {
                // Habillé par une image : seul le contour de focus (clavier, manette) reste dessiné.
                if (focused) Ornament.Rect(p, new Rect(-3f, -3f, w + 6f, h + 6f), ImagineTheme.Or, 2f);
                return;
            }
            if (!pressed) Ornament.Shadow(p, all, 10f, 0.75f, 3f); // le bouton dépasse ; enfoncé, il touche le fond
            if (kind == Kind.Primary)
            {
                // Lingot d'or : bord sombre, biseau (reflet en haut, ombre en bas), filet intérieur, losanges.
                Ornament.Rect(p, new Rect(0.75f, 0.75f, w - 1.5f, h - 1.5f), new Color(0.25f, 0.16f, 0.03f, 1f), 1.5f);
                Ornament.Rect(p, new Rect(2.5f, 2.5f, w - 5f, h - 5f), ImagineTheme.OrProfond, 1.5f);
                Ornament.Bevel(p, new Rect(3.5f, 3.5f, w - 7f, h - 7f), new Color(1f, 1f, 0.92f, pressed ? 0.2f : 0.75f), new Color(0.35f, 0.22f, 0.04f, 0.8f), 1.2f);
                Ornament.Rect(p, new Rect(6f, 6f, w - 12f, h - 12f), new Color(0.5f, 0.33f, 0.06f, 0.35f), 1f);
                foreach (float x in new[] { 18f, w - 18f })
                {
                    Ornament.Diamond(p, new Vector2(x, h * 0.5f + 1f), 5f, new Color(1f, 0.97f, 0.8f, 0.6f)); // reflet sous le losange gravé
                    Ornament.Diamond(p, new Vector2(x, h * 0.5f), 5f, ImagineTheme.OnBlason);
                }
            }
            else
            {
                // Cuir encadré : bord noir, liseré d'or, biseau léger.
                Ornament.Rect(p, new Rect(0.5f, 0.5f, w - 1f, h - 1f), new Color(0.03f, 0.02f, 0.02f, 1f), 1f);
                Ornament.Rect(p, new Rect(2f, 2f, w - 4f, h - 4f), lit ? ImagineTheme.Or : ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.75f), lit ? 1.6f : 1.1f);
                Ornament.Bevel(p, new Rect(3.5f, 3.5f, w - 7f, h - 7f), new Color(1f, 0.95f, 0.8f, pressed ? 0.03f : 0.12f), new Color(0f, 0f, 0f, 0.5f), 1f);
                if (lit)
                {
                    Ornament.Diamond(p, new Vector2(14f, h * 0.5f), 4f, ImagineTheme.OrProfond);
                    Ornament.Diamond(p, new Vector2(14f, h * 0.5f), 2.8f, ImagineTheme.Or);
                    Ornament.Diamond(p, new Vector2(w - 14f, h * 0.5f), 4f, ImagineTheme.OrProfond);
                    Ornament.Diamond(p, new Vector2(w - 14f, h * 0.5f), 2.8f, ImagineTheme.Or);
                }
            }
            // Le focus (clavier, manette) : un contour plein d'or, comme le veut la charte.
            if (focused) Ornament.Rect(p, new Rect(-3f, -3f, w + 6f, h + 6f), ImagineTheme.Or, 2f);
        }
    }

    // ====================================================================== Lignes de réglages

    /// <summary>Le socle d'une ligne de réglage : libellé à gauche, contrôle à droite, éclairée au survol et au focus.</summary>
    public abstract class SettingRow : VisualElement
    {
        protected readonly Label nameLabel;
        protected readonly VisualElement control;
        private bool hover, focused;

        protected SettingRow(string name)
        {
            focusable = true;
            tabIndex = 0;
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.height = 46f;
            ImagineTheme.Padding(this, 0f, 14f);
            style.borderBottomWidth = 1f;
            style.borderBottomColor = ImagineTheme.WithAlpha(ImagineTheme.Trait, 0.6f);

            nameLabel = ImagineTheme.TextLabel(name, 19f, ImagineTheme.Encre);
            nameLabel.style.flexGrow = 1;
            Add(nameLabel);
            control = new VisualElement();
            control.style.flexDirection = FlexDirection.Row;
            control.style.alignItems = Align.Center;
            Add(control);

            RegisterCallback<PointerEnterEvent>(_ => { hover = true; Refresh(); });
            RegisterCallback<PointerLeaveEvent>(_ => { hover = false; Refresh(); });
            RegisterCallback<FocusInEvent>(_ => { focused = true; Refresh(); });
            RegisterCallback<FocusOutEvent>(_ => { focused = false; Refresh(); });
            RegisterCallback<NavigationMoveEvent>(OnMove);
            RegisterCallback<NavigationSubmitEvent>(_ => Submit());
        }

        private void OnMove(NavigationMoveEvent e)
        {
            if (e.direction == NavigationMoveEvent.Direction.Left) { Step(-1); e.StopPropagation(); }
            else if (e.direction == NavigationMoveEvent.Direction.Right) { Step(1); e.StopPropagation(); }
        }

        /// <summary>Flèches gauche / droite (clavier, manette).</summary>
        protected virtual void Step(int direction) { }
        protected virtual void Submit() { }

        private void Refresh()
        {
            bool lit = hover || focused;
            // Le skin : la ligne éclairée de la maquette ; ApplyBox retire les bordures, on remet le filet du bas ensuite.
            if (lit && UISkin.ApplyBox(this, "row_hover")) { }
            else
            {
                UISkin.Clear(this);
                ImagineTheme.Background(this, lit ? ImagineTheme.Selected : null);
                style.borderBottomWidth = 1f;
                style.borderBottomColor = ImagineTheme.WithAlpha(ImagineTheme.Trait, 0.6f);
            }
            nameLabel.style.color = focused ? ImagineTheme.Or : ImagineTheme.Encre;
        }

        /// <summary>Une petite flèche cliquable ‹ ou ›.</summary>
        protected VisualElement Arrow(bool right, Action action)
        {
            var arrow = ImagineTheme.TextLabel(right ? "›" : "‹", 30f, ImagineTheme.OrAncien, ImagineTheme.TitleFont);
            arrow.pickingMode = PickingMode.Position;
            arrow.style.width = 30f;
            arrow.style.unityTextAlign = TextAnchor.MiddleCenter;
            arrow.AddManipulator(new Clickable(action));
            arrow.RegisterCallback<PointerEnterEvent>(_ => arrow.style.color = ImagineTheme.Or);
            arrow.RegisterCallback<PointerLeaveEvent>(_ => arrow.style.color = ImagineTheme.OrAncien);
            return arrow;
        }
    }

    /// <summary>« Qualité graphique  ‹ Élevée › » : un choix parmi plusieurs valeurs.</summary>
    public class OptionSelector : SettingRow
    {
        private readonly IList<string> options;
        private readonly Action<int> onChange;
        private readonly Func<int, Color> swatchOf;
        private readonly Label valueLabel;
        private readonly VisualElement swatch;
        public int Index { get; private set; }

        /// <summary>swatchOf : la couleur de chaque valeur (peau, cheveux, tenue...) — une pastille s'affiche. Null = pas de pastille.</summary>
        public OptionSelector(string name, IList<string> options, int index, Action<int> onChange, Func<int, Color> swatchOf = null) : base(name)
        {
            this.options = options;
            this.onChange = onChange;
            this.swatchOf = swatchOf;
            Index = Mathf.Clamp(index, 0, Mathf.Max(0, options.Count - 1));
            valueLabel = ImagineTheme.TextLabel("", 19f, ImagineTheme.OrPale, ImagineTheme.TextMediumFont);
            valueLabel.style.width = 220f;
            valueLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            control.Add(Arrow(false, () => Step(-1)));
            if (swatchOf != null)
            {
                // Une pastille de couleur, sertie d'or.
                swatch = new VisualElement { pickingMode = PickingMode.Ignore };
                swatch.style.width = 24f;
                swatch.style.height = 24f;
                swatch.style.marginLeft = 6f;
                ImagineTheme.Radius(swatch, 12f);
                ImagineTheme.Border(swatch, 2f, ImagineTheme.OrAncien);
                control.Add(swatch);
                valueLabel.style.width = 190f;
            }
            control.Add(valueLabel);
            control.Add(Arrow(true, () => Step(1)));
            UpdateLabel();
        }

        public void SetIndex(int index, bool notify)
        {
            if (options.Count == 0) return;
            Index = (index % options.Count + options.Count) % options.Count;
            UpdateLabel();
            if (notify) onChange?.Invoke(Index);
        }

        protected override void Step(int direction) => SetIndex(Index + direction, true);
        protected override void Submit() => Step(1);

        private void UpdateLabel()
        {
            valueLabel.text = options.Count > 0 ? options[Index] : "—";
            if (swatch != null && options.Count > 0)
            {
                Color c = swatchOf(Index);
                c.a = 1f;
                swatch.style.backgroundColor = c;
            }
        }
    }

    /// <summary>« Luminosité  ━━━◆━━  50 % » : un curseur.</summary>
    public class ImagineSlider : SettingRow
    {
        private readonly float min, max, step;
        private readonly Func<float, string> format;
        private readonly Action<float> onChange;
        private readonly VisualElement track, fill, knob;
        private readonly Label valueLabel;
        private bool dragging;
        private float knobHalf = 7f;
        public float Value { get; private set; }

        public ImagineSlider(string name, float min, float max, float value, float step, Func<float, string> format, Action<float> onChange) : base(name)
        {
            this.min = min;
            this.max = max;
            this.step = step;
            this.format = format;
            this.onChange = onChange;

            var hit = new VisualElement(); // zone cliquable plus haute que la piste
            hit.style.width = 240f;
            hit.style.height = 30f;
            hit.style.justifyContent = Justify.Center;
            track = new VisualElement();
            track.style.height = 6f;
            track.style.backgroundColor = ImagineTheme.Trait;
            ImagineTheme.Radius(track, 3f);
            fill = new VisualElement();
            fill.style.position = Position.Absolute;
            fill.style.left = 0; fill.style.top = 0; fill.style.bottom = 0;
            ImagineTheme.Background(fill, ImagineTheme.Gold);
            ImagineTheme.Radius(fill, 3f);
            knob = new VisualElement();
            knob.style.position = Position.Absolute;
            knob.style.width = 14f;
            knob.style.height = 14f;
            knob.style.top = -4f;
            knob.style.rotate = new Rotate(new Angle(45f, AngleUnit.Degree));
            ImagineTheme.Background(knob, ImagineTheme.GoldHover);
            ImagineTheme.Border(knob, 1.5f, ImagineTheme.OrProfond);
            // Le skin : piste en creux, remplissage au reflet doré des jauges, losange du séparateur en guise de curseur.
            if (UISkin.Has("inset"))
            {
                track.style.height = 10f;
                UISkin.ApplyBox(track, "inset");
                track.style.unitySliceScale = 0.15f;
                ImagineTheme.Radius(track, 0f);
            }
            if (UISkin.ApplyImage(fill, "gauge_fill"))
            {
                fill.style.backgroundSize = new BackgroundSize(Length.Percent(100f), Length.Percent(100f));
                fill.style.unityBackgroundImageTintColor = new Color(1f, 0.78f, 0.4f);
                fill.style.backgroundColor = new Color(0.55f, 0.36f, 0.12f);
                fill.style.top = 2f; fill.style.bottom = 2f; fill.style.left = 2f;
                ImagineTheme.Radius(fill, 0f);
            }
            if (UISkin.Has("separator_gem"))
            {
                knob.style.rotate = StyleKeyword.Null;
                knob.style.width = 22f; knob.style.height = 22f;
                knob.style.top = -6f;
                ImagineTheme.Border(knob, 0f, Color.clear);
                UISkin.ApplyImage(knob, "separator_gem");
                knobHalf = 11f;
            }
            track.Add(fill);
            track.Add(knob);
            hit.Add(track);
            control.Add(hit);

            valueLabel = ImagineTheme.TextLabel("", 18f, ImagineTheme.OrPale, ImagineTheme.TextMediumFont);
            valueLabel.style.width = 78f;
            valueLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            control.Add(valueLabel);

            // La position du pointeur, ramenée dans la zone cliquable (l'événement peut viser la piste ou le losange).
            hit.RegisterCallback<PointerDownEvent>(e => { dragging = true; hit.CapturePointer(e.pointerId); FromPointer(hit, hit.WorldToLocal(e.position).x); });
            hit.RegisterCallback<PointerMoveEvent>(e => { if (dragging) FromPointer(hit, hit.WorldToLocal(e.position).x); });
            hit.RegisterCallback<PointerUpEvent>(e => { dragging = false; hit.ReleasePointer(e.pointerId); });
            track.RegisterCallback<GeometryChangedEvent>(_ => Layout());

            SetValue(value, false);
        }

        private void FromPointer(VisualElement hit, float x)
        {
            float w = hit.resolvedStyle.width;
            if (w <= 0f || float.IsNaN(w)) return;
            SetValue(Mathf.Lerp(min, max, Mathf.Clamp01(x / w)), true);
        }

        public void SetValue(float value, bool notify)
        {
            value = Mathf.Clamp(value, min, max);
            if (step > 0f) value = min + Mathf.Round((value - min) / step) * step;
            Value = value;
            valueLabel.text = format != null ? format(value) : value.ToString("0");
            Layout();
            if (notify) onChange?.Invoke(value);
        }

        private void Layout()
        {
            float t = Mathf.InverseLerp(min, max, Value);
            fill.style.width = Length.Percent(t * 100f);
            knob.style.left = Length.Percent(t * 100f);
            knob.style.marginLeft = -knobHalf;
        }

        protected override void Step(int direction) => SetValue(Value + direction * (step > 0f ? step : (max - min) / 20f), true);
    }

    /// <summary>« Synchronisation verticale  [◆] » : une case à cocher.</summary>
    public class ImagineToggle : SettingRow
    {
        private readonly Action<bool> onChange;
        private readonly VisualElement box, mark;
        public bool Value { get; private set; }

        public ImagineToggle(string name, bool value, Action<bool> onChange) : base(name)
        {
            this.onChange = onChange;
            box = new VisualElement();
            box.style.width = 24f;
            box.style.height = 24f;
            box.style.marginRight = 98f; // aligné avec les valeurs des autres lignes
            box.style.alignItems = Align.Center;
            box.style.justifyContent = Justify.Center;
            box.style.backgroundColor = ImagineTheme.Fond;
            ImagineTheme.Border(box, 1.5f, ImagineTheme.OrAncien);
            mark = new VisualElement();
            mark.style.width = 11f;
            mark.style.height = 11f;
            mark.style.rotate = new Rotate(new Angle(45f, AngleUnit.Degree));
            ImagineTheme.Background(mark, ImagineTheme.GoldHover);
            // Le skin : une case d'inventaire en miniature, le losange doré comme coche.
            if (UISkin.Has("slot"))
            {
                box.style.width = 30f; box.style.height = 30f;
                box.style.marginRight = 95f;
                UISkin.ApplyBox(box, "slot");
                box.style.unitySliceScale = 0.35f;
            }
            if (UISkin.ApplyImage(mark, "separator_gem"))
            {
                mark.style.rotate = StyleKeyword.Null;
                mark.style.width = 18f; mark.style.height = 18f;
            }
            box.Add(mark);
            control.Add(box);
            this.AddManipulator(new Clickable(() => SetValue(!Value, true)));
            SetValue(value, false);
        }

        public void SetValue(bool value, bool notify)
        {
            Value = value;
            mark.style.visibility = value ? Visibility.Visible : Visibility.Hidden;
            if (notify) onChange?.Invoke(value);
        }

        protected override void Submit() => SetValue(!Value, true);
        protected override void Step(int direction) => SetValue(direction > 0, true);
    }

    /// <summary>Une ligne d'information (touches de commande) : libellé à gauche, valeur dorée à droite.</summary>
    public class InfoRow : VisualElement
    {
        public InfoRow(string name, string value)
        {
            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.height = 38f;
            ImagineTheme.Padding(this, 0f, 14f);
            style.borderBottomWidth = 1f;
            style.borderBottomColor = ImagineTheme.WithAlpha(ImagineTheme.Trait, 0.6f);
            var n = ImagineTheme.TextLabel(name, 18f, ImagineTheme.Encre);
            n.style.flexGrow = 1;
            Add(n);
            var v = ImagineTheme.TextLabel(value, 18f, ImagineTheme.OrPale, ImagineTheme.TextMediumFont);
            v.style.unityTextAlign = TextAnchor.MiddleRight;
            Add(v);
        }
    }

    // ====================================================================== Onglets (colonne de gauche)

    /// <summary>Les onglets verticaux (Graphismes, Audio...) : l'onglet actif est en or massif.</summary>
    public class VerticalTabs : VisualElement
    {
        private readonly List<VisualElement> tabs = new List<VisualElement>();
        private readonly List<Label> labels = new List<Label>();
        private readonly Action<int> onSelect;
        public int Selected { get; private set; } = -1;

        /// <param name="selectOnFocus">true : l'onglet s'ouvre dès qu'il reçoit le focus (flèches) ;
        /// false : seulement au clic ou avec Entrée (écrans des métiers : le focus qui passe ne change pas le contenu).</param>
        public VerticalTabs(IList<string> names, Action<int> onSelect, bool selectOnFocus = true)
        {
            this.onSelect = onSelect;
            style.width = 240f;
            style.marginRight = ImagineTheme.Espace4;
            for (int i = 0; i < names.Count; i++)
            {
                int index = i;
                var tab = new VisualElement { focusable = true, tabIndex = 0 };
                tab.style.height = 46f;
                tab.style.justifyContent = Justify.Center;
                tab.style.marginBottom = 6f;
                ImagineTheme.Padding(tab, 0f, 18f);
                ImagineTheme.Radius(tab, 2f);
                var label = ImagineTheme.TextLabel(names[i], 20f, ImagineTheme.EncreDouce, ImagineTheme.TextMediumFont);
                tab.Add(label);
                tab.AddManipulator(new Clickable(() => Select(index)));
                tab.RegisterCallback<NavigationSubmitEvent>(_ => Select(index));
                if (selectOnFocus) tab.RegisterCallback<FocusInEvent>(_ => Select(index));
                tab.generateVisualContent += mgc => DrawTab(mgc, tab, index);
                Ornament.RepaintOnResize(tab);
                tab.RegisterCallback<PointerEnterEvent>(_ => { if (Selected != index) { label.style.color = ImagineTheme.Encre; UISkin.ApplyBox(tab, "tab_hover", "tab"); } });
                tab.RegisterCallback<PointerLeaveEvent>(_ => { if (Selected != index) { label.style.color = ImagineTheme.EncreDouce; UISkin.ApplyBox(tab, "tab"); } });
                UISkin.ApplyBox(tab, "tab");
                tabs.Add(tab);
                labels.Add(label);
                Add(tab);
            }
        }

        public void Select(int index)
        {
            if (index == Selected) return;
            Selected = index;
            for (int i = 0; i < tabs.Count; i++)
            {
                bool on = i == index;
                // Le skin (onglet doré / sombre de la maquette), sinon l'or massif dessiné.
                if (!UISkin.ApplyBox(tabs[i], on ? "tab_selected" : "tab"))
                {
                    ImagineTheme.Background(tabs[i], on ? ImagineTheme.Gold : null);
                    ImagineTheme.Border(tabs[i], 1f, on ? ImagineTheme.OrProfond : ImagineTheme.WithAlpha(ImagineTheme.Trait, 0f));
                }
                labels[i].style.color = on ? ImagineTheme.OnBlason : ImagineTheme.EncreDouce;
                tabs[i].MarkDirtyRepaint();
            }
            onSelect?.Invoke(index);
        }

        public VisualElement Tab(int index) => tabs[index];

        /// <summary>
        /// Met une icône du skin dans une petite case à gauche de l'onglet (onglets de la construction, maquette).
        /// Sans l'image, l'onglet reste en texte seul.
        /// </summary>
        public void SetIcon(int index, string key, float size = 28f)
        {
            var icon = UISkin.Icon(key, size);
            if (icon == null) return;
            var tab = tabs[index];
            tab.style.flexDirection = FlexDirection.Row;
            tab.style.alignItems = Align.Center;
            tab.style.justifyContent = Justify.FlexStart;
            tab.style.height = size + 22f;
            tab.style.paddingLeft = 6f;
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.style.width = size + 12f; box.style.height = size + 12f;
            box.style.flexShrink = 0;
            box.style.marginRight = 12f;
            box.style.alignItems = Align.Center;
            box.style.justifyContent = Justify.Center;
            UISkin.ApplyBox(box, "slot");
            box.Add(icon);
            tab.Insert(0, box);
        }

        /// <summary>Change le texte d'un onglet (« Mes commandes (2 prêtes) »).</summary>
        public void SetLabel(int index, string text)
        {
            if (index >= 0 && index < labels.Count && labels[index].text != text) labels[index].text = text;
        }

        /// <summary>L'onglet actif est un lingot d'or en relief ; les autres, un simple filet en bas.</summary>
        private void DrawTab(MeshGenerationContext mgc, VisualElement tab, int index)
        {
            float w = tab.resolvedStyle.width, h = tab.resolvedStyle.height;
            if (float.IsNaN(w) || w < 10f || UISkin.Has("tab")) return;
            var p = mgc.painter2D;
            if (index == Selected)
            {
                Ornament.Shadow(p, new Rect(0f, 0f, w, h), 8f, 0.7f, 3f);
                Ornament.Bevel(p, new Rect(1.5f, 1.5f, w - 3f, h - 3f), new Color(1f, 1f, 0.92f, 0.7f), new Color(0.35f, 0.22f, 0.04f, 0.8f), 1.2f);
                Ornament.Diamond(p, new Vector2(w - 16f, h * 0.5f), 4.5f, ImagineTheme.OnBlason);
            }
            else Ornament.Line(p, new Vector2(10f, h - 1f), new Vector2(w - 10f, h - 1f), ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.22f), 1f);
        }
    }
}
