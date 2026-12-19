using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// L'ARTISANAT (C, ou [E] sur un établi, une forge, un feu de camp) : à gauche les catégories,
    /// au centre les recettes, à droite la fiche (objet, lieu requis, matériaux possédés / requis, « Fabriquer »).
    ///
    /// Les recettes qu'on ne connaît pas encore (apprises auprès d'Ysolde ou de Rurik) apparaissent grisées, avec qui les enseigne.
    /// Le jeu continue pendant ce temps. C ou Échap : fermer.
    /// </summary>
    public class CraftingScreen : UIScreen
    {
        private static readonly string[] Categories = { "Tout", "Outils", "Armes", "Armures", "Consommables", "Ressources" };

        public override bool PausesGame => false;
        public override KeyCode[] CloseKeys => new[] { KeyCode.C };

        private CraftingSystem crafting;
        private Inventory inventory;

        private VisualElement list, materials;
        private readonly List<RecipeData> shown = new List<RecipeData>();
        private readonly List<RecipeRow> rows = new List<RecipeRow>();
        private RecipeData selected;
        private int category;

        private ItemIcon detailIcon;
        private Label detailName, detailCategory, detailDescription, detailPlace, status;
        private ImagineButton craftButton;

        protected override void Build()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                crafting = player.GetComponent<CraftingSystem>();
                inventory = player.GetComponent<Inventory>();
            }

            var shade = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(shade);
            shade.style.backgroundColor = new Color(0.02f, 0.015f, 0.01f, 0.55f);
            Root.Add(shade);
            Root.style.alignItems = Align.Center;
            Root.style.justifyContent = Justify.Center;

            var panel = new OrnatePanel();
            panel.style.width = 1500f;
            panel.style.height = 820f;
            Root.Add(panel);
            panel.Content.Add(new TitleBanner("Artisanat", 28f));

            var body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1;
            panel.Content.Add(body);

            var tabs = new VerticalTabs(Categories, SetCategory);
            body.Add(tabs);

            // ---- La liste des recettes
            var middle = new VisualElement();
            middle.style.width = 470f;
            middle.style.marginRight = ImagineTheme.Espace4;
            body.Add(middle);
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden; // la molette suffit (pas de barre sans thème)
            middle.Add(scroll);
            list = scroll.contentContainer;

            // ---- La fiche
            var detail = new VisualElement();
            detail.style.flexGrow = 1;
            detail.style.backgroundColor = new Color(0.07f, 0.06f, 0.05f, 0.7f);
            ImagineTheme.Border(detail, 1f, ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.45f));
            UISkin.ApplyBox(detail, "inset");
            ImagineTheme.Padding(detail, ImagineTheme.Espace3, 24f);
            body.Add(detail);

            var top = new VisualElement();
            top.style.flexDirection = FlexDirection.Row;
            top.style.alignItems = Align.Center;
            detail.Add(top);
            var iconFrame = new VisualElement();
            iconFrame.style.width = 170f;
            iconFrame.style.height = 170f;
            iconFrame.style.alignItems = Align.Center;
            iconFrame.style.justifyContent = Justify.Center;
            ImagineTheme.Background(iconFrame, ImagineTheme.Vignette);
            detailIcon = new ItemIcon(150f);
            iconFrame.Add(detailIcon);
            top.Add(iconFrame);
            var titles = new VisualElement();
            titles.style.flexGrow = 1;
            titles.style.flexShrink = 1;
            titles.style.marginLeft = ImagineTheme.Espace3;
            top.Add(titles);
            detailName = ImagineTheme.TextLabel("", 32f, ImagineTheme.OrPale, ImagineTheme.TitleFont);
            titles.Add(detailName);
            detailCategory = ImagineTheme.TextLabel("", 15f, ImagineTheme.OrAncien, ImagineTheme.TextMediumFont);
            detailCategory.style.letterSpacing = 1f;
            titles.Add(detailCategory);
            detailDescription = ImagineTheme.TextLabel("", 17f, ImagineTheme.Encre);
            detailDescription.style.marginTop = ImagineTheme.Espace2;
            titles.Add(detailDescription);

            detail.Add(new OrnamentLine(560f, 6f) { style = { marginTop = ImagineTheme.Espace3, marginBottom = ImagineTheme.Espace3 } });

            detailPlace = ImagineTheme.TextLabel("", 18f, ImagineTheme.Encre);
            detailPlace.style.marginBottom = ImagineTheme.Espace3;
            detail.Add(detailPlace);

            var matTitle = ImagineTheme.TitleLabel("Matériaux requis", 20f, ImagineTheme.OrAncien, 2f);
            matTitle.style.unityTextAlign = TextAnchor.MiddleLeft;
            matTitle.style.marginBottom = ImagineTheme.Espace2;
            detail.Add(matTitle);
            materials = new VisualElement();
            materials.style.flexDirection = FlexDirection.Row;
            materials.style.flexWrap = Wrap.Wrap;
            detail.Add(materials);

            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            detail.Add(spacer);
            status = ImagineTheme.TextLabel("", 17f, ImagineTheme.VieOk);
            status.style.unityTextAlign = TextAnchor.MiddleCenter;
            status.style.marginBottom = ImagineTheme.Espace2;
            detail.Add(status);
            craftButton = new ImagineButton("Fabriquer", Craft, ImagineButton.Kind.Primary, 58f, 24f);
            craftButton.style.alignSelf = Align.Center;
            craftButton.style.width = 320f;
            craftButton.style.marginBottom = 0;
            detail.Add(craftButton);

            var hint = ImagineTheme.TextLabel("Clic : choisir  ·  Double-clic ou Entrée : fabriquer  ·  C ou Échap : fermer", 15f, ImagineTheme.EncreDouce);
            hint.style.unityTextAlign = TextAnchor.MiddleCenter;
            hint.style.marginTop = ImagineTheme.Espace2;
            panel.Content.Add(hint);

            tabs.Select(0); // « Tout »
        }

        public override void OnShow()
        {
            if (inventory != null) inventory.OnChanged += RefreshState;
            status.text = "";
            Rebuild();
            FirstFocus = rows.Count > 0 ? rows[0] : null;
            base.OnShow();
        }

        public override void OnHide()
        {
            if (inventory != null) inventory.OnChanged -= RefreshState;
        }

        // ================================================================== Recettes

        private void SetCategory(int index)
        {
            category = index;
            if (list != null) Rebuild();
        }

        private bool Matches(RecipeData r)
        {
            if (r == null || r.result == null) return false;
            switch (category)
            {
                case 1: return r.result.category == ItemCategory.Tool;
                case 2: return r.result.category == ItemCategory.Weapon;
                case 3: return r.result.category == ItemCategory.Armor;
                case 4: return r.result.category == ItemCategory.Consumable;
                case 5: return r.result.category == ItemCategory.Resource || r.result.category == ItemCategory.Currency;
                default: return true;
            }
        }

        private bool Known(RecipeData r) => crafting != null && crafting.Knows(r);

        /// <summary>Qui enseigne une recette qu'on ne connaît pas encore.</summary>
        private static string Teacher(RecipeData r)
        {
            switch (r.requiredStation)
            {
                case CraftingStationType.Campfire when r.result != null && r.result.id == "viande_sechee": return "Rurik, le chasseur";
                default: return "Ysolde, l'herboriste";
            }
        }

        private void Rebuild()
        {
            list.Clear();
            rows.Clear();
            shown.Clear();
            if (crafting == null) return;
            foreach (var r in crafting.knownRecipes) if (Matches(r) && !shown.Contains(r)) shown.Add(r);
            foreach (var r in crafting.learnableRecipes) if (Matches(r) && !shown.Contains(r)) shown.Add(r);
            foreach (var r in shown)
            {
                var row = new RecipeRow(r);
                RecipeData recipe = r;
                row.Clicked = () => Select(recipe);
                row.DoubleClicked = () => { Select(recipe); Craft(); };
                rows.Add(row);
                list.Add(row);
            }
            if (selected == null || !shown.Contains(selected)) selected = shown.Count > 0 ? shown[0] : null;
            RefreshState();
        }

        private void Select(RecipeData r)
        {
            selected = r;
            status.text = "";
            RefreshState();
        }

        private void RefreshState()
        {
            foreach (var row in rows)
                row.SetState(row.Recipe == selected, Known(row.Recipe), crafting != null && crafting.CanCraft(row.Recipe));
            ShowDetails();
        }

        private void ShowDetails()
        {
            materials.Clear();
            if (selected == null || selected.result == null)
            {
                detailIcon.Item = null;
                detailName.text = "Aucune recette";
                detailCategory.text = "";
                detailDescription.text = "";
                detailPlace.text = "";
                craftButton.SetAvailable(false);
                return;
            }
            ItemData result = selected.result;
            bool known = Known(selected);
            detailIcon.Item = result;
            detailName.text = result.displayName + (selected.resultAmount > 1 ? $"  x{selected.resultAmount}" : "");
            detailCategory.text = ItemTexts.Category(result).ToUpperInvariant();
            var stats = ItemTexts.Stats(result, null);
            detailDescription.text = (result.description ?? "") + (stats.Count > 0 ? "\n" + string.Join("  ·  ", stats) : "");

            string place = RecipeData.StationName(selected.requiredStation);
            bool here = crafting.HasStation(selected);
            detailPlace.text = selected.requiredStation == CraftingStationType.None
                ? "Lieu : à la main, n'importe où."
                : here ? $"Lieu : {place} — à portée."
                       : $"Lieu : {place} — <color=#ff9a6a>approche-toi d'un(e) {place.ToLower()}</color>.";
            detailPlace.enableRichText = true;

            foreach (var ing in selected.ingredients)
            {
                if (ing.item == null) continue;
                int owned = crafting.CountOwned(ing.item);
                var cell = new VisualElement();
                cell.style.alignItems = Align.Center;
                cell.style.marginRight = ImagineTheme.Espace3;
                var slot = new ItemSlotView(86f) { focusable = false };
                slot.Show(ing.item, ing.amount, -1, false, $"{owned}/{ing.amount}");
                slot.SetCountColor(owned >= ing.amount ? ImagineTheme.VieOk : ImagineTheme.Alerte);
                cell.Add(slot);
                var name = ImagineTheme.TextLabel(ing.item.displayName, 14f, ImagineTheme.EncreDouce);
                name.style.width = 92f;
                name.style.unityTextAlign = TextAnchor.UpperCenter;
                cell.Add(name);
                materials.Add(cell);
            }

            if (!known)
            {
                craftButton.Text = "Recette inconnue";
                craftButton.SetAvailable(false);
                status.style.color = ImagineTheme.EncreDouce;
                if (string.IsNullOrEmpty(status.text)) status.text = $"Cette recette s'apprend auprès de {Teacher(selected)}.";
                return;
            }
            craftButton.Text = "Fabriquer";
            craftButton.SetAvailable(crafting.CanCraft(selected));
        }

        private void Craft()
        {
            if (selected == null || crafting == null || !Known(selected)) return;
            if (!crafting.HasStation(selected))
            {
                status.style.color = ImagineTheme.Alerte;
                status.text = $"Il faut être près d'un(e) {RecipeData.StationName(selected.requiredStation).ToLower()}.";
                return;
            }
            if (!crafting.HasIngredients(selected))
            {
                status.style.color = ImagineTheme.Alerte;
                status.text = "Il manque des matériaux.";
                return;
            }
            if (crafting.Craft(selected))
            {
                status.style.color = ImagineTheme.VieOk;
                status.text = $"Fabriqué : {selected.DisplayName} x{selected.resultAmount}";
            }
            RefreshState();
        }

        // ================================================================== Une ligne de recette

        private class RecipeRow : VisualElement
        {
            public RecipeData Recipe { get; }
            public System.Action Clicked, DoubleClicked;
            private readonly ItemIcon icon;
            private readonly Label name, note;
            private bool hover, focused, selected, known, craftable;

            public RecipeRow(RecipeData recipe)
            {
                Recipe = recipe;
                focusable = true;
                tabIndex = 0;
                style.flexDirection = FlexDirection.Row;
                style.alignItems = Align.Center;
                style.height = 62f;
                style.marginBottom = 6f;
                ImagineTheme.Padding(this, 0f, 10f);
                ImagineTheme.Radius(this, 2f);

                icon = new ItemIcon(48f) { Item = recipe.result };
                Add(icon);
                var texts = new VisualElement();
                texts.style.marginLeft = 12f;
                texts.style.flexGrow = 1;
                Add(texts);
                name = ImagineTheme.TextLabel(recipe.DisplayName + (recipe.resultAmount > 1 ? $"  x{recipe.resultAmount}" : ""), 19f, ImagineTheme.Encre, ImagineTheme.TextMediumFont);
                texts.Add(name);
                note = ImagineTheme.TextLabel("", 14f, ImagineTheme.EncreDouce);
                texts.Add(note);

                RegisterCallback<PointerEnterEvent>(_ => { hover = true; Refresh(); });
                RegisterCallback<PointerLeaveEvent>(_ => { hover = false; Refresh(); });
                RegisterCallback<FocusInEvent>(_ => { focused = true; Refresh(); Clicked?.Invoke(); });
                RegisterCallback<FocusOutEvent>(_ => { focused = false; Refresh(); });
                RegisterCallback<ClickEvent>(e => { if (e.clickCount >= 2) DoubleClicked?.Invoke(); else Clicked?.Invoke(); });
                RegisterCallback<NavigationSubmitEvent>(_ => DoubleClicked?.Invoke());
                generateVisualContent += Draw;
                Ornament.RepaintOnResize(this);
            }

            public void SetState(bool isSelected, bool isKnown, bool canCraft)
            {
                selected = isSelected;
                known = isKnown;
                craftable = canCraft;
                note.text = !known ? "Recette à apprendre" : canCraft ? "Prêt à fabriquer" : RecipeData.StationName(Recipe.requiredStation);
                note.style.color = !known ? ImagineTheme.EncreDouce : canCraft ? ImagineTheme.VieOk : ImagineTheme.EncreDouce;
                style.opacity = known ? 1f : 0.55f;
                Refresh();
            }

            private bool skinned;

            private void Refresh()
            {
                // Le skin : la ligne de la maquette (sélectionnée : cadre doré), sinon le fond dessiné.
                skinned = UISkin.Apply(this, selected ? "row_selected" : hover || focused ? "row_hover" : "row", "row");
                if (!skinned) ImagineTheme.Background(this, selected ? ImagineTheme.Selected : hover || focused ? ImagineTheme.ButtonHover : ImagineTheme.Button);
                name.style.color = selected ? ImagineTheme.Or : ImagineTheme.Encre;
                MarkDirtyRepaint();
            }

            private void Draw(MeshGenerationContext mgc)
            {
                float w = resolvedStyle.width, h = resolvedStyle.height;
                if (float.IsNaN(w) || w < 10f) return;
                var p = mgc.painter2D;
                Color border = selected ? ImagineTheme.Or : ImagineTheme.WithAlpha(ImagineTheme.OrAncien, hover || focused ? 0.8f : 0.35f);
                if (!skinned) Ornament.Rect(p, new Rect(0.5f, 0.5f, w - 1f, h - 1f), border, selected ? 1.5f : 1f);
                if (craftable && known) Ornament.Diamond(p, new Vector2(w - 16f, h * 0.5f), 5f, ImagineTheme.Or);
            }
        }
    }
}
