using System.Collections;
using UnityEngine;

namespace WeatherSystem
{
    [AddComponentMenu("Weather System/Weather Audio Controller")]
    public class WeatherAudioController : MonoBehaviour
    {
        [Header("AUDIO SOURCES (LOOPING)")]
        [Tooltip("Looping AudioSource for ambient rain/light rain.")]
        [SerializeField] private AudioSource rainAudioSource;

        [Tooltip("Looping AudioSource for heavy storm rain.")]
        [SerializeField] private AudioSource heavyRainAudioSource;

        [Tooltip("Looping AudioSource for ambient wind.")]
        [SerializeField] private AudioSource windAudioSource;

        [Tooltip("Looping AudioSource for winter/blizzard snow ambience.")]
        [SerializeField] private AudioSource snowAudioSource;

        [Header("THUNDER (DYNAMIC ONE-SHOT)")]
        [Tooltip("AudioSource for thunder claps.")]
        [SerializeField] private AudioSource thunderAudioSource;

        [Tooltip("Collection of thunder audio clips to randomly select from.")]
        [SerializeField] private AudioClip[] thunderClips;

        [Tooltip("Minimum seconds between thunder strikes during severe rain/storms.")]
        [Range(3f, 60f)]
        [SerializeField] private float minThunderInterval = 8f;

        [Tooltip("Maximum seconds between thunder strikes during severe rain/storms.")]
        [Range(5f, 120f)]
        [SerializeField] private float maxThunderInterval = 25f;

        [Tooltip("Rain intensity threshold required to trigger thunder events.")]
        [Range(0.4f, 1f)]
        [SerializeField] private float thunderRainThreshold = 0.65f;

        [Header("VOLUME SETTINGS")]
        [Tooltip("Master weather audio volume multiplier.")]
        [Range(0f, 1f)]
        [SerializeField] private float masterVolume = 1f;

        [Tooltip("Current target rain volume.")]
        [Range(0f, 1f)]
        [SerializeField] private float rainVolume = 0f;

        [Tooltip("Current target wind volume.")]
        [Range(0f, 1f)]
        [SerializeField] private float windVolume = 0f;

        [Tooltip("Current target snow volume.")]
        [Range(0f, 1f)]
        [SerializeField] private float snowVolume = 0f;

        [Header("COORDINATION")]
        [Tooltip("Optional environment controller to trigger lightning flashes synchronously with thunder.")]
        [SerializeField] private WeatherEnvironmentController environmentController;

        // Transition targets
        private float targetRainVolume = 0f;
        private float targetWindVolume = 0f;
        private float targetSnowVolume = 0f;

        // Current weather intensity context
        private float currentRainIntensity = 0f;
        private Coroutine thunderRoutine;

        public float MasterVolume => masterVolume;
        public float RainVolume => rainVolume;
        public float WindVolume => windVolume;
        public float SnowVolume => snowVolume;

        private void Awake()
        {
            SetupAudioSource(rainAudioSource);
            SetupAudioSource(heavyRainAudioSource);
            SetupAudioSource(windAudioSource);
            SetupAudioSource(snowAudioSource);

            if (thunderAudioSource != null)
            {
                thunderAudioSource.loop = false;
                thunderAudioSource.playOnAwake = false;
            }

            if (environmentController == null)
            {
                environmentController = GetComponentInParent<WeatherEnvironmentController>();
                if (environmentController == null)
                {
                    environmentController = FindFirstObjectByType<WeatherEnvironmentController>();
                }
            }

            targetRainVolume = rainVolume;
            targetWindVolume = windVolume;
            targetSnowVolume = snowVolume;
        }

        private void Start()
        {
            ApplyVolumes();
            thunderRoutine = StartCoroutine(ThunderSchedulerRoutine());
        }

        private void OnDisable()
        {
            if (thunderRoutine != null)
            {
                StopCoroutine(thunderRoutine);
                thunderRoutine = null;
            }
        }

        private void SetupAudioSource(AudioSource source)
        {
            if (source == null) return;
            source.loop = true;
            source.playOnAwake = false;
            source.volume = 0f;
            if (!source.isPlaying && source.clip != null)
            {
                source.Play();
            }
        }

        public void SetMasterVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
            ApplyVolumes();
        }

