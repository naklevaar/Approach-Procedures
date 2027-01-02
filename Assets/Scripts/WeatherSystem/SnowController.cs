// Dynamic Snow and Accumulation Controller
using UnityEngine;

namespace WeatherSystem
{
    [AddComponentMenu("Weather System/Snow Controller")]
    public class SnowController : MonoBehaviour
    {
        [Header("SNOW INTENSITY")]
        [Tooltip("Normalized snow intensity [0, 1]. (0 = Off, 0.25 = Light, 0.5 = Moderate, 0.75 = Heavy, 1.0 = Blizzard).")]
        [Range(0f, 1f)]
        [SerializeField] private float snowIntensity = 0f;

        [Header("PARTICLE SYSTEM CONFIGURATION")]
        [Tooltip("Primary Snow Particle System.")]
        [SerializeField] private ParticleSystem snowParticleSystem;

        [Tooltip("Optional secondary Blizzard / Drift Particle System.")]
        [SerializeField] private ParticleSystem snowDriftParticleSystem;

        [Tooltip("Maximum emission rate over time at intensity = 1.0.")]
        [SerializeField] private float maxEmissionRate = 2500f;

        [Tooltip("Maximum drift emission rate over time at intensity = 1.0.")]
        [SerializeField] private float maxDriftEmissionRate = 500f;

        [Tooltip("Snow particle falling speed.")]
        [Range(1f, 20f)]
        [SerializeField] private float baseSnowSpeed = 4.5f;

        [Tooltip("Snow particle size.")]
        [Range(0.05f, 1f)]
        [SerializeField] private float snowParticleSize = 0.2f;

        [Tooltip("Influence multiplier of wind on snow drift.")]
        [Range(0f, 3f)]
        [SerializeField] private float windInfluence = 1.8f;

        [Header("ENVIRONMENT FOLLOWING")]
        [Tooltip("Automatically follow the main camera or player in large airport/city environments.")]
        [SerializeField] private bool followCamera = true;

        [Tooltip("Explicit camera or target transform to follow (null uses Camera.main).")]
        [SerializeField] private Transform targetToFollow;

        [Tooltip("Height offset above camera.")]
        [SerializeField] private float heightOffset = 18f;

        [Header("SNOW ACCUMULATION & MELTING")]
        [Tooltip("Enable global shader snow accumulation on ground and rooftops.")]
        [SerializeField] private bool enableSnowAccumulation = true;

        [Tooltip("Current snow accumulation level [0, 1].")]
        [Range(0f, 1f)]
        [SerializeField] private float snowAccumulation = 0f;

        [Tooltip("Color tint of the accumulated snow.")]
        [SerializeField] private Color snowColor = new Color(0.95f, 0.97f, 1f, 1f);

        [Tooltip("Speed at which snow accumulates while snowing (units per second).")]
        [Range(0.01f, 0.5f)]
        [SerializeField] private float accumulationSpeed = 0.15f;

        [Tooltip("Speed at which snow melts when snow stops or turns sunny (units per second).")]
        [Range(0.005f, 0.2f)]
        [SerializeField] private float meltingSpeed = 0.02f;

        [Header("DEPENDENCIES")]
        [Tooltip("Wind controller reference for particle velocity redirection.")]
        [SerializeField] private WeatherWindController windController;

        // Cached shader property IDs
        private static readonly int GlobalSnowAccumulationProp = Shader.PropertyToID("_GlobalSnowAccumulation");
        private static readonly int GlobalSnowColorProp = Shader.PropertyToID("_GlobalSnowColor");
        private static readonly int GlobalSnowHeightProp = Shader.PropertyToID("_GlobalSnowHeight");

        // Transition targets
        private float targetSnowIntensity = 0f;
        private float targetSnowAccumulation = 0f;

        private float qualityMultiplier = 1f;
        private Camera cachedCamera;

        public float SnowIntensity => snowIntensity;
        public float SnowAccumulation => snowAccumulation;

        private void Awake()
        {
            if (snowParticleSystem == null)
            {
                snowParticleSystem = GetComponentInChildren<ParticleSystem>();
            }

            if (windController == null)
            {
                windController = GetComponentInParent<WeatherWindController>();
                if (windController == null)
                {
                    windController = FindFirstObjectByType<WeatherWindController>();
                }
            }

            targetSnowIntensity = 0f;
            snowIntensity = 0f;
            targetSnowAccumulation = 0f;
            snowAccumulation = 0f;

            EnsureValidMaterial();
            StopSnow();
        }

