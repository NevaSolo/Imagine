using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// LE MENU PRINCIPAL (maquette docs/pdf) : à gauche, le logo IMAGINE, la devise, et Nouvelle partie ou Continuer / Personnaliser / Charger / Paramètres / Crédits / Quitter.
    ///
    /// Fond : l'image Resources/UI/Backgrounds/MenuPrincipal (si elle existe), sinon le monde lui-même,
    /// assombri sur les bords (le joueur, de dos, regarde la vallée).
    /// </summary>
    public class MainMenuScreen : UIScreen
    {
        public const string BackgroundImage = "Backgrounds/MenuPrincipal";

        public override bool CanGoBack => false; // Échap ne ferme pas le menu principal

        private ImagineButton load;

        protected override void Build()
        {
            // ---- Le fond : l'illustration (Resources/UI/Backgrounds/MenuPrincipal), sinon le monde
            var background = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(background);
            Texture2D image = ImagineTheme.OptionalImage(BackgroundImage);
            if (image != null)
            {
                ImagineTheme.Background(background, image);
                background.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            }
            else background.style.backgroundColor = new Color(0.02f, 0.015f, 0.01f, 0.25f);
            Root.Add(background);
            Root.Add(Overlay(ImagineTheme.ShadeLeft));   // la colonne de gauche reste lisible
            Root.Add(Overlay(ImagineTheme.Vignette));

            // ---- La colonne de gauche (maquette : logo, devise, boutons empilés)
            var column = new VisualElement { pickingMode = PickingMode.Ignore };
            column.style.position = Position.Absolute;
            column.style.left = 90f;
            column.style.top = 40f;
            column.style.width = 560f;
            column.style.alignItems = Align.Center;
            Root.Add(column);

            // Le logo peint de la maquette (étoile, lettres, devise), s'il est dans le skin ; sinon le logo dessiné.
            if (UISkin.TryGet("logo", out var logoImage))
            {
                var painted = new VisualElement { pickingMode = PickingMode.Ignore };
                painted.style.width = 540f;
                painted.style.height = 540f * logoImage.texture.height / logoImage.texture.width;
                UISkin.ApplyImage(painted, "logo");
                column.Add(painted);
            }
            else BuildDrawnLogo(column);

            var line = new OrnamentLine(420f, 7f);
            line.style.marginTop = 6f;
            column.Add(line);

            var buttons = new VisualElement();
            buttons.style.width = 360f;
            buttons.style.marginTop = 30f;
            column.Add(buttons);
            BuildButtons(buttons);

            // ---- Pied de page
            var footer = ImagineTheme.TextLabel("Souris, ou flèches + Entrée · Version de test", 15f, ImagineTheme.EncreDouce);
            footer.style.position = Position.Absolute;
            footer.style.left = 28f;
            footer.style.bottom = 20f;
            ImagineTheme.TextShadow(footer, 4f, 0.8f);
            Root.Add(footer);
        }

        /// <summary>Le logo dessiné (sans skin) : l'étoile-boussole, « IMAGINE », la devise.</summary>
        private static void BuildDrawnLogo(VisualElement column)
        {
            column.Add(new CompassStar(96f));
            var logo = ImagineTheme.TitleLabel("IMAGINE", 112f, ImagineTheme.OrPale, 6f);
            logo.style.marginTop = -52f;
            logo.style.whiteSpace = WhiteSpace.NoWrap;
            logo.style.unityTextAlign = TextAnchor.MiddleCenter;
            logo.style.unityTextOutlineWidth = 0.12f;
            logo.style.unityTextOutlineColor = ImagineTheme.OrProfond;
            ImagineTheme.TextShadow(logo, 14f, 0.95f);
            column.Add(logo);
            var motto = ImagineTheme.TextLabel("Survivre · Apprendre · Laisser sa légende", 30f, ImagineTheme.Encre, ImagineTheme.TitleFont);
            motto.style.unityTextAlign = TextAnchor.MiddleCenter;
            motto.style.marginTop = -10f;
            ImagineTheme.TextShadow(motto, 8f, 0.95f);
            column.Add(motto);
        }

        private void BuildButtons(VisualElement buttons)
        {
            bool hasCharacter = ProfileStore.Exists;
            var play = new ImagineButton(hasCharacter ? "Continuer" : "Nouvelle partie", Play, ImagineButton.Kind.Primary, 58f, 27f);
            buttons.Add(play);
            if (hasCharacter) buttons.Add(new ImagineButton("Personnaliser", Customize, ImagineButton.Kind.Secondary, 48f));
            load = new ImagineButton("Charger", LoadGame, ImagineButton.Kind.Secondary, 48f);
            buttons.Add(load);
            buttons.Add(new ImagineButton("Paramètres", () => UI.Push(new OptionsScreen()), ImagineButton.Kind.Secondary, 48f));
            buttons.Add(new ImagineButton("Crédits", () => UI.Push(new CreditsScreen()), ImagineButton.Kind.Secondary, 48f));
            buttons.Add(new ImagineButton("Quitter", Quit, ImagineButton.Kind.Secondary, 48f));
            FirstFocus = play;
        }

        public override void OnShow()
        {
            base.OnShow();
            load.SetAvailable(File.Exists(SaveSystem.SavePath));
        }

        private static VisualElement Overlay(Texture2D texture)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(e);
            ImagineTheme.Background(e, texture);
            return e;
        }

        // ================================================================== Actions

        /// <summary>Jouer : sans personnage, on le crée d'abord ; sinon on reprend la partie (chargée au lancement).</summary>
        private void Play()
        {
            UI.CloseAll();
            if (!ProfileStore.Exists) CharacterCreator.Launch(false, null);
        }

        /// <summary>Personnaliser : l'écran de création (pré-rempli si le personnage existe), puis retour au menu.</summary>
        private void Customize()
        {
            UI.CloseAll();
            CharacterCreator.Launch(ProfileStore.Exists, () => { if (ImagineUI.Instance != null) ImagineUI.Instance.ShowMainMenu(); });
        }

        /// <summary>Charger : reprend la dernière sauvegarde.</summary>
        private void LoadGame()
        {
            if (!ProfileStore.Exists) { Play(); return; }
            var save = Object.FindFirstObjectByType<SaveSystem>();
            UI.CloseAll();
            // L'écran de chargement : la sauvegarde est lue pendant que la jauge avance.
            if (save != null) UI.Push(new LoadingScreen(() => save.Load()));
        }

        private static void Quit()
        {
            var save = Object.FindFirstObjectByType<SaveSystem>();
            if (save != null && ProfileStore.Exists) save.Save(false);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    /// <summary>L'étoile-boussole au-dessus du logo (maquette) : quatre branches, un anneau, en bronze.</summary>
    public class CompassStar : VisualElement
    {
        public CompassStar(float size)
        {
            style.width = size;
            style.height = size;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext mgc)
        {
            float w = resolvedStyle.width;
            if (float.IsNaN(w)) return;
            var p = mgc.painter2D;
            var c = new Vector2(w * 0.5f, w * 0.5f);
            float r = w * 0.5f;
            p.strokeColor = ImagineTheme.WithAlpha(ImagineTheme.OrAncien, 0.9f);
            p.lineWidth = 1.5f;
            p.BeginPath(); p.Arc(c, r * 0.42f, Angle.Degrees(0f), Angle.Degrees(360f)); p.Stroke();
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                float len = i % 2 == 0 ? r : r * 0.5f;
                float half = i % 2 == 0 ? r * 0.09f : r * 0.06f;
                var dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
                var side = new Vector2(dir.y, -dir.x);
                p.fillColor = i % 2 == 0 ? ImagineTheme.OrPale : ImagineTheme.OrAncien;
                p.BeginPath();
                p.MoveTo(c + dir * len);
                p.LineTo(c + side * half);
                p.LineTo(c - side * half);
                p.ClosePath();
                p.Fill();
            }
        }
    }

    /// <summary>Les crédits : qui a fait quoi, et les licences des ressources gratuites.</summary>
    public class CreditsScreen : UIScreen
    {
        protected override void Build()
        {
            Root.style.alignItems = Align.Center;
            Root.style.justifyContent = Justify.Center;
            Root.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
            var panel = new OrnatePanel();
            panel.style.width = 820f;
            Root.Add(panel);
            panel.Content.Add(new TitleBanner("Crédits"));
            // Le skin : le logo peint, le filet doré, puis les crédits dans l'encadré en creux, un losange devant chaque titre.
            var logo = new VisualElement { pickingMode = PickingMode.Ignore };
            if (UISkin.ApplyImage(logo, "logo"))
            {
                logo.style.width = 380f; logo.style.height = 130f;
                logo.style.alignSelf = Align.Center;
                panel.Content.Add(logo);
            }
            panel.Content.Add(new OrnamentLine(520f, 6f) { style = { marginTop = 4f, marginBottom = 10f } });
            var box = new VisualElement();
            if (UISkin.ApplyBox(box, "inset")) ImagineTheme.Padding(box, 10f, 26f);
            panel.Content.Add(box);
            void Line(string title, string text)
            {
                var head = new VisualElement();
                head.style.flexDirection = FlexDirection.Row;
                head.style.alignItems = Align.Center;
                head.style.marginTop = 10f;
                var gem = UISkin.Icon("separator_gem", 16f);
                if (gem != null) { gem.style.marginRight = 8f; head.Add(gem); }
                head.Add(ImagineTheme.TextLabel(title, 22f, ImagineTheme.Or, ImagineTheme.TitleFont));
                box.Add(head);
                var body = ImagineTheme.TextLabel(text, 18f, ImagineTheme.Encre);
                body.style.whiteSpace = WhiteSpace.Normal;
                body.style.marginLeft = gem != null ? 24f : 0f;
                box.Add(body);
            }
            Line("IMAGINE", "Un jeu de NevaSolo.");
            Line("Décor", "Book of the Dead : Environment (Unity Technologies) — terrain et arbres.");
            Line("Personnages", "Mixamo (Adobe) — modèles humanoïdes.");
            Line("Animaux, bêtes et village", "Quaternius — packs gratuits CC0 (Farm Animals, Enemies, Medieval Village MegaKit).");
            Line("Polices", "Cormorant Garamond et Alegreya Sans — licence SIL Open Font.");
            var back = new ImagineButton("Retour", () => UI.Pop(), ImagineButton.Kind.Primary, 54f);
            back.style.width = 260f;
            back.style.alignSelf = Align.Center;
            back.style.marginTop = 24f;
            panel.Content.Add(back);
            FirstFocus = back;
        }
    }
}
