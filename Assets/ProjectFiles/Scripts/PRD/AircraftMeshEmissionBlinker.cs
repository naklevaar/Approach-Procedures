using System;
using System.Collections.Generic;
using UnityEngine;

namespace AircraftSimulator.PRD
{
    public enum LightBlinkMode
    {
        DoubleFlashStrobe, // Authentic Airbus double-flash: flash - pause - flash - long pause
        SinglePulse,       // Rhythmic single pulse (Aviation beacon / flashing nav ~1 Hz)
        SteadyOn,          // Steady continuous illumination
        Off                // Light turned off
    }

    /// <summary>
    /// Controls aircraft exterior mesh emission to blink realistically like an actual airliner (Airbus A320).
    /// Supports an array of White strobe light meshes (e.g. left wingtip, right wingtip, tail)
    /// alongside Red beacon/port and Green starboard lights:
    /// 1. White Meshes (Wingtip & Tail Strobes): Authentic Double-Flash Strobe across all meshes.
    /// 2. Red Mesh(es) (Anti-Collision Beacon / Port Wingtip): Single Pulse (~1 Hz).
    /// 3. Green Mesh(es) (Starboard Wingtip Nav / Strobe): Single Pulse or Steady On.
    /// 
    /// Automatically reads and preserves the high HDR emission colors from the assigned materials
    /// (e.g. EmissionRed, EmissionGreen, EmissionWhite) so bloom triggers strongly in OrbitView.
    /// Uses MaterialPropertyBlock to prevent unnecessary material duplication and eliminate GC allocations.
    /// </summary>
    [AddComponentMenu("Aircraft Simulator/PRD/Aircraft Mesh Emission Blinker")]
    [DisallowMultipleComponent]
    public class AircraftMeshEmissionBlinker : MonoBehaviour
    {
        [Header("=== AUTO HDR PRESERVATION ===")]
        [Tooltip("When enabled, reads the high HDR emission color directly from the material assigned to each mesh.")]
        [SerializeField] private bool autoReadHDRFromMaterials = true;

        [Header("=== 1. WHITE LIGHT MESHES (STROBES) ===")]
        [Tooltip("Array of separate MeshRenderers for all White strobe lights (e.g. left wingtip, right wingtip, tail).")]
        [SerializeField] private MeshRenderer[] whiteLightMeshes;
        [Tooltip("Single slot for backwards compatibility (automatically merged into white lights list).")]
        [SerializeField] private MeshRenderer whiteLightMesh;
        [SerializeField] private LightBlinkMode whiteMode = LightBlinkMode.DoubleFlashStrobe;
        [SerializeField] private Color whiteHDRColor = new Color(30f, 30f, 30f, 1f);
        [SerializeField] private float whiteCycleDuration = 1.25f;
        [SerializeField] private float whiteFlash1Duration = 0.06f;
        [SerializeField] private float whiteFlashGapDuration = 0.10f;
        [SerializeField] private float whiteFlash2Duration = 0.06f;
        [SerializeField] private float whiteTimeOffset = 0f;

        [Header("=== 2. RED LIGHT MESHES (BEACON / PORT) ===")]
        [Tooltip("Separate MeshRenderer(s) for Red light(s) (e.g. fuselage beacon or left wingtip).")]
        [SerializeField] private MeshRenderer[] redLightMeshes;
        [SerializeField] private MeshRenderer redLightMesh;
        [SerializeField] private LightBlinkMode redMode = LightBlinkMode.SinglePulse;
        [SerializeField] private Color redHDRColor = new Color(30f, 0f, 0f, 1f);
        [SerializeField] private float redCycleDuration = 1.0f;
        [SerializeField] private float redFlashDuration = 0.30f;
        [Tooltip("Time offset to stagger red beacon from white strobes so they don't fire simultaneously.")]
        [SerializeField] private float redTimeOffset = 0.45f;

