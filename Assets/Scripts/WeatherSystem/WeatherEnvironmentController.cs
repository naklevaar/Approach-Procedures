using System.Collections;
using UnityEngine;

namespace WeatherSystem
{
    [AddComponentMenu("Weather System/Weather Environment Controller")]
    public class WeatherEnvironmentController : MonoBehaviour
    {
        [Header("DIRECTIONAL LIGHT (SUN / MOON)")]
        [Tooltip("The main scene directional light representing the sun or moon.")]
        [SerializeField] private Light sunLight;
        [Tooltip("Keep the scene's Directional Light intensity untouched at runtime instead of overriding it from weather presets")]
        [SerializeField] private bool preserveSceneSunIntensity = true;

        [Tooltip("Target sun intensity.")]
        [Range(0f, 3f)]
        [SerializeField] private float sunIntensity = 2.0f;

        [Tooltip("Target sun light color.")]
        [SerializeField] private Color sunColor = new Color(1f, 0.96f, 0.88f, 1f);

        [Tooltip("Sun rotation in Euler angles (Pitch, Yaw, Roll).")]
        [SerializeField] private Vector3 sunEulerAngles = new Vector3(50f, -30f, 0f);

        [Tooltip("Adjust sun shadow strength based on cloudiness/rain.")]
        [SerializeField] private bool modulateShadowStrength = true;

        [Header("AMBIENT LIGHTING")]
        [Tooltip("Ambient light intensity multiplier.")]
        [Range(0f, 2f)]
        [SerializeField] private float ambientIntensity = 1f;

        [Tooltip("Ambient sky/indirect color.")]
        [SerializeField] private Color ambientColor = new Color(0.6f, 0.7f, 0.85f, 1f);

        [Header("SKYBOX SETTINGS")]
        [Tooltip("Active skybox material.")]
        [SerializeField] private Material defaultSkyboxMaterial;

        [Tooltip("Skybox tint color.")]
        [SerializeField] private Color skyboxTint = Color.white;

        [Tooltip("Skybox exposure multiplier.")]
        [Range(0f, 2f)]
        [SerializeField] private float skyboxExposure = 1f;

        [Header("LIGHTNING FLASH EFFECT")]
        [Tooltip("Lightning flash peak intensity multiplier over base sun intensity.")]
        [Range(1.5f, 5f)]
        [SerializeField] private float lightningFlashMultiplier = 3.5f;

        // Cached property IDs
        private static readonly int SkyTintProp = Shader.PropertyToID("_SkyTint");
        private static readonly int TintProp = Shader.PropertyToID("_Tint");
        private static readonly int ExposureProp = Shader.PropertyToID("_Exposure");

        // Stored initial settings to prevent scene settings pollution
        private Color originalSunColor;
        private float originalSunIntensity;
        private Quaternion originalSunRotation;
        private float originalSunShadowStrength;
        private float originalAmbientIntensity;
        private Color originalAmbientSkyColor;
        private Material originalSkybox;

        // Transition targets
        private float targetSunIntensity;
        private Color targetSunColor;
        private Vector3 targetSunEulerAngles;
        private float targetAmbientIntensity;
        private Color targetAmbientColor;
        private Color targetSkyboxTint;
        private float targetSkyboxExposure;
        private Material targetSkyboxMaterial;

        private Coroutine lightningCoroutine;
        private bool isLightningActive = false;

        public Light SunLight => sunLight;
        public float SunIntensity => sunIntensity;
        public Color SunColor => sunColor;

