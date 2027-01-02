using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CloudWatch.EditorTools
{
    /// <summary>Connects an airport in the scene to the night lights, the lamp emission and the city. Used by the swap wizard.</summary>
    public static class AirportSetup
    {
        public class Report
        {
            public Bounds bounds;
            public bool hasBounds;
            public long triangles;
            public int renderers, missingScripts, missingMaterials, errorShaders;
            public string landside;
            public readonly List<Lamp> lamps = new List<Lamp>();
        }

        public class Lamp { public Material material; public string group; public Color color; public bool use = true; }

        /// <summary>The airport the scene uses now.</summary>
        public static GameObject Current()
        {
            var city = FindOptionalSceneObject("CityGenerator");
            var cityAirport = GetOptionalMember<GameObject>(city, "airport", null);
            if (cityAirport != null && cityAirport.scene.IsValid()) return cityAirport;
            var al = Object.FindFirstObjectByType<AirportNightLights>();
            return al != null ? al.airport : null;
        }

        internal static Object FindOptionalSceneObject(string typeName)
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(typeName) ?? asm.GetType("CloudWatch." + typeName);
                if (t != null && typeof(Object).IsAssignableFrom(t))
                {
                    return Object.FindFirstObjectByType(t);
                }
            }
            return null;
        }

        internal static void ApplyOptionalEnvironment()
        {
            var env = FindOptionalSceneObject("EnvironmentController");
            if (env == null) return;
            var m = env.GetType().GetMethod("Apply", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            m?.Invoke(env, null);
        }

        internal static void InvokeOptionalStatic(string typeName, string methodName, params object[] args)
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(typeName) ?? asm.GetType("CloudWatch." + typeName) ?? asm.GetType("CloudWatch.EditorTools." + typeName);
                if (t == null) continue;
                var m = t.GetMethod(methodName, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                if (m != null) { m.Invoke(null, args); return; }
            }
        }

        internal static T GetOptionalMember<T>(object target, string name, T fallback)
        {
            if (target == null) return fallback;
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var f = target.GetType().GetField(name, flags);
            if (f != null && f.GetValue(target) is T fv) return fv;
            var p = target.GetType().GetProperty(name, flags);
            if (p != null && p.GetValue(target) is T pv) return pv;
            return fallback;
        }

        internal static void SetOptionalField(object target, string name, object value)
        {
            if (target == null) return;
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var f = target.GetType().GetField(name, flags);
            f?.SetValue(target, value);
        }

        public static Report Analyse(GameObject go)
        {
            var r = new Report();
            var known = new Dictionary<Material, AirportNightLights.Group>();
            var al = Object.FindFirstObjectByType<AirportNightLights>();
            if (al != null)
                foreach (var g in al.groups) foreach (var m in g.materials) if (m != null) known[m] = g;
            var seen = new HashSet<Material>();
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                r.missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (r.landside == null && t.name.ToLowerInvariant().Contains("landside")) r.landside = t.name;
            }
            foreach (var x in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.renderers++;
                if (!r.hasBounds) { r.bounds = x.bounds; r.hasBounds = true; } else r.bounds.Encapsulate(x.bounds);
                var mf = x.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                    for (int i = 0; i < mf.sharedMesh.subMeshCount; i++) r.triangles += mf.sharedMesh.GetIndexCount(i) / 3;
                foreach (var m in x.sharedMaterials)
                {
                    if (m == null) { r.missingMaterials++; continue; }
                    if (!seen.Add(m)) continue;
                    if (m.shader == null || m.shader.name.Contains("InternalError")) { r.errorShaders++; continue; }
                    if (known.TryGetValue(m, out var g)) { r.lamps.Add(new Lamp { material = m, group = g.name, color = g.color }); continue; }
                    if (Guess(m, x.name, out string group, out Color c)) r.lamps.Add(new Lamp { material = m, group = group, color = c });
                }
            }
            return r;
        }

        static readonly string[] Not = { "glass", "metal", "plastic", "base", "frame", "pole", "mast", "off", "housing", "refractor", "cylinder", "grid", "reflector", "line", "grass", "road" };

        /// <summary>Is this material a lamp lens? Decided from its name, its emission and its colour.</summary>
        public static bool Guess(Material m, string owner, out string group, out Color c)
        {
            group = null;
            c = Color.white;
            string n = m.name.ToLowerInvariant(), o = owner.ToLowerInvariant();
            bool word = n.Contains("light") || n.Contains("lamp") || n.Contains("papi") || n.Contains("vasi") || n.Contains("reil") || n.Contains("emission") || n.Contains("beacon");
            if (!word || Not.Any(k => n.Contains(k))) return false;
            Color e = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
            Color b = e.maxColorComponent > .05f ? e : m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            Color.RGBToHSV(new Color(b.r, b.g, b.b) / Mathf.Max(b.maxColorComponent, .001f), out float h, out float s, out _);
            string name = n + " " + o;
            if (n.Contains("papi") || n.Contains("vasi")) { group = "PAPI/VASI " + m.name; c = s > .4f ? new Color(1f, .02f, .02f) : Color.white; return true; }
            if (n.Contains("reil")) { group = "REIL strobes"; c = new Color(.9f, .95f, 1f); return true; }
            bool Is(string word1, float lo, float hi) => n.Contains(word1) || (s > .35f && h >= lo && h <= hi);
            if (Is("blue", .52f, .72f)) { group = "Taxiway edge blue"; c = new Color(.012f, .08f, 1f); }
            else if (Is("green", .25f, .48f)) { group = "Threshold / taxiway green"; c = new Color(0f, 1f, .1f); }
            else if (Is("yellow", .09f, .18f) || n.Contains("amber") || n.Contains("guard")) { group = "Amber / guard / exit taxiway"; c = new Color(1f, .3f, .008f); }
            else if (n.Contains("red") || (s > .35f && (h < .05f || h > .93f))) { group = "Runway end / stop bar red"; c = new Color(1f, .004f, .02f); }
            else if (name.Contains("runway") || name.Contains("approach") || name.Contains("touch") || name.Contains("centre") || name.Contains("center") || n.Contains("white")) { group = "Runway / approach white"; c = new Color(1f, .9f, .74f); }
            else return false;
            return true;
        }

        /// <summary>Points the scene's light controller at this airport and adds the lamps found in it.</summary>
        public static void Connect(GameObject airport, Report report, bool lampEmission)
        {
            var al = Object.FindFirstObjectByType<AirportNightLights>();
            if (al != null)
            {
                Undo.RecordObject(al, "Swap airport");
                al.enabled = false;
                al.airport = airport;
                al.floodlights = null;
                al.nightOnly.Clear();
                al.floodLights.Clear();
                al.floodValues.Clear();
                foreach (var l in report.lamps)
                {
                    if (!l.use) continue;
                    var g = al.groups.FirstOrDefault(x => x.name == l.group);
                    if (g == null)
                    {
                        g = new AirportNightLights.Group { name = l.group, color = l.color, dayStops = 1.3f, nightStops = 2.2f };
                        al.groups.Add(g);
                    }
                    if (!g.materials.Contains(l.material)) g.materials.Add(l.material);
                }
                foreach (var t in airport.GetComponentsInChildren<Transform>(true))
                    if (t.name.ToLowerInvariant().Contains("floodlights")) { al.floodlights = t.gameObject; break; }
                if (al.floodlights != null)
                    foreach (var l in al.floodlights.GetComponentsInChildren<Light>(true))
                    {
                        al.floodLights.Add(l);
                        al.floodValues.Add(l.intensity > 1f ? l.intensity : l.name.Contains("Mast") ? 34000f : 5200f);
                    }
                foreach (var r in airport.GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith("Pool ")) al.nightOnly.Add(r);
                al.enabled = true;
                EditorUtility.SetDirty(al);
                if (lampEmission) LampMaterials.Apply();
            }
            var city = FindOptionalSceneObject("CityGenerator");
            if (city != null)
            {
                Undo.RecordObject(city, "Swap airport");
                SetOptionalField(city, "airport", airport);
                SetOptionalField(city, "landside", null);
                EditorUtility.SetDirty(city);
            }
            ApplyOptionalEnvironment();
            EditorSceneManager.MarkSceneDirty(airport.scene);
        }

        [MenuItem("Tools/ATPL/Wire AirportNightLights To Optimized Airport")]
        public static void WireAirportNightLightsToOptimizedAirport()
        {
            GameObject optAirport = GameObject.Find("Optimized Airport");
            if (optAirport == null)
            {
                var anim = Object.FindFirstObjectByType<AirportAnimator>(FindObjectsInactive.Include);
                if (anim != null) optAirport = anim.gameObject;
            }
            if (optAirport == null)
            {
                EditorUtility.DisplayDialog("Optimized Airport Not Found",
                    "Could not find 'Optimized Airport' (or AirportAnimator) in the open scene.",
                    "OK");
                return;
            }

            var al = Object.FindFirstObjectByType<AirportNightLights>(FindObjectsInactive.Include);
            if (al == null)
            {
                al = Undo.AddComponent<AirportNightLights>(optAirport);
            }
            else
            {
                Undo.RecordObject(al, "Wire AirportNightLights");
            }

            var report = Analyse(optAirport);
            Connect(optAirport, report, true);
            string summary = AirportOptimizer.RepairLighting();

            EditorSceneManager.MarkSceneDirty(optAirport.scene);
            Selection.activeGameObject = al.gameObject;
            EditorGUIUtility.PingObject(al.gameObject);
            Debug.Log($"[ATPL] Wired AirportNightLights to '{optAirport.name}' ({al.groups.Count} groups, {al.haloMaterials.Count} halo materials). {summary}", al.gameObject);
        }
    }
}