        [Header("=== 3. GREEN LIGHT MESHES (STARBOARD) ===")]
        [Tooltip("Separate MeshRenderer(s) for Green light(s) (e.g. right wingtip).")]
        [SerializeField] private MeshRenderer[] greenLightMeshes;
        [SerializeField] private MeshRenderer greenLightMesh;
        [SerializeField] private LightBlinkMode greenMode = LightBlinkMode.SinglePulse;
        [SerializeField] private Color greenHDRColor = new Color(0f, 30f, 0f, 1f);
        [SerializeField] private float greenCycleDuration = 1.0f;
        [SerializeField] private float greenFlashDuration = 0.30f;
        [SerializeField] private float greenTimeOffset = 0.45f;

        [Header("=== OPTIONAL COMBINED AIRFRAME (FALLBACK) ===")]
        [Tooltip("Optional combined airframe renderer used if individual mesh slots are not assigned.")]
        [SerializeField] private MeshRenderer combinedAirframeRenderer;

        // Cached active renderers & materials
        private readonly List<MeshRenderer> activeWhiteRenderers = new List<MeshRenderer>();
        private readonly List<Material[]> activeWhiteMaterials = new List<Material[]>();

        private readonly List<MeshRenderer> activeRedRenderers = new List<MeshRenderer>();
        private readonly List<Material[]> activeRedMaterials = new List<Material[]>();

        private readonly List<MeshRenderer> activeGreenRenderers = new List<MeshRenderer>();
        private readonly List<Material[]> activeGreenMaterials = new List<Material[]>();

        // Cached material property blocks (0 GC in Update)
        private MaterialPropertyBlock whiteBlock;
        private MaterialPropertyBlock redBlock;
        private MaterialPropertyBlock greenBlock;

        // Fallback submesh indices if combined airframe is used
        private Material[] combinedMaterials;
        private readonly List<int> combinedWhiteIndices = new List<int>();
        private readonly List<int> combinedRedIndices = new List<int>();
        private readonly List<int> combinedGreenIndices = new List<int>();

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private bool isInitialized = false;

        public MeshRenderer[] WhiteLightMeshes { get => whiteLightMeshes; set { whiteLightMeshes = value; isInitialized = false; } }
        public MeshRenderer WhiteLightMesh { get => whiteLightMesh; set { whiteLightMesh = value; isInitialized = false; } }

        public MeshRenderer[] RedLightMeshes { get => redLightMeshes; set { redLightMeshes = value; isInitialized = false; } }
        public MeshRenderer RedLightMesh { get => redLightMesh; set { redLightMesh = value; isInitialized = false; } }

        public MeshRenderer[] GreenLightMeshes { get => greenLightMeshes; set { greenLightMeshes = value; isInitialized = false; } }
        public MeshRenderer GreenLightMesh { get => greenLightMesh; set { greenLightMesh = value; isInitialized = false; } }

        public Color WhiteHDRColor { get => whiteHDRColor; set => whiteHDRColor = value; }
        public Color RedHDRColor { get => redHDRColor; set => redHDRColor = value; }
        public Color GreenHDRColor { get => greenHDRColor; set => greenHDRColor = value; }

        public LightBlinkMode WhiteMode { get => whiteMode; set => whiteMode = value; }
        public LightBlinkMode RedMode { get => redMode; set => redMode = value; }
        public LightBlinkMode GreenMode { get => greenMode; set => greenMode = value; }

        private void Awake()
        {
            InitializeLighting();
        }

        private void OnEnable()
        {
            if (!isInitialized)
            {
                InitializeLighting();
            }
        }

