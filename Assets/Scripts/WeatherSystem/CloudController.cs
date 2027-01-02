// Dynamic Cloud Coverage and Density Controller
using UnityEngine;
using DG.Tweening;

namespace WeatherSystem
{
    [AddComponentMenu("Weather System/Cloud Controller")]
    [ExecuteAlways]
    public class CloudController : MonoBehaviour
    {
        [Header("CLOUD PARAMETERS")]
        [Tooltip("Normalized cloud coverage (0 = Clear, 0.25 = Few, 0.50 = Partly Cloudy, 0.75 = Mostly Cloudy, 1.0 = Overcast).")]
        [Range(0f, 1f)]
        [SerializeField] private float cloudCoverage = 0.2f;

        [Tooltip("Normalized cloud density/thickness (0 = Thin/wispy, 1.0 = Heavy dense).")]
        [Range(0f, 1f)]
        [SerializeField] private float cloudDensity = 0.3f;

        [Tooltip("Cloud movement speed across the sky.")]
        [Range(0f, 5f)]
        [SerializeField] private float cloudSpeed = 1f;

        [Tooltip("Master speed multiplier for visible cloud motion across the sky.")]
        [Range(0.1f, 10f)]
        [SerializeField] private float movementSpeedMultiplier = 2.0f;

        [Tooltip("Cloud tint color.")]
        [SerializeField] private Color cloudColor = Color.white;

        [Header("ATMOSPHERIC SKY DOME GRADIENT")]
        [Tooltip("Zenith sky color overhead.")]
        [SerializeField] private Color skyZenithColor = new Color(0.12f, 0.38f, 0.72f, 1f);

        [Tooltip("Horizon sky color where sky meets ground/terrain.")]
        [SerializeField] private Color skyHorizonColor = new Color(0.65f, 0.82f, 0.96f, 1f);

        [Tooltip("Ground atmosphere color below the horizon line (eliminates black void).")]
        [SerializeField] private Color skyGroundColor = new Color(0.22f, 0.28f, 0.25f, 1f);

        [Tooltip("Master exposure multiplier for the sky and clouds.")]
        [Range(0f, 3f)]
        [SerializeField] private float skyExposure = 1.0f;

        [Header("SPACE TRANSITION")]
        [Tooltip("Space transition weight (0 = Full atmosphere, 1 = Deep starry space).")]
        [Range(0f, 1f)]
        [SerializeField] private float spaceTransition = 0f;

        [Header("WIND COUPLING")]
        [Tooltip("Follow the wind direction from WeatherWindController.")]
        [SerializeField] private bool followWindDirection = true;

        [Tooltip("Wind controller reference to query direction and speed.")]
        [SerializeField] private WeatherWindController windController;

        [Header("CLOUD RENDERING TARGETS (OPTIONAL)")]
        [Tooltip("Optional cloud layer MeshRenderer / Billboard.")]
        [SerializeField] private Renderer cloudRenderer;

        [Tooltip("Material controlling the skybox or procedural clouds.")]
        [SerializeField] private Material cloudMaterial;

        [Header("CLOUD SPHERE DOME POSITIONING")]
        [Tooltip("Anchor cloud sphere dome centered over the active camera (infinite sky).")]
        [SerializeField] private bool followCamera = true;

        [Tooltip("Vertical altitude offset of the sphere dome relative to camera.")]
        [SerializeField] private float cloudAltitudeOffset = 0f;

        // Cached shader property IDs
        private static readonly int CloudCoverageProp = Shader.PropertyToID("_CloudCoverage");
        private static readonly int CloudDensityProp = Shader.PropertyToID("_CloudDensity");
        private static readonly int CloudSpeedProp = Shader.PropertyToID("_CloudSpeed");
        private static readonly int CloudOffsetProp = Shader.PropertyToID("_CloudOffset");
        private static readonly int CloudColorProp = Shader.PropertyToID("_CloudColor");
        private static readonly int CloudDirectionProp = Shader.PropertyToID("_CloudDirection");

