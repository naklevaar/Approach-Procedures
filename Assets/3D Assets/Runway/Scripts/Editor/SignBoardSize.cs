using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CloudWatch.EditorTools
{
    /// <summary>
    /// Tools > Cloud Watch > Airport > Sign Board Size: sets how big the upright taxiway and runway sign boards are.
    /// The scale is measured from the model's original size, so applying twice does not grow them twice. Each board
    /// stays where it stands: it grows about its own centre, with its base kept at the same height.
    /// </summary>
    public class SignBoardSize : EditorWindow
    {
        const string RootPath = "Final Runway/Visual Signs Parent Parent";
        float scale = 2.2f, glow = 2.6f;

        [MenuItem("Tools/Cloud Watch/Airport/Sign Board Size", false, 60)]
        static void Open()
        {
            var w = GetWindow<SignBoardSize>("Sign Boards");
            w.minSize = new Vector2(320f, 150f);
            var boards = Boards();
            if (boards.Count > 0) w.scale = (float)System.Math.Round(Current(boards[0].transform), 2);
            var g = Group();
            if (g != null) w.glow = g.nightStops;
        }

        void OnGUI()
        {
            var boards = Boards();
            EditorGUILayout.LabelField("Sign boards found", boards.Count.ToString());
            if (boards.Count == 0) { EditorGUILayout.HelpBox("Open the scene with the airport.", MessageType.Info); return; }
            EditorGUILayout.LabelField("Size now", $"{Current(boards[0].transform):0.00} x the model's size");
            scale = EditorGUILayout.Slider("Scale", scale, 0.5f, 5f);
            glow = EditorGUILayout.Slider(new GUIContent("Night glow", "In exposure stops: +1 is twice as bright."), glow, 0f, 5f);
            using (new EditorGUI.DisabledScope(Application.isPlaying))
                if (GUILayout.Button("Apply", GUILayout.Height(30f))) Debug.Log("[Signs] " + Apply(scale, glow));
            if (Application.isPlaying) EditorGUILayout.HelpBox("Leave Play mode first.", MessageType.Warning);
        }

        public static string Apply(float newScale, float newGlow)
        {
            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Sign board size");
            int n = Resize(newScale);
            var g = Group();
            if (g != null)
            {
                var al = Object.FindFirstObjectByType<AirportNightLights>();
                Undo.RecordObject(al, "Sign board glow");
                g.nightStops = newGlow;
                al.enabled = false;
                al.enabled = true;
                EditorUtility.SetDirty(al);
                AirportSetup.ApplyOptionalEnvironment();
            }
            Undo.CollapseUndoOperations(undo);
            return $"{n} boards at {newScale:0.00} x (save the scene to keep it)";
        }

        /// <summary>Sets every board to this multiple of its size in the model, without moving it.</summary>
        public static int Resize(float newScale)
        {
            var boards = Boards();
            // the two faces of one board share a centre, so they grow together and stay back to back
            var clusters = new List<List<MeshRenderer>>();
            foreach (var r in boards)
            {
                var home = clusters.FirstOrDefault(c => Vector2.Distance(Flat(c[0].bounds.center), Flat(r.bounds.center)) < 0.4f * Mathf.Max(Current(r.transform), 0.1f));
                if (home == null) clusters.Add(home = new List<MeshRenderer>());
                home.Add(r);
            }
            foreach (var cluster in clusters)
            {
                var centre = cluster.Aggregate(Vector3.zero, (sum, r) => sum + r.bounds.center) / cluster.Count;
                var before = cluster.Select(r => (r, offset: r.bounds.center - centre, bottom: r.bounds.min.y)).ToList();
                foreach (var (r, offset, bottom) in before)
                {
                    float factor = newScale / Mathf.Max(Current(r.transform), 0.0001f);
                    var t = r.transform;
                    Undo.RecordObject(t, "Sign board size");
                    t.localScale *= factor;
                    var b = r.bounds;
                    var target = new Vector3(centre.x + offset.x * factor, bottom + b.extents.y, centre.z + offset.z * factor);
                    t.position += target - b.center;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }
            }
            BuildLegs();
            if (boards.Count > 0) EditorSceneManager.MarkSceneDirty(boards[0].gameObject.scene);
            return boards.Count;
        }

        /// <summary>Two short legs from the ground up to every board, one mesh. Kept outside the signs' own group.</summary>
        public static void BuildLegs()
        {
            const float Ground = -1.2f;
            const string name = "Sign Legs", path = "Assets/Runway/Scenery/SignLegs.asset";
            var al = Object.FindFirstObjectByType<AirportNightLights>();
            if (al == null || al.airport == null) return;
            var old = al.airport.transform.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var cube = primitive.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(primitive);
            var parts = new List<CombineInstance>();
            var done = new List<Vector2>();
            foreach (var r in Boards())
            {
                var b = r.bounds;
                if (done.Any(d => Vector2.Distance(d, Flat(b.center)) < 1.2f)) continue;     // both faces share the legs
                done.Add(Flat(b.center));
                var size = r.GetComponent<MeshFilter>().sharedMesh.bounds.size;
                var along = new[] { r.transform.TransformVector(size.x, 0f, 0f), r.transform.TransformVector(0f, size.y, 0f), r.transform.TransformVector(0f, 0f, size.z) }
                    .Select(a => new Vector3(a.x, 0f, a.z)).OrderByDescending(a => a.sqrMagnitude).First() * 0.34f;
                float height = b.min.y + 0.05f - Ground;
                if (height <= 0f) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    var at = new Vector3(b.center.x, Ground + height / 2f, b.center.z) + along * side;
                    parts.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(at, Quaternion.identity, new Vector3(0.14f, height, 0.14f)) });
                }
            }
            if (parts.Count == 0) return;
            var mesh = new Mesh { name = "SignLegs" };
            mesh.CombineMeshes(parts.ToArray());
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject(name);
            go.transform.SetParent(al.airport.transform, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Runway/Scenery/CW_ParkingPost.mat");
        }

        /// <summary>How many times its size in the model a board is now.</summary>
        public static float Current(Transform t)
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(t);
            return source != null && source.localScale.x != 0f ? Mathf.Abs(t.localScale.x / source.localScale.x) : 1f;
        }

        /// <summary>The upright boards (the markings painted flat on the ground are not boards).</summary>
        public static List<MeshRenderer> Boards()
        {
            var al = Object.FindFirstObjectByType<AirportNightLights>();
            var root = al != null && al.airport != null ? al.airport.transform.Find(RootPath) : null;
            return root == null ? new List<MeshRenderer>()
                : root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.bounds.size.y > 0.2f).ToList();
        }

        static AirportNightLights.Group Group()
        {
            var al = Object.FindFirstObjectByType<AirportNightLights>();
            return al != null ? al.groups.Find(g => g.name == "Airfield signs") : null;
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
    }
}
