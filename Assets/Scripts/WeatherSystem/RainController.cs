// Dynamic Rain and Surface Wetness Controller
using UnityEngine;
using UnityEngine.Rendering;

namespace WeatherSystem
{
    [AddComponentMenu("Weather System/Rain Controller")]
    [DefaultExecutionOrder(200)]
    public class RainController : MonoBehaviour
    {
        [Header("RAIN INTENSITY")]
        [Tooltip("Normalized rain intensity [0, 1]. (0 = Off, 0.25 = Light, 0.5 = Moderate, 0.75 = Heavy, 1.0 = Storm).")]
        [Range(0f, 1f)]
        [SerializeField] private float rainIntensity = 0f;

        [Header("PARTICLE SYSTEM CONFIGURATION")]
        [Tooltip("Primary Rain Particle System.")]
        [SerializeField] private ParticleSystem rainParticleSystem;

        [Tooltip("Optional secondary Rain Mist / Splash Particle System.")]
        [SerializeField] private ParticleSystem rainMistParticleSystem;

        [Tooltip("Maximum emission rate over time at intensity = 1.0.")]
        [SerializeField] private float maxEmissionRate = 2000f;

        [Tooltip("Maximum mist emission rate over time at intensity = 1.0.")]
        [SerializeField] private float maxMistEmissionRate = 400f;

        [Tooltip("Rain particle base falling speed.")]
        [Range(10f, 80f)]
        [SerializeField] private float baseRainSpeed = 40f;

        [Tooltip("Rain particle size.")]
        [Range(0.02f, 1f)]
        [SerializeField] private float rainParticleSize = 0.25f;

        [Tooltip("Influence multiplier of wind on rain angle.")]
        [Range(0f, 2f)]
        [SerializeField] private float windInfluence = 0.8f;

        [Header("ENVIRONMENT FOLLOWING")]
        [Tooltip("Automatically follow the main camera or player in large airport/city environments.")]
        [SerializeField] private bool followCamera = true;

        [Tooltip("Explicit camera or target transform to follow (null uses Camera.main).")]
        [SerializeField] private Transform targetToFollow;

        [Tooltip("Height offset above camera.")]
        [SerializeField] private float heightOffset = 18f;

        [Tooltip("Forward distance in front of camera to center the rain volume.")]
        [SerializeField] private float forwardOffset = 18f;

        [Header("WET SURFACES & PUDDLES")]
        [Tooltip("Enable global shader wetness and puddle simulation.")]
        [SerializeField] private bool enableWetSurfaces = true;

        [Tooltip("Current surface wetness [0, 1].")]
        [Range(0f, 1f)]
        [SerializeField] private float wetness = 0f;

        [Tooltip("Current surface puddle strength [0, 1].")]
        [Range(0f, 1f)]
        [SerializeField] private float puddleStrength = 0f;

        [Tooltip("How fast surfaces dry after rain stops (units per second).")]
        [Range(0.005f, 0.2f)]
        [SerializeField] private float dryingSpeed = 0.035f;

        [Tooltip("How fast surfaces accumulate water while raining (units per second).")]
        [Range(0.05f, 1f)]
        [SerializeField] private float wetAccumulationSpeed = 0.25f;

        [Header("DEPENDENCIES")]
        [Tooltip("Wind controller reference for particle velocity redirection.")]
        [SerializeField] private WeatherWindController windController;

        // Cached shader property IDs
        private static readonly int GlobalWetnessProp = Shader.PropertyToID("_GlobalWetness");
        private static readonly int GlobalPuddleStrengthProp = Shader.PropertyToID("_GlobalPuddleStrength");
        private static readonly int GlobalSmoothnessProp = Shader.PropertyToID("_GlobalSmoothnessBoost");

        // Transition targets
        private float targetRainIntensity = 0f;
        private float targetWetness = 0f;
        private float targetPuddleStrength = 0f;

        private float qualityMultiplier = 1f;
        private Camera cachedCamera;
        private bool hasCachedStartColor = false;
        private Color baseStartColor = new Color(0.85f, 0.92f, 1f, 0.65f);
        private bool needsPrewarmFill = true;
        private Vector3 baseRainShapeScale = new Vector3(60f, 60f, 5f);
        private Vector3 baseMistShapeScale = new Vector3(50f, 50f, 5f);
        private float baseRainLifetime = 1.5f;
        private float baseMistLifetime = 1.5f;
        private int baseRainMaxParticles = 4000;
        private int baseMistMaxParticles = 1000;
        private float lastFrustumScale = -1f;
        private float currentFrustumScale = 1f;

