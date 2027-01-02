using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CloudWatch.EditorTools
{
    /// <summary>
    /// Tools > Cloud Watch > Airport > 4 Slim Heavy Meshes: swaps the airport's over-detailed meshes (light fixtures,
    /// masts, antennas, signs) for reduced copies made with Unity's own mesh simplifier, saved in Assets/Runway/Model/Slim.
    /// The model file is not changed; 5 Restore Full Meshes puts the originals back. Shrinks the build and draws faster.
    /// </summary>
    public static class AirportMeshSlimmer
    {
        const string SlimFolder = "Assets/Runway/Model/Slim";
        const string AirportRoot = "Optimized Airport";

        /// <summary>Object name → how many times the triangle count is halved (1 = half, 2 = quarter, 3 = eighth).</summary>
        static readonly Dictionary<string, int> Levels = new Dictionary<string, int>
        {
            { "High Beam Lights_1.001", 3 },
            { "Taxiway Sideline lights Blue", 2 },
            { "Runway Edge Lights", 2 },
            { "_gltfNode_9.002", 2 },
            { "_gltfNode_9.003", 2 },
            { "Cylinder.010", 2 },
            { "Terminal", 1 },
            { "MH_COCKPIT", 1 },
            { "MH_COCKPIT.001", 1 },
            { "Centerline Green Lights", 1 },
            { "TOUCHDOWN LIGHTS 25R", 1 }, { "TOUCHDOWN LIGHTS 25L", 1 }, { "TOUCHDOWN LIGHTS 07R", 1 }, { "TOUCHDOWN LIGHTS 07L", 1 },
            { "Stopway Lights_1.001", 1 }, { "Stopway Lights_2.001", 1 }, { "Stopway Lights_3.001", 1 }, { "Stopway Lights_4", 1 },
            { "Approach lights_07L", 1 }, { "Approach lights_07R", 1 }, { "Approach lights_25R", 1 }, { "Approach lights_25L", 1 },
            { "High Beam Lights_1", 1 }, { "High Beam Lights_2", 1 }, { "High Beam Lights_3", 1 }, { "High Beam Lights_4", 1 }, { "High Beam Lights_5", 1 },
            { "Localizer_1", 1 }, { "Localizer_1.001", 1 },
            { "RadarTower03_RadarTower03_0.001", 1 }, { "RadarTower03_RadarTower03_0.003", 1 }, { "RadarTower03_RadarTower03_0.004", 1 },
        };

        [MenuItem("Tools/Cloud Watch/Airport/4 Slim Heavy Meshes", false, 53)]
        public static void SlimMenu() => Debug.Log("[Airport] " + Slim());

        [MenuItem("Tools/Cloud Watch/Airport/5 Restore Full Meshes", false, 54)]
        public static void RestoreMenu() => Debug.Log("[Airport] " + Restore());

        public static string Slim()
        {
            var root = GameObject.Find(AirportRoot);
            if (root == null) return "no '" + AirportRoot + "' in the open scene";
            Directory.CreateDirectory(SlimFolder);
            int done = 0; long before = 0, after = 0;
            var log = new System.Text.StringBuilder();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!Levels.TryGetValue(mf.name, out int level) || mf.sharedMesh == null) continue;
                var source = Original(mf) ?? mf.sharedMesh;
                var slim = Reduce(source, level);
                if (slim == null) { log.Append(" skipped " + mf.name + ";"); continue; }
                string path = SlimFolder + "/" + Safe(mf.name) + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null) { EditorUtility.CopySerialized(slim, existing); Object.DestroyImmediate(slim); slim = existing; }
                else AssetDatabase.CreateAsset(slim, path);
                MeshUtility.SetMeshCompression(slim, ModelImporterMeshCompression.Low);
                Undo.RecordObject(mf, "Slim airport mesh");
                mf.sharedMesh = slim;
                before += source.vertexCount; after += slim.vertexCount; done++;
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(root.scene);
            return $"{done} meshes slimmed, {before:N0} → {after:N0} vertices.{log}";
        }

        public static string Restore()
        {
            var root = GameObject.Find(AirportRoot);
            if (root == null) return "no '" + AirportRoot + "' in the open scene";
            int n = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !AssetDatabase.GetAssetPath(mf.sharedMesh).StartsWith(SlimFolder)) continue;
                var original = Original(mf);
                if (original == null) continue;
                Undo.RecordObject(mf, "Restore airport mesh");
                mf.sharedMesh = original;
                n++;
            }
            EditorSceneManager.MarkSceneDirty(root.scene);
            return n + " full meshes restored";
        }

        /// <summary>The model file's own mesh for this object (prefab source), if it is a prefab instance.</summary>
        static Mesh Original(MeshFilter mf)
        {
            var src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(mf);
            return src != null ? src.sharedMesh : null;
        }

        /// <summary>Unity's simplifier makes the LOD chain; the chosen level is copied out with only the vertices it uses.</summary>
        static Mesh Reduce(Mesh source, int level)
        {
            var work = Object.Instantiate(source);
            MeshLodUtility.GenerateMeshLods(work, level + 1);
            if (work.lodCount <= level) { Object.DestroyImmediate(work); return null; }

            int subs = work.subMeshCount;
            var subIdx = new List<int>[subs];
            var raw = GetIndexBuffer(work); // the whole index buffer, every LOD included
            for (int s = 0; s < subs; s++)
            {
                var range = work.GetLod(s, level);
                var desc = work.GetSubMesh(s);
                // LOD ranges may be given from the start of the buffer or from the start of the submesh
                uint offset = work.GetLod(s, 0).indexStart == (uint)desc.indexStart ? 0u : (uint)desc.indexStart;
                uint start = range.indexStart + offset, count = range.indexCount;
                if (start + count > raw.Length) { Object.DestroyImmediate(work); return null; }
                int baseVertex = desc.baseVertex;
                var list = new List<int>((int)count);
                for (uint i = 0; i < count; i++) list.Add(raw[(int)(start + i)] + baseVertex);
                subIdx[s] = list;
            }

            // keep only referenced vertices
            var remap = new Dictionary<int, int>();
            var order = new List<int>();
            foreach (var list in subIdx)
                for (int i = 0; i < list.Count; i++)
                {
                    if (!remap.TryGetValue(list[i], out int ni)) { ni = order.Count; remap[list[i]] = ni; order.Add(list[i]); }
                    list[i] = ni;
                }

            var mesh = new Mesh { name = source.name, indexFormat = order.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(Pick(work.vertices, order));
            if (work.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)) mesh.SetNormals(Pick(work.normals, order));
            if (work.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent)) mesh.SetTangents(Pick(work.tangents, order));
            if (work.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)) mesh.SetColors(Pick(work.colors32, order));
            for (int ch = 0; ch < 4; ch++)
            {
                if (!work.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0 + ch)) continue;
                var uv = new List<Vector2>(); work.GetUVs(ch, uv);
                mesh.SetUVs(ch, Pick(uv.ToArray(), order));
            }
            mesh.subMeshCount = subs;
            for (int s = 0; s < subs; s++) mesh.SetTriangles(subIdx[s], s, false);
            mesh.RecalculateBounds();
            Object.DestroyImmediate(work);
            return mesh;
        }

        static int[] GetIndexBuffer(Mesh m)
        {
            using (var data = Mesh.AcquireReadOnlyMeshData(m))
            {
                var md = data[0];
                if (md.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32) return md.GetIndexData<int>().ToArray();
                var shorts = md.GetIndexData<ushort>();
                var r = new int[shorts.Length];
                for (int i = 0; i < r.Length; i++) r[i] = shorts[i];
                return r;
            }
        }

        static T[] Pick<T>(T[] src, List<int> order)
        {
            var r = new T[order.Count];
            for (int i = 0; i < r.Length; i++) r[i] = src[order[i]];
            return r;
        }

        static string Safe(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name;
        }
    }
}
