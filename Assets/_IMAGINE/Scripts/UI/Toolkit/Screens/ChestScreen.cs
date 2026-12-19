using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// LE COFFRE : ton inventaire à gauche, le coffre à droite. Un clic sur une case la fait passer de l'autre côté.
    /// Le monde continue de tourner ; on s'éloigne de plus de 5 m, l'écran se ferme.
    /// </summary>
    public class ChestScreen : UIScreen
    {
        private readonly StorageChest chest;
        private GameObject player;
        private Inventory inventory;
        private PlayerEquipment equipment;
        private readonly List<ItemSlotView> mine = new List<ItemSlotView>(), theirs = new List<ItemSlotView>();
        private VisualElement mineGrid, chestGrid;
        private Label detail, mineCount, chestCount;
        private IVisualElementScheduledItem ticker;

        public ChestScreen(StorageChest chest) => this.chest = chest;

        public override bool PausesGame => false;
        public override KeyCode[] CloseKeys => new[] { KeyCode.E };

        protected override void Build()
        {
            player = GameObject.FindGameObjectWithTag("Player");
            inventory = player != null ? player.GetComponent<Inventory>() : null;
            equipment = player != null ? player.GetComponent<PlayerEquipment>() : null;

            Root.style.alignItems = Align.Center;
            Root.style.justifyContent = Justify.Center;
            Root.style.backgroundColor = new Color(0f, 0f, 0f, 0.45f);

            var panel = new OrnatePanel();
            panel.style.width = 1340f;
            panel.style.height = 720f;
            Root.Add(panel);
            var title = new TitleBanner(chest != null ? chest.chestName : "Coffre");
            title.style.alignSelf = Align.FlexStart;
            title.style.marginLeft = 80f;
            panel.Content.Add(title);

            var body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1;
            body.style.justifyContent = Justify.SpaceBetween;
            panel.Content.Add(body);
            mineGrid = Column(body, "Ton inventaire", out mineCount);
            var arrows = ImagineTheme.TextLabel("⇄", 48f, ImagineTheme.OrAncien, ImagineTheme.TitleFont);
            arrows.style.alignSelf = Align.Center;
            body.Add(arrows);
            chestGrid = Column(body, "Coffre", out chestCount);

            detail = ImagineTheme.TextLabel("", 18f, ImagineTheme.Encre);
            detail.enableRichText = true;
            detail.style.whiteSpace = WhiteSpace.Normal;
            detail.style.minHeight = 50f;
            // La description de l'objet survolé, dans un encadré en creux (skin) sous les deux colonnes.
            var detailBox = new VisualElement();
            detailBox.style.marginTop = 10f;
            detailBox.style.marginBottom = 6f;
            if (UISkin.ApplyBox(detailBox, "inset")) ImagineTheme.Padding(detailBox, 10f, 18f);
            detailBox.Add(detail);
            panel.Content.Add(detailBox);
            panel.Content.Add(ImagineTheme.TextLabel("Clic : passer la case de l'autre côté  ·  Échap ou E : fermer", 16f, ImagineTheme.EncreDouce));
        }

        private VisualElement Column(VisualElement body, string name, out Label count)
        {
            var col = new VisualElement();
            col.style.width = 580f;
            col.style.flexGrow = 0;
            body.Add(col);
            var head = new VisualElement();
            head.style.flexDirection = FlexDirection.Row;
            head.style.alignItems = Align.FlexEnd;
            head.style.marginBottom = 8f;
            var t = ImagineTheme.TextLabel(name, 26f, ImagineTheme.OrPale, ImagineTheme.TitleFont);
            t.style.flexGrow = 1;
            head.Add(t);
            count = ImagineTheme.TextLabel("", 17f, ImagineTheme.EncreDouce);
            head.Add(count);
            col.Add(head);
            col.Add(new OrnamentLine(580f, 5f) { style = { marginBottom = 8f } });
            var grid = new VisualElement();
            grid.style.flexDirection = FlexDirection.Row;
            grid.style.flexWrap = Wrap.Wrap;
            grid.style.alignContent = Align.FlexStart;
            grid.style.flexGrow = 1;
            // Les cases posées dans l'encadré en creux du skin (comme la grille de l'inventaire de la maquette).
            if (UISkin.ApplyBox(grid, "inset")) { grid.style.paddingTop = 12f; grid.style.paddingBottom = 4f; grid.style.paddingLeft = 14f; grid.style.paddingRight = 6f; }
            col.Add(grid);
            return grid;
        }

        public override void OnShow()
        {
            base.OnShow();
            if (chest != null)
            {
                chest.NotifyOpened();
                chest.Storage.OnChanged += Refresh;
            }
            if (inventory != null) inventory.OnChanged += Refresh;
            Refresh();
            if (ticker == null) ticker = Root.schedule.Execute(CheckDistance).Every(500);
            else ticker.Resume();
        }

        public override void OnHide()
        {
            ticker?.Pause();
            if (chest != null)
            {
                chest.Storage.OnChanged -= Refresh;
                chest.NotifyClosed();
            }
            if (inventory != null) inventory.OnChanged -= Refresh;
        }

        private void CheckDistance()
        {
            if (chest == null || player == null || Vector3.Distance(player.transform.position, chest.transform.position) > 5f)
            {
                ticker?.Pause();
                if (UI != null && UI.Top == this) UI.Pop();
            }
        }

        private void Refresh()
        {
            if (inventory == null || chest == null) return;
            Fill(mineGrid, mine, inventory, chest.Storage, true);
            Fill(chestGrid, theirs, chest.Storage, inventory, false);
            mineCount.text = $"{Used(inventory)} / {inventory.Slots.Count} cases";
            chestCount.text = $"{Used(chest.Storage)} / {chest.Storage.Slots.Count} cases";
            if (FirstFocus == null && mine.Count > 0) FirstFocus = mine[0];
        }

        private static int Used(Inventory inv)
        {
            int n = 0;
            foreach (var s in inv.Slots) if (!s.IsEmpty) n++;
            return n;
        }

        private void Fill(VisualElement grid, List<ItemSlotView> views, Inventory from, Inventory to, bool showEquipped)
        {
            var slots = from.Slots;
            while (views.Count < slots.Count)
            {
                int index = views.Count;
                var view = new ItemSlotView(80f);
                view.Clicked = () => Transfer(from, to, index);
                view.Hovered = () => Describe(from, index);
                view.RegisterCallback<NavigationSubmitEvent>(_ => Transfer(from, to, index));
                view.RegisterCallback<FocusInEvent>(_ => Describe(from, index));
                views.Add(view);
                grid.Add(view);
            }
            for (int i = 0; i < views.Count; i++)
            {
                bool exists = i < slots.Count;
                views[i].style.display = exists ? DisplayStyle.Flex : DisplayStyle.None;
                if (!exists) continue;
                InventorySlot s = slots[i];
                views[i].Show(s.IsEmpty ? null : s.item, s.amount, s.durability, showEquipped && equipment != null && !s.IsEmpty && equipment.IsEquippedSlot(i));
            }
        }

        private void Transfer(Inventory from, Inventory to, int index)
        {
            if (index >= from.Slots.Count || from.Slots[index].IsEmpty) return;
            from.TransferSlotTo(index, to);
            Refresh();
        }

        private void Describe(Inventory from, int index)
        {
            if (index >= from.Slots.Count || from.Slots[index].IsEmpty) { detail.text = ""; return; }
            ItemData item = from.Slots[index].item;
            string name = item.isUnique ? $"<color=#e8c27c>★ {item.displayName}</color>" : item.displayName;
            detail.text = $"<b>{name}</b>  <color=#a89c86>{ItemTexts.Category(item)}</color>\n{item.description}";
        }
    }

    /// <summary>L'écran de mort, posé sur le jeu (pas un écran de la pile : rien à cliquer, on réapparaît tout seul).</summary>
    public class DeathOverlay : VisualElement
    {
        private float shownAt = -1f;

        public DeathOverlay()
        {
            pickingMode = PickingMode.Ignore;
            ImagineTheme.Fill(this);
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            style.backgroundColor = new Color(0.16f, 0.02f, 0.01f, 0.6f);
            var vignette = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(vignette);
            ImagineTheme.Background(vignette, ImagineTheme.Vignette);
            Add(vignette);

            // Le skin : le texte dans le panneau de cuir et d'or de la maquette, posé sur le voile rouge.
            VisualElement host = this;
            if (UISkin.Has("panel"))
            {
                var panel = new OrnatePanel { pickingMode = PickingMode.Ignore };
                panel.style.width = 900f;
                panel.style.alignItems = Align.Center;
                panel.Content.style.alignItems = Align.Center;
                ImagineTheme.Padding(panel.Content, 18f, 30f);
                Add(panel);
                host = panel.Content;
            }
            var title = ImagineTheme.TitleLabel("Vous êtes mort", 96f, ImagineTheme.OrPale, 4f);
            title.style.unityTextOutlineWidth = 0.1f;
            title.style.unityTextOutlineColor = ImagineTheme.OrProfond;
            ImagineTheme.TextShadow(title, 16f, 1f);
            host.Add(title);
            host.Add(new OrnamentLine(520f, 7f) { style = { marginTop = 4f, marginBottom = 14f } });
            var sub = ImagineTheme.TextLabel("Votre légende n'est pas finie… vous allez vous relever.", 26f, ImagineTheme.Encre, ImagineTheme.TitleItalicFont);
            ImagineTheme.TextShadow(sub, 8f, 1f);
            host.Add(sub);
            style.display = DisplayStyle.None;
        }

        public void Tick(bool dead)
        {
            if (dead && shownAt < 0f) shownAt = Time.unscaledTime;
            if (!dead) shownAt = -1f;
            style.display = dead ? DisplayStyle.Flex : DisplayStyle.None;
            if (dead) style.opacity = Mathf.Clamp01((Time.unscaledTime - shownAt) / 0.8f);
        }
    }
}
