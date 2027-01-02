using UnityEngine;

namespace WeatherSystem
{
    public enum WeatherType
    {
        Sunny,
        PartlyCloudy,
        Overcast,
        Rain,
        Storm,
        Snow
    }

    public enum WeatherQuality
    {
        Low,
        Medium,
        High
    }

    [CreateAssetMenu(fileName = "WeatherPreset", menuName = "Weather System/Weather Preset")]
    public class WeatherPreset : ScriptableObject
    {
        [Header("Identity")]
        public string presetName = "Sunny";
        public WeatherType weatherType = WeatherType.Sunny;
        public float transitionDuration = 4f;

        [Header("Clouds & Sky")]
        [Range(0f, 1f)] public float cloudCoverage = 0.2f;
        [Range(0f, 1f)] public float cloudDensity = 0.3f;
        [Range(0f, 5f)] public float cloudSpeed = 1f;
        public Color cloudColor = Color.white;
        public Color skyZenithColor = new Color(0.18f, 0.42f, 0.78f, 1f);
        public Color skyHorizonColor = new Color(0.62f, 0.78f, 0.94f, 1f);
        public Color skyGroundColor = new Color(0.28f, 0.30f, 0.34f, 1f);
        [Range(0f, 3f)] public float skyExposure = 1f;
        public Material skyboxMaterial;
        public Color skyboxTint = Color.white;
        [Range(0f, 2f)] public float skyboxExposure = 1f;

        [Header("Rain")]
        [Range(0f, 1f)] public float rainIntensity = 0f;
        [Range(0f, 1f)] public float wetnessTarget = 0f;
        [Range(0f, 1f)] public float puddleTarget = 0f;

        [Header("Snow")]
        [Range(0f, 1f)] public float snowIntensity = 0f;
        [Range(0f, 1f)] public float snowAccumulationTarget = 0f;

        [Header("Wind")]
        [Range(0f, 1f)] public float windStrength = 0.2f;
        [Range(0f, 360f)] public float windDirectionAngle = 45f;

        [Header("Fog")]
        [Range(0f, 1f)] public float fogIntensity = 0.02f;
        public Color fogColor = new Color(0.75f, 0.82f, 0.90f, 1f);

        [Header("Lighting")]
        [Range(0f, 3f)] public float sunIntensity = 1.2f;
        public Color sunColor = new Color(1f, 0.96f, 0.88f, 1f);
        public Vector3 sunEulerAngles = new Vector3(50f, -30f, 0f);
        [Range(0f, 2f)] public float ambientIntensity = 1f;
        public Color ambientColor = new Color(0.6f, 0.7f, 0.85f, 1f);

        [Header("Audio")]
        [Range(0f, 1f)] public float rainAudioVolume = 0f;
        [Range(0f, 1f)] public float windAudioVolume = 0.1f;
        [Range(0f, 1f)] public float snowAudioVolume = 0f;

        private static WeatherPreset Make(string name, WeatherType type)
        {
            var p = CreateInstance<WeatherPreset>();
            p.name = name;
            p.presetName = name;
            p.weatherType = type;
            return p;
        }

        public static WeatherPreset CreateSunny()
        {
            var p = Make("Sunny", WeatherType.Sunny);
            p.cloudCoverage = 0.15f;
            p.cloudDensity = 0.2f;
            p.fogIntensity = 0f;
            p.sunIntensity = 1.2f;
            p.ambientIntensity = 1f;
            return p;
        }

        public static WeatherPreset CreatePartlyCloudy()
        {
            var p = Make("Partly Cloudy", WeatherType.PartlyCloudy);
            p.cloudCoverage = 0.45f;
            p.cloudDensity = 0.45f;
            p.fogIntensity = 0.03f;
            p.sunIntensity = 1.0f;
            p.windStrength = 0.25f;
            return p;
        }

        public static WeatherPreset CreateOvercast()
        {
            var p = Make("Overcast", WeatherType.Overcast);
            p.cloudCoverage = 0.85f;
            p.cloudDensity = 0.8f;
            p.cloudColor = new Color(0.75f, 0.78f, 0.82f, 1f);
            p.fogIntensity = 0.12f;
            p.fogColor = new Color(0.65f, 0.70f, 0.76f, 1f);
            p.sunIntensity = 0.55f;
            p.ambientIntensity = 0.75f;
            return p;
        }

