using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// L'INVENTAIRE (Tab ou I) : à gauche l'équipement et l'état du personnage, au centre la grille des objets
    /// (filtrée par onglets), à droite la fiche de l'objet choisi (icône, effets, histoire, Utiliser / Équiper / Jeter).
    ///
    /// Le jeu continue pendant ce temps (survie !) : seules la souris et les touches sont prises par l'écran.
    ///   Clic : choisir · double-clic ou Entrée : utiliser / équiper · Tab, I ou Échap : fermer.
    /// </summary>
    public class InventoryScreen : UIScreen
    {
        private static readonly string[] Filters = { "Tous", "Équipement", "Consommables", "Ressources", "Divers" };

        public override bool PausesGame => false;
        public override KeyCode[] CloseKeys => new[] { KeyCode.Tab, KeyCode.I };

        private GameObject player;
        private Inventory inventory;
        private PlayerEquipment equipment;
        private Health health;
        private SurvivalStats survival;
        private ItemData currency;

        private readonly List<ItemSlotView> slots = new List<ItemSlotView>();
        private readonly List<VisualElement> filterTabs = new List<VisualElement>();
        private readonly List<Label> filterLabels = new List<Label>();
        private int filter, selectedIndex = -1;

        private ItemSlotView handSlot, armorSlot;
        private Label goldLabel, capacityLabel, statsLabel, status;
        private VisualElement capacityFill;
        private HudView.Gauge capacityGauge;
        // La fiche
        private ItemIcon detailIcon;
        private Label detailName, detailCategory, detailDescription, detailStats, detailLore;
        private ImagineButton useButton, dropButton;
        private VisualElement detailBox;

        protected override void Build()
        {
            player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                inventory = player.GetComponent<Inventory>();
                equipment = player.GetComponent<PlayerEquipment>();
                health = player.GetComponent<Health>();
                survival = player.GetComponent<SurvivalStats>();
            }
            currency = GameHUD.Instance != null ? GameHUD.Instance.currency : null;

            var shade = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(shade);
            shade.style.backgroundColor = new Color(0.02f, 0.015f, 0.01f, 0.55f);
            Root.Add(shade);
            Root.style.alignItems = Align.Center;
            Root.style.justifyContent = Justify.Center;

            var panel = new OrnatePanel();
            panel.style.width = 1560f;
            panel.style.height = 860f;
            Root.Add(panel);

            // ---- En-tête : titre, or
            var header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.justifyContent = Justify.Center;
            panel.Content.Add(header);
            header.Add(new TitleBanner("Inventaire", 28f));
            // L'or : la pièce de la maquette devant le montant.
            var gold = new VisualElement();
            gold.style.position = Position.Absolute;
            gold.style.right = 6f;
            gold.style.top = 8f;
            gold.style.flexDirection = FlexDirection.Row;
            gold.style.alignItems = Align.Center;
            header.Add(gold);
            var coin = UISkin.Icon("icon_coin", 30f);
            if (coin != null) { coin.style.marginRight = 8f; gold.Add(coin); }
            goldLabel = ImagineTheme.TextLabel("", 26f, ImagineTheme.Or, ImagineTheme.TextBoldFont);
            gold.Add(goldLabel);

            var body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1;
            panel.Content.Add(body);

            body.Add(BuildEquipmentColumn());
            body.Add(BuildGridColumn());
            body.Add(BuildDetailColumn());

            // ---- Pied : aide
            var hint = ImagineTheme.TextLabel("Clic : choisir  ·  Double-clic ou Entrée : utiliser / équiper  ·  Tab, I ou Échap : fermer",
                                              15f, ImagineTheme.EncreDouce);
            hint.style.unityTextAlign = TextAnchor.MiddleCenter;
            hint.style.marginTop = ImagineTheme.Espace2;
            panel.Content.Add(hint);
        }

        // ================================================================== Colonnes

        private VisualElement BuildEquipmentColumn()
        {
            var column = Column(300f);
            column.Add(SectionTitle("Équipement"));

            handSlot = EquipSlot(column, "Main", () => equipment != null ? equipment.MainHandIndex : -1);
            armorSlot = EquipSlot(column, "Armure", () => equipment != null ? equipment.ArmorIndex : -1);

            var soon = ImagineTheme.TextLabel("Tête, mains, pieds et bijoux arriveront avec les nouvelles pièces d'équipement.", 14f, ImagineTheme.EncreDouce);
            soon.style.marginBottom = ImagineTheme.Espace3;
            column.Add(soon);

            column.Add(new OrnamentLine(260f, 5f) { style = { marginBottom = ImagineTheme.Espace3 } });
            column.Add(SectionTitle("Personnage"));
            statsLabel = ImagineTheme.TextLabel("", 17f, ImagineTheme.Encre);
            statsLabel.enableRichText = true;
            column.Add(statsLabel);
            return column;
        }

        private ItemSlotView EquipSlot(VisualElement column, string name, System.Func<int> index)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 6f;
            var slot = new ItemSlotView(84f);
            slot.Clicked = () => Select(index());
            slot.Hovered = () => { if (selectedIndex < 0) ShowDetails(index()); };
            slot.DoubleClicked = () => Use(index());
            row.Add(slot);
            var label = ImagineTheme.TextLabel(name, 19f, ImagineTheme.EncreDouce, ImagineTheme.TextMediumFont);
            label.name = "nom";
            row.Add(label);
            column.Add(row);
            return slot;
        }

        private VisualElement BuildGridColumn()
        {
            var column = Column(0f);
            column.style.flexGrow = 1;
            column.style.marginLeft = ImagineTheme.Espace4;
            column.style.marginRight = ImagineTheme.Espace4;

            // Les onglets (filtres), à l'horizontale.
            var tabs = new VisualElement();
            tabs.style.flexDirection = FlexDirection.Row;
            tabs.style.marginBottom = ImagineTheme.Espace3;
            column.Add(tabs);
            for (int i = 0; i < Filters.Length; i++)
            {
                int index = i;
                var tab = new VisualElement { focusable = true, tabIndex = 0 };
                tab.style.height = 40f;
                tab.style.justifyContent = Justify.Center;
                tab.style.marginRight = 6f;
                ImagineTheme.Padding(tab, 0f, 18f);
                ImagineTheme.Radius(tab, 2f);
                var label = ImagineTheme.TextLabel(Filters[i], 18f, ImagineTheme.EncreDouce, ImagineTheme.TextMediumFont);
                tab.Add(label);
                tab.AddManipulator(new Clickable(() => SetFilter(index)));
                tab.RegisterCallback<NavigationSubmitEvent>(_ => SetFilter(index));
                filterTabs.Add(tab);
                filterLabels.Add(label);
                tabs.Add(tab);
            }

            // La grille.
            var grid = new VisualElement();
            grid.style.flexDirection = FlexDirection.Row;
            grid.style.flexWrap = Wrap.Wrap;
            grid.style.alignContent = Align.FlexStart;
            // Les cases posées dans l'encadré en creux du skin (la grille sombre de la maquette).
            if (UISkin.ApplyBox(grid, "inset")) { grid.style.paddingTop = 14f; grid.style.paddingBottom = 6f; grid.style.paddingLeft = 14f; grid.style.paddingRight = 6f; }
            column.Add(grid);
            int count = inventory != null ? inventory.Slots.Count : 24;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                var slot = new ItemSlotView(92f);
                slot.Clicked = () => Select(index);
                slot.DoubleClicked = () => Use(index);
                slot.Hovered = () => { if (selectedIndex < 0) ShowDetails(index); };
                slots.Add(slot);
                grid.Add(slot);
            }

            // La place restante.
            var capacity = new VisualElement();
            capacity.style.flexDirection = FlexDirection.Row;
            capacity.style.alignItems = Align.Center;
            capacity.style.marginTop = ImagineTheme.Espace2;
            column.Add(capacity);
            if (UISkin.Has("gauge"))
            {
                // La jauge du HUD (cadre à pointe dorée, reflet) en or.
                capacityGauge = new HudView.Gauge(300f, 12f, new Color(0.85f, 0.62f, 0.25f));
                capacity.Add(capacityGauge);
            }
            else
            {
                var bar = new VisualElement();
                bar.style.width = 300f;
                bar.style.height = 8f;
                bar.style.backgroundColor = ImagineTheme.Trait;
                ImagineTheme.Radius(bar, 4f);
                capacityFill = new VisualElement();
                capacityFill.style.height = 8f;
                ImagineTheme.Background(capacityFill, ImagineTheme.Gold);
                ImagineTheme.Radius(capacityFill, 4f);
                bar.Add(capacityFill);
                capacity.Add(bar);
            }
            capacityLabel = ImagineTheme.TextLabel("", 17f, ImagineTheme.EncreDouce);
            capacityLabel.style.marginLeft = capacityGauge != null ? 26f : ImagineTheme.Espace3; // la pointe dorée de la jauge dépasse
            capacity.Add(capacityLabel);

            status = ImagineTheme.TextLabel("", 16f, ImagineTheme.VieOk);
            status.style.marginTop = ImagineTheme.Espace2;
            column.Add(status);
            return column;
        }

        private VisualElement BuildDetailColumn()
        {
            var column = Column(400f);
            detailBox = new VisualElement();
            detailBox.style.flexGrow = 1;
            detailBox.style.backgroundColor = new Color(0.07f, 0.06f, 0.05f, 0.7f);
            ImagineTheme.Border(detailBox, 1f, ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.45f));
            UISkin.ApplyBox(detailBox, "inset");
            ImagineTheme.Padding(detailBox, ImagineTheme.Espace3, 20f);
            column.Add(detailBox);

            var iconFrame = new VisualElement();
            iconFrame.style.alignSelf = Align.Center;
            iconFrame.style.width = 170f;
            iconFrame.style.height = 170f;
            iconFrame.style.alignItems = Align.Center;
            iconFrame.style.justifyContent = Justify.Center;
            iconFrame.style.marginBottom = ImagineTheme.Espace3;
            // Le cadre de l'objet : une grande case du skin (l'épée de la maquette est dans un cadre sombre), sinon le halo.
            if (!UISkin.ApplyBox(iconFrame, "slot")) ImagineTheme.Background(iconFrame, ImagineTheme.Vignette);
            detailIcon = new ItemIcon(150f);
            iconFrame.Add(detailIcon);
            detailBox.Add(iconFrame);

            detailName = ImagineTheme.TextLabel("", 30f, ImagineTheme.OrPale, ImagineTheme.TitleFont);
            detailBox.Add(detailName);
            detailCategory = ImagineTheme.TextLabel("", 15f, ImagineTheme.OrAncien, ImagineTheme.TextMediumFont);
            detailCategory.style.letterSpacing = 1f;
            detailCategory.style.marginBottom = ImagineTheme.Espace2;
            detailBox.Add(detailCategory);
            detailDescription = ImagineTheme.TextLabel("", 17f, ImagineTheme.Encre);
            detailDescription.style.marginBottom = ImagineTheme.Espace2;
            detailBox.Add(detailDescription);
            detailStats = ImagineTheme.TextLabel("", 16f, ImagineTheme.EncreDouce);
            detailBox.Add(detailStats);
            detailLore = ImagineTheme.TextLabel("", 16f, ImagineTheme.Legendaire, ImagineTheme.TitleItalicFont);
            detailLore.style.marginTop = ImagineTheme.Espace2;
            detailBox.Add(detailLore);

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            detailBox.Add(spacer);
            useButton = new ImagineButton("Utiliser", () => Use(selectedIndex), ImagineButton.Kind.Primary, 52f, 22f);
            detailBox.Add(useButton);
            dropButton = new ImagineButton("Jeter au sol", () => Drop(selectedIndex), ImagineButton.Kind.Secondary, 44f, 19f);
            dropButton.style.marginBottom = 0;
            detailBox.Add(dropButton);
            return column;
        }

        private static VisualElement Column(float width)
        {
            var column = new VisualElement();
            if (width > 0f) column.style.width = width;
            column.style.flexDirection = FlexDirection.Column;
            return column;
        }

        private static Label SectionTitle(string text)
        {
            var label = ImagineTheme.TitleLabel(text, 20f, ImagineTheme.OrAncien, 2f);
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            label.style.marginBottom = ImagineTheme.Espace2;
            return label;
        }

        // ================================================================== Ouverture, rafraîchissement

        public override void OnShow()
        {
            if (inventory != null) inventory.OnChanged += Refresh;
            if (equipment != null) equipment.OnChanged += Refresh;
            SetFilter(filter);
            selectedIndex = -1;
            Refresh();
            FirstFocus = slots.Count > 0 ? slots[0] : null;
            base.OnShow();
        }

        public override void OnHide()
        {
            if (inventory != null) inventory.OnChanged -= Refresh;
            if (equipment != null) equipment.OnChanged -= Refresh;
        }

        private void Refresh()
        {
            if (inventory == null) return;
            var all = inventory.Slots;
            int used = 0;
            for (int i = 0; i < slots.Count && i < all.Count; i++)
            {
                InventorySlot s = all[i];
                if (!s.IsEmpty) used++;
                bool visible = s.IsEmpty ? filter == 0 : Matches(s.item);
                slots[i].style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                slots[i].Show(s.IsEmpty ? null : s.item, s.amount, s.durability, equipment != null && equipment.IsEquippedSlot(i));
                slots[i].Selected = i == selectedIndex;
            }
            ShowEquip(handSlot, equipment != null ? equipment.MainHandIndex : -1);
            ShowEquip(armorSlot, equipment != null ? equipment.ArmorIndex : -1);

            goldLabel.text = currency != null ? $"{inventory.Count(currency)} or" : "";
            capacityLabel.text = $"{used} / {all.Count} cases";
            if (capacityGauge != null) capacityGauge.Set(used, all.Count);
            else capacityFill.style.width = Length.Percent(all.Count > 0 ? used * 100f / all.Count : 0f);

            statsLabel.text = StatsText();
            if (selectedIndex >= 0 && (selectedIndex >= all.Count || all[selectedIndex].IsEmpty)) selectedIndex = -1;
            ShowDetails(selectedIndex);
        }

        private void ShowEquip(ItemSlotView view, int index)
        {
            InventorySlot s = index >= 0 && index < inventory.Slots.Count ? inventory.Slots[index] : null;
            view.Show(s != null && !s.IsEmpty ? s.item : null, 1, s != null ? s.durability : -1, false);
            view.Selected = index >= 0 && index == selectedIndex;
        }

        private string StatsText()
        {
            var lines = new List<string>();
            if (health != null) lines.Add($"Vie : <b>{health.Current:0}</b> / {health.Max:0}");
            if (survival != null)
            {
                lines.Add($"Faim : <b>{survival.Hunger:0}</b> / {survival.maxHunger:0}");
                lines.Add($"Soif : <b>{survival.Thirst:0}</b> / {survival.maxThirst:0}");
            }
            if (equipment != null)
            {
                lines.Add($"Dégâts : <b>{equipment.Damage:0}</b>" + (equipment.MainHand == null ? " (à mains nues)" : ""));
                lines.Add($"Armure : <b>{(equipment.Armor != null ? equipment.Armor.armor * 100f : 0f):0} %</b>");
            }
            return string.Join("\n", lines);
        }

        // ================================================================== Filtres

        private void SetFilter(int index)
        {
            filter = index;
            for (int i = 0; i < filterTabs.Count; i++)
            {
                bool on = i == index;
                if (!UISkin.ApplyBox(filterTabs[i], on ? "tab_selected" : "tab"))
                {
                    ImagineTheme.Background(filterTabs[i], on ? ImagineTheme.Gold : ImagineTheme.Button);
                    ImagineTheme.Border(filterTabs[i], 1f, on ? ImagineTheme.OrProfond : ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.5f));
                }
                filterLabels[i].style.color = on ? ImagineTheme.OnBlason : ImagineTheme.EncreDouce;
            }
            Refresh();
        }

        private bool Matches(ItemData item)
        {
            switch (filter)
            {
                case 1: return item.category == ItemCategory.Tool || item.category == ItemCategory.Weapon || item.category == ItemCategory.Armor;
                case 2: return item.category == ItemCategory.Consumable;
                case 3: return item.category == ItemCategory.Resource;
                case 4: return item.category == ItemCategory.Currency;
                default: return true;
            }
        }

        // ================================================================== Sélection, fiche

        private void Select(int index)
        {
            if (inventory == null || index < 0 || index >= inventory.Slots.Count || inventory.Slots[index].IsEmpty)
            {
                selectedIndex = -1;
                Refresh();
                return;
            }
            selectedIndex = index == selectedIndex ? -1 : index;
            Refresh();
        }

        private void ShowDetails(int index)
        {
            InventorySlot s = inventory != null && index >= 0 && index < inventory.Slots.Count ? inventory.Slots[index] : null;
            ItemData item = s != null && !s.IsEmpty ? s.item : null;
            detailIcon.Item = item;
            if (item == null)
            {
                detailName.text = "Aucun objet choisi";
                detailCategory.text = "";
                detailDescription.text = "Clique sur un objet pour le voir ici. Double-clic pour l'utiliser ou l'équiper.";
                detailStats.text = "";
                detailLore.text = "";
                useButton.style.display = DisplayStyle.None;
                dropButton.style.display = DisplayStyle.None;
                return;
            }
            bool equipped = equipment != null && equipment.IsEquippedSlot(index);
            detailName.text = item.displayName;
            detailName.style.color = item.isUnique ? ImagineTheme.Or : ImagineTheme.OrPale;
            detailCategory.text = (ItemTexts.Category(item) + (equipped ? "  ·  équipé" : "") + (s.amount > 1 ? $"  ·  x{s.amount}" : "")).ToUpperInvariant();
            detailDescription.text = item.description ?? "";
            detailStats.text = string.Join("\n", ItemTexts.Stats(item, s));
            string lore = item.isUnique && !string.IsNullOrEmpty(item.lore) ? $"« {item.lore} »" : "";
            var record = item.isUnique ? WorldState.GetUniqueItem(item.id) : null;
            if (record != null) lore += (lore.Length > 0 ? "\n" : "") + $"Obtenu pour la première fois par {record.firstObtainedBy}.";
            detailLore.text = lore;

            bool actionable = index == selectedIndex;
            string verb = ItemTexts.UseVerb(item, equipped);
            useButton.style.display = actionable && verb != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (verb != null) useButton.Text = verb;
            dropButton.style.display = actionable ? DisplayStyle.Flex : DisplayStyle.None;
            dropButton.SetAvailable(!item.isUnique);
        }

        // ================================================================== Actions

        private void Use(int index)
        {
            if (equipment == null || inventory == null || index < 0 || index >= inventory.Slots.Count || inventory.Slots[index].IsEmpty) return;
            ItemData item = inventory.Slots[index].item;
            string verb = ItemTexts.UseVerb(item, equipment.IsEquippedSlot(index));
            equipment.UseSlot(index);
            status.style.color = ImagineTheme.VieOk;
            status.text = verb != null ? $"{verb} : {item.displayName}" : $"{item.displayName} : sert à fabriquer ou à vendre.";
            selectedIndex = !inventory.Slots[index].IsEmpty ? index : -1;
            Refresh();
        }

        private void Drop(int index)
        {
            if (inventory == null || player == null || index < 0 || index >= inventory.Slots.Count) return;
            InventorySlot slot = inventory.Slots[index];
            if (slot.IsEmpty) return;
            if (slot.item.isUnique)
            {
                status.style.color = ImagineTheme.Alerte;
                status.text = "Un objet unique ne peut pas être jeté. Rangez-le dans un coffre.";
                return;
            }
            InventorySlot taken = inventory.TakeSlot(index);
            if (taken == null) return;
            Vector3 pos = player.transform.position + player.transform.forward * 1.2f + Vector3.up * 0.4f;
            WorldItem.Spawn(taken.item, taken.amount, pos, taken.durability);
            MessageLog.Add($"Jeté : {taken.item.displayName} x{taken.amount}");
            status.style.color = ImagineTheme.EncreDouce;
            status.text = $"Jeté au sol : {taken.item.displayName} x{taken.amount}";
            selectedIndex = -1;
            Refresh();
        }
    }
}