        public void StopSnow()
        {
            snowIntensity = 0f;
            targetSnowIntensity = 0f;
            ApplyEmission(0f);
            if (snowParticleSystem != null)
            {
                snowParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                snowParticleSystem.gameObject.SetActive(false);
            }
            if (snowDriftParticleSystem != null)
            {
                snowDriftParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                snowDriftParticleSystem.gameObject.SetActive(false);
            }
            Shader.SetGlobalFloat(GlobalSnowAccumulationProp, 0f);
            Shader.SetGlobalFloat(GlobalSnowHeightProp, 0f);
        }

        private void EnsureValidMaterial()
        {
            if (snowParticleSystem == null) return;
            var r = snowParticleSystem.GetComponent<ParticleSystemRenderer>();
            if (r != null && (r.sharedMaterial == null || r.sharedMaterial.shader == null || r.sharedMaterial.shader.name == "Hidden/InternalErrorShader"))
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
                if (shader == null) shader = Shader.Find("Sprites/Default");

                if (shader != null)
                {
                    Material mat = new Material(shader) { name = "M_Snow_Runtime" };
                    mat.SetFloat("_Surface", 1);
                    mat.SetFloat("_Blend", 0);
                    mat.SetColor("_BaseColor", new Color(0.96f, 0.98f, 1f, 0.85f));
                    r.sharedMaterial = mat;
                }
            }
        }

        private void Update()
        {
            // Position tracking over camera / aircraft
            if (followCamera)
            {
                UpdateFollowPosition();
            }

            // Apply wind redirection to snow flakes
            if (windController != null && snowParticleSystem != null)
            {
                var velocity = snowParticleSystem.velocityOverLifetime;
                if (velocity.enabled)
                {
                    Vector3 windVel = windController.WindVelocity * windInfluence;
                    velocity.x = new ParticleSystem.MinMaxCurve(windVel.x * 8f);
                    velocity.z = new ParticleSystem.MinMaxCurve(windVel.z * 8f);
                }
            }

            // Snow accumulation & melting simulation
            if (enableSnowAccumulation)
            {
                UpdateSnowAccumulation();
            }
        }

        private Camera ResolveActiveCamera()
        {
            if (Camera.main != null && Camera.main.isActiveAndEnabled)
                return Camera.main;

            foreach (var cam in Camera.allCameras)
            {
                if (cam != null && cam.isActiveAndEnabled)
                    return cam;
            }
            return null;
        }

        private void UpdateFollowPosition()
        {
            Transform followTarget = targetToFollow;
            if (followTarget == null)
            {
                if (cachedCamera == null || !cachedCamera.isActiveAndEnabled)
                {
                    cachedCamera = ResolveActiveCamera();
                }
                if (cachedCamera != null) followTarget = cachedCamera.transform;
            }

            if (followTarget != null)
            {
                Vector3 targetPos = followTarget.position;
                targetPos.y += heightOffset;
                transform.position = targetPos;
            }
        }

        private void UpdateSnowAccumulation()
        {
            if (snowIntensity > 0.05f)
            {
                // Accumulate snow
                float desiredAccumulation = Mathf.Clamp01(snowIntensity * 1.1f);
                snowAccumulation = Mathf.MoveTowards(snowAccumulation, desiredAccumulation, accumulationSpeed * Time.deltaTime);
            }
            else
            {
                // Gradually melt
                snowAccumulation = Mathf.MoveTowards(snowAccumulation, 0f, meltingSpeed * Time.deltaTime);
            }

            Shader.SetGlobalFloat(GlobalSnowAccumulationProp, snowAccumulation);
            Shader.SetGlobalColor(GlobalSnowColorProp, snowColor);
            Shader.SetGlobalFloat(GlobalSnowHeightProp, snowAccumulation * 0.15f); // up to 15cm virtual displacement
        }

        public void SetSnowIntensity(float intensity)
        {
            snowIntensity = Mathf.Clamp01(intensity);
            targetSnowIntensity = snowIntensity;
            ApplyEmission(snowIntensity);
        }

        public void SetMaxEmissionRate(float rate)
        {
            maxEmissionRate = Mathf.Max(0f, rate);
            ApplyEmission(snowIntensity);
        }

        public void SetBaseSnowSpeed(float speed)
        {
            baseSnowSpeed = Mathf.Clamp(speed, 1f, 20f);
            ApplyEmission(snowIntensity);
        }

        public void SetSnowParticleSize(float size)
        {
            snowParticleSize = Mathf.Clamp(size, 0.05f, 1f);
            ApplyEmission(snowIntensity);
        }

