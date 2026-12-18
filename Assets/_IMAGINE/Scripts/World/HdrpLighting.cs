using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Imagine
{
    /// <summary>
    /// Petits outils pour l'éclairage HDRP. HDRP utilise des unités physiques :
    /// soleil en lux (≈ 100 000 à midi), lampes en lumens (une ampoule ≈ 800 lm).
    /// </summary>
    public static class HdrpLighting
    {
        private static MotionBlur motionBlur;

        /// <summary>Active ou coupe le flou de mouvement (Options > Graphismes).</summary>
        public static void SetMotionBlur(bool on)
        {
            if (motionBlur != null) motionBlur.intensity.value = on ? 0.35f : 0f;
        }

        /// <summary>Crée (ou complète) une lumière HDRP et règle son intensité dans l'unité donnée.</summary>
        public static Light Setup(Light light, LightType type, LightUnit unit, float intensity)
        {
            light.type = type;
            if (!light.TryGetComponent(out HDAdditionalLightData _))
                light.gameObject.AddComponent<HDAdditionalLightData>();
            light.lightUnit = unit;
            light.intensity = intensity;
            return light;
        }

        /// <summary>Lampe ponctuelle (feu de camp, lueur d'objet), intensité en lumens.</summary>
        public static Light AddPointLight(GameObject go, Color color, float range, float lumens)
        {
            var light = Setup(go.AddComponent<Light>(), LightType.Point, LightUnit.Lumen, lumens);
            light.color = color;
            light.range = range;
            return light;
        }

        /// <summary>
        /// Volume global créé au lancement : exposition pilotée par le cycle jour/nuit et brouillard.
        /// Le ciel (Physically Based Sky) vient du profil HDRP par défaut du projet.
        /// </summary>
        public static Volume CreateRuntimeVolume(out Exposure exposure, out Fog fog)
        {
            var go = new GameObject("Ambiance HDRP (runtime)");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "ImagineRuntimeProfile";
            volume.sharedProfile = profile;

            // Ciel physique : sa couleur et la lumière ambiante suivent le soleil (bleu le jour, noir la nuit).
            var environment = profile.Add<VisualEnvironment>(true);
            environment.skyType.value = (int)SkyType.PhysicallyBased;
            environment.skyAmbientMode.value = SkyAmbientMode.Dynamic;
            profile.Add<PhysicallyBasedSky>(false);

            exposure = profile.Add<Exposure>(true);
            exposure.mode.value = ExposureMode.Fixed;
            exposure.fixedExposure.value = 14f;

            // Flou de mouvement : coupé par défaut (il brouille le personnage quand la caméra tourne autour de lui).
            motionBlur = profile.Add<MotionBlur>(true);
            motionBlur.intensity.value = GameSettings.MotionBlur ? 0.35f : 0f;

            fog = profile.Add<Fog>(true);
            fog.enabled.value = true;
            fog.meanFreePath.value = 220f;
            fog.baseHeight.value = 0f;
            fog.maximumHeight.value = 80f;
            fog.enableVolumetricFog.value = false;
            return volume;
        }
    }
}
