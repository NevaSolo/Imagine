using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Imagine
{
    /// <summary>
    /// Cycle jour/nuit (phase 4, HDRP) : fait tourner le soleil, allume la lune la nuit et règle
    /// l'exposition de la caméra selon la lumière reçue (unités physiques : lux).
    /// Le ciel (Physically Based Sky) suit automatiquement le soleil.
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
        [Tooltip("Éclairement du soleil à midi, en lux (HDRP).")]
        public float maxSunLux = 100000f;
        [Tooltip("Éclairement de la lune en pleine nuit, en lux (une vraie pleine lune ≈ 0,3 : on triche pour y voir).")]
        public float moonLux = 6f;
        [Tooltip("Exposition minimale (EV100) : plus bas = nuits plus lisibles, plus haut = nuits plus noires.")]
        public float minExposure = 1.5f;
        [Tooltip("Lueur du ciel au crépuscule, en lux : sert à régler l'exposition quand le soleil est à l'horizon.")]
        public float twilightLux = 40f;
        [Tooltip("Décalage d'exposition : négatif = image plus claire.")]
        public float exposureBias = -2.8f;
        [Tooltip("Éclaircissement maximal de la nuit (en EV) pour une vision nocturne parfaite (instinct Feral).")]
        public float nightVisionBoost = 1.5f;

        [Header("Couleurs")]
        public Color moonColor = new Color(0.6f, 0.7f, 1f);
        public Color sunsetColor = new Color(1f, 0.55f, 0.3f);
        public Color noonColor = new Color(1f, 0.96f, 0.88f);

        public float Hour { get; private set; }
        public int Day { get; private set; } = 1;

        /// <summary>0 = plein jour, 1 = pleine nuit (transition douce au crépuscule).</summary>
        public static float NightFactor => Instance != null ? Instance.nightFactor : 0f;
        public static bool IsNight => NightFactor > 0.5f;

        /// <summary>Vision nocturne du joueur local (0 à 1), réglée par PlayerRace : la nuit paraît plus claire.</summary>
        public static float NightVision { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetNightVision() => NightVision = 0f;

        public string ClockText => $"Jour {Day} — {Mathf.FloorToInt(Hour):00}:{Mathf.FloorToInt(Hour % 1f * 60f):00}";

        private float nightFactor;
        private bool wasNight;
        private Light moon;
        private Exposure exposure;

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
            if (sun != null)
            {
                HdrpLighting.Setup(sun, LightType.Directional, LightUnit.Lux, maxSunLux);
                RenderSettings.sun = sun;
            }

            var moonGo = new GameObject("Lune");
            moonGo.transform.SetParent(transform, false);
            moon = HdrpLighting.Setup(moonGo.AddComponent<Light>(), LightType.Directional, LightUnit.Lux, 0f);
            moon.color = moonColor;
            moon.shadows = LightShadows.None;

            HdrpLighting.CreateRuntimeVolume(out exposure, out _).transform.SetParent(transform, false);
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

            float sunLux = maxSunLux * daylight * daylight;
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(angle, -30f, 0f);
                sun.intensity = sunLux;
                sun.color = Color.Lerp(sunsetColor, noonColor, Mathf.Clamp01(elevation * 3f));
                sun.enabled = sunLux > 1f;
            }

            float moonNow = moonLux * nightFactor;
            if (moon != null)
            {
                // La lune est à l'opposé du soleil, mais jamais trop basse (min 40°).
                moon.transform.rotation = Quaternion.Euler(Mathf.Max(40f, angle - 180f), 150f, 0f);
                moon.intensity = moonNow;
                moon.enabled = moonNow > 0.01f;
            }

            // Exposition « physique » : on règle l'œil de la caméra sur la lumière reçue.
            // Près de l'horizon, le ciel absorbe presque tout le soleil : on règle l'œil sur la lumière qui arrive
            // vraiment (sinon l'image devient noire au coucher et au lever), plus la lueur du crépuscule.
            float low = Mathf.Clamp01(elevation * 2f);
            float receivedLux = sunLux * low * low + twilightLux * daylight;
            if (exposure != null)
                exposure.fixedExposure.value = Mathf.Max(minExposure, Mathf.Log(receivedLux + moonNow + 1f, 2f) + exposureBias)
                                               - NightVision * nightFactor * nightVisionBoost
                                               - GameSettings.BrightnessEV; // Options > Graphismes > Luminosité
        }
    }
}
