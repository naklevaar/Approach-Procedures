using System;
using System.Collections.Generic;
using UnityEngine;

namespace CloudWatch
{
    /// <summary>
    /// The airport's own lights (runway, taxiway, approach, PAPI, terminal and tower glow, floodlights, halos), fading in
    /// with the night. The values come from the Aerodrome Visual Aids setup. Materials are driven through property blocks
    /// in the Editor and Player alike, so the shared material assets are never changed.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class AirportNightLights : MonoBehaviour
    {
        [Serializable]
        public class Group
        {
            public string name;
            public List<Material> materials = new List<Material>();
            [ColorUsage(false, false)] public Color color = Color.white;
            [Tooltip("Strength in exposure stops (below -9 = off).")] public float dayStops = -10f, nightStops = 4f;
            [Tooltip("Apply Min Emission to this group (off for windows and other large glowing surfaces).")] public bool useMinimum = true;
        }

        public GameObject airport;
        public GameObject floodlights;
        [Tooltip("Floodlights and their strength at full night.")] public List<Light> floodLights = new List<Light>();
        public List<float> floodValues = new List<float>();
        [Tooltip("Glow / beam renderers drawn only at night.")] public List<Renderer> nightOnly = new List<Renderer>();
        public List<Group> groups = new List<Group>();
        [Tooltip("Materials whose _Intensity fades in at night, with the night value.")]
        public List<Material> haloMaterials = new List<Material>();
        public List<float> haloValues = new List<float>();

        [Header("Night brightness")]
        [Range(-6f, 3f)] public float stopsOffset = -2.3f;
        [Range(0f, 4f)] public float floodlightScale = 0.55f;
        [Range(0f, 4f)] public float haloScale = 0.4f;
        [Tooltip("Airfield lights by day, as a part of their night brightness (0 = off by day).")] [Range(0f, 1f)] public float dayLevel = 0.45f;
        [Tooltip("Glow materials that also show by day (runway / taxiway lights, not beams and lamps).")] public List<Material> dayMaterials = new List<Material>();
        [Tooltip("Close up, lamps that are on never shine less than this (HDR emission of their brightest colour channel). " +
                 "Above the bloom threshold (about 1.1-1.3) a lamp glows even when you stand right next to it. 0 = no minimum.")]
        [Range(0f, 20f)] public float minEmission = 3f;
        [Tooltip("The minimum applies fully up to half this distance (m) from the camera and fades out by this distance, " +
                 "so far lamps stay small points instead of blooming into blobs.")]
        [Min(1f)] public float minEmissionRange = 80f;
        [Range(0f, 1f)] public float night;
        [Header("Auto Night Detection")]
        [Tooltip("Automatically switch to full night lights (1.0) whenever the scene Directional Light is disabled/off")]
        [SerializeField] private bool syncWithDirectionalLight = true;
        [SerializeField] private Light directionalLight;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), Intensity = Shader.PropertyToID("_Intensity"),
            MinEmissionId = Shader.PropertyToID("_CW_LampMinEmission"), MinRangeId = Shader.PropertyToID("_CW_LampMinRange");
        // lamp: the material uses the Cloud Watch/Lamp shader, which applies the minimum itself by camera distance
        struct Slot { public Renderer r; public int index; public int group; public bool lamp; public Material mat; }
        readonly List<Slot> slots = new List<Slot>();
        readonly List<Slot> haloSlots = new List<Slot>();
        MaterialPropertyBlock block;
        bool ready;

        void OnEnable()
        {
            ready = false;
            ResolveDirectionalLight();
            SyncNightFromLightingIfEnabled();
            SetNight(night);
        }

        void Update()
        {
            SyncNightFromLightingIfEnabled();
        }