        public static WeatherPreset CreateLightRain()
        {
            var p = Make("Light Rain", WeatherType.Rain);
            p.cloudCoverage = 0.8f;
            p.cloudDensity = 0.75f;
            p.cloudColor = new Color(0.65f, 0.70f, 0.76f, 1f);
            p.rainIntensity = 0.35f;
            p.wetnessTarget = 0.5f;
            p.puddleTarget = 0.2f;
            p.windStrength = 0.35f;
            p.fogIntensity = 0.18f;
            p.fogColor = new Color(0.55f, 0.60f, 0.68f, 1f);
            p.sunIntensity = 0.45f;
            p.rainAudioVolume = 0.4f;
            p.windAudioVolume = 0.25f;
            return p;
        }

        public static WeatherPreset CreateHeavyRain()
        {
            var p = Make("Heavy Rain", WeatherType.Rain);
            p.cloudCoverage = 0.95f;
            p.cloudDensity = 0.9f;
            p.cloudColor = new Color(0.45f, 0.50f, 0.56f, 1f);
            p.rainIntensity = 0.85f;
            p.wetnessTarget = 0.9f;
            p.puddleTarget = 0.7f;
            p.windStrength = 0.65f;
            p.fogIntensity = 0.45f;
            p.fogColor = new Color(0.40f, 0.44f, 0.50f, 1f);
            p.sunIntensity = 0.25f;
            p.ambientIntensity = 0.55f;
            p.rainAudioVolume = 0.85f;
            p.windAudioVolume = 0.5f;
            return p;
        }

        public static WeatherPreset CreateStorm()
        {
            var p = Make("Storm", WeatherType.Storm);
            p.cloudCoverage = 1.0f;
            p.cloudDensity = 1.0f;
            p.cloudColor = new Color(0.32f, 0.35f, 0.42f, 1f);
            p.rainIntensity = 1.0f;
            p.wetnessTarget = 1.0f;
            p.puddleTarget = 1.0f;
            p.windStrength = 0.9f;
            p.fogIntensity = 0.7f;
            p.fogColor = new Color(0.28f, 0.31f, 0.36f, 1f);
            p.sunIntensity = 0.15f;
            p.ambientIntensity = 0.4f;
            p.rainAudioVolume = 1.0f;
            p.windAudioVolume = 0.8f;
            return p;
        }

        public static WeatherPreset CreateLightSnow()
        {
            var p = Make("Light Snow", WeatherType.Snow);
            p.cloudCoverage = 0.8f;
            p.cloudDensity = 0.7f;
            p.snowIntensity = 0.35f;
            p.snowAccumulationTarget = 0.4f;
            p.windStrength = 0.3f;
            p.fogIntensity = 0.2f;
            p.sunIntensity = 0.6f;
            p.snowAudioVolume = 0.35f;
            return p;
        }

        public static WeatherPreset CreateHeavySnow()
        {
            var p = Make("Heavy Snow", WeatherType.Snow);
            p.cloudCoverage = 0.95f;
            p.cloudDensity = 0.9f;
            p.snowIntensity = 0.8f;
            p.snowAccumulationTarget = 0.85f;
            p.windStrength = 0.6f;
            p.fogIntensity = 0.5f;
            p.sunIntensity = 0.35f;
            p.snowAudioVolume = 0.7f;
            return p;
        }

        public static WeatherPreset CreateBlizzard()
        {
            var p = Make("Blizzard", WeatherType.Snow);
            p.cloudCoverage = 1.0f;
            p.cloudDensity = 1.0f;
            p.snowIntensity = 1.0f;
            p.snowAccumulationTarget = 1.0f;
            p.windStrength = 1.0f;
            p.fogIntensity = 0.85f;
            p.sunIntensity = 0.2f;
            p.snowAudioVolume = 1.0f;
            p.windAudioVolume = 0.9f;
            return p;
        }
    }
}
