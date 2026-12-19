using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// LA CRÉATION DU PERSONNAGE, à la manière des maquettes : le personnage en 3D au centre (la vraie caméra le filme),
    /// un panneau à gauche, un panneau à droite, les étapes en haut, la navigation en bas.
    ///
    ///   1. Pseudo     : le champ de saisie, « au hasard », la validation en direct.
    ///   2. Race       : les races en médaillons à gauche (et l'animal totem des Ferals), sa fiche à droite.
    ///   3. Apparence  : genre et modèles de départ à gauche, toutes les retouches à droite.
    ///
    /// Glisser sur le personnage le fait tourner ; les flèches en bas aussi. Échap : étape précédente (ou annuler).
    /// Toute la logique est dans CharacterCreator (le contrôleur) ; cet écran ne fait qu'afficher et appeler.
    /// </summary>
    public class CharacterCreationScreen : UIScreen
    {
        private readonly CharacterCreator creator;

        private OrnatePanel left, right;
        private VisualElement steps;
        private Label summary;
        private ImagineButton backButton, nextButton, spinButton;

        public CharacterCreationScreen(CharacterCreator creator) => this.creator = creator;

        public override bool CanGoBack => false; // Échap : étape précédente (OnEscape)

        public override void OnEscape()
        {
            if (creator.CanGoBack) creator.Back();
            else if (creator.Editing) creator.Cancel();
        }

        protected override void Build()
        {
            // Pas de voile sur le centre : on voit le personnage. Juste les bords assombris.
            var vignette = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(vignette);
            ImagineTheme.Background(vignette, ImagineTheme.Vignette);
            Root.Add(vignette);

            // La scène : glisser pour tourner le personnage.
            var stage = new VisualElement();
            stage.style.position = Position.Absolute;
            stage.style.left = 640f; stage.style.right = 680f; stage.style.top = 150f; stage.style.bottom = 200f;
            Root.Add(stage);
            bool dragging = false;
            float lastX = 0f;
            stage.RegisterCallback<PointerDownEvent>(e => { dragging = true; lastX = e.position.x; stage.CapturePointer(e.pointerId); });
            stage.RegisterCallback<PointerMoveEvent>(e => { if (!dragging) return; creator.AddYaw(-(e.position.x - lastX) * 0.5f); lastX = e.position.x; RefreshSpin(); });
            stage.RegisterCallback<PointerUpEvent>(e => { dragging = false; stage.ReleasePointer(e.pointerId); });

            // En haut : le titre et les étapes.
            var top = new VisualElement { pickingMode = PickingMode.Ignore };
            top.style.position = Position.Absolute;
            top.style.left = 0; top.style.right = 0; top.style.top = 22f;
            top.style.alignItems = Align.Center;
            Root.Add(top);
            top.Add(new TitleBanner(creator.Editing ? "Personnaliser" : "Création du personnage", 28f));
            steps = new VisualElement { pickingMode = PickingMode.Ignore };
            steps.style.flexDirection = FlexDirection.Row;
            steps.style.alignItems = Align.Center;
            steps.style.marginTop = -6f;
            top.Add(steps);

            // Les deux panneaux.
            left = Panel(48f, true, 560f);
            right = Panel(48f, false, 620f);

            // Sous le personnage : tourner.
            var spin = new VisualElement();
            spin.style.position = Position.Absolute;
            spin.style.bottom = 118f;
            spin.style.left = 760f; spin.style.width = 400f;
            spin.style.flexDirection = FlexDirection.Row;
            spin.style.justifyContent = Justify.Center;
            Root.Add(spin);
            spin.Add(HoldButton("‹", -1f));
            spinButton = new ImagineButton("Arrêter", () => { creator.AutoSpin = !creator.AutoSpin; RefreshSpin(); }, ImagineButton.Kind.Secondary, 44f, 18f);
            spinButton.style.width = 150f;
            spinButton.style.minWidth = 150f;
            spinButton.style.marginLeft = 10f; spinButton.style.marginRight = 10f; spinButton.style.marginBottom = 0;
            spin.Add(spinButton);
            spin.Add(HoldButton("›", 1f));

            // En bas : retour, résumé, suivant.
            var bar = new VisualElement();
            bar.style.position = Position.Absolute;
            bar.style.left = 48f; bar.style.right = 48f; bar.style.bottom = 34f;
            bar.style.flexDirection = FlexDirection.Row;
            bar.style.alignItems = Align.Center;
            Root.Add(bar);
            backButton = new ImagineButton("Retour", OnEscape, ImagineButton.Kind.Secondary, 56f, 21f);
            backButton.style.width = 240f;
            backButton.style.marginBottom = 0;
            bar.Add(backButton);
            summary = ImagineTheme.TextLabel("", 20f, ImagineTheme.Encre, ImagineTheme.TitleItalicFont);
            summary.style.flexGrow = 1;
            summary.style.unityTextAlign = TextAnchor.MiddleCenter;
            ImagineTheme.TextShadow(summary, 6f, 0.9f);
            bar.Add(summary);
            nextButton = new ImagineButton("Suivant", () => creator.Next(), ImagineButton.Kind.Primary, 62f, 24f);
            nextButton.style.width = 360f;
            nextButton.style.marginBottom = 0;
            bar.Add(nextButton);

        }

        public override void OnShow()
        {
            creator.StepChanged -= ShowStep; // jamais deux fois
            creator.RaceOrModelChanged -= OnRaceOrModel;
            creator.StepChanged += ShowStep;
            creator.RaceOrModelChanged += OnRaceOrModel;
            ShowStep();
            base.OnShow();
        }

        public override void OnHide()
        {
            creator.StepChanged -= ShowStep;
            creator.RaceOrModelChanged -= OnRaceOrModel;
        }

        private OrnatePanel Panel(float margin, bool onLeft, float width)
        {
            var panel = new OrnatePanel();
            panel.style.position = Position.Absolute;
            panel.style.top = 168f;
            panel.style.bottom = 196f;
            panel.style.width = width;
            if (onLeft) panel.style.left = margin; else panel.style.right = margin;
            Root.Add(panel);
            return panel;
        }

        /// <summary>Une flèche qu'on maintient pour faire tourner le personnage.</summary>
        private VisualElement HoldButton(string arrow, float direction)
        {
            var b = new ImagineButton(arrow, null, ImagineButton.Kind.Secondary, 44f, 26f);
            b.style.width = 64f;
            b.style.minWidth = 64f;
            b.style.marginBottom = 0;
            ImagineTheme.Padding(b, 0f, 0f);
            b.RegisterCallback<PointerDownEvent>(_ => { creator.ManualSpin = direction; RefreshSpin(); }, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(_ => creator.ManualSpin = 0f, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerLeaveEvent>(_ => creator.ManualSpin = 0f);
            return b;
        }

        private void RefreshSpin() => spinButton.Text = creator.AutoSpin ? "Arrêter" : "Tourner";

        // ================================================================== Étapes

        private void ShowStep()
        {
            // Le fil des étapes : « 1 Pseudo › 2 Race › 3 Apparence ».
            steps.Clear();
            for (int i = 0; i < CharacterCreator.StepTitles.Length; i++)
            {
                var step = (CharacterCreator.Step)i;
                bool current = step == creator.CurrentStep, done = step < creator.CurrentStep;
                if (creator.Editing && step == CharacterCreator.Step.Name) continue; // le pseudo est définitif
                var label = ImagineTheme.TextLabel($"{i + 1}  {CharacterCreator.StepTitles[i]}", 19f,
                                                   current ? ImagineTheme.Or : done ? ImagineTheme.OrAncien : ImagineTheme.EncreDouce,
                                                   current ? ImagineTheme.TextBoldFont : ImagineTheme.TextMediumFont);
                ImagineTheme.TextShadow(label, 4f, 0.9f);
                if (steps.childCount > 0)
                {
                    var sep = ImagineTheme.TextLabel("›", 24f, ImagineTheme.OrAncien, ImagineTheme.TitleFont);
                    sep.style.marginLeft = 14f; sep.style.marginRight = 14f;
                    steps.Add(sep);
                }
                steps.Add(label);
            }

            left.Content.Clear();
            right.Content.Clear();
            switch (creator.CurrentStep)
            {
                case CharacterCreator.Step.Name: BuildName(); break;
                case CharacterCreator.Step.Race: BuildRace(); break;
                default: BuildLook(); break;
            }
            RefreshNav();
            RefreshSpin();
        }

        private void OnRaceOrModel()
        {
            if (creator.CurrentStep == CharacterCreator.Step.Race) ShowStep();
            else if (creator.CurrentStep == CharacterCreator.Step.Look) ShowStep();
        }

        private void RefreshNav()
        {
            bool first = !creator.CanGoBack;
            backButton.style.visibility = first && !creator.Editing ? Visibility.Hidden : Visibility.Visible;
            backButton.Text = first && creator.Editing ? "Annuler" : "Retour";
            nextButton.Text = creator.CurrentStep == CharacterCreator.Step.Look ? "Valider" : "Suivant";
            nextButton.SetAvailable(creator.CanGoNext);
            string name = creator.NameInput.Trim();
            summary.text = creator.Race == null ? "" :
                $"{(name.Length > 0 ? name : "Sans nom")} — {creator.Race.FullName}, {creator.Look.GenderName.ToLower()} — {creator.Race.instinctName}";
        }

        // ------------------------------------------------------------------ 1. Pseudo

        private void BuildName()
        {
            var c = left.Content;
            c.Add(Section("Ton pseudo"));
            c.Add(Text($"De {NameRules.MinLength} à {NameRules.MaxLength} caractères : lettres, chiffres, « _ » et « - ». " +
                       "Il est définitif et sera visible par tous les joueurs.", 18f, ImagineTheme.EncreDouce));

            var field = new NameField(creator.NameInput, NameRules.MaxLength);
            field.style.marginTop = ImagineTheme.Espace3;
            c.Add(field);
            var check = Text("", 18f, ImagineTheme.VieOk);
            check.style.marginTop = ImagineTheme.Espace2;
            c.Add(check);

            void Validate()
            {
                string error = creator.NameError;
                if (creator.NameInput.Length == 0) { check.text = " "; }
                else if (error != null) { check.text = error; check.style.color = ImagineTheme.Alerte; }
                else { check.text = "Pseudo valide."; check.style.color = ImagineTheme.VieOk; }
                RefreshNav();
            }
            field.Changed = text => { creator.NameInput = text; Validate(); };
            field.Submitted = () => creator.Next();

            var random = new ImagineButton("Pseudo au hasard", () => { creator.RandomName(); field.SetText(creator.NameInput); Validate(); },
                                           ImagineButton.Kind.Secondary, 48f, 19f);
            random.style.alignSelf = Align.FlexStart;
            random.style.marginTop = ImagineTheme.Espace3;
            c.Add(random);
            c.Add(Spacer());
            c.Add(Text("En ligne, le serveur vérifiera aussi que personne n'a déjà ce pseudo.", 15f, ImagineTheme.EncreDouce, ImagineTheme.TitleItalicFont));
            Validate();
            FirstFocus = field;

            var r = right.Content;
            r.Add(Section("Ce qui t'attend"));
            foreach (var (title, text) in new[]
            {
                ("Survivre", "Tu arrives sans rien. Faim, soif, nuit, loups : tout commence par une branche et un caillou."),
                ("Bâtir", "Récolte, fabrique, construis : un abri, un établi, une forge... ton village à toi."),
                ("Commercer", "Elva, Borin, Tora, Gaspard... Le village vit sans toi. Gagne sa confiance."),
                ("Défier", "Des monstres légendaires ne meurent qu'une fois. Leur arme n'existe qu'en un seul exemplaire."),
            })
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.marginBottom = ImagineTheme.Espace3;
                var gem = new VisualElement { pickingMode = PickingMode.Ignore };
                gem.style.width = 22f; gem.style.height = 22f; gem.style.marginTop = 6f; gem.style.marginRight = 14f;
                if (!UISkin.ApplyImage(gem, "separator_gem"))
                    gem.generateVisualContent += mgc => { Ornament.Diamond(mgc.painter2D, new Vector2(11f, 11f), 9f, ImagineTheme.OrProfond); Ornament.Diamond(mgc.painter2D, new Vector2(11f, 11f), 6f, ImagineTheme.Or); };
                row.Add(gem);
                var texts = new VisualElement();
                texts.style.flexShrink = 1;
                texts.Add(ImagineTheme.TextLabel(title, 24f, ImagineTheme.OrPale, ImagineTheme.TitleFont));
                texts.Add(Text(text, 17f, ImagineTheme.Encre));
                row.Add(texts);
                r.Add(row);
            }
        }

        // ------------------------------------------------------------------ 2. Race

        private void BuildRace()
        {
            RaceData race = creator.Race;
            var c = left.Content;
            c.Add(Section("Choisissez votre race :"));
            // Les neuf races en grille de portraits (maquette) : les quatre totems des Ferals ont chacun leur case.
            FirstFocus = RaceGrid(c, race);

            // La fiche, à droite.
            var r = right.Content;
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.style.flexGrow = 1;
            scroll.style.flexShrink = 1;
            scroll.style.flexBasis = 0f;
            scroll.style.minHeight = 0f;
            r.Add(scroll);
            var s = scroll.contentContainer;
            s.Add(ImagineTheme.TextLabel(race.FullName, 40f, ImagineTheme.OrPale, ImagineTheme.TitleFont));
            s.Add(new OrnamentLine(540f, 6f) { style = { marginTop = 4f, marginBottom = ImagineTheme.Espace3 } });
            s.Add(Text(race.lore, 18f, ImagineTheme.Encre, ImagineTheme.TitleItalicFont));
            s.Add(Section($"Instinct : {race.instinctName}", ImagineTheme.Espace3));
            s.Add(Text(race.instinctText, 17f, ImagineTheme.Encre));
            foreach (var effect in race.instinct.Describe())
                s.Add(Bullet(effect.text, effect.good ? ImagineTheme.VieOk : ImagineTheme.Alerte, effect.good ? "+" : "−"));
            s.Add(Section("Apprentissages de prédilection", ImagineTheme.Espace3));
            foreach (var a in race.affinities) s.Add(Bullet(a, ImagineTheme.Encre, "•"));
            var note = Text("Aucun pouvoir au départ : tout le monde commence avec rien. Les capacités s'obtiennent par l'apprentissage.",
                            15f, ImagineTheme.EncreDouce, ImagineTheme.TitleItalicFont);
            note.style.marginTop = ImagineTheme.Espace3;
            s.Add(note);
        }

        // ------------------------------------------------------------------ 3. Apparence

        private void BuildLook()
        {
            // Maquette « Création du personnage » : la grille des races reste à gauche (on peut encore changer d'avis),
            // le personnage au centre, et à droite le panneau « Personnalisation » ligne par ligne.
            RaceData race = creator.Race;
            CharacterAppearance look = creator.Look;

            var c = left.Content;
            c.Add(Section("Choisissez votre race :"));
            FirstFocus = RaceGrid(c, race);

            var r = right.Content;
            r.Add(ImagineTheme.TextLabel("Personnalisation", 36f, ImagineTheme.OrPale, ImagineTheme.TitleFont));
            r.Add(new OrnamentLine(560f, 6f) { style = { marginTop = 2f, marginBottom = 8f, alignSelf = Align.FlexStart } });
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.verticalScrollerVisibility = ScrollerVisibility.Auto;
            scroll.style.flexGrow = 1;
            scroll.style.flexShrink = 1;
            scroll.style.flexBasis = 0f;
            scroll.style.minHeight = 0f;
            r.Add(scroll);
            var s = scroll.contentContainer;
            ImagineButton undo = null;
            Action after = () => { RefreshNav(); undo?.SetAvailable(creator.Customized); };

            // Sexe : les modèles de départ changent avec lui (ils sont rangés par genre).
            s.Add(new OptionSelector("Sexe", new[] { "Homme", "Femme" }, look.feminine ? 1 : 0, i => creator.SetGender(i == 1)));

            // Modèle de départ (un visage, une coiffure, des couleurs déjà accordés) : la base des retouches.
            var presets = creator.PresetsOfGender();
            if (presets.Count > 0)
            {
                var names = new List<string>();
                foreach (int i in presets) names.Add(race.presets[i].presetName);
                int current = Mathf.Max(0, presets.IndexOf(creator.PresetIndex));
                s.Add(new OptionSelector("Modèle", names, current,
                                         i => creator.ApplyPreset(presets[i])));
            }

            s.Add(new OptionSelector(creator.SkinLabel, Tones(race.skinTones.Count), creator.SkinIndex, i => { creator.SetSkin(i); after(); },
                                     i => race.skinTones[i]));
            if (race.hasHair)
            {
                s.Add(new OptionSelector("Coiffure", CharacterCreator.HairStyleNames, (int)look.hairStyle, i => { creator.SetHairStyle(i); after(); }));
                s.Add(new OptionSelector("Couleur des cheveux", Tones(race.hairColors.Count), creator.HairIndex, i => { creator.SetHairColor(i); after(); },
                                         i => race.hairColors[i]));
            }
            if (race.beardAllowed && !look.feminine)
                s.Add(new OptionSelector("Barbe", new[] { "Aucune", "Oui" }, look.beard ? 1 : 0, i => { creator.SetBeard(i == 1); after(); }));
            var eyes = new List<string> { "Couleur de la race" };
            eyes.AddRange(CharacterCreator.EyeNames);
            s.Add(new OptionSelector("Yeux", eyes, creator.EyeIndex, i => { creator.SetEyes(i); after(); }, i => creator.EyeSwatch(i)));
            s.Add(new ImagineSlider("Taille", CharacterAppearance.MinHeight, CharacterAppearance.MaxHeight, look.height, 0.01f, Percent,
                                    v => { creator.SetHeight(v); after(); }));
            s.Add(new ImagineSlider("Carrure", CharacterAppearance.MinBuild, CharacterAppearance.MaxBuild, look.build, 0.01f, Percent,
                                    v => { creator.SetBuild(v); after(); }));
            s.Add(new OptionSelector("Tunique", CharacterCreator.OutfitNames, creator.OutfitIndex, i => { creator.SetOutfit(i); after(); },
                                     i => RaceCatalog.OutfitColors[i]));
            s.Add(new OptionSelector("Pantalon", Tones(RaceCatalog.PantsColors.Length), creator.PantsIndex, i => { creator.SetPants(i); after(); },
                                     i => RaceCatalog.PantsColors[i]));

            undo = new ImagineButton("Annuler les retouches", () => creator.ApplyPreset(creator.PresetIndex), ImagineButton.Kind.Secondary, 42f, 17f);
            undo.style.alignSelf = Align.FlexStart;
            undo.style.marginTop = 10f;
            undo.SetAvailable(creator.Customized);
            s.Add(undo);

            // L'instinct de la race, en rappel, dans un encadré (maquette : « Humain / Instinct : Bâtisseur »).
            var instinct = new VisualElement();
            instinct.style.marginTop = ImagineTheme.Espace3;
            if (UISkin.ApplyBox(instinct, "inset")) ImagineTheme.Padding(instinct, 14f, 18f);
            s.Add(instinct);
            instinct.Add(ImagineTheme.TextLabel(race.FullName, 24f, ImagineTheme.OrPale, ImagineTheme.TitleFont));
            instinct.Add(Section($"Instinct : {race.instinctName}"));
            foreach (var effect in race.instinct.Describe())
                instinct.Add(Bullet(effect.text, effect.good ? ImagineTheme.VieOk : ImagineTheme.Alerte, effect.good ? "+" : "−"));

            // Dans une zone qui défile, rien ne doit s'écraser : les lignes gardent leur hauteur.
            foreach (var child in s.Children()) child.style.flexShrink = 0;
        }

        /// <summary>La grille 3 × 3 des portraits de race. Rend la case à focaliser (la race choisie).</summary>
        private VisualElement RaceGrid(VisualElement parent, RaceData race)
        {
            var grid = new VisualElement();
            grid.style.flexDirection = FlexDirection.Row;
            grid.style.flexWrap = Wrap.Wrap;
            grid.style.justifyContent = Justify.SpaceBetween;
            grid.style.marginTop = 6f;
            parent.Add(grid);
            VisualElement focus = null;
            foreach (var r0 in RaceCatalog.All)
            {
                RaceData shown = r0;
                var tile = new RaceTile(shown, shown == race);
                tile.Picked = () => creator.SelectRace(shown);
                grid.Add(tile);
                if (shown == race || focus == null) focus = tile;
            }
            return focus;
        }

        private static string Percent(float v) => $"{(v - 1f) * 100f:+0;-0;0} %";

        private static List<string> Tones(int count)
        {
            var list = new List<string>();
            for (int i = 0; i < count; i++) list.Add($"Teinte {i + 1}");
            return list;
        }

        // ------------------------------------------------------------------ Petits outils

        private static Label Section(string text, float marginTop = 0f)
        {
            var label = ImagineTheme.TitleLabel(text, 21f, ImagineTheme.OrAncien, 2f);
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
            label.style.marginTop = marginTop;
            label.style.marginBottom = ImagineTheme.Espace2;
            return label;
        }

        private static Label Text(string text, float size, Color color, Font font = null)
        {
            var label = ImagineTheme.TextLabel(text ?? "", size, color, font);
            label.style.marginBottom = 4f;
            return label;
        }

        private static VisualElement Bullet(string text, Color color, string mark)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginBottom = 3f;
            var m = ImagineTheme.TextLabel(mark, 18f, color, ImagineTheme.TextBoldFont);
            m.style.width = 20f;
            row.Add(m);
            var t = ImagineTheme.TextLabel(text, 17f, color);
            t.style.flexShrink = 1;
            row.Add(t);
            return row;
        }

        private static VisualElement Spacer()
        {
            var s = new VisualElement();
            s.style.flexGrow = 1;
            return s;
        }

        // ====================================================================== Une ligne de race (médaillon)

        /// <summary>Une case de la grille des races : le portrait, le nom posé dessus, un cadre de bronze (or si choisie).</summary>
        private class RaceTile : VisualElement
        {
            public Action Picked;
            private readonly bool selected;
            private bool hover, focused;

            public RaceTile(RaceData race, bool selected)
            {
                this.selected = selected;
                focusable = true;
                tabIndex = 0;
                style.width = 152f;
                style.height = 152f;
                style.marginBottom = 10f;
                style.justifyContent = Justify.FlexEnd;
                style.backgroundColor = new Color(0.08f, 0.07f, 0.06f);
                Texture2D portrait = ImagineTheme.OptionalImage("Races/" + race.id);
                if (portrait != null)
                {
                    ImagineTheme.Background(this, portrait);
                    style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
                }
                else
                {
                    var medal = new RacePortrait(race, 110f);
                    medal.style.position = Position.Absolute;
                    medal.style.left = 21f; medal.style.top = 8f;
                    Add(medal);
                }
                var band = new VisualElement { pickingMode = PickingMode.Ignore };
                band.style.backgroundColor = new Color(0f, 0f, 0f, 0.62f);
                band.style.paddingTop = 2f; band.style.paddingBottom = 4f;
                // Le cadre du skin recouvre le bord : le bandeau du nom reste à l'intérieur.
                if (UISkin.Has("portrait_frame")) { band.style.marginLeft = 6f; band.style.marginRight = 6f; band.style.marginBottom = 9f; }
                Add(band);
                string name = race.family == "Feral" ? race.displayName : race.displayName;
                var label = ImagineTheme.TextLabel(name, 22f, selected ? ImagineTheme.Or : ImagineTheme.Encre, ImagineTheme.TitleFont);
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                band.Add(label);

                // Le cadre de la maquette (bronze, or si choisie), posé sur le portrait ; sinon le cadre dessiné.
                frame = new VisualElement { pickingMode = PickingMode.Ignore };
                ImagineTheme.Fill(frame);
                skinned = UISkin.Apply(frame, "portrait_frame");
                if (skinned) Add(frame);
                RefreshFrame();

                this.AddManipulator(new Clickable(() => Picked?.Invoke()));
                RegisterCallback<NavigationSubmitEvent>(_ => Picked?.Invoke());
                RegisterCallback<PointerEnterEvent>(_ => { hover = true; RefreshFrame(); });
                RegisterCallback<PointerLeaveEvent>(_ => { hover = false; RefreshFrame(); });
                RegisterCallback<FocusInEvent>(_ => { focused = true; RefreshFrame(); });
                RegisterCallback<FocusOutEvent>(_ => { focused = false; RefreshFrame(); });
                generateVisualContent += Draw;
                Ornament.RepaintOnResize(this);
            }

            private readonly VisualElement frame;
            private readonly bool skinned;

            private void RefreshFrame()
            {
                if (skinned)
                    UISkin.Apply(frame, selected ? "portrait_frame_selected" : hover || focused ? "portrait_frame_hover" : "portrait_frame", "portrait_frame");
                MarkDirtyRepaint();
            }

            private void Draw(MeshGenerationContext mgc)
            {
                float w = resolvedStyle.width, h = resolvedStyle.height;
                if (float.IsNaN(w) || w < 10f) return;
                var p = mgc.painter2D;
                if (skinned)
                {
                    // Le skin dessine le cadre : il reste le liseré du focus (clavier, manette).
                    if (focused && !selected) Ornament.Rect(p, new Rect(7f, 7f, w - 14f, h - 14f), ImagineTheme.WithAlpha(ImagineTheme.Or, 0.7f), 1.2f);
                    return;
                }
                Ornament.Rect(p, new Rect(1.5f, 1.5f, w - 3f, h - 3f), ImagineTheme.OrProfond, 4f);
                Color border = selected ? ImagineTheme.Or : ImagineTheme.WithAlpha(ImagineTheme.OrAncien, hover || focused ? 1f : 0.7f);
                Ornament.Rect(p, new Rect(1.5f, 1.5f, w - 3f, h - 3f), border, selected ? 2.5f : 1.5f);
                if (selected) Ornament.Rect(p, new Rect(5f, 5f, w - 10f, h - 10f), ImagineTheme.WithAlpha(ImagineTheme.Or, 0.45f), 1f);
                if (focused && !selected) Ornament.Rect(p, new Rect(4f, 4f, w - 8f, h - 8f), ImagineTheme.WithAlpha(ImagineTheme.Or, 0.6f), 1f);
            }
        }

        private class RaceRow : VisualElement
        {
            public Action Picked;
            private readonly bool selected;
            private bool hover, focused;

            public RaceRow(RaceData race, string name, string instinct, bool selected)
            {
                this.selected = selected;
                focusable = true;
                tabIndex = 0;
                style.flexDirection = FlexDirection.Row;
                style.alignItems = Align.Center;
                style.height = 84f;
                style.marginBottom = 8f;
                ImagineTheme.Padding(this, 0f, 10f);
                ImagineTheme.Background(this, selected ? ImagineTheme.Selected : ImagineTheme.Button);

                Add(new RacePortrait(race, 68f));
                var texts = new VisualElement();
                texts.style.marginLeft = 16f;
                texts.style.flexGrow = 1;
                Add(texts);
                texts.Add(ImagineTheme.TextLabel(name, 26f, selected ? ImagineTheme.Or : ImagineTheme.Encre, ImagineTheme.TitleFont));
                texts.Add(ImagineTheme.TextLabel($"Instinct : {instinct}", 15f, ImagineTheme.EncreDouce));

                this.AddManipulator(new Clickable(() => Picked?.Invoke()));
                RegisterCallback<NavigationSubmitEvent>(_ => Picked?.Invoke());
                RegisterCallback<PointerEnterEvent>(_ => { hover = true; MarkDirtyRepaint(); });
                RegisterCallback<PointerLeaveEvent>(_ => { hover = false; MarkDirtyRepaint(); });
                RegisterCallback<FocusInEvent>(_ => { focused = true; MarkDirtyRepaint(); });
                RegisterCallback<FocusOutEvent>(_ => { focused = false; MarkDirtyRepaint(); });
                generateVisualContent += Draw;
                Ornament.RepaintOnResize(this);
            }

            private void Draw(MeshGenerationContext mgc)
            {
                float w = resolvedStyle.width, h = resolvedStyle.height;
                if (float.IsNaN(w) || w < 10f) return;
                var p = mgc.painter2D;
                Ornament.Bevel(p, new Rect(0.5f, 0.5f, w - 1f, h - 1f), new Color(1f, 0.95f, 0.8f, 0.1f), new Color(0f, 0f, 0f, 0.6f), 1f);
                Color border = selected ? ImagineTheme.Or : ImagineTheme.WithAlpha(ImagineTheme.OrAncien, hover || focused ? 0.85f : 0.35f);
                Ornament.Rect(p, new Rect(1.5f, 1.5f, w - 3f, h - 3f), border, selected ? 1.6f : 1f);
                if (selected)
                {
                    Ornament.Diamond(p, new Vector2(w - 18f, h * 0.5f), 7f, ImagineTheme.OrProfond);
                    Ornament.Diamond(p, new Vector2(w - 18f, h * 0.5f), 4.5f, ImagineTheme.Or);
                }
                if (focused) Ornament.Rect(p, new Rect(-3f, -3f, w + 6f, h + 6f), ImagineTheme.Or, 2f);
            }
        }

        // ====================================================================== Le médaillon d'une race

        /// <summary>
        /// Un buste dessiné dans un médaillon d'or : la couleur de peau et de cheveux de la race,
        /// et ce qui la distingue (oreilles pointues, défenses, barbe, museau, cornes...).
        /// Une image Resources/UI/Races/&lt;id&gt;.png (un vrai portrait) le remplace si elle existe.
        /// </summary>
        private class RacePortrait : VisualElement
        {
            private readonly RaceData race;
            private readonly CharacterAppearance model;

            public RacePortrait(RaceData race, float size)
            {
                this.race = race;
                model = race.presets.Count > 0 ? race.presets[0] : new CharacterAppearance();
                style.width = size;
                style.height = size;
                pickingMode = PickingMode.Ignore;
                Texture2D portrait = ImagineTheme.OptionalImage("Races/" + race.id);
                if (portrait != null)
                {
                    ImagineTheme.Background(this, portrait);
                    ImagineTheme.Radius(this, size * 0.5f);
                }
                generateVisualContent += Draw;
            }

            private void Draw(MeshGenerationContext mgc)
            {
                float s = resolvedStyle.width;
                if (float.IsNaN(s) || s < 10f) return;
                var p = mgc.painter2D;
                var c = new Vector2(s * 0.5f, s * 0.5f);
                float r = s * 0.5f;
                bool painted = style.backgroundImage.value.texture != null;

                if (!painted)
                {
                    Disc(p, c, r - 2f, new Color(0.11f, 0.09f, 0.07f));
                    Disc(p, c + new Vector2(0f, -r * 0.2f), r * 0.6f, new Color(0.17f, 0.14f, 0.1f)); // un halo derrière la tête
                    DrawBust(p, s);
                }
                // L'anneau d'or (sombre, or, reflet).
                Ring(p, c, r - 2f, ImagineTheme.OrProfond, 4f);
                Ring(p, c, r - 2f, ImagineTheme.OrAncien, 2f);
                p.strokeColor = ImagineTheme.WithAlpha(ImagineTheme.OrPale, 0.8f);
                p.lineWidth = 1f;
                p.BeginPath();
                p.Arc(c, r - 3f, Angle.Degrees(200f), Angle.Degrees(320f));
                p.Stroke();
            }

            private void DrawBust(Painter2D p, float s)
            {
                Color skin = model.skin, hair = model.hair, outfit = model.outfit;
                float cx = s * 0.5f;
                // Épaules et tunique.
                p.fillColor = new Color(outfit.r * 0.85f, outfit.g * 0.85f, outfit.b * 0.85f, 1f);
                p.BeginPath();
                p.MoveTo(new Vector2(s * 0.14f, s * 0.95f));
                p.BezierCurveTo(new Vector2(s * 0.16f, s * 0.7f), new Vector2(s * 0.3f, s * 0.66f), new Vector2(cx, s * 0.66f));
                p.BezierCurveTo(new Vector2(s * 0.7f, s * 0.66f), new Vector2(s * 0.84f, s * 0.7f), new Vector2(s * 0.86f, s * 0.95f));
                p.ClosePath();
                p.Fill();
                // Cou et tête.
                Disc(p, new Vector2(cx, s * 0.64f), s * 0.07f, Color.Lerp(skin, Color.black, 0.15f));
                Color headColor = race.scales ? Color.Lerp(skin, Color.black, 0.1f) : skin;
                if (race.snout) Ellipse(p, new Vector2(cx, s * 0.44f), s * 0.17f, s * 0.18f, headColor);
                else Ellipse(p, new Vector2(cx, s * 0.43f), s * 0.15f, s * 0.18f, headColor);

                // Oreilles.
                switch (race.ears)
                {
                    case EarStyle.Elf:
                        Tri(p, new Vector2(cx - s * 0.14f, s * 0.42f), new Vector2(cx - s * 0.3f, s * 0.3f), new Vector2(cx - s * 0.13f, s * 0.48f), skin);
                        Tri(p, new Vector2(cx + s * 0.14f, s * 0.42f), new Vector2(cx + s * 0.3f, s * 0.3f), new Vector2(cx + s * 0.13f, s * 0.48f), skin);
                        break;
                    case EarStyle.Cat:
                    case EarStyle.Tall:
                        float tall = race.ears == EarStyle.Tall ? 0.16f : 0.1f;
                        Tri(p, new Vector2(cx - s * 0.15f, s * 0.32f), new Vector2(cx - s * 0.12f, s * (0.3f - tall)), new Vector2(cx - s * 0.03f, s * 0.28f), hair);
                        Tri(p, new Vector2(cx + s * 0.15f, s * 0.32f), new Vector2(cx + s * 0.12f, s * (0.3f - tall)), new Vector2(cx + s * 0.03f, s * 0.28f), hair);
                        break;
                    case EarStyle.Round:
                        Disc(p, new Vector2(cx - s * 0.13f, s * 0.29f), s * 0.05f, hair);
                        Disc(p, new Vector2(cx + s * 0.13f, s * 0.29f), s * 0.05f, hair);
                        break;
                    default:
                        Disc(p, new Vector2(cx - s * 0.15f, s * 0.44f), s * 0.03f, Color.Lerp(skin, Color.black, 0.1f));
                        Disc(p, new Vector2(cx + s * 0.15f, s * 0.44f), s * 0.03f, Color.Lerp(skin, Color.black, 0.1f));
                        break;
                }
                // Cheveux (dessus de la tête).
                if (race.hasHair && model.hairStyle != HairStyle.Shaved)
                {
                    p.fillColor = hair;
                    p.BeginPath();
                    p.Arc(new Vector2(cx, s * 0.41f), s * 0.155f, Angle.Degrees(180f), Angle.Degrees(360f));
                    p.ClosePath();
                    p.Fill();
                    if (model.hairStyle == HairStyle.Long)
                    {
                        Ellipse(p, new Vector2(cx - s * 0.14f, s * 0.5f), s * 0.04f, s * 0.12f, hair);
                        Ellipse(p, new Vector2(cx + s * 0.14f, s * 0.5f), s * 0.04f, s * 0.12f, hair);
                    }
                }
                // Cornes (Drakéide).
                if (race.horns)
                {
                    Tri(p, new Vector2(cx - s * 0.1f, s * 0.3f), new Vector2(cx - s * 0.2f, s * 0.12f), new Vector2(cx - s * 0.05f, s * 0.28f), new Color(0.85f, 0.8f, 0.7f));
                    Tri(p, new Vector2(cx + s * 0.1f, s * 0.3f), new Vector2(cx + s * 0.2f, s * 0.12f), new Vector2(cx + s * 0.05f, s * 0.28f), new Color(0.85f, 0.8f, 0.7f));
                }
                // Museau.
                if (race.snout) Ellipse(p, new Vector2(cx, s * 0.52f), s * 0.07f, s * 0.05f, Color.Lerp(skin, Color.white, 0.25f));
                // Les yeux.
                Color eyes = race.eyeColor;
                Disc(p, new Vector2(cx - s * 0.055f, s * 0.44f), s * 0.018f, eyes);
                Disc(p, new Vector2(cx + s * 0.055f, s * 0.44f), s * 0.018f, eyes);
                // Barbe (Nain : toujours ; sinon si le modèle en a une).
                if (model.beard && race.beardAllowed)
                {
                    p.fillColor = hair;
                    p.BeginPath();
                    p.MoveTo(new Vector2(cx - s * 0.13f, s * 0.48f));
                    p.LineTo(new Vector2(cx + s * 0.13f, s * 0.48f));
                    p.LineTo(new Vector2(cx + s * 0.07f, s * 0.66f));
                    p.LineTo(new Vector2(cx, s * 0.7f));
                    p.LineTo(new Vector2(cx - s * 0.07f, s * 0.66f));
                    p.ClosePath();
                    p.Fill();
                }
                // Défenses (Orc).
                if (race.tusks)
                {
                    Tri(p, new Vector2(cx - s * 0.06f, s * 0.54f), new Vector2(cx - s * 0.075f, s * 0.47f), new Vector2(cx - s * 0.035f, s * 0.54f), Color.white);
                    Tri(p, new Vector2(cx + s * 0.06f, s * 0.54f), new Vector2(cx + s * 0.075f, s * 0.47f), new Vector2(cx + s * 0.035f, s * 0.54f), Color.white);
                }
            }

            private static void Disc(Painter2D p, Vector2 c, float r, Color color)
            {
                p.fillColor = new Color(color.r, color.g, color.b, 1f);
                p.BeginPath();
                p.Arc(c, r, Angle.Degrees(0f), Angle.Degrees(360f));
                p.Fill();
            }

            private static void Ring(Painter2D p, Vector2 c, float r, Color color, float width)
            {
                p.strokeColor = color;
                p.lineWidth = width;
                p.BeginPath();
                p.Arc(c, r, Angle.Degrees(0f), Angle.Degrees(360f));
                p.Stroke();
            }

            private static void Ellipse(Painter2D p, Vector2 c, float rx, float ry, Color color)
            {
                p.fillColor = new Color(color.r, color.g, color.b, 1f);
                p.BeginPath();
                const int n = 24;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    var pt = c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                    if (i == 0) p.MoveTo(pt); else p.LineTo(pt);
                }
                p.ClosePath();
                p.Fill();
            }

            private static void Tri(Painter2D p, Vector2 a, Vector2 b, Vector2 c, Color color)
            {
                p.fillColor = new Color(color.r, color.g, color.b, 1f);
                p.BeginPath();
                p.MoveTo(a); p.LineTo(b); p.LineTo(c);
                p.ClosePath();
                p.Fill();
            }
        }

        // ====================================================================== Le champ du pseudo

        /// <summary>
        /// Un champ de saisie « Or et cuir » (fait main : il ne dépend d'aucun thème Unity).
        /// Tape les lettres, Retour arrière efface, Entrée valide. Un curseur clignote.
        /// </summary>
        private class NameField : VisualElement
        {
            public Action<string> Changed;
            public Action Submitted;
            private readonly Label text;
            private readonly int maxLength;
            private string value;
            private bool focused, caretOn;
            private readonly bool skinned;

            public NameField(string initial, int maxLength)
            {
                this.maxLength = maxLength;
                value = initial ?? "";
                focusable = true;
                tabIndex = 0;
                style.height = 66f;
                style.justifyContent = Justify.Center;
                ImagineTheme.Padding(this, 0f, 20f);
                skinned = UISkin.ApplyBox(this, "inset");
                if (!skinned) style.backgroundColor = new Color(0.05f, 0.04f, 0.03f, 0.95f);
                text = ImagineTheme.TextLabel("", 30f, ImagineTheme.OrPale, ImagineTheme.TitleFont);
                text.style.whiteSpace = WhiteSpace.NoWrap;
                Add(text);

                RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
                RegisterCallback<FocusInEvent>(_ => { focused = true; Refresh(); });
                RegisterCallback<FocusOutEvent>(_ => { focused = false; Refresh(); });
                RegisterCallback<PointerDownEvent>(_ => Focus());
                schedule.Execute(() => { caretOn = !caretOn; Refresh(); }).Every(500);
                generateVisualContent += Draw;
                Ornament.RepaintOnResize(this);
                Refresh();
            }

            public void SetText(string t)
            {
                value = t ?? "";
                Refresh();
            }

            private void OnKey(KeyDownEvent e)
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.character == '\n' || e.character == '\r')
                {
                    Submitted?.Invoke();
                    e.StopPropagation();
                    return;
                }
                if (e.keyCode == KeyCode.Backspace)
                {
                    if (value.Length > 0) { value = value.Substring(0, value.Length - 1); Changed?.Invoke(value); Refresh(); }
                    e.StopPropagation();
                    return;
                }
                char ch = e.character;
                if (ch >= ' ' && ch != 127 && value.Length < maxLength)
                {
                    value += ch;
                    Changed?.Invoke(value);
                    Refresh();
                    e.StopPropagation();
                }
                // Les flèches gardent leur rôle (passer à l'élément suivant).
            }

            private void Refresh()
            {
                bool showCaret = focused && caretOn;
                text.text = value.Length == 0 && !focused ? "Ton pseudo..." : value + (showCaret ? "|" : " ");
                text.style.color = value.Length == 0 && !focused ? ImagineTheme.EncreDouce : ImagineTheme.OrPale;
                MarkDirtyRepaint();
            }

            private void Draw(MeshGenerationContext mgc)
            {
                float w = resolvedStyle.width, h = resolvedStyle.height;
                if (float.IsNaN(w) || w < 10f) return;
                var p = mgc.painter2D;
                if (skinned)
                {
                    if (focused) Ornament.Rect(p, new Rect(6f, 6f, w - 12f, h - 12f), ImagineTheme.WithAlpha(ImagineTheme.Or, 0.8f), 1.5f);
                    return;
                }
                Ornament.InnerShadow(p, new Rect(1f, 1f, w - 2f, h - 2f), 8, 0.6f);
                Ornament.Bevel(p, new Rect(1f, 1f, w - 2f, h - 2f), new Color(0f, 0f, 0f, 0.8f), ImagineTheme.WithAlpha(ImagineTheme.OrPale, 0.25f), 1f);
                Ornament.Rect(p, new Rect(2.5f, 2.5f, w - 5f, h - 5f), focused ? ImagineTheme.Or : ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.7f), focused ? 2f : 1.2f);
            }
        }
    }
}
