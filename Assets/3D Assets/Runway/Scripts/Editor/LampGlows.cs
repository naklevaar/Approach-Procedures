using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CloudWatch.EditorTools
{
    /// <summary>
    /// Tools > Cloud Watch > Build Lamp Glows: a glow sprite on every airfield lamp lens, like a real lamp seen at night
    /// (a hot core with a soft halo that stays a sharp point far out on the approach). Each lens is found as one
    /// connected piece of the lamp meshes (housings excluded by the lamp materials' "Glowing Part"), coloured by its
    /// Airport Night Lights group, and drawn with the Cloud Watch/Runway Light shader. Airport Night Lights fades the
    /// glows in at night and switches them off by day. Run again after changing the airport or the lamp colours.
    /// </summary>
    public static class LampGlows
    {
        const string Folder = "Assets/3D Assets/Runway/Lamps/Glow";
        const string MaterialPath = "Assets/3D Assets/Runway/Lamps/CW_LampGlow.mat";
        const string RootName = "Lamp Glows";
        const float Tile = 300f;              // glow meshes are split into tiles of this size for culling
        const float MaxLens = 3f;             // a connected piece bigger than this is not a lamp lens

        [MenuItem("Tools/Cloud Watch/Build Lamp Glows")]
        public static void Menu() => Debug.Log("[Lamps] " + Build());

        struct Lamp { public Vector3 p; public Color c; public Vector2 flash; }

        public static string Build()
        {
            var al = Object.FindFirstObjectByType<AirportNightLights>();
            if (al == null || al.airport == null) return "no Airport Night Lights";
            var lampShader = Shader.Find("Cloud Watch/Lamp");
            var glowShader = Shader.Find("Cloud Watch/Runway Light");
            if (lampShader == null || glowShader == null) return "lamp shaders missing";

            var colour = new Dictionary<Material, Color>();
            foreach (var g in al.groups) foreach (var m in g.materials) if (m != null) colour[m] = g.color;

            // remove an earlier build
            var oldRoot = al.airport.transform.Find(RootName);
            if (oldRoot != null)
            {
                foreach (var r in oldRoot.GetComponentsInChildren<Renderer>(true)) al.nightOnly.Remove(r);
                Object.DestroyImmediate(oldRoot.gameObject);
            }

            var lamps = new List<Lamp>();
            var maskCache = new Dictionary<Texture, Color32[]>();
            int sources = 0;
            foreach (var r in al.airport.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var mats = r.sharedMaterials;
                bool any = false;
                foreach (var m in mats) if (m != null && m.shader == lampShader && m.GetFloat("_MaskMode") < 1.5f) any = true;
                if (!any) continue;
                sources++;
                int first = lamps.Count;
                Collect(r.transform, mf.sharedMesh, mats, lampShader, colour, maskCache, lamps);
                Flash(r, lamps, first);
            }
            if (lamps.Count == 0) return "no lamp lenses found";

            // material
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(glowShader);
                // real airfield lamps: a small white-hot core in a soft halo, sharp points far out, gentle up close
                mat.SetFloat("_Size", 0.9f);
                mat.SetFloat("_MinPixels", 7f);
                mat.SetFloat("_CoreFraction", 0.12f);
                mat.SetFloat("_MinCorePixels", 1.4f);
                mat.SetFloat("_CoreBrightness", 2.0f);
                mat.SetFloat("_GlowBrightness", 0.3f);
                mat.SetFloat("_Falloff", 10f);
                mat.SetFloat("_DistanceDim", 0.45f);
                mat.SetFloat("_NearFade", 2f);
                mat.SetFloat("_NearLevel", 0.35f);
                mat.SetFloat("_FullDistance", 600f);
                mat.SetFloat("_FarLevel", 0.55f);
                mat.SetFloat("_CoreColour", 0.6f);
                mat.SetFloat("_FarCorePixels", 2.4f);
                mat.enableInstancing = false;
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }

            // meshes, one per tile
            if (AssetDatabase.IsValidFolder(Folder)) AssetDatabase.DeleteAsset(Folder);
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var tiles = new Dictionary<Vector2Int, List<Lamp>>();
            foreach (var l in lamps)
            {
                var k = new Vector2Int(Mathf.FloorToInt(l.p.x / Tile), Mathf.FloorToInt(l.p.z / Tile));
                if (!tiles.TryGetValue(k, out var list)) tiles[k] = list = new List<Lamp>();
                list.Add(l);
            }
            var root = new GameObject(RootName);
            root.transform.SetParent(al.airport.transform, false);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            root.transform.localScale = Vector3.one;
            var corners = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
            int t = 0;
            foreach (var kv in tiles)
            {
                var list = kv.Value;
                var centre = Vector3.zero;
                foreach (var l in list) centre += l.p;
                centre /= list.Count;
                var v = new Vector3[list.Count * 4];
                var uv = new Vector2[v.Length];
                var col = new Color[v.Length];
                var flash = new Vector2[v.Length];
                var idx = new int[list.Count * 6];
                for (int i = 0; i < list.Count; i++)
                {
                    for (int c = 0; c < 4; c++) { v[i * 4 + c] = list[i].p - centre; uv[i * 4 + c] = corners[c]; col[i * 4 + c] = list[i].c; flash[i * 4 + c] = list[i].flash; }
                    int b = i * 4;
                    idx[i * 6] = b; idx[i * 6 + 1] = b + 2; idx[i * 6 + 2] = b + 1;
                    idx[i * 6 + 3] = b; idx[i * 6 + 4] = b + 3; idx[i * 6 + 5] = b + 2;
                }
                var mesh = new Mesh { name = "LampGlow_" + t, indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.vertices = v; mesh.uv = uv; mesh.uv2 = flash; mesh.colors = col; mesh.triangles = idx;
                mesh.RecalculateBounds();
                var bb = mesh.bounds; bb.Expand(8f); mesh.bounds = bb;    // the sprites grow on screen around their centre
                AssetDatabase.CreateAsset(mesh, $"{Folder}/LampGlow_{t}.asset");
                var go = new GameObject("Glow " + t);
                go.transform.SetParent(root.transform, false);
                go.transform.position = centre;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                al.nightOnly.Add(mr);
                t++;
            }

            // Airport Night Lights fades the glow material's _Intensity with the night
            int h = al.haloMaterials.IndexOf(mat);
            if (h < 0) { al.haloMaterials.Add(mat); al.haloValues.Add(2.5f); }
            else while (al.haloValues.Count < al.haloMaterials.Count) al.haloValues.Add(2.5f);
            al.dayMaterials.Remove(mat);
            al.enabled = false;
            al.enabled = true;
            EditorUtility.SetDirty(al);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(al.gameObject.scene);
            return $"{lamps.Count} lamp glows from {sources} lamp meshes in {t} tiles (brightness: Airport Night Lights > Halo Scale / Halo Values; look: {MaterialPath})";
        }

        /// <summary>
        /// Runway end identifier lamps flash together once a second. Approach flashers run towards the runway once a
        /// second. Sets the glow sprites and the lamp materials alike.
        /// </summary>
        static void Flash(MeshRenderer r, List<Lamp> lamps, int first)
        {
            bool reil = r.name.StartsWith("Reil light"), run = r.name.StartsWith("Approach Lights BLINK");
            if (!reil && !run) return;
            float rate = 1f, far = 0f, span = 0f;
            if (run)
            {
                var b = r.bounds;
                var city = AirportSetup.FindOptionalSceneObject("CityGenerator");
                float centerZ = city != null ? AirportSetup.GetOptionalMember(city, "airportCenter", Vector2.zero).y : 0f;
                bool north = b.center.z > centerZ;
                far = north ? b.max.z : b.min.z;
                span = north ? -b.size.z : b.size.z;
            }
            for (int i = first; i < lamps.Count; i++)
            {
                var l = lamps[i];
                l.flash = new Vector2(run ? 0.8f * Mathf.Clamp01((l.p.z - far) / span) : 0f, rate);
                lamps[i] = l;
            }
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || !m.HasProperty("_FlashRate")) continue;
                m.SetFloat("_FlashRate", rate);
                m.SetFloat("_FlashFarZ", far);
                m.SetFloat("_FlashSpan", span);
                EditorUtility.SetDirty(m);
            }
        }

        static void Collect(Transform tr, Mesh src, Material[] mats, Shader lampShader, Dictionary<Material, Color> colour,
                            Dictionary<Texture, Color32[]> maskCache, List<Lamp> lamps)
        {
            var mesh = Object.Instantiate(src);
            var so = new SerializedObject(mesh);
            so.FindProperty("m_IsReadable").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            var verts = mesh.vertices;
            var uvs = mesh.uv;
            for (int i = 0; i < verts.Length; i++) verts[i] = tr.TransformPoint(verts[i]);

            // weld by position (1 cm) so lens pieces that share a corner but not a vertex index join up
            var weld = new int[verts.Length];
            var keys = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < verts.Length; i++)
            {
                var k = Vector3Int.RoundToInt(verts[i] * 100f);
                if (!keys.TryGetValue(k, out int id)) keys[k] = id = keys.Count;
                weld[i] = id;
            }

            for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
            {
                var m = mats[s];
                if (m == null || m.shader != lampShader) continue;
                float mode = m.GetFloat("_MaskMode");
                if (mode > 1.5f) continue;
                Color32[] mask = null;
                int mw = 0;
                if (mode > 0.5f)
                {
                    var tex = m.GetTexture("_EmissionMap");
                    if (tex == null || uvs.Length != verts.Length) continue;
                    mask = ReadMask(tex, maskCache);
                    mw = 256;
                }
                var tri = mesh.GetTriangles(s);
                var parent = new int[keys.Count];
                for (int i = 0; i < parent.Length; i++) parent[i] = i;
                var used = new bool[keys.Count];
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    int a = tri[i], b = tri[i + 1], c = tri[i + 2];
                    if (mask != null)
                    {
                        var u = (uvs[a] + uvs[b] + uvs[c]) / 3f;
                        int px = Mathf.Clamp((int)((u.x - Mathf.Floor(u.x)) * mw), 0, mw - 1), py = Mathf.Clamp((int)((u.y - Mathf.Floor(u.y)) * mw), 0, mw - 1);
                        var p = mask[py * mw + px];
                        if (Mathf.Max(p.r, Mathf.Max(p.g, p.b)) < 110) continue;
                    }
                    int wa = weld[a], wb = weld[b], wc = weld[c];
                    used[wa] = used[wb] = used[wc] = true;
                    Union(parent, wa, wb); Union(parent, wa, wc);
                }
                var islands = new Dictionary<int, Bounds>();
                for (int i = 0; i + 2 < tri.Length; i += 3)
                    for (int j = 0; j < 3; j++)
                    {
                        int w = weld[tri[i + j]];
                        if (!used[w]) continue;
                        int rt = Find(parent, w);
                        if (islands.TryGetValue(rt, out var bb)) { bb.Encapsulate(verts[tri[i + j]]); islands[rt] = bb; }
                        else islands[rt] = new Bounds(verts[tri[i + j]], Vector3.zero);
                    }
                Color c0 = colour.TryGetValue(m, out var gc) ? gc : Color.white;
                var lin = c0.linear;
                foreach (var bb in islands.Values)
                {
                    float e = Mathf.Max(bb.size.x, Mathf.Max(bb.size.y, bb.size.z));
                    if (e > MaxLens || e < 0.005f) continue;
                    lamps.Add(new Lamp { p = bb.center, c = new Color(lin.r, lin.g, lin.b, 1f) });
                }
            }
            Object.DestroyImmediate(mesh);
        }

        static Color32[] ReadMask(Texture tex, Dictionary<Texture, Color32[]> cache)
        {
            if (cache.TryGetValue(tex, out var px)) return px;
            var rt = RenderTexture.GetTemporary(256, 256, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t2 = new Texture2D(256, 256, TextureFormat.RGBA32, false, true);
            t2.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
            t2.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            px = t2.GetPixels32();
            Object.DestroyImmediate(t2);
            cache[tex] = px;
            return px;
        }

        static int Find(int[] p, int i) { while (p[i] != i) { p[i] = p[p[i]]; i = p[i]; } return i; }
        static void Union(int[] p, int a, int b) { a = Find(p, a); b = Find(p, b); if (a != b) p[a] = b; }
    }
}
