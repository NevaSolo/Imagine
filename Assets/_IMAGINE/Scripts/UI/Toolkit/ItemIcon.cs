using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// L'icône d'un objet.
    ///
    ///   - Si une image Resources/UI/Icons/&lt;id de l'objet&gt;.png existe : c'est elle (icônes peintes, plus tard).
    ///   - Sinon : un pictogramme dessiné par le code, d'après la FORME de l'objet (hache, potion, bûche...)
    ///     et sa couleur (ItemData.worldColor), avec un contour sombre et un reflet. Toujours lisible, jamais manquant.
    ///   - Un objet unique a un halo doré et une étoile.
    /// </summary>
    public class ItemIcon : VisualElement
    {
        private ItemData item;

        public ItemIcon(float size)
        {
            style.width = size;
            style.height = size;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            Ornament.RepaintOnResize(this);
        }

        public ItemData Item
        {
            get => item;
            set
            {
                if (item == value) return;
                item = value;
                Texture2D painted = item != null ? ImagineTheme.OptionalImage("Icons/" + item.id) : null;
                ImagineTheme.Background(this, painted);
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext mgc)
        {
            if (item == null || style.backgroundImage.value.texture != null) return;
            float s = Mathf.Min(resolvedStyle.width, resolvedStyle.height);
            if (float.IsNaN(s) || s < 4f) return;
            var p = mgc.painter2D;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            if (item.isUnique) Halo(p, s);
            ItemPictogram.Draw(p, ModelFactory.ResolveShape(item), item.worldColor, s);
            if (item.isUnique) Star(p, new Vector2(s * 0.84f, s * 0.16f), s * 0.11f);
        }

        private static void Halo(Painter2D p, float s)
        {
            for (int i = 3; i >= 1; i--)
            {
                p.fillColor = ImagineTheme.WithAlpha(ImagineTheme.Or, 0.06f * i);
                p.BeginPath();
                p.Arc(new Vector2(s * 0.5f, s * 0.5f), s * (0.3f + 0.07f * i), Angle.Degrees(0f), Angle.Degrees(360f));
                p.Fill();
            }
        }

        private static void Star(Painter2D p, Vector2 c, float r)
        {
            p.fillColor = ImagineTheme.Or;
            p.strokeColor = ImagineTheme.OrProfond;
            p.lineWidth = 1f;
            p.BeginPath();
            for (int i = 0; i < 10; i++)
            {
                float a = (-90f + i * 36f) * Mathf.Deg2Rad;
                float rr = i % 2 == 0 ? r : r * 0.45f;
                var pt = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                if (i == 0) p.MoveTo(pt); else p.LineTo(pt);
            }
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }
    }

    /// <summary>
    /// Les pictogrammes : une fonction par forme d'objet (ItemShape), dessinée dans un carré de côté s.
    /// Les coordonnées sont données de 0 à 1 (haut gauche → bas droite) puis mises à l'échelle.
    /// </summary>
    public static class ItemPictogram
    {
        private static readonly Color Wood = new Color(0.5f, 0.33f, 0.18f);
        private static readonly Color Steel = new Color(0.78f, 0.8f, 0.84f);
        private static readonly Color Bone = new Color(0.93f, 0.9f, 0.82f);
        private static readonly Color Leaf = new Color(0.35f, 0.62f, 0.25f);

        private static Painter2D p;
        private static float s;

        public static void Draw(Painter2D painter, ItemShape shape, Color c, float size)
        {
            p = painter;
            s = size;
            c.a = 1f;
            switch (shape)
            {
                case ItemShape.Log: Log(c); break;
                case ItemShape.Rock: Rock(c); break;
                case ItemShape.Ore: Rock(new Color(0.45f, 0.43f, 0.42f)); Nuggets(c); break;
                case ItemShape.Ingot: Ingot(c); break;
                case ItemShape.Hide: Hide(c); break;
                case ItemShape.Fang: Fang(c); break;
                case ItemShape.Crystal: Crystal(c); break;
                case ItemShape.Coin: Coins(c); break;
                case ItemShape.Potion: Potion(c); break;
                case ItemShape.Bandage: Bandage(c); break;
                case ItemShape.Berries: Berries(c); break;
                case ItemShape.Meat: Meat(c); break;
                case ItemShape.Flask: Flask(c); break;
                case ItemShape.Axe: Axe(c); break;
                case ItemShape.Pickaxe: Pickaxe(c); break;
                case ItemShape.Sword: Blade(c, 0.82f); break;
                case ItemShape.Dagger: Blade(c, 0.55f); break;
                case ItemShape.Club: Club(c); break;
                case ItemShape.Armor: Armor(c); break;
                case ItemShape.Herb: Herb(c); break;
                case ItemShape.Bow: Bow(c); break;
                case ItemShape.Arrow: Arrows(c); break;
                default: Box(c); break;
            }
        }

        // ------------------------------------------------------------------ Outils de dessin

        private static Vector2 V(float x, float y) => new Vector2(x * s, y * s);
        private static Color Dark(Color c, float k = 0.45f) => new Color(c.r * k, c.g * k, c.b * k, 1f);
        private static Color Light(Color c, float k = 0.45f) => Color.Lerp(c, Color.white, k);

        /// <summary>Un polygone plein, contour sombre.</summary>
        private static void Poly(Color fill, params Vector2[] pts)
        {
            p.fillColor = fill;
            p.strokeColor = Dark(fill, 0.35f);
            p.lineWidth = Mathf.Max(1f, s * 0.025f);
            p.BeginPath();
            p.MoveTo(V(pts[0].x, pts[0].y));
            for (int i = 1; i < pts.Length; i++) p.LineTo(V(pts[i].x, pts[i].y));
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }

        private static void Circle(Color fill, float x, float y, float r, bool outline = true)
        {
            p.fillColor = fill;
            p.BeginPath();
            p.Arc(V(x, y), r * s, Angle.Degrees(0f), Angle.Degrees(360f));
            p.Fill();
            if (!outline) return;
            p.strokeColor = Dark(fill, 0.35f);
            p.lineWidth = Mathf.Max(1f, s * 0.025f);
            p.Stroke();
        }

        private static void Stroke(Color color, float width, params Vector2[] pts)
        {
            p.strokeColor = color;
            p.lineWidth = width * s;
            p.BeginPath();
            p.MoveTo(V(pts[0].x, pts[0].y));
            for (int i = 1; i < pts.Length; i++) p.LineTo(V(pts[i].x, pts[i].y));
            p.Stroke();
        }

        /// <summary>Un manche en bois (deux traits : contour sombre puis bois).</summary>
        private static void Handle(Vector2 a, Vector2 b, float width)
        {
            Stroke(Dark(Wood, 0.4f), width + 0.03f, a, b);
            Stroke(Wood, width, a, b);
            Stroke(Light(Wood, 0.3f), width * 0.25f, a + new Vector2(-0.01f, -0.01f), b + new Vector2(-0.01f, -0.01f));
        }

        // ------------------------------------------------------------------ Les formes

        private static void Box(Color c)
        {
            Poly(c, new Vector2(0.25f, 0.35f), new Vector2(0.5f, 0.22f), new Vector2(0.75f, 0.35f), new Vector2(0.75f, 0.68f), new Vector2(0.5f, 0.82f), new Vector2(0.25f, 0.68f));
            Poly(Light(c, 0.3f), new Vector2(0.25f, 0.35f), new Vector2(0.5f, 0.22f), new Vector2(0.75f, 0.35f), new Vector2(0.5f, 0.48f));
        }

        private static void Log(Color c)
        {
            Poly(c, new Vector2(0.16f, 0.62f), new Vector2(0.62f, 0.2f), new Vector2(0.84f, 0.42f), new Vector2(0.38f, 0.84f));
            Stroke(Dark(c, 0.7f), 0.02f, new Vector2(0.3f, 0.6f), new Vector2(0.62f, 0.3f));
            Stroke(Dark(c, 0.7f), 0.02f, new Vector2(0.38f, 0.7f), new Vector2(0.7f, 0.4f));
            Circle(Light(c, 0.35f), 0.27f, 0.73f, 0.15f);
            Circle(Light(c, 0.55f), 0.27f, 0.73f, 0.08f, false);
        }

        private static void Rock(Color c)
        {
            Poly(c, new Vector2(0.18f, 0.7f), new Vector2(0.24f, 0.4f), new Vector2(0.45f, 0.24f), new Vector2(0.72f, 0.3f), new Vector2(0.84f, 0.58f), new Vector2(0.7f, 0.8f), new Vector2(0.34f, 0.82f));
            Poly(Light(c, 0.3f), new Vector2(0.24f, 0.4f), new Vector2(0.45f, 0.24f), new Vector2(0.6f, 0.36f), new Vector2(0.4f, 0.5f));
        }

        private static void Nuggets(Color c)
        {
            Circle(c, 0.42f, 0.58f, 0.07f);
            Circle(c, 0.6f, 0.48f, 0.06f);
            Circle(c, 0.56f, 0.68f, 0.05f);
        }

        private static void Ingot(Color c)
        {
            Poly(Dark(c, 0.75f), new Vector2(0.14f, 0.66f), new Vector2(0.86f, 0.66f), new Vector2(0.74f, 0.8f), new Vector2(0.26f, 0.8f));
            Poly(c, new Vector2(0.24f, 0.4f), new Vector2(0.76f, 0.4f), new Vector2(0.86f, 0.66f), new Vector2(0.14f, 0.66f));
            Stroke(Light(c, 0.6f), 0.025f, new Vector2(0.28f, 0.45f), new Vector2(0.7f, 0.45f));
        }

        private static void Hide(Color c)
        {
            Poly(c, new Vector2(0.3f, 0.18f), new Vector2(0.5f, 0.26f), new Vector2(0.7f, 0.18f), new Vector2(0.76f, 0.38f), new Vector2(0.86f, 0.5f), new Vector2(0.74f, 0.62f), new Vector2(0.72f, 0.84f), new Vector2(0.5f, 0.76f), new Vector2(0.28f, 0.84f), new Vector2(0.26f, 0.62f), new Vector2(0.14f, 0.5f), new Vector2(0.24f, 0.38f));
            Poly(Light(c, 0.2f), new Vector2(0.38f, 0.34f), new Vector2(0.62f, 0.34f), new Vector2(0.64f, 0.64f), new Vector2(0.36f, 0.64f));
        }

        private static void Fang(Color c)
        {
            Poly(c, new Vector2(0.38f, 0.16f), new Vector2(0.64f, 0.2f), new Vector2(0.6f, 0.46f), new Vector2(0.5f, 0.72f), new Vector2(0.3f, 0.86f), new Vector2(0.38f, 0.62f), new Vector2(0.42f, 0.4f));
            Stroke(Light(c, 0.5f), 0.025f, new Vector2(0.5f, 0.26f), new Vector2(0.46f, 0.5f));
        }

        private static void Crystal(Color c)
        {
            Poly(Dark(c, 0.8f), new Vector2(0.2f, 0.82f), new Vector2(0.26f, 0.46f), new Vector2(0.34f, 0.36f), new Vector2(0.42f, 0.5f), new Vector2(0.4f, 0.82f));
            Poly(c, new Vector2(0.38f, 0.84f), new Vector2(0.42f, 0.3f), new Vector2(0.52f, 0.12f), new Vector2(0.62f, 0.3f), new Vector2(0.64f, 0.84f));
            Poly(Light(c, 0.2f), new Vector2(0.6f, 0.84f), new Vector2(0.66f, 0.5f), new Vector2(0.74f, 0.4f), new Vector2(0.8f, 0.52f), new Vector2(0.8f, 0.84f));
            Stroke(Light(c, 0.7f), 0.02f, new Vector2(0.5f, 0.2f), new Vector2(0.48f, 0.7f));
        }

        private static void Coins(Color c)
        {
            foreach (var y in new[] { 0.72f, 0.62f, 0.52f })
            {
                p.fillColor = Dark(c, 0.7f);
                p.BeginPath();
                p.Arc(V(0.42f, y + 0.03f), 0.2f * s, Angle.Degrees(0f), Angle.Degrees(360f));
                p.Fill();
                Circle(c, 0.42f, y, 0.2f);
            }
            Circle(c, 0.64f, 0.38f, 0.18f);
            Circle(Light(c, 0.35f), 0.64f, 0.38f, 0.11f, false);
            Circle(Light(c, 0.35f), 0.42f, 0.52f, 0.12f, false);
        }

        private static void Potion(Color c)
        {
            Poly(new Color(0.75f, 0.85f, 0.9f), new Vector2(0.42f, 0.14f), new Vector2(0.58f, 0.14f), new Vector2(0.58f, 0.34f), new Vector2(0.42f, 0.34f));
            Poly(Wood, new Vector2(0.4f, 0.08f), new Vector2(0.6f, 0.08f), new Vector2(0.6f, 0.16f), new Vector2(0.4f, 0.16f));
            Circle(new Color(0.75f, 0.85f, 0.9f), 0.5f, 0.6f, 0.27f);
            Circle(c, 0.5f, 0.64f, 0.22f, false);
            Circle(Light(c, 0.6f), 0.41f, 0.55f, 0.05f, false);
        }

        private static void Bandage(Color c)
        {
            Circle(c, 0.36f, 0.56f, 0.22f);
            Circle(Dark(c, 0.85f), 0.36f, 0.56f, 0.08f);
            Poly(c, new Vector2(0.36f, 0.34f), new Vector2(0.84f, 0.44f), new Vector2(0.84f, 0.62f), new Vector2(0.4f, 0.78f));
            Stroke(new Color(0.85f, 0.2f, 0.2f), 0.03f, new Vector2(0.6f, 0.46f), new Vector2(0.6f, 0.64f));
        }

        private static void Berries(Color c)
        {
            Poly(Leaf, new Vector2(0.5f, 0.3f), new Vector2(0.7f, 0.14f), new Vector2(0.78f, 0.24f), new Vector2(0.58f, 0.36f));
            Circle(c, 0.36f, 0.48f, 0.14f);
            Circle(c, 0.6f, 0.52f, 0.14f);
            Circle(c, 0.46f, 0.7f, 0.15f);
            foreach (var b in new[] { new Vector2(0.32f, 0.44f), new Vector2(0.56f, 0.48f), new Vector2(0.42f, 0.66f) })
                Circle(Light(c, 0.5f), b.x, b.y, 0.035f, false);
        }

        private static void Meat(Color c)
        {
            Handle(new Vector2(0.66f, 0.62f), new Vector2(0.84f, 0.82f), 0.06f);
            Circle(Bone, 0.86f, 0.78f, 0.05f);
            Circle(Bone, 0.8f, 0.86f, 0.05f);
            Circle(c, 0.42f, 0.44f, 0.27f);
            Circle(Light(c, 0.25f), 0.36f, 0.38f, 0.12f, false);
        }

        private static void Flask(Color c)
        {
            Stroke(Dark(Wood, 0.8f), 0.035f, new Vector2(0.28f, 0.3f), new Vector2(0.5f, 0.12f), new Vector2(0.72f, 0.3f));
            Poly(Wood, new Vector2(0.44f, 0.18f), new Vector2(0.56f, 0.18f), new Vector2(0.56f, 0.3f), new Vector2(0.44f, 0.3f));
            Circle(Dark(c, 0.85f), 0.5f, 0.6f, 0.28f);
            Circle(Light(c, 0.25f), 0.42f, 0.52f, 0.1f, false);
        }

        private static void Axe(Color c)
        {
            Handle(new Vector2(0.28f, 0.86f), new Vector2(0.66f, 0.2f), 0.07f);
            Poly(c, new Vector2(0.56f, 0.2f), new Vector2(0.84f, 0.12f), new Vector2(0.9f, 0.44f), new Vector2(0.68f, 0.38f));
            Stroke(Light(c, 0.6f), 0.025f, new Vector2(0.84f, 0.15f), new Vector2(0.88f, 0.4f));
        }

        private static void Pickaxe(Color c)
        {
            Handle(new Vector2(0.24f, 0.86f), new Vector2(0.6f, 0.26f), 0.07f);
            Poly(c, new Vector2(0.18f, 0.32f), new Vector2(0.44f, 0.16f), new Vector2(0.7f, 0.16f), new Vector2(0.9f, 0.38f), new Vector2(0.68f, 0.26f), new Vector2(0.44f, 0.26f));
        }

        private static void Blade(Color c, float length)
        {
            float tip = 0.9f - length;
            Poly(Light(Steel, 0.1f), new Vector2(0.44f, 0.6f), new Vector2(tip + 0.62f, tip), new Vector2(tip + 0.72f, tip + 0.02f), new Vector2(0.52f, 0.68f));
            Stroke(Color.white, 0.015f, new Vector2(0.47f, 0.62f), new Vector2(tip + 0.66f, tip + 0.03f));
            Stroke(Dark(c, 0.6f), 0.06f, new Vector2(0.34f, 0.56f), new Vector2(0.56f, 0.76f)); // garde
            Stroke(c, 0.04f, new Vector2(0.35f, 0.57f), new Vector2(0.55f, 0.75f));
            Handle(new Vector2(0.44f, 0.68f), new Vector2(0.24f, 0.88f), 0.055f);
            Circle(c, 0.22f, 0.9f, 0.045f);
        }

        private static void Club(Color c)
        {
            Poly(c, new Vector2(0.3f, 0.86f), new Vector2(0.22f, 0.78f), new Vector2(0.56f, 0.2f), new Vector2(0.74f, 0.12f), new Vector2(0.84f, 0.26f), new Vector2(0.78f, 0.42f));
            Stroke(Light(c, 0.3f), 0.03f, new Vector2(0.62f, 0.2f), new Vector2(0.4f, 0.6f));
        }

        private static void Armor(Color c)
        {
            Poly(c, new Vector2(0.3f, 0.16f), new Vector2(0.42f, 0.22f), new Vector2(0.58f, 0.22f), new Vector2(0.7f, 0.16f), new Vector2(0.86f, 0.3f), new Vector2(0.76f, 0.44f), new Vector2(0.74f, 0.84f), new Vector2(0.26f, 0.84f), new Vector2(0.24f, 0.44f), new Vector2(0.14f, 0.3f));
            Stroke(Dark(c, 0.6f), 0.025f, new Vector2(0.5f, 0.3f), new Vector2(0.5f, 0.8f));
            Stroke(Light(c, 0.35f), 0.03f, new Vector2(0.3f, 0.5f), new Vector2(0.7f, 0.5f));
        }

        private static void Herb(Color c)
        {
            Stroke(Dark(Leaf, 0.7f), 0.03f, new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.3f));
            Poly(c, new Vector2(0.5f, 0.5f), new Vector2(0.2f, 0.36f), new Vector2(0.3f, 0.26f), new Vector2(0.5f, 0.36f));
            Poly(c, new Vector2(0.5f, 0.42f), new Vector2(0.8f, 0.26f), new Vector2(0.74f, 0.16f), new Vector2(0.5f, 0.3f));
            Poly(Light(c, 0.2f), new Vector2(0.5f, 0.7f), new Vector2(0.78f, 0.56f), new Vector2(0.7f, 0.48f), new Vector2(0.5f, 0.58f));
        }

        private static void Bow(Color c)
        {
            Stroke(new Color(0.9f, 0.88f, 0.8f), 0.012f, new Vector2(0.3f, 0.14f), new Vector2(0.3f, 0.86f));
            Stroke(Dark(c, 0.5f), 0.07f, new Vector2(0.3f, 0.14f), new Vector2(0.56f, 0.28f), new Vector2(0.66f, 0.5f), new Vector2(0.56f, 0.72f), new Vector2(0.3f, 0.86f));
            Stroke(c, 0.045f, new Vector2(0.3f, 0.14f), new Vector2(0.56f, 0.28f), new Vector2(0.66f, 0.5f), new Vector2(0.56f, 0.72f), new Vector2(0.3f, 0.86f));
        }

        private static void Arrows(Color c)
        {
            foreach (var o in new[] { 0f, 0.12f })
            {
                Stroke(Wood, 0.03f, new Vector2(0.2f + o, 0.84f), new Vector2(0.7f + o, 0.24f));
                Poly(Steel, new Vector2(0.66f + o, 0.22f), new Vector2(0.8f + o, 0.14f), new Vector2(0.74f + o, 0.3f));
                Poly(c, new Vector2(0.2f + o, 0.84f), new Vector2(0.16f + o, 0.72f), new Vector2(0.28f + o, 0.74f));
            }
        }
    }
}