        void ResolveDirectionalLight()
        {
            if (directionalLight != null) return;
            var dlObj = GameObject.Find("Directional Light");
            if (dlObj != null) directionalLight = dlObj.GetComponent<Light>();
            if (directionalLight == null && RenderSettings.sun != null) directionalLight = RenderSettings.sun;
            if (directionalLight == null)
            {
                foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (l != null && l.type == LightType.Directional) { directionalLight = l; break; }
                }
            }
        }

        void SyncNightFromLightingIfEnabled()
        {
            if (!syncWithDirectionalLight) return;
            if (directionalLight == null) ResolveDirectionalLight();
            if (directionalLight == null) return;

            bool dirOff = !directionalLight.enabled || !directionalLight.gameObject.activeInHierarchy || directionalLight.intensity <= 0.05f;
            float target = dirOff ? 1f : (RenderSettings.fog && RenderSettings.fogDensity > 0.0005f ? 0.6f : 0f);
            if (Mathf.Abs(night - target) > 0.01f)
            {
                SetNight(target);
            }
        }

        void OnDisable()
        {
            foreach (var s in slots) if (s.r != null) s.r.SetPropertyBlock(null, s.index);
            foreach (var s in haloSlots) if (s.r != null) s.r.SetPropertyBlock(null, s.index);
        }

#if UNITY_EDITOR
        void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) SetNight(night); };
