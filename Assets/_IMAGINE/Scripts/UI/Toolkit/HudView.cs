using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// LE HUD EN JEU (maquette docs/pdf) :
    ///   en haut à gauche  : le portrait de la race dans un anneau de bronze, le pseudo, la vie et l'endurance, l'heure ;
    ///   en haut à droite  : la mini-carte boussole (elle tourne avec la caméra) et l'objectif en cours ;
    ///   en bas à gauche   : faim, soif, endurance, et les derniers messages (« + Bois x3 ») ;
    ///   en bas au milieu  : la barre d'objets (les 8 premières cases du sac ; touches 1 à 8 pour équiper ou utiliser) ;
    ///   en bas à droite   : les commandes du mode construction (Construire, Tourner, Annuler).
    /// Il se cache dès qu'un écran est ouvert. Créé et mis à jour par ImagineUI.
    /// </summary>
    public class HudView : VisualElement
    {
        private const int HotbarSize = 8;

        private GameObject player;
        private Health health;
        private SurvivalStats survival;
        private Inventory inventory;
        private PlayerEquipment equipment;
        private PlayerIdentity identity;
        private PlayerRace playerRace;
        private BuildingSystem building;

        private readonly VisualElement portrait;
        private readonly Label nameLabel, raceLabel, clockLabel, goldLabel;
        private readonly Gauge lifeBar, staminaTopBar, hungerBar, thirstBar, staminaBar;
        private readonly Minimap minimap;
        private readonly Label questTitle;
        private readonly VisualElement questLines;
        private readonly VisualElement messages;
        private readonly ItemSlotView[] hotbar = new ItemSlotView[HotbarSize];
        private readonly VisualElement buildPanel;
        private readonly Label buildName, buildCost, buildStatus;
        private readonly VisualElement buildIcon;
        private BuildingData shownBuilding;
        private string shownRace;

        public HudView()
        {
            pickingMode = PickingMode.Ignore;
            ImagineTheme.Fill(this);

            // ---- En haut à gauche : portrait et barres
            var status = Box(24f, 20f, null, null);
            status.style.flexDirection = FlexDirection.Row;
            status.style.alignItems = Align.Center;
            portrait = new VisualElement { pickingMode = PickingMode.Ignore };
            portrait.style.width = 104f; portrait.style.height = 104f;
            ImagineTheme.Radius(portrait, 52f);
            portrait.style.backgroundColor = new Color(0.1f, 0.09f, 0.08f);
            portrait.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            status.Add(portrait);
            // L'anneau du portrait : l'image du skin par-dessus (un peu plus grande que le portrait), sinon dessiné.
            var portraitRing = new VisualElement { pickingMode = PickingMode.Ignore };
            portraitRing.style.position = Position.Absolute;
            portraitRing.style.left = -6f; portraitRing.style.top = -6f;
            portraitRing.style.width = 116f; portraitRing.style.height = 116f;
            if (UISkin.ApplyImage(portraitRing, "portrait_ring")) portrait.Add(portraitRing);
            else portrait.generateVisualContent += DrawRing;
            var bars = new VisualElement { pickingMode = PickingMode.Ignore };
            bars.style.marginLeft = 14f;
            status.Add(bars);
            var who = Row(bars);
            nameLabel = Text(who, "", 26f, ImagineTheme.OrPale, ImagineTheme.TitleFont);
            raceLabel = Text(who, "", 17f, ImagineTheme.EncreDouce);
            raceLabel.style.marginLeft = 10f;
            raceLabel.style.alignSelf = Align.FlexEnd;
            raceLabel.style.marginBottom = 3f;
            lifeBar = new Gauge(320f, 18f, new Color(0.78f, 0.16f, 0.13f));
            bars.Add(lifeBar);
            staminaTopBar = new Gauge(320f, 11f, new Color(0.22f, 0.45f, 0.85f));
            staminaTopBar.style.marginTop = 5f;
            bars.Add(staminaTopBar);
            var info = Row(bars);
            info.style.marginTop = 6f;
            clockLabel = Text(info, "", 16f, ImagineTheme.Encre);
            var coin = UISkin.Icon("icon_coin", 20f);
            if (coin != null) { coin.style.marginLeft = 14f; coin.style.marginRight = 4f; info.Add(coin); }
            goldLabel = Text(info, "", 16f, ImagineTheme.Or, ImagineTheme.TextMediumFont);
            goldLabel.style.marginLeft = coin != null ? 0f : 14f;

            // ---- En haut à droite : mini-carte et objectif
            var right = Box(null, 18f, 24f, null);
            right.style.alignItems = Align.FlexEnd;
            minimap = new Minimap(236f);
            right.Add(minimap);
            var quest = new VisualElement { pickingMode = PickingMode.Ignore };
            quest.style.marginTop = 14f;
            quest.style.alignItems = Align.FlexEnd;
            right.Add(quest);
            questTitle = Text(quest, "", 24f, ImagineTheme.Or, ImagineTheme.TitleFont);
            questLines = new VisualElement { pickingMode = PickingMode.Ignore };
            questLines.style.alignItems = Align.FlexEnd;
            quest.Add(questLines);

            // ---- En bas à gauche : messages, puis faim / soif / endurance
            var left = Box(24f, null, null, 28f);
            messages = new VisualElement { pickingMode = PickingMode.Ignore };
            messages.style.marginBottom = 14f;
            left.Add(messages);
            hungerBar = Need(left, "Faim", NeedIcon.Shape.Heart, new Color(0.93f, 0.45f, 0.2f));
            thirstBar = Need(left, "Soif", NeedIcon.Shape.Drop, new Color(0.3f, 0.6f, 0.95f));
            staminaBar = Need(left, "Endurance", NeedIcon.Shape.Bolt, new Color(0.95f, 0.8f, 0.3f));

            // ---- En bas au milieu : la barre d'objets
            var hotbarRow = new VisualElement { pickingMode = PickingMode.Ignore };
            hotbarRow.style.position = Position.Absolute;
            hotbarRow.style.left = 0; hotbarRow.style.right = 0; hotbarRow.style.bottom = 22f;
            hotbarRow.style.flexDirection = FlexDirection.Row;
            hotbarRow.style.justifyContent = Justify.Center;
            Add(hotbarRow);
            for (int i = 0; i < HotbarSize; i++)
            {
                var cell = new VisualElement { pickingMode = PickingMode.Ignore };
                cell.style.marginLeft = 3f; cell.style.marginRight = 3f;
                cell.style.alignItems = Align.Center;
                hotbarRow.Add(cell);
                var slot = new ItemSlotView(68f, "hotbar_slot") { pickingMode = PickingMode.Ignore };
                cell.Add(slot);
                hotbar[i] = slot;
                var key = Text(cell, (i + 1).ToString(), 15f, ImagineTheme.EncreDouce, ImagineTheme.TextMediumFont);
                key.style.marginTop = 1f;
            }

            // ---- En bas à droite : le mode construction
            buildPanel = Box(null, null, 28f, 28f);
            buildPanel.style.width = 380f;
            // Le skin : le panneau de cuir et d'or ; sinon un fond sombre et un liseré.
            bool skinned = UISkin.ApplyBox(buildPanel, "panel");
            if (skinned) { buildPanel.style.unitySliceScale = 0.5f; ImagineTheme.Padding(buildPanel, 18f, 24f); }
            else
            {
                buildPanel.style.backgroundColor = new Color(0.05f, 0.045f, 0.04f, 0.82f);
                ImagineTheme.Border(buildPanel, 1.5f, ImagineTheme.OrAncien);
                ImagineTheme.Padding(buildPanel, 12f, 16f);
            }
            // Le nom, précédé du picto de sa catégorie (onglets de l'écran Construction).
            var nameRow = Row(buildPanel);
            buildIcon = new VisualElement { pickingMode = PickingMode.Ignore };
            buildIcon.style.width = 30f; buildIcon.style.height = 30f;
            buildIcon.style.marginRight = 8f;
            buildIcon.style.display = DisplayStyle.None;
            nameRow.Add(buildIcon);
            buildName = Text(nameRow, "", 24f, ImagineTheme.OrPale, ImagineTheme.TitleFont);
            if (skinned) buildPanel.Add(new OrnamentLine(320f, 5f) { style = { marginTop = 2f, marginBottom = 6f, alignSelf = Align.FlexStart } });
            buildCost = Text(buildPanel, "", 16f, ImagineTheme.Encre);
            buildStatus = Text(buildPanel, "", 16f, ImagineTheme.VieOk);
            buildStatus.style.marginBottom = 8f;
            foreach (var (key, action) in new[] { ("Clic G", "Construire"), ("R", "Tourner"), ("Clic D / B", "Annuler"), ("1 - 9", "Changer de bâtiment") })
            {
                var row = Row(buildPanel);
                row.style.marginTop = 3f;
                var k = Text(row, key, 15f, ImagineTheme.OnBlason, ImagineTheme.TextBoldFont);
                // La touche : un petit onglet doré du skin ; sinon une pastille d'or.
                if (UISkin.ApplyBox(k, "tab_selected")) { k.style.unitySliceScale = 0.3f; ImagineTheme.Padding(k, 3f, 8f); }
                else
                {
                    k.style.backgroundColor = ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.85f);
                    ImagineTheme.Padding(k, 1f, 8f);
                    ImagineTheme.Radius(k, 3f);
                }
                k.style.minWidth = 92f;
                k.style.unityTextAlign = TextAnchor.MiddleCenter;
                var a = Text(row, action, 17f, ImagineTheme.Encre);
                a.style.marginLeft = 10f;
            }
            buildPanel.style.display = DisplayStyle.None;
        }

        // ================================================================== Mise à jour

        /// <summary>Appelé à chaque image par ImagineUI.</summary>
        public void Tick(bool visible)
        {
            if (player == null) Bind();
            bool show = visible && player != null && !CharacterCreator.IsOpen && (health == null || !health.IsDead);
            style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;

            // Portrait (change si la race change : « Personnaliser »).
            string raceId = playerRace != null && playerRace.Race != null ? playerRace.Race.id : null;
            if (raceId != shownRace)
            {
                shownRace = raceId;
                Texture2D image = raceId != null ? ImagineTheme.OptionalImage("Races/" + raceId) : null;
                ImagineTheme.Background(portrait, image);
                portrait.MarkDirtyRepaint();
            }
            nameLabel.text = identity != null ? identity.playerName : "Aventurier";
            raceLabel.text = playerRace != null && playerRace.Race != null ? playerRace.Race.FullName : "";
            if (health != null) lifeBar.Set(health.Current, health.Max);
            if (survival != null)
            {
                staminaTopBar.Set(survival.Stamina, survival.maxStamina);
                hungerBar.Set(survival.Hunger, survival.maxHunger);
                thirstBar.Set(survival.Thirst, survival.maxThirst);
                staminaBar.Set(survival.Stamina, survival.maxStamina);
            }
            if (DayNightCycle.Instance != null)
                clockLabel.text = DayNightCycle.Instance.ClockText + (DayNightCycle.IsNight ? "  ☾ Nuit" : "  ☀ Jour");
            ItemData gold = GameHUD.Instance != null ? GameHUD.Instance.currency : null;
            goldLabel.text = gold != null && inventory != null ? $"{inventory.Count(gold)} or" : "";

            minimap.Tick(player.transform);
            UpdateQuest();
            UpdateMessages();
            UpdateHotbar();
            UpdateBuild();
        }

        private void Bind()
        {
            player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;
            health = player.GetComponent<Health>();
            survival = player.GetComponent<SurvivalStats>();
            inventory = player.GetComponent<Inventory>();
            equipment = player.GetComponent<PlayerEquipment>();
            identity = player.GetComponent<PlayerIdentity>();
            playerRace = player.GetComponent<PlayerRace>();
            building = player.GetComponent<BuildingSystem>();
        }

        /// <summary>Touches 1 à 8 : équiper ou utiliser l'objet de la case (hors mode construction, qui s'en sert).</summary>
        public void HandleHotbarKeys()
        {
            if (equipment == null || inventory == null || CharacterCreator.IsOpen) return;
            if (building != null && building.IsBuilding) return;
            for (int i = 0; i < HotbarSize && i < inventory.Slots.Count; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                {
                    if (!inventory.Slots[i].IsEmpty) equipment.UseSlot(i);
                    break;
                }
        }

        private void UpdateHotbar()
        {
            if (inventory == null) return;
            for (int i = 0; i < HotbarSize; i++)
            {
                if (i >= inventory.Slots.Count) { hotbar[i].Show(null, 0, -1, false); continue; }
                InventorySlot s = inventory.Slots[i];
                bool equipped = equipment != null && equipment.IsEquippedSlot(i);
                if (s.IsEmpty) hotbar[i].Show(null, 0, -1, false);
                else hotbar[i].Show(s.item, s.amount, s.durability, equipped);
                hotbar[i].Selected = equipped;
            }
        }

        private readonly List<Label> messagePool = new List<Label>();

        private void UpdateMessages()
        {
            // Les 5 messages récents (moins de 8 s), du plus ancien (en haut) au plus récent (en bas, près des jauges).
            var entries = MessageLog.Entries;
            var recent = new List<int>();
            for (int i = entries.Count - 1; i >= 0 && recent.Count < 5; i--)
                if (Time.time - entries[i].time <= 8f) recent.Add(i);
            recent.Reverse();
            while (messagePool.Count < recent.Count)
            {
                var l = ImagineTheme.TextLabel("", 18f, ImagineTheme.Encre, ImagineTheme.TextMediumFont);
                l.enableRichText = true;
                l.style.backgroundColor = new Color(0.04f, 0.035f, 0.03f, 0.72f);
                l.style.borderLeftWidth = 3f;
                l.style.borderLeftColor = ImagineTheme.OrAncien;
                ImagineTheme.Padding(l, 3f, 10f);
                l.style.marginTop = 4f;
                l.style.alignSelf = Align.FlexStart;
                l.style.maxWidth = 620f;
                messagePool.Add(l);
                messages.Add(l);
            }
            for (int k = 0; k < messagePool.Count; k++)
            {
                Label label = messagePool[k];
                if (k >= recent.Count) { label.style.display = DisplayStyle.None; continue; }
                var e = entries[recent[k]];
                label.text = e.text;
                label.style.color = e.color;
                label.style.opacity = Mathf.Clamp01(8f - (Time.time - e.time));
                label.style.display = DisplayStyle.Flex;
            }
        }

        private void UpdateQuest()
        {
            Objectives.Step step = Objectives.Current(inventory, equipment);
            if (step == null)
            {
                questTitle.text = "";
                questLines.Clear();
                return;
            }
            questTitle.text = step.title;
            while (questLines.childCount < step.lines.Count)
            {
                var l = ImagineTheme.TextLabel("", 17f, ImagineTheme.Encre);
                ImagineTheme.TextShadow(l, 4f, 0.9f);
                questLines.Add(l);
            }
            for (int i = 0; i < questLines.childCount; i++)
            {
                var l = (Label)questLines[i];
                if (i >= step.lines.Count) { l.style.display = DisplayStyle.None; continue; }
                var (text, done) = step.lines[i];
                l.style.display = DisplayStyle.Flex;
                l.text = (done ? "✔ " : "– ") + text;
                l.style.color = done ? ImagineTheme.VieOk : ImagineTheme.Encre;
            }
        }

        private void UpdateBuild()
        {
            bool on = building != null && building.IsBuilding && building.Selected != null;
            buildPanel.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (!on) return;
            buildName.text = building.Selected.displayName;
            if (shownBuilding != building.Selected)
            {
                shownBuilding = building.Selected;
                bool icon = UISkin.ApplyImage(buildIcon, BuildScreen.IconOf(shownBuilding));
                buildIcon.style.display = icon ? DisplayStyle.Flex : DisplayStyle.None;
            }
            buildCost.text = "Coût : " + building.CostText(building.Selected);
            buildStatus.text = building.CanPlaceHere ? "Emplacement libre" : building.Status;
            buildStatus.style.color = building.CanPlaceHere ? ImagineTheme.VieOk : ImagineTheme.Alerte;
        }

        // ================================================================== Petits outils

        private VisualElement Box(float? left, float? top, float? right, float? bottom)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.style.position = Position.Absolute;
            if (left.HasValue) e.style.left = left.Value;
            if (top.HasValue) e.style.top = top.Value;
            if (right.HasValue) e.style.right = right.Value;
            if (bottom.HasValue) e.style.bottom = bottom.Value;
            Add(e);
            return e;
        }

        private static VisualElement Row(VisualElement parent)
        {
            var r = new VisualElement { pickingMode = PickingMode.Ignore };
            r.style.flexDirection = FlexDirection.Row;
            r.style.alignItems = Align.Center;
            parent.Add(r);
            return r;
        }

        private static Label Text(VisualElement parent, string text, float size, Color color, Font font = null)
        {
            var l = ImagineTheme.TextLabel(text, size, color, font);
            l.style.whiteSpace = WhiteSpace.NoWrap;
            ImagineTheme.TextShadow(l, 4f, 0.95f);
            parent.Add(l);
            return l;
        }

        private static Gauge Need(VisualElement parent, string name, NeedIcon.Shape shape, Color color)
        {
            var row = Row(parent);
            row.style.marginTop = 6f;
            string key = shape == NeedIcon.Shape.Heart ? "icon_hunger" : shape == NeedIcon.Shape.Drop ? "icon_thirst" : "icon_stamina";
            row.Add((VisualElement)UISkin.Icon(key, 30f) ?? new NeedIcon(shape, color, 26f));
            var label = Text(row, name, 20f, ImagineTheme.Encre, ImagineTheme.TextMediumFont);
            label.style.width = 112f;
            label.style.marginLeft = 8f;
            var gauge = new Gauge(170f, 10f, color);
            row.Add(gauge);
            return gauge;
        }

        private void DrawRing(MeshGenerationContext mgc)
        {
            float s = portrait.resolvedStyle.width;
            if (float.IsNaN(s)) return;
            var p = mgc.painter2D;
            var c = new Vector2(s * 0.5f, s * 0.5f);
            p.lineWidth = 6f; p.strokeColor = ImagineTheme.OrProfond;
            p.BeginPath(); p.Arc(c, s * 0.5f - 3f, Angle.Degrees(0f), Angle.Degrees(360f)); p.Stroke();
            p.lineWidth = 2.5f; p.strokeColor = ImagineTheme.OrAncien;
            p.BeginPath(); p.Arc(c, s * 0.5f - 3f, Angle.Degrees(0f), Angle.Degrees(360f)); p.Stroke();
            p.lineWidth = 1f; p.strokeColor = ImagineTheme.WithAlpha(ImagineTheme.OrPale, 0.7f);
            p.BeginPath(); p.Arc(c, s * 0.5f - 5f, Angle.Degrees(200f), Angle.Degrees(320f)); p.Stroke();
        }

        // ================================================================== Briques du HUD

        /// <summary>Une jauge : fond sombre, remplissage coloré, cadre de bronze.</summary>
        public class Gauge : VisualElement
        {
            private readonly VisualElement fill;

            public Gauge(float width, float height, Color color)
            {
                pickingMode = PickingMode.Ignore;
                style.width = width;
                style.height = height;
                style.backgroundColor = new Color(0.04f, 0.035f, 0.03f, 0.85f);
                ImagineTheme.Border(this, 1.5f, ImagineTheme.OrAncien);
                ImagineTheme.Radius(this, 2f);
                fill = new VisualElement { pickingMode = PickingMode.Ignore };
                fill.style.height = Length.Percent(100f);
                fill.style.backgroundColor = color;
                Add(fill);

                // Le skin : le reflet de la maquette (en gris) teinté par la couleur de la jauge, puis le cadre à pointe dorée.
                if (UISkin.ApplyImage(fill, "gauge_fill"))
                {
                    fill.style.backgroundSize = new BackgroundSize(Length.Percent(100f), Length.Percent(100f));
                    fill.style.unityBackgroundImageTintColor = new Color(Mathf.Min(1f, color.r * 1.35f), Mathf.Min(1f, color.g * 1.35f), Mathf.Min(1f, color.b * 1.35f), 1f);
                    fill.style.backgroundColor = color * 0.6f;
                }
                else
                {
                    var shine = new VisualElement { pickingMode = PickingMode.Ignore };
                    shine.style.position = Position.Absolute;
                    shine.style.left = 0; shine.style.right = 0; shine.style.top = 0;
                    shine.style.height = Length.Percent(40f);
                    shine.style.backgroundColor = new Color(1f, 1f, 1f, 0.12f);
                    Add(shine);
                }
                var frame = new VisualElement { pickingMode = PickingMode.Ignore };
                frame.style.position = Position.Absolute;
                frame.style.left = -2f; frame.style.top = -2f; frame.style.bottom = -2f;
                frame.style.right = -15f; // la pointe dorée dépasse au bout de la barre
                if (UISkin.Apply(frame, "gauge"))
                {
                    Add(frame);
                    ImagineTheme.Border(this, 0f, Color.clear);
                    style.overflow = Overflow.Visible;
                }
            }

            public void Set(float value, float max) =>
                fill.style.width = Length.Percent(max > 0f ? Mathf.Clamp01(value / max) * 100f : 0f);
        }

        /// <summary>Les pictogrammes des besoins : cœur (faim), goutte (soif), éclair (endurance).</summary>
        public class NeedIcon : VisualElement
        {
            public enum Shape { Heart, Drop, Bolt }
            private readonly Shape shape;
            private readonly Color color;

            public NeedIcon(Shape shape, Color color, float size)
            {
                this.shape = shape;
                this.color = color;
                pickingMode = PickingMode.Ignore;
                style.width = size; style.height = size;
                generateVisualContent += Draw;
            }

            private void Draw(MeshGenerationContext mgc)
            {
                float s = resolvedStyle.width;
                if (float.IsNaN(s)) return;
                var p = mgc.painter2D;
                p.fillColor = color;
                p.strokeColor = new Color(0f, 0f, 0f, 0.7f);
                p.lineWidth = 1.5f;
                p.BeginPath();
                switch (shape)
                {
                    case Shape.Heart:
                        p.MoveTo(new Vector2(s * 0.5f, s * 0.9f));
                        p.BezierCurveTo(new Vector2(s * 0.05f, s * 0.55f), new Vector2(s * 0.05f, s * 0.1f), new Vector2(s * 0.5f, s * 0.3f));
                        p.BezierCurveTo(new Vector2(s * 0.95f, s * 0.1f), new Vector2(s * 0.95f, s * 0.55f), new Vector2(s * 0.5f, s * 0.9f));
                        break;
                    case Shape.Drop:
                        p.MoveTo(new Vector2(s * 0.5f, s * 0.05f));
                        p.BezierCurveTo(new Vector2(s * 0.85f, s * 0.5f), new Vector2(s * 0.85f, s * 0.95f), new Vector2(s * 0.5f, s * 0.95f));
                        p.BezierCurveTo(new Vector2(s * 0.15f, s * 0.95f), new Vector2(s * 0.15f, s * 0.5f), new Vector2(s * 0.5f, s * 0.05f));
                        break;
                    default:
                        p.MoveTo(new Vector2(s * 0.6f, s * 0.03f));
                        p.LineTo(new Vector2(s * 0.2f, s * 0.55f));
                        p.LineTo(new Vector2(s * 0.48f, s * 0.55f));
                        p.LineTo(new Vector2(s * 0.38f, s * 0.97f));
                        p.LineTo(new Vector2(s * 0.82f, s * 0.42f));
                        p.LineTo(new Vector2(s * 0.54f, s * 0.42f));
                        break;
                }
                p.ClosePath();
                p.Fill();
                p.Stroke();
            }
        }

        /// <summary>
        /// La mini-carte boussole : un disque cerclé de bronze, la carte du monde qui tourne avec la caméra
        /// (ce qui est devant soi est en haut), le N qui suit le nord, les lieux et le joueur au centre.
        /// </summary>
        public class Minimap : VisualElement
        {
            private const float MetersAcross = 130f;
            private readonly float size;
            private readonly VisualElement clip, map, arrow;
            private readonly Label north;
            private float mapPixels;
            private bool built;
            private readonly System.Collections.Generic.List<VisualElement> pictos = new System.Collections.Generic.List<VisualElement>();

            public Minimap(float size)
            {
                this.size = size;
                pickingMode = PickingMode.Ignore;
                style.width = size; style.height = size;

                clip = new VisualElement { pickingMode = PickingMode.Ignore };
                ImagineTheme.Fill(clip);
                clip.style.overflow = Overflow.Hidden;
                ImagineTheme.Radius(clip, size * 0.5f);
                clip.style.backgroundColor = new Color(0.12f, 0.11f, 0.08f);
                Add(clip);
                map = new VisualElement { pickingMode = PickingMode.Ignore };
                map.style.position = Position.Absolute;
                clip.Add(map);

                arrow = new VisualElement { pickingMode = PickingMode.Ignore };
                arrow.style.position = Position.Absolute;
                arrow.style.width = 22f; arrow.style.height = 22f;
                arrow.style.left = size * 0.5f - 11f; arrow.style.top = size * 0.5f - 11f;
                arrow.generateVisualContent += DrawArrow;
                Add(arrow);

                var ring = new VisualElement { pickingMode = PickingMode.Ignore };
                ImagineTheme.Fill(ring);
                if (!UISkin.ApplyImage(ring, "minimap_ring")) ring.generateVisualContent += DrawRing;
                Add(ring);

                north = ImagineTheme.TextLabel("N", 22f, ImagineTheme.OrPale, ImagineTheme.TitleFont);
                north.style.position = Position.Absolute;
                north.style.width = 24f;
                north.style.unityTextAlign = TextAnchor.MiddleCenter;
                ImagineTheme.TextShadow(north, 3f, 1f);
                Add(north);
            }

            private void Build()
            {
                built = true;
                Texture2D tex = WorldMap.Texture;
                mapPixels = size / MetersAcross * WorldMap.WorldSize;
                map.style.width = mapPixels;
                map.style.height = mapPixels;
                ImagineTheme.Background(map, tex);
                map.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
                foreach (var lm in WorldMap.Landmarks)
                {
                    Vector2 uv = WorldMap.ToUV(lm.position);
                    float d = lm.kind == WorldMap.Kind.Village ? 12f : 9f;
                    var dot = UISkin.Icon(WorldMap.IconOf(lm.kind), d * 1.6f);
                    if (dot != null) d *= 1.6f;
                    else
                    {
                        dot = new VisualElement { pickingMode = PickingMode.Ignore };
                        dot.style.width = d; dot.style.height = d;
                        ImagineTheme.Radius(dot, d * 0.5f);
                        dot.style.backgroundColor = WorldMap.ColorOf(lm.kind);
                        ImagineTheme.Border(dot, 1f, new Color(0f, 0f, 0f, 0.8f));
                    }
                    dot.style.position = Position.Absolute;
                    dot.style.left = uv.x * mapPixels - d * 0.5f;
                    dot.style.top = (1f - uv.y) * mapPixels - d * 0.5f;
                    // Les pictos restent droits quand la carte tourne.
                    if (WorldMap.IconOf(lm.kind) != null && UISkin.Has(WorldMap.IconOf(lm.kind))) pictos.Add(dot);
                    map.Add(dot);
                }
            }

            public void Tick(Transform player)
            {
                if (!built) Build();
                Camera cam = Camera.main;
                float camYaw = cam != null ? cam.transform.eulerAngles.y : player.eulerAngles.y;
                Vector2 uv = WorldMap.ToUV(player.position);
                float px = uv.x * mapPixels, py = (1f - uv.y) * mapPixels;
                map.style.left = size * 0.5f - px;
                map.style.top = size * 0.5f - py;
                map.style.transformOrigin = new TransformOrigin(px, py, 0f);
                map.style.rotate = new Rotate(Angle.Degrees(-camYaw));
                foreach (var picto in pictos) picto.style.rotate = new Rotate(Angle.Degrees(camYaw));
                arrow.style.rotate = new Rotate(Angle.Degrees(player.eulerAngles.y - camYaw));
                // Le N sur l'anneau, à l'angle du nord.
                float a = -camYaw * Mathf.Deg2Rad;
                float r = size * 0.5f - 2f;
                north.style.left = size * 0.5f + Mathf.Sin(a) * r - 12f;
                north.style.top = size * 0.5f - Mathf.Cos(a) * r - 14f;
            }

            private void DrawRing(MeshGenerationContext mgc)
            {
                var p = mgc.painter2D;
                var c = new Vector2(size * 0.5f, size * 0.5f);
                float r = size * 0.5f;
                p.lineWidth = 9f; p.strokeColor = ImagineTheme.OrProfond;
                p.BeginPath(); p.Arc(c, r - 4f, Angle.Degrees(0f), Angle.Degrees(360f)); p.Stroke();
                p.lineWidth = 3f; p.strokeColor = ImagineTheme.OrAncien;
                p.BeginPath(); p.Arc(c, r - 4f, Angle.Degrees(0f), Angle.Degrees(360f)); p.Stroke();
                p.lineWidth = 1f; p.strokeColor = ImagineTheme.WithAlpha(ImagineTheme.OrPale, 0.6f);
                p.BeginPath(); p.Arc(c, r - 9f, Angle.Degrees(0f), Angle.Degrees(360f)); p.Stroke();
                // Graduations tous les 30°.
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    var dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
                    Ornament.Line(p, c + dir * (r - 9f), c + dir * (r - 15f), ImagineTheme.WithAlpha(ImagineTheme.OrPale, 0.55f), 1.2f);
                }
            }

            private static void DrawArrow(MeshGenerationContext mgc)
            {
                var p = mgc.painter2D;
                p.fillColor = new Color(1f, 0.95f, 0.85f);
                p.strokeColor = new Color(0.1f, 0.06f, 0.02f);
                p.lineWidth = 1.5f;
                p.BeginPath();
                p.MoveTo(new Vector2(11f, 1f));
                p.LineTo(new Vector2(19f, 20f));
                p.LineTo(new Vector2(11f, 15f));
                p.LineTo(new Vector2(3f, 20f));
                p.ClosePath();
                p.Fill();
                p.Stroke();
            }
        }
    }

    /// <summary>
    /// Les premiers objectifs affichés sous la mini-carte (maquette : « Premiers pas »).
    /// Ils se lisent d'après le sac : pas de sauvegarde à part, ils restent justes après un chargement.
    /// </summary>
    public static class Objectives
    {
        public class Step
        {
            public string title;
            public readonly List<(string, bool)> lines = new List<(string, bool)>();
        }

        private static GameContent content;
        private static float doneSince = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { content = null; doneSince = -1f; }

        public static Step Current(Inventory inventory, PlayerEquipment equipment)
        {
            if (inventory == null) return null;
            if (content == null)
            {
                var builder = Object.FindFirstObjectByType<TestSceneBuilder>();
                content = builder != null ? builder.Content : null;
                if (content == null) return null;
            }
            bool HasTool(ItemData item) => item != null && (inventory.Count(item) > 0);

            int wood = Mathf.Min(5, inventory.Count(content.Wood));
            int stone = Mathf.Min(5, inventory.Count(content.Stone));
            bool axe = HasTool(content.StoneAxe);
            bool pick = HasTool(content.StonePickaxe);
            var step = new Step { title = "Premiers pas" };
            step.lines.Add(($"Ramasser du bois ({(axe ? 5 : wood)}/5)", axe || wood >= 5));
            step.lines.Add(($"Collecter des pierres ({(axe && pick ? 5 : stone)}/5)", (axe && pick) || stone >= 5));
            step.lines.Add(("Fabriquer une hache en pierre [C]", axe));
            step.lines.Add(("Fabriquer une pioche en pierre", pick));

            bool done = axe && pick;
            if (!done) { doneSince = -1f; return step; }
            if (doneSince < 0f) doneSince = Time.time;
            if (Time.time - doneSince < 6f) { step.title = "Premiers pas — accompli !"; return step; }

            var next = new Step { title = "Le village" };
            next.lines.Add(("Parler aux villageois [E]", false));
            next.lines.Add(("Explorer la carte du monde [M]", false));
            return next;
        }
    }
}
