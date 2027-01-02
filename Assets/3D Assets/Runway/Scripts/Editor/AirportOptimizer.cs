using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CloudWatch.EditorTools
{
    /// <summary>
    /// Tools > Cloud Watch > Airport: repairs the night lighting of the airport in the scene and prepares it for WebGL
    /// and Android. Safe to run again.
    /// </summary>
    public static class AirportOptimizer
    {
        const string AirportFolder = "Assets/3D Assets/Runway";
        const string FloodName = "Apron Floodlights";
        const float CullHeight = 0.004f;   // part of the screen height (about 4 pixels at 1080p)
        const float SmallObject = 6f;      // only objects up to this size are culled when tiny on screen

        // materials whose group cannot be told from their name
        static readonly Dictionary<string, string> Fixed = new Dictionary<string, string>
        {
            { "Runway Centerline Light", "Runway / approach white" },
            { "High Beam Lights Emission Main", "Apron high-mast lamps" },
        };

        [MenuItem("Tools/Cloud Watch/Airport/1 Repair Night Lighting", false, 50)]
        public static void LightingMenu() => Debug.Log("[Airport] " + RepairLighting());

        [MenuItem("Tools/Cloud Watch/Airport/2 Optimize For WebGL And Android", false, 51)]
        public static void OptimizeMenu() => Debug.Log("[Airport] " + Optimize());

        [MenuItem("Tools/Cloud Watch/Airport/3 Add Moving Parts", false, 52)]
        public static void MovingMenu() => Debug.Log("[Airport] " + AddMovingParts());

        /// <summary>Tower beacon, radar antennas and windsocks.</summary>
        public static string AddMovingParts()
        {
            var al = Object.FindFirstObjectByType<AirportNightLights>();
            if (al == null || al.airport == null) return "no Airport Night Lights";
            var all = al.airport.GetComponentsInChildren<Transform>(true);
            Transform One(string name) => all.FirstOrDefault(t => t.name == name);
            var anim = al.airport.GetComponent<AirportAnimator>();
            if (anim == null) anim = al.airport.AddComponent<AirportAnimator>();
            anim.enabled = false;

            const string path = "Assets/3D Assets/Runway/Lamps/CW_BeaconBeam.mat";
            var beam = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (beam == null) AssetDatabase.CreateAsset(beam = new Material(Shader.Find("Cloud Watch/Beacon Beam")), path);
            anim.beacon = One("Cylinder.010");
            anim.beams = new[] { One("Cylinder"), One("Cylinder.001") }.Where(t => t != null && t.parent == anim.beacon).Select(t => t.GetComponent<Renderer>()).ToList();
            anim.beamColours = new List<Color> { Color.white, Color.white };
            foreach (var r in anim.beams)
            {
                r.sharedMaterials = new[] { beam };
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }

            anim.radars = new[] { One("RadarTower03_RadarTower03_0.005"), One("RadarTower03_RadarTower03_0.004") }.Where(t => t != null).ToList();
            // 0.004 (Tower_Base_SMR) turns around its mast; the other antenna around its own middle
            anim.radarPivots = anim.radars.Select(t => t.name.EndsWith("0.004") ? t.parent.position : t.GetComponent<Renderer>().bounds.center).ToList();
            anim.socks.Clear();
            anim.sockPoles.Clear();
            foreach (var sock in all.Where(t => t.name.StartsWith("Cone01_18_0")))
            {
                var b = sock.GetComponent<Renderer>().bounds;
                anim.socks.Add(sock);
                anim.sockPoles.Add(new Vector3(b.max.x, b.center.y, b.center.z));   // the sleeve hangs west of its pole
                SockMaterial(sock.GetComponent<Renderer>());
            }
            anim.enabled = true;
            EditorUtility.SetDirty(anim);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(al.airport.scene);
            return $"beacon {(anim.beacon != null)}, {anim.beams.Count} beams, {anim.radars.Count} radars, {anim.socks.Count} windsocks";
        }

        /// <summary>
        /// The MH Cockpit sign and wing by the tower and the wing on the parking building glow in their own colours at
        /// night (brightness: the "Logo signs" group, Night Stops). The compound wall does not glow.
        /// </summary>
        public static string Signs(AirportNightLights al)
        {
            const string groupName = "Logo signs";
            var group = al.groups.FirstOrDefault(x => x.name == groupName);
            if (group == null) al.groups.Add(group = new AirportNightLights.Group { name = groupName, color = Color.white, dayStops = -10f, nightStops = 3f, useMinimum = false });
            group.materials.Clear();
            int n = 0;
            al.enabled = false;
            foreach (var r in al.airport.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name != "MH_COCKPIT" && r.name != "MH_COCKPIT.001") continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    bool twoSided = r.name == "MH_COCKPIT.001";          // the parking wing is seen from both sides
                    string baseName = Regex.Replace(Plain(mats[i].name), "^Sign(2S)?_", "");
                    string path = $"Assets/3D Assets/Runway/Lamps/CW_Sign{(twoSided ? "2S" : "")}_{baseName}.mat";
                    var c = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (c == null) AssetDatabase.CreateAsset(c = new Material(mats[i]), path);
                    c.EnableKeyword("_EMISSION");
                    c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                    c.SetTexture("_EmissionMap", c.GetTexture("_BaseMap"));
                    if (twoSided) { c.SetFloat("_Cull", 0f); c.doubleSidedGI = true; }
                    c.SetColor("_EmissionColor", new Color(.002f, .002f, .002f));
                    EditorUtility.SetDirty(c);
                    mats[i] = c;
                    if (!group.materials.Contains(c)) group.materials.Add(c);
                }
                r.sharedMaterials = mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                n++;
            }
            al.enabled = true;

            var fence = AssetDatabase.LoadAssetAtPath<Material>(AirportFolder + "/Materials/Atlas 2M Fence Emission.mat");
            if (fence != null)
            {
                fence.DisableKeyword("_EMISSION");
                fence.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                fence.SetColor("_EmissionColor", Color.black);
                EditorUtility.SetDirty(fence);
            }
            EditorUtility.SetDirty(al);
            return $"{n} signs lit, fence glow {(fence != null ? "off" : "material not found")}";
        }

        /// <summary>A copy of the sleeve's own material with the shader that bends and ripples it.</summary>
        static void SockMaterial(Renderer sock)
        {
            const string path = "Assets/3D Assets/Runway/Lamps/CW_Windsock.mat";
            var source = sock.sharedMaterial;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Cloud Watch/Windsock")), path);
            if (source != null && source != m)
            {
                m.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
                m.SetTextureScale("_BaseMap", source.GetTextureScale("_BaseMap"));
                m.SetTextureOffset("_BaseMap", source.GetTextureOffset("_BaseMap"));
                m.SetColor("_BaseColor", source.GetColor("_BaseColor"));
            }
            sock.sharedMaterial = m;
            sock.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            EditorUtility.SetDirty(m);
            PrefabUtility.RecordPrefabInstancePropertyModifications(sock);
        }

        static string Plain(string name) => Regex.Replace(Regex.Replace(name, "^CW_", ""), "_[0-9a-f]{4}$", "");

        /// <summary>Puts the model's own materials back on the airport, then rebuilds lamps, windows, glows and floodlights.</summary>
        public static string RepairLighting()
        {
            var al = Object.FindFirstObjectByType<AirportNightLights>();
            if (al == null || al.airport == null) return "no Airport Night Lights";
            var airport = al.airport;
            al.enabled = false;

            // which group each lamp material name belongs to, learnt from the groups as they are
            var groupOf = new Dictionary<string, string>(Fixed);
            foreach (var g in al.groups)
                foreach (var m in g.materials)
                    if (m != null && g.name != LampMaterials.WindowGroup) groupOf[Plain(m.name)] = g.name;

            foreach (var r in airport.GetComponentsInChildren<Renderer>(true))
            {
                if (PrefabUtility.GetCorrespondingObjectFromSource(r) == null) continue;
                var p = new SerializedObject(r).FindProperty("m_Materials");
                if (p.prefabOverride) PrefabUtility.RevertPropertyOverride(p, InteractionMode.AutomatedAction);
            }

            foreach (var g in al.groups) g.materials.Clear();
            var seen = new HashSet<Material>();
            foreach (var r in airport.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !seen.Add(m) || m.name.EndsWith(" OFF")) continue;
                    string group;
                    var colour = Color.white;
                    if (!groupOf.TryGetValue(m.name, out group) && !AirportSetup.Guess(m, r.name, out group, out colour)) continue;
                    var g = al.groups.FirstOrDefault(x => x.name == group);
                    if (g == null) al.groups.Add(g = new AirportNightLights.Group { name = group, color = colour, dayStops = 1.3f, nightStops = 2.2f });
                    g.materials.Add(m);
                }
            al.groups.RemoveAll(g => g.materials.Count == 0 && g.name != LampMaterials.WindowGroup);
            al.nightOnly.RemoveAll(x => x == null);
            al.enabled = true;

            string lamps = LampMaterials.Apply();
            string windows = LampMaterials.ApplyWindows();
            string glows = LampGlows.Build();
            string floods = Floodlights(al);
            string signs = Signs(al);
            AirportScenery.Apply();

            AirportSetup.ApplyOptionalEnvironment();
            EditorUtility.SetDirty(al);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(al.gameObject.scene);
            return $"lamps: {lamps}\nwindows: {windows}\nglows: {glows}\nfloodlights: {floods}";
        }

        /// <summary>One shadowless spot light on each apron mast; Airport Night Lights fades them in at night.</summary>
        static string Floodlights(AirportNightLights al)
        {
            var old = al.transform.Find(FloodName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var masts = al.airport.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => Regex.IsMatch(r.name, @"^High Beam Lights_\d+$")).ToList();
            var root = new GameObject(FloodName);
            root.transform.SetParent(al.transform, false);
            al.floodlights = root;
            al.floodLights.Clear();
            al.floodValues.Clear();
            foreach (var mast in masts)
            {
                var b = mast.bounds;
                var go = new GameObject("Flood " + mast.name);
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(b.center.x, b.max.y + 0.5f, b.center.z);
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var light = go.AddComponent<Light>();
                light.type = LightType.Spot;
                light.spotAngle = 150f;
                light.innerSpotAngle = 90f;
                light.range = 110f;
                light.color = new Color(1f, 0.93f, 0.82f);
                light.shadows = LightShadows.None;
                al.floodLights.Add(light);
                al.floodValues.Add(9000f);
            }
            return $"{masts.Count} masts";
        }

        public static string Optimize()
        {
            if (Application.isPlaying) return "leave Play mode first";
            string models = Models();
            int textures = Textures();
            int culled = CullTinyObjects();
            Antialiasing();
            AssetDatabase.SaveAssets();
            return $"{models}; {textures} textures with WebGL and Android settings; {culled} small objects culled when tiny; MSAA set";
        }

        /// <summary>Light mesh compression; no lights or cameras from the model file (its own Sun lit the airport at night).</summary>
        static string Models()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { AirportFolder }))
            {
                var mi = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as ModelImporter;
                if (mi == null) continue;
                mi.isReadable = false;
                mi.meshCompression = ModelImporterMeshCompression.Low;
                mi.meshOptimizationFlags = MeshOptimizationFlags.Everything;
                mi.importBlendShapes = false;
                mi.importLights = false;
                mi.importCameras = false;
                mi.importAnimation = false;
                mi.animationType = ModelImporterAnimationType.None;
                mi.SaveAndReimport();
                n++;
            }
            return n + " models";
        }

        /// <summary>Same resolution. WebGL: crunched DXT (small download). Android: ASTC, 4x4 for normal maps, 6x6 for the rest.</summary>
        static int Textures()
        {
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { AirportFolder }))
            {
                var ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (ti == null) continue;
                bool normal = ti.textureType == TextureImporterType.NormalMap;
                bool alpha = ti.DoesSourceTextureHaveAlpha();
                ti.isReadable = false;

                var web = ti.GetDefaultPlatformTextureSettings();
                web.name = "WebGL";
                web.overridden = true;
                web.format = normal || alpha ? TextureImporterFormat.DXT5Crunched : TextureImporterFormat.DXT1Crunched;
                web.compressionQuality = 100;
                ti.SetPlatformTextureSettings(web);

                var android = ti.GetDefaultPlatformTextureSettings();
                android.name = "Android";
                android.overridden = true;
                android.format = normal ? TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6;
                android.compressionQuality = 100;
                ti.SetPlatformTextureSettings(android);

                ti.SaveAndReimport();
                n++;
            }
            return n;
        }

        /// <summary>Stops drawing small objects (aircraft parts, fixtures, decals) once they cover only a few pixels.</summary>
        static int CullTinyObjects()
        {
            var al = Object.FindFirstObjectByType<AirportNightLights>();
            if (al == null || al.airport == null) return 0;
            int n = 0;
            foreach (var r in al.airport.GetComponentsInChildren<MeshRenderer>(true))
            {
                var s = r.bounds.size;
                if (Mathf.Max(s.x, Mathf.Max(s.y, s.z)) > SmallObject) continue;
                if (SignBoardSize.Boards().Contains(r)) continue;
                if (r.transform.childCount > 0 || r.GetComponent<LODGroup>() != null || r.GetComponentInParent<LODGroup>() != null) continue;
                if (r.bounds.size.y < 0.6f && r.bounds.max.y < 0.5f && r.sharedMaterial != null && (r.sharedMaterial.name.Contains("Atlas 2M") || r.sharedMaterial.name == "CW_Marking")) continue;   // ground paint
                var group = r.gameObject.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(CullHeight, new Renderer[] { r }) });
                group.RecalculateBounds();
                n++;
            }
            EditorSceneManager.MarkSceneDirty(al.airport.scene);
            return n;
        }

        /// <summary>4x MSAA on the PC and WebGL asset, 2x on the mobile asset.</summary>
        static void Antialiasing()
        {
            Set("Assets/City/Settings/PC_RPAsset.asset", 4);
            Set("Assets/City/Settings/Mobile_RPAsset.asset", 2);

            void Set(string path, int msaa)
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (asset == null) return;
                asset.msaaSampleCount = msaa;
                EditorUtility.SetDirty(asset);
            }
        }
    }
}
