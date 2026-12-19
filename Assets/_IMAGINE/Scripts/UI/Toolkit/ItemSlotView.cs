using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// Une case d'objet (inventaire, matériaux d'une recette) : cadre sombre bordé d'or, icône,
    /// quantité en bas à droite, barre d'usure, marque « équipé ». Sélection et focus en or.
    /// </summary>
    public class ItemSlotView : VisualElement
    {
        public ItemIcon Icon { get; }
        private readonly Label amount;
        private readonly VisualElement wear, wearFill, equippedMark;
        private bool selected, hover, focused, equipped, empty = true;

        public Action Clicked, DoubleClicked, Hovered;

        private readonly string skinKey;

        /// <param name="skinKey">Le nom de l'image du skin (« slot » ; « hotbar_slot » pour la barre d'objets).</param>
        public ItemSlotView(float size, string skinKey = "slot")
        {
            this.skinKey = skinKey;
            focusable = true;
            tabIndex = 0;
            style.width = size;
            style.height = size;
            style.marginRight = 8f;
            style.marginBottom = 8f;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            ImagineTheme.Radius(this, 3f);
            style.backgroundColor = new Color(0.07f, 0.06f, 0.05f, 0.9f);

            Icon = new ItemIcon(size * 0.78f);
            Add(Icon);

            amount = ImagineTheme.TextLabel("", Mathf.Max(13f, size * 0.17f), ImagineTheme.Encre, ImagineTheme.TextBoldFont);
            amount.style.position = Position.Absolute;
            amount.style.right = 5f;
            amount.style.bottom = 2f;
            ImagineTheme.TextShadow(amount, 3f, 1f);
            Add(amount);

            wear = new VisualElement { pickingMode = PickingMode.Ignore };
            wear.style.position = Position.Absolute;
            wear.style.left = 6f; wear.style.right = 6f; wear.style.bottom = 5f;
            wear.style.height = 4f;
            wear.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
            wearFill = new VisualElement { pickingMode = PickingMode.Ignore };
            wearFill.style.height = 4f;
            wear.Add(wearFill);
            Add(wear);

            equippedMark = new VisualElement { pickingMode = PickingMode.Ignore }; // le petit « É » en coin
            equippedMark.style.position = Position.Absolute;
            equippedMark.style.left = 3f; equippedMark.style.top = 3f;
            equippedMark.style.width = 20f; equippedMark.style.height = 20f;
            equippedMark.style.alignItems = Align.Center;
            equippedMark.style.justifyContent = Justify.Center;
            ImagineTheme.Background(equippedMark, ImagineTheme.Gold);
            ImagineTheme.Radius(equippedMark, 2f);
            var e = ImagineTheme.TextLabel("É", 13f, ImagineTheme.OnBlason, ImagineTheme.TextBoldFont);
            equippedMark.Add(e);
            Add(equippedMark);

            RegisterCallback<PointerEnterEvent>(_ => { hover = true; Refresh(); Hovered?.Invoke(); });
            RegisterCallback<PointerLeaveEvent>(_ => { hover = false; Refresh(); });
            RegisterCallback<FocusInEvent>(_ => { focused = true; Refresh(); Hovered?.Invoke(); });
            RegisterCallback<FocusOutEvent>(_ => { focused = false; Refresh(); });
            RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.clickCount >= 2) DoubleClicked?.Invoke();
                else Clicked?.Invoke();
            });
            RegisterCallback<NavigationSubmitEvent>(_ => DoubleClicked?.Invoke());
            generateVisualContent += Draw;
            Ornament.RepaintOnResize(this);
            Show(null, 0, -1, false);
        }

        public bool Selected
        {
            get => selected;
            set { selected = value; Refresh(); }
        }

        /// <summary>Affiche un objet (null = case vide). durability &lt; 0 = pas d'usure affichée.</summary>
        public void Show(ItemData item, int count, int durability, bool isEquipped, string countText = null)
        {
            empty = item == null;
            Icon.Item = item;
            equipped = isEquipped;
            amount.text = countText ?? (item != null && count > 1 ? $"x{count}" : "");
            bool wears = item != null && item.HasDurability && durability >= 0;
            wear.style.display = wears ? DisplayStyle.Flex : DisplayStyle.None;
            if (wears)
            {
                float t = Mathf.Clamp01(durability / (float)Mathf.Max(1, item.maxDurability));
                wearFill.style.width = Length.Percent(t * 100f);
                wearFill.style.backgroundColor = t > 0.5f ? ImagineTheme.VieOk : t > 0.2f ? ImagineTheme.Or : ImagineTheme.Alerte;
            }
            equippedMark.style.display = equipped ? DisplayStyle.Flex : DisplayStyle.None;
            Refresh();
        }

        /// <summary>Couleur du texte de quantité (vert = assez, orange = manque) pour les matériaux d'une recette.</summary>
        public void SetCountColor(Color color) => amount.style.color = color;

        private bool skinned;

        private void Refresh()
        {
            // Le skin : slot, slot_hover, slot_selected (une variante absente reprend « slot »).
            string state = selected ? "_selected" : hover || focused ? "_hover" : "";
            skinned = UISkin.Apply(this, skinKey + state, UISkin.Has(skinKey) ? skinKey : "slot" + state)
                      || UISkin.Apply(this, "slot");
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext mgc)
        {
            float w = resolvedStyle.width, h = resolvedStyle.height;
            if (skinned || float.IsNaN(w) || w < 8f) return;
            var p = mgc.painter2D;
            bool lit = hover || focused;
            // Une case CREUSÉE dans le cuir : ombre intérieure en haut à gauche, reflet en bas à droite.
            Ornament.InnerShadow(p, new Rect(1f, 1f, w - 2f, h - 2f), 7, 0.5f);
            Ornament.Bevel(p, new Rect(1.5f, 1.5f, w - 3f, h - 3f), new Color(0f, 0f, 0f, 0.8f), ImagineTheme.WithAlpha(ImagineTheme.OrPale, 0.22f), 1f);
            Color border = selected ? ImagineTheme.Or : lit ? ImagineTheme.OrAncien : ImagineTheme.WithAlpha(ImagineTheme.OrAncien, empty ? 0.3f : 0.55f);
            if (selected || lit)
            {
                // Un voile d'or à l'intérieur de la case sélectionnée.
                p.fillColor = ImagineTheme.WithAlpha(ImagineTheme.Or, selected ? 0.14f : 0.07f);
                p.BeginPath();
                p.MoveTo(new Vector2(2f, 2f)); p.LineTo(new Vector2(w - 2f, 2f)); p.LineTo(new Vector2(w - 2f, h - 2f)); p.LineTo(new Vector2(2f, h - 2f));
                p.ClosePath();
                p.Fill();
            }
            Ornament.Rect(p, new Rect(0.75f, 0.75f, w - 1.5f, h - 1.5f), border, selected ? 2f : 1.2f);
            // Petits coins ciselés.
            Color corner = selected ? ImagineTheme.Or : ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.8f);
            float c = Mathf.Min(10f, w * 0.14f);
            foreach (var o in new[] { new Vector2(0f, 0f), new Vector2(w, 0f), new Vector2(0f, h), new Vector2(w, h) })
            {
                float sx = o.x > 0f ? -1f : 1f, sy = o.y > 0f ? -1f : 1f;
                Ornament.Line(p, new Vector2(o.x + sx * 1.5f, o.y + sy * (c + 1.5f)), new Vector2(o.x + sx * 1.5f, o.y + sy * 1.5f), corner, 2f);
                Ornament.Line(p, new Vector2(o.x + sx * 1.5f, o.y + sy * 1.5f), new Vector2(o.x + sx * (c + 1.5f), o.y + sy * 1.5f), corner, 2f);
            }
        }
    }

    /// <summary>Les textes d'un objet : catégorie, effets, usure, histoire (objets uniques).</summary>
    public static class ItemTexts
    {
        public static string Category(ItemData item)
        {
            if (item == null) return "";
            if (item.isUnique) return "Objet unique";
            switch (item.category)
            {
                case ItemCategory.Tool: return item.toolType == ToolType.Axe ? "Outil · hache" : item.toolType == ToolType.Pickaxe ? "Outil · pioche" : "Outil";
                case ItemCategory.Weapon: return item.isRanged ? "Arme à distance" : "Arme";
                case ItemCategory.Armor: return "Armure";
                case ItemCategory.Consumable: return "Consommable";
                case ItemCategory.Currency: return "Monnaie";
                default: return "Ressource";
            }
        }

        /// <summary>Les effets et caractéristiques, une ligne chacun.</summary>
        public static List<string> Stats(ItemData item, InventorySlot slot)
        {
            var lines = new List<string>();
            if (item == null) return lines;
            if (item.damage > 0f) lines.Add($"Dégâts : {item.damage:0}" + (item.attackCooldown > 0f ? $"  ·  un coup toutes les {item.attackCooldown:0.##} s" : ""));
            if (item.toolType != ToolType.None && item.toolTier > 0) lines.Add($"Niveau d'outil : {item.toolTier}");
            if (item.isRanged) lines.Add($"Portée : {item.maxRange:0} m" + (item.ammo != null ? $"  ·  munition : {item.ammo.displayName}" : ""));
            if (item.armor > 0f) lines.Add($"Réduit les dégâts reçus de {item.armor * 100f:0} %");
            if (item.knockback > 0f) lines.Add("Chaque coup renverse le monstre");
            if (item.poisonDamage > 0f) lines.Add($"Empoisonne : {item.poisonDamage:0} dégâts par seconde pendant {item.poisonSeconds:0} s");
            if (item.healAmount > 0f) lines.Add($"Rend {item.healAmount:0} PV");
            if (item.hungerRestore > 0f) lines.Add($"Faim : +{item.hungerRestore:0}");
            if (item.thirstRestore > 0f) lines.Add($"Soif : +{item.thirstRestore:0}");
            if (item.curesPoison) lines.Add("Guérit le poison");
            if (!string.IsNullOrEmpty(item.buffId) && item.buffHours > 0f)
                lines.Add($"{PlayerBuffs.Create(item.buffId)?.displayName ?? item.buffId} pendant {item.buffHours:0} h");
            if (item.HasDurability && slot != null) lines.Add($"Usure : {slot.durability} / {item.maxDurability}");
            else if (item.isUnique) lines.Add("Incassable");
            if (item.value > 0 && !item.isUnique) lines.Add($"Valeur : {item.value} or");
            return lines;
        }

        /// <summary>Ce que fait le bouton principal pour cet objet (Utiliser, Équiper...). Null = aucune action.</summary>
        public static string UseVerb(ItemData item, bool equipped)
        {
            if (item == null) return null;
            switch (item.category)
            {
                case ItemCategory.Consumable:
                    return item.thirstRestore > 0f && item.thirstRestore >= item.hungerRestore ? "Boire" : item.hungerRestore > 0f ? "Manger" : "Utiliser";
                case ItemCategory.Tool:
                case ItemCategory.Weapon:
                case ItemCategory.Armor:
                    return equipped ? "Ranger" : "Équiper";
                default:
                    return null;
            }
        }
    }
}