        private static readonly int SkyZenithColorProp = Shader.PropertyToID("_SkyZenithColor");
        private static readonly int SkyHorizonColorProp = Shader.PropertyToID("_SkyHorizonColor");
        private static readonly int SkyGroundColorProp = Shader.PropertyToID("_SkyGroundColor");
        private static readonly int SkyExposureProp = Shader.PropertyToID("_SkyExposure");
        private static readonly int SpaceTransitionProp = Shader.PropertyToID("_SpaceTransition");

        // Runtime state
        private Vector2 cloudOffset = Vector2.zero;
        private Vector2 cloudDirection = new Vector2(1f, 0.5f).normalized;
        private MaterialPropertyBlock propBlock;
        private Tween spaceTween;

        // Transition targets
        private float startCloudCoverage = 0.2f;
        private float startCloudDensity = 0.3f;
        private float startCloudSpeed = 1f;
        private Color startCloudColor = Color.white;

        private Color startSkyZenithColor = new Color(0.12f, 0.38f, 0.72f, 1f);
        private Color startSkyHorizonColor = new Color(0.65f, 0.82f, 0.96f, 1f);
        private Color startSkyGroundColor = new Color(0.22f, 0.28f, 0.25f, 1f);
        private float startSkyExposure = 1.0f;

        private float targetCloudCoverage = 0.2f;
        private float targetCloudDensity = 0.3f;
        private float targetCloudSpeed = 1f;
        private Color targetCloudColor = Color.white;

        private Color targetSkyZenithColor = new Color(0.12f, 0.38f, 0.72f, 1f);
        private Color targetSkyHorizonColor = new Color(0.65f, 0.82f, 0.96f, 1f);
        private Color targetSkyGroundColor = new Color(0.22f, 0.28f, 0.25f, 1f);
        private float targetSkyExposure = 1.0f;

        private float qualityMultiplier = 1f;

        public float CloudCoverage => cloudCoverage;
        public float CloudDensity => cloudDensity;
        public float CloudSpeed => cloudSpeed;
        public float MovementSpeedMultiplier { get => movementSpeedMultiplier; set => movementSpeedMultiplier = Mathf.Max(0.1f, value); }
        public Color CloudColor => cloudColor;
        public Color SkyZenithColor => skyZenithColor;
        public Color SkyHorizonColor => skyHorizonColor;
        public Color SkyGroundColor => skyGroundColor;
        public float SkyExposure => skyExposure;
        public float SpaceTransition => spaceTransition;
        public Renderer CloudRenderer => cloudRenderer;
        public Material CloudMaterial => cloudMaterial;

        private void Awake()
        {
            if (windController == null)
            {
                windController = GetComponentInParent<WeatherWindController>();
                if (windController == null)
                {
                    windController = FindFirstObjectByType<WeatherWindController>();
                }
            }

            if (cloudRenderer == null)
            {
                GameObject domeObj = GameObject.Find("CloudDome");
                if (domeObj != null)
                {
                    cloudRenderer = domeObj.GetComponent<Renderer>();
                }
            }

            if (cloudRenderer != null && cloudMaterial == null)
            {
                cloudMaterial = cloudRenderer.sharedMaterial;
            }

            startCloudCoverage = cloudCoverage;
            startCloudDensity = cloudDensity;
            startCloudSpeed = cloudSpeed;
            startCloudColor = cloudColor;

            targetCloudCoverage = cloudCoverage;
            targetCloudDensity = cloudDensity;
            targetCloudSpeed = cloudSpeed;
            targetCloudColor = cloudColor;

            startSkyZenithColor = skyZenithColor;
            startSkyHorizonColor = skyHorizonColor;
            startSkyGroundColor = skyGroundColor;
            startSkyExposure = skyExposure;

            targetSkyZenithColor = skyZenithColor;
            targetSkyHorizonColor = skyHorizonColor;
            targetSkyGroundColor = skyGroundColor;
            targetSkyExposure = skyExposure;
        }

