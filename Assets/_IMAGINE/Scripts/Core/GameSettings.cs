using UnityEngine;

namespace Imagine
{
    /// <summary>
    /// Les réglages du joueur (écran Options), gardés sur le PC (PlayerPrefs) et appliqués au lancement.
    ///
    ///   Graphismes : qualité, résolution et mode d'affichage (appliqués avec « Appliquer »), VSync, flou de mouvement, luminosité.
    ///   Audio      : volume général (les musiques et effets viendront avec les sons du jeu).
    ///   Gameplay   : sensibilité de la souris, axe vertical inversé, champ de vision, pensées des PNJ, sauvegarde automatique.
    ///
    /// Les autres scripts LISENT ces valeurs (DayNightCycle pour la luminosité, PlayerCamera pour la souris...).
    /// </summary>
    public static class GameSettings
    {
        // ------------------------------------------------------------------ Valeurs par défaut

        public const float DefaultBrightness = 0.5f;
        public const float DefaultVolume = 0.8f;
        public const float DefaultSensitivity = 3f;
        public const float DefaultFov = 60f;
        public const int DefaultAutosaveIndex = 2;

        /// <summary>Intervalles de sauvegarde automatique proposés (secondes, 0 = jamais).</summary>
        public static readonly float[] AutosaveSeconds = { 0f, 60f, 120f, 300f };
        public static readonly string[] AutosaveNames = { "Désactivée", "Toutes les minutes", "Toutes les 2 minutes", "Toutes les 5 minutes" };

        // ------------------------------------------------------------------ Réglages

        public static bool VSync
        {
            get => PlayerPrefs.GetInt("imagine.vsync", 1) == 1;
            set { PlayerPrefs.SetInt("imagine.vsync", value ? 1 : 0); QualitySettings.vSyncCount = value ? 1 : 0; }
        }

        public static bool MotionBlur
        {
            get => PlayerPrefs.GetInt("imagine.motionblur", 0) == 1; // coupé par défaut : il brouille le personnage
            set { PlayerPrefs.SetInt("imagine.motionblur", value ? 1 : 0); HdrpLighting.SetMotionBlur(value); }
        }

        /// <summary>Luminosité (0 à 1, 0,5 = normale). Lue par DayNightCycle.</summary>
        public static float Brightness
        {
            get => PlayerPrefs.GetFloat("imagine.brightness", DefaultBrightness);
            set => PlayerPrefs.SetFloat("imagine.brightness", Mathf.Clamp01(value));
        }

        /// <summary>Correction d'exposition (en EV) qui découle de la luminosité : plus lumineux = exposition plus basse.</summary>
        public static float BrightnessEV => (Brightness - 0.5f) * 3f;

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat("imagine.volume", DefaultVolume);
            set { PlayerPrefs.SetFloat("imagine.volume", Mathf.Clamp01(value)); AudioListener.volume = Mathf.Clamp01(value); }
        }

        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat("imagine.sensitivity", DefaultSensitivity);
            set { PlayerPrefs.SetFloat("imagine.sensitivity", value); ApplyCamera(); }
        }

        public static bool InvertY
        {
            get => PlayerPrefs.GetInt("imagine.inverty", 0) == 1;
            set { PlayerPrefs.SetInt("imagine.inverty", value ? 1 : 0); ApplyCamera(); }
        }

        public static float FieldOfView
        {
            get => PlayerPrefs.GetFloat("imagine.fov", DefaultFov);
            set { PlayerPrefs.SetFloat("imagine.fov", value); ApplyCamera(); }
        }

        public static bool ShowNpcThoughts
        {
            get => NPCAgent.DebugThoughts;
            set => NPCAgent.DebugThoughts = value;
        }

        public static int AutosaveIndex
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("imagine.autosave", DefaultAutosaveIndex), 0, AutosaveSeconds.Length - 1);
            set { PlayerPrefs.SetInt("imagine.autosave", value); ApplySave(); }
        }

        public static int QualityLevel
        {
            get => QualitySettings.GetQualityLevel();
            set { QualitySettings.SetQualityLevel(Mathf.Clamp(value, 0, QualitySettings.names.Length - 1), true); VSync = VSync; }
        }

        // ------------------------------------------------------------------ Affichage (appliqué avec « Appliquer »)

        public static readonly FullScreenMode[] DisplayModes = { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };
        public static readonly string[] DisplayModeNames = { "Plein écran", "Fenêtre sans bordure", "Fenêtré" };

        public static void ApplyDisplay(int width, int height, FullScreenMode mode)
        {
            Screen.SetResolution(width, height, mode);
        }

        /// <summary>Les noms de qualité d'Unity, en français quand on les connaît.</summary>
        public static string QualityName(string unityName)
        {
            switch (unityName)
            {
                case "Very Low": return "Très basse";
                case "Low": return "Basse";
                case "Medium": return "Moyenne";
                case "High": return "Élevée";
                case "Very High": return "Très élevée";
                case "Ultra": return "Ultra";
                case "High Fidelity": return "Haute fidélité";
                case "Balanced": return "Équilibrée";
                case "Performant": return "Performance";
                default: return unityName;
            }
        }

        // ------------------------------------------------------------------ Application

        /// <summary>Remet tous les réglages par défaut (sauf la résolution).</summary>
        public static void ResetToDefaults()
        {
            VSync = true;
            MotionBlur = false;
            Brightness = DefaultBrightness;
            MasterVolume = DefaultVolume;
            MouseSensitivity = DefaultSensitivity;
            InvertY = false;
            FieldOfView = DefaultFov;
            ShowNpcThoughts = false;
            AutosaveIndex = DefaultAutosaveIndex;
            PlayerPrefs.Save();
        }

        /// <summary>Appliqué au lancement, une fois la scène construite.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void ApplyAll()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            AudioListener.volume = MasterVolume;
            HdrpLighting.SetMotionBlur(MotionBlur);
            ApplyCamera();
            ApplySave();
        }

        private static void ApplyCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            cam.fieldOfView = FieldOfView;
            var follow = cam.GetComponent<PlayerCamera>();
            if (follow != null)
            {
                follow.sensitivity = MouseSensitivity;
                follow.invertY = InvertY;
            }
        }

        private static void ApplySave()
        {
            var save = Object.FindFirstObjectByType<SaveSystem>();
            if (save != null) save.autosaveInterval = AutosaveSeconds[AutosaveIndex];
        }
    }
}
