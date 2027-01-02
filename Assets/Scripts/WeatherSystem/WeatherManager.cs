// Central Weather Authority for Dynamic Weather System
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WeatherSystem
{
    [AddComponentMenu("Weather System/Weather Manager")]
    [ExecuteAlways]
    public class WeatherManager : MonoBehaviour
    {
        public static WeatherManager Instance { get; private set; }

        [Header("CURRENT WEATHER STATE")]
        [Tooltip("The current active weather category.")]
        [SerializeField] private WeatherType currentWeather = WeatherType.Sunny;

        [Tooltip("Transition duration in seconds when switching weather states.")]
        [Range(0.1f, 30f)]
        [SerializeField] private float transitionDuration = 5f;

        [Tooltip("Active graphics/simulation quality tier.")]
        [SerializeField] private WeatherQuality weatherQuality = WeatherQuality.High;

        [Header("SUB-CONTROLLERS (SERIALIZED REFERENCES)")]
        [SerializeField] private WeatherEnvironmentController environmentController;
        [SerializeField] private CloudController cloudController;
        [SerializeField] private RainController rainController;
        [SerializeField] private SnowController snowController;
        [SerializeField] private WeatherWindController windController;
        [SerializeField] private WeatherFogController fogController;
        [SerializeField] private WeatherAudioController audioController;

        // =========================================================================
        // CLOUD SEGMENT CONTROLS
        // =========================================================================
        [Header("☁️ CLOUD SEGMENT CONTROLS")]
        [Tooltip("Normalized cloud coverage [0 = Clear, 0.25 = Few, 0.5 = Partly Cloudy, 0.75 = Mostly Cloudy, 1.0 = Overcast].")]
        [Range(0f, 1f)]
        [SerializeField] private float cloudCoverage = 0.2f;

        [Tooltip("Normalized cloud density/thickness [0 = Thin/wispy, 1.0 = Opaque/dense].")]
        [Range(0f, 1f)]
        [SerializeField] private float cloudDensity = 0.3f;

        [Tooltip("Base speed multiplier for cloud movement.")]
        [Range(0f, 5f)]
        [SerializeField] private float cloudSpeed = 1f;

        [Tooltip("Master speed multiplier for visible cloud motion across the sky dome.")]
        [Range(0.1f, 10f)]
        [SerializeField] private float cloudMovementMultiplier = 2.0f;

        [Tooltip("Atmospheric tint color of the clouds.")]
        [SerializeField] private Color cloudColor = Color.white;

        [Tooltip("Automatically orient cloud movement direction with wind direction.")]
        [SerializeField] private bool cloudFollowWind = true;

        [Tooltip("Vertical altitude offset of the cloud dome relative to the camera.")]
        [SerializeField] private float cloudAltitudeOffset = 0f;

        // =========================================================================
        // RAIN SEGMENT CONTROLS
        // =========================================================================
        [Header("🌧️ RAIN SEGMENT CONTROLS")]
        [Tooltip("Normalized rain intensity [0 = Off, 0.25 = Light, 0.5 = Moderate, 0.75 = Heavy, 1.0 = Storm].")]
        [Range(0f, 1f)]
        [SerializeField] private float rainIntensity = 0f;

        [Tooltip("Maximum rain particle emission rate at intensity = 1.0.")]
        [SerializeField] private float rainMaxEmissionRate = 2000f;

        [Tooltip("Rain particle falling speed.")]
        [Range(10f, 80f)]
        [SerializeField] private float rainSpeed = 40f;

        [Tooltip("Rain particle size.")]
        [Range(0.02f, 1f)]
        [SerializeField] private float rainParticleSize = 0.25f;

        [Tooltip("Wind influence multiplier on falling rain angle.")]
        [Range(0f, 2f)]
        [SerializeField] private float rainWindInfluence = 0.8f;

        [Tooltip("Enable global shader ground wetness & puddles simulation.")]
        [SerializeField] private bool enableWetSurfaces = true;

        [Tooltip("Current surface wetness level [0, 1].")]
        [Range(0f, 1f)]
        [SerializeField] private float surfaceWetness = 0f;

        [Tooltip("Current surface puddle accumulation strength [0, 1].")]
        [Range(0f, 1f)]
        [SerializeField] private float puddleStrength = 0f;

        // =========================================================================
        // SNOW SEGMENT CONTROLS
        // =========================================================================
        [Header("❄️ SNOW SEGMENT CONTROLS")]
        [Tooltip("Normalized snow intensity [0 = Off, 0.25 = Light, 0.5 = Moderate, 0.75 = Heavy, 1.0 = Blizzard].")]
        [Range(0f, 1f)]
        [SerializeField] private float snowIntensity = 0f;

        [Tooltip("Maximum snow particle emission rate at intensity = 1.0.")]
        [SerializeField] private float snowMaxEmissionRate = 2500f;

        [Tooltip("Snow particle falling speed.")]
        [Range(1f, 20f)]
        [SerializeField] private float snowSpeed = 4.5f;

        [Tooltip("Snow particle size.")]
        [Range(0.05f, 1f)]
        [SerializeField] private float snowParticleSize = 0.2f;

        [Tooltip("Wind influence multiplier on falling snow drift.")]
        [Range(0f, 3f)]
        [SerializeField] private float snowWindInfluence = 1.8f;

        [Tooltip("Enable global shader snow accumulation on ground and surfaces.")]
        [SerializeField] private bool enableSnowAccumulation = true;

        [Tooltip("Current snow accumulation depth level [0, 1].")]
        [Range(0f, 1f)]
        [SerializeField] private float snowAccumulation = 0f;

        [Tooltip("Color tint of accumulated snow.")]
        [SerializeField] private Color snowColor = new Color(0.95f, 0.97f, 1f, 1f);

        // =========================================================================
        // WIND SEGMENT CONTROLS
        // =========================================================================
        [Header("💨 WIND SEGMENT CONTROLS")]
        [Tooltip("Normalized wind strength [0 = Calm, 1.0 = Gale/Storm].")]
        [Range(0f, 1f)]
        [SerializeField] private float windStrength = 0.2f;

        [Tooltip("Wind direction angle in degrees on XZ plane [0 = North/+Z, 90 = East/+X].")]
        [Range(0f, 360f)]
        [SerializeField] private float windDirectionAngle = 45f;

        [Tooltip("Enable continuous procedural wind gusts.")]
        [SerializeField] private bool enableWindGusts = true;

        [Tooltip("Maximum gust strength amplitude above base wind strength.")]
        [Range(0f, 1f)]
        [SerializeField] private float windGustAmplitude = 0.35f;

        // =========================================================================
        // FOG SEGMENT CONTROLS
        // =========================================================================
        [Header("🌫️ FOG SEGMENT CONTROLS")]
        [Tooltip("Normalized fog intensity [0 = Clear, 1.0 = Dense fog].")]
        [Range(0f, 1f)]
        [SerializeField] private float fogIntensity = 0.02f;

        [Tooltip("Color tint of the fog.")]
        [SerializeField] private Color fogColor = new Color(0.75f, 0.82f, 0.9f, 1f);

        // =========================================================================
        // LIGHTING & ENVIRONMENT SEGMENT CONTROLS
        // =========================================================================
        [Header("☀️ LIGHTING & SKYBOX SEGMENT CONTROLS")]
        [Tooltip("Directional sun/moon light intensity.")]
        [Range(0f, 3f)]
        [SerializeField] private float sunIntensity = 2.0f;

        [Tooltip("Direct sun light color.")]
        [SerializeField] private Color sunColor = new Color(1f, 0.96f, 0.88f, 1f);

        [Tooltip("Sun directional light rotation angles (Euler degrees).")]
        [SerializeField] private Vector3 sunEulerAngles = new Vector3(50f, -30f, 0f);

        [Tooltip("Ambient lighting intensity multiplier.")]
        [Range(0f, 2f)]
        [SerializeField] private float ambientIntensity = 1f;

        [Tooltip("Ambient sky/indirect color.")]
        [SerializeField] private Color ambientColor = new Color(0.6f, 0.7f, 0.85f, 1f);

        [Tooltip("Skybox exposure multiplier.")]
        [Range(0f, 2f)]
        [SerializeField] private float skyboxExposure = 1f;

        [Tooltip("Skybox tint color multiplier.")]
        [SerializeField] private Color skyboxTint = Color.white;

        // =========================================================================
        // AUDIO SEGMENT CONTROLS
        // =========================================================================
        [Header("🔊 AUDIO SEGMENT CONTROLS")]
        [Tooltip("Master weather sound volume multiplier.")]
        [Range(0f, 1f)]
        [SerializeField] private float masterAudioVolume = 1f;

        [Tooltip("Target rain audio volume.")]
        [Range(0f, 1f)]
        [SerializeField] private float rainAudioVolume = 0f;

        [Tooltip("Target wind audio volume.")]
        [Range(0f, 1f)]
        [SerializeField] private float windAudioVolume = 0.2f;

        [Tooltip("Target snow/winter ambience audio volume.")]
        [Range(0f, 1f)]
        [SerializeField] private float snowAudioVolume = 0f;

        // =========================================================================
        // PRESETS & RUNTIME STATUS
        // =========================================================================
        [Header("CONFIGURED PRESETS")]
        [Tooltip("Collection of user-configurable weather presets.")]
        [SerializeField] private List<WeatherPreset> presets = new List<WeatherPreset>();

        [Header("RUNTIME STATUS (READ ONLY)")]
        [SerializeField] private bool isTransitioning = false;
        [Range(0f, 1f)]
        [SerializeField] private float transitionProgress = 1f;
        [SerializeField] private string currentPresetName = "None";

        // Transition tracking
        private Coroutine activeTransitionRoutine;
        private WeatherPreset activeTargetPreset;

        // Public event delegates
        public event Action<WeatherType> OnWeatherChanged;
        public event Action<WeatherPreset> OnPresetChanged;
        public event Action<WeatherType, WeatherType, float> OnTransitionStarted;
        public event Action<float> OnTransitionProgress;
        public event Action<WeatherType> OnTransitionCompleted;
        public event Action<float> OnRainIntensityChanged;
        public event Action<float> OnSnowIntensityChanged;
        public event Action<float> OnCloudCoverageChanged;
        public event Action<Color> OnCloudColorChanged;
        public event Action<float> OnWindStrengthChanged;
        public event Action<float> OnFogIntensityChanged;
        public event Action<WeatherQuality> OnQualityChanged;

        // Public Properties - Status
        public WeatherType CurrentWeather => currentWeather;
        public WeatherQuality CurrentQuality => weatherQuality;
        public bool IsTransitioning => isTransitioning;
        public float TransitionProgress => transitionProgress;
        public float TransitionDuration => transitionDuration;
        public string CurrentPresetName => currentPresetName;

        // Public Properties - Cloud Segment
        public float CloudCoverage => cloudCoverage;
        public float CloudDensity => cloudDensity;
        public float CloudSpeed => cloudSpeed;
        public float CloudMovementMultiplier => cloudMovementMultiplier;
        public Color CloudColor => cloudColor;
        public bool CloudFollowWind => cloudFollowWind;
        public float CloudAltitudeOffset => cloudAltitudeOffset;

        // Public Properties - Rain Segment
        public float RainIntensity => rainIntensity;
        public float RainMaxEmissionRate => rainMaxEmissionRate;
        public float RainSpeed => rainSpeed;
        public float RainParticleSize => rainParticleSize;
        public float RainWindInfluence => rainWindInfluence;
        public bool EnableWetSurfaces => enableWetSurfaces;
        public float SurfaceWetness => surfaceWetness;
        public float PuddleStrength => puddleStrength;

        // Public Properties - Snow Segment
        public float SnowIntensity => snowIntensity;
        public float SnowMaxEmissionRate => snowMaxEmissionRate;
        public float SnowSpeed => snowSpeed;
        public float SnowParticleSize => snowParticleSize;
        public float SnowWindInfluence => snowWindInfluence;
        public bool EnableSnowAccumulation => enableSnowAccumulation;
        public float SnowAccumulation => snowAccumulation;
        public Color SnowColor => snowColor;

        // Public Properties - Wind Segment
        public float WindStrength => windStrength;
        public float WindDirectionAngle => windDirectionAngle;
        public bool EnableWindGusts => enableWindGusts;
        public float WindGustAmplitude => windGustAmplitude;

        // Public Properties - Fog Segment
        public float FogIntensity => fogIntensity;
        public Color FogColor => fogColor;

        // Public Properties - Lighting Segment
        public float SunIntensity => sunIntensity;
        public Color SunColor => sunColor;
        public Vector3 SunEulerAngles => sunEulerAngles;
        public float AmbientIntensity => ambientIntensity;
        public Color AmbientColor => ambientColor;
        public float SkyboxExposure => skyboxExposure;
        public Color SkyboxTint => skyboxTint;

        // Public Properties - Audio Segment
        public float MasterAudioVolume => masterAudioVolume;
        public float RainAudioVolume => rainAudioVolume;
        public float WindAudioVolume => windAudioVolume;
        public float SnowAudioVolume => snowAudioVolume;

        // Sub-controller references
        public WeatherEnvironmentController EnvironmentController => environmentController;
        public CloudController CloudController => cloudController;
        public RainController RainController => rainController;
        public SnowController SnowController => snowController;
        public WeatherWindController WindController => windController;
        public WeatherFogController FogController => fogController;
        public WeatherAudioController AudioController => audioController;
        public IReadOnlyList<WeatherPreset> Presets => presets;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying)
                {
                    Destroy(gameObject);
                    return;
                }
            }
            Instance = this;

            AutoWireControllers();
            EnsureDefaultPresets();
        }

        private void Start()
        {
            AutoWireControllers();
            ApplyQualityToAll(weatherQuality);

            if (currentWeather != WeatherType.Snow)
            {
                snowIntensity = 0f;
                if (snowController != null) snowController.StopSnow();
            }

            if (Application.isPlaying)
            {
                WeatherPreset initialPreset = GetPresetForWeather(currentWeather);
                if (initialPreset != null)
                {
                    ApplyPresetInstant(initialPreset);
                }
                else
                {
                    ApplyAllSegmentSettings();
                }
            }
            else
            {
                ApplyAllSegmentSettings();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnValidate()
        {
            AutoWireControllers();
            ApplyAllSegmentSettings();
        }

        public void AutoWireControllers()
        {
            if (environmentController == null) environmentController = GetComponentInChildren<WeatherEnvironmentController>();
            if (cloudController == null) cloudController = GetComponentInChildren<CloudController>();
            if (rainController == null) rainController = GetComponentInChildren<RainController>();
            if (snowController == null) snowController = GetComponentInChildren<SnowController>();
            if (windController == null) windController = GetComponentInChildren<WeatherWindController>();
            if (fogController == null) fogController = GetComponentInChildren<WeatherFogController>();
            if (audioController == null) audioController = GetComponentInChildren<WeatherAudioController>();
        }

        private void EnsureDefaultPresets()
        {
            if (presets == null || presets.Count == 0)
            {
                presets = new List<WeatherPreset>
                {
                    WeatherPreset.CreateSunny(),
                    WeatherPreset.CreatePartlyCloudy(),
                    WeatherPreset.CreateOvercast(),
                    WeatherPreset.CreateLightRain(),
                    WeatherPreset.CreateHeavyRain(),
                    WeatherPreset.CreateStorm(),
                    WeatherPreset.CreateLightSnow(),
                    WeatherPreset.CreateHeavySnow(),
                    WeatherPreset.CreateBlizzard()
                };
            }
        }

        // =========================================================================
        // MASTER CENTRAL SEGMENT APPLICATION
        // =========================================================================

        /// <summary>
        /// Pushes all current serialized segment properties directly to their respective sub-controllers.
        /// Works seamlessly both in Edit Mode (scene preview) and at Runtime.
        /// </summary>
        [ContextMenu("Apply All Segment Settings Now")]
        public void ApplyAllSegmentSettings()
        {
            // 1. Cloud Segment
            if (cloudController != null)
            {
                cloudController.SetCloudCoverage(cloudCoverage);
                cloudController.SetCloudDensity(cloudDensity);
                cloudController.SetCloudSpeed(cloudSpeed);
                cloudController.SetMovementSpeedMultiplier(cloudMovementMultiplier);
                cloudController.SetCloudColor(cloudColor);
                cloudController.SetFollowWindDirection(cloudFollowWind);
                cloudController.SetCloudAltitudeOffset(cloudAltitudeOffset);
            }

            // 2. Rain Segment
            if (rainController != null)
            {
                rainController.SetRainIntensity(rainIntensity);
                rainController.SetMaxEmissionRate(rainMaxEmissionRate);
                rainController.SetBaseRainSpeed(rainSpeed);
                rainController.SetRainParticleSize(rainParticleSize);
                rainController.SetWindInfluence(rainWindInfluence);
                rainController.SetEnableWetSurfaces(enableWetSurfaces);
                rainController.SetWetness(surfaceWetness);
                rainController.SetPuddleStrength(puddleStrength);
            }

            // 3. Snow Segment
            if (snowController != null)
            {
                snowController.SetSnowIntensity(snowIntensity);
                snowController.SetMaxEmissionRate(snowMaxEmissionRate);
                snowController.SetBaseSnowSpeed(snowSpeed);
                snowController.SetSnowParticleSize(snowParticleSize);
                snowController.SetWindInfluence(snowWindInfluence);
                snowController.SetEnableSnowAccumulation(enableSnowAccumulation);
                snowController.SetSnowAccumulation(snowAccumulation);
                snowController.SetSnowColor(snowColor);
            }

            // 4. Wind Segment
            if (windController != null)
            {
                windController.SetWindStrength(windStrength);
                windController.SetWindDirection(windDirectionAngle);
                windController.SetEnableGusts(enableWindGusts);
                windController.SetGustAmplitude(windGustAmplitude);
            }

            // 5. Fog Segment
            if (fogController != null)
            {
                fogController.SetFogColor(fogColor);
                fogController.SetTarget(fogIntensity, fogColor);
                fogController.InterpolateTowardsTarget(1f);
            }

            // 6. Lighting / Environment Segment
            if (environmentController != null)
            {
                environmentController.SetSunIntensity(sunIntensity);
                environmentController.SetSunColor(sunColor);
                environmentController.SetSunEulerAngles(sunEulerAngles);
                environmentController.SetAmbientIntensity(ambientIntensity);
                environmentController.SetAmbientColor(ambientColor);
                environmentController.SetSkyboxExposure(skyboxExposure);
                environmentController.SetSkyboxTint(skyboxTint);
            }

            // 7. Audio Segment (if audio is active)
            if (audioController != null)
            {
                audioController.SetMasterVolume(masterAudioVolume);
                audioController.SetRainVolume(rainAudioVolume);
                audioController.SetWindVolume(windAudioVolume);
                audioController.SetSnowVolume(snowAudioVolume);
                audioController.SetRainIntensityContext(rainIntensity);
            }
        }

        // =========================================================================
        // PUBLIC SETTERS - CLOUDS
        // =========================================================================

        public void SetCloudCoverage(float value)
        {
            cloudCoverage = Mathf.Clamp01(value);
            if (cloudController != null) cloudController.SetCloudCoverage(cloudCoverage);
            OnCloudCoverageChanged?.Invoke(cloudCoverage);
        }

        public void SetCloudDensity(float value)
        {
            cloudDensity = Mathf.Clamp01(value);
            if (cloudController != null) cloudController.SetCloudDensity(cloudDensity);
        }

        public void SetCloudSpeed(float value)
        {
            cloudSpeed = Mathf.Max(0f, value);
            if (cloudController != null) cloudController.SetCloudSpeed(cloudSpeed);
        }

        public void SetCloudMovementMultiplier(float value)
        {
            cloudMovementMultiplier = Mathf.Max(0.1f, value);
            if (cloudController != null) cloudController.SetMovementSpeedMultiplier(cloudMovementMultiplier);
        }

        public void SetCloudColor(Color color)
        {
            cloudColor = color;
            if (cloudController != null) cloudController.SetCloudColor(color);
            OnCloudColorChanged?.Invoke(color);
        }

        public void SetCloudFollowWind(bool follow)
        {
            cloudFollowWind = follow;
            if (cloudController != null) cloudController.SetFollowWindDirection(follow);
        }

        public void SetCloudAltitudeOffset(float offset)
        {
            cloudAltitudeOffset = offset;
            if (cloudController != null) cloudController.SetCloudAltitudeOffset(offset);
        }

        // =========================================================================
        // PUBLIC SETTERS - RAIN & WET SURFACES
        // =========================================================================

        public void SetRainIntensity(float value)
        {
            if (value > 0.01f && activeTransitionRoutine != null)
            {
                StopCoroutine(activeTransitionRoutine);
                activeTransitionRoutine = null;
                isTransitioning = false;
            }

            rainIntensity = Mathf.Clamp01(value);
            if (rainController != null) rainController.SetRainIntensity(rainIntensity);
            if (audioController != null)
            {
                audioController.SetRainIntensityContext(rainIntensity);
                audioController.SetRainVolume(rainIntensity);
            }

            if (rainIntensity > 0.01f && currentWeather != WeatherType.Rain)
            {
                currentWeather = WeatherType.Rain;
                OnWeatherChanged?.Invoke(currentWeather);
            }
            else if (rainIntensity <= 0.001f && snowIntensity <= 0.001f && currentWeather == WeatherType.Rain)
            {
                currentWeather = WeatherType.Sunny;
                OnWeatherChanged?.Invoke(currentWeather);
            }

            OnRainIntensityChanged?.Invoke(rainIntensity);
        }

        public void SetRainMaxEmissionRate(float rate)
        {
            rainMaxEmissionRate = Mathf.Max(0f, rate);
            if (rainController != null) rainController.SetMaxEmissionRate(rainMaxEmissionRate);
        }

        public void SetBaseRainSpeed(float speed)
        {
            rainSpeed = Mathf.Clamp(speed, 10f, 80f);
            if (rainController != null) rainController.SetBaseRainSpeed(rainSpeed);
        }

        public void SetRainParticleSize(float size)
        {
            rainParticleSize = Mathf.Clamp(size, 0.02f, 1f);
            if (rainController != null) rainController.SetRainParticleSize(rainParticleSize);
        }

        public void SetRainWindInfluence(float influence)
        {
            rainWindInfluence = Mathf.Clamp(influence, 0f, 2f);
            if (rainController != null) rainController.SetWindInfluence(rainWindInfluence);
        }

        public void SetSurfaceWetness(float wet)
        {
            surfaceWetness = Mathf.Clamp01(wet);
            if (rainController != null) rainController.SetWetness(surfaceWetness);
        }

        public void SetPuddleStrength(float strength)
        {
            puddleStrength = Mathf.Clamp01(strength);
            if (rainController != null) rainController.SetPuddleStrength(puddleStrength);
        }

        public void SetEnableWetSurfaces(bool enable)
        {
            enableWetSurfaces = enable;
            if (rainController != null) rainController.SetEnableWetSurfaces(enable);
        }

        // =========================================================================
        // PUBLIC SETTERS - SNOW & ACCUMULATION
        // =========================================================================

        public void SetSnowIntensity(float value)
        {
            snowIntensity = Mathf.Clamp01(value);
            if (snowController != null) snowController.SetSnowIntensity(snowIntensity);
            if (audioController != null)
            {
                audioController.SetSnowVolume(snowIntensity);
            }

            if (snowIntensity > 0.01f && currentWeather != WeatherType.Snow)
            {
                currentWeather = WeatherType.Snow;
                OnWeatherChanged?.Invoke(currentWeather);
            }
            else if (snowIntensity <= 0.001f && rainIntensity <= 0.001f && currentWeather == WeatherType.Snow)
            {
                currentWeather = WeatherType.Sunny;
                OnWeatherChanged?.Invoke(currentWeather);
            }

            OnSnowIntensityChanged?.Invoke(snowIntensity);
        }

        public void SetSnowMaxEmissionRate(float rate)
        {
            snowMaxEmissionRate = Mathf.Max(0f, rate);
            if (snowController != null) snowController.SetMaxEmissionRate(snowMaxEmissionRate);
        }

        public void SetBaseSnowSpeed(float speed)
        {
            snowSpeed = Mathf.Clamp(speed, 1f, 20f);
            if (snowController != null) snowController.SetBaseSnowSpeed(snowSpeed);
        }

        public void SetSnowParticleSize(float size)
        {
            snowParticleSize = Mathf.Clamp(size, 0.05f, 1f);
            if (snowController != null) snowController.SetSnowParticleSize(snowParticleSize);
        }

        public void SetSnowWindInfluence(float influence)
        {
            snowWindInfluence = Mathf.Clamp(influence, 0f, 3f);
            if (snowController != null) snowController.SetWindInfluence(snowWindInfluence);
        }

        public void SetSnowAccumulation(float accum)
        {
            snowAccumulation = Mathf.Clamp01(accum);
            if (snowController != null) snowController.SetSnowAccumulation(snowAccumulation);
        }

        public void SetSnowColor(Color color)
        {
            snowColor = color;
            if (snowController != null) snowController.SetSnowColor(snowColor);
        }

        public void SetEnableSnowAccumulation(bool enable)
        {
            enableSnowAccumulation = enable;
            if (snowController != null) snowController.SetEnableSnowAccumulation(enable);
        }

        // =========================================================================
        // PUBLIC SETTERS - WIND
        // =========================================================================

        public void SetWindStrength(float value)
        {
            windStrength = Mathf.Clamp01(value);
            if (windController != null) windController.SetWindStrength(windStrength);
            if (audioController != null) audioController.SetWindVolume(windStrength);
            OnWindStrengthChanged?.Invoke(windStrength);
        }

        public void SetWindDirection(float angleDegrees)
        {
            windDirectionAngle = Mathf.Repeat(angleDegrees, 360f);
            if (windController != null) windController.SetWindDirection(windDirectionAngle);
        }

        public void SetWindGusts(bool enable, float amplitude = 0.35f)
        {
            enableWindGusts = enable;
            windGustAmplitude = Mathf.Clamp01(amplitude);
            if (windController != null)
            {
                windController.SetEnableGusts(enable);
                windController.SetGustAmplitude(windGustAmplitude);
            }
        }

        // =========================================================================
        // PUBLIC SETTERS - FOG
        // =========================================================================

        public void SetFogIntensity(float value)
        {
            fogIntensity = Mathf.Clamp01(value);
            if (fogController != null)
            {
                fogController.SetTarget(fogIntensity, fogColor);
                fogController.InterpolateTowardsTarget(1f);
            }
            OnFogIntensityChanged?.Invoke(fogIntensity);
        }

        public void SetFogColor(Color color)
        {
            fogColor = color;
            if (fogController != null) fogController.SetFogColor(color);
        }

        // =========================================================================
        // PUBLIC SETTERS - LIGHTING & ENVIRONMENT
        // =========================================================================

        public void SetSunIntensity(float value)
        {
            sunIntensity = 2.0f;
            if (environmentController != null) environmentController.SetSunIntensity(2.0f);
        }

        public void SetSunColor(Color color)
        {
            sunColor = color;
            if (environmentController != null) environmentController.SetSunColor(sunColor);
        }

        public void SetSunEulerAngles(Vector3 angles)
        {
            sunEulerAngles = angles;
            if (environmentController != null) environmentController.SetSunEulerAngles(sunEulerAngles);
        }

        public void SetAmbientIntensity(float value)
        {
            ambientIntensity = Mathf.Max(0f, value);
            if (environmentController != null) environmentController.SetAmbientIntensity(ambientIntensity);
        }

        public void SetAmbientColor(Color color)
        {
            ambientColor = color;
            if (environmentController != null) environmentController.SetAmbientColor(ambientColor);
        }

        public void SetSkyboxExposure(float value)
        {
            skyboxExposure = Mathf.Max(0f, value);
            if (environmentController != null) environmentController.SetSkyboxExposure(skyboxExposure);
        }

        public void SetSkyboxTint(Color tint)
        {
            skyboxTint = tint;
            if (environmentController != null) environmentController.SetSkyboxTint(skyboxTint);
        }

        // =========================================================================
        // PUBLIC SETTERS - AUDIO
        // =========================================================================

        public void SetMasterAudioVolume(float volume)
        {
            masterAudioVolume = Mathf.Clamp01(volume);
            if (audioController != null) audioController.SetMasterVolume(masterAudioVolume);
        }

        public void SetRainAudioVolume(float volume)
        {
            rainAudioVolume = Mathf.Clamp01(volume);
            if (audioController != null) audioController.SetRainVolume(rainAudioVolume);
        }

        public void SetWindAudioVolume(float volume)
        {
            windAudioVolume = Mathf.Clamp01(volume);
            if (audioController != null) audioController.SetWindVolume(windAudioVolume);
        }

        public void SetSnowAudioVolume(float volume)
        {
            snowAudioVolume = Mathf.Clamp01(volume);
            if (audioController != null) audioController.SetSnowVolume(snowAudioVolume);
        }

        // =========================================================================
        // WEATHER STATE & PRESET WORKFLOW
        // =========================================================================

        public void SetWeather(WeatherType weatherType)
        {
            SetWeather(weatherType, transitionDuration);
        }

        public void SetWeather(WeatherType weatherType, float duration)
        {
            if (weatherType != WeatherType.Snow)
            {
                snowIntensity = 0f;
                if (snowController != null) snowController.StopSnow();
            }

            WeatherPreset preset = GetPresetForWeather(weatherType);
            if (preset != null)
            {
                TransitionToPreset(preset, duration);
            }
            else
            {
                Debug.LogWarning($"[WeatherManager] No preset found for weather type {weatherType}");
            }
        }

        public void SetPreset(WeatherPreset preset)
        {
            if (preset == null) return;
            TransitionToPreset(preset, preset.transitionDuration > 0f ? preset.transitionDuration : transitionDuration);
        }

        public void SetPresetByName(string presetName)
        {
            for (int i = 0; i < presets.Count; i++)
            {
                if (string.Equals(presets[i].presetName, presetName, StringComparison.OrdinalIgnoreCase))
                {
                    SetPreset(presets[i]);
                    return;
                }
            }
            Debug.LogWarning($"[WeatherManager] Preset with name '{presetName}' not found.");
        }

        public void SetWeatherTransitionDuration(float duration)
        {
            transitionDuration = Mathf.Max(0.1f, duration);
        }

        public void SetWeatherQuality(WeatherQuality quality)
        {
            weatherQuality = quality;
            ApplyQualityToAll(quality);
            OnQualityChanged?.Invoke(quality);
        }

        public void TransitionToPreset(WeatherPreset targetPreset, float duration)
        {
            if (targetPreset == null) return;

            WeatherType previousWeather = currentWeather;
            activeTargetPreset = targetPreset;
            currentWeather = targetPreset.weatherType;
            currentPresetName = targetPreset.presetName;

            if (activeTransitionRoutine != null)
            {
                StopCoroutine(activeTransitionRoutine);
                activeTransitionRoutine = null;
            }

            // Sync targets on all sub-controllers
            if (environmentController != null) environmentController.SetTarget(targetPreset);
            if (cloudController != null) cloudController.SetTarget(targetPreset);
            if (rainController != null) rainController.SetTarget(targetPreset);
            if (snowController != null) snowController.SetTarget(targetPreset);
            if (windController != null) windController.SetTargetWind(targetPreset.windStrength, targetPreset.windDirectionAngle);
            if (fogController != null) fogController.SetTarget(targetPreset.fogIntensity, targetPreset.fogColor);
            if (audioController != null) audioController.SetTarget(targetPreset);

            if (Application.isPlaying)
            {
                activeTransitionRoutine = StartCoroutine(TransitionRoutine(previousWeather, targetPreset, duration));
            }
            else
            {
                ApplyPresetInstant(targetPreset);
            }
        }

        private IEnumerator TransitionRoutine(WeatherType fromWeather, WeatherPreset toPreset, float duration)
        {
            isTransitioning = true;
            transitionProgress = 0f;
            float elapsed = 0f;
            float safeDuration = Mathf.Max(0.01f, duration);

            OnWeatherChanged?.Invoke(currentWeather);
            OnPresetChanged?.Invoke(toPreset);
            OnTransitionStarted?.Invoke(fromWeather, currentWeather, safeDuration);

            // Snapshot starting values
            float startRain = rainIntensity;
            float startSnow = snowIntensity;
            float startCloudCov = cloudCoverage;
            float startCloudDen = cloudDensity;
            float startCloudSpd = cloudSpeed;
            Color startCloudCol = cloudColor;
            float startWindStr = windStrength;
            float startWindAng = windDirectionAngle;
            float startFogInt = fogIntensity;
            Color startFogCol = fogColor;
            float startSunInt = sunIntensity;
            Color startSunCol = sunColor;
            Vector3 startSunEuler = sunEulerAngles;
            float startAmbInt = ambientIntensity;
            Color startAmbCol = ambientColor;
            float startSkyExp = skyboxExposure;
            Color startSkyTint = skyboxTint;
            float startWet = surfaceWetness;
            float startPuddle = puddleStrength;
            float startSnowAcc = snowAccumulation;
            float startRainVol = rainAudioVolume;
            float startWindVol = windAudioVolume;
            float startSnowVol = snowAudioVolume;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                float smoothT = t * t * (3f - 2f * t); // Smoothstep
                transitionProgress = smoothT;

                // Sub-controllers interpolation
                if (environmentController != null) environmentController.InterpolateTowardsTarget(smoothT);
                if (cloudController != null) cloudController.InterpolateTowardsTarget(smoothT);
                if (rainController != null) rainController.InterpolateTowardsTarget(smoothT);
                if (snowController != null) snowController.InterpolateTowardsTarget(smoothT);
                if (windController != null) windController.InterpolateTowardsTarget(smoothT);
                if (fogController != null) fogController.InterpolateTowardsTarget(smoothT);
                if (audioController != null) audioController.InterpolateTowardsTarget(smoothT);

                // Update manager serialized fields so Inspector stays live
                rainIntensity = Mathf.Lerp(startRain, toPreset.rainIntensity, smoothT);
                snowIntensity = Mathf.Lerp(startSnow, toPreset.snowIntensity, smoothT);
                cloudCoverage = Mathf.Lerp(startCloudCov, toPreset.cloudCoverage, smoothT);
                cloudDensity = Mathf.Lerp(startCloudDen, toPreset.cloudDensity, smoothT);
                cloudSpeed = Mathf.Lerp(startCloudSpd, toPreset.cloudSpeed, smoothT);
                cloudColor = Color.Lerp(startCloudCol, toPreset.cloudColor, smoothT);
                windStrength = Mathf.Lerp(startWindStr, toPreset.windStrength, smoothT);
                windDirectionAngle = Mathf.LerpAngle(startWindAng, toPreset.windDirectionAngle, smoothT);
                fogIntensity = Mathf.Lerp(startFogInt, toPreset.fogIntensity, smoothT);
                fogColor = Color.Lerp(startFogCol, toPreset.fogColor, smoothT);
                sunIntensity = 2.0f;
                sunColor = Color.Lerp(startSunCol, toPreset.sunColor, smoothT);
                sunEulerAngles = Vector3.Lerp(startSunEuler, toPreset.sunEulerAngles, smoothT);
                ambientIntensity = Mathf.Lerp(startAmbInt, toPreset.ambientIntensity, smoothT);
                ambientColor = Color.Lerp(startAmbCol, toPreset.ambientColor, smoothT);
                skyboxExposure = Mathf.Lerp(startSkyExp, toPreset.skyboxExposure, smoothT);
                skyboxTint = Color.Lerp(startSkyTint, toPreset.skyboxTint, smoothT);
                surfaceWetness = Mathf.Lerp(startWet, toPreset.wetnessTarget, smoothT);
                puddleStrength = Mathf.Lerp(startPuddle, toPreset.puddleTarget, smoothT);
                snowAccumulation = Mathf.Lerp(startSnowAcc, toPreset.snowAccumulationTarget, smoothT);
                rainAudioVolume = Mathf.Lerp(startRainVol, toPreset.rainAudioVolume, smoothT);
                windAudioVolume = Mathf.Lerp(startWindVol, toPreset.windAudioVolume, smoothT);
                snowAudioVolume = Mathf.Lerp(startSnowVol, toPreset.snowAudioVolume, smoothT);

                OnTransitionProgress?.Invoke(smoothT);
                yield return null;
            }

            // Snap accurately to target preset
            ApplyPresetInstant(toPreset);

            isTransitioning = false;
            transitionProgress = 1f;
            activeTransitionRoutine = null;

            OnTransitionProgress?.Invoke(1f);
            OnTransitionCompleted?.Invoke(currentWeather);
        }

        public void ApplyPresetInstant(WeatherPreset preset)
        {
            if (preset == null) return;

            currentWeather = preset.weatherType;
            currentPresetName = preset.presetName;

            // Sync all serialized manager fields
            cloudCoverage = preset.cloudCoverage;
            cloudDensity = preset.cloudDensity;
            cloudSpeed = preset.cloudSpeed;
            cloudColor = preset.cloudColor;

            rainIntensity = preset.rainIntensity;
            surfaceWetness = preset.wetnessTarget;
            puddleStrength = preset.puddleTarget;

            snowIntensity = preset.snowIntensity;
            snowAccumulation = preset.snowAccumulationTarget;

            windStrength = preset.windStrength;
            windDirectionAngle = preset.windDirectionAngle;

            fogIntensity = preset.fogIntensity;
            fogColor = preset.fogColor;

            sunIntensity = 2.0f;
            sunColor = preset.sunColor;
            sunEulerAngles = preset.sunEulerAngles;
            ambientIntensity = preset.ambientIntensity;
            ambientColor = preset.ambientColor;
            skyboxExposure = preset.skyboxExposure;
            skyboxTint = preset.skyboxTint;

            rainAudioVolume = preset.rainAudioVolume;
            windAudioVolume = preset.windAudioVolume;
            snowAudioVolume = preset.snowAudioVolume;

            // Forward to sub-controllers
            if (environmentController != null) environmentController.ApplyPresetInstant(preset);
            if (cloudController != null) cloudController.ApplyPresetInstant(preset);
            if (rainController != null) rainController.ApplyPresetInstant(preset);
            if (snowController != null) snowController.ApplyPresetInstant(preset);
            if (windController != null) windController.ApplyPresetInstant(preset);
            if (fogController != null) fogController.ApplyPresetInstant(preset);
            if (audioController != null) audioController.ApplyPresetInstant(preset);

            // Fire events
            OnWeatherChanged?.Invoke(currentWeather);
            OnPresetChanged?.Invoke(preset);
            OnRainIntensityChanged?.Invoke(rainIntensity);
            OnSnowIntensityChanged?.Invoke(snowIntensity);
            OnCloudCoverageChanged?.Invoke(cloudCoverage);
            OnWindStrengthChanged?.Invoke(windStrength);
            OnFogIntensityChanged?.Invoke(fogIntensity);
        }

        private void ApplyQualityToAll(WeatherQuality quality)
        {
            if (rainController != null) rainController.SetQuality(quality);
            if (snowController != null) snowController.SetQuality(quality);
            if (cloudController != null) cloudController.SetQuality(quality);
            if (fogController != null) fogController.SetQuality(quality);
        }

        public WeatherPreset GetPresetForWeather(WeatherType type)
        {
            for (int i = 0; i < presets.Count; i++)
            {
                if (presets[i] != null && presets[i].weatherType == type)
                {
                    return presets[i];
                }
            }

            switch (type)
            {
                case WeatherType.Rain: return WeatherPreset.CreateLightRain();
                case WeatherType.Snow: return WeatherPreset.CreateLightSnow();
                case WeatherType.Sunny:
                default:
                    return WeatherPreset.CreateSunny();
            }
        }
    }
}