        public float RainIntensity => rainIntensity;
        public float Wetness => wetness;
        public float PuddleStrength => puddleStrength;

        private void Awake()
        {
            if (rainParticleSystem == null)
            {
                rainParticleSystem = GetComponentInChildren<ParticleSystem>();
            }

            if (windController == null)
            {
                windController = GetComponentInParent<WeatherWindController>();
                if (windController == null)
                {
                    windController = FindFirstObjectByType<WeatherWindController>();
                }
            }

            targetRainIntensity = rainIntensity;
            targetWetness = wetness;
            targetPuddleStrength = puddleStrength;

            ConfigureParticleSystem(rainParticleSystem);
            ConfigureParticleSystem(rainMistParticleSystem);
            if (rainParticleSystem != null)
            {
                baseRainShapeScale = rainParticleSystem.shape.scale;
                baseRainLifetime = Mathf.Max(0.5f, rainParticleSystem.main.startLifetime.constantMax);
                baseRainMaxParticles = Mathf.Max(2000, rainParticleSystem.main.maxParticles);
            }
            if (rainMistParticleSystem != null)
            {
                baseMistShapeScale = rainMistParticleSystem.shape.scale;
                baseMistLifetime = Mathf.Max(0.5f, rainMistParticleSystem.main.startLifetime.constantMax);
                baseMistMaxParticles = Mathf.Max(500, rainMistParticleSystem.main.maxParticles);
            }
            EnsureValidMaterial();
            ApplyEmission(rainIntensity);
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam)
        {
            if (!followCamera || targetToFollow != null) return;
            if (cam == null || !cam.isActiveAndEnabled) return;
            if (Application.isPlaying && cam.cameraType != CameraType.Game) return;

            UpdateFollowPosition(cam);
        }

        private void ConfigureParticleSystem(ParticleSystem ps)
        {
            if (ps == null) return;

            var main = ps.main;
            // Local space + AlwaysSimulate ensures moving cameras carry active raindrops with them
            // instead of leaving world-space particles behind when moving fast (e.g. circling aircraft).
            if (followCamera)
            {
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                ps.transform.localPosition = Vector3.zero;
            }
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            var velocity = ps.velocityOverLifetime;
            if (velocity.enabled && followCamera)
            {
                velocity.space = ParticleSystemSimulationSpace.Local;
            }
        }

        private void EnsureValidMaterial()
        {
            if (rainParticleSystem == null) return;
            var r = rainParticleSystem.GetComponent<ParticleSystemRenderer>();
            if (r != null && (r.sharedMaterial == null || r.sharedMaterial.shader == null || r.sharedMaterial.shader.name == "Hidden/InternalErrorShader"))
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
                if (shader == null) shader = Shader.Find("Sprites/Default");

                if (shader != null)
                {
                    Material mat = new Material(shader) { name = "M_Rain_Runtime" };
                    mat.SetFloat("_Surface", 1);
                    mat.SetFloat("_Blend", 0);
                    mat.SetColor("_BaseColor", new Color(0.85f, 0.92f, 1f, 0.65f));
                    r.sharedMaterial = mat;
                }
            }
        }

        private void LateUpdate()
        {
            // Position tracking in LateUpdate AFTER camera controllers move the camera
            if (followCamera)
            {
                UpdateFollowPosition();
            }
        }