#endif

        void Collect()
        {
            ready = true;
            slots.Clear();
            haloSlots.Clear();
            if (airport == null)
            {
                var anim = FindFirstObjectByType<AirportAnimator>(FindObjectsInactive.Include);
                if (anim != null) airport = anim.gameObject;
                else
                {
                    var pk = FindFirstObjectByType<ParkingLights>(FindObjectsInactive.Include);
                    if (pk != null) airport = pk.gameObject;
                    else airport = GameObject.Find("Optimized Airport");
                }
            }
            if (airport == null) return;
            AutoPopulateDefaultGroups();
            var map = new Dictionary<Material, int>();
            for (int g = 0; g < groups.Count; g++)
                foreach (var m in groups[g].materials)
                {
                    if (m == null) continue;
                    map[m] = g;
                    if ((m.shader == null || m.shader.name != "Cloud Watch/Lamp") && !m.IsKeywordEnabled("_EMISSION"))
                        m.EnableKeyword("_EMISSION");
                }
            var targetRenderers = new List<Renderer>(airport.GetComponentsInChildren<Renderer>(true));
            var rendererSet = new HashSet<Renderer>(targetRenderers);
            foreach (var extraName in new[] { "Approach Lights Right 25R", "TOUCHDOWN LIGHTS 25R" })
            {
                var extraGo = GameObject.Find(extraName);
                if (extraGo == null) continue;
                foreach (var er in extraGo.GetComponentsInChildren<Renderer>(true))
                {
                    if (rendererSet.Add(er)) targetRenderers.Add(er);
                }
            }
            // Include any inactive or external scene renderers using tracked lamp/halo materials
            foreach (var sr in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (sr == null || !sr.gameObject.scene.IsValid() || rendererSet.Contains(sr)) continue;
                var smats = sr.sharedMaterials;
                for (int si = 0; si < smats.Length; si++)
                {
                    var sm = smats[si];
                    if (sm != null && (map.ContainsKey(sm) || haloMaterials.Contains(sm)))
                    {
                        if (rendererSet.Add(sr)) targetRenderers.Add(sr);
                        break;
                    }
                }
            }
            foreach (var r in targetRenderers)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (map.TryGetValue(mats[i], out int g))
                    {
                        slots.Add(new Slot { r = r, index = i, group = g, lamp = mats[i].shader != null && mats[i].shader.name == "Cloud Watch/Lamp", mat = mats[i] });
                    }
                    int h = haloMaterials.IndexOf(mats[i]);
                    if (h >= 0) haloSlots.Add(new Slot { r = r, index = i, group = h, mat = mats[i] });
                }
            }
        }

        public void SetNight(float amount)
        {
            night = Mathf.Clamp01(amount);
            if (!ready) Collect();
            if (block == null) block = new MaterialPropertyBlock();
            Shader.SetGlobalFloat(MinEmissionId, minEmission);
            Shader.SetGlobalFloat(MinRangeId, minEmissionRange);
            bool lit = night > .01f;
            if (floodlights != null && floodlights.activeSelf != lit) floodlights.SetActive(lit);
            for (int i = 0; i < floodLights.Count && i < floodValues.Count; i++)
                if (floodLights[i] != null) floodLights[i].intensity = floodValues[i] * floodlightScale * night;
            foreach (var r in nightOnly) if (r != null) r.enabled = lit || (dayLevel > 0f && r.sharedMaterial != null && dayMaterials.Contains(r.sharedMaterial));
            foreach (var s in slots)
            {
                if (s.r == null) continue;
                var g = groups[s.group];
                Color a = g.dayStops < -9f ? Color.black : g.color * Mathf.Pow(2f, g.dayStops);
                Color b = g.nightStops < -9f ? Color.black : g.color * Mathf.Pow(2f, g.nightStops + stopsOffset);
                Color e = Color.LerpUnclamped(a, b, night);
                // minimum brightness for lamps that are on (lamps that are off by day fade their minimum in with the night)
                float floor = g.useMinimum && !s.lamp ? minEmission * 0.9f * (g.dayStops < -9f ? night : 1f) : 0f;
                float lum = 0.2126f * e.r + 0.7152f * e.g + 0.0722f * e.b;   // perceived brightness: blue and red need more
                if (Mathf.Max(e.r, Mathf.Max(e.g, e.b)) > 1e-5f && lum < floor) e *= Mathf.Min(floor / Mathf.Max(lum, 1e-3f), 16f);
                s.r.GetPropertyBlock(block, s.index);
                block.SetColor(Emission, e);
                s.r.SetPropertyBlock(block, s.index);
                if (Application.isPlaying && s.mat != null)
                {
                    if (!s.lamp && !s.mat.IsKeywordEnabled("_EMISSION")) s.mat.EnableKeyword("_EMISSION");
                    s.mat.SetColor(Emission, e);
                }
            }
            foreach (var s in haloSlots)
            {
                if (s.r == null) continue;
                s.r.GetPropertyBlock(block, s.index);
                block.SetFloat(Intensity, haloValues[s.group] * haloScale * (dayMaterials.Contains(haloMaterials[s.group]) ? Mathf.Lerp(dayLevel, 1f, night) : night));
                s.r.SetPropertyBlock(block, s.index);
            }
        }

        void AutoPopulateDefaultGroups()
        {
            if (airport == null) return;
            var seen = new HashSet<Material>();
            var groupMap = new Dictionary<string, Group>();
            for (int i = 0; i < groups.Count; i++)
            {
                var existing = groups[i];
                if (existing == null) continue;
                if (!string.IsNullOrEmpty(existing.name) && !groupMap.ContainsKey(existing.name))
                {
                    groupMap[existing.name] = existing;
                }
                foreach (var em in existing.materials)
                {
                    if (em != null) seen.Add(em);
                }
            }

            var scanRenderers = new List<Renderer>(airport.GetComponentsInChildren<Renderer>(true));
            var scanSet = new HashSet<Renderer>(scanRenderers);
            foreach (var extraName in new[] { "Approach Lights Right 25R", "TOUCHDOWN LIGHTS 25R" })
            {
                var extraGo = GameObject.Find(extraName);
                if (extraGo == null) continue;
                foreach (var er in extraGo.GetComponentsInChildren<Renderer>(true))
                {
                    if (scanSet.Add(er)) scanRenderers.Add(er);
                }
            }

            foreach (var r in scanRenderers)
            {
                if (r.name.StartsWith("Pool ") && !nightOnly.Contains(r)) nightOnly.Add(r);
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !seen.Add(m)) continue;
                    string rawName = m.name;
                    if (rawName.EndsWith(" OFF")) continue;

                    // Halo / Glow materials ("Cloud Watch/Lamp Glow" shader or LampGlow material)
                    if (m.shader != null && m.shader.name == "Cloud Watch/Lamp Glow")
                    {
                        if (!haloMaterials.Contains(m))
                        {
                            haloMaterials.Add(m);
                            haloValues.Add(rawName.ToLowerInvariant().Contains("beacon") ? 3.5f : 2.5f);
                        }
                        continue;
                    }

                    string n = rawName.ToLowerInvariant();
                    string o = r.name.ToLowerInvariant();
                    string gName = null;
                    Color gCol = Color.white;
                    float gDayStops = 2.0f;
                    float gNightStops = 4.2f;
                    bool gUseMin = true;

                    // Exact fixed mappings from AirportOptimizer
                    if (rawName == "Runway Centerline Light")
                    {
                        gName = "Runway / approach white"; gCol = new Color(1f, 0.9f, 0.74f);
                    }
                    else if (rawName == "High Beam Lights Emission Main")
                    {
                        gName = "Apron high-mast lamps"; gCol = Color.white;
                        gDayStops = -10f; gNightStops = 2.6f; gUseMin = false;
                    }
                    else if (n.StartsWith("cw_sign") || o.Contains("sign"))
                    {
                        if (n.Contains("light") || n.Contains("emission") || n.Contains("sign"))
                        {
                            gName = "Taxiway & runway signs"; gCol = Color.white;
                            gDayStops = -10f; gNightStops = 3f; gUseMin = false;
                        }
                    }
                    else if (n.Contains("window"))
                    {
                        gName = "Terminal & tower windows"; gCol = new Color(1f, 0.9f, 0.74f);
                        gDayStops = -10f; gNightStops = 1.9f; gUseMin = false;
                    }
                    else
                    {
                        bool isLamp = n.Contains("light") || n.Contains("lamp") || n.Contains("papi") || n.Contains("vasi") || n.Contains("reil") || n.Contains("emission") || n.Contains("beacon");
                        if (!isLamp) continue;

                        if (n.Contains("papi") || n.Contains("vasi")) { gName = "PAPI/VASI " + rawName; gCol = Color.white; }
                        else if (n.Contains("reil")) { gName = "REIL strobes"; gCol = new Color(0.9f, 0.95f, 1f); }
                        else if (n.Contains("blue")) { gName = "Taxiway edge blue"; gCol = new Color(0.012f, 0.08f, 1f); }
                        else if (n.Contains("green")) { gName = "Threshold / taxiway green"; gCol = new Color(0f, 1f, 0.1f); }
                        else if (n.Contains("yellow") || n.Contains("amber") || n.Contains("guard")) { gName = "Amber / guard / exit taxiway"; gCol = new Color(1f, 0.3f, 0.008f); }
                        else if (n.Contains("red"))
                        {
                            gName = "Runway end / stop bar red"; gCol = new Color(1f, 0.004f, 0.02f);
                            if (n.Contains("beacon") || o.Contains("obstacle")) { gDayStops = -10f; gNightStops = 4f; }
                        }
                        else if (n.Contains("runway") || n.Contains("approach") || n.Contains("touch") || n.Contains("centre") || n.Contains("center") || n.Contains("white") || o.Contains("runway") || o.Contains("approach"))
                        {
                            gName = "Runway / approach white"; gCol = new Color(1f, 0.9f, 0.74f);
                        }
                    }

                    if (string.IsNullOrEmpty(gName)) continue;

                    if (!groupMap.TryGetValue(gName, out var grp))
                    {
                        grp = new Group { name = gName, color = gCol, dayStops = gDayStops, nightStops = gNightStops, useMinimum = gUseMin };
                        groupMap[gName] = grp;
                        groups.Add(grp);
                    }
                    grp.materials.Add(m);
                    if (!m.IsKeywordEnabled("_EMISSION")) m.EnableKeyword("_EMISSION");
                }
            }

            if (floodlights == null)
            {
                foreach (var t in airport.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.ToLowerInvariant().Contains("floodlights")) { floodlights = t.gameObject; break; }
                }
            }
            if (floodlights != null && floodLights.Count == 0)
            {
                foreach (var l in floodlights.GetComponentsInChildren<Light>(true))
                {
                    floodLights.Add(l);
                    floodValues.Add(l.intensity > 1f ? l.intensity : (l.name.Contains("Mast") ? 34000f : 5200f));
                }
            }
        }
    }
}
