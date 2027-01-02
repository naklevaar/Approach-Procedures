using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CloudWatch.EditorTools
{
    /// <summary>Tools > Cloud Watch > Airport > 4 Add Scenery: reflective glass, worn ground and car park lamps. Safe to run again.</summary>
    public static class AirportScenery
    {
        const string Folder = "Assets/Runway/Scenery";
        const string RootName = "Parking Lamps";
        const float PostHeight = 11f;
        // car park of this airport model (world x, z)
        static readonly float[] LampX = { 15f, 128f, 242f, 330f };
        static readonly float[] LampZ = { 15f, -80f, -180f, -280f, -375f };

        [MenuItem("Tools/Cloud Watch/Airport/4 Add Scenery", false, 53)]
        public static void Menu() => Debug.Log("[Airport] " + Apply());

        public static string Apply()
        {
            var al = Object.FindFirstObjectByType<AirportNightLights>();
            if (al == null || al.airport == null) return "no Airport Night Lights";
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Runway", "Scenery");
            string result = $"{Glass(al)} glass materials, {Ground(al)} ground meshes, {Lamps(al)} street and car park lamps, {Boards(al)} sign boards, {Obstruction(al)} red obstruction lights, {Boundary(al)} east wall pieces";
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(al.airport.scene);
            return result;
        }

        /// <summary>Dark, mirror-like glass that picks up the sky. The night windows keep their glow.</summary>
        static int Glass(AirportNightLights al)
        {
            var glass = al.airport.GetComponentsInChildren<MeshRenderer>(true)
                .SelectMany(r => r.sharedMaterials)
                .Where(m => m != null && m.name.Contains("Glass") && !m.name.Contains("Light") && m.HasProperty("_Metallic"))
                .Distinct().ToList();
            foreach (var m in glass)
            {
                m.SetColor("_BaseColor", new Color(0.48f, 0.60f, 0.72f, 1f));
                m.SetFloat("_Metallic", 0.85f);
                m.SetFloat("_Smoothness", 0.93f);
                EditorUtility.SetDirty(m);
            }
            return glass.Count;
        }

        /// <summary>Gives the flat ground meshes the Airfield Ground shader (copies; the model's materials stay as they are).</summary>
        static int Ground(AirportNightLights al)
        {
            var shader = Shader.Find("Cloud Watch/Airfield Ground");
            var made = new Dictionary<Material, Material>();
            int n = 0;
            foreach (var r in al.airport.GetComponentsInChildren<MeshRenderer>(true))
            {
                var b = r.bounds;
                if (b.max.y > 0.5f || b.size.y > 1.6f) continue;
                var mats = r.sharedMaterials;
                bool hit = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || (m.name != "Atlas 2M" && m.name != "atlas 3")) continue;
                    if (!made.TryGetValue(m, out var c))
                    {
                        string path = $"{Folder}/CW_Ground_{m.name}.mat";
                        c = AssetDatabase.LoadAssetAtPath<Material>(path);
                        if (c == null) AssetDatabase.CreateAsset(c = new Material(shader), path);
                        c.shader = shader;
                        c.SetTexture("_BaseMap", m.GetTexture("_BaseMap"));
                        c.SetTextureScale("_BaseMap", m.GetTextureScale("_BaseMap"));
                        c.SetTextureOffset("_BaseMap", m.GetTextureOffset("_BaseMap"));
                        c.SetColor("_BaseColor", m.GetColor("_BaseColor"));
                        c.SetTexture("_BumpMap", m.GetTexture("_BumpMap"));
                        c.SetFloat("_BumpScale", m.GetFloat("_BumpScale"));
                        c.SetFloat("_Smoothness", Mathf.Min(m.GetFloat("_Smoothness"), 0.15f));
                        EditorUtility.SetDirty(c);
                        made[m] = c;
                    }
                    mats[i] = c;
                    hit = true;
                }
                if (!hit) continue;
                r.sharedMaterials = mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                n++;
            }
            // a second run: the meshes already carry the copies
            if (n == 0) n = al.airport.GetComponentsInChildren<MeshRenderer>(true).Count(r => r.sharedMaterials.Any(m => m != null && m.shader == shader));
            return n;
        }

        static int Lamps(AirportNightLights al)
        {
            var old = al.airport.transform.Find(RootName);
            if (old != null)
            {
                foreach (var r in old.GetComponentsInChildren<Renderer>(true)) al.nightOnly.Remove(r);
                Object.DestroyImmediate(old.gameObject);
            }
            al.enabled = false;
            var root = new GameObject(RootName);
            root.transform.SetParent(al.airport.transform, false);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var places = (from x in LampX from z in LampZ select new Vector3(x, 0f, z)).ToList();
            int parked = places.Count;
            places.AddRange(RoadLamps());

            // posts and heads, one mesh
            var cylinder = Primitive(PrimitiveType.Cylinder);
            var cube = Primitive(PrimitiveType.Cube);
            var parts = new List<CombineInstance>();
            foreach (var p in places)
            {
                parts.Add(new CombineInstance { mesh = cylinder, transform = Matrix4x4.TRS(p + Vector3.up * (PostHeight / 2f), Quaternion.identity, new Vector3(0.28f, PostHeight / 2f, 0.28f)) });
                parts.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(p + Vector3.up * PostHeight, Quaternion.identity, new Vector3(1.5f, 0.22f, 0.55f)) });
            }
            var posts = new Mesh { name = "ParkingPosts" };
            posts.CombineMeshes(parts.ToArray());
            var metal = Load($"{Folder}/CW_ParkingPost.mat", Shader.Find("Universal Render Pipeline/Lit"));
            metal.SetColor("_BaseColor", new Color(0.18f, 0.19f, 0.21f));
            metal.SetFloat("_Metallic", 0.6f);
            metal.SetFloat("_Smoothness", 0.45f);
            Child(root, "Posts", Save(posts, $"{Folder}/ParkingPosts.asset"), metal);

            // glow sprites, in the airfield glow shader's quad format
            var corners = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
            var v = new Vector3[places.Count * 4];
            var uv = new Vector2[v.Length];
            var steady = new Vector2[v.Length];
            var colour = new Color[v.Length];
            var tri = new int[places.Count * 6];
            for (int i = 0; i < places.Count; i++)
            {
                for (int c = 0; c < 4; c++)
                {
                    v[i * 4 + c] = places[i] + Vector3.up * (PostHeight - 0.25f);
                    uv[i * 4 + c] = corners[c];
                    colour[i * 4 + c] = new Color(1f, 0.78f, 0.48f);
                }
                int b = i * 4;
                new[] { b, b + 2, b + 1, b, b + 3, b + 2 }.CopyTo(tri, i * 6);
            }
            var glow = new Mesh { name = "ParkingGlow", vertices = v, uv = uv, uv2 = steady, colors = colour, triangles = tri };
            glow.RecalculateBounds();
            var bounds = glow.bounds;
            bounds.Expand(8f);
            glow.bounds = bounds;
            var lamp = Load($"{Folder}/CW_ParkingGlow.mat", Shader.Find("Cloud Watch/Runway Light"));
            var airfield = AssetDatabase.LoadAssetAtPath<Material>("Assets/Runway/Lamps/CW_LampGlow.mat");
            if (airfield != null) lamp.CopyPropertiesFromMaterial(airfield);
            lamp.SetFloat("_Size", 2.2f);
            lamp.SetFloat("_CrowdStart", 900f);
            lamp.SetFloat("_GlowBrightness", 0.6f);
            lamp.SetFloat("_NearBoost", 1.5f);
            var sprites = Child(root, "Glow", Save(glow, $"{Folder}/ParkingGlow.asset"), lamp);
            al.nightOnly.Add(sprites);
            if (!al.haloMaterials.Contains(lamp)) { al.haloMaterials.Add(lamp); al.haloValues.Add(2.5f); }

            var pools = root.AddComponent<ParkingLights>();
            pools.lamps = places.Select(p => p + Vector3.up * PostHeight).ToList();
            pools.poolMap = Bake(places, parked, out pools.area);
            al.enabled = true;
            EditorUtility.SetDirty(al);
            return places.Count;
        }

        /// <summary>The road in from the city: both sides of the straight, then along the outer edge of its two branches.</summary>
        static IEnumerable<Vector3> RoadLamps()
        {
            // forecourt between the terminal and the car park: the loop road, then a few on the lawn
            for (float x = -322f; x <= -34f; x += 57.6f)
            {
                yield return new Vector3(x, 0f, 37f);
                yield return new Vector3(x, 0f, -397f);
            }
            for (float z = -324f; z <= -36f; z += 72f)
            {
                yield return new Vector3(-322f, 0f, z);
                yield return new Vector3(-35f, 0f, z);
            }
            yield return new Vector3(-245f, 0f, -180f);               // between the two walkways
            yield return new Vector3(-190f, 0f, -180f);
            foreach (float x in new[] { -250f, -180f, -110f })
            {
                yield return new Vector3(x, 0f, -45f);
                yield return new Vector3(x, 0f, -315f);
            }

            for (float x = 660f; x <= 1560f; x += 56f)
            {
                yield return new Vector3(x, 0f, -141f);
                yield return new Vector3(x, 0f, -219f);
            }
            for (int i = 0; i < 5; i++)
            {
                float t = i / 5f;
                var north = Vector3.Lerp(new Vector3(372f, 0f, 41f), new Vector3(646f, 0f, -142f), t);
                yield return north;
                yield return new Vector3(north.x, 0f, -360f - north.z);          // mirrored about the road
            }
        }

        /// <summary>The pools of light as a small greyscale map, 2 m a pixel: wide pools in the car park, tighter on the road.</summary>
        static Texture2D Bake(List<Vector3> places, int parked, out Vector4 area)
        {
            const float Step = 2f, Park = 80f, Road = 66f;
            var min = new Vector2(places.Min(p => p.x) - Park, places.Min(p => p.z) - Park);
            var max = new Vector2(places.Max(p => p.x) + Park, places.Max(p => p.z) + Park);
            int w = Mathf.CeilToInt((max.x - min.x) / Step), h = Mathf.CeilToInt((max.y - min.y) / Step);
            area = new Vector4(min.x, min.y, min.x + w * Step, min.y + h * Step);
            var light = new float[w * h];
            for (int i = 0; i < places.Count; i++)
            {
                float r = i < parked ? Park : Road;
                var p = places[i];
                int x0 = Mathf.Max(0, (int)((p.x - r - min.x) / Step)), x1 = Mathf.Min(w - 1, (int)((p.x + r - min.x) / Step));
                int y0 = Mathf.Max(0, (int)((p.z - r - min.y) / Step)), y1 = Mathf.Min(h - 1, (int)((p.z + r - min.y) / Step));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (min.x + (x + .5f) * Step - p.x) / r, dz = (min.y + (y + .5f) * Step - p.z) / r;
                    float f = Mathf.Clamp01(1f - dx * dx - dz * dz);
                    light[y * w + x] += f * f;
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.R8, false, true) { name = "LampPools", wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(light.Select(v => new Color(Mathf.Min(v, 1.6f) / 1.6f, 0f, 0f)).ToArray());
            tex.Apply(false, false);
            const string path = Folder + "/LampPools.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        /// <summary>
        /// Taxiway and runway sign boards at a size readable from the cockpit (about 1.5 m tall)
        /// and lit from within at night (group "Airfield signs"). Painted markings on the ground are left alone.
        /// </summary>
        static int Boards(AirportNightLights al)
        {
            const float Grow = 2.2f, Bottom = -0.72f;                  // Bottom: the ground surface at the signs
            const string group = "Airfield signs";
            var boards = SignBoardSize.Boards();

            // a fresh model: grow the boards and stand them on the ground. Otherwise keep the size chosen in Sign Board Size.
            if (boards.Count > 0 && boards.All(r => Mathf.Abs(SignBoardSize.Current(r.transform) - 1f) < 0.01f))
            {
                SignBoardSize.Resize(Grow);
                foreach (var r in boards)
                {
                    r.transform.position += Vector3.up * (Bottom - r.bounds.min.y);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r.transform);
                }
            }
            foreach (var r in boards)
            {
                var lod = r.GetComponent<LODGroup>();
                if (lod != null) Object.DestroyImmediate(lod);         // boards must stay visible from far down the taxiway
            }

            // lettering stays sharp seen at a slant
            foreach (var texture in boards.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.GetTexture("_BaseMap")).Distinct())
                if (texture != null && AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) is TextureImporter ti && ti.anisoLevel < 8)
                {
                    ti.anisoLevel = 8;
                    ti.SaveAndReimport();
                }

            SignBoardSize.BuildLegs();

            // glowing copies of the sign material
            var lit = al.groups.FirstOrDefault(g => g.name == group);
            if (lit == null) al.groups.Add(lit = new AirportNightLights.Group { name = group, color = Color.white, dayStops = -10f, nightStops = 2.6f, useMinimum = false });
            lit.materials.Clear();
            al.enabled = false;
            foreach (var r in boards)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    var c = Load($"{Folder}/CW_AirfieldSign.mat", mats[i].shader);
                    if (mats[i] != c) c.CopyPropertiesFromMaterial(mats[i]);
                    c.EnableKeyword("_EMISSION");
                    c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                    c.SetTexture("_EmissionMap", c.GetTexture("_BaseMap"));
                    c.SetColor("_EmissionColor", new Color(.002f, .002f, .002f));
                    mats[i] = c;
                    if (!lit.materials.Contains(c)) lit.materials.Add(c);
                }
                r.sharedMaterials = mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }
            al.enabled = true;

            EditorUtility.SetDirty(al);
            return boards.Count;
        }


        /// <summary>
        /// Steady red obstruction lights marking buildings, the tower, masts and antennas at night: on every fitting the
        /// model has, plus the apron masts and the car park building. They keep their strength far away.
        /// </summary>
        static int Obstruction(AirportNightLights al)
        {
            const string rootName = "Obstruction Lights", group = "Obstruction lights";
            var old = al.airport.transform.Find(rootName);
            if (old != null)
            {
                foreach (var r in old.GetComponentsInChildren<Renderer>(true)) al.nightOnly.Remove(r);
                Object.DestroyImmediate(old.gameObject);
            }
            var all = al.airport.GetComponentsInChildren<MeshRenderer>(true);
            var places = new List<Vector3>();
            var fittings = all.Where(r => r.name.StartsWith("Obstacle marking Lights")).ToList();
            foreach (var r in fittings) places.Add(new Vector3(r.bounds.center.x, r.bounds.max.y + 0.15f, r.bounds.center.z));
            foreach (var r in all.Where(r => System.Text.RegularExpressions.Regex.IsMatch(r.name, @"^High Beam Lights_\d+$")))
                places.Add(new Vector3(r.bounds.center.x, r.bounds.max.y + 0.4f, r.bounds.center.z));
            places.AddRange(RoofCorners(all.Where(r => r.name == "Cylinder.026" || r.name == "Cylinder.027")));

            // the fittings themselves glow red as well
            al.enabled = false;
            var lens = al.groups.FirstOrDefault(g => g.name == group);
            if (lens == null) al.groups.Add(lens = new AirportNightLights.Group { name = group, color = new Color(1f, 0.02f, 0.01f), dayStops = -10f, nightStops = 4f });
            foreach (var r in fittings)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.Contains("Obstacle")) continue;
                    var c = Load($"{Folder}/CW_ObstacleLens.mat", mats[i].shader);
                    if (mats[i] != c) c.CopyPropertiesFromMaterial(mats[i]);
                    c.EnableKeyword("_EMISSION");
                    c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                    c.SetColor("_EmissionColor", new Color(.002f, .002f, .002f));
                    mats[i] = c;
                    if (!lens.materials.Contains(c)) lens.materials.Add(c);
                }
                r.sharedMaterials = mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            }

            var corners = new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };
            var v = new Vector3[places.Count * 4];
            var uv = new Vector2[v.Length];
            var colour = new Color[v.Length];
            var tri = new int[places.Count * 6];
            for (int i = 0; i < places.Count; i++)
            {
                for (int c = 0; c < 4; c++) { v[i * 4 + c] = places[i]; uv[i * 4 + c] = corners[c]; colour[i * 4 + c] = new Color(1f, 0.05f, 0.02f); }
                int b = i * 4;
                new[] { b, b + 2, b + 1, b, b + 3, b + 2 }.CopyTo(tri, i * 6);
            }
            var mesh = new Mesh { name = "ObstructionGlow", vertices = v, uv = uv, uv2 = new Vector2[v.Length], colors = colour, triangles = tri };
            mesh.RecalculateBounds();
            var bounds = mesh.bounds;
            bounds.Expand(30f);
            mesh.bounds = bounds;
            var glow = Load($"{Folder}/CW_ObstacleGlow.mat", Shader.Find("Cloud Watch/Runway Light"));
            var set = new (string, float)[] { ("_Size", 1.8f), ("_MinPixels", 8f), ("_CoreFraction", 0.16f), ("_MinCorePixels", 1.7f), ("_FarCorePixels", 2f),
                ("_CoreBrightness", 2.4f), ("_GlowBrightness", 0.55f), ("_Falloff", 8f), ("_DistanceDim", 0.15f), ("_NearFade", 2f), ("_NearLevel", 0.6f),
                ("_FullDistance", 300f), ("_FarLevel", 0.85f), ("_CoreColour", 0.9f), ("_NearBoost", 1f), ("_CrowdStart", 20000f), ("_CrowdFloor", 1f) };
            foreach (var (name, value) in set) glow.SetFloat(name, value);
            var root = new GameObject(rootName);
            root.transform.SetParent(al.airport.transform, false);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var sprites = Child(root, "Glow", Save(mesh, $"{Folder}/ObstructionGlow.asset"), glow);
            al.nightOnly.Add(sprites);
            int h = al.haloMaterials.IndexOf(glow);
            if (h < 0) { al.haloMaterials.Add(glow); al.haloValues.Add(3.5f); }
            al.enabled = true;
            EditorUtility.SetDirty(al);
            return places.Count;
        }

        /// <summary>The four outermost points of a roof, found by dropping rays on it.</summary>
        static IEnumerable<Vector3> RoofCorners(IEnumerable<MeshRenderer> parts)
        {
            var hits = new List<Vector3>();
            foreach (var r in parts)
            {
                var go = new GameObject("roof probe") { hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                go.transform.localScale = r.transform.lossyScale;
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                Physics.SyncTransforms();
                var b = r.bounds;
                for (float x = b.min.x + 1f; x < b.max.x; x += 3f)
                for (float z = b.min.z + 1f; z < b.max.z; z += 3f)
                    if (collider.Raycast(new Ray(new Vector3(x, b.max.y + 20f, z), Vector3.down), out var hit, 200f) && hit.point.y > 8f) hits.Add(hit.point);
                Object.DestroyImmediate(go);
            }
            if (hits.Count == 0) return hits;
            var picks = new[] { hits.OrderBy(p => p.x + p.z).First(), hits.OrderBy(p => p.x - p.z).First(), hits.OrderByDescending(p => p.x + p.z).First(), hits.OrderByDescending(p => p.x - p.z).First() };
            return picks.Select(p => p + Vector3.up * 0.5f).ToList();
        }

        /// <summary>
        /// The model has no wall along the east side of the airfield: copies of its own straight wall close it. The
        /// perimeter road, only a centimetre above the grass, is lifted so the grass cannot show through from afar.
        /// </summary>
        static int Boundary(AirportNightLights al)
        {
            const string rootName = "East Wall";
            const float X = -389.6f;
            foreach (var r in al.airport.GetComponentsInChildren<MeshRenderer>(true))
                if ((r.name == "Perimeter Road" || r.name == "Perimeter Road Corner Line") && r.bounds.max.y < -1.08f)
                {
                    r.transform.position += Vector3.up * 0.07f;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(r.transform);
                }

            var old = al.airport.transform.Find(rootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var source = al.airport.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == "Wall.006");
            if (source == null) return 0;
            var root = new GameObject(rootName);
            root.transform.SetParent(al.airport.transform, false);
            // from the south corner to the landside wall, then on from the landside to the north corner
            var runs = new[] { (-1554f, -439f, 1), (64f, 1402f, 2) };
            int n = 0;
            foreach (var (from, to, pieces) in runs)
            {
                float length = (to - from) / pieces;
                for (int i = 0; i < pieces; i++)
                {
                    var wall = Object.Instantiate(source.gameObject);
                    wall.name = "Wall East " + n;
                    var lod = wall.GetComponent<LODGroup>();
                    if (lod != null) Object.DestroyImmediate(lod);
                    var t = wall.transform;
                    t.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                    t.localScale = source.transform.lossyScale;
                    var scale = t.localScale;
                    scale.x *= length / source.bounds.size.x;            // the mesh runs along its own x
                    t.localScale = scale;
                    t.rotation = Quaternion.Euler(0f, 90f, 0f) * t.rotation;
                    var renderer = wall.GetComponent<MeshRenderer>();
                    var target = new Vector3(X, source.bounds.center.y, from + length * (i + 0.5f));
                    t.position += target - renderer.bounds.center;
                    t.SetParent(root.transform, true);
                    n++;
                }
            }
            // short returns that join this wall to the walls round the car park
            foreach (var (z, from, to) in new[] { (-421.4f, -389.6f, -325f), (62f, -389.6f, -327f) })
            {
                var wall = Object.Instantiate(source.gameObject);
                wall.name = "Wall East " + n++;
                var lod = wall.GetComponent<LODGroup>();
                if (lod != null) Object.DestroyImmediate(lod);
                var t = wall.transform;
                t.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                var scale = source.transform.lossyScale;
                scale.x *= (to - from) / source.bounds.size.x;
                t.localScale = scale;
                var renderer = wall.GetComponent<MeshRenderer>();
                t.position += new Vector3((from + to) / 2f, source.bounds.center.y, z) - renderer.bounds.center;
                t.SetParent(root.transform, true);
            }
            return n;
        }

        static Mesh Primitive(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return mesh;
        }

        static Material Load(string path, Shader shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(shader), path);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Mesh Save(Mesh mesh, string path)
        {
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static MeshRenderer Child(GameObject root, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }
    }
}
