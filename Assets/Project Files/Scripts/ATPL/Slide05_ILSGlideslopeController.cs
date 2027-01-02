using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    /// <summary>
    /// Slide 05: ILS Localizer & Glideslope Beams (Precision vs Non-Precision Rules).
    /// Features:
    /// - Scale 500 for Slide 05 aircraft (Inspector tunable from 10 to 2000).
    /// - SINGLE 3D volumetric cone: True circular 3D Localizer Cone (Cyan, apex terminating directly at touchdown).
    /// - Live Inspector Upward Tilt Angle (coneUpwardTiltAngle, default 3.0°) allowing the 3D cone to tilt upwards along the glidepath.
    /// - Flight path line moves DYNAMICALLY with Localizer & Glideslope sliders (aircraft and line move together).
    /// - Rock-solid, realistic aircraft rotation: heading strictly aligned to runway 180°, smooth descent pitch (-3°),
    ///   smooth pitch-up climb on missed approach, and zero absurd twisting when localizer slider is moved.
    /// - Cockpit camera positioned more ahead of the aircraft (ahead of the cockpit/nose POV), with live Inspector offsets.
    /// - Full integration with ATPL_AvionicsHUD: drives Localizer needle (left/right), Glideslope needle (up/down),
    ///   Radio Altimeter, DME, and red GS OUT warning flag in real time as sliders move.
    /// - Glideslope Failure (GS Out): GS beam collapses, line transitions to Red LOC-only Non-Precision profile
    ///   with smooth descent into MDA (450 FT AGL), flat level-off, and a smooth CURVING missed approach climb.
    /// - Safe deactivation: calls s2.DeactivateSlide02() instead of deactivating the ATPL_Systems GameObject.
    /// - Dedicated 3-camera rig (Cockpit, Side Profile, Top Radar) with Inspector-tunable positions and euler angles.
    /// </summary>
    public class Slide05_ILSGlideslopeController : MonoBehaviour
    {
        [Header("Slide 05 Status")]
        [SerializeField] private bool isSlide05Active = false;
        [SerializeField] private bool isGlideslopeFailed = false;
        [SerializeField] private bool isPaused = false;

        public bool IsSlide05Active => isSlide05Active;
        public bool IsGlideslopeFailed => isGlideslopeFailed;
        public bool IsPaused => isPaused;
        public float FinalHeading => currentFinalHeading;
        public float CurrentPitch => currentAircraftPitch;

        private float currentFinalHeading = 180f;
        private float currentAircraftPitch = 0f;

        [Header("Runway Touchdown Anchor (Apex of Localizer Cone)")]
        [Tooltip("Exact world position of the runway touchdown point (where localizer cone apex terminates on the runway surface)")]
        [SerializeField] private Vector3 touchdownWorldPos = new Vector3(-845f, 185f, 192f);
        [SerializeField] private float precisionRolloutDistance = 1500f;
        [Tooltip("Extra rollout distance (units) after nosewheel lowers to 0 deg")]
        [SerializeField] private float extraRolloutAfterNoseDown = 250f;
        private float prevDustDistance = 5200f;
        [SerializeField] private float glidepathAngle = 3.0f; // Standard 3.0° ILS Glideslope

        [Header("Single 3D Localizer Cone (Procedural Circular Cone)")]
        [Tooltip("Length of the Localizer cone extending along the approach corridor in world units")]
        [SerializeField] private float coneLength = 5200f;
        [Tooltip("Base radius of the circular Localizer cone at maximum approach range")]
        [Range(100f, 2500f)]
        [SerializeField] private float coneBaseRadius = 550f;
        [Tooltip("Upward tilt angle of the 3D cone in degrees (e.g. 3.0° to align with the 3° glidepath)")]
        [Range(-5f, 15f)]
        [SerializeField] private float coneUpwardTiltAngle = 3.0f;
        [Tooltip("Manual base center offset to nudge the cone position in Inspector")]
        [SerializeField] private Vector3 coneBaseCenterOffset = Vector3.zero;
        [Tooltip("Number of radial segments around the circular base of the cone")]
        [Range(16, 64)]
        [SerializeField] private int coneSegments = 36;
        [Tooltip("Color and transparency of the 3D Localizer Cone")]
        [SerializeField] private Color localizerConeColor = new Color(0.12f, 0.78f, 1.0f, 0.16f);
        [Tooltip("Color of the outer boundary rays and base ring of the cone")]
        [SerializeField] private Color coneOutlineColor = new Color(0.20f, 0.85f, 1.0f, 0.85f);
        [SerializeField] private float coneOutlineWidth = 8f;

        [Header("Interactive Sliders & Displacement Scaling")]
        [Tooltip("Current Localizer lateral offset in dots (-2.5 to +2.5 dots)")]
        [Range(-2.5f, 2.5f)]
        [SerializeField] private float localizerOffsetDots = 0f;
        [Tooltip("Current Glideslope vertical offset in dots (-2.0 to +2.0 dots)")]
        [Range(-2.0f, 2.0f)]
        [SerializeField] private float glideslopeOffsetDots = 0f;

        [Tooltip("Lateral displacement per dot of Localizer offset in world units")]
        [SerializeField] private float localizerUnitsPerDot = 75f;
        [Tooltip("Vertical displacement per dot of Glideslope offset in world units at far approach entry")]
        [SerializeField] private float glideslopeUnitsPerDot = 55f;

        [Header("Glideslope Failure & Non-Precision Minima")]
        [Tooltip("Minimum Descent Altitude (MDA) above runway surface in world units when GS fails (~450 FT AGL)")]
        [SerializeField] private float mdaAltitudeAGL = 137f;
        [Tooltip("Distance from touchdown where aircraft initiates missed approach climb when GS is out")]
        [SerializeField] private float missedApproachDistance = 900f;
        [Tooltip("Extra distance (world units) the missed approach climb path extends past the runway threshold.")]
        [SerializeField] private float missedApproachExtension = 1500f;
        [Tooltip("Climb height for the curved missed approach climb in world units")]
        [SerializeField] private float missedApproachClimbHeight = 360f;
        [Tooltip("Lateral curving drift during missed approach climb")]
        [SerializeField] private float missedApproachLateralCurve = 70f;

        [Header("Flight Path Line Visuals (Moves With Sliders)")]
        [SerializeField] private Color precisionPathColor = new Color(0.92f, 0.32f, 0.98f, 0.95f); // Vibrant Magenta
        [SerializeField] private Color failurePathColor = new Color(1.0f, 0.20f, 0.20f, 0.95f);    // Warning Red
        [SerializeField] private float pathLineWidth = 14f;
        [SerializeField] private int splineResolution = 60;

        [Header("Dedicated Slide 05 Aircraft")]
        [SerializeField] private GameObject aircraftSlide05;
        [Tooltip("Aircraft scale multiplier in Inspector (Requested at 500)")]
        [Range(10f, 2000f)]
        [SerializeField] private float aircraftScaleMultiplier = 500f;
        [SerializeField] private Vector3 aircraftScale = new Vector3(500f, 500f, 500f);

        [Header("Aircraft Orientation & Stabilized Flight Tuning")]
        [Tooltip("Base heading of the aircraft toward the runway (default 180° for south approach)")]
        [SerializeField] private float baseHeading = 180f;
        [Tooltip("Subtle crab angle multiplier toward centerline when offset (default 0.3 for stabilized approach)")]
        [Range(0f, 3f)]
        [SerializeField] private float crabYawMultiplier = 0.3f;
        [Tooltip("Bank roll angle multiplier into localizer turns (default 0 for stabilized wings-level ILS)")]
        [Range(0f, 10f)]
        [SerializeField] private float bankRollMultiplier = 0f;
        [Tooltip("Euler rotation offset to correct model orientation (default -90, 0, 0 for Low Poly Filler Flight)")]
        [SerializeField] private Vector3 aircraftEulerOffset = new Vector3(-90f, 0f, 0f);
        [Tooltip("Pitch-up angle in degrees during missed approach climb (e.g. 14° nose-up attitude)")]
        [Range(5f, 25f)]
        [SerializeField] private float missedApproachPitchUp = 14f;

        [Header("Aircraft Flight Kinematics")]
        [Tooltip("If true, aircraft advances automatically along the dynamic flight path")]
        [SerializeField] private bool autoFlight = true;
        [Tooltip("Approach flight speed in world units per second")]
        [Range(50f, 800f)]
        [SerializeField] private float flightSpeed = 220f;
        [Tooltip("Normalized flight progress along path from 0.0 (entry) to 1.0 (touchdown)")]
        [Range(0f, 1f)]
        [SerializeField] private float flightProgress = 0.15f;

        [Header("Cockpit Camera Tuning (More Ahead of Current)")]
        [Tooltip("Distance ahead of the aircraft along the flight direction (-Z) to position the cockpit camera")]
        [Range(-100f, 400f)]
        [SerializeField] private float cockpitCamForwardAhead = 120f;
        [Tooltip("Height offset of the cockpit camera relative to aircraft")]
        [Range(-50f, 150f)]
        [SerializeField] private float cockpitCamHeightOffset = 18f;
        [Tooltip("Lateral offset of the cockpit camera relative to aircraft")]
        [Range(-50f, 50f)]
        [SerializeField] private float cockpitCamLateralOffset = 0f;

        [Header("Dedicated Slide 05 Camera Views (Inspector Controlled)")]
        [Tooltip("First-person cockpit view looking down the approach corridor toward the runway")]
        [SerializeField] private Vector3 cockpitViewPosition = new Vector3(-842f, 420f, 4200f);
        [SerializeField] private Vector3 cockpitViewEuler = new Vector3(3.0f, 180f, 0f);

        [Tooltip("Side profile view following the Slide 05 aircraft in 3D, with fixed fallback if unassigned")]
        [SerializeField] private bool followAircraftInSideView = true;
        [SerializeField] private Vector3 sideViewFollowOffset = new Vector3(1350f, 190f, 0f);
        [SerializeField] private Vector3 sideViewPosition = new Vector3(800f, 550f, 2500f);
        [SerializeField] private Vector3 sideViewEuler = new Vector3(8.0f, -112f, 0f);

        public bool FollowAircraftInSideView => followAircraftInSideView && aircraftSlide05 != null;

        [Tooltip("Top radar view looking down at centerline alignment and localizer cone")]
        [SerializeField] private Vector3 topViewPosition = new Vector3(-842f, 3800f, 2500f);
        [SerializeField] private Vector3 topViewEuler = new Vector3(90f, 180f, 0f);

        // Visual Runtime References
        [Header("3D Text Visibility")]
        [SerializeField] private bool show3DTexts = false;
        public bool Show3DTexts { get => show3DTexts; set => show3DTexts = value; }

        private GameObject slide05Root;
        private MeshFilter coneMeshFilter;
        private MeshRenderer coneMeshRenderer;
        private LineRenderer coneBaseRingLine;
        private LineRenderer[] coneRayLines;
        private LineRenderer runwayCenterline;
        private LineRenderer activeDynamicFlightPathLine;
        private TextMesh statusBillboardText;

        // Cached other slide aircraft to isolate
        private GameObject slide01And02Aircraft;
        private GameObject slide03Aircraft;
        private GameObject slide04Aircraft;

        // Cached flight spline points for aircraft evaluation
        private Vector3[] dynamicSplinePoints;

        // Change tracking for live Inspector updates
        private float lastLocDots = -999f;
        private float lastGsDots = -999f;
        private bool lastGsFailed = false;
        private float lastConeLength = -1f;
        private float lastConeRadius = -1f;
        private float lastConeTilt = -999f;
        private Vector3 lastTouchdownPos = Vector3.zero;

        public float LocalizerOffsetDots => localizerOffsetDots;
        public float GlideslopeOffsetDots => glideslopeOffsetDots;
        public Vector3 TouchdownWorldPos => touchdownWorldPos;

        private void Awake()
        {
            FindSceneReferences();
        }

        private void Start()
        {
            if (isSlide05Active)
            {
                ActivateSlide05();
            }
        }

        public void FindSceneReferences()
        {
            if (slide01And02Aircraft == null) slide01And02Aircraft = GameObject.Find("Low Poly Filler Flight");
            if (slide03Aircraft == null) slide03Aircraft = GameObject.Find("Low Poly Filler Flight_ for_slide_03");
            if (slide04Aircraft == null) slide04Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_04");

            // Touchdown_point transform in scene resides at Z = -914 (Runway 2), which must NOT override Runway 1 / Slide 05 apex.
            // Retain the Inspector value or fallback to standard apex (-842f, 130f, 316f).
            // Runway 1 touchdown position (-845, 164, 192)
            touchdownWorldPos = ATPL_LandingKinematics.Runway1TouchdownPos;
            precisionRolloutDistance = Mathf.Max(precisionRolloutDistance, 1350f) + Mathf.Max(0f, extraRolloutAfterNoseDown);

            EnsureSlide05AircraftExists();
        }

        private void EnsureSlide05AircraftExists()
        {
            Vector3 targetScale = (aircraftScaleMultiplier > 0.01f)
                ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                : aircraftScale;

            if (aircraftSlide05 != null)
            {
                aircraftSlide05.transform.localScale = targetScale;
                return;
            }

            var existing = GameObject.Find("Low Poly Filler Flight_for_slide_05");
            if (existing != null)
            {
                aircraftSlide05 = existing;
                aircraftSlide05.transform.localScale = targetScale;
                return;
            }

            // Clone from base low poly filler flight
            GameObject template = GameObject.Find("Low Poly Filler Flight");
            if (template == null) template = GameObject.Find("Low Poly Filler Flight (5)");
            if (template != null)
            {
                aircraftSlide05 = Instantiate(template);
                aircraftSlide05.name = "Low Poly Filler Flight_for_slide_05";
                aircraftSlide05.transform.localScale = targetScale;
                aircraftSlide05.SetActive(false);
            }
        }

        #region Slide Lifecycle

        public void ActivateSlide05()
        {
            isSlide05Active = true;
            isPaused = false;
            FindSceneReferences();

            // 1. Hide aircraft from previous slides
            if (slide01And02Aircraft != null) slide01And02Aircraft.SetActive(false);
            if (slide03Aircraft != null) slide03Aircraft.SetActive(false);
            if (slide04Aircraft != null) slide04Aircraft.SetActive(false);

            var s4 = FindFirstObjectByType<Slide04_MinimumSectorAltitudeController>();
            if (s4 != null && s4.IsSlide04Active) s4.DeactivateSlide04();

            var s3 = FindFirstObjectByType<Slide03_SpeedCategoriesController>();
            if (s3 != null && s3.IsSlide03Active) s3.DeactivateSlide03();

            // CRITICAL: Deactivate Slide 02's diorama via method call — NEVER call s2.gameObject.SetActive(false),
            // because s2 is attached to ATPL_Systems which would deactivate the entire core engine!
            var s2 = FindFirstObjectByType<Slide02_StraightInAndMinimaController>();
            if (s2 != null) s2.DeactivateSlide02();

            // 2. Build or activate diorama
            if (slide05Root == null)
            {
                BuildSlide05Diorama();
            }
            else
            {
                slide05Root.SetActive(true);
            }

            if (!show3DTexts)
            {
                Remove3DTexts();
            }

            // 3. Activate dedicated Slide 05 aircraft
            if (aircraftSlide05 != null)
            {
                Vector3 targetScale = (aircraftScaleMultiplier > 0.01f)
                    ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                    : aircraftScale;
                aircraftSlide05.transform.localScale = targetScale;
                aircraftSlide05.SetActive(true);
            }

            // 4. Update Visuals, Path, Pose, and Avionics HUD
            UpdateConeMesh();
            UpdateDynamicFlightPath();
            UpdateAircraftPose();
            SyncAvionicsHUD();

            // 5. Switch to default camera
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.SetCameraView(ATPLCameraView.Cockpit, immediate: true);
            }

            var wsCheck = GameObject.Find("Slide05_world_space_images") ?? GameObject.Find("Slide05_World_Space_Images");
            if (wsCheck != null) wsCheck.SetActive(true);
        }

        public void DeactivateSlide05()
        {
            isSlide05Active = false;

            if (slide05Root != null)
            {
                slide05Root.SetActive(false);
            }

            var wsCheck = GameObject.Find("Slide05_world_space_images") ?? GameObject.Find("Slide05_World_Space_Images");
            if (wsCheck != null) wsCheck.SetActive(false);

            if (aircraftSlide05 != null) aircraftSlide05.SetActive(false);
            if (slide01And02Aircraft != null) slide01And02Aircraft.SetActive(true);

            var hud = FindFirstObjectByType<ATPL_AvionicsHUD>();
            if (hud != null)
            {
                hud.ClearDirectNeedles();
                hud.SetGlideslopeFailure(false);
            }
        }

        #endregion

        #region Interactive Controls (Sliders & Buttons)

        public void SetLocalizerOffsetDots(float dots)
        {
            localizerOffsetDots = Mathf.Clamp(dots, -2.5f, 2.5f);
            UpdateDynamicFlightPath();
            UpdateAircraftPose();
            SyncAvionicsHUD();
        }

        public void SetGlideslopeOffsetDots(float dots)
        {
            glideslopeOffsetDots = Mathf.Clamp(dots, -2.0f, 2.0f);
            UpdateDynamicFlightPath();
            UpdateAircraftPose();
            SyncAvionicsHUD();
        }

        public void CenterNeedles()
        {
            localizerOffsetDots = 0f;
            glideslopeOffsetDots = 0f;
            UpdateDynamicFlightPath();
            UpdateAircraftPose();
            SyncAvionicsHUD();
        }

        public void ToggleGlideslopeFailure()
        {
            SetGlideslopeFailure(!isGlideslopeFailed);
        }

        public void SetGlideslopeFailure(bool failed)
        {
            isGlideslopeFailed = failed;
            UpdateDynamicFlightPath();
            UpdateAircraftPose();
            SyncAvionicsHUD();
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        #endregion

        #region Procedural Diorama Construction

        private void BuildSlide05Diorama()
        {
            slide05Root = new GameObject("Slide05_ILS_Glideslope_Diorama");

            // 1. Single 3D Volumetric Localizer Cone (Cyan)
            GameObject coneObj = new GameObject("Procedural_Localizer_3DCone");
            coneObj.transform.SetParent(slide05Root.transform, false);
            coneMeshFilter = coneObj.AddComponent<MeshFilter>();
            coneMeshRenderer = coneObj.AddComponent<MeshRenderer>();
            coneMeshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            coneMeshRenderer.receiveShadows = false;
            coneMeshRenderer.material = CreateTransparentUnlitMaterial(localizerConeColor);

            // 2. Cone Outlines: Circular Base Ring + 4 Ray Lines
            coneBaseRingLine = CreateLine(slide05Root.transform, "Cone_Base_Ring_Outline", coneOutlineColor, coneOutlineWidth);
            coneRayLines = new LineRenderer[4];
            for (int i = 0; i < 4; i++)
            {
                coneRayLines[i] = CreateLine(slide05Root.transform, $"Cone_Ray_{i}", coneOutlineColor, coneOutlineWidth * 0.75f);
            }

            // 3. Extended Runway Centerline Track Line (White)
            runwayCenterline = CreateLine(slide05Root.transform, "Runway_Centerline_Track", new Color(1f, 1f, 1f, 0.6f), 6f);

            // 4. Dynamic Interactive Flight Path Line (Magenta for Precision GS, Red for Failure NPA)
            activeDynamicFlightPathLine = CreateLine(slide05Root.transform, "Active_Dynamic_Flight_Path", precisionPathColor, pathLineWidth);

            // 5. Billboard Status Text (Disabled if show3DTexts is false)
            if (show3DTexts)
            {
                GameObject billObj = new GameObject("Slide05_StatusBillboard");
                billObj.transform.SetParent(slide05Root.transform, false);
                statusBillboardText = billObj.AddComponent<TextMesh>();
                statusBillboardText.fontSize = 28;
                statusBillboardText.characterSize = 1.6f;
                statusBillboardText.alignment = TextAlignment.Center;
                statusBillboardText.anchor = TextAnchor.MiddleCenter;
                statusBillboardText.fontStyle = FontStyle.Bold;

                var wsCheck = GameObject.Find("Slide05_world_space_images") ?? GameObject.Find("Slide05_World_Space_Images");
                if (wsCheck != null)
                {
                    billObj.SetActive(false);
                }
            }

            UpdateConeMesh();
            UpdateDynamicFlightPath();
        }

        public void Remove3DTexts()
        {
            if (statusBillboardText != null)
            {
                Destroy(statusBillboardText.gameObject);
                statusBillboardText = null;
            }

            if (slide05Root != null)
            {
                var textMeshes = slide05Root.GetComponentsInChildren<TextMesh>(true);
                foreach (var tm in textMeshes)
                {
                    if (tm != null && tm.gameObject != null)
                    {
                        Destroy(tm.gameObject);
                    }
                }
            }
        }

        private LineRenderer CreateLine(Transform parent, string name, Color color, float width)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.material = CreateLineMaterial(color);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.useWorldSpace = true;
            lr.startWidth = width;
            lr.endWidth = width;
            return lr;
        }

        private Material CreateLineMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            Material mat = new Material(shader);
            mat.color = color;
            return mat;
        }

        private Material CreateTransparentUnlitMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            Material mat = new Material(shader);
            mat.SetFloat("_Surface", 1); // Transparent
            mat.SetFloat("_Blend", 0);   // Alpha blend
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
            mat.color = color;
            return mat;
        }

        #endregion

        #region True 3D Circular Cone Generation with Upward Tilt

        /// <summary>
        /// Generates a true 3D circular cone:
        /// Apex terminates directly at the runway touchdown point (Vector3(-842, 135, 316)).
        /// The circular base extends out to distance 'coneLength' and is tilted UPWARD by 'coneUpwardTiltAngle'
        /// (default 3.0° to align with the 3° glidepath in the sky).
        /// </summary>
        private void UpdateConeMesh()
        {
            if (coneMeshFilter == null) return;

            Mesh mesh = coneMeshFilter.sharedMesh;
            if (mesh == null)
            {
                mesh = new Mesh();
                mesh.name = "Localizer3DConeMesh";
                coneMeshFilter.mesh = mesh;
            }
            mesh.Clear();

            Vector3 apex = touchdownWorldPos;
            float L = coneLength;
            float R = coneBaseRadius;
            int N = Mathf.Max(16, coneSegments);

            // Upward tilt angle in radians
            float phi = coneUpwardTiltAngle * Mathf.Deg2Rad;
            // Axis direction of the cone: extends forward (+Z) and upward (+Y)
            Vector3 axis = new Vector3(0f, Mathf.Sin(phi), Mathf.Cos(phi)).normalized;

            // Base center in 3D world space
            Vector3 baseCenter = apex + axis * L + coneBaseCenterOffset;

            // Compute orthogonal radial basis vectors on the circular base plane:
            // uVec is horizontal right, vVec is perpendicular in the vertical tilt plane
            Vector3 uVec = Vector3.right; // (1, 0, 0)
            Vector3 vVec = Vector3.Cross(axis, uVec).normalized;

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            // Vertex 0: Cone Apex (Touchdown surface point)
            verts.Add(apex);

            // Base Ring Vertices (1 to N)
            for (int i = 0; i < N; i++)
            {
                float angle = (i / (float)N) * Mathf.PI * 2f;
                Vector3 radialOffset = (uVec * Mathf.Cos(angle) + vVec * Mathf.Sin(angle)) * R;
                verts.Add(baseCenter + radialOffset);
            }

            // Build Double-Sided Cone Side Triangles
            for (int i = 0; i < N; i++)
            {
                int current = 1 + i;
                int next = 1 + ((i + 1) % N);

                // Front face
                tris.Add(0);
                tris.Add(current);
                tris.Add(next);

                // Back face (visible from inside cockpit)
                tris.Add(0);
                tris.Add(next);
                tris.Add(current);
            }

            mesh.vertices = verts.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            // Outline Base Ring
            if (coneBaseRingLine != null)
            {
                coneBaseRingLine.positionCount = N + 1;
                for (int i = 0; i <= N; i++)
                {
                    float angle = (i / (float)N) * Mathf.PI * 2f;
                    Vector3 radialOffset = (uVec * Mathf.Cos(angle) + vVec * Mathf.Sin(angle)) * R;
                    coneBaseRingLine.SetPosition(i, baseCenter + radialOffset);
                }
            }

            // Outline Rays from Apex to 4 Cardinal Points on the Base Ring (Top, Right, Bottom, Left)
            if (coneRayLines != null && coneRayLines.Length == 4)
            {
                float[] cardinalAngles = new float[] { Mathf.PI * 0.5f, 0f, -Mathf.PI * 0.5f, Mathf.PI };
                for (int i = 0; i < 4; i++)
                {
                    if (coneRayLines[i] == null) continue;
                    float a = cardinalAngles[i];
                    Vector3 ringPt = baseCenter + (uVec * Mathf.Cos(a) + vVec * Mathf.Sin(a)) * R;
                    coneRayLines[i].positionCount = 2;
                    coneRayLines[i].SetPosition(0, apex);
                    coneRayLines[i].SetPosition(1, ringPt);
                }
            }

            // Centerline on the Runway Ground
            if (runwayCenterline != null)
            {
                runwayCenterline.positionCount = 2;
                runwayCenterline.SetPosition(0, apex + new Vector3(0f, 0.5f, -800f));
                runwayCenterline.SetPosition(1, apex + new Vector3(0f, 0.5f, coneLength));
            }
        }

        #endregion

        #region Dynamic Interactive Flight Path Generation (Moves with Sliders & Smooth Curved Climb)

        /// <summary>
        /// Generates the dynamic flight path spline line:
        /// - Line physically shifts and bends as the user adjusts the Localizer and Glideslope sliders.
        /// - Precision Mode: Smooth descending glidepath (Magenta).
        /// - Failure Mode (GS Out): Smooth descent to MDA (450 FT AGL), flat level-off along MDA shelf,
        ///   followed by an authentic smooth CURVING missed approach climb arc into the sky.
        /// - Both lateral and vertical offsets smoothly taper to zero at the touchdown point, guaranteeing the line NEVER touches underground.
        /// </summary>
        private void UpdateDynamicFlightPath()
        {
            if (activeDynamicFlightPathLine == null) return;

            Vector3 apex = touchdownWorldPos;
            float L = coneLength;
            float gsTan = Mathf.Tan(glidepathAngle * Mathf.Deg2Rad);

            // Compute raw slider offsets
            float xOffsetMax = localizerOffsetDots * localizerUnitsPerDot;
            float yOffsetMax = glideslopeOffsetDots * glideslopeUnitsPerDot;

            int count = Mathf.Max(32, splineResolution);
            dynamicSplinePoints = new Vector3[count];

            if (!isGlideslopeFailed)
            {
                // PRECISION 3.0° GLIDESLOPE WITH SLIDER DISPLACEMENT
                activeDynamicFlightPathLine.material.color = precisionPathColor;

                float minPrecDist = -Mathf.Max(0f, precisionRolloutDistance);
                for (int i = 0; i < count; i++)
                {
                    float u = (float)i / (count - 1); // 0 = Rollout end, 1 = Entry
                    float dist = Mathf.Lerp(minPrecDist, L, u);

                    // Smooth ease curve: offsets taper gently toward zero at touchdown
                    float taper = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(dist / Mathf.Max(1f, L)));

                    // Lateral X: centerline + tapered localizer slider offset
                    float x = apex.x + xOffsetMax * taper;

                    // Nominal 3.0° glidepath height (clamped at runway level during rollout)
                    float nomY = apex.y + Mathf.Max(0f, dist) * gsTan;

                    // Vertical Y with tapered glideslope offset
                    float y = nomY + yOffsetMax * taper;

                    // Absolute safety floor: Line NEVER goes below runway surface
                    y = Mathf.Max(apex.y, y);

                    // Longitudinal Z
                    float z = apex.z + dist;

                    dynamicSplinePoints[i] = new Vector3(x, y, z);
                }
            }
            else
            {
                // NON-PRECISION LOC-ONLY MDA LEVEL-OFF PROFILE WITH SMOOTH CURVED MISSED APPROACH CLIMB
                activeDynamicFlightPathLine.material.color = failurePathColor;

                float mdaY = apex.y + mdaAltitudeAGL;
                float levelDist = (mdaAltitudeAGL / gsTan) + 600f; // Distance where descent levels off at MDA

                float minDist = -Mathf.Max(0f, missedApproachExtension);
                float climbSpan = Mathf.Max(1f, missedApproachDistance - minDist);

                for (int i = 0; i < count; i++)
                {
                    float u = (float)i / (count - 1);
                    float dist = Mathf.Lerp(minDist, L, u);
                    float taper = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(dist / Mathf.Max(1f, L)));

                    float x = apex.x + xOffsetMax * taper;
                    float z = apex.z + dist;
                    float y;

                    if (dist > levelDist)
                    {
                        // 1. Initial descent from approach entry down to MDA shelf with smooth curvature into level-off
                        float tDescent = (dist - levelDist) / (L - levelDist);
                        float entryY = apex.y + L * gsTan;
                        float smoothDescent = Mathf.SmoothStep(0f, 1f, tDescent);
                        y = Mathf.Lerp(mdaY, entryY, smoothDescent);
                    }
                    else if (dist > missedApproachDistance)
                    {
                        // 2. Strict level-off along MDA hard floor
                        y = mdaY;
                    }
                    else
                    {
                        // 3. Smooth curving missed approach / go-around climb arc extending past threshold
                        float tClimb = Mathf.Clamp01((missedApproachDistance - dist) / climbSpan);

                        // Smooth progressive pitch-up curve (S-curve with progressive ramp)
                        float curvedRamp = Mathf.SmoothStep(0f, 1f, Mathf.Pow(tClimb, 1.25f));
                        y = mdaY + curvedRamp * missedApproachClimbHeight;

                        // Smooth lateral curvature during climb
                        float latCurve = Mathf.Sin(tClimb * Mathf.PI * 0.5f) * missedApproachLateralCurve;
                        x += latCurve;
                    }

                    y = Mathf.Max(apex.y + 0.8f, y);
                    dynamicSplinePoints[i] = new Vector3(x, y, z);
                }
            }

            if (!isGlideslopeFailed)
            {
                // Keep aircraft spline untouched; clip only the visual pink LineRenderer so it ends at the cone apex
                List<Vector3> visualPts = new List<Vector3>(count);
                visualPts.Add(apex);
                for (int i = 0; i < count; i++)
                {
                    if (dynamicSplinePoints[i].z > apex.z + 0.5f)
                    {
                        visualPts.Add(dynamicSplinePoints[i]);
                    }
                }
                activeDynamicFlightPathLine.positionCount = visualPts.Count;
                activeDynamicFlightPathLine.SetPositions(visualPts.ToArray());
            }
            else
            {
                activeDynamicFlightPathLine.positionCount = count;
                activeDynamicFlightPathLine.SetPositions(dynamicSplinePoints);
            }

            UpdateStatusBillboard();
        }

        private void UpdateStatusBillboard()
        {
            if (statusBillboardText == null) return;

            var wsCheck = GameObject.Find("Slide05_world_space_images") ?? GameObject.Find("Slide05_World_Space_Images");
            if (wsCheck != null)
            {
                statusBillboardText.gameObject.SetActive(false);
                return;
            }

            Vector3 pos = touchdownWorldPos + new Vector3(0f, 260f, 2200f);
            statusBillboardText.transform.position = pos;

            if (!isGlideslopeFailed)
            {
                statusBillboardText.color = precisionPathColor;
                statusBillboardText.text = "INSTRUMENT LANDING SYSTEM (ILS PRECISION)\n" +
                                           $"<size=22><color=#00E5FF>VHF LOCALIZER CONE: ±2.5° Course ({localizerOffsetDots:+0.0;-0.0;0.0} dots)</color></size>\n" +
                                           $"<size=20><color=#E879F9>UHF GLIDESLOPE: 3.0° Glidepath ({glideslopeOffsetDots:+0.0;-0.0;0.0} dots) -> DA 200 FT</color></size>";
            }
            else
            {
                statusBillboardText.color = failurePathColor;
                statusBillboardText.text = "⚠️ GLIDESLOPE OUT / INOPERATIVE!\n" +
                                           "<size=22><color=#FF4444>DOWNGRADED TO NON-PRECISION APPROACH (LOC-ONLY)</color></size>\n" +
                                           "<size=20><color=#FFD700>MANDATORY MDA ENFORCED: 450 FT AGL (CURVED MISSED APPROACH CLIMB)</color></size>";
            }
        }

        #endregion

        #region Aircraft Pose & Stabilized Realistic Rotation

        private void Update()
        {
            if (!isSlide05Active) return;

            // 1. Live Sizing in Inspector (Scale 500)
            if (aircraftSlide05 != null)
            {
                Vector3 targetScale = (aircraftScaleMultiplier > 0.01f)
                    ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                    : aircraftScale;
                if (aircraftSlide05.transform.localScale != targetScale)
                {
                    aircraftSlide05.transform.localScale = targetScale;
                }
            }

            // 2. Flight Kinematics
            float minDist = isGlideslopeFailed ? -Mathf.Max(0f, missedApproachExtension) : -Mathf.Max(0f, precisionRolloutDistance);
            float pathSpan = Mathf.Max(100f, coneLength - minDist);
            if (autoFlight && !isPaused && coneLength > 100f)
            {
                // Advance aircraft along the path (progress decreases from 1.0 down to 0.0)
                float deltaProg = (flightSpeed * Time.deltaTime) / pathSpan;
                flightProgress -= deltaProg;

                if (flightProgress <= 0.02f)
                {
                    flightProgress = 0.98f; // Loop back to start of approach
                }
            }

            // 3. Live Inspector Changes
            bool geomChanged = Mathf.Abs(lastConeLength - coneLength) > 0.5f ||
                               Mathf.Abs(lastConeRadius - coneBaseRadius) > 0.5f ||
                               Mathf.Abs(lastConeTilt - coneUpwardTiltAngle) > 0.05f ||
                               Vector3.Distance(lastTouchdownPos, touchdownWorldPos) > 0.1f ||
                               (lastGsFailed != isGlideslopeFailed);

            bool trimChanged = Mathf.Abs(lastLocDots - localizerOffsetDots) > 0.01f ||
                               Mathf.Abs(lastGsDots - glideslopeOffsetDots) > 0.01f;

            if (geomChanged)
            {
                lastConeLength = coneLength;
                lastConeRadius = coneBaseRadius;
                lastConeTilt = coneUpwardTiltAngle;
                lastTouchdownPos = touchdownWorldPos;
                lastGsFailed = isGlideslopeFailed;
                UpdateConeMesh();
                UpdateDynamicFlightPath();
            }
            else if (trimChanged)
            {
                lastLocDots = localizerOffsetDots;
                lastGsDots = glideslopeOffsetDots;
                UpdateDynamicFlightPath();
            }

            UpdateAircraftPose();
            SyncAvionicsHUD();
        }

        /// <summary>
        /// Positions the aircraft strictly on the dynamic flight path line.
        /// Applies rock-solid, stabilized ILS orientation:
        /// - Heading strictly follows the runway approach axis (180°), with subtle crab toward course.
        /// - Pitch aligns with the 3° glidepath descent, flattening at MDA, and pitching up (+10°) on missed approach climb.
        /// - Wings remain stable and level (zero absurd twisting or tumbling when Localizer slider is moved).
        /// </summary>
        private void UpdateAircraftPose()
        {
            if (aircraftSlide05 == null || dynamicSplinePoints == null || dynamicSplinePoints.Length < 2) return;

            int count = dynamicSplinePoints.Length;
            float clampedProg = Mathf.Clamp(flightProgress, 0.001f, 0.999f);

            // In dynamicSplinePoints: index 0 is Touchdown, index (count - 1) is Approach Entry
            float exactIdx = clampedProg * (count - 1);
            int idxA = Mathf.Clamp(Mathf.FloorToInt(exactIdx), 0, count - 2);
            int idxB = idxA + 1;
            float frac = exactIdx - idxA;

            Vector3 ptA = dynamicSplinePoints[idxA];
            Vector3 ptB = dynamicSplinePoints[idxB];
            Vector3 planePos = Vector3.Lerp(ptA, ptB, frac);
            aircraftSlide05.transform.position = planePos;

            // Compute pitch angle based on approach phase
            float minDist = isGlideslopeFailed ? -Mathf.Max(0f, missedApproachExtension) : -Mathf.Max(0f, precisionRolloutDistance);
            float dist = Mathf.Lerp(minDist, coneLength, clampedProg);
            float pitchAngle = glidepathAngle; // Default +3.0° nose-down descent attitude

            if (!isGlideslopeFailed)
            {
                ATPL_LandingKinematics.EvaluateUnifiedLanding(
                    dist, glidepathAngle, out float heightAboveTouchdown, out pitchAngle);
                // Keep tapered lateral localizer & vertical glideslope offsets when far out, tapering cleanly to 0 in flare
                if (dist >= ATPL_LandingKinematics.DefaultNoseUpTrimStartDistance)
                {
                    aircraftSlide05.transform.position = planePos;
                }
                else
                {
                    float flareBlend = Mathf.Clamp01(dist / ATPL_LandingKinematics.DefaultNoseUpTrimStartDistance);
                    Vector3 landedPos = new Vector3(
                        Mathf.Lerp(touchdownWorldPos.x, planePos.x, flareBlend),
                        touchdownWorldPos.y + heightAboveTouchdown + Mathf.Max(0f, planePos.y - (touchdownWorldPos.y + dist * Mathf.Tan(glidepathAngle * Mathf.Deg2Rad))) * flareBlend,
                        touchdownWorldPos.z + dist);
                    aircraftSlide05.transform.position = landedPos;
                }
            }

            float climbTurnHeading = 0f;
            float climbBankRoll = 0f;

            if (isGlideslopeFailed)
            {
                float levelDist = (mdaAltitudeAGL / Mathf.Tan(glidepathAngle * Mathf.Deg2Rad)) + 600f;
                if (dist > levelDist - 300f)
                {
                    // Smoothly transition from -3 deg descent pitch to 0 deg level-off at MDA (no instant snap)
                    float levelBlend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((levelDist + 300f - dist) / 600f));
                    pitchAngle = Mathf.Lerp(-glidepathAngle, 0f, levelBlend);
                }
                else if (dist > missedApproachDistance)
                {
                    pitchAngle = 0f; // Level-off along MDA hard floor
                }
                else
                {
                    // Pitching up smoothly into the missed approach climb
                    // In Unity Euler (pitch, 180, 0), negative pitchAngle tilts nose UP into the sky
                    float climbSpan = Mathf.Max(1f, missedApproachDistance - minDist);
                    float tClimb = Mathf.Clamp01((missedApproachDistance - dist) / climbSpan);
                    pitchAngle = Mathf.Lerp(0f, -missedApproachPitchUp, Mathf.SmoothStep(0f, 1f, tClimb));

                    // Subtle heading adjustment and coordinated bank into the lateral curving missed approach climb
                    climbTurnHeading = Mathf.Lerp(0f, -4.5f, Mathf.SmoothStep(0f, 1f, tClimb));
                    climbBankRoll = Mathf.Sin(tClimb * Mathf.PI) * -5f;
                }
            }

            currentAircraftPitch = pitchAngle;

            // Subtle crab heading toward course if offset (e.g. at most 1° to 2° for realism)
            float crabHeading = Mathf.Clamp(-localizerOffsetDots * crabYawMultiplier, -3f, 3f);
            float finalHeading = baseHeading + crabHeading + climbTurnHeading;
            currentFinalHeading = finalHeading;

            // Bank roll angle (default 0 for stabilized wings-level ILS approach)
            float bankRoll = Mathf.Clamp(-localizerOffsetDots * bankRollMultiplier, -6f, 6f) + climbBankRoll;

            // Compute clean, rock-solid rotation:
            // 1. World orientation: Yaw around runway heading, pitch along glidepath/climb
            Quaternion worldFlightRot = Quaternion.Euler(pitchAngle, finalHeading, 0f);
            // 2. Model Euler correction (-90° on X for Low Poly flight model) + optional bank roll
            Quaternion modelCorrection = Quaternion.Euler(aircraftEulerOffset.x, aircraftEulerOffset.y + bankRoll, aircraftEulerOffset.z);

            Quaternion targetRot = worldFlightRot * modelCorrection;
            if (!autoFlight || isPaused || Time.deltaTime <= 0f)
            {
                aircraftSlide05.transform.rotation = targetRot;
            }
            else
            {
                aircraftSlide05.transform.rotation = Quaternion.Slerp(aircraftSlide05.transform.rotation, targetRot, Time.deltaTime * 6f);
            }
        }

        private void SyncAvionicsHUD()
        {
            var hud = FindFirstObjectByType<ATPL_AvionicsHUD>();
            if (hud == null) return;

            hud.SetRunwayThreshold(touchdownWorldPos);
            if (aircraftSlide05 != null)
            {
                hud.SetActiveAircraft(aircraftSlide05.transform);
            }
            hud.SetDirectNeedles(localizerOffsetDots, glideslopeOffsetDots, isGlideslopeFailed);
        }

        private void LateUpdate()
        {
            if (!isSlide05Active) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            if (statusBillboardText != null)
            {
                Vector3 dir = statusBillboardText.transform.position - cam.transform.position;
                if (dir.sqrMagnitude > 0.001f)
                {
                    statusBillboardText.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                }
            }
        }

        #endregion

        #region Camera Views

        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraftSlide05 != null)
            {
                // Aircraft is flying along heading 180° (-Z direction).
                // Moving "ahead" along the flight direction means subtracting along Z (toward runway).
                Vector3 pos = aircraftSlide05.transform.position;
                return new Vector3(pos.x + cockpitCamLateralOffset, pos.y + cockpitCamHeightOffset, pos.z - cockpitCamForwardAhead);
            }
            return cockpitViewPosition;
        }

        public Vector3 GetActiveCockpitViewEuler()
        {
            if (aircraftSlide05 != null && isGlideslopeFailed)
            {
                float minDist = -Mathf.Max(0f, missedApproachExtension);
                float dist = Mathf.Lerp(minDist, coneLength, Mathf.Clamp01(flightProgress));
                if (dist < missedApproachDistance)
                {
                    float climbSpan = Mathf.Max(1f, missedApproachDistance - minDist);
                    float tClimb = Mathf.Clamp01((missedApproachDistance - dist) / climbSpan);
                    float climbCamPitch = Mathf.Lerp(cockpitViewEuler.x, cockpitViewEuler.x - missedApproachPitchUp, Mathf.SmoothStep(0f, 1f, tClimb));
                    return new Vector3(climbCamPitch, currentFinalHeading, 0f);
                }
            }
            return cockpitViewEuler;
        }

        public Vector3 GetActiveSideViewPosition()
        {
            if (followAircraftInSideView && aircraftSlide05 != null)
            {
                return aircraftSlide05.transform.position + sideViewFollowOffset;
            }
            return sideViewPosition;
        }

        public Vector3 GetActiveSideViewEuler()
        {
            return sideViewEuler;
        }

        public Vector3 GetActiveTopViewPosition()
        {
            return topViewPosition;
        }

        public Vector3 GetActiveTopViewEuler()
        {
            return topViewEuler;
        }

        #endregion
    }
}
