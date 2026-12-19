using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Imagine.UI
{
    /// <summary>
    /// Outil de mise au point (éditeur et builds de développement) : affiche une maquette EN TRANSPARENCE
    /// par-dessus le jeu, pour caler l'interface dessus (tailles, marges, couleurs).
    ///
    ///   F12        maquette suivante (puis : plus de maquette)
    ///   Maj+F12    opacité 25 % → 50 % → 75 % → 100 %
    ///   Ctrl+F12   recharge les images du skin (UISkin) et la liste des maquettes
    ///
    /// Les maquettes sont lues sur le disque, hors du jeu : <c>docs/maquettes/</c> (à créer, y mettre la maquette d'interface)
    /// puis <c>docs/pdf/images/</c>. PNG ou JPG, idéalement en 1920×1080 (ou le même rapport que la fenêtre de jeu).
    /// </summary>
    public class MockupOverlay : VisualElement
    {
        private static readonly string[] Folders = { "docs/maquettes", "docs/pdf/images" };
        private static readonly float[] Opacities = { 0.25f, 0.5f, 0.75f, 1f };

        private readonly Image image;
        private readonly Label caption;
        private List<string> files;
        private readonly Dictionary<string, Texture2D> loaded = new Dictionary<string, Texture2D>();
        private int index = -1;      // -1 : pas de maquette
        private int opacity = 1;     // 50 %

        public static bool Available => Application.isEditor || Debug.isDebugBuild;

        public MockupOverlay()
        {
            name = "maquette";
            pickingMode = PickingMode.Ignore;
            ImagineTheme.Fill(this);
            style.display = DisplayStyle.None;

            image = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            ImagineTheme.Fill(image);
            Add(image);

            caption = new Label { pickingMode = PickingMode.Ignore };
            caption.style.position = Position.Absolute;
            caption.style.left = 8f;
            caption.style.bottom = 6f;
            caption.style.fontSize = 14f;
            caption.style.color = Color.white;
            caption.style.backgroundColor = new Color(0f, 0f, 0f, 0.65f);
            ImagineTheme.Padding(caption, 3f, 8f);
            Add(caption);
        }

        /// <summary>À appeler à chaque image (lit F12 et ses variantes).</summary>
        public void Tick()
        {
            if (!Available || !Input.GetKeyDown(KeyCode.F12)) return;
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

            if (ctrl)
            {
                UISkin.Reload();
                files = null;
                foreach (var t in loaded.Values) if (t != null) Object.Destroy(t);
                loaded.Clear();
                MessageLog.Add($"Skin d'interface rechargé : {UISkin.Count} image(s). Rouvrir un écran pour le voir.", MessageLog.Good);
                if (index >= 0) Show();
                return;
            }
            if (shift) { opacity = (opacity + 1) % Opacities.Length; if (index < 0) index = 0; }
            else
            {
                Scan();
                index = index + 1 >= files.Count ? -1 : index + 1;
            }
            Show();
        }

        private void Scan()
        {
            if (files != null) return;
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            files = new List<string>();
            foreach (var folder in Folders)
            {
                string dir = Path.Combine(project, folder);
                if (!Directory.Exists(dir)) continue;
                files.AddRange(Directory.GetFiles(dir)
                    .Where(f => f.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase) || f.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase) || f.EndsWith(".jpeg", System.StringComparison.OrdinalIgnoreCase))
                    .OrderBy(f => f));
            }
        }

        private void Show()
        {
            Scan();
            if (index < 0 || files.Count == 0)
            {
                if (files.Count == 0 && index >= 0) MessageLog.Add("Aucune maquette : mets une image dans docs/maquettes/.", MessageLog.Warning);
                index = -1;
                style.display = DisplayStyle.None;
                return;
            }
            index = Mathf.Clamp(index, 0, files.Count - 1);
            string file = files[index];
            if (!loaded.TryGetValue(file, out var tex) || tex == null)
            {
                tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = Path.GetFileName(file) };
                tex.LoadImage(File.ReadAllBytes(file));
                loaded[file] = tex;
            }
            image.image = tex;
            float a = Opacities[opacity];
            image.tintColor = new Color(1f, 1f, 1f, a);
            caption.text = $"Maquette {index + 1}/{files.Count} : {Path.GetFileName(file)} ({tex.width}×{tex.height}) — {Mathf.RoundToInt(a * 100)} %" +
                           "    [F12] suivante  [Maj+F12] opacité  [Ctrl+F12] recharger le skin";
            style.display = DisplayStyle.Flex;
            BringToFront();
        }
    }
}
