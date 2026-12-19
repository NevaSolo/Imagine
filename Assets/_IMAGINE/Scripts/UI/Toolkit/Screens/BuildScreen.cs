using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// CONSTRUCTION (touche B, maquette docs/pdf) : à gauche les bâtiments, au milieu l'aperçu,
    /// à droite la description et les matériaux (vert = assez, orange = il en manque), puis « Construire ».
    /// « Construire » ferme l'écran et lance le placement (BuildingSystem) : clic gauche pour poser, R pour tourner.
    /// </summary>
    public class BuildScreen : UIScreen
    {
        private BuildingSystem building;
        private Inventory inventory;
        private int selected;
        private VerticalTabs list;
        private VisualElement preview, materials;
        private Label nameLabel, description, status;
        private ImagineButton construct;

        public override bool PausesGame => false;
        public override KeyCode[] CloseKeys => new[] { KeyCode.B };

        protected override void Build()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            building = player != null ? player.GetComponent<BuildingSystem>() : null;
            inventory = player != null ? player.GetComponent<Inventory>() : null;
            if (building != null) selected = building.SelectedIndex;

            Root.style.alignItems = Align.Center;
            Root.style.justifyContent = Justify.Center;
            Root.style.backgroundColor = new Color(0f, 0f, 0f, 0.45f);
            var panel = new OrnatePanel();
            panel.style.width = 1240f;
            panel.style.height = 660f;
            Root.Add(panel);
            var title = new TitleBanner("Construction");
            title.style.alignSelf = Align.FlexStart;
            title.style.marginLeft = 80f;
            panel.Content.Add(title);

            var body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1;
            panel.Content.Add(body);

            var names = new List<string>();
            if (building != null) foreach (var b in building.buildings) names.Add(b.displayName);
            list = new VerticalTabs(names, i => { selected = i; Refresh(); });
            list.style.width = 280f;
            list.style.marginRight = 20f;
            body.Add(list);
            if (building != null)
                for (int i = 0; i < building.buildings.Count; i++) list.SetIcon(i, IconOf(building.buildings[i]));

            preview = new VisualElement();
            preview.style.flexGrow = 1;
            // L'encadré en creux du skin, sinon un fond sombre et un liseré.
            if (!UISkin.ApplyBox(preview, "inset"))
            {
                preview.style.backgroundColor = new Color(0f, 0f, 0f, 0.3f);
                ImagineTheme.Border(preview, 1f, ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.5f));
            }
            preview.style.alignItems = Align.Center;
            preview.style.justifyContent = Justify.Center;
            body.Add(preview);

            var right = new VisualElement();
            right.style.width = 340f;
            right.style.marginLeft = 22f;
            body.Add(right);
            nameLabel = ImagineTheme.TextLabel("", 32f, ImagineTheme.OrPale, ImagineTheme.TitleFont);
            right.Add(nameLabel);
            right.Add(new OrnamentLine(320f, 5f) { style = { marginTop = 2f, marginBottom = 4f, alignSelf = Align.FlexStart } });
            description = ImagineTheme.TextLabel("", 18f, ImagineTheme.Encre);
            description.style.marginTop = 6f;
            right.Add(description);
            var matTitle = ImagineTheme.TextLabel("Matériaux :", 20f, ImagineTheme.OrAncien, ImagineTheme.TextBoldFont);
            matTitle.style.marginTop = 18f;
            right.Add(matTitle);
            materials = new VisualElement();
            materials.style.flexDirection = FlexDirection.Row;
            materials.style.flexWrap = Wrap.Wrap;
            materials.style.marginTop = 8f;
            right.Add(materials);
            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            right.Add(spacer);
            status = ImagineTheme.TextLabel("", 16f, ImagineTheme.EncreDouce);
            status.style.marginBottom = 8f;
            right.Add(status);
            construct = new ImagineButton("Construire", Construct, ImagineButton.Kind.Primary, 56f);
            right.Add(construct);

            FirstFocus = construct;
            if (names.Count > 0) list.Select(Mathf.Clamp(selected, 0, names.Count - 1));
            Refresh();
        }

        private void Refresh()
        {
            if (building == null || building.buildings.Count == 0)
            {
                nameLabel.text = "Rien à construire";
                construct.SetAvailable(false);
                return;
            }
            selected = Mathf.Clamp(selected, 0, building.buildings.Count - 1);
            BuildingData data = building.buildings[selected];
            nameLabel.text = data.displayName;
            description.text = string.IsNullOrEmpty(data.description) ? $"Taille : {data.size.x:0.#} × {data.size.z:0.#} m." : data.description;

            preview.Clear();
            var shape = new BuildingSketch(data.size);
            preview.Add(shape);

            materials.Clear();
            bool enough = true;
            foreach (var c in data.cost)
            {
                int need = building.CostOf(c);
                int have = inventory != null ? inventory.Count(c.item) : 0;
                if (have < need) enough = false;
                var slot = new ItemSlotView(74f);
                slot.Show(c.item, need, -1, false, $"{have}/{need}");
                slot.SetCountColor(have >= need ? ImagineTheme.VieOk : ImagineTheme.Alerte);
                slot.style.marginRight = 10f;
                slot.style.marginBottom = 10f;
                materials.Add(slot);
            }
            status.text = enough ? "Tu as tout ce qu'il faut." : "Il manque des matériaux (tu peux quand même essayer l'emplacement).";
            status.style.color = enough ? ImagineTheme.VieOk : ImagineTheme.Alerte;
            construct.SetAvailable(true);
        }

        /// <summary>
        /// L'icône de l'onglet, d'après les catégories de la maquette : structures (sols, maisons), défenses (murs),
        /// décorations (rangement, mobilier) et spécial (ateliers, feu).
        /// </summary>
        internal static string IconOf(BuildingData data)
        {
            switch (data.id)
            {
                case "mur_bois": return "build_defense";
                case "coffre": return "build_decoration";
                case "feu_camp":
                case "etabli":
                case "forge": return "build_special";
                default: return "build_structure";
            }
        }

        private void Construct()
        {
            if (building == null) return;
            UI.CloseAll();
            building.Select(selected);
            building.SetBuilding(true);
        }

        /// <summary>L'aperçu : une petite maison en perspective, dessinée à la taille du bâtiment, sur une grille.</summary>
        private class BuildingSketch : VisualElement
        {
            private readonly Vector3 size;

            public BuildingSketch(Vector3 size)
            {
                this.size = size;
                style.width = 420f;
                style.height = 360f;
                pickingMode = PickingMode.Ignore;
                generateVisualContent += Draw;
            }

            private void Draw(MeshGenerationContext mgc)
            {
                var p = mgc.painter2D;
                float k = 150f / Mathf.Max(1f, Mathf.Max(size.x, size.z));
                Vector2 o = new Vector2(210f, 250f);
                Vector2 Iso(float x, float y, float z) => o + new Vector2((x - z) * 0.86f * k, (x + z) * 0.5f * k - y * k);

                // La grille de placement.
                for (int i = -4; i <= 4; i++)
                {
                    float t = i * Mathf.Max(size.x, size.z) / 4f;
                    float m = Mathf.Max(size.x, size.z);
                    Ornament.Line(p, Iso(t, 0, -m), Iso(t, 0, m), new Color(0.45f, 0.7f, 1f, 0.35f), 1f);
                    Ornament.Line(p, Iso(-m, 0, t), Iso(m, 0, t), new Color(0.45f, 0.7f, 1f, 0.35f), 1f);
                }
                float hx = size.x * 0.5f, hz = size.z * 0.5f, h = Mathf.Max(0.5f, size.y);
                Color wood = new Color(0.55f, 0.38f, 0.22f), dark = new Color(0.36f, 0.24f, 0.13f), roof = new Color(0.42f, 0.27f, 0.18f);
                Face(p, new[] { Iso(-hx, 0, hz), Iso(hx, 0, hz), Iso(hx, h, hz), Iso(-hx, h, hz) }, dark);
                Face(p, new[] { Iso(hx, 0, -hz), Iso(hx, 0, hz), Iso(hx, h, hz), Iso(hx, h, -hz) }, wood);
                float rh = h + Mathf.Min(hx, hz) * 0.8f;
                Face(p, new[] { Iso(-hx, h, hz), Iso(hx, h, hz), Iso(hx, rh, 0), Iso(-hx, rh, 0) }, roof);
                Face(p, new[] { Iso(hx, h, -hz), Iso(hx, h, hz), Iso(hx, rh, 0) }, dark);
            }

            private static void Face(Painter2D p, Vector2[] pts, Color fill)
            {
                p.fillColor = fill;
                p.strokeColor = ImagineTheme.OrAncien;
                p.lineWidth = 1.5f;
                p.BeginPath();
                p.MoveTo(pts[0]);
                for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]);
                p.ClosePath();
                p.Fill();
                p.Stroke();
            }
        }
    }
}
