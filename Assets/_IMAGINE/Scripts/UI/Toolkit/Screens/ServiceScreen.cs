using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// LA BASE DES ÉCRANS DE SERVICE du village (forge, auberge, herboristerie, camp des chasseurs, Livre de l'Ancien),
    /// dans le style « bronze et charbon » de la maquette :
    ///
    ///   ┌ Titre ───────────────────────────────────────────────────────┐
    ///   │ [portrait]  │ Onglet 1 │  lignes : icône, texte,   [Action]  │
    ///   │ Nom, salut  │ Onglet 2 │  ...                                │
    ///   │ réserves    │ ...      │  dernier message du jeu             │
    ///   │ ton or      │          │                       Échap fermer  │
    ///   └──────────────────────────────────────────────────────────────┘
    ///
    /// Une classe dérivée donne le titre, les onglets et remplit l'onglet actif avec Text / Heading / Row...
    /// L'écran se redessine après chaque action et chaque seconde (stock, commandes prêtes), et se ferme
    /// tout seul si on s'éloigne ou si le PNJ ferme boutique. Le monde continue de tourner (comme le marché).
    /// </summary>
    public abstract class ServiceScreen : UIScreen
    {
        protected GameObject player;
        protected Inventory inventory;
        protected Health health;
        protected PlayerEquipment equipment;

        protected int Tab;
        private VerticalTabs tabs;
        private ScrollView scroll;
        private Label headerLabel, goldLabel, statusLabel;
        private IVisualElementScheduledItem ticker;
        private bool closing;

        protected VisualElement Content => scroll.contentContainer;

        protected ServiceScreen(int initialTab = 0) => Tab = initialTab;

        public override bool PausesGame => false;

        // ------------------------------------------------------------------ À fournir

        protected abstract string Title { get; }
        /// <summary>Le nom affiché sous le portrait (le PNJ qui tient le lieu).</summary>
        protected abstract string Keeper { get; }
        protected virtual string Greeting => "Bienvenue, voyageur !";
        /// <summary>Le PNJ (pour son portrait de race) ; null = pas de portrait.</summary>
        protected abstract NPCAgent Npc { get; }
        protected abstract ItemData Currency { get; }
        protected abstract string[] TabNames();
        /// <summary>Les réserves, l'état du lieu (texte enrichi), sous le portrait.</summary>
        protected abstract string Header();
        protected abstract void BuildTab(int tab);
        /// <summary>Le joueur est-il encore assez près ?</summary>
        protected abstract bool InRange();
        /// <summary>null = ouvert ; sinon la raison de la fermeture (affichée dans le journal).</summary>
        protected abstract string ClosedReason();

        protected bool Near(Component c, float distance) =>
            c != null && player != null && Vector3.Distance(player.transform.position, c.transform.position) <= distance;

        // ------------------------------------------------------------------ Construction

        protected override void Build()
        {
            player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                inventory = player.GetComponent<Inventory>();
                health = player.GetComponent<Health>();
                equipment = player.GetComponent<PlayerEquipment>();
            }

            Root.style.alignItems = Align.Center;
            Root.style.justifyContent = Justify.Center;
            Root.style.backgroundColor = new Color(0f, 0f, 0f, 0.45f);

            var panel = new OrnatePanel();
            panel.style.width = 1500f;
            panel.style.height = 840f;
            Root.Add(panel);
            var title = new TitleBanner(Title);
            title.style.alignSelf = Align.FlexStart;
            title.style.marginLeft = 80f;
            panel.Content.Add(title);

            var body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1;
            body.style.minHeight = 0;
            panel.Content.Add(body);

            // ---- Le PNJ
            var left = new VisualElement();
            left.style.width = 300f;
            left.style.marginRight = 24f;
            body.Add(left);
            NPCAgent npc = Npc;
            if (npc != null)
            {
                var face = new VisualElement();
                face.style.width = 300f; face.style.height = 300f;
                Texture2D portrait = ImagineTheme.OptionalImage("Races/" + npc.raceId) ?? ImagineTheme.OptionalImage("Races/humain");
                ImagineTheme.Background(face, portrait);
                face.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
                // Le cadre de bronze des portraits (skin), sinon un liseré.
                if (!UISkin.AddFrame(face)) ImagineTheme.Border(face, 2f, ImagineTheme.OrAncien);
                left.Add(face);
            }
            var name = ImagineTheme.TextLabel(Keeper, 30f, ImagineTheme.OrPale, ImagineTheme.TitleFont);
            name.style.marginTop = 12f;
            name.style.whiteSpace = WhiteSpace.Normal;
            left.Add(name);
            if (!string.IsNullOrEmpty(Greeting))
            {
                var hello = ImagineTheme.TextLabel(Greeting, 19f, ImagineTheme.Encre, ImagineTheme.TitleItalicFont);
                hello.style.whiteSpace = WhiteSpace.Normal;
                left.Add(hello);
            }
            left.Add(new OrnamentLine(280f, 5f) { style = { marginTop = 10f, marginBottom = 10f, alignSelf = Align.FlexStart } });
            headerLabel = ImagineTheme.TextLabel("", 17f, ImagineTheme.Encre);
            headerLabel.style.whiteSpace = WhiteSpace.Normal;
            left.Add(headerLabel);
            // L'or, précédé de la pièce de la maquette.
            var goldRow = new VisualElement();
            goldRow.style.flexDirection = FlexDirection.Row;
            goldRow.style.alignItems = Align.Center;
            goldRow.style.marginTop = 12f;
            left.Add(goldRow);
            var coin = UISkin.Icon("icon_coin", 26f);
            if (coin != null) { coin.style.marginRight = 6f; goldRow.Add(coin); }
            goldLabel = ImagineTheme.TextLabel("", 21f, ImagineTheme.Or, ImagineTheme.TextMediumFont);
            goldRow.Add(goldLabel);

            // ---- Les onglets
            tabs = new VerticalTabs(TabNames(), i =>
            {
                Tab = i;
                Rebuild(false);
            }, selectOnFocus: false);
            body.Add(tabs);

            // ---- Le contenu
            var right = new VisualElement();
            right.style.flexGrow = 1;
            right.style.flexShrink = 1;
            right.style.minWidth = 0;
            body.Add(right);
            scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1;
            scroll.style.backgroundColor = new Color(0f, 0f, 0f, 0.25f);
            ImagineTheme.Border(scroll, 1f, ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.5f));
            UISkin.ApplyBox(scroll, "inset");
            scroll.contentContainer.style.paddingLeft = 16f;
            scroll.contentContainer.style.paddingRight = 16f;
            scroll.contentContainer.style.paddingTop = 12f;
            scroll.contentContainer.style.paddingBottom = 12f;
            right.Add(scroll);

            var foot = new VisualElement();
            foot.style.flexDirection = FlexDirection.Row;
            foot.style.alignItems = Align.Center;
            foot.style.marginTop = 8f;
            foot.style.minHeight = 28f;
            right.Add(foot);
            statusLabel = ImagineTheme.TextLabel("", 17f, ImagineTheme.EncreDouce);
            statusLabel.style.flexGrow = 1;
            statusLabel.style.flexShrink = 1;
            statusLabel.style.whiteSpace = WhiteSpace.Normal;
            foot.Add(statusLabel);
            foot.Add(ImagineTheme.TextLabel("Échap : fermer", 16f, ImagineTheme.EncreDouce));

            int start = Mathf.Clamp(Tab, 0, TabNames().Length - 1);
            Tab = -1;
            tabs.Select(start);
            FirstFocus = tabs.Tab(start);
        }

        public override void OnShow()
        {
            base.OnShow();
            closing = false;
            if (ticker == null) ticker = Root.schedule.Execute(Tick).Every(1000);
            else ticker.Resume();
        }

        public override void OnHide() => ticker?.Pause();

        private void Tick()
        {
            if (closing) return;
            if (!InRange()) { Close(null); return; }
            string reason = ClosedReason();
            if (reason != null) { Close(reason); return; }
            if (!Typing()) Rebuild(true);
        }

        protected void Close(string reason)
        {
            closing = true;
            ticker?.Pause();
            if (!string.IsNullOrEmpty(reason)) MessageLog.Add(reason, MessageLog.Warning);
            if (UI != null && UI.Top == this) UI.Pop();
        }

        /// <summary>Un champ de texte a le focus (nom de clan...) : on ne redessine pas sous les doigts du joueur.</summary>
        private bool Typing()
        {
            var focused = Root.panel?.focusController?.focusedElement as VisualElement;
            return focused != null && (focused is TextField || focused.GetFirstAncestorOfType<TextField>() != null);
        }

        /// <summary>Redessine l'onglet actif (keepScroll : on garde la position de lecture).</summary>
        protected void Rebuild(bool keepScroll = true)
        {
            if (inventory == null || Tab < 0) return;
            Vector2 offset = scroll.scrollOffset;
            Content.Clear();
            BuildTab(Tab);
            if (keepScroll) scroll.schedule.Execute(() => scroll.scrollOffset = offset);
            else scroll.scrollOffset = Vector2.zero;

            headerLabel.text = Header();
            ItemData currency = Currency;
            goldLabel.text = currency != null ? $"Ton or : {inventory.Count(currency)}" : "";
            string[] names = TabNames();
            for (int i = 0; i < names.Length; i++) tabs.SetLabel(i, names[i]);
        }

        /// <summary>Lance une action du jeu, redessine, et montre ce que le jeu a répondu (journal).</summary>
        protected void Do(Action action)
        {
            var log = MessageLog.Entries;
            int count = log.Count;
            string last = count > 0 ? log[count - 1].text : null;
            action?.Invoke();
            log = MessageLog.Entries;
            if (log.Count > 0 && (log.Count != count || log[log.Count - 1].text != last))
            {
                var entry = log[log.Count - 1];
                statusLabel.text = entry.text;
                statusLabel.style.color = entry.color == Color.white ? ImagineTheme.Encre : entry.color;
            }
            Rebuild(true);
        }

        // ------------------------------------------------------------------ Briques pour remplir un onglet

        protected Label Text(string rich, float size = 18f, Color? color = null, Font font = null)
        {
            var l = ImagineTheme.TextLabel(rich ?? "", size, color ?? ImagineTheme.Encre, font);
            l.enableRichText = true;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginBottom = 6f;
            l.style.flexShrink = 0; // dans une zone qui défile, un texte ne doit jamais s'écraser
            Content.Add(l);
            return l;
        }

        /// <summary>Une explication en italique, en couleur douce.</summary>
        protected Label Note(string rich) => Text(rich, 17f, ImagineTheme.EncreDouce, ImagineTheme.TitleItalicFont);

        protected void Heading(string text)
        {
            var l = ImagineTheme.TextLabel(text, 24f, ImagineTheme.OrPale, ImagineTheme.TitleFont);
            l.style.marginTop = 14f;
            l.style.marginBottom = 4f;
            l.style.flexShrink = 0;
            Content.Add(l);
            Content.Add(new OrnamentLine(360f, 4f) { style = { marginBottom = 8f, alignSelf = Align.FlexStart, flexShrink = 0 } });
        }

        protected void Bullet(string rich)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginBottom = 4f;
            row.style.flexShrink = 0;
            var mark = new VisualElement { pickingMode = PickingMode.Ignore };
            mark.style.width = 18f; mark.style.height = 18f; mark.style.marginTop = 3f; mark.style.marginRight = 8f;
            mark.style.flexShrink = 0;
            mark.generateVisualContent += mgc => Ornament.Diamond(mgc.painter2D, new Vector2(9f, 9f), 4.5f, ImagineTheme.OrAncien);
            row.Add(mark);
            var t = ImagineTheme.TextLabel(rich, 18f, ImagineTheme.Encre);
            t.enableRichText = true;
            t.style.whiteSpace = WhiteSpace.Normal;
            t.style.flexShrink = 1;
            row.Add(t);
            Content.Add(row);
        }

        protected void Space(float height = 10f)
        {
            var s = new VisualElement { pickingMode = PickingMode.Ignore };
            s.style.height = height;
            s.style.flexShrink = 0;
            Content.Add(s);
        }

        /// <summary>
        /// Une ligne d'action : [icône]  Titre / détail / problème en orange   [Bouton].
        /// problem != null : le bouton est grisé et le problème s'affiche.
        /// </summary>
        protected VisualElement Row(string title, string detail, string verb, string problem, Action action, ItemData icon = null)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.minHeight = 62f;
            row.style.flexShrink = 0;
            row.style.paddingTop = 6f; row.style.paddingBottom = 6f;
            row.style.borderBottomWidth = 1f;
            row.style.borderBottomColor = ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.2f);
            // Au survol : la ligne de la maquette (skin « row_hover »), sinon un voile d'or.
            row.RegisterCallback<PointerEnterEvent>(_ => { if (!UISkin.Apply(row, "row_hover", "row")) row.style.backgroundColor = new Color(0.78f, 0.57f, 0.29f, 0.08f); });
            row.RegisterCallback<PointerLeaveEvent>(_ => UISkin.Clear(row));

            if (icon != null)
            {
                var box = new VisualElement();
                box.style.width = 50f; box.style.height = 50f;
                box.style.marginRight = 12f;
                box.style.flexShrink = 0;
                box.style.alignItems = Align.Center;
                box.style.justifyContent = Justify.Center;
                box.style.backgroundColor = new Color(0.07f, 0.06f, 0.05f, 0.9f);
                ImagineTheme.Border(box, 1f, ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.6f));
                UISkin.ApplyBox(box, "slot");
                var ic = new ItemIcon(40f) { Item = icon };
                box.Add(ic);
                row.Add(box);
            }

            var texts = new VisualElement();
            texts.style.flexGrow = 1;
            texts.style.flexShrink = 1;
            texts.style.minWidth = 0;
            row.Add(texts);
            var t = ImagineTheme.TextLabel(title, 20f, problem == null ? ImagineTheme.Encre : ImagineTheme.EncreDouce, ImagineTheme.TextMediumFont);
            t.enableRichText = true;
            t.style.whiteSpace = WhiteSpace.Normal;
            texts.Add(t);
            if (!string.IsNullOrEmpty(detail))
            {
                var d = ImagineTheme.TextLabel(detail, 16f, ImagineTheme.EncreDouce);
                d.enableRichText = true;
                d.style.whiteSpace = WhiteSpace.Normal;
                texts.Add(d);
            }
            if (problem != null)
            {
                var p = ImagineTheme.TextLabel(problem, 16f, ImagineTheme.Alerte, ImagineTheme.TitleItalicFont);
                p.style.whiteSpace = WhiteSpace.Normal;
                texts.Add(p);
            }

            if (!string.IsNullOrEmpty(verb))
            {
                var button = new ImagineButton(verb, () => { if (problem == null) Do(action); }, ImagineButton.Kind.Secondary, 44f, 18f);
                button.style.width = 190f;
                button.style.minWidth = 190f;
                button.style.marginBottom = 0;
                button.style.marginLeft = 14f;
                button.style.flexShrink = 0;
                ImagineTheme.Padding(button, 0f, 10f);
                button.SetAvailable(problem == null);
                row.Add(button);
            }
            Content.Add(row);
            return row;
        }

        /// <summary>Une jauge avec son nom et sa valeur (réputation, confiance).</summary>
        protected void Gauge(string name, float fill, Color color, string value, float nameWidth = 280f)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 6f;
            row.style.flexShrink = 0;
            var n = ImagineTheme.TextLabel(name, 17f, ImagineTheme.Encre);
            n.enableRichText = true;
            n.style.width = nameWidth;
            row.Add(n);
            var bar = new VisualElement();
            bar.style.width = 320f; bar.style.height = 14f;
            bar.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
            ImagineTheme.Border(bar, 1f, ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.6f));
            var f = new VisualElement();
            f.style.height = Length.Percent(100f);
            f.style.width = Length.Percent(Mathf.Clamp01(fill) * 100f);
            f.style.backgroundColor = color;
            bar.Add(f);
            row.Add(bar);
            var v = ImagineTheme.TextLabel(value, 17f, ImagineTheme.Or, ImagineTheme.TextMediumFont);
            v.style.marginLeft = 12f;
            row.Add(v);
            Content.Add(row);
        }

        /// <summary>Un champ de texte dans le style de l'interface.</summary>
        protected TextField Field(string name, string value, int maxLength, Action<string> changed)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.marginBottom = 8f;
            row.style.flexShrink = 0;
            var n = ImagineTheme.TextLabel(name, 18f, ImagineTheme.Encre);
            n.style.width = 160f;
            row.Add(n);
            var field = new TextField { value = value ?? "", maxLength = maxLength };
            field.style.width = 520f;
            field.style.height = 40f;
            field.style.marginLeft = 0;
            ImagineTheme.SetFont(field, ImagineTheme.TextFont);
            field.style.fontSize = 19f;
            var input = field.Q(className: TextField.inputUssClassName);
            if (input != null)
            {
                input.style.backgroundColor = new Color(0.05f, 0.045f, 0.04f, 0.95f);
                input.style.color = ImagineTheme.Encre;
                ImagineTheme.Border(input, 1f, ImagineTheme.OrAncien);
                ImagineTheme.Padding(input, 4f, 10f);
            }
            field.RegisterValueChangedCallback(e => changed?.Invoke(e.newValue));
            row.Add(field);
            Content.Add(row);
            return field;
        }

        /// <summary>Un choix parmi des pastilles colorées (bannière de clan).</summary>
        protected void Swatches(string name, IList<string> names, IList<Color> colors, int selected, Action<int> picked)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.FlexStart;
            row.style.marginBottom = 8f;
            row.style.flexShrink = 0;
            var n = ImagineTheme.TextLabel(name, 18f, ImagineTheme.Encre);
            n.style.width = 160f;
            n.style.marginTop = 8f;
            row.Add(n);
            var wrap = new VisualElement();
            wrap.style.flexDirection = FlexDirection.Row;
            wrap.style.flexWrap = Wrap.Wrap;
            wrap.style.flexShrink = 1;
            row.Add(wrap);
            for (int i = 0; i < names.Count; i++)
            {
                int index = i;
                var chip = new VisualElement { focusable = true };
                chip.style.flexDirection = FlexDirection.Row;
                chip.style.alignItems = Align.Center;
                chip.style.height = 38f;
                chip.style.marginRight = 8f; chip.style.marginBottom = 8f;
                ImagineTheme.Padding(chip, 0f, 12f);
                ImagineTheme.Border(chip, index == selected ? 2f : 1f, index == selected ? ImagineTheme.Or : ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.5f));
                if (index == selected) ImagineTheme.Background(chip, ImagineTheme.Selected);
                var dot = new VisualElement();
                dot.style.width = 16f; dot.style.height = 16f; dot.style.marginRight = 8f;
                dot.style.backgroundColor = colors[i];
                ImagineTheme.Border(dot, 1f, Color.black);
                chip.Add(dot);
                chip.Add(ImagineTheme.TextLabel(names[i], 17f, ImagineTheme.Encre));
                chip.AddManipulator(new Clickable(() => picked(index)));
                chip.RegisterCallback<NavigationSubmitEvent>(_ => picked(index));
                wrap.Add(chip);
            }
            Content.Add(row);
        }

        /// <summary>Le texte d'un prix (en or).</summary>
        protected static string Gold(int price) => $"<color=#e8c27c><b>{price} or</b></color>";
        protected static string Good(string text) => $"<color=#8aff8a>{text}</color>";
        protected static string Bad(string text) => $"<color=#ff9a6a>{text}</color>";
        protected static string Soft(string text) => $"<color=#a89c86>{text}</color>";
    }
}