        public void InitializeLighting()
        {
            if (whiteBlock == null) whiteBlock = new MaterialPropertyBlock();
            if (redBlock == null) redBlock = new MaterialPropertyBlock();
            if (greenBlock == null) greenBlock = new MaterialPropertyBlock();

            // 1. Auto-discover individual meshes if unassigned
            AutoDiscoverMeshes();

            // 2. Initialize White Meshes (Array + single slot merged)
            activeWhiteRenderers.Clear();
            activeWhiteMaterials.Clear();

            if (whiteLightMeshes != null)
            {
                for (int i = 0; i < whiteLightMeshes.Length; i++)
                {
                    var mr = whiteLightMeshes[i];
                    if (mr != null && !activeWhiteRenderers.Contains(mr))
                    {
                        activeWhiteRenderers.Add(mr);
                    }
                }
            }
            if (whiteLightMesh != null && !activeWhiteRenderers.Contains(whiteLightMesh))
            {
                activeWhiteRenderers.Add(whiteLightMesh);
            }

            for (int i = 0; i < activeWhiteRenderers.Count; i++)
            {
                var mr = activeWhiteRenderers[i];
                if (autoReadHDRFromMaterials && mr.sharedMaterial != null)
                {
                    Color matColor = mr.sharedMaterial.GetColor(EmissionColorId);
                    if (matColor.maxColorComponent > 1.0f && whiteHDRColor.maxColorComponent <= 1.0f)
                    {
                        whiteHDRColor = matColor;
                    }
                }

                var mats = mr.materials;
                EnableEmissionOnMaterials(mats);
                activeWhiteMaterials.Add(mats);
            }

            // 3. Initialize Red Meshes
            activeRedRenderers.Clear();
            activeRedMaterials.Clear();

            if (redLightMeshes != null)
            {
                for (int i = 0; i < redLightMeshes.Length; i++)
                {
                    var mr = redLightMeshes[i];
                    if (mr != null && !activeRedRenderers.Contains(mr))
                    {
                        activeRedRenderers.Add(mr);
                    }
                }
            }
            if (redLightMesh != null && !activeRedRenderers.Contains(redLightMesh))
            {
                activeRedRenderers.Add(redLightMesh);
            }

            for (int i = 0; i < activeRedRenderers.Count; i++)
            {
                var mr = activeRedRenderers[i];
                if (autoReadHDRFromMaterials && mr.sharedMaterial != null)
                {
                    Color matColor = mr.sharedMaterial.GetColor(EmissionColorId);
                    if (matColor.maxColorComponent > 1.0f && redHDRColor.maxColorComponent <= 1.0f)
                    {
                        redHDRColor = matColor;
                    }
                }

                var mats = mr.materials;
                EnableEmissionOnMaterials(mats);
                activeRedMaterials.Add(mats);
            }

            // 4. Initialize Green Meshes
            activeGreenRenderers.Clear();
            activeGreenMaterials.Clear();

            if (greenLightMeshes != null)
            {
                for (int i = 0; i < greenLightMeshes.Length; i++)
                {
                    var mr = greenLightMeshes[i];
                    if (mr != null && !activeGreenRenderers.Contains(mr))
                    {
                        activeGreenRenderers.Add(mr);
                    }
                }
            }
            if (greenLightMesh != null && !activeGreenRenderers.Contains(greenLightMesh))
            {
                activeGreenRenderers.Add(greenLightMesh);
            }

            for (int i = 0; i < activeGreenRenderers.Count; i++)
            {
                var mr = activeGreenRenderers[i];
                if (autoReadHDRFromMaterials && mr.sharedMaterial != null)
                {
                    Color matColor = mr.sharedMaterial.GetColor(EmissionColorId);
                    if (matColor.maxColorComponent > 1.0f && greenHDRColor.maxColorComponent <= 1.0f)
                    {
                        greenHDRColor = matColor;
                    }
                }

                var mats = mr.materials;
                EnableEmissionOnMaterials(mats);
                activeGreenMaterials.Add(mats);
            }

            // 5. Fallback: If any mesh group is missing, initialize from combined airframe renderer
            if (activeWhiteRenderers.Count == 0 || activeRedRenderers.Count == 0 || activeGreenRenderers.Count == 0)
            {
                InitializeCombinedFallback();
            }

            isInitialized = true;
        }

