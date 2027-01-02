using UnityEngine;

namespace WeatherSystem
{
    [AddComponentMenu("Weather System/Weather Fog Controller")]
    public class WeatherFogController : MonoBehaviour
    {
        [Header("FOG CONFIGURATION")]
        [Tooltip("Enable Unity RenderSettings fog integration.")]
        [SerializeField] private bool controlRenderSettingsFog = true;

        [Tooltip("Fog mode used for distance falloff.")]
        [SerializeField] private FogMode fogMode = FogMode.ExponentialSquared;

        [Tooltip("Normalized fog intensity [0, 1].")]
        [Range(0f, 1f)]
        [SerializeField] private float fogIntensity = 0.02f;

        [Tooltip("Max fog density when intensity reaches 1.0 (for Exponential / Exp2 modes).")]
        [Range(0.001f, 0.2f)]
        [SerializeField] private float maxFogDensity = 0.05f;

        [Tooltip("Current fog color.")]
        [SerializeField] private Color fogColor = new Color(0.75f, 0.82f, 0.90f, 1f);

        [Header("LINEAR FOG DISTANCES (IF LINEAR MODE)")]
        [Tooltip("Fog start distance at intensity 0.")]
        [SerializeField] private float clearStartDistance = 50f;

        [Tooltip("Fog end distance at intensity 0.")]
        [SerializeField] private float clearEndDistance = 2500f;

        [Tooltip("Fog start distance at max intensity 1.")]
        [SerializeField] private float denseStartDistance = 5f;

        [Tooltip("Fog end distance at max intensity 1.")]
        [SerializeField] private float denseEndDistance = 150f;

        // Cached shader property IDs
        private static readonly int GlobalFogDensityProp = Shader.PropertyToID("_GlobalFogDensity");
        private static readonly int GlobalFogColorProp = Shader.PropertyToID("_GlobalFogColor");
        private static readonly int GlobalFogIntensityProp = Shader.PropertyToID("_GlobalFogIntensity");

        // Stored initial settings to prevent permanent scene corruption
        private bool originalFogEnabled;
        private FogMode originalFogMode;
        private Color originalFogColor;
        private float originalFogDensity;
        private float originalStartDist;
        private float originalEndDist;

        // Targets for smooth transition
        private float targetFogIntensity;
        private Color targetFogColor;

        // Quality multiplier
        private float qualityMultiplier = 1f;

        public float FogIntensity => fogIntensity;
        public Color FogColor => fogColor;

        private void Awake()
        {
            // Store original scene settings
            originalFogEnabled = RenderSettings.fog;
            originalFogMode = RenderSettings.fogMode;
            originalFogColor = RenderSettings.fogColor;
            originalFogDensity = RenderSettings.fogDensity;
            originalStartDist = RenderSettings.fogStartDistance;
            originalEndDist = RenderSettings.fogEndDistance;

            targetFogIntensity = fogIntensity;
            targetFogColor = fogColor;
        }

        private void Start()
        {
            ApplyFogSettings();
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
            if (!controlRenderSettingsFog) return;

            RenderSettings.fog = originalFogEnabled;
            RenderSettings.fogMode = originalFogMode;
            RenderSettings.fogColor = originalFogColor;
            RenderSettings.fogDensity = originalFogDensity;
            RenderSettings.fogStartDistance = originalStartDist;
            RenderSettings.fogEndDistance = originalEndDist;
        }

        public void SetFogIntensity(float intensity)
        {
            fogIntensity = Mathf.Clamp01(intensity);
            targetFogIntensity = fogIntensity;
            ApplyFogSettings();
        }

        public void SetDirectFogDensity(float density)
        {
            controlRenderSettingsFog = true;
            RenderSettings.fog = density > 0.000001f;
            RenderSettings.fogDensity = density;
            fogIntensity = (maxFogDensity > 0.0001f) ? (density / maxFogDensity) : density;
            targetFogIntensity = fogIntensity;
            Shader.SetGlobalFloat(GlobalFogDensityProp, density);
        }

        public void SetFogColor(Color color)
        {
            fogColor = color;
            targetFogColor = color;
            ApplyFogSettings();
        }

        public void SetTarget(float intensity, Color color)
        {
            targetFogIntensity = Mathf.Clamp01(intensity);
            targetFogColor = color;
        }

        public void InterpolateTowardsTarget(float t)
        {
            fogIntensity = Mathf.Lerp(fogIntensity, targetFogIntensity, t);
            fogColor = Color.Lerp(fogColor, targetFogColor, t);
            ApplyFogSettings();
        }

        public void SetQuality(WeatherQuality quality)
        {
            switch (quality)
            {
                case WeatherQuality.Low:
                    qualityMultiplier = 0.6f;
                    break;
                case WeatherQuality.Medium:
                    qualityMultiplier = 0.85f;
                    break;
                case WeatherQuality.High:
                default:
                    qualityMultiplier = 1.0f;
                    break;
            }
            ApplyFogSettings();
        }

        public void ApplyPresetInstant(WeatherPreset preset)
        {
            fogIntensity = preset.fogIntensity;
            targetFogIntensity = preset.fogIntensity;
            fogColor = preset.fogColor;
            targetFogColor = preset.fogColor;
            ApplyFogSettings();
        }

        private void ApplyFogSettings()
        {
            float effectiveIntensity = fogIntensity * qualityMultiplier;

            if (controlRenderSettingsFog)
            {
                RenderSettings.fog = effectiveIntensity > 0.000001f;
                RenderSettings.fogMode = fogMode;
                RenderSettings.fogColor = fogColor;

                if (fogMode == FogMode.Linear)
                {
                    RenderSettings.fogStartDistance = Mathf.Lerp(clearStartDistance, denseStartDistance, effectiveIntensity);
                    RenderSettings.fogEndDistance = Mathf.Lerp(clearEndDistance, denseEndDistance, effectiveIntensity);
                }
                else
                {
                    RenderSettings.fogDensity = effectiveIntensity * maxFogDensity;
                }
            }

            // Sync global shader properties for custom shaders & shader graphs
            Shader.SetGlobalFloat(GlobalFogDensityProp, effectiveIntensity * maxFogDensity);
            Shader.SetGlobalColor(GlobalFogColorProp, fogColor);
            Shader.SetGlobalFloat(GlobalFogIntensityProp, effectiveIntensity);
        }
    }
}
