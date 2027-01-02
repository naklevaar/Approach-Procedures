using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CloudWatch.EditorTools
{
    /// <summary>
    /// The mouth ring of each windsock is modelled into its fixed pole. This cuts it out and hangs it under the sleeve,
    /// so ring and cloth turn with the wind together. Poles already done are left alone.
    /// </summary>
    public static class WindsockRing
    {
        const string RingName = "Mouth Ring", MeshPath = "Assets/Runway/Model/CW_WindsockRings.asset";

        [MenuItem("Tools/Cloud Watch/Airport/7 Windsock Rings")]
        static void Menu() => Debug.Log(Run());

        public static string Run()
        {
            var animator = Object.FindFirstObjectByType<AirportAnimator>();
            if (animator == null) return "No Airport Animator in the scene";
            var log = new List<string>();
            var meshes = new List<Mesh>();
            for (int i = 0; i < animator.socks.Count; i++)
            {
                var sock = animator.socks[i];
                if (sock == null || sock.Find(RingName) != null) continue;
                var sleeve = sock.GetComponent<Renderer>().bounds;
                // the mouth is the end of the sleeve that hangs by the pole (the sleeve is modelled pointing west)
                var mouth = new Vector3(sleeve.max.x, sleeve.center.y, sleeve.center.z);
                foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    if (renderer == null || filter.sharedMesh == null || filter.transform == sock || !renderer.bounds.Contains(new Vector3(mouth.x, mouth.y, mouth.z))) continue;
                    if (renderer.bounds.size.x > 6f || renderer.bounds.size.z > 6f) continue;
                    if (!Split(filter, mouth, out var pole, out var ring)) continue;
                    pole.name = "Pole " + filter.name + " " + i;
                    ring.name = "Ring " + i;
                    meshes.Add(pole);
                    meshes.Add(ring);

                    var child = new GameObject(RingName, typeof(MeshFilter), typeof(MeshRenderer));
                    child.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                    child.transform.localScale = filter.transform.lossyScale;
                    child.transform.SetParent(sock, true);
                    child.GetComponent<MeshFilter>().sharedMesh = ring;
                    child.GetComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                    filter.sharedMesh = pole;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
                    log.Add($"{sock.name}: ring of {ring.GetIndexCount(0) / 3} triangles cut from {filter.name}");
                    break;
                }
            }
            if (meshes.Count > 0)
            {
                int start = 0;
                if (AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath) == null) { AssetDatabase.CreateAsset(meshes[0], MeshPath); start = 1; }
                for (int i = start; i < meshes.Count; i++) AssetDatabase.AddObjectToAsset(meshes[i], MeshPath);
                AssetDatabase.SaveAssets();
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(animator.gameObject.scene);
            }
            return log.Count > 0 ? string.Join("; ", log) : "nothing to do";
        }

        /// <summary>Separates the connected pieces that make a hoop round the mouth from the rest of the pole.</summary>
        static bool Split(MeshFilter filter, Vector3 mouth, out Mesh pole, out Mesh ring)
        {
            pole = ring = null;
            var source = filter.sharedMesh;
            if (source.subMeshCount != 1) return false;
            var vertices = source.vertices;
            var triangles = source.triangles;
            if (vertices.Length == 0) return false;

            var parent = new int[vertices.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
            var at = new Dictionary<Vector3Int, int>();
            var world = new Vector3[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                world[i] = filter.transform.TransformPoint(vertices[i]);
                var key = Vector3Int.RoundToInt(world[i] * 1000f);
                if (at.TryGetValue(key, out int same)) parent[Find(i)] = Find(same); else at[key] = i;
            }
            for (int i = 0; i < triangles.Length; i += 3)
            {
                parent[Find(triangles[i + 1])] = Find(triangles[i]);
                parent[Find(triangles[i + 2])] = Find(triangles[i]);
            }

            // a hoop: wide across the mouth, thin along the sleeve, and never near the middle of the mouth
            var bounds = new Dictionary<int, Bounds>();
            var inner = new HashSet<int>();
            for (int i = 0; i < vertices.Length; i++)
            {
                int piece = Find(i);
                if (bounds.TryGetValue(piece, out var b)) { b.Encapsulate(world[i]); bounds[piece] = b; } else bounds[piece] = new Bounds(world[i], Vector3.zero);
                float radius = new Vector2(world[i].y - mouth.y, world[i].z - mouth.z).magnitude;
                if (radius < 0.55f || radius > 0.9f || Mathf.Abs(world[i].x - mouth.x) > 0.3f) inner.Add(piece);
            }
            var hoop = new HashSet<int>();
            foreach (var p in bounds) if (!inner.Contains(p.Key) && p.Value.size.z > 1f && p.Value.size.y > 1f) hoop.Add(p.Key);
            if (hoop.Count == 0) return false;

            var keep = new List<int>();
            var cut = new List<int>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var list = hoop.Contains(Find(triangles[i])) ? cut : keep;
                list.Add(triangles[i]); list.Add(triangles[i + 1]); list.Add(triangles[i + 2]);
            }
            pole = Object.Instantiate(source);
            pole.triangles = keep.ToArray();
            pole.RecalculateBounds();
            ring = Object.Instantiate(source);
            ring.triangles = cut.ToArray();
            ring.RecalculateBounds();
            return true;
        }
    }
}