        private void AutoDiscoverMeshes()
        {
            bool hasWhite = (whiteLightMeshes != null && whiteLightMeshes.Length > 0) || whiteLightMesh != null;
            bool hasRed = (redLightMeshes != null && redLightMeshes.Length > 0) || redLightMesh != null;
            bool hasGreen = (greenLightMeshes != null && greenLightMeshes.Length > 0) || greenLightMesh != null;

            if (hasWhite && hasRed && hasGreen) return;

            // Search children of current GameObject, AL_Aircraft_Own, or AL_World_A320
            var candidates = new List<MeshRenderer>();
            candidates.AddRange(GetComponentsInChildren<MeshRenderer>(true));

            var own = GameObject.Find("AL_Aircraft_Own");
            if (own != null)
            {
                candidates.AddRange(own.GetComponentsInChildren<MeshRenderer>(true));
            }

            var world = GameObject.Find("AL_World_A320");
            if (world != null && world != gameObject)
            {
                candidates.AddRange(world.GetComponentsInChildren<MeshRenderer>(true));
            }

            var discoveredWhite = new List<MeshRenderer>();
            var discoveredRed = new List<MeshRenderer>();
            var discoveredGreen = new List<MeshRenderer>();

            foreach (var mr in candidates)
            {
                if (mr == null) continue;
                string goName = mr.gameObject.name.ToLower();
                string matName = (mr.sharedMaterial != null) ? mr.sharedMaterial.name.ToLower() : "";

                // White candidate
                if (!hasWhite)
                {
                    if (goName.Contains("white") || goName.Contains("strobe") || matName.Contains("white") ||
                        goName == "capsule (2)" || goName == "capsule (3)" || goName == "capsule (4)")
                    {
                        if (!discoveredWhite.Contains(mr)) discoveredWhite.Add(mr);
                    }
                }

                // Red candidate
                if (!hasRed)
                {
                    if (goName.Contains("red") || goName.Contains("beacon") || goName.Contains("port") || matName.Contains("red") || goName == "capsule")
                    {
                        if (!discoveredRed.Contains(mr)) discoveredRed.Add(mr);
                    }
                }

                // Green candidate
                if (!hasGreen)
                {
                    if (goName.Contains("green") || goName.Contains("starboard") || matName.Contains("green") || goName == "capsule (1)")
                    {
                        if (!discoveredGreen.Contains(mr)) discoveredGreen.Add(mr);
                    }
                }
            }

            if (!hasWhite && discoveredWhite.Count > 0)
            {
                whiteLightMeshes = discoveredWhite.ToArray();
            }
            if (!hasRed && discoveredRed.Count > 0)
            {
                redLightMeshes = discoveredRed.ToArray();
            }
            if (!hasGreen && discoveredGreen.Count > 0)
            {
                greenLightMeshes = discoveredGreen.ToArray();
            }
        }