        public void SetRainVolume(float volume)
        {
            rainVolume = Mathf.Clamp01(volume);
            targetRainVolume = rainVolume;
            ApplyVolumes();
        }

        public void SetWindVolume(float volume)
        {
            windVolume = Mathf.Clamp01(volume);
            targetWindVolume = windVolume;
            ApplyVolumes();
        }

        public void SetSnowVolume(float volume)
        {
            snowVolume = Mathf.Clamp01(volume);
            targetSnowVolume = snowVolume;
            ApplyVolumes();
        }

        public void SetRainIntensityContext(float intensity)
        {
            currentRainIntensity = intensity;
        }

        public void SetTarget(WeatherPreset preset)
        {
            targetRainVolume = preset.rainAudioVolume;
            targetWindVolume = preset.windAudioVolume;
            targetSnowVolume = preset.snowAudioVolume;
            currentRainIntensity = preset.rainIntensity;
        }

        public void InterpolateTowardsTarget(float t)
        {
            rainVolume = Mathf.Lerp(rainVolume, targetRainVolume, t);
            windVolume = Mathf.Lerp(windVolume, targetWindVolume, t);
            snowVolume = Mathf.Lerp(snowVolume, targetSnowVolume, t);
            ApplyVolumes();
        }

        public void ApplyPresetInstant(WeatherPreset preset)
        {
            rainVolume = preset.rainAudioVolume;
            targetRainVolume = preset.rainAudioVolume;

            windVolume = preset.windAudioVolume;
            targetWindVolume = preset.windAudioVolume;

            snowVolume = preset.snowAudioVolume;
            targetSnowVolume = preset.snowAudioVolume;

            currentRainIntensity = preset.rainIntensity;
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            // Rain and Heavy Rain crossfade
            if (rainAudioSource != null)
            {
                float baseVol = Mathf.Clamp01(rainVolume * (1f - (currentRainIntensity > 0.5f ? (currentRainIntensity - 0.5f) * 1.5f : 0f)));
                UpdateSourceVolume(rainAudioSource, baseVol * masterVolume);
            }

            if (heavyRainAudioSource != null)
            {
                float heavyVol = currentRainIntensity > 0.4f ? Mathf.Clamp01((currentRainIntensity - 0.4f) / 0.6f) * rainVolume : 0f;
                UpdateSourceVolume(heavyRainAudioSource, heavyVol * masterVolume);
            }

            // Wind
            if (windAudioSource != null)
            {
                UpdateSourceVolume(windAudioSource, windVolume * masterVolume);
            }

            // Snow
            if (snowAudioSource != null)
            {
                UpdateSourceVolume(snowAudioSource, snowVolume * masterVolume);
            }
        }

        private void UpdateSourceVolume(AudioSource source, float vol)
        {
            if (source == null) return;

            source.volume = vol;
            if (vol > 0.001f)
            {
                if (!source.isPlaying && source.clip != null)
                {
                    source.Play();
                }
            }
            else
            {
                if (source.isPlaying)
                {
                    source.Pause();
                }
            }
        }

        private IEnumerator ThunderSchedulerRoutine()
        {
            while (true)
            {
                if (currentRainIntensity >= thunderRainThreshold && thunderClips != null && thunderClips.Length > 0 && thunderAudioSource != null)
                {
                    float waitTime = Random.Range(minThunderInterval, maxThunderInterval);
                    yield return new WaitForSeconds(waitTime);

                    // Re-check after wait in case weather changed
                    if (currentRainIntensity >= thunderRainThreshold)
                    {
                        PlayThunderStrike();
                    }
                }
                else
                {
                    yield return new WaitForSeconds(2f);
                }
            }
        }

        public void PlayThunderStrike()
        {
            if (thunderClips == null || thunderClips.Length == 0 || thunderAudioSource == null) return;

            // Trigger lightning flash right before thunder
            if (environmentController != null)
            {
                environmentController.TriggerLightningFlash(Random.Range(0.12f, 0.25f));
            }

            int randomIndex = Random.Range(0, thunderClips.Length);
            AudioClip clip = thunderClips[randomIndex];
            if (clip != null)
            {
                float thunderVol = Random.Range(0.7f, 1.0f) * masterVolume;
                thunderAudioSource.PlayOneShot(clip, thunderVol);
            }
        }
    }
}
