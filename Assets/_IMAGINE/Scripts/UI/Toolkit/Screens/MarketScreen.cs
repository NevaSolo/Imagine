using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// LE MARCHÉ DU VILLAGE (maquette docs/pdf) : à gauche le marchand (portrait, salutation),
    /// à droite le tableau Objet / Prix / Stock, et en bas les onglets « Acheter » et « Vendre ».
    /// Ouvert par Merchant.Interact → GameHUD.OpenShop. Le monde continue de tourner (comme l'inventaire).
    /// </summary>
    public class MarketScreen : UIScreen
    {
        private readonly Merchant merchant;
        private Inventory inventory;
        private bool selling;
        private int selected;
        private VisualElement table;
        private Label goldLabel, status, header;
        private ImagineButton buyTab, sellTab, action;
        private readonly List<ItemData> rows = new List<ItemData>();

        public MarketScreen(Merchant merchant) => this.merchant = merchant;

        public override bool PausesGame => false;

        protected override void Build()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            inventory = player != null ? player.GetComponent<Inventory>() : null;

            Root.style.alignItems = Align.Center;
            Root.style.justifyContent = Justify.Center;
            Root.style.backgroundColor = new Color(0f, 0f, 0f, 0.45f);

            var panel = new OrnatePanel();
            panel.style.width = 1180f;
            panel.style.height = 720f;
            Root.Add(panel);
            var title = new TitleBanner("Marché du village");
            title.style.alignSelf = Align.FlexStart;
            title.style.marginLeft = 80f;
            panel.Content.Add(title);

            var body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1;
            panel.Content.Add(body);

            // ---- Le marchand
            var left = new VisualElement();
            left.style.width = 360f;
            left.style.marginRight = 24f;
            body.Add(left);
            var face = new VisualElement();
            face.style.width = 340f; face.style.height = 340f;
            string raceId = merchant != null && merchant.brain != null ? merchant.brain.raceId : "humain";
            Texture2D portrait = ImagineTheme.OptionalImage("Races/" + raceId) ?? ImagineTheme.OptionalImage("Races/humain");
            ImagineTheme.Background(face, portrait);
            face.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            // Le cadre de bronze des portraits (skin, centre transparent), sinon un liseré.
            if (!UISkin.AddFrame(face)) ImagineTheme.Border(face, 2f, ImagineTheme.OrAncien);
            left.Add(face);
            var name = ImagineTheme.TextLabel(merchant != null ? merchant.merchantName : "Marchand", 30f, ImagineTheme.OrPale, ImagineTheme.TitleFont);
            name.style.marginTop = 12f;
            left.Add(name);
            left.Add(ImagineTheme.TextLabel("Bienvenue, voyageur !\nQue puis-je faire pour toi ?", 19f, ImagineTheme.Encre, ImagineTheme.TitleItalicFont));
            var goldRow = new VisualElement();
            goldRow.style.flexDirection = FlexDirection.Row;
            goldRow.style.alignItems = Align.Center;
            goldRow.style.marginTop = 14f;
            left.Add(goldRow);
            var coin = UISkin.Icon("icon_coin", 26f);
            if (coin != null) { coin.style.marginRight = 6f; goldRow.Add(coin); }
            goldLabel = ImagineTheme.TextLabel("", 20f, ImagineTheme.Or, ImagineTheme.TextMediumFont);
            goldRow.Add(goldLabel);

            // ---- Le tableau
            var right = new VisualElement();
            right.style.flexGrow = 1;
            body.Add(right);
            header = ImagineTheme.TextLabel("", 18f, ImagineTheme.OrAncien, ImagineTheme.TextBoldFont);
            right.Add(HeaderRow());
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1;
            scroll.style.backgroundColor = new Color(0f, 0f, 0f, 0.25f);
            ImagineTheme.Border(scroll, 1f, ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.5f));
            UISkin.ApplyBox(scroll, "inset");
            right.Add(scroll);
            table = scroll.contentContainer;

            status = ImagineTheme.TextLabel("", 17f, ImagineTheme.EncreDouce);
            status.style.marginTop = 8f;
            status.style.minHeight = 24f;
            right.Add(status);

            var buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.justifyContent = Justify.FlexEnd;
            buttons.style.marginTop = 6f;
            right.Add(buttons);
            buyTab = new ImagineButton("Acheter", () => { selling = false; selected = 0; Refresh(); }, ImagineButton.Kind.Secondary, 52f);
            sellTab = new ImagineButton("Vendre", () => { selling = true; selected = 0; Refresh(); }, ImagineButton.Kind.Secondary, 52f);
            action = new ImagineButton("Acheter 1", DoAction, ImagineButton.Kind.Primary, 52f);
            foreach (var b in new[] { buyTab, sellTab, action }) { b.style.width = 210f; b.style.marginLeft = 12f; buttons.Add(b); }
            FirstFocus = action;

            if (merchant != null) merchant.OnStockChanged += Refresh;
            if (inventory != null) inventory.OnChanged += Refresh;
            Refresh();
        }

        public override void OnHide()
        {
            if (merchant != null) merchant.OnStockChanged -= Refresh;
            if (inventory != null) inventory.OnChanged -= Refresh;
        }

        private VisualElement HeaderRow()
        {
            var r = new VisualElement();
            r.style.flexDirection = FlexDirection.Row;
            ImagineTheme.Padding(r, 6f, 12f);
            r.Add(Cell("Objet", 1f, ImagineTheme.OrAncien, true));
            r.Add(Cell("Prix", 0f, ImagineTheme.OrAncien, true, 120f));
            r.Add(Cell("Stock", 0f, ImagineTheme.OrAncien, true, 120f));
            return r;
        }

        private static Label Cell(string text, float grow, Color color, bool bold = false, float width = 0f)
        {
            var l = ImagineTheme.TextLabel(text, 19f, color, bold ? ImagineTheme.TextBoldFont : ImagineTheme.TextFont);
            l.style.flexGrow = grow;
            if (width > 0f) { l.style.width = width; l.style.unityTextAlign = TextAnchor.MiddleRight; }
            return l;
        }

        private void Refresh()
        {
            if (merchant == null || inventory == null) return;
            int gold = inventory.Count(merchant.currency);
            goldLabel.text = $"Ton or : {gold}";
            buyTab.SetAvailable(selling);
            sellTab.SetAvailable(!selling);
            rows.Clear();
            table.Clear();

            if (!selling)
            {
                foreach (var entry in merchant.stock)
                {
                    if (entry.item == null) continue;
                    int price = merchant.BuyPrice(entry, inventory);
                    AddRow(entry.item, price.ToString(), entry.InStock ? entry.quantity.ToString() : "Rupture",
                           entry.InStock && gold >= price);
                }
            }
            else
            {
                var listed = new HashSet<ItemData>();
                foreach (var slot in inventory.Slots)
                {
                    if (slot.IsEmpty || !merchant.CanSell(slot.item) || !listed.Add(slot.item)) continue;
                    AddRow(slot.item, "+" + merchant.SellPrice(slot.item, inventory), inventory.Count(slot.item).ToString(), true);
                }
                if (listed.Count == 0) table.Add(ImagineTheme.TextLabel("Rien à vendre pour l'instant.", 18f, ImagineTheme.EncreDouce));
            }
            selected = Mathf.Clamp(selected, 0, Mathf.Max(0, rows.Count - 1));
            Highlight();
            action.Text = selling ? "Vendre 1" : "Acheter 1";
            action.SetAvailable(rows.Count > 0);
        }

        private void AddRow(ItemData item, string price, string stock, bool affordable)
        {
            int index = rows.Count;
            rows.Add(item);
            var r = new VisualElement { focusable = true };
            r.style.flexDirection = FlexDirection.Row;
            r.style.alignItems = Align.Center;
            r.style.height = 46f;
            ImagineTheme.Padding(r, 0f, 12f);
            r.style.borderBottomWidth = 1f;
            r.style.borderBottomColor = ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.2f);
            var icon = new ItemIcon(34f);
            icon.Item = item;
            // L'objet dans une petite case du skin (maquette : chaque ligne a sa vignette encadrée).
            var iconBox = new VisualElement { pickingMode = PickingMode.Ignore };
            iconBox.style.marginRight = 10f;
            if (UISkin.ApplyBox(iconBox, "slot"))
            {
                iconBox.style.width = 42f; iconBox.style.height = 42f;
                iconBox.style.alignItems = Align.Center;
                iconBox.style.justifyContent = Justify.Center;
                iconBox.style.unitySliceScale = 0.35f;
            }
            iconBox.Add(icon);
            r.Add(iconBox);
            r.Add(Cell(item.displayName, 1f, affordable ? ImagineTheme.Encre : ImagineTheme.EncreDouce));
            // Le prix, précédé de la pièce d'or (maquette).
            var priceCell = new VisualElement { pickingMode = PickingMode.Ignore };
            priceCell.style.width = 120f;
            priceCell.style.flexDirection = FlexDirection.Row;
            priceCell.style.alignItems = Align.Center;
            priceCell.style.justifyContent = Justify.FlexEnd; // aligné à droite sous « Prix »
            var coin = UISkin.Icon("icon_coin", 18f);
            if (coin != null) { coin.style.marginRight = 6f; priceCell.Add(coin); }
            var priceLabel = Cell(price, 0f, affordable ? ImagineTheme.Or : ImagineTheme.Alerte);
            priceCell.Add(priceLabel);
            r.Add(priceCell);
            r.Add(Cell(stock, 0f, ImagineTheme.Encre, false, 120f));
            r.AddManipulator(new Clickable(() => { selected = index; Highlight(); }));
            r.RegisterCallback<ClickEvent>(e => { if (e.clickCount == 2) { selected = index; DoAction(); } });
            r.RegisterCallback<NavigationSubmitEvent>(_ => { selected = index; DoAction(); });
            r.RegisterCallback<FocusInEvent>(_ => { selected = index; Highlight(); });
            r.RegisterCallback<PointerEnterEvent>(_ => { hovered = index; Highlight(); });
            r.RegisterCallback<PointerLeaveEvent>(_ => { if (hovered == index) hovered = -1; Highlight(); });
            table.Add(r);
        }

        private int hovered = -1;

        private void Highlight()
        {
            for (int i = 0; i < table.childCount; i++)
            {
                var row = table[i];
                bool on = i == selected && i < rows.Count, over = i == hovered && i < rows.Count;
                // Le skin : la ligne dorée (choisie) ou éclairée (survol) de l'artisanat ; sinon le fond « sélection ».
                if ((on && UISkin.ApplyBox(row, "row_selected")) || (!on && over && UISkin.ApplyBox(row, "row_hover"))) continue;
                UISkin.Clear(row);
                ImagineTheme.Background(row, on ? ImagineTheme.Selected : null);
                row.style.borderBottomWidth = 1f;
                row.style.borderBottomColor = ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.2f);
            }
        }

        private void DoAction()
        {
            if (merchant == null || inventory == null || selected < 0 || selected >= rows.Count) return;
            ItemData item = rows[selected];
            bool ok;
            if (selling) ok = merchant.Sell(item, inventory);
            else
            {
                var entry = merchant.EntryFor(item);
                ok = entry != null && merchant.Buy(entry, inventory);
            }
            status.style.color = ok ? ImagineTheme.VieOk : ImagineTheme.Alerte;
            status.text = ok ? (selling ? $"Vendu : {item.displayName}" : $"Acheté : {item.displayName}")
                             : (selling ? "Le marchand n'en veut pas." : "Pas assez d'or, ou plus en stock.");
            Refresh();
        }
    }
}
