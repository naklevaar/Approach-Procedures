using System.Collections.Generic;
using UnityEngine;

namespace CloudWatch
{
    /// <summary>
    /// The airport's moving parts: the rotating tower beacon (white beams, night only), the radar antennas and
    /// the windsocks, which follow the cloud simulator's wind. Parts move in Play mode only.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class AirportAnimator : MonoBehaviour
    {
        public Transform beacon;
        public List<Renderer> beams = new List<Renderer>();
        public List<Color> beamColours = new List<Color>();
        [Tooltip("Turns per minute. Two opposite beams at 12 give 24 flashes a minute (ICAO 20-30 / FAA 22-26 FPM).")] public float beaconRpm = 12f;
        /// <summary>When true (e.g. Slide 04 visually hides the airport), keeps beacon beam renderers disabled.</summary>
        public static bool SuppressBeams = false;

        [Tooltip("Keep ATC rotating beacon visible during daylight/IFR across all slides.")]
        public bool alwaysShowBeacon = true;
        [Range(0f, 1f)]
        [Tooltip("Minimum beam glow intensity when night == 0.")]
        public float dayBeaconIntensity = 0.85f;
        [Tooltip("ICAO Annex 14 / FAA civilian land airport standard: alternating White and Aviation Green.")]
        public bool useIcaoCivilianWhiteGreen = true;
        public List<Transform> radars = new List<Transform>();
        public float radarRpm = 12f;
        [Tooltip("World point each antenna turns around (vertical axis).")] public List<Vector3> radarPivots = new List<Vector3>();
        public List<Transform> socks = new List<Transform>();
        [Tooltip("Top of each windsock pole (world).")] public List<Vector3> sockPoles = new List<Vector3>();
        [Tooltip("Direction the sleeves point in the model.")] public Vector3 sockModelDirection = Vector3.left;
        [Tooltip("Wind at which a sleeve flies straight out (knots).")] public float fullWindKt = 15f;

        static readonly int Colour = Shader.PropertyToID("_Color"), Night = Shader.PropertyToID("_Night"),
            Strength = Shader.PropertyToID("_Strength"), BeamLength = Shader.PropertyToID("_Length");
        static readonly int Mouth = Shader.PropertyToID("_Mouth"), Along = Shader.PropertyToID("_Along"), Phase = Shader.PropertyToID("_Phase"),
            Droop = Shader.PropertyToID("_Droop"), Wave = Shader.PropertyToID("_Wave");
        float ripple;
        readonly List<Vector3> sockPos = new List<Vector3>();
        readonly List<Quaternion> sockRot = new List<Quaternion>();
        AirportNightLights lights;
        WeatherSystem.WeatherManager weather;
        MaterialPropertyBlock block;

        void OnEnable()
        {
            EnsureBound();
            lights = FindFirstObjectByType<AirportNightLights>();
            weather = WeatherSystem.WeatherManager.Instance != null
                ? WeatherSystem.WeatherManager.Instance
                : FindFirstObjectByType<WeatherSystem.WeatherManager>(FindObjectsInactive.Include);
            block = new MaterialPropertyBlock();
            sockPos.Clear(); sockRot.Clear();
            foreach (var s in socks) { sockPos.Add(s != null ? s.position : Vector3.zero); sockRot.Add(s != null ? s.rotation : Quaternion.identity); }
        }

        public void EnsureBound()
        {
            if (beacon != null && beams.Count >= 2) return;

            var all = GetComponentsInChildren<Transform>(true);
            Transform FindByName(string n)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name == n) return all[i];
                }
                return null;
            }

            if (beacon == null) beacon = FindByName("Cylinder.010");

            if (beams.Count == 0 && beacon != null)
            {
                Transform b0 = null, b1 = null;
                for (int i = 0; i < beacon.childCount; i++)
                {
                    var c = beacon.GetChild(i);
                    if (c.name == "Cylinder") b0 = c;
                    else if (c.name == "Cylinder.001") b1 = c;
                }
                if (b0 != null) { var r0 = b0.GetComponent<Renderer>(); if (r0 != null) beams.Add(r0); }
                if (b1 != null) { var r1 = b1.GetComponent<Renderer>(); if (r1 != null) beams.Add(r1); }

                if (beams.Count > 0)
                {
                    Shader beamShader = Shader.Find("Cloud Watch/Beacon Beam");
                    Material beamMat = beamShader != null ? new Material(beamShader) : null;
                    for (int i = 0; i < beams.Count; i++)
                    {
                        var r = beams[i];
                        if (r == null) continue;
                        if (beamMat != null && (r.sharedMaterial == null || r.sharedMaterial.shader == null || r.sharedMaterial.shader.name != "Cloud Watch/Beacon Beam"))
                        {
                            r.sharedMaterials = new[] { beamMat };
                        }
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
            }

            if (radars.Count == 0)
            {
                var r5 = FindByName("RadarTower03_RadarTower03_0.005");
                var r4 = FindByName("RadarTower03_RadarTower03_0.004");
                if (r5 != null) radars.Add(r5);
                if (r4 != null) radars.Add(r4);
                radarPivots.Clear();
                for (int i = 0; i < radars.Count; i++)
                {
                    var t = radars[i];
                    if (t == null) continue;
                    var rend = t.GetComponent<Renderer>();
                    radarPivots.Add(t.name.EndsWith("0.004") && t.parent != null
                        ? t.parent.position
                        : (rend != null ? rend.bounds.center : t.position));
                }
            }
        }

        void Update()
        {
            ShowBeams();
            if (!Application.isPlaying) { Windsocks(0f); return; }
            float dt = Time.deltaTime;
            if (beacon != null) beacon.Rotate(Vector3.up, beaconRpm * 6f * dt, Space.World);
            for (int i = 0; i < radars.Count && i < radarPivots.Count; i++)
                if (radars[i] != null) radars[i].RotateAround(radarPivots[i], Vector3.up, radarRpm * 6f * dt);
            Windsocks(dt);
        }

        void ShowBeams()
        {
            float night = lights != null ? lights.night : 0f;
            float effectiveNight = alwaysShowBeacon ? Mathf.Max(night, dayBeaconIntensity) : night;
            if (block == null) block = new MaterialPropertyBlock();
            for (int i = 0; i < beams.Count; i++)
            {
                var r = beams[i];
                if (r == null) continue;
                r.enabled = !SuppressBeams && (alwaysShowBeacon || night > .05f);
                Color c = i < beamColours.Count ? beamColours[i] : Color.white;
                if (useIcaoCivilianWhiteGreen && beams.Count >= 2)
                {
                    c = (i % 2 == 0) ? new Color(1f, 0.98f, 0.92f, 1f) : new Color(0.08f, 1.0f, 0.35f, 1f);
                }
                block.SetColor(Colour, c);
                block.SetFloat(Night, effectiveNight);
                block.SetFloat(Strength, alwaysShowBeacon ? 0.65f : 0.22f);
                block.SetFloat(BeamLength, 1500f);
                r.SetPropertyBlock(block);
            }
        }

        // Turns each sleeve downwind; the sag and the ripple are bent into it by the Cloud Watch/Windsock shader.
        void Windsocks(float dt)
        {
            float knots = weather != null ? Mathf.Lerp(4f, 25f, weather.WindStrength) : 8f;
            float from = (weather != null ? weather.WindDirectionAngle : 270f) * Mathf.Deg2Rad;
            var downwind = new Vector3(-Mathf.Sin(from), 0f, -Mathf.Cos(from));
            float strength = Mathf.Clamp01(knots / Mathf.Max(fullWindKt, 1f));
            // the phase is added up, so a change of wind never makes the ripple jump
            ripple += dt * Mathf.PI * 2f * Mathf.Lerp(0.45f, 1.15f, strength);
            if (block == null) block = new MaterialPropertyBlock();
            for (int i = 0; i < socks.Count && i < sockPoles.Count && i < sockPos.Count; i++)
            {
                if (socks[i] == null) continue;
                float t = Time.time + i * 7.3f;
                float sway = (Mathf.PerlinNoise(t * .25f, i) - .5f) * 16f;
                var turn = Quaternion.AngleAxis(sway + Vector3.SignedAngle(sockModelDirection, downwind, Vector3.up), Vector3.up);
                if (Application.isPlaying) socks[i].SetPositionAndRotation(sockPoles[i] + turn * (sockPos[i] - sockPoles[i]), turn * sockRot[i]);

                var renderer = socks[i].GetComponent<Renderer>();
                if (renderer == null) continue;
                float gust = Mathf.PerlinNoise(t * .8f, i + 3f);
                var along = Application.isPlaying ? turn * sockModelDirection : sockModelDirection;
                block.Clear();
                block.SetVector(Mouth, sockPoles[i]);
                block.SetVector(Along, along);
                block.SetFloat(Phase, ripple + i * 2.1f);
                block.SetFloat(Droop, Mathf.Lerp(0.75f, 0.1f, strength) + (gust - .5f) * 0.08f);
                block.SetFloat(Wave, Mathf.Lerp(0.025f, 0.095f, strength) * Mathf.Lerp(0.75f, 1.25f, gust));
                renderer.SetPropertyBlock(block);
            }
        }
    }
}
