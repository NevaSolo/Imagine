using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// L'ÉCRAN DE CHARGEMENT (bouton « Charger » du menu principal, touche F9) : l'illustration du menu, le logo peint,
    /// la bannière, une jauge dorée qui se remplit et une astuce. Le travail (la lecture de la sauvegarde) se fait
    /// pendant que la jauge avance, quand l'écran est déjà affiché ; puis l'écran se ferme et la partie reprend.
    /// Le temps réel fait avancer la jauge : le jeu est en pause derrière.
    /// </summary>
    public class LoadingScreen : UIScreen
    {
        private const float Duration = 1.6f;   // la durée totale de l'écran (secondes)
        private const float WorkAt = 0.35f;    // le moment du travail (fraction de la durée)

        private static readonly string[] Tips =
        {
            "F5 sauvegarde la partie ; une sauvegarde automatique se fait aussi en cours de route.",
            "Un monstre unique ne meurt qu'une fois : son arme n'existe qu'en un seul exemplaire.",
            "Clic droit maintenu : la garde arrête les coups de face, au prix de l'endurance.",
            "Gaspard sert un plat du jour à l'auberge : il cale la faim et la soif pour la journée.",
            "Le Livre du village se souvient de tout : chroniques, légendes et bestiaire.",
            "Un coffre garde ce que ton sac ne peut plus porter.",
            "Les Ferals voient mieux la nuit ; les Humains construisent avec économie.",
        };

        private readonly Action work;
        private readonly string title;
        private HudView.Gauge gauge;
        private VisualElement plainFill;
        private Label percent;
        private float start = -1f;
        private bool worked;
        private IVisualElementScheduledItem ticker;

        public LoadingScreen(Action work, string title = "Chargement de la partie")
        {
            this.work = work;
            this.title = title;
        }

        public override bool CanGoBack => false; // Échap ne ferme pas un chargement

        protected override void Build()
        {
            // Le fond : l'illustration du menu principal (sinon un noir chaud), et la vignette.
            Root.style.backgroundColor = new Color(0.03f, 0.025f, 0.02f, 1f);
            Texture2D art = ImagineTheme.OptionalImage(MainMenuScreen.BackgroundImage);
            if (art != null)
            {
                var bg = new VisualElement { pickingMode = PickingMode.Ignore };
                ImagineTheme.Fill(bg);
                ImagineTheme.Background(bg, art);
                bg.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
                Root.Add(bg);
            }
            var vignette = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(vignette);
            ImagineTheme.Background(vignette, ImagineTheme.Vignette);
            Root.Add(vignette);
            var shade = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(shade);
            shade.style.backgroundColor = new Color(0f, 0f, 0f, 0.35f);
            Root.Add(shade);

            // Au centre : le logo, la bannière, la jauge, l'astuce.
            var column = new VisualElement { pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(column);
            column.style.alignItems = Align.Center;
            column.style.justifyContent = Justify.Center;
            Root.Add(column);

            var logo = new VisualElement { pickingMode = PickingMode.Ignore };
            if (UISkin.ApplyImage(logo, "logo"))
            {
                logo.style.width = 620f; logo.style.height = 210f;
                column.Add(logo);
            }
            else
            {
                var text = ImagineTheme.TitleLabel("IMAGINE", 112f, ImagineTheme.OrPale, 6f);
                ImagineTheme.TextShadow(text, 14f, 0.95f);
                column.Add(text);
            }
            column.Add(new OrnamentLine(560f, 7f) { style = { marginTop = 6f, marginBottom = 18f } });
            column.Add(new TitleBanner(title, 28f));

            // La jauge : celle du HUD (cadre à pointe dorée), en or ; sinon une barre simple.
            var bar = new VisualElement { pickingMode = PickingMode.Ignore };
            bar.style.flexDirection = FlexDirection.Row;
            bar.style.alignItems = Align.Center;
            bar.style.marginTop = 8f;
            column.Add(bar);
            if (UISkin.Has("gauge"))
            {
                gauge = new HudView.Gauge(560f, 16f, new Color(0.85f, 0.62f, 0.25f));
                bar.Add(gauge);
            }
            else
            {
                var track = new VisualElement();
                track.style.width = 560f; track.style.height = 10f;
                track.style.backgroundColor = ImagineTheme.Trait;
                plainFill = new VisualElement();
                plainFill.style.height = 10f;
                ImagineTheme.Background(plainFill, ImagineTheme.Gold);
                track.Add(plainFill);
                bar.Add(track);
            }
            percent = ImagineTheme.TextLabel("0 %", 20f, ImagineTheme.OrPale, ImagineTheme.TextMediumFont);
            percent.style.width = 70f;
            percent.style.marginLeft = 28f;
            ImagineTheme.TextShadow(percent, 4f, 0.9f);
            bar.Add(percent);

            // L'astuce, dans l'encadré en creux.
            var tipBox = new VisualElement { pickingMode = PickingMode.Ignore };
            tipBox.style.marginTop = 34f;
            tipBox.style.width = 760f;
            tipBox.style.flexDirection = FlexDirection.Row;
            tipBox.style.alignItems = Align.Center;
            if (UISkin.ApplyBox(tipBox, "inset")) ImagineTheme.Padding(tipBox, 14f, 22f);
            else tipBox.style.backgroundColor = new Color(0f, 0f, 0f, 0.5f);
            column.Add(tipBox);
            var gem = UISkin.Icon("separator_gem", 20f);
            if (gem != null) { gem.style.marginRight = 12f; tipBox.Add(gem); }
            var tip = ImagineTheme.TextLabel("Astuce : " + Tips[UnityEngine.Random.Range(0, Tips.Length)], 20f, ImagineTheme.Encre,
                                             ImagineTheme.TitleItalicFont);
            tip.style.whiteSpace = WhiteSpace.Normal;
            tip.style.flexShrink = 1;
            tipBox.Add(tip);
        }

        public override void OnShow()
        {
            base.OnShow();
            start = Time.realtimeSinceStartup;
            worked = false;
            SetProgress(0f);
            ticker = Root.schedule.Execute(Tick).Every(16);
        }

        public override void OnHide() => ticker?.Pause();

        private void Tick()
        {
            float t = Mathf.Clamp01((Time.realtimeSinceStartup - start) / Duration);
            if (!worked && t >= WorkAt)
            {
                worked = true;
                try { work?.Invoke(); }
                catch (Exception e) { Debug.LogException(e); }
            }
            // Une avance douce (rapide au début, qui ralentit), pleine à la fin.
            SetProgress(1f - (1f - t) * (1f - t));
            if (t >= 1f)
            {
                ticker?.Pause();
                if (UI != null && UI.Top == this) UI.Pop();
            }
        }

        private void SetProgress(float p)
        {
            if (gauge != null) gauge.Set(p, 1f);
            else if (plainFill != null) plainFill.style.width = Length.Percent(p * 100f);
            if (percent != null) percent.text = $"{Mathf.RoundToInt(p * 100f)} %";
        }
    }
}