        private void Awake()
        {
            if (sunLight == null)
            {
                // Auto-detect scene directional light
                Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i].type == LightType.Directional)
                    {
                        sunLight = lights[i];
                        break;
                    }
                }
            }

            // Cache original settings
            if (sunLight != null)
            {
                originalSunColor = sunLight.color;
                originalSunIntensity = sunLight.intensity;
                originalSunRotation = sunLight.transform.rotation;
                originalSunShadowStrength = sunLight.shadowStrength;
            }

            originalAmbientIntensity = RenderSettings.ambientIntensity;
            originalAmbientSkyColor = RenderSettings.ambientSkyColor;
            originalSkybox = RenderSettings.skybox;

            if (defaultSkyboxMaterial == null && RenderSettings.skybox != null)
            {
                defaultSkyboxMaterial = RenderSettings.skybox;
            }

            sunIntensity = 2.0f;
            targetSunIntensity = 2.0f;
            if (sunLight != null) sunLight.intensity = 2.0f;
            targetSunColor = sunColor;
            targetSunEulerAngles = sunEulerAngles;
            targetAmbientIntensity = ambientIntensity;
            targetAmbientColor = ambientColor;
            targetSkyboxTint = skyboxTint;
            targetSkyboxExposure = skyboxExposure;
            targetSkyboxMaterial = defaultSkyboxMaterial;
        }

        private void Start()
        {
            ApplyEnvironment();
        }

        private void OnDisable()
        {
            RestoreOriginalSettings();
        }

        private void OnDestroy()
        {
            RestoreOriginalSettings();
        }

        public void RestoreOriginalSettings()
        {
            if (sunLight != null)
            {
                sunLight.color = originalSunColor;
                sunLight.intensity = originalSunIntensity;
                sunLight.transform.rotation = originalSunRotation;
                sunLight.shadowStrength = originalSunShadowStrength;
            }

            RenderSettings.ambientIntensity = originalAmbientIntensity;
            RenderSettings.ambientSkyColor = originalAmbientSkyColor;

            if (originalSkybox != null)
            {
                RenderSettings.skybox = originalSkybox;
            }
        }

        public void SetSunIntensity(float intensity)
        {
            sunIntensity = 2.0f;
            targetSunIntensity = 2.0f;
            if (!isLightningActive && sunLight != null) sunLight.intensity = 2.0f;
        }

        public void SetTarget(WeatherPreset preset)
        {
            targetSunIntensity = 2.0f;
            targetSunColor = preset.sunColor;
            targetSunEulerAngles = preset.sunEulerAngles;
            targetAmbientIntensity = preset.ambientIntensity;
            targetAmbientColor = preset.ambientColor;
            targetSkyboxTint = preset.skyboxTint;
            targetSkyboxExposure = preset.skyboxExposure;

            if (preset.skyboxMaterial != null)
            {
                targetSkyboxMaterial = preset.skyboxMaterial;
            }
            else if (defaultSkyboxMaterial != null)
            {
                targetSkyboxMaterial = defaultSkyboxMaterial;
            }
        }

        public void InterpolateTowardsTarget(float t)
        {
            sunIntensity = 2.0f;
            sunColor = Color.Lerp(sunColor, targetSunColor, t);
            sunEulerAngles = Vector3.Lerp(sunEulerAngles, targetSunEulerAngles, t);
            ambientIntensity = Mathf.Lerp(ambientIntensity, targetAmbientIntensity, t);
            ambientColor = Color.Lerp(ambientColor, targetAmbientColor, t);
            skyboxTint = Color.Lerp(skyboxTint, targetSkyboxTint, t);
            skyboxExposure = Mathf.Lerp(skyboxExposure, targetSkyboxExposure, t);

            if (targetSkyboxMaterial != null && RenderSettings.skybox != targetSkyboxMaterial)
            {
                RenderSettings.skybox = targetSkyboxMaterial;
            }

            ApplyEnvironment();
        }

        public void ApplyPresetInstant(WeatherPreset preset)
        {
            sunIntensity = 2.0f;
            targetSunIntensity = 2.0f;

            sunColor = preset.sunColor;
            targetSunColor = preset.sunColor;

            sunEulerAngles = preset.sunEulerAngles;
            targetSunEulerAngles = preset.sunEulerAngles;

            ambientIntensity = preset.ambientIntensity;
            targetAmbientIntensity = preset.ambientIntensity;

            ambientColor = preset.ambientColor;
            targetAmbientColor = preset.ambientColor;

            skyboxTint = preset.skyboxTint;
            targetSkyboxTint = preset.skyboxTint;

            skyboxExposure = preset.skyboxExposure;
            targetSkyboxExposure = preset.skyboxExposure;

            if (preset.skyboxMaterial != null)
            {
                RenderSettings.skybox = preset.skyboxMaterial;
                targetSkyboxMaterial = preset.skyboxMaterial;
            }
            else if (defaultSkyboxMaterial != null)
            {
                RenderSettings.skybox = defaultSkyboxMaterial;
                targetSkyboxMaterial = defaultSkyboxMaterial;
            }

            ApplyEnvironment();
        }

        public void SetSunColor(Color color)
        {
            sunColor = color;
            targetSunColor = color;
            ApplyEnvironment();
        }

        public void SetSunEulerAngles(Vector3 angles)
        {
            sunEulerAngles = angles;
            targetSunEulerAngles = angles;
            ApplyEnvironment();
        }

        public void SetAmbientIntensity(float intensity)
        {
            ambientIntensity = Mathf.Max(0f, intensity);
            targetAmbientIntensity = ambientIntensity;
            ApplyEnvironment();
        }

        public void SetAmbientColor(Color color)
        {
            ambientColor = color;
            targetAmbientColor = color;
            ApplyEnvironment();
        }

        public void SetSkyboxExposure(float exposure)
        {
            skyboxExposure = Mathf.Max(0f, exposure);
            targetSkyboxExposure = skyboxExposure;
            ApplyEnvironment();
        }

        public void SetSkyboxTint(Color tint)
        {
            skyboxTint = tint;
            targetSkyboxTint = tint;
            ApplyEnvironment();
        }

        public void SetSkyboxMaterial(Material mat)
        {
            if (mat != null)
            {
                targetSkyboxMaterial = mat;
                RenderSettings.skybox = mat;
                DynamicGI.UpdateEnvironment();
            }
        }

        public Vector3 SunEulerAngles => sunEulerAngles;
        public float AmbientIntensity => ambientIntensity;
        public Color AmbientColor => ambientColor;
        public float SkyboxExposure => skyboxExposure;
        public Color SkyboxTint => skyboxTint;

        public void TriggerLightningFlash(float duration = 0.15f)
        {
            if (lightningCoroutine != null)
            {
                StopCoroutine(lightningCoroutine);
            }
            lightningCoroutine = StartCoroutine(LightningRoutine(duration));
        }

        private IEnumerator LightningRoutine(float duration)
        {
            if (sunLight == null) yield break;

            isLightningActive = true;
            Color originalColor = sunLight.color;
            float baseIntensity = sunIntensity;

            // Flash 1 (sharp burst)
            sunLight.color = new Color(0.9f, 0.95f, 1f);
            sunLight.intensity = baseIntensity * lightningFlashMultiplier;
            yield return new WaitForSeconds(duration * 0.4f);

            // Dip
            sunLight.intensity = baseIntensity * 1.5f;
            yield return new WaitForSeconds(duration * 0.2f);

            // Flash 2 (secondary pulse)
            sunLight.intensity = baseIntensity * (lightningFlashMultiplier * 0.8f);
            yield return new WaitForSeconds(duration * 0.4f);

            // Restore
            sunLight.color = sunColor;
            sunLight.intensity = 2.0f;
            isLightningActive = false;
            lightningCoroutine = null;
        }

        private void ApplyEnvironment()
        {
            if (sunLight != null)
            {
                if (!isLightningActive)
                {
                    sunLight.intensity = 2.0f;
                    sunLight.color = sunColor;
                }

                sunLight.transform.rotation = Quaternion.Euler(sunEulerAngles);

                if (modulateShadowStrength)
                {
                    // Shadows soften under low sun intensity / overcast
                    sunLight.shadowStrength = Mathf.Clamp(sunIntensity / 1.2f, 0.15f, 1.0f);
                }
            }

            RenderSettings.ambientIntensity = ambientIntensity;
            RenderSettings.ambientSkyColor = ambientColor;

            // Skybox material property synchronization
            Material currentSkybox = RenderSettings.skybox;
            if (currentSkybox != null)
            {
                if (currentSkybox.HasProperty(SkyTintProp))
                {
                    currentSkybox.SetColor(SkyTintProp, skyboxTint);
                }
                else if (currentSkybox.HasProperty(TintProp))
                {
                    currentSkybox.SetColor(TintProp, skyboxTint);
                }

                if (currentSkybox.HasProperty(ExposureProp))
                {
                    currentSkybox.SetFloat(ExposureProp, skyboxExposure);
                }
            }
        }
    }
}