        private void Update()
        {
            // Position cloud sphere dome directly centered on active camera for an infinite sky
            if (followCamera && cloudRenderer != null)
            {
                Camera cam = (Camera.main != null && Camera.main.isActiveAndEnabled) ? Camera.main : null;
                if (cam == null)
                {
                    foreach (var c in Camera.allCameras)
                    {
                        if (c != null && c.isActiveAndEnabled) { cam = c; break; }
                    }
                }
                if (cam != null)
                {
                    Vector3 camPos = cam.transform.position;
                    cloudRenderer.transform.position = new Vector3(camPos.x, camPos.y + cloudAltitudeOffset, camPos.z);
                }
            }

            // Determine cloud direction from wind or default
            if (followWindDirection && windController != null)
            {
                Vector3 windVec = windController.WindDirectionVector;
                cloudDirection = new Vector2(windVec.x, windVec.z).normalized;
            }

            // Dynamic cloud movement coupled to active climate and wind gusts
            float climateWindMultiplier = 1f;
            if (windController != null)
            {
                // Wind gusts and storm wind strength dynamically accelerate cloud velocity
                climateWindMultiplier += windController.WindStrength * 1.5f;
            }

            // Delta time: handles both Play Mode and live Edit Mode (Scene view preview)
            float dt = Application.isPlaying ? Time.deltaTime : 0.016f;

            // Animate UV offset smoothly without GC
            float effectiveSpeed = cloudSpeed * climateWindMultiplier * movementSpeedMultiplier * qualityMultiplier;
            cloudOffset += cloudDirection * (effectiveSpeed * 0.06f * dt);

            // Wrap UV offset within [0, 1000] range to prevent floating point precision degradation
            if (cloudOffset.x > 1000f) cloudOffset.x -= 1000f;
            if (cloudOffset.y > 1000f) cloudOffset.y -= 1000f;
            if (cloudOffset.x < -1000f) cloudOffset.x += 1000f;
            if (cloudOffset.y < -1000f) cloudOffset.y += 1000f;

            // 1. Sync via MaterialPropertyBlock (highest performance, zero GC, instant mesh update)
            if (cloudRenderer != null)
            {
                if (propBlock == null) propBlock = new MaterialPropertyBlock();
                cloudRenderer.GetPropertyBlock(propBlock);
                propBlock.SetFloat(CloudCoverageProp, cloudCoverage);
                propBlock.SetFloat(CloudDensityProp, cloudDensity);
                propBlock.SetVector(CloudOffsetProp, new Vector4(cloudOffset.x, cloudOffset.y, 0f, 0f));
                propBlock.SetColor(CloudColorProp, cloudColor);

                // Sync Atmospheric Sky Dome properties
                propBlock.SetColor(SkyZenithColorProp, skyZenithColor);
                propBlock.SetColor(SkyHorizonColorProp, skyHorizonColor);
                propBlock.SetColor(SkyGroundColorProp, skyGroundColor);
                propBlock.SetFloat(SkyExposureProp, skyExposure);
                propBlock.SetFloat(SpaceTransitionProp, spaceTransition);

                cloudRenderer.SetPropertyBlock(propBlock);
            }

            // 2. Sync global shader properties for custom sky/cloud shaders
            Shader.SetGlobalFloat(CloudCoverageProp, cloudCoverage);
            Shader.SetGlobalFloat(CloudDensityProp, cloudDensity);
            Shader.SetGlobalFloat(CloudSpeedProp, effectiveSpeed);
            Shader.SetGlobalVector(CloudOffsetProp, new Vector4(cloudOffset.x, cloudOffset.y, 0f, 0f));
            Shader.SetGlobalColor(CloudColorProp, cloudColor);
            Shader.SetGlobalVector(CloudDirectionProp, new Vector4(cloudDirection.x, cloudDirection.y, 0f, 0f));

            Shader.SetGlobalColor(SkyZenithColorProp, skyZenithColor);
            Shader.SetGlobalColor(SkyHorizonColorProp, skyHorizonColor);
            Shader.SetGlobalColor(SkyGroundColorProp, skyGroundColor);
            Shader.SetGlobalFloat(SkyExposureProp, skyExposure);
            Shader.SetGlobalFloat(SpaceTransitionProp, spaceTransition);

            // 3. Sync specific assigned material if provided
            if (cloudMaterial != null)
            {
                if (cloudMaterial.HasProperty(CloudCoverageProp)) cloudMaterial.SetFloat(CloudCoverageProp, cloudCoverage);
                if (cloudMaterial.HasProperty(CloudDensityProp)) cloudMaterial.SetFloat(CloudDensityProp, cloudDensity);
                if (cloudMaterial.HasProperty(CloudOffsetProp)) cloudMaterial.SetVector(CloudOffsetProp, cloudOffset);
                if (cloudMaterial.HasProperty(CloudColorProp)) cloudMaterial.SetColor(CloudColorProp, cloudColor);

                if (cloudMaterial.HasProperty(SkyZenithColorProp)) cloudMaterial.SetColor(SkyZenithColorProp, skyZenithColor);
                if (cloudMaterial.HasProperty(SkyHorizonColorProp)) cloudMaterial.SetColor(SkyHorizonColorProp, skyHorizonColor);
                if (cloudMaterial.HasProperty(SkyGroundColorProp)) cloudMaterial.SetColor(SkyGroundColorProp, skyGroundColor);
                if (cloudMaterial.HasProperty(SkyExposureProp)) cloudMaterial.SetFloat(SkyExposureProp, skyExposure);
                if (cloudMaterial.HasProperty(SpaceTransitionProp)) cloudMaterial.SetFloat(SpaceTransitionProp, spaceTransition);
            }
        }

