using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ATPL.Training
{
    /// <summary>
    /// Enhances the existing 'Environemnt ' city prefab with:
    /// 1. Deterministic building height variation (0.65x - 2.30x, tallest in the central urban core)
    ///    while keeping each tile's ground base anchored.
    /// 2. GPU-instanced scattered trees, park groves, and roadside greenery strictly outside the
    ///    runway and approach corridor.
    /// Lives on 'Environemnt ' so Slide 04 automatically disables and restores it.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public class IslandEnvironmentEnhancer : MonoBehaviour
    {
        [Header("Building Height Variation")]
        [SerializeField] private bool enableBuildingHeightVariation = true;
        [SerializeField] private float minHeightScale = 0.65f;
        [SerializeField] private float maxHeightScale = 2.30f;
        [SerializeField] private Vector2 urbanCoreOffsetXZ = new Vector2(0f, 0f);
        [SerializeField] private float urbanCoreRadius = 1800f;

        [Header("Vegetation (Trees, Parks & Roadside Greenery)")]
        [SerializeField] private bool enableVegetation = true;
        [SerializeField] private int targetTreeCount = 400;
        [SerializeField] private float treeBaseY = 140f;
        [SerializeField] private Vector2 airportSafeCenterXZ = new Vector2(538f, 69f);
        [SerializeField] private Vector2 airportSafeHalfSizeXZ = new Vector2(1400f, 2800f);
        [SerializeField] private float cityOuterRadius = 5200f;
        [SerializeField] private int randomSeed = 2026;

        [Header("Tree Visuals")]
        [SerializeField] private Color foliageColorA = new Color(0.16f, 0.42f, 0.18f, 1f);
        [SerializeField] private Color foliageColorB = new Color(0.24f, 0.50f, 0.22f, 1f);
        [SerializeField] private Color foliageColorC = new Color(0.32f, 0.52f, 0.20f, 1f);

        private readonly Dictionary<Transform, (Vector3 localPos, Vector3 localScale)> originalBuildingTransforms =
            new Dictionary<Transform, (Vector3, Vector3)>();

        private readonly List<Matrix4x4[]> treeBatches = new List<Matrix4x4[]>();
        private readonly List<MaterialPropertyBlock> treePropertyBlocks = new List<MaterialPropertyBlock>();
        private Mesh treeMesh;
        private Material treeMaterial;
        private bool isInitialized = false;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            RebuildEnhancements();
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            RestoreBuildingTransforms();
            CleanupResources();
            isInitialized = false;
        }

        private void OnValidate()
        {
            if (isActiveAndEnabled)
            {
                RebuildEnhancements();
            }
        }

        public void RebuildEnhancements()
        {
            if (enableBuildingHeightVariation)
            {
                ApplyBuildingHeightVariation();
            }
            else
            {
                RestoreBuildingTransforms();
            }

            if (enableVegetation)
            {
                BuildVegetationInstances();
            }
            else
            {
                treeBatches.Clear();
                treePropertyBlocks.Clear();
            }

            isInitialized = true;
        }

        private void ApplyBuildingHeightVariation()
        {
            MeshFilter[] filters = GetComponentsInChildren<MeshFilter>(true);
            Vector3 coreWorld = new Vector3(
                airportSafeCenterXZ.x + urbanCoreOffsetXZ.x,
                treeBaseY,
                airportSafeCenterXZ.y + urbanCoreOffsetXZ.y);

            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter mf = filters[i];
                if (mf == null || mf.sharedMesh == null) continue;
                string objName = mf.gameObject.name;
                if (!objName.StartsWith("Buildings_", StringComparison.OrdinalIgnoreCase)) continue;

                Transform tr = mf.transform;
                if (!originalBuildingTransforms.ContainsKey(tr))
                {
                    originalBuildingTransforms[tr] = (tr.localPosition, tr.localScale);
                }

                var orig = originalBuildingTransforms[tr];
                Bounds b = mf.sharedMesh.bounds;
                Vector3 tileWorldCenter = tr.parent != null
                    ? tr.parent.TransformPoint(orig.localPos + Vector3.Scale(b.center, orig.localScale))
                    : tr.TransformPoint(b.center);

                float distToCore = Vector2.Distance(
                    new Vector2(tileWorldCenter.x, tileWorldCenter.z),
                    new Vector2(coreWorld.x, coreWorld.z));
                float coreWeight = 1f - Mathf.Clamp01(distToCore / Mathf.Max(200f, urbanCoreRadius));

                // Deterministic hash per tile name
                int hash = StableHash(objName) ^ randomSeed;
                float rand01 = ((hash & 0xFFFF) / 65535f);
                float randMid = (((hash >> 16) & 0xFFFF) / 65535f);

                // Central urban area gets taller towers + strong contrast; outer blocks stay lower/varied
                float targetMin = Mathf.Lerp(minHeightScale, 1.05f, coreWeight);
                float targetMax = Mathf.Lerp(1.35f, maxHeightScale, coreWeight);
                float shaped = Mathf.Pow(rand01, coreWeight > 0.35f ? 0.75f : 1.25f);
                float heightMul = Mathf.Lerp(targetMin, targetMax, shaped);

                // Occasional landmark cluster spike in urban core
                if (coreWeight > 0.45f && randMid > 0.78f)
                {
                    heightMul *= 1.18f;
                }

                Vector3 newScale = new Vector3(orig.localScale.x, orig.localScale.y * heightMul, orig.localScale.z);
                float minYLocal = b.min.y;
                float deltaY = minYLocal * orig.localScale.y * (1f - heightMul);

                tr.localScale = newScale;
                tr.localPosition = orig.localPos + new Vector3(0f, deltaY, 0f);
            }
        }

        private void RestoreBuildingTransforms()
        {
            foreach (var kvp in originalBuildingTransforms)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.localPosition = kvp.Value.localPos;
                    kvp.Key.localScale = kvp.Value.localScale;
                }
            }
        }

        private void BuildVegetationInstances()
        {
            EnsureTreeMeshAndMaterial();
            treeBatches.Clear();
            treePropertyBlocks.Clear();

            // Gather road tile world centers for roadside greenery placement
            List<Vector3> roadCenters = new List<Vector3>();
            MeshFilter[] filters = GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                MeshFilter mf = filters[i];
                if (mf == null || mf.sharedMesh == null) continue;
                if (mf.gameObject.name.StartsWith("Roads_", StringComparison.OrdinalIgnoreCase))
                {
                    Vector3 wc = mf.transform.TransformPoint(mf.sharedMesh.bounds.center);
                    if (!IsInsideAirportSafeZone(wc.x, wc.z))
                    {
                        roadCenters.Add(wc);
                    }
                }
            }

            System.Random rng = new System.Random(randomSeed + 911);
            List<Matrix4x4> allMatrices = new List<Matrix4x4>(targetTreeCount);
            List<Vector4> allColors = new List<Vector4>(targetTreeCount);

            // 1. Park groves (~35% of trees in dense clusters of 10-16 trees)
            int parkTarget = Mathf.RoundToInt(targetTreeCount * 0.35f);
            int attempts = 0;
            while (allMatrices.Count < parkTarget && attempts < 200)
            {
                attempts++;
                float angle = (float)(rng.NextDouble() * Math.PI * 2.0);
                float dist = Mathf.Lerp(1500f, cityOuterRadius * 0.85f, (float)rng.NextDouble());
                float cx = airportSafeCenterXZ.x + Mathf.Cos(angle) * dist;
                float cz = airportSafeCenterXZ.y + Mathf.Sin(angle) * dist;
                if (IsInsideAirportSafeZone(cx, cz)) continue;

                int clusterCount = rng.Next(10, 17);
                for (int c = 0; c < clusterCount && allMatrices.Count < parkTarget; c++)
                {
                    float a2 = (float)(rng.NextDouble() * Math.PI * 2.0);
                    float r2 = (float)(rng.NextDouble() * 140f);
                    float tx = cx + Mathf.Cos(a2) * r2;
                    float tz = cz + Mathf.Sin(a2) * r2;
                    if (IsInsideAirportSafeZone(tx, tz)) continue;

                    AddTreeInstance(rng, tx, tz, allMatrices, allColors, scaleBoost: 1.15f);
                }
            }

            // 2. Roadside greenery (~35% near existing Roads_* tiles)
            int roadTarget = Mathf.RoundToInt(targetTreeCount * 0.70f);
            if (roadCenters.Count > 0)
            {
                int rAttempts = 0;
                while (allMatrices.Count < roadTarget && rAttempts < roadTarget * 4)
                {
                    rAttempts++;
                    Vector3 rc = roadCenters[rng.Next(roadCenters.Count)];
                    float ox = (float)(rng.NextDouble() * 240.0 - 120.0);
                    float oz = (float)(rng.NextDouble() * 240.0 - 120.0);
                    float tx = rc.x + ox;
                    float tz = rc.z + oz;
                    if (IsInsideAirportSafeZone(tx, tz)) continue;

                    AddTreeInstance(rng, tx, tz, allMatrices, allColors, scaleBoost: 0.95f);
                }
            }

            // 3. Remaining scattered landscape trees
            int sAttempts = 0;
            while (allMatrices.Count < targetTreeCount && sAttempts < targetTreeCount * 6)
            {
                sAttempts++;
                float angle = (float)(rng.NextDouble() * Math.PI * 2.0);
                float dist = Mathf.Lerp(1400f, cityOuterRadius, (float)Math.Sqrt(rng.NextDouble()));
                float tx = airportSafeCenterXZ.x + Mathf.Cos(angle) * dist;
                float tz = airportSafeCenterXZ.y + Mathf.Sin(angle) * dist;
                if (IsInsideAirportSafeZone(tx, tz)) continue;

                AddTreeInstance(rng, tx, tz, allMatrices, allColors, scaleBoost: 1.0f);
            }

            // Split into GPU-instanced batches (max 500 per DrawMeshInstanced call)
            const int batchSize = 500;
            for (int i = 0; i < allMatrices.Count; i += batchSize)
            {
                int count = Mathf.Min(batchSize, allMatrices.Count - i);
                var matBatch = allMatrices.GetRange(i, count).ToArray();
                var colBatch = allColors.GetRange(i, count).ToArray();

                var mpb = new MaterialPropertyBlock();
                mpb.SetVectorArray(BaseColorId, colBatch);
                mpb.SetVectorArray(ColorId, colBatch);

                treeBatches.Add(matBatch);
                treePropertyBlocks.Add(mpb);
            }
        }

        private void AddTreeInstance(
            System.Random rng,
            float x,
            float z,
            List<Matrix4x4> matrices,
            List<Vector4> colors,
            float scaleBoost)
        {
            float s = Mathf.Lerp(14f, 28f, (float)rng.NextDouble()) * scaleBoost;
            float h = s * Mathf.Lerp(0.95f, 1.45f, (float)rng.NextDouble());
            float yaw = (float)(rng.NextDouble() * 360.0);

            matrices.Add(Matrix4x4.TRS(
                new Vector3(x, treeBaseY, z),
                Quaternion.Euler(0f, yaw, 0f),
                new Vector3(s, h, s)));

            int cIdx = rng.Next(3);
            Color baseCol = cIdx == 0 ? foliageColorA : (cIdx == 1 ? foliageColorB : foliageColorC);
            float tintVar = Mathf.Lerp(0.88f, 1.12f, (float)rng.NextDouble());
            Color c = new Color(
                Mathf.Clamp01(baseCol.r * tintVar),
                Mathf.Clamp01(baseCol.g * tintVar),
                Mathf.Clamp01(baseCol.b * tintVar),
                1f);
            colors.Add(c);
        }

        private bool IsInsideAirportSafeZone(float x, float z)
        {
            float dx = Mathf.Abs(x - airportSafeCenterXZ.x);
            float dz = Mathf.Abs(z - airportSafeCenterXZ.y);
            return dx < airportSafeHalfSizeXZ.x && dz < airportSafeHalfSizeXZ.y;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext ctx, Camera cam)
        {
            if (!enableVegetation || !isInitialized || treeMesh == null || treeMaterial == null) return;
            if (cam.cameraType == CameraType.Preview || cam.cameraType == CameraType.Reflection) return;
            if ((cam.cullingMask & (1 << gameObject.layer)) == 0) return;

            for (int i = 0; i < treeBatches.Count; i++)
            {
                Graphics.DrawMeshInstanced(
                    treeMesh,
                    0,
                    treeMaterial,
                    treeBatches[i],
                    treeBatches[i].Length,
                    treePropertyBlocks[i],
                    ShadowCastingMode.Off,
                    true,
                    gameObject.layer,
                    cam,
                    LightProbeUsage.Off);
            }
        }

        private void EnsureTreeMeshAndMaterial()
        {
            if (treeMesh == null)
            {
                treeMesh = CreateStylizedTreeMesh();
            }
            if (treeMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader != null)
                {
                    treeMaterial = new Material(shader)
                    {
                        name = "Runtime_TreeCanopy_Instanced",
                        enableInstancing = true,
                        hideFlags = HideFlags.HideAndDontSave
                    };
                    treeMaterial.SetFloat("_Smoothness", 0.12f);
                    treeMaterial.SetColor(BaseColorId, foliageColorB);
                }
            }
        }

        private static Mesh CreateStylizedTreeMesh()
        {
            // Clean 2-tier low-poly canopy + short base (24 tris total) for crisp WebGL instancing
            Mesh m = new Mesh { name = "StylizedTree", hideFlags = HideFlags.HideAndDontSave };
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            AddPyramidTier(verts, tris, 0.25f, 1.05f, 0.52f);
            AddPyramidTier(verts, tris, 0.72f, 1.55f, 0.36f);

            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static void AddPyramidTier(List<Vector3> verts, List<int> tris, float yBase, float yTop, float radius)
        {
            int sides = 6;
            Vector3 apex = new Vector3(0f, yTop, 0f);
            Vector3 centerBase = new Vector3(0f, yBase, 0f);

            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, yBase, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, yBase, Mathf.Sin(a1) * radius);

                int idx = verts.Count;
                verts.Add(p0);
                verts.Add(p1);
                verts.Add(apex);
                tris.Add(idx);
                tris.Add(idx + 2);
                tris.Add(idx + 1);

                int bIdx = verts.Count;
                verts.Add(centerBase);
                verts.Add(p1);
                verts.Add(p0);
                tris.Add(bIdx);
                tris.Add(bIdx + 1);
                tris.Add(bIdx + 2);
            }
        }

        private void CleanupResources()
        {
            if (treeMesh != null)
            {
                if (Application.isPlaying) Destroy(treeMesh);
                else DestroyImmediate(treeMesh);
                treeMesh = null;
            }
            if (treeMaterial != null)
            {
                if (Application.isPlaying) Destroy(treeMaterial);
                else DestroyImmediate(treeMaterial);
                treeMaterial = null;
            }
        }

        private static int StableHash(string s)
        {
            unchecked
            {
                int h = 23;
                for (int i = 0; i < s.Length; i++) h = h * 31 + s[i];
                return h;
            }
        }
    }
}
