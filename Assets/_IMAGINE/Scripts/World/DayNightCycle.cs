using UnityEngine;
using UnityEngine.Rendering;

namespace Imagine
{
    /// <summary>
    /// Cycle jour/nuit (phase 4) : fait tourner le soleil, change la lumière ambiante et le brouillard.
    /// Les autres scripts lisent DayNightCycle.NightFactor (0 = plein jour, 1 = pleine nuit) :
    /// par exemple MonsterAI rend les monstres plus dangereux la nuit.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        public static DayNightCycle Instance { get; private set; }

        [Tooltip("Lumière directionnelle qui joue le rôle du soleil (trouvée automatiquement si vide).")]
        public Light sun;
        [Tooltip("Durée d'une journée complète (24 h de jeu), en minutes réelles.")]
        public float dayLengthMinutes = 12f;
        [Range(0f, 24f)] public float startHour = 8f;
        public float maxSunIntensity = 1.2f;

        [Header("Couleurs")]
        public Color dayAmbient = new Color(0.5f, 0.52f, 0.55f);
        public Color nightAmbient = new Color(0.1f, 0.12f, 0.22f);
        public Color dayFog = new Color(0.72f, 0.77f, 0.82f);
        public Color nightFog = new Color(0.04f, 0.05f, 0.09f);
        public Color sunsetColor = new Color(1f, 0.55f, 0.3f);
        public Color noonColor = new Color(1f, 0.96f, 0.88f);

        public float Hour { get; private set; }
        public int Day { get; private set; } = 1;

        /// <summary>0 = plein jour, 1 = pleine nuit (transition douce au crépuscule).</summary>
        public static float NightFactor => Instance != null ? Instance.nightFactor : 0f;
        public static bool IsNight => NightFactor > 0.5f;

        public string ClockText => $"Jour {Day} — {Mathf.FloorToInt(Hour):00}:{Mathf.FloorToInt(Hour % 1f * 60f):00}";

        private float nightFactor;
        private bool wasNight;

        private void Awake()
        {
            Instance = this;
            Hour = startHour;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (sun == null)
            {
                foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (light.type == LightType.Directional) { sun = light; break; }
            }
            if (sun != null) RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            Apply();
            wasNight = IsNight;
        }

        private void Update()
        {
            Hour += 24f / (dayLengthMinutes * 60f) * Time.deltaTime;
            if (Hour >= 24f)
            {
                Hour -= 24f;
                Day++;
                MessageLog.Add($"Jour {Day}", new Color(1f, 0.9f, 0.6f));
            }
            Apply();

            if (IsNight != wasNight)
            {
                wasNight = IsNight;
                if (IsNight) MessageLog.Add("La nuit tombe... Les monstres deviennent plus agressifs.", MessageLog.Warning);
                else MessageLog.Add("Le soleil se lève.", new Color(1f, 0.9f, 0.6f));
            }
        }

        /// <summary>Utilisé par le chargement de sauvegarde.</summary>
        public void SetTime(int day, float hour)
        {
            Day = Mathf.Max(1, day);
            Hour = Mathf.Repeat(hour, 24f);
            Apply();
            wasNight = IsNight;
        }

        private void Apply()
        {
            // 6 h → soleil à l'horizon (0°), 12 h → au zénith (90°), 18 h → horizon (180°).
            float angle = Hour / 24f * 360f - 90f;
            float elevation = Mathf.Sin(angle * Mathf.Deg2Rad); // -1 (minuit) .. 1 (midi)

            float daylight = Mathf.Clamp01(elevation * 3f + 0.2f);
            nightFactor = Mathf.Clamp01(0.5f - elevation * 4f);

            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(angle, -30f, 0f);
                sun.intensity = maxSunIntensity * daylight;
                sun.color = Color.Lerp(sunsetColor, noonColor, Mathf.Clamp01(elevation * 3f));
            }

            RenderSettings.ambientLight = Color.Lerp(nightAmbient, dayAmbient, daylight);
            RenderSettings.fogColor = Color.Lerp(nightFog, dayFog, daylight);
        }
    }
}