        private void InitializeCombinedFallback()
        {
            if (combinedAirframeRenderer == null)
            {
                var af = GameObject.Find("Airframe");
                if (af != null) combinedAirframeRenderer = af.GetComponent<MeshRenderer>();
            }

            if (combinedAirframeRenderer == null) return;

            combinedMaterials = combinedAirframeRenderer.materials;
            if (combinedMaterials == null || combinedMaterials.Length == 0) return;

            combinedWhiteIndices.Clear();
            combinedRedIndices.Clear();
            combinedGreenIndices.Clear();

            for (int i = 0; i < combinedMaterials.Length; i++)
            {
                var mat = combinedMaterials[i];
                if (mat == null) continue;
                string matName = mat.name.ToLower();

                if (activeWhiteRenderers.Count == 0 && (matName.Contains("strobe_backlight_blink") || matName.Contains("strobe_light")))
                {
                    combinedWhiteIndices.Add(i);
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else if (activeRedRenderers.Count == 0 && (matName.Contains("red_emission") || matName.Contains("beacon") || matName.Contains("red_nav")))
                {
                    combinedRedIndices.Add(i);
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                else if (activeGreenRenderers.Count == 0 && matName.Contains("green_light"))
                {
                    combinedGreenIndices.Add(i);
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
            }
        }

        private void EnableEmissionOnMaterials(Material[] mats)
        {
            if (mats == null) return;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null)
                {
                    mats[i].EnableKeyword("_EMISSION");
                    mats[i].globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
            }
        }

        private void Update()
        {
            if (!isInitialized) return;

            float time = Time.time;

            // 1. Update White Light Meshes (Strobes)
            Color currentWhite = EvaluateLightColor(whiteMode, time, whiteTimeOffset, whiteCycleDuration, whiteFlash1Duration, whiteFlashGapDuration, whiteFlash2Duration, whiteHDRColor);
            if (activeWhiteRenderers.Count > 0)
            {
                for (int i = 0; i < activeWhiteRenderers.Count; i++)
                {
                    ApplyEmission(activeWhiteRenderers[i], activeWhiteMaterials[i], whiteBlock, currentWhite);
                }
            }
            else if (combinedMaterials != null && combinedWhiteIndices.Count > 0)
            {
                ApplyColorToIndices(combinedMaterials, combinedWhiteIndices, currentWhite);
            }

            // 2. Update Red Light Meshes (Beacon / Port)
            Color currentRed = EvaluateLightColor(redMode, time, redTimeOffset, redCycleDuration, redFlashDuration, 0f, 0f, redHDRColor);
            if (activeRedRenderers.Count > 0)
            {
                for (int i = 0; i < activeRedRenderers.Count; i++)
                {
                    ApplyEmission(activeRedRenderers[i], activeRedMaterials[i], redBlock, currentRed);
                }
            }
            else if (combinedMaterials != null && combinedRedIndices.Count > 0)
            {
                ApplyColorToIndices(combinedMaterials, combinedRedIndices, currentRed);
            }

            // 3. Update Green Light Meshes (Starboard)
            Color currentGreen = EvaluateLightColor(greenMode, time, greenTimeOffset, greenCycleDuration, greenFlashDuration, 0f, 0f, greenHDRColor);
            if (activeGreenRenderers.Count > 0)
            {
                for (int i = 0; i < activeGreenRenderers.Count; i++)
                {
                    ApplyEmission(activeGreenRenderers[i], activeGreenMaterials[i], greenBlock, currentGreen);
                }
            }
            else if (combinedMaterials != null && combinedGreenIndices.Count > 0)
            {
                ApplyColorToIndices(combinedMaterials, combinedGreenIndices, currentGreen);
            }
        }

        private Color EvaluateLightColor(LightBlinkMode mode, float time, float offset, float cycle, float f1, float gap, float f2, Color hdrColor)
        {
            switch (mode)
            {
                case LightBlinkMode.SteadyOn:
                    return hdrColor;

                case LightBlinkMode.SinglePulse:
                {
                    float t = (time + offset) % Mathf.Max(0.1f, cycle);
                    return (t < f1) ? hdrColor : Color.black;
                }

                case LightBlinkMode.DoubleFlashStrobe:
                {
                    float t = (time + offset) % Mathf.Max(0.1f, cycle);
                    float f2Start = f1 + gap;
                    float f2End = f2Start + f2;
                    bool active = (t < f1) || (t >= f2Start && t < f2End);
                    return active ? hdrColor : Color.black;
                }

                case LightBlinkMode.Off:
                default:
                    return Color.black;
            }
        }

        private void ApplyEmission(MeshRenderer renderer, Material[] mats, MaterialPropertyBlock block, Color color)
        {
            // Apply via MaterialPropertyBlock (efficient, no allocations)
            if (block != null && renderer != null)
            {
                renderer.GetPropertyBlock(block);
                block.SetColor(EmissionColorId, color);
                renderer.SetPropertyBlock(block);
            }

            // Also keep instanced materials in sync so inspector & shaders reflect the emission color
            if (mats != null)
            {
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null)
                    {
                        mats[i].SetColor(EmissionColorId, color);
                    }
                }
            }
        }

        private void ApplyColorToIndices(Material[] mats, List<int> indices, Color color)
        {
            for (int i = 0; i < indices.Count; i++)
            {
                int idx = indices[i];
                if (idx < mats.Length && mats[idx] != null)
                {
                    mats[idx].SetColor(EmissionColorId, color);
                }
            }
        }

        /// <summary>
        /// Ensures an AircraftMeshEmissionBlinker exists in the scene on play,
        /// without duplicating if one is already attached by the user.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttachToAircraft()
        {
            // If already present anywhere in the scene (e.g. on AL_World_A320 or AL_Aircraft_Own), do nothing!
            if (FindFirstObjectByType<AircraftMeshEmissionBlinker>() != null)
            {
                return;
            }

            var airframe = GameObject.Find("Airframe");
            if (airframe != null)
            {
                var target = airframe.transform.parent != null ? airframe.transform.parent.gameObject : airframe;
                if (target.GetComponent<AircraftMeshEmissionBlinker>() == null)
                {
                    target.AddComponent<AircraftMeshEmissionBlinker>();
                }
            }
        }
    }
}