        private void Update()
        {
            // Apply wind redirection to particle trajectory
            if (windController != null && rainParticleSystem != null)
            {
                var velocity = rainParticleSystem.velocityOverLifetime;
                if (velocity.enabled)
                {
                    if (followCamera)
                    {
                        velocity.space = ParticleSystemSimulationSpace.Local;
                    }
                    Vector3 windVel = windController.WindVelocity * windInfluence;
                    velocity.x = new ParticleSystem.MinMaxCurve(windVel.x * 12f);
                    velocity.z = new ParticleSystem.MinMaxCurve(windVel.z * 12f);
                }
            }

            // Wetness & Puddle simulation (accumulation and gradual drying)
            if (enableWetSurfaces)
            {
                UpdateSurfaceWetness();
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

        private void UpdateFollowPosition(Camera overrideCamera = null)
        {
            Transform followTarget = targetToFollow;
            if (followTarget == null)
            {
                if (overrideCamera != null && overrideCamera.isActiveAndEnabled)
                {
                    cachedCamera = overrideCamera;
                }
                else if (cachedCamera == null || !cachedCamera.isActiveAndEnabled)
                {
                    cachedCamera = ResolveActiveCamera();
                }
                if (cachedCamera != null) followTarget = cachedCamera.transform;
            }

            if (followTarget != null)
            {
                Vector3 horizFwd = followTarget.forward;
                horizFwd.y = 0f;
                if (horizFwd.sqrMagnitude > 0.001f)
                {
                    horizFwd.Normalize();
                }
                else
                {
                    horizFwd = Vector3.forward;
                }

                float effectiveForward = forwardOffset;
                float effectiveHeight = heightOffset;
                float frustumScale = 1f;
                if (cachedCamera != null && cachedCamera.nearClipPlane > 10f)
                {
                    // Keep rain volume past large camera near-clip planes (e.g. Side Cam = 100f)
                    // and expand its width/depth to cover the entire camera frustum, not just the aircraft.
                    effectiveForward = Mathf.Max(forwardOffset, cachedCamera.nearClipPlane + 35f);
                    frustumScale = Mathf.Clamp(effectiveForward / Mathf.Max(1f, forwardOffset), 1f, 10f);
                    effectiveHeight = Mathf.Max(heightOffset, effectiveForward * 0.65f);
                }

                if (Mathf.Abs(frustumScale - lastFrustumScale) > 0.05f)
                {
                    lastFrustumScale = frustumScale;
                    currentFrustumScale = frustumScale;
                    float lifetimeScale = Mathf.Lerp(1f, 2.2f, Mathf.Clamp01((frustumScale - 1f) / 6.5f));
                    ApplyFrustumScale(rainParticleSystem, baseRainShapeScale, baseRainLifetime, baseRainMaxParticles, frustumScale, lifetimeScale, true);
                    ApplyFrustumScale(rainMistParticleSystem, baseMistShapeScale, baseMistLifetime, baseMistMaxParticles, frustumScale, lifetimeScale, false);
                    if (rainIntensity > 0.0001f)
                    {
                        ApplyEmission(rainIntensity);
                    }
                }

                Vector3 targetPos = followTarget.position + horizFwd * (effectiveForward + (frustumScale - 1f) * 35f);
                targetPos.y += effectiveHeight * 0.35f;
                transform.SetPositionAndRotation(targetPos, Quaternion.identity);
            }
        }

        private static void ApplyFrustumScale(ParticleSystem ps, Vector3 baseScale, float baseLifetime, int baseMaxParticles, float frustumScale, float lifetimeScale, bool stretchAsRain)
        {
            if (ps == null) return;
            var shape = ps.shape;
            if (shape.enabled)
            {
                // Scale X, Y and Z (vertical volume depth) so rain fills the full screen continuously instead of a thin falling sheet
                float scaledX = baseScale.x * frustumScale;
                float scaledY = baseScale.y * frustumScale;
                float scaledZ = frustumScale > 1.2f ? Mathf.Max(baseScale.z, scaledY * 0.55f) : baseScale.z;
                shape.scale = new Vector3(scaledX, scaledY, scaledZ);
            }
            var main = ps.main;
            main.startLifetime = baseLifetime * lifetimeScale;
            int scaledMax = Mathf.Clamp(Mathf.CeilToInt(baseMaxParticles * lifetimeScale * Mathf.Clamp(frustumScale * 0.5f, 1f, 3f)), baseMaxParticles, 15000);
            main.maxParticles = scaledMax;

            if (stretchAsRain)
            {
                var r = ps.GetComponent<ParticleSystemRenderer>();
                if (r != null)
                {
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.cameraVelocityScale = 0f;
                    r.velocityScale = Mathf.Lerp(0.06f, 0.14f, Mathf.Clamp01((frustumScale - 1f) / 6.5f));
                    r.lengthScale = Mathf.Lerp(4.5f, 11.0f, Mathf.Clamp01((frustumScale - 1f) / 6.5f));
                }
            }
        }

        private void UpdateSurfaceWetness()
        {
            if (rainIntensity > 0.05f)
            {
                // Accumulate wetness based on rain intensity
                float desiredWetness = Mathf.Clamp01(rainIntensity * 1.1f);
                wetness = Mathf.MoveTowards(wetness, desiredWetness, wetAccumulationSpeed * Time.deltaTime);

                float desiredPuddles = Mathf.Clamp01((rainIntensity - 0.2f) / 0.8f);
                puddleStrength = Mathf.MoveTowards(puddleStrength, desiredPuddles, wetAccumulationSpeed * 0.6f * Time.deltaTime);
            }
            else
            {
                // Gradually dry out
                wetness = Mathf.MoveTowards(wetness, 0f, dryingSpeed * Time.deltaTime);
                puddleStrength = Mathf.MoveTowards(puddleStrength, 0f, dryingSpeed * 0.8f * Time.deltaTime);
            }

            Shader.SetGlobalFloat(GlobalWetnessProp, wetness);
            Shader.SetGlobalFloat(GlobalPuddleStrengthProp, puddleStrength);
            Shader.SetGlobalFloat(GlobalSmoothnessProp, wetness * 0.35f);
        }

        public void SetRainIntensity(float intensity)
        {
            rainIntensity = Mathf.Clamp01(intensity);
            targetRainIntensity = rainIntensity;
            ApplyEmission(rainIntensity);
        }

        public void SetMaxEmissionRate(float rate)
        {
            maxEmissionRate = Mathf.Max(0f, rate);
            ApplyEmission(rainIntensity);
        }

        public void SetBaseRainSpeed(float speed)
        {
            baseRainSpeed = Mathf.Clamp(speed, 10f, 80f);
            ApplyEmission(rainIntensity);
        }

        public void SetRainParticleSize(float size)
        {
            rainParticleSize = Mathf.Clamp(size, 0.02f, 1f);
            ApplyEmission(rainIntensity);
        }

        public void SetWindInfluence(float influence)
        {
            windInfluence = Mathf.Clamp(influence, 0f, 2f);
        }

        public void SetWetness(float val)
        {
            wetness = Mathf.Clamp01(val);
            targetWetness = wetness;
            Shader.SetGlobalFloat(GlobalWetnessProp, wetness);
            Shader.SetGlobalFloat(GlobalSmoothnessProp, wetness * 0.35f);
        }

        public void SetPuddleStrength(float val)
        {
            puddleStrength = Mathf.Clamp01(val);
            targetPuddleStrength = puddleStrength;
            Shader.SetGlobalFloat(GlobalPuddleStrengthProp, puddleStrength);
        }

        public void SetEnableWetSurfaces(bool enable)
        {
            enableWetSurfaces = enable;
        }

        public float MaxEmissionRate => maxEmissionRate;
        public float BaseRainSpeed => baseRainSpeed;
        public float RainParticleSize => rainParticleSize;
        public float WindInfluence => windInfluence;
        public bool EnableWetSurfaces => enableWetSurfaces;

        public void SetTarget(WeatherPreset preset)
        {
            targetRainIntensity = preset.rainIntensity;
            targetWetness = preset.wetnessTarget;
            targetPuddleStrength = preset.puddleTarget;
        }

        public void InterpolateTowardsTarget(float t)
        {
            rainIntensity = Mathf.Lerp(rainIntensity, targetRainIntensity, t);
            ApplyEmission(rainIntensity);
        }

        public void ApplyPresetInstant(WeatherPreset preset)
        {
            rainIntensity = preset.rainIntensity;
            targetRainIntensity = preset.rainIntensity;
            wetness = preset.wetnessTarget;
            targetWetness = preset.wetnessTarget;
            puddleStrength = preset.puddleTarget;
            targetPuddleStrength = preset.puddleTarget;
            ApplyEmission(rainIntensity);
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

            ApplyEmission(rainIntensity);
        }

        private void ApplyEmission(float intensity)
        {
            if (rainParticleSystem == null)
            {
                rainParticleSystem = GetComponentInChildren<ParticleSystem>();
            }
            if (rainParticleSystem == null) return;

            if (!hasCachedStartColor)
            {
                baseStartColor = rainParticleSystem.main.startColor.color;
                if (baseStartColor.a <= 0.01f) baseStartColor = new Color(0.85f, 0.92f, 1f, 0.65f);
                hasCachedStartColor = true;
            }

            float emitCurve = intensity * intensity; // Smooth drizzle -> storm buildup
            float frustumT = Mathf.Clamp01((currentFrustumScale - 1f) / 6.5f);
            float frustumDensityBoost = Mathf.Clamp(currentFrustumScale * 0.55f, 1f, 4.0f);
            float frustumSpeedBoost = Mathf.Lerp(1f, 3.0f, frustumT);
            float frustumThinSize = Mathf.Lerp(1f, 0.72f, frustumT);
            float emissionRate = maxEmissionRate * emitCurve * qualityMultiplier * frustumDensityBoost;

            if (intensity > 0.0001f)
            {
                bool justActivated = !rainParticleSystem.gameObject.activeSelf;
                if (justActivated)
                {
                    rainParticleSystem.gameObject.SetActive(true);
                }

                ConfigureParticleSystem(rainParticleSystem);

                var emission = rainParticleSystem.emission;
                emission.enabled = true;
                emission.rateOverTime = Mathf.Max(2f, emissionRate);

                var main = rainParticleSystem.main;
                // Guarantee maxParticles never throttles continuous emission into visible segments
                float activeLifetime = Mathf.Max(0.5f, main.startLifetime.constantMax);
                int requiredMax = Mathf.Clamp(Mathf.CeilToInt(emission.rateOverTime.constantMax * activeLifetime * 1.4f), baseRainMaxParticles, 15000);
                if (main.maxParticles < requiredMax) main.maxParticles = requiredMax;
                main.startSpeed = (baseRainSpeed + (intensity * 15f)) * frustumSpeedBoost;
                main.startSize = rainParticleSize * (0.55f + intensity * 0.35f) * frustumThinSize;
                Color col = baseStartColor;
                col.a = baseStartColor.a * Mathf.Lerp(0.08f, 1.0f, intensity);
                main.startColor = col;

                // Keep rain rendered as crisp velocity-stretched streaks (never round snow dots)
                var rainRenderer = rainParticleSystem.GetComponent<ParticleSystemRenderer>();
                if (rainRenderer != null)
                {
                    rainRenderer.renderMode = ParticleSystemRenderMode.Stretch;
                    rainRenderer.cameraVelocityScale = 0f;
                    rainRenderer.velocityScale = Mathf.Lerp(0.06f, 0.14f, frustumT);
                    rainRenderer.lengthScale = Mathf.Lerp(4.5f, 11.0f, frustumT);
                }

                if (Application.isPlaying)
                {
                    if (needsPrewarmFill && rainParticleSystem.particleCount == 0)
                    {
                        if (followCamera)
                        {
                            UpdateFollowPosition();
                        }
                        rainParticleSystem.Simulate(activeLifetime, true, false);
                        rainParticleSystem.Play();
                        needsPrewarmFill = false;
                    }
                    else if (!rainParticleSystem.isPlaying)
                    {
                        rainParticleSystem.Play();
                        needsPrewarmFill = false;
                    }
                }

                if (rainMistParticleSystem != null)
                {
                    // Skip puffy mist sprites on distant Side Cam so they never read as floating snow
                    bool enableMist = currentFrustumScale <= 1.5f;
                    if (enableMist)
                    {
                        if (!rainMistParticleSystem.gameObject.activeSelf)
                        {
                            rainMistParticleSystem.gameObject.SetActive(true);
                        }
                        ConfigureParticleSystem(rainMistParticleSystem);
                        if (!rainMistParticleSystem.isPlaying && Application.isPlaying)
                        {
                            rainMistParticleSystem.Play();
                        }
                        var mistEmission = rainMistParticleSystem.emission;
                        mistEmission.rateOverTime = maxMistEmissionRate * intensity * qualityMultiplier;
                    }
                    else
                    {
                        var mistEmission = rainMistParticleSystem.emission;
                        mistEmission.rateOverTime = 0f;
                    }
                }
            }
            else
            {
                // Smooth cutoff: stop emitting immediately, let active particles finish falling
                var emission = rainParticleSystem.emission;
                emission.rateOverTime = 0f;

                if (rainMistParticleSystem != null)
                {
                    var mistEmission = rainMistParticleSystem.emission;
                    mistEmission.rateOverTime = 0f;
                }

                // If no particles remain, deactivate to free GPU rendering passes
                if (rainParticleSystem.particleCount == 0)
                {
                    needsPrewarmFill = true;
                    if (rainParticleSystem.gameObject.activeSelf)
                    {
                        if (Application.isPlaying)
                            rainParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                        rainParticleSystem.gameObject.SetActive(false);
                    }
                }

                if (rainMistParticleSystem != null && rainMistParticleSystem.particleCount == 0 && rainMistParticleSystem.gameObject.activeSelf)
                {
                    if (Application.isPlaying)
                        rainMistParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    rainMistParticleSystem.gameObject.SetActive(false);
                }
            }
        }
    }
}