        public void SetCloudCoverage(float coverage)
        {
            cloudCoverage = Mathf.Clamp01(coverage);
            targetCloudCoverage = cloudCoverage;
        }

        public void SetCloudDensity(float density)
        {
            cloudDensity = Mathf.Clamp01(density);
            targetCloudDensity = cloudDensity;
        }

        public void SetCloudSpeed(float speed)
        {
            cloudSpeed = Mathf.Max(0f, speed);
            targetCloudSpeed = cloudSpeed;
        }

        public void SetMovementSpeedMultiplier(float multiplier)
        {
            movementSpeedMultiplier = Mathf.Max(0.1f, multiplier);
        }

        public void SetFollowWindDirection(bool follow)
        {
            followWindDirection = follow;
        }

        public void SetCloudAltitudeOffset(float offset)
        {
            cloudAltitudeOffset = offset;
        }

        public void SetFollowCamera(bool follow)
        {
            followCamera = follow;
        }

        public void SetSkyZenithColor(Color color)
        {
            skyZenithColor = color;
            targetSkyZenithColor = color;
            startSkyZenithColor = color;
        }

        public void SetSkyHorizonColor(Color color)
        {
            skyHorizonColor = color;
            targetSkyHorizonColor = color;
            startSkyHorizonColor = color;
        }

        public void SetSkyGroundColor(Color color)
        {
            skyGroundColor = color;
            targetSkyGroundColor = color;
            startSkyGroundColor = color;
        }

        public void SetSkyExposure(float exposure)
        {
            skyExposure = Mathf.Max(0f, exposure);
            targetSkyExposure = skyExposure;
            startSkyExposure = skyExposure;
        }

        public void SetSpaceTransition(float value)
        {
            if (spaceTween != null) spaceTween.Kill();
            spaceTransition = Mathf.Clamp01(value);
        }

