// Procedural Wind and Gust Controller for Dynamic Weather System
using UnityEngine;

namespace WeatherSystem
{
    [AddComponentMenu("Weather System/Weather Wind Controller")]
    public class WeatherWindController : MonoBehaviour
    {
        [Header("WIND SETTINGS")]
        [Tooltip("Normalized base wind strength [0, 1].")]
        [Range(0f, 1f)]
        [SerializeField] private float windStrength = 0.2f;

        [Tooltip("Wind direction angle on the horizontal XZ plane in degrees (0 = +Z/North, 90 = +X/East).")]
        [Range(0f, 360f)]
        [SerializeField] private float windDirectionAngle = 45f;

        [Header("GUST DYNAMICS")]
        [Tooltip("Enable continuous procedural wind gust variation.")]
        [SerializeField] private bool enableGusts = true;

        [Tooltip("Speed frequency of the wind gusts.")]
        [Range(0.05f, 2f)]
        [SerializeField] private float gustFrequency = 0.35f;

        [Tooltip("Maximum gust strength multiplier above base wind strength.")]
        [Range(0f, 1f)]
        [SerializeField] private float gustAmplitude = 0.35f;

        [Header("ENVIRONMENT INTEGRATION")]
        [Tooltip("Optional Unity WindZone component in the scene to drive speed and direction for vegetation/trees.")]
        [SerializeField] private WindZone sceneWindZone;

        [Tooltip("Max wind speed applied to Unity WindZone when strength is 1.0.")]
        [SerializeField] private float maxWindZoneSpeed = 30f;

        // Cached shader property IDs to prevent string hashing allocations
        private static readonly int GlobalWindDirectionProp = Shader.PropertyToID("_GlobalWindDirection");
        private static readonly int GlobalWindStrengthProp = Shader.PropertyToID("_GlobalWindStrength");
        private static readonly int GlobalWindVectorProp = Shader.PropertyToID("_GlobalWindVector");

        // Runtime state
        private float currentGustFactor = 1f;
        private Vector3 currentWindVector = Vector3.forward;
        private float gustTimer = 0f;

        // Target values for transitions
        private float targetWindStrength = 0.2f;
        private float targetWindDirectionAngle = 45f;

        public float WindStrength => windStrength * currentGustFactor;
        public float RawWindStrength => windStrength;
        public float WindDirectionAngle => windDirectionAngle;
        public Vector3 WindDirectionVector => currentWindVector;
        public Vector3 WindVelocity => currentWindVector * (windStrength * currentGustFactor);

        private void Awake()
        {
            if (sceneWindZone == null)
            {
                sceneWindZone = FindFirstObjectByType<WindZone>();
            }

            targetWindStrength = windStrength;
            targetWindDirectionAngle = windDirectionAngle;
            UpdateWindVector();
        }

        private void Update()
        {
            // Procedural gust evaluation using smooth Perlin noise (0 allocations)
            if (enableGusts && windStrength > 0.01f)
            {
                gustTimer += Time.deltaTime * gustFrequency;
                float noise = Mathf.PerlinNoise(gustTimer, 0.17f);
                currentGustFactor = 1f + (noise - 0.5f) * 2f * gustAmplitude;
                currentGustFactor = Mathf.Clamp(currentGustFactor, 0.2f, 2.0f);
            }
            else
            {
                currentGustFactor = 1f;
            }

            // Sync global shader properties for materials/vegetation shaders
            float effectiveStrength = windStrength * currentGustFactor;
            Vector3 effectiveVector = currentWindVector * effectiveStrength;

            Shader.SetGlobalVector(GlobalWindDirectionProp, currentWindVector);
            Shader.SetGlobalFloat(GlobalWindStrengthProp, effectiveStrength);
            Shader.SetGlobalVector(GlobalWindVectorProp, effectiveVector);

            // Sync Unity WindZone if present
            if (sceneWindZone != null)
            {
                sceneWindZone.windMain = effectiveStrength * maxWindZoneSpeed;
                sceneWindZone.windPulseMagnitude = gustAmplitude * 0.5f;
                sceneWindZone.windPulseFrequency = gustFrequency;
                sceneWindZone.transform.rotation = Quaternion.LookRotation(currentWindVector, Vector3.up);
            }
        }

        public void SetWindStrength(float strength)
        {
            windStrength = Mathf.Clamp01(strength);
            targetWindStrength = windStrength;
        }

        public void SetWindDirection(float angleDegrees)
        {
            windDirectionAngle = Mathf.Repeat(angleDegrees, 360f);
            targetWindDirectionAngle = windDirectionAngle;
            UpdateWindVector();
        }

        public void SetEnableGusts(bool enable)
        {
            enableGusts = enable;
        }

        public void SetGustAmplitude(float amp)
        {
            gustAmplitude = Mathf.Clamp01(amp);
        }

        public bool EnableGusts => enableGusts;
        public float GustAmplitude => gustAmplitude;

        public void SetTargetWind(float strength, float angleDegrees)
        {
            targetWindStrength = Mathf.Clamp01(strength);
            targetWindDirectionAngle = Mathf.Repeat(angleDegrees, 360f);
        }

        public void InterpolateTowardsTarget(float t)
        {
            windStrength = Mathf.Lerp(windStrength, targetWindStrength, t);
            windDirectionAngle = Mathf.LerpAngle(windDirectionAngle, targetWindDirectionAngle, t);
            UpdateWindVector();
        }

        private void UpdateWindVector()
        {
            float rad = windDirectionAngle * Mathf.Deg2Rad;
            currentWindVector = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)).normalized;
        }

        public void ApplyPresetInstant(WeatherPreset preset)
        {
            windStrength = preset.windStrength;
            targetWindStrength = preset.windStrength;
            windDirectionAngle = preset.windDirectionAngle;
            targetWindDirectionAngle = preset.windDirectionAngle;
            UpdateWindVector();
        }
    }
}