        public void SetWindInfluence(float influence)
        {
            windInfluence = Mathf.Clamp(influence, 0f, 3f);
        }

        public void SetSnowAccumulation(float val)
        {
            snowAccumulation = Mathf.Clamp01(val);
            targetSnowAccumulation = snowAccumulation;
            Shader.SetGlobalFloat(GlobalSnowAccumulationProp, snowAccumulation);
            Shader.SetGlobalFloat(GlobalSnowHeightProp, snowAccumulation * 0.15f);
        }

        public void SetSnowColor(Color color)
        {
            snowColor = color;
            Shader.SetGlobalColor(GlobalSnowColorProp, snowColor);
        }

        public void SetEnableSnowAccumulation(bool enable)
        {
            enableSnowAccumulation = enable;
        }

        public float MaxEmissionRate => maxEmissionRate;
        public float BaseSnowSpeed => baseSnowSpeed;
        public float SnowParticleSize => snowParticleSize;
        public float WindInfluence => windInfluence;
        public Color SnowColor => snowColor;
        public bool EnableSnowAccumulation => enableSnowAccumulation;

        public void SetTarget(WeatherPreset preset)
        {
            targetSnowIntensity = preset.snowIntensity;
            targetSnowAccumulation = preset.snowAccumulationTarget;
        }

        public void InterpolateTowardsTarget(float t)
        {
            snowIntensity = Mathf.Lerp(snowIntensity, targetSnowIntensity, t);
            ApplyEmission(snowIntensity);
        }

        public void ApplyPresetInstant(WeatherPreset preset)
        {
            snowIntensity = preset.snowIntensity;
            targetSnowIntensity = preset.snowIntensity;
            snowAccumulation = preset.snowAccumulationTarget;
            targetSnowAccumulation = preset.snowAccumulationTarget;
            ApplyEmission(snowIntensity);
        }

        public void SetQuality(WeatherQuality quality)
        {
            switch (quality)
            {
                case WeatherQuality.Low:
                    qualityMultiplier = 0.35f;
                    break;
                case WeatherQuality.Medium:
                    qualityMultiplier = 0.7f;
                    break;
                case WeatherQuality.High:
                default:
                    qualityMultiplier = 1.0f;
                    break;
            }

            ApplyEmission(snowIntensity);
        }

        private void ApplyEmission(float intensity)
        {
            if (snowParticleSystem == null)
            {
                snowParticleSystem = GetComponentInChildren<ParticleSystem>();
            }
            if (snowParticleSystem == null) return;

            float emissionRate = maxEmissionRate * intensity * qualityMultiplier;

            if (intensity > 0.001f)
            {
                if (!snowParticleSystem.gameObject.activeSelf)
                {
                    snowParticleSystem.gameObject.SetActive(true);
                }

                if (!snowParticleSystem.isPlaying && Application.isPlaying)
                {
                    snowParticleSystem.Play();
                }

                var emission = snowParticleSystem.emission;
                emission.rateOverTime = emissionRate;

                var main = snowParticleSystem.main;
                main.startSpeed = baseSnowSpeed + (intensity * 4f);
                main.startSize = snowParticleSize * (0.8f + intensity * 0.5f);

                if (snowDriftParticleSystem != null)
                {
                    if (!snowDriftParticleSystem.gameObject.activeSelf)
                    {
                        snowDriftParticleSystem.gameObject.SetActive(true);
                    }
                    if (!snowDriftParticleSystem.isPlaying && Application.isPlaying)
                    {
                        snowDriftParticleSystem.Play();
                    }
                    var driftEmission = snowDriftParticleSystem.emission;
                    driftEmission.rateOverTime = maxDriftEmissionRate * intensity * qualityMultiplier;
                }
            }
            else
            {
                // Stop emitting, wait for particles to die out naturally
                var emission = snowParticleSystem.emission;
                emission.rateOverTime = 0f;

                if (snowDriftParticleSystem != null)
                {
                    var driftEmission = snowDriftParticleSystem.emission;
                    driftEmission.rateOverTime = 0f;
                }

                if (snowParticleSystem.particleCount == 0 && snowParticleSystem.gameObject.activeSelf)
                {
                    if (Application.isPlaying)
                        snowParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    snowParticleSystem.gameObject.SetActive(false);
                }

                if (snowDriftParticleSystem != null && snowDriftParticleSystem.particleCount == 0 && snowDriftParticleSystem.gameObject.activeSelf)
                {
                    if (Application.isPlaying)
                        snowDriftParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    snowDriftParticleSystem.gameObject.SetActive(false);
                }
            }
        }
    }
}