        public void TransitionToSpace(float targetValue, float duration = 1.5f)
        {
            if (spaceTween != null) spaceTween.Kill();
            targetValue = Mathf.Clamp01(targetValue);
            spaceTween = DOTween.To(() => spaceTransition, x => spaceTransition = x, targetValue, duration)
                .SetEase(Ease.InOutSine);
        }

        public void SetTarget(WeatherPreset preset)
        {
            startCloudCoverage = cloudCoverage;
            startCloudDensity = cloudDensity;
            startCloudSpeed = cloudSpeed;
            startCloudColor = cloudColor;

            targetCloudCoverage = preset.cloudCoverage;
            targetCloudDensity = preset.cloudDensity;
            targetCloudSpeed = preset.cloudSpeed;
            targetCloudColor = preset.cloudColor;

            startSkyZenithColor = skyZenithColor;
            startSkyHorizonColor = skyHorizonColor;
            startSkyGroundColor = skyGroundColor;
            startSkyExposure = skyExposure;

            targetSkyZenithColor = preset.skyZenithColor;
            targetSkyHorizonColor = preset.skyHorizonColor;
            targetSkyGroundColor = preset.skyGroundColor;
            targetSkyExposure = preset.skyExposure;
        }

        public void SetCloudColor(Color color)
        {
            cloudColor = color;
            targetCloudColor = color;
            startCloudColor = color;
        }

        public void InterpolateTowardsTarget(float t)
        {
            cloudCoverage = Mathf.Lerp(startCloudCoverage, targetCloudCoverage, t);
            cloudDensity = Mathf.Lerp(startCloudDensity, targetCloudDensity, t);
            cloudSpeed = Mathf.Lerp(startCloudSpeed, targetCloudSpeed, t);
            cloudColor = Color.Lerp(startCloudColor, targetCloudColor, t);

            skyZenithColor = Color.Lerp(startSkyZenithColor, targetSkyZenithColor, t);
            skyHorizonColor = Color.Lerp(startSkyHorizonColor, targetSkyHorizonColor, t);
            skyGroundColor = Color.Lerp(startSkyGroundColor, targetSkyGroundColor, t);
            skyExposure = Mathf.Lerp(startSkyExposure, targetSkyExposure, t);
        }

        public void ApplyPresetInstant(WeatherPreset preset)
        {
            cloudCoverage = preset.cloudCoverage;
            startCloudCoverage = preset.cloudCoverage;
            targetCloudCoverage = preset.cloudCoverage;

            cloudDensity = preset.cloudDensity;
            startCloudDensity = preset.cloudDensity;
            targetCloudDensity = preset.cloudDensity;

            cloudSpeed = preset.cloudSpeed;
            startCloudSpeed = preset.cloudSpeed;
            targetCloudSpeed = preset.cloudSpeed;

            cloudColor = preset.cloudColor;
            startCloudColor = preset.cloudColor;
            targetCloudColor = preset.cloudColor;

            skyZenithColor = preset.skyZenithColor;
            startSkyZenithColor = preset.skyZenithColor;
            targetSkyZenithColor = preset.skyZenithColor;

            skyHorizonColor = preset.skyHorizonColor;
            startSkyHorizonColor = preset.skyHorizonColor;
            targetSkyHorizonColor = preset.skyHorizonColor;

            skyGroundColor = preset.skyGroundColor;
            startSkyGroundColor = preset.skyGroundColor;
            targetSkyGroundColor = preset.skyGroundColor;

            skyExposure = preset.skyExposure;
            startSkyExposure = preset.skyExposure;
            targetSkyExposure = preset.skyExposure;
        }

        public void SetQuality(WeatherQuality quality)
        {
            switch (quality)
            {
                case WeatherQuality.Low:
                    qualityMultiplier = 0.5f;
                    break;
                case WeatherQuality.Medium:
                    qualityMultiplier = 0.8f;
                    break;
                case WeatherQuality.High:
                default:
                    qualityMultiplier = 1.0f;
                    break;
            }
        }
    }
}
