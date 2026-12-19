using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// LE MENU PAUSE (Échap en jeu) : Reprendre, Inventaire, Sauvegarder, Options, Quitter au menu principal.
    /// Le monde reste visible derrière, assombri.
    /// </summary>
    public class PauseScreen : UIScreen
    {
        private Label status;

        protected override void Build()
        {
            var shade = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(shade);
            shade.style.backgroundColor = new Color(0.02f, 0.015f, 0.01f, 0.62f);
            Root.Add(shade);
            var vignette = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(vignette);
            ImagineTheme.Background(vignette, ImagineTheme.Vignette);
            Root.Add(vignette);

            Root.style.alignItems = Align.Center;
            Root.style.justifyContent = Justify.Center;

            var panel = new OrnatePanel();
            panel.style.width = 500f;
            Root.Add(panel);
            panel.Content.Add(new TitleBanner("Menu pause"));
            panel.Content.Add(new OrnamentLine(380f, 6f) { style = { marginBottom = ImagineTheme.Espace3 } });

            var resume = new ImagineButton("Reprendre", () => UI.CloseAll(), ImagineButton.Kind.Primary, 58f);
            panel.Content.Add(resume);
            panel.Content.Add(new ImagineButton("Inventaire", OpenInventory));
            panel.Content.Add(new ImagineButton("Carte du monde", () => { UI.CloseAll(); UI.OpenWorldMap(); }));
            panel.Content.Add(new ImagineButton("Sauvegarder", Save));
            panel.Content.Add(new ImagineButton("Options", () => UI.Push(new OptionsScreen())));
            panel.Content.Add(new ImagineButton("Quitter au menu principal", QuitToMenu));
            FirstFocus = resume;

            status = ImagineTheme.TextLabel("", 16f, ImagineTheme.VieOk);
            status.style.unityTextAlign = TextAnchor.MiddleCenter;
            status.style.marginTop = 4f;
            panel.Content.Add(status);

            var hint = ImagineTheme.TextLabel("Échap : reprendre", 15f, ImagineTheme.EncreDouce);
            hint.style.unityTextAlign = TextAnchor.MiddleCenter;
            hint.style.marginTop = ImagineTheme.Espace3;
            ImagineTheme.TextShadow(hint, 4f, 0.8f);
            Root.Add(hint);
        }

        public override void OnShow()
        {
            base.OnShow();
            status.text = "";
        }

        private void OpenInventory()
        {
            UI.CloseAll();
            if (GameHUD.Instance != null) GameHUD.Instance.Open(GameHUD.Panel.Inventory);
        }

        private void Save()
        {
            var save = Object.FindFirstObjectByType<SaveSystem>();
            if (save == null) return;
            save.Save(false);
            status.text = $"Partie sauvegardée ({System.DateTime.Now:HH:mm}).";
        }

        private void QuitToMenu()
        {
            var save = Object.FindFirstObjectByType<SaveSystem>();
            if (save != null) save.Save(false); // on ne perd rien en revenant au menu
            UI.ShowMainMenu();
        }
    }
}
