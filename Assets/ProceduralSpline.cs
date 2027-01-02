using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AtmosphericStability.Presentation
{
    /// <summary>Procedure shapes that can be auto-generated for a segment.</summary>
    public enum ProcedureShape
    {
        None = 0,
        ProcedureTurn_45_180 = 1,
        ProcedureTurn_80_260 = 2,
        BaseTurn = 3,
        Racetrack = 4
    }

    /// <summary>
    /// Builds tube meshes for reversal / racetrack procedures.
    ///
    /// WORKFLOW
    ///  1. Add this component to an empty GameObject  -> nothing is drawn (shape = None).
    ///  2. Add an element to "Segments" and pick a shape in the dropdown
    ///     -> waypoint child objects + the tube are generated automatically.
    ///  3. Move the generated waypoint objects (or change their Turn Radius) -> the tube updates live.
    ///
    /// The tube runs perfectly STRAIGHT between waypoints and every interior waypoint becomes an
    /// EXACT circular arc (tangent to both legs) using that waypoint's Turn Radius.
    ///
    /// LAYOUT (local space of this GameObject, 1 unit = Unit Length meters):
    ///  VOR/DME at the origin, +X = towards the runway (inbound direction, 090),
    ///  +Z = north, IF at x = -1, FAF at x = -0.5.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ProceduralSplineTube : MonoBehaviour
    {
        // ------------------------------------------------------------------ data types

        [Serializable]
        public class PathPoint
        {
            [Tooltip("Waypoint transform.")]
            public Transform point;

            [Tooltip("Turn radius in meters at this point. Negative = use the segment's Default Turn Radius. Ignored for first/last point of an open path.")]
            public float turnRadius = -1f;
        }

        [Serializable]
        public class ProcedureSegment
        {
            public string name = "Segment";
            public bool enabled = true;

            [Tooltip("None = nothing generated. Picking a shape (re)builds this segment's waypoints. Changing the shape, Mirror, Unit Length or Base Turn Angle REBUILDS the waypoints (manual edits are lost).")]
            public ProcedureShape shape = ProcedureShape.None;

            [Tooltip("Flip the procedure to the other side of the inbound track (left <-> right turns).")]
            public bool mirror = false;

            [Tooltip("Meters per diagram unit. One unit = distance from IF to VOR.")]
            public float unitLength = 1f;

            [Tooltip("Outbound divergence angle (phi) - used by Base Turn only.")]
            [Range(5f, 45f)]
            public float baseTurnAngle = 15f;

            [Tooltip("Connect last point back to the first (set automatically for Racetrack).")]
            public bool closed = false;

            [Tooltip("Radius (m) used for waypoints whose Turn Radius is negative.")]
            public float defaultTurnRadius = 0.1f;

            [Tooltip("Optional material. Falls back to a default dark material.")]
            public Material material;

            [Tooltip("Parent object holding the generated waypoints.")]
            public Transform waypointRoot;

            public List<PathPoint> points = new List<PathPoint>();

            [HideInInspector] public ProcedureShape appliedShape = ProcedureShape.None;
            [HideInInspector] public int appliedSignature = 0;
        }

        // ------------------------------------------------------------------ inspector

        [Header("SEGMENTS (add up to as many procedures as you need)")]
        public List<ProcedureSegment> segments = new List<ProcedureSegment>();

        [Header("TUBE GEOMETRY")]
        [Tooltip("Outer radius of the tube in meters.")]
        [Range(0.0002f, 0.1f)]
        public float tubeRadius = 0.01f;

        [Range(6, 32)]
        public int radialSegments = 16;

        [Tooltip("Angular step of arcs in degrees. Smaller = smoother arcs.")]
        [Range(1f, 15f)]
        public float arcStepDegrees = 4f;

        [Tooltip("Close the ends of open paths with flat caps.")]
        public bool capEnds = true;

        [Header("MATERIAL & TEXTURING")]
        [Tooltip("Length in meters of one texture repeat along the path.")]
        public float textureTileLength = 0.05f;

        [Header("COLOR OVERRIDE (non-destructive)")]
        public bool overrideColor = false;

        [ColorUsage(true, true)]
        public Color hoseColor = new Color(0.12f, 0.12f, 0.13f, 1f);

        [Header("UPDATE")]
        public bool forceRebuildEveryFrame = false;

        // ------------------------------------------------------------------ private state

        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private Mesh proceduralMesh;
        private Material defaultMaterial;
        private MaterialPropertyBlock propertyBlock;
        private int lastHash;
        private bool processQueued;
        private Matrix4x4 normalMatrix;

        private struct Sample
        {
            public Vector3 pos;
            public Vector3 tan;
        }

        private readonly List<Sample> samples = new List<Sample>(512);
        private readonly List<Vector3> scratchPts = new List<Vector3>(32);
        private readonly List<float> scratchRadii = new List<float>(32);
        private readonly List<Vector3> verts = new List<Vector3>(4096);
        private readonly List<Vector3> norms = new List<Vector3>(4096);
        private readonly List<Vector2> uvs = new List<Vector2>(4096);
        private readonly List<int> tris = new List<int>(8192);

        // ------------------------------------------------------------------ lifecycle

        private void OnEnable()
        {
            InitializeComponents();
            QueueProcess();
            Rebuild();
        }

        private void OnValidate()
        {
            if (textureTileLength < 0.0001f) textureTileLength = 0.0001f;
            foreach (ProcedureSegment s in segments)
                if (s != null && s.unitLength < 0.0001f) s.unitLength = 0.0001f;

            lastHash = 0;
            QueueProcess();
        }

        private void OnDestroy()
        {
            if (proceduralMesh != null)
            {
                if (Application.isPlaying) Destroy(proceduralMesh);
                else DestroyImmediate(proceduralMesh);
            }
            if (defaultMaterial != null)
            {
                if (Application.isPlaying) Destroy(defaultMaterial);
                else DestroyImmediate(defaultMaterial);
            }
        }

        private void LateUpdate()
        {
            int h = ComputeStateHash();
            if (forceRebuildEveryFrame || h != lastHash)
            {
                GenerateTubeMesh();
                lastHash = h;
            }
        }

        [ContextMenu("Rebuild Mesh")]
        public void Rebuild()
        {
            GenerateTubeMesh();
            lastHash = ComputeStateHash();
        }

        [ContextMenu("Regenerate All Waypoints From Shapes")]
        public void RegenerateAllWaypoints()
        {
            foreach (ProcedureSegment s in segments)
                if (s != null) s.appliedSignature = int.MinValue; // force
            ProcessShapeChanges();
        }

        public void InitializeComponents()
        {
            if (meshFilter == null) meshFilter = GetComponent<MeshFilter>();
            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();

            if (proceduralMesh == null)
            {
                proceduralMesh = new Mesh();
                proceduralMesh.name = "Procedural_Path_Tube_Mesh";
                proceduralMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                proceduralMesh.MarkDynamic();
            }
            if (meshFilter.sharedMesh != proceduralMesh) meshFilter.sharedMesh = proceduralMesh;

            if (defaultMaterial == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                if (sh != null)
                {
                    defaultMaterial = new Material(sh)
                    {
                        name = "M_PathTube_Default",
                        hideFlags = HideFlags.DontSave
                    };
                    defaultMaterial.color = new Color(0.12f, 0.12f, 0.13f, 1f);
                    if (defaultMaterial.HasProperty("_Smoothness")) defaultMaterial.SetFloat("_Smoothness", 0.55f);
                    if (defaultMaterial.HasProperty("_Glossiness")) defaultMaterial.SetFloat("_Glossiness", 0.55f);
                }
            }

            if (propertyBlock == null) propertyBlock = new MaterialPropertyBlock();
        }

        // ------------------------------------------------------------------ shape -> waypoints (editor automation)

        private void QueueProcess()
        {
#if UNITY_EDITOR
            if (processQueued) return;
            processQueued = true;
            EditorApplication.delayCall += () =>
            {
                processQueued = false;
                if (this == null) return;
                ProcessShapeChanges();
            };
#else
            ProcessShapeChanges();
#endif
        }

        private static int Signature(ProcedureSegment s)
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + (int)s.shape;
                h = h * 31 + (s.mirror ? 1 : 0);
                h = h * 31 + s.unitLength.GetHashCode();
                h = h * 31 + s.baseTurnAngle.GetHashCode();
                return h;
            }
        }

        private void ProcessShapeChanges()
        {
            if (segments == null) return;

            bool changed = false;
            var usedRoots = new HashSet<Transform>();

            for (int i = 0; i < segments.Count; i++)
            {
                ProcedureSegment seg = segments[i];
                if (seg == null) continue;

                // A segment duplicated by the inspector's "+" button shares the previous waypoint root:
                // give it a clean state instead of overlapping a copy.
                if (seg.waypointRoot != null && !usedRoots.Add(seg.waypointRoot))
                {
                    seg.waypointRoot = null;
                    seg.points = new List<PathPoint>();
                    seg.shape = ProcedureShape.None;
                    seg.appliedShape = ProcedureShape.None;
                    seg.appliedSignature = 0;
                    seg.closed = false;
                    seg.name = "Segment";
                    changed = true;
                    continue;
                }

                int sig = Signature(seg);
                bool needsRoot = seg.shape != ProcedureShape.None && seg.waypointRoot == null;
                bool shapeChanged = seg.shape != seg.appliedShape || sig != seg.appliedSignature;

                if (!shapeChanged && !needsRoot) continue;
                if (seg.shape == ProcedureShape.None && seg.appliedShape == ProcedureShape.None)
                {
                    seg.appliedSignature = sig;
                    continue;
                }

#if UNITY_EDITOR
                if (!Application.isPlaying) Undo.RecordObject(this, "Update Procedure Segment");
#endif
                ClearSegment(seg);

                if (seg.shape != ProcedureShape.None)
                {
                    BuildSegment(seg, i);
                    usedRoots.Add(seg.waypointRoot);
                }
                else
                {
                    seg.closed = false;
                }

                seg.appliedShape = seg.shape;
                seg.appliedSignature = sig;
                changed = true;
            }

            if (changed)
            {
                lastHash = 0;
                Rebuild();
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    EditorUtility.SetDirty(this);
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
                }
#endif
            }
        }

        private void ClearSegment(ProcedureSegment seg)
        {
            if (seg.waypointRoot != null)
            {
                GameObject go = seg.waypointRoot.gameObject;
#if UNITY_EDITOR
                if (!Application.isPlaying) Undo.DestroyObjectImmediate(go);
                else Destroy(go);
#else
                Destroy(go);
#endif
            }
            seg.waypointRoot = null;
            seg.points = new List<PathPoint>();
        }

        private void BuildSegment(ProcedureSegment seg, int index)
        {
            List<WP> wps = BuildShape(seg);
            if (wps == null || wps.Count < 2) return;

            float unit = Mathf.Max(0.0001f, seg.unitLength);
            float flip = seg.mirror ? -1f : 1f;

            var root = new GameObject("Waypoints_" + (index + 1) + "_" + seg.shape);
#if UNITY_EDITOR
            if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(root, "Create Procedure Waypoints");
#endif
            root.transform.SetParent(transform, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            seg.waypointRoot = root.transform;
            seg.points = new List<PathPoint>(wps.Count);

            for (int i = 0; i < wps.Count; i++)
            {
                WP w = wps[i];
                var go = new GameObject(string.Format("WP_{0:00}_{1}", i, w.name));
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(w.pos.x * unit, 0f, w.pos.z * unit * flip);

                seg.points.Add(new PathPoint
                {
                    point = go.transform,
                    turnRadius = w.radius >= 0f ? w.radius * unit : -1f
                });
            }

            seg.closed = seg.shape == ProcedureShape.Racetrack;
            seg.name = seg.shape.ToString() + (seg.mirror ? " (mirrored)" : "");
        }

        // ------------------------------------------------------------------ procedure definitions (turtle based)

        private struct WP
        {
            public string name;
            public Vector3 pos;
            public float radius;
        }

        /// <summary>
        /// Simple "pilot" that flies straight legs and circular turns in the XZ plane.
        /// Heading is a compass heading: 090 = +X (east), 000 = +Z (north). Positive turn = right.
        /// Each turn is stored as 1..n corner waypoints (max 90 deg each); the tube generator
        /// replaces those corners with exact arcs that together form a perfect circle.
        /// </summary>
        private class Turtle
        {
            public Vector3 pos;
            public float heading;
            public readonly List<WP> pts = new List<WP>();

            public Vector3 Dir
            {
                get
                {
                    float h = heading * Mathf.Deg2Rad;
                    return new Vector3(Mathf.Sin(h), 0f, Mathf.Cos(h));
                }
            }

            public void Add(string n, Vector3 p, float r)
            {
                pts.Add(new WP { name = n, pos = p, radius = r });
            }

            public void Fly(float len)
            {
                pos += Dir * len;
            }

            public void Turn(string n, float signedDeg, float r)
            {
                int chunks = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(signedDeg) / 90f - 1e-4f));
                float chunk = signedDeg / chunks;
                float d = r * Mathf.Tan(Mathf.Abs(chunk) * 0.5f * Mathf.Deg2Rad);

                for (int i = 0; i < chunks; i++)
                {
                    Vector3 corner = pos + Dir * d;
                    Add(n + "_" + (i + 1), corner, r);
                    heading += chunk;
                    pos = corner + Dir * d;
                }
            }
        }

        private static List<WP> BuildShape(ProcedureSegment seg)
        {
            var t = new Turtle();
            const float o = 0.03f;   // small lateral offset so outbound / inbound tubes do not overlap
            float tan225 = Mathf.Tan(22.5f * Mathf.Deg2Rad);

            switch (seg.shape)
            {
                case ProcedureShape.ProcedureTurn_45_180:
                {
                    float r1 = 0.10f, r = 0.18f, r3 = 0.12f, straight = 0.7f;

                    t.pos = new Vector3(0f, 0f, o);
                    t.heading = 270f;
                    t.Add("VOR_OutboundStart", t.pos, -1f);

                    t.Fly(1f - r1 * tan225);                 // outbound to the IF
                    t.Turn("Turn45", -45f, r1);              // 45 deg turn (left)
                    t.Fly(straight);                         // timed straight leg
                    t.Turn("Turn180", 180f, r);              // 180 deg turn (opposite direction)

                    float L = -t.pos.z / t.Dir.z;            // distance to the inbound track
                    t.Fly(Mathf.Max(0f, L - r3 * tan225));
                    t.Turn("Intercept45", 45f, r3);          // roll out on the inbound track

                    t.Fly(-t.pos.x);
                    t.Add("VOR_InboundEnd", t.pos, -1f);
                    break;
                }

                case ProcedureShape.ProcedureTurn_80_260:
                {
                    float r1 = 0.15f, r = 0.20f;

                    t.pos = new Vector3(0f, 0f, o);
                    t.heading = 270f;
                    t.Add("VOR_OutboundStart", t.pos, -1f);

                    t.Fly(1f - r1 * Mathf.Tan(40f * Mathf.Deg2Rad));
                    t.Turn("Turn80", -80f, r1);

                    // tiny connecting leg so the 260 deg turn rolls out exactly on the track (z = 0)
                    float h = t.heading * Mathf.Deg2Rad;
                    float ls = -(t.pos.z + r * (1f - Mathf.Sin(h))) / Mathf.Cos(h);
                    t.Fly(Mathf.Max(0f, ls));

                    t.Turn("Turn260", 260f, r);

                    t.Fly(-t.pos.x);
                    t.Add("VOR_InboundEnd", t.pos, -1f);
                    break;
                }

                case ProcedureShape.BaseTurn:
                {
                    float phi = Mathf.Clamp(seg.baseTurnAngle, 5f, 45f);
                    float outLen = 1f;                                           // rolls out at the IF
                    float r = outLen * Mathf.Tan(phi * 0.5f * Mathf.Deg2Rad);    // makes the turn end exactly on the track

                    t.pos = Vector3.zero;
                    t.heading = 270f + phi;                                      // outbound diverges by phi
                    t.Add("VOR_OutboundStart", t.pos, -1f);

                    t.Fly(outLen);
                    t.Turn("BaseTurn", -(180f + phi), r);                        // ONE turn (180 + phi) onto the inbound track

                    t.Fly(-t.pos.x);
                    t.Add("VOR_InboundEnd", t.pos, -1f);
                    break;
                }

                case ProcedureShape.Racetrack:
                {
                    float r = 0.25f, leg = 1.6f;

                    t.pos = new Vector3(-leg, 0f, 0f);
                    t.heading = 90f;
                    t.Add("Inbound_LegStart", t.pos, -1f);

                    t.Fly(leg);                              // inbound leg, turn starts over the VOR
                    t.Turn("TurnOverVOR", 180f, r);
                    t.Fly(leg);                              // outbound leg (reciprocal)
                    t.Turn("TurnInbound", 180f, r);          // ends at the start -> closed loop
                    break;
                }

                default:
                    return null;
            }

            return t.pts;
        }

        // ------------------------------------------------------------------ mesh generation

        public void GenerateTubeMesh()
        {
            InitializeComponents();

            verts.Clear(); norms.Clear(); uvs.Clear();
            normalMatrix = transform.localToWorldMatrix.transpose;

            var subTris = new List<List<int>>();
            var mats = new List<Material>();

            foreach (ProcedureSegment seg in segments)
            {
                if (seg == null || !seg.enabled) continue;

                bool closed;
                if (!BuildSamples(seg, samples, out closed)) continue;

                tris.Clear();
                AppendTube(samples, closed, tris);

                subTris.Add(new List<int>(tris));
                mats.Add(seg.material != null ? seg.material : defaultMaterial);
            }

            proceduralMesh.Clear();
            proceduralMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            proceduralMesh.SetVertices(verts);
            proceduralMesh.SetNormals(norms);
            proceduralMesh.SetUVs(0, uvs);
            proceduralMesh.subMeshCount = Mathf.Max(1, subTris.Count);
            for (int i = 0; i < subTris.Count; i++) proceduralMesh.SetTriangles(subTris[i], i);
            proceduralMesh.RecalculateBounds();

            if (meshRenderer != null)
            {
                meshRenderer.sharedMaterials = mats.Count > 0 ? mats.ToArray() : new[] { defaultMaterial };

                if (overrideColor)
                {
                    propertyBlock.SetColor("_BaseColor", hoseColor);
                    propertyBlock.SetColor("_Color", hoseColor);
                    meshRenderer.SetPropertyBlock(propertyBlock);
                }
                else
                {
                    meshRenderer.SetPropertyBlock(null);
                }
            }
        }

        /// <summary>
        /// Converts waypoints into dense samples: straight legs + exact circular arcs.
        /// </summary>
        private bool BuildSamples(ProcedureSegment seg, List<Sample> list, out bool closedOut)
        {
            closedOut = false;
            list.Clear();
            scratchPts.Clear();
            scratchRadii.Clear();

            if (seg.points == null) return false;

            foreach (PathPoint pp in seg.points)
            {
                if (pp == null || pp.point == null) continue;
                Vector3 p = pp.point.position;
                if (scratchPts.Count > 0 && (p - scratchPts[scratchPts.Count - 1]).sqrMagnitude < 1e-10f) continue;
                scratchPts.Add(p);
                scratchRadii.Add(pp.turnRadius);
            }

            if (seg.closed && scratchPts.Count > 2 &&
                (scratchPts[0] - scratchPts[scratchPts.Count - 1]).sqrMagnitude < 1e-10f)
            {
                scratchPts.RemoveAt(scratchPts.Count - 1);
                scratchRadii.RemoveAt(scratchRadii.Count - 1);
            }

            int n = scratchPts.Count;
            if (n < 2) return false;

            bool closed = seg.closed && n >= 3;
            closedOut = closed;
            int edgeCount = closed ? n : n - 1;

            var dirs = new Vector3[edgeCount];
            var lens = new float[edgeCount];
            for (int e = 0; e < edgeCount; e++)
            {
                Vector3 d = scratchPts[(e + 1) % n] - scratchPts[e];
                lens[e] = d.magnitude;
                dirs[e] = d / lens[e];
            }

            // kind: 0 = straight-through, 1 = sharp, 2 = arc
            var kind = new int[n];
            var phiArr = new float[n];
            var dArr = new float[n];

            for (int i = 0; i < n; i++)
            {
                bool corner = closed || (i > 0 && i < n - 1);
                if (!corner) continue;

                Vector3 a = dirs[(i - 1 + n) % n];
                Vector3 b = dirs[i];
                float dot = Mathf.Clamp(Vector3.Dot(a, b), -1f, 1f);
                float phi = Mathf.Acos(dot);
                float r = scratchRadii[i] >= 0f ? scratchRadii[i] : seg.defaultTurnRadius;

                if (phi < 0.01f) { kind[i] = 0; continue; }
                if (r <= 1e-5f || phi > Mathf.PI - 0.01f) { kind[i] = 1; continue; }

                kind[i] = 2;
                phiArr[i] = phi;
                dArr[i] = r * Mathf.Tan(phi * 0.5f);
            }

            // Make sure neighbouring arcs never overlap: their tangent lengths must fit in the shared leg.
            for (int e = 0; e < edgeCount; e++)
            {
                int i = e;
                int j = (e + 1) % n;
                float sum = dArr[i] + dArr[j];
                if (sum > lens[e] * 1.00001f)
                {
                    float k = lens[e] / sum;
                    dArr[i] *= k;
                    dArr[j] *= k;
                }
            }

            float arcStepRad = Mathf.Max(1f, arcStepDegrees) * Mathf.Deg2Rad;

            for (int i = 0; i < n; i++)
            {
                Vector3 P = scratchPts[i];
                bool corner = closed || (i > 0 && i < n - 1);

                if (!corner)
                {
                    Vector3 t = (i == 0) ? dirs[0] : dirs[n - 2];
                    list.Add(new Sample { pos = P, tan = t });
                    continue;
                }

                Vector3 a = dirs[(i - 1 + n) % n];
                Vector3 b = dirs[i];

                if (kind[i] == 0)
                {
                    list.Add(new Sample { pos = P, tan = a });
                    continue;
                }
                if (kind[i] == 1)
                {
                    list.Add(new Sample { pos = P, tan = a });
                    list.Add(new Sample { pos = P, tan = b });
                    continue;
                }

                float phi = phiArr[i];
                float d = dArr[i];
                float r = d / Mathf.Tan(phi * 0.5f);
                float dot = Mathf.Clamp(Vector3.Dot(a, b), -1f, 1f);

                Vector3 T1 = P - a * d;
                Vector3 nHat = (b - a * dot).normalized;   // perpendicular to a, pointing to the turn centre
                Vector3 center = T1 + nHat * r;

                int steps = Mathf.Max(1, Mathf.CeilToInt(phi / arcStepRad));
                for (int k = 0; k <= steps; k++)
                {
                    float th = phi * k / steps;
                    float c = Mathf.Cos(th);
                    float s = Mathf.Sin(th);
                    Vector3 pos = center + (-nHat * c + a * s) * r;
                    Vector3 tan = (nHat * s + a * c).normalized;
                    list.Add(new Sample { pos = pos, tan = tan });
                }
            }

            if (closed) list.Add(list[0]); // seam

            return list.Count >= 2;
        }

        /// <summary>
        /// Sweeps a circle along the samples using a rotation-minimizing (parallel transport) frame.
        /// </summary>
        private void AppendTube(List<Sample> list, bool closed, List<int> outTris)
        {
            int ringCount = list.Count;
            int vertsPerRing = radialSegments + 1; // +1 for UV seam
            int baseIndex = verts.Count;

            Vector3 t0 = list[0].tan;
            Vector3 refUp = Mathf.Abs(Vector3.Dot(Vector3.up, t0)) > 0.99f ? Vector3.right : Vector3.up;
            Vector3 N = (refUp - t0 * Vector3.Dot(refUp, t0)).normalized;
            Vector3 firstN = N;
            Vector3 prevT = t0;

            float distance = 0f;
            Vector3 prevPos = list[0].pos;

            for (int r = 0; r < ringCount; r++)
            {
                Sample sm = list[r];
                Vector3 T = sm.tan;

                if (r > 0)
                {
                    Quaternion q = Quaternion.FromToRotation(prevT, T);
                    N = q * N;
                    N = (N - T * Vector3.Dot(N, T)).normalized;
                    distance += Vector3.Distance(prevPos, sm.pos);
                    prevT = T;
                    prevPos = sm.pos;
                }

                Vector3 B = Vector3.Cross(T, N);
                float v = distance / textureTileLength;

                for (int s = 0; s <= radialSegments; s++)
                {
                    float u = (float)s / radialSegments;
                    float ang = u * Mathf.PI * 2f;
                    Vector3 dir = N * Mathf.Cos(ang) + B * Mathf.Sin(ang);
                    AddVertex(sm.pos + dir * tubeRadius, dir, new Vector2(u, v));
                }
            }

            for (int r = 0; r < ringCount - 1; r++)
            {
                for (int s = 0; s < radialSegments; s++)
                {
                    int c = baseIndex + r * vertsPerRing + s;
                    int nx = c + vertsPerRing;

                    outTris.Add(c); outTris.Add(c + 1); outTris.Add(nx);
                    outTris.Add(c + 1); outTris.Add(nx + 1); outTris.Add(nx);
                }
            }

            if (capEnds && !closed)
            {
                AddCap(list[0], true, firstN, outTris);
                AddCap(list[ringCount - 1], false, N, outTris);
            }
        }

        private void AddCap(Sample sm, bool isStart, Vector3 N, List<int> outTris)
        {
            Vector3 T = sm.tan;
            Vector3 B = Vector3.Cross(T, N);
            Vector3 capNormal = isStart ? -T : T;

            int centerIdx = verts.Count;
            AddVertex(sm.pos, capNormal, new Vector2(0.5f, 0.5f));

            int ringIdx = verts.Count;
            for (int s = 0; s <= radialSegments; s++)
            {
                float ang = (float)s / radialSegments * Mathf.PI * 2f;
                Vector3 dir = N * Mathf.Cos(ang) + B * Mathf.Sin(ang);
                AddVertex(sm.pos + dir * tubeRadius, capNormal,
                    new Vector2(0.5f + 0.5f * Mathf.Cos(ang), 0.5f + 0.5f * Mathf.Sin(ang)));
            }

            for (int s = 0; s < radialSegments; s++)
            {
                if (isStart) { outTris.Add(centerIdx); outTris.Add(ringIdx + s + 1); outTris.Add(ringIdx + s); }
                else         { outTris.Add(centerIdx); outTris.Add(ringIdx + s);     outTris.Add(ringIdx + s + 1); }
            }
        }

        /// <summary>World-space position/normal -> mesh local space (correct for non-uniform scale).</summary>
        private void AddVertex(Vector3 worldPos, Vector3 worldNormal, Vector2 uv)
        {
            verts.Add(transform.InverseTransformPoint(worldPos));
            Vector3 ln = normalMatrix.MultiplyVector(worldNormal);
            norms.Add(ln.sqrMagnitude > 1e-12f ? ln.normalized : worldNormal);
            uvs.Add(uv);
        }

        // ------------------------------------------------------------------ change detection

        private int ComputeStateHash()
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + tubeRadius.GetHashCode();
                h = h * 31 + radialSegments;
                h = h * 31 + arcStepDegrees.GetHashCode();
                h = h * 31 + textureTileLength.GetHashCode();
                h = h * 31 + (capEnds ? 1 : 0);
                h = h * 31 + (overrideColor ? 1 : 0);
                h = h * 31 + hoseColor.GetHashCode();
                h = h * 31 + transform.position.GetHashCode();
                h = h * 31 + transform.rotation.GetHashCode();
                h = h * 31 + transform.lossyScale.GetHashCode();

                foreach (ProcedureSegment s in segments)
                {
                    if (s == null) continue;
                    h = h * 31 + (s.enabled ? 1 : 0);
                    h = h * 31 + (s.closed ? 1 : 0);
                    h = h * 31 + s.defaultTurnRadius.GetHashCode();
                    h = h * 31 + (s.material != null ? s.material.GetInstanceID() : 0);
                    if (s.points == null) continue;
                    foreach (PathPoint pp in s.points)
                    {
                        if (pp == null || pp.point == null) { h = h * 31 + 1; continue; }
                        h = h * 31 + pp.point.position.GetHashCode();
                        h = h * 31 + pp.turnRadius.GetHashCode();
                    }
                }
                return h;
            }
        }

        // ------------------------------------------------------------------ gizmos

        private void OnDrawGizmosSelected()
        {
            if (segments == null) return;

            var local = new List<Sample>(256);
            foreach (ProcedureSegment s in segments)
            {
                if (s == null || !s.enabled || s.points == null) continue;

                Gizmos.color = Color.yellow;
                foreach (PathPoint pp in s.points)
                {
                    if (pp == null || pp.point == null) continue;
                    Gizmos.DrawWireSphere(pp.point.position, Mathf.Max(tubeRadius * 2f, 0.01f));
#if UNITY_EDITOR
                    Handles.Label(pp.point.position, pp.point.name);
#endif
                }

                bool closed;
                if (!BuildSamples(s, local, out closed)) continue;
                Gizmos.color = Color.cyan;
                for (int i = 1; i < local.Count; i++)
                    Gizmos.DrawLine(local[i - 1].pos, local[i].pos);
            }
        }
    }
}
