using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CloudWatch.EditorTools
{
    /// <summary>
    /// Rebuilds the airport's painted lines for the Cloud Watch/Marking shader, so they do not flicker or vanish from far away:
    /// only the top faces are kept, each vertex learns which way the strip's edge faces and how wide the strip is,
    /// the paint colour is read from the atlas once (no mip bleeding), and tiny-object culling is taken off.
    /// Objects already converted are left alone.
    /// </summary>
    public static class MarkingPaint
    {
        const string MaterialPath = "Assets/Runway/Materials/CW_Marking.mat";
        const string MeshPath = "Assets/Runway/Model/CW_Markings.asset";

        [MenuItem("Tools/Cloud Watch/Airport/5 Steady Markings")]
        static void Menu() => Debug.Log(Run());

        public static string Run()
        {
            var root = GameObject.Find("Optimized Airport");
            if (root == null) return "No 'Optimized Airport' in the scene";
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("Cloud Watch/Marking")), MaterialPath);

            var textures = new Dictionary<Texture, Texture2D>();
            var done = new Dictionary<string, Mesh>();
            var log = new StringBuilder();
            int converted = 0, unculled = 0;
            var skipped = new List<string>();
            var meshes = new List<Mesh>();

            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = renderer.GetComponent<MeshFilter>();
                var source = renderer.sharedMaterial;
                if (filter == null || filter.sharedMesh == null || source == null || renderer.sharedMaterials.Length != 1) continue;
                if (!source.name.Contains("Atlas 2M") || !filter.sharedMesh.HasVertexAttribute(VertexAttribute.Position)) continue;
                var bounds = renderer.bounds;
                if (bounds.max.y > 0.5f || bounds.size.y > 0.6f) continue;

                // taxi lines with a dark border: only the yellow is rebuilt
                bool bordered = renderer.name.StartsWith("Yellow Lines");
                var mesh = Build(filter, source, textures, bordered, out float painted);
                if (mesh == null || painted < (bordered ? 0.4f : 0.9f))
                {
                    if (painted > 0.15f) skipped.Add($"{renderer.name} ({painted:P0} paint)");
                    if (mesh != null) Object.DestroyImmediate(mesh);
                    continue;
                }
                mesh.name = "Marking " + renderer.name;
                meshes.Add(mesh);

                var group = renderer.GetComponent<LODGroup>();
                if (group != null) { Object.DestroyImmediate(group); unculled++; }
                filter.sharedMesh = mesh;
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                converted++;
            }
            // the car park's long, thin dividers break up from far away: a steady copy of their top faces goes over them
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = renderer.GetComponent<MeshFilter>();
                var source = renderer.sharedMaterial;
                if (filter == null || filter.sharedMesh == null || source == null || source.name != "ATLAS_1" || !renderer.name.StartsWith("Cube")) continue;
                var b = renderer.bounds;
                if (b.center.x < -390f || b.min.y > 0.05f || Mathf.Max(b.size.x, b.size.z) < 40f || renderer.transform.Find("Steady Strip") != null) continue;
                var mesh = Build(filter, source, textures, false, out _);
                if (mesh == null) continue;
                mesh.name = "Strip " + renderer.name;
                meshes.Add(mesh);
                var child = new GameObject("Steady Strip", typeof(MeshFilter), typeof(MeshRenderer));
                child.transform.SetParent(renderer.transform, false);
                child.GetComponent<MeshFilter>().sharedMesh = mesh;
                var drawn = child.GetComponent<MeshRenderer>();
                drawn.sharedMaterial = material;
                drawn.shadowCastingMode = ShadowCastingMode.Off;
                converted++;
            }
            foreach (var t in textures.Values) Object.DestroyImmediate(t);

            if (meshes.Count > 0)
            {
                var first = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
                int start = 0;
                if (first == null) { AssetDatabase.CreateAsset(meshes[0], MeshPath); start = 1; }
                for (int i = start; i < meshes.Count; i++) AssetDatabase.AddObjectToAsset(meshes[i], MeshPath);
                AssetDatabase.SaveAssets();
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
            }
            log.Append($"markings converted: {converted}; tiny-object culling removed from {unculled}. Mixed meshes left as they were: {string.Join(", ", skipped.Take(40))}");
            return log.ToString();
        }

        static Texture2D Readable(Texture t, Dictionary<Texture, Texture2D> cache)
        {
            if (t == null) return null;
            if (cache.TryGetValue(t, out var copy)) return copy;
            var rt = RenderTexture.GetTemporary(2048, 2048, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(t, rt);
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            copy = new Texture2D(2048, 2048, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, 2048, 2048), 0, 0);
            copy.Apply();
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            return cache[t] = copy;
        }

        static bool IsPaint(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s < 0.25f) return v > 0.55f;                                    // white
            if (h > 0.08f && h < 0.19f) return s > 0.5f && v > 0.45f;           // yellow
            return (h < 0.05f || h > 0.94f) && s > 0.5f && v > 0.35f;           // red
        }

        /// <summary>The top faces of one marking mesh. 'painted' is the share of their area that is paint colour.</summary>
        static Mesh Build(MeshFilter filter, Material source, Dictionary<Texture, Texture2D> textures, bool paintOnly, out float painted, float ceiling = float.MaxValue)
        {
            painted = 0f;
            var texture = Readable(source.GetTexture("_BaseMap"), textures);
            var tint = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : Color.white;
            var scale = source.GetTextureScale("_BaseMap");
            var offset = source.GetTextureOffset("_BaseMap");
            var t = filter.transform;

            var points = new List<Vector3>();            // welded, world space
            var welded = new Dictionary<Vector3Int, int>();
            var triangles = new List<int>();
            var colours = new List<Color>();             // one per triangle
            var areas = new List<float>();
            float all = 0f, paint = 0f;

            using (var data = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh))
            {
                var d = data[0];
                var v = new NativeArray<Vector3>(d.vertexCount, Allocator.Temp);
                var uv = new NativeArray<Vector2>(d.vertexCount, Allocator.Temp);
                d.GetVertices(v);
                if (d.HasVertexAttribute(VertexAttribute.TexCoord0)) d.GetUVs(0, uv);
                for (int s = 0; s < d.subMeshCount; s++)
                {
                    var ix = new NativeArray<int>(d.GetSubMesh(s).indexCount, Allocator.Temp);
                    d.GetIndices(ix, s);
                    for (int i = 0; i + 2 < ix.Length; i += 3)
                    {
                        Vector3 a = t.TransformPoint(v[ix[i]]), b = t.TransformPoint(v[ix[i + 1]]), c = t.TransformPoint(v[ix[i + 2]]);
                        var cross = Vector3.Cross(b - a, c - a);
                        if (cross.magnitude < 1e-6f || cross.normalized.y < 0.7f) continue;          // sides and undersides go
                        if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) > ceiling) continue;
                        var at = Vector2.Scale((uv[ix[i]] + uv[ix[i + 1]] + uv[ix[i + 2]]) / 3f, scale) + offset;
                        var colour = texture != null ? texture.GetPixelBilinear(at.x, at.y) * tint : tint;
                        float area = cross.magnitude * 0.5f;
                        all += area;
                        if (IsPaint(colour)) paint += area;
                        else if (paintOnly) continue;
                        foreach (var p in new[] { a, b, c })
                        {
                            var key = Vector3Int.RoundToInt(p * 500f);
                            if (!welded.TryGetValue(key, out int n)) { welded[key] = n = points.Count; points.Add(p); }
                            triangles.Add(n);
                        }
                        colours.Add(colour);
                        areas.Add(area);
                    }
                }
            }
            if (all <= 0f) return null;
            painted = paint / all;

            // pieces that touch are one strip
            var parent = Enumerable.Range(0, points.Count).ToArray();
            int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
            for (int i = 0; i < triangles.Count; i += 3)
            {
                parent[Find(triangles[i + 1])] = Find(triangles[i]);
                parent[Find(triangles[i + 2])] = Find(triangles[i]);
            }

            // edges used by one triangle only are the border of the paint
            var edges = new Dictionary<long, (int a, int b, int c, int uses)>();
            for (int i = 0; i < triangles.Count; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = triangles[i + e], b = triangles[i + (e + 1) % 3], c = triangles[i + (e + 2) % 3];
                    long key = ((long)Mathf.Min(a, b) << 32) | (uint)Mathf.Max(a, b);
                    edges[key] = edges.TryGetValue(key, out var known) ? (known.a, known.b, known.c, known.uses + 1) : (a, b, c, 1);
                }

            var normals = new List<Vector3>[points.Count];
            var area_ = new Dictionary<int, float>();
            var border = new Dictionary<int, float>();
            var colourSum = new Dictionary<int, Color>();
            for (int i = 0; i < areas.Count; i++)
            {
                int piece = Find(triangles[i * 3]);
                area_[piece] = area_.GetValueOrDefault(piece) + areas[i];
                colourSum[piece] = colourSum.GetValueOrDefault(piece, new Color(0, 0, 0, 0)) + colours[i] * areas[i];
            }
            foreach (var edge in edges.Values)
            {
                if (edge.uses != 1) continue;
                var along = points[edge.b] - points[edge.a];
                along.y = 0f;
                if (along.magnitude < 1e-4f) continue;
                var outward = new Vector3(along.z, 0f, -along.x).normalized;
                if (Vector3.Dot(outward, points[edge.c] - points[edge.a]) > 0f) outward = -outward;
                foreach (int end in new[] { edge.a, edge.b }) (normals[end] ??= new List<Vector3>()).Add(outward);
                int piece = Find(edge.a);
                border[piece] = border.GetValueOrDefault(piece) + along.magnitude;
            }

            var positions = new Vector3[points.Count];
            var vertexColours = new Color32[points.Count];
            var outwards = new Vector3[points.Count];
            var widths = new Vector2[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                int piece = Find(i);
                positions[i] = t.InverseTransformPoint(points[i]);
                var c = colourSum[piece] / area_[piece];
                c.a = 1f;
                vertexColours[i] = QualitySettings.activeColorSpace == ColorSpace.Linear ? (Color32)c.linear : (Color32)c;
                // a long strip: area = width x length, border = about twice the length
                widths[i] = new Vector2(border.GetValueOrDefault(piece) > 0f ? Mathf.Min(2f * area_[piece] / border[piece], 20f) : 20f, 0f);
                if (normals[i] == null) continue;
                var sum = Vector3.zero;
                foreach (var n in normals[i]) sum += n;
                if (sum.sqrMagnitude < 1e-4f) continue;
                var mitre = sum.normalized;
                mitre /= Mathf.Max(0.5f, Vector3.Dot(mitre, normals[i][0]));
                outwards[i] = t.InverseTransformVector(mitre);
            }

            var mesh = new Mesh { indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = positions;
            mesh.colors32 = vertexColours;
            mesh.SetUVs(1, outwards);
            mesh.SetUVs(2, widths);
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
