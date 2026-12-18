using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// LE MENU PRINCIPAL : le logo IMAGINE, la devise, et Jouer / Personnaliser / Charger / Options / Quitter.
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
            // ---- Le fond
            var background = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(background);
            Texture2D image = ImagineTheme.OptionalImage(BackgroundImage);
            if (image != null)
            {
                ImagineTheme.Background(background, image);
                background.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            }
            else background.style.backgroundColor = new Color(0.02f, 0.015f, 0.01f, 0.25f); // le monde, un peu assombri
            Root.Add(background);
            Root.Add(Overlay(ImagineTheme.ShadeBottom));
            Root.Add(Overlay(ImagineTheme.Vignette));

            // ---- Le logo et la devise
            var column = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(column);
            column.style.alignItems = Align.Center;
            column.style.paddingTop = 96f;
            Root.Add(column);

            var logo = ImagineTheme.TitleLabel("Imagine", 148f, ImagineTheme.OrPale, 22f);
            ImagineTheme.TextShadow(logo, 14f, 0.9f);
            column.Add(logo);
            var line = new OrnamentLine(600f, 9f);
            line.style.marginTop = -6f;
            column.Add(line);
            var motto = ImagineTheme.TextLabel("Tout commence avec rien. Le reste, tu le bâtis.", 32f, ImagineTheme.Encre, ImagineTheme.TitleFont);
            motto.style.unityTextAlign = TextAnchor.MiddleCenter;
            motto.style.marginTop = 8f;
            ImagineTheme.TextShadow(motto, 8f, 0.9f);
            column.Add(motto);

            // ---- Les boutons
            var buttons = new VisualElement();
            buttons.style.width = 430f;
            buttons.style.marginTop = 64f;
            column.Add(buttons);

            var play = new ImagineButton("Jouer", Play, ImagineButton.Kind.Primary, 66f, 28f);
            buttons.Add(play);
            buttons.Add(new ImagineButton("Personnaliser", Customize, ImagineButton.Kind.Secondary, 56f));
            load = new ImagineButton("Charger", LoadGame, ImagineButton.Kind.Secondary, 56f);
            buttons.Add(load);
            buttons.Add(new ImagineButton("Options", () => UI.Push(new OptionsScreen()), ImagineButton.Kind.Secondary, 56f));
            buttons.Add(new ImagineButton("Quitter", Quit, ImagineButton.Kind.Secondary, 56f));
            FirstFocus = play;

            // ---- Pied de page
            var footer = ImagineTheme.TextLabel("Souris, ou flèches + Entrée · Version de test", 15f, ImagineTheme.EncreDouce);
            footer.style.position = Position.Absolute;
            footer.style.left = 28f;
            footer.style.bottom = 20f;
            ImagineTheme.TextShadow(footer, 4f, 0.8f);
            Root.Add(footer);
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
            if (save != null) save.Load();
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
}
