using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CloudWatch.EditorTools
{
    /// <summary>
    /// Gives the airport's lamp meshes working emissive materials (copies in the Lamps folder; the originals and the
    /// prefab stay untouched) and switches off the glow sprites. Run again after changing the airport model.
    /// </summary>
    public static class LampMaterials
    {
        const string Folder = "Assets/3D Assets/Runway/Lamps";

        [MenuItem("Tools/Cloud Watch/Apply Lamp Emission")]
        public static void Menu() => Debug.Log("[Lamps] " + Apply());

        [MenuItem("Tools/Cloud Watch/Fix Lamp Lens Masks (glow on lenses only)")]
        public static void MaskMenu() => Debug.Log("[Lamps] " + SetLensMasks());

        /// <summary>
        /// Picks the part of each lamp material that glows: a material with an emission map glows only where the map
        /// is bright (the lens), a textured housing with no emission map does not glow, and an untextured material
        /// (a lens mesh on its own) glows all over.
        /// </summary>
        public static int SetLensMask(Material c)
        {
            int before = Mathf.RoundToInt(c.GetFloat("_MaskMode"));
            string n = c.name.ToLowerInvariant();
            int mode = c.HasProperty("_EmissionMap") && c.GetTexture("_EmissionMap") != null ? 1
                     : c.HasProperty("_BaseMap") && c.GetTexture("_BaseMap") != null && !n.Contains("emission") && !n.Contains("bulb") ? 2
                     : 0;
            c.SetFloat("_MaskMode", mode);
            EditorUtility.SetDirty(c);
            return mode == before ? 0 : 1;
        }

        public static string SetLensMasks()
        {
            int all = 0, changed = 0;
            var counts = new int[3];
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { Folder }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m == null || m.shader == null || m.shader.name != "Cloud Watch/Lamp") continue;
                all++;
                changed += SetLensMask(m);
                counts[Mathf.RoundToInt(m.GetFloat("_MaskMode"))]++;
            }
            AssetDatabase.SaveAssets();
            return $"{all} lamp materials ({changed} changed): {counts[0]} whole lens, {counts[1]} lens from emission map, {counts[2]} housing only";
        }

        public const string WindowGroup = "Terminal and tower windows";

        [MenuItem("Tools/Cloud Watch/Apply Terminal Night Windows")]
        public static void WindowsMenu() => Debug.Log("[Lamps] " + ApplyWindows());

        /// <summary>
        /// Lights the terminal, tower and jetway glass at night: emissive copies of the building glass materials (in the
        /// Lamps folder; originals and prefab untouched), driven by Airport Night Lights as their own group (off by day,
        /// no Min Emission). Brightness: that group's Night Stops. Run again after changing the airport model.
        /// </summary>
        public static string ApplyWindows()
        {
            var al = Object.FindFirstObjectByType<AirportNightLights>();
            if (al == null || al.airport == null) return "no Airport Night Lights";
            Directory.CreateDirectory(Folder);
            var map = new Dictionary<Material, Material>();
            int changed = 0;
            foreach (var r in al.airport.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.bounds.size.y < 4f) continue;                 // buildings, not lamps
                var mats = r.sharedMaterials;
                bool hit = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || m.shader == null || m.shader.name != "Universal Render Pipeline/Lit") continue;
                    string n = m.name.ToLowerInvariant();
                    if (m.name.StartsWith("CW_Window_")) { map[m] = m; continue; }      // already lit by an earlier run
                    if (!n.Contains("glass") || n.Contains("light") || AssetDatabase.GetAssetPath(m).StartsWith(Folder)) continue;
                    if (!map.TryGetValue(m, out var c))
                    {
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string guid, out long _);
                        string path = $"{Folder}/CW_Window_{string.Join("_", m.name.Split(Path.GetInvalidFileNameChars()))}_{guid.Substring(0, 4)}.mat";
                        c = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (c == null) { c = new Material(m); AssetDatabase.CreateAsset(c, path); }
                        c.EnableKeyword("_EMISSION");
                        c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                        c.SetColor("_EmissionColor", new Color(.002f, .002f, .002f));   // black would strip the keyword
                        EditorUtility.SetDirty(c);
                        map[m] = c;
                    }
                    mats[i] = c;
                    hit = true;
                }
                if (!hit) continue;
                r.sharedMaterials = mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                changed++;
            }
            if (map.Count == 0) return "no building glass found";
            var g = al.groups.Find(x => x.name == WindowGroup);
            if (g == null)
            {
                g = new AirportNightLights.Group { name = WindowGroup, color = new Color(1f, .9f, .74f), dayStops = -10f, nightStops = 1.9f, useMinimum = false };
                al.groups.Add(g);
            }
            foreach (var c in map.Values) if (!g.materials.Contains(c)) g.materials.Add(c);
            al.enabled = false;                                     // re-collect the renderers
            al.enabled = true;
            EditorUtility.SetDirty(al);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(al.gameObject.scene);
            return $"{map.Values.Distinct().Count()} glass materials lit at night ({changed} renderers switched this run; group '{WindowGroup}': brightness = Night Stops)";
        }

        public static bool IsAirfield(string group)
        {
            string n = group.ToLowerInvariant();
            foreach (var k in new[] { "runway", "reil", "taxiway edge", "threshold", "amber", "beacon", "papi" })
                if (n.Contains(k)) return true;
            return false;
        }

        public static string Apply()
        {
            var al = Object.FindFirstObjectByType<AirportNightLights>();
            if (al == null || al.airport == null) return "no Airport Night Lights";
            Directory.CreateDirectory(Folder);
            var lamp = Shader.Find("Cloud Watch/Lamp");
            var map = new Dictionary<Material, Material>();
            foreach (var g in al.groups)
            {
                bool field = IsAirfield(g.name);
                var add = new List<Material>();
                foreach (var m in g.materials)
                {
                    if (m == null || map.ContainsKey(m) || AssetDatabase.GetAssetPath(m).StartsWith(Folder)) continue;
                    if (m.shader.name != "Universal Render Pipeline/Lit") continue;
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string guid, out long _);
                    string path = $"{Folder}/CW_{string.Join("_", m.name.Split(Path.GetInvalidFileNameChars()))}_{guid.Substring(0, 4)}.mat";
                    var c = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (c == null) { c = new Material(m); AssetDatabase.CreateAsset(c, path); }
                    if (field)
                    {
                        c.shader = lamp;
                        c.SetColor("_BaseColor", Color.Lerp(g.color, Color.gray, .3f));
                        SetLensMask(c);
                    }
                    else
                    {
                        // a saved black emission makes Unity strip the keyword again: keep a trace of colour in the asset
                        c.EnableKeyword("_EMISSION");
                        c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                        c.SetColor("_EmissionColor", new Color(.002f, .002f, .002f));
                    }
                    EditorUtility.SetDirty(c);
                    map[m] = c;
                    if (!g.materials.Contains(c)) add.Add(c);
                }
                g.materials.AddRange(add);
            }

            // the model's lamp glass is opaque and hides the bulbs: clear copies
            foreach (var r in al.airport.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || map.ContainsKey(m) || (m.name != "Glass_Lights" && m.name != "Light Refractor" && m.name != "Light Cylinders")) continue;
                    string path = $"{Folder}/CW_Clear_{m.name}.mat";
                    var c = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (c == null) { c = new Material(m); AssetDatabase.CreateAsset(c, path); }
                    c.SetFloat("_Surface", 1f);
                    c.SetFloat("_Blend", 0f);
                    c.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    c.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    c.SetFloat("_ZWrite", 0f);
                    c.SetColor("_BaseColor", new Color(.8f, .85f, .9f, .1f));
                    c.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    c.SetOverrideTag("RenderType", "Transparent");
                    c.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    c.SetShaderPassEnabled("ShadowCaster", false);
                    c.SetShaderPassEnabled("DepthOnly", false);
                    EditorUtility.SetDirty(c);
                    map[m] = c;
                }

            int changed = 0, off = 0;
            al.enabled = false;
            foreach (var r in al.airport.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("Halo "))
                {
                    if (r.gameObject.activeSelf) { r.gameObject.SetActive(false); off++; }
                    al.nightOnly.Remove(r);
                    continue;
                }
                var mats = r.sharedMaterials;
                bool hit = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && map.TryGetValue(mats[i], out var c)) { mats[i] = c; hit = true; }
                if (!hit) continue;
                r.sharedMaterials = mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                changed++;
            }
            al.dayMaterials.Clear();
            al.enabled = true;
            EditorUtility.SetDirty(al);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(al.gameObject.scene);
            return $"{map.Count} lamp materials, {changed} renderers, {off} glow sprites off";
        }
    }
}
