using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// LES OPTIONS : Graphismes, Audio, Gameplay, Commandes.
    /// Les réglages s'appliquent tout de suite, sauf la résolution et le mode d'affichage (bouton « Appliquer »).
    /// Tout est gardé sur le PC (voir GameSettings).
    /// </summary>
    public class OptionsScreen : UIScreen
    {
        private static readonly string[] Tabs = { "Graphismes", "Audio", "Gameplay", "Commandes" };

        private VisualElement page;
        private VerticalTabs tabs;
        private Label status;

        // Résolution et mode d'affichage choisis, appliqués avec « Appliquer ».
        private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
        private int pendingResolution, pendingMode;

        protected override void Build()
        {
            var shade = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(shade);
            shade.style.backgroundColor = new Color(0.02f, 0.015f, 0.01f, 0.78f);
            Root.Add(shade);
            Root.style.alignItems = Align.Center;
            Root.style.justifyContent = Justify.Center;

            var panel = new OrnatePanel();
            panel.style.width = 1180f;
            panel.style.height = 760f;
            Root.Add(panel);
            panel.Content.Add(new TitleBanner("Options", 30f));

            var body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1;
            panel.Content.Add(body);

            page = new VisualElement();
            page.style.flexGrow = 1;
            // L'encadré en creux du skin autour des réglages (comme le détail de l'artisanat).
            if (UISkin.ApplyBox(page, "inset")) ImagineTheme.Padding(page, 16f, 18f);
            tabs = new VerticalTabs(Tabs, ShowTab);
            body.Add(tabs);
            body.Add(page);

            // ---- Barre du bas
            var bar = new VisualElement();
            bar.style.flexDirection = FlexDirection.Row;
            bar.style.alignItems = Align.Center;
            bar.style.marginTop = ImagineTheme.Espace3;
            panel.Content.Add(bar);
            var reset = new ImagineButton("Par défaut", ResetDefaults, ImagineButton.Kind.Secondary, 48f, 20f);
            reset.style.marginBottom = 0;
            bar.Add(reset);
            status = ImagineTheme.TextLabel("", 16f, ImagineTheme.VieOk);
            status.style.flexGrow = 1;
            status.style.unityTextAlign = TextAnchor.MiddleCenter;
            bar.Add(status);
            var back = new ImagineButton("Retour", () => UI.Pop(), ImagineButton.Kind.Secondary, 48f, 20f);
            back.style.marginBottom = 0;
            back.style.marginRight = ImagineTheme.Espace3;
            bar.Add(back);
            var apply = new ImagineButton("Appliquer", Apply, ImagineButton.Kind.Primary, 48f, 20f);
            apply.style.marginBottom = 0;
            bar.Add(apply);

            ReadDisplay();
            tabs.Select(0);
            FirstFocus = tabs.Tab(0);
        }

        // ================================================================== Pages

        private void ShowTab(int index)
        {
            page.Clear();
            status.text = "";
            switch (index)
            {
                case 0: Graphics(); break;
                case 1: Audio(); break;
                case 2: Gameplay(); break;
                default: Controls(); break;
            }
        }

        private void Graphics()
        {
            var names = new List<string>();
            foreach (var n in QualitySettings.names) names.Add(GameSettings.QualityName(n));
            page.Add(new OptionSelector("Qualité graphique", names, GameSettings.QualityLevel, i => GameSettings.QualityLevel = i));

            var resNames = new List<string>();
            foreach (var r in resolutions) resNames.Add($"{r.x} × {r.y}");
            page.Add(new OptionSelector("Résolution", resNames, pendingResolution, i => { pendingResolution = i; Pending(); }));
            page.Add(new OptionSelector("Mode d'affichage", GameSettings.DisplayModeNames, pendingMode, i => { pendingMode = i; Pending(); }));
            page.Add(new ImagineToggle("Synchronisation verticale", GameSettings.VSync, v => GameSettings.VSync = v));
            page.Add(new ImagineToggle("Flou de mouvement", GameSettings.MotionBlur, v => GameSettings.MotionBlur = v));
            page.Add(new ImagineSlider("Luminosité", 0f, 1f, GameSettings.Brightness, 0.05f, v => $"{Mathf.RoundToInt(v * 100f)} %",
                                       v => GameSettings.Brightness = v));
            page.Add(Note("La résolution et le mode d'affichage changent avec « Appliquer ». Le reste s'applique tout de suite."));
        }

        private void Audio()
        {
            page.Add(new ImagineSlider("Volume général", 0f, 1f, GameSettings.MasterVolume, 0.05f, v => $"{Mathf.RoundToInt(v * 100f)} %",
                                       v => GameSettings.MasterVolume = v));
            page.Add(Note("Musique, ambiance et effets auront chacun leur réglage quand les sons du jeu arriveront."));
        }

        private void Gameplay()
        {
            page.Add(new ImagineSlider("Sensibilité de la souris", 0.5f, 8f, GameSettings.MouseSensitivity, 0.25f, v => v.ToString("0.00"),
                                       v => GameSettings.MouseSensitivity = v));
            page.Add(new ImagineToggle("Inverser l'axe vertical", GameSettings.InvertY, v => GameSettings.InvertY = v));
            page.Add(new ImagineSlider("Champ de vision", 50f, 90f, GameSettings.FieldOfView, 1f, v => $"{Mathf.RoundToInt(v)}°",
                                       v => GameSettings.FieldOfView = v));
            page.Add(new OptionSelector("Sauvegarde automatique", GameSettings.AutosaveNames, GameSettings.AutosaveIndex,
                                        i => GameSettings.AutosaveIndex = i));
            page.Add(new ImagineToggle("Afficher ce que pensent les PNJ (F3)", GameSettings.ShowNpcThoughts, v => GameSettings.ShowNpcThoughts = v));
        }

        private void Controls()
        {
            var columns = new VisualElement();
            columns.style.flexDirection = FlexDirection.Row;
            page.Add(columns);
            var left = new VisualElement { style = { flexGrow = 1, marginRight = ImagineTheme.Espace3 } };
            var right = new VisualElement { style = { flexGrow = 1 } };
            columns.Add(left);
            columns.Add(right);

            left.Add(new InfoRow("Se déplacer", "Z Q S D · W A S D · flèches"));
            left.Add(new InfoRow("Courir", "Maj gauche"));
            left.Add(new InfoRow("Sauter", "Espace"));
            left.Add(new InfoRow("Regarder autour", "Souris"));
            left.Add(new InfoRow("Zoom de la caméra", "Molette"));
            left.Add(new InfoRow("Attaquer, tirer, récolter", "Clic gauche"));
            left.Add(new InfoRow("Interagir, parler", "E"));
            left.Add(new InfoRow("Menu pause, retour", "Échap"));

            right.Add(new InfoRow("Inventaire", "Tab ou I"));
            right.Add(new InfoRow("Fabrication", "C"));
            right.Add(new InfoRow("Construire", "B (R : tourner, 1-9 : choisir)"));
            right.Add(new InfoRow("Annuler la construction", "Clic droit"));
            right.Add(new InfoRow("Aide", "H"));
            right.Add(new InfoRow("Pensées des PNJ", "F3"));
            right.Add(new InfoRow("Sauvegarder", "F5"));
            right.Add(new InfoRow("Charger", "F9"));

            page.Add(Note("Les touches ne se changent pas encore : ce sera possible avec la manette et le nouveau système de commandes."));
        }

        private static Label Note(string text)
        {
            var note = ImagineTheme.TextLabel(text, 16f, ImagineTheme.EncreDouce);
            note.style.marginTop = ImagineTheme.Espace3;
            note.style.paddingLeft = 14f;
            return note;
        }

        // ================================================================== Résolution

        private void ReadDisplay()
        {
            resolutions.Clear();
            foreach (var r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (!resolutions.Contains(size)) resolutions.Add(size);
            }
            var current = new Vector2Int(Screen.width, Screen.height);
            if (!resolutions.Contains(current)) resolutions.Add(current);
            resolutions.Sort((a, b) => b.x != a.x ? b.x.CompareTo(a.x) : b.y.CompareTo(a.y));
            pendingResolution = resolutions.IndexOf(current);
            pendingMode = System.Array.IndexOf(GameSettings.DisplayModes, Screen.fullScreenMode);
            if (pendingMode < 0) pendingMode = 2;
        }

        private void Pending() => status.text = "« Appliquer » pour changer l'affichage.";

        private void Apply()
        {
            if (pendingResolution >= 0 && pendingResolution < resolutions.Count)
            {
                Vector2Int size = resolutions[pendingResolution];
                GameSettings.ApplyDisplay(size.x, size.y, GameSettings.DisplayModes[pendingMode]);
            }
            PlayerPrefs.Save();
            status.text = "Réglages appliqués.";
        }

        private void ResetDefaults()
        {
            GameSettings.ResetToDefaults();
            int tab = tabs.Selected;
            ShowTab(tab < 0 ? 0 : tab); // les lignes affichent les nouvelles valeurs
            status.text = "Réglages remis par défaut.";
        }

        public override void OnHide() => PlayerPrefs.Save();
    }
}
