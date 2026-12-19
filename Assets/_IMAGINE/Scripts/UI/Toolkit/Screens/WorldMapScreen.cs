using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// LA CARTE DU MONDE (touche M, maquette docs/pdf) : la carte vue du ciel dans un cadre de bronze,
    /// une rose des vents, les lieux (village, métiers, repaires dangereux, ruines), le joueur, et la légende.
    /// </summary>
    public class WorldMapScreen : UIScreen
    {
        private const float MapSize = 860f;
        private VisualElement map, you;
        private Transform player;

        public override bool PausesGame => false;
        public override KeyCode[] CloseKeys => new[] { KeyCode.M };

        protected override void Build()
        {
            var go = GameObject.FindGameObjectWithTag("Player");
            player = go != null ? go.transform : null;

            Root.style.alignItems = Align.Center;
            Root.style.justifyContent = Justify.Center;
            Root.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
            var panel = new OrnatePanel();
            panel.style.width = 1300f;
            Root.Add(panel);
            var title = new TitleBanner("Carte du monde");
            title.style.alignSelf = Align.FlexStart;
            title.style.marginLeft = 80f;
            panel.Content.Add(title);

            var body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            panel.Content.Add(body);

            map = new VisualElement();
            map.style.width = MapSize;
            map.style.height = MapSize;
            ImagineTheme.Background(map, WorldMap.Texture);
            map.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            ImagineTheme.Border(map, 3f, ImagineTheme.OrAncien);
            body.Add(map);
            // Un voile « parchemin » léger.
            var veil = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(veil);
            veil.style.backgroundColor = new Color(0.55f, 0.45f, 0.25f, 0.12f);
            map.Add(veil);

            // Les lieux serrés (forge, auberge… au cœur du village) ne gardent qu'un point :
            // leur nom part dans la légende, sinon les étiquettes se chevauchent.
            var labelled = new System.Collections.Generic.List<Vector3>();
            var unlabelled = new System.Collections.Generic.List<string>();
            var ordered = new System.Collections.Generic.List<WorldMap.Landmark>(WorldMap.Landmarks);
            ordered.Sort((a, b) => (a.kind == WorldMap.Kind.Place ? 1 : 0).CompareTo(b.kind == WorldMap.Kind.Place ? 1 : 0));
            foreach (var lm in ordered)
            {
                Vector2 uv = WorldMap.ToUV(lm.position);
                var marker = new VisualElement { pickingMode = PickingMode.Ignore };
                marker.style.position = Position.Absolute;
                marker.style.left = uv.x * MapSize - 8f;
                marker.style.top = (1f - uv.y) * MapSize - 8f;
                marker.style.flexDirection = FlexDirection.Row;
                marker.style.alignItems = Align.Center;
                float d = lm.kind == WorldMap.Kind.Village ? 18f : 14f;
                var dot = UISkin.Icon(WorldMap.IconOf(lm.kind), 26f);
                if (dot != null) { marker.style.left = uv.x * MapSize - 13f; marker.style.top = (1f - uv.y) * MapSize - 13f; }
                else
                {
                    dot = new VisualElement();
                    dot.style.width = d; dot.style.height = d;
                    ImagineTheme.Radius(dot, lm.kind == WorldMap.Kind.Danger ? 3f : d * 0.5f);
                    dot.style.backgroundColor = WorldMap.ColorOf(lm.kind);
                    ImagineTheme.Border(dot, 2f, new Color(0.1f, 0.06f, 0.03f));
                }
                marker.Add(dot);
                bool crowded = false;
                foreach (var other in labelled)
                    if (Vector2.Distance(new Vector2(other.x, other.z), new Vector2(lm.position.x, lm.position.z)) < 26f) { crowded = true; break; }
                if (crowded) { unlabelled.Add(lm.name); map.Add(marker); continue; }
                labelled.Add(lm.position);
                var label = ImagineTheme.TextLabel(lm.name, 17f, ImagineTheme.Encre, ImagineTheme.TextMediumFont);
                label.style.marginLeft = 5f;
                label.style.whiteSpace = WhiteSpace.NoWrap;
                ImagineTheme.TextShadow(label, 4f, 1f);
                marker.Add(label);
                map.Add(marker);
            }

            you = new VisualElement { pickingMode = PickingMode.Ignore };
            you.style.position = Position.Absolute;
            you.style.width = 26f; you.style.height = 26f;
            if (!UISkin.ApplyImage(you, "map_you")) you.generateVisualContent += DrawYou;
            map.Add(you);

            // La rose des vents : celle de la maquette (le N compris), sinon la rose dessinée et son N.
            var paintedRose = UISkin.Icon("compass", 130f);
            if (paintedRose != null)
            {
                paintedRose.style.position = Position.Absolute;
                paintedRose.style.right = 40f; paintedRose.style.top = 36f;
                map.Add(paintedRose);
            }
            else
            {
                var rose = new CompassStar(110f);
                rose.style.position = Position.Absolute;
                rose.style.right = 18f; rose.style.top = 18f;
                map.Add(rose);
                var n = ImagineTheme.TextLabel("N", 24f, ImagineTheme.OrPale, ImagineTheme.TitleFont);
                n.style.position = Position.Absolute;
                n.style.right = 63f; n.style.top = -10f;
                ImagineTheme.TextShadow(n, 4f, 1f);
                map.Add(n);
            }

            // Le cadre de bois sombre aux coins dorés de la maquette, posé par-dessus la carte (centre transparent).
            var frame = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(frame);
            if (UISkin.Apply(frame, "map_frame"))
            {
                ImagineTheme.Border(map, 0f, Color.clear);
                map.Add(frame);
            }

            // ---- La légende
            var legend = new VisualElement();
            legend.style.marginLeft = 28f;
            legend.style.flexGrow = 1;
            // L'encadré en creux du skin (la légende de la maquette est dans un cartouche sombre).
            if (UISkin.ApplyBox(legend, "inset")) ImagineTheme.Padding(legend, 18f, 22f);
            body.Add(legend);
            legend.Add(ImagineTheme.TextLabel("Légende", 28f, ImagineTheme.OrPale, ImagineTheme.TitleFont));
            legend.Add(new OrnamentLine(300f, 5f) { style = { marginTop = 4f, marginBottom = 12f, alignSelf = Align.FlexStart } });
            Legend(legend, "Vous", new Color(1f, 0.95f, 0.85f), "map_you");
            Legend(legend, "Village", WorldMap.ColorOf(WorldMap.Kind.Village), WorldMap.IconOf(WorldMap.Kind.Village));
            Legend(legend, "Lieu (métier, ressources)", WorldMap.ColorOf(WorldMap.Kind.Place), WorldMap.IconOf(WorldMap.Kind.Place));
            Legend(legend, "Donjon, ruines", WorldMap.ColorOf(WorldMap.Kind.Dungeon), WorldMap.IconOf(WorldMap.Kind.Dungeon));
            Legend(legend, "Zone dangereuse", WorldMap.ColorOf(WorldMap.Kind.Danger), WorldMap.IconOf(WorldMap.Kind.Danger));
            if (unlabelled.Count > 0)
            {
                var near = ImagineTheme.TextLabel("Autres lieux (points sans nom) : " + string.Join(", ", unlabelled) + ".", 17f, ImagineTheme.EncreDouce);
                near.style.marginTop = 14f;
                near.style.whiteSpace = WhiteSpace.Normal;
                near.style.maxWidth = 300f;
                legend.Add(near);
            }
            var hint = ImagineTheme.TextLabel("M ou Échap : fermer", 16f, ImagineTheme.EncreDouce);
            hint.style.marginTop = 24f;
            legend.Add(hint);
            if (DayNightCycle.Instance != null)
            {
                var clock = ImagineTheme.TextLabel(DayNightCycle.Instance.ClockText, 18f, ImagineTheme.Encre);
                clock.style.marginTop = 8f;
                legend.Add(clock);
            }

            Root.schedule.Execute(Place).Every(100);
        }

        private static void Legend(VisualElement parent, string text, Color color, string icon = null)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 8f;
            var dot = icon != null ? UISkin.Icon(icon, 24f) : null;
            if (dot == null)
            {
                dot = new VisualElement();
                dot.style.width = 16f; dot.style.height = 16f;
                dot.style.marginLeft = 4f; dot.style.marginRight = 4f;
                ImagineTheme.Radius(dot, 8f);
                dot.style.backgroundColor = color;
                ImagineTheme.Border(dot, 2f, new Color(0.1f, 0.06f, 0.03f));
            }
            row.Add(dot);
            var l = ImagineTheme.TextLabel(text, 19f, ImagineTheme.Encre);
            l.style.marginLeft = 10f;
            row.Add(l);
            parent.Add(row);
        }

        private void Place()
        {
            if (player == null || you == null) return;
            Vector2 uv = WorldMap.ToUV(player.position);
            you.style.left = uv.x * MapSize - 13f;
            you.style.top = (1f - uv.y) * MapSize - 13f;
            you.style.rotate = new Rotate(Angle.Degrees(player.eulerAngles.y));
        }

        private static void DrawYou(MeshGenerationContext mgc)
        {
            var p = mgc.painter2D;
            p.fillColor = new Color(1f, 0.95f, 0.85f);
            p.strokeColor = new Color(0.15f, 0.08f, 0.02f);
            p.lineWidth = 2f;
            p.BeginPath();
            p.MoveTo(new Vector2(13f, 1f));
            p.LineTo(new Vector2(24f, 24f));
            p.LineTo(new Vector2(13f, 18f));
            p.LineTo(new Vector2(2f, 24f));
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }
    }
}
