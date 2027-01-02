using System.Collections.Generic;
using UnityEngine;
using WeatherSystem;

namespace ATPL.Core
{
    public enum Slide07FlightMode
    {
        DirectVor09,
        CircleSouth27,
        LostVisualGoAround
    }

    public enum Slide07SideViewMode
    {
        AutoByPhase = 0,        // Automatically switches based on aircraft position
        Side1_BreakOff = 1,     // Break-off till Straight_start
        Side2_DownwindBase = 2, // Downwind and base turn till Landing_meet
        Side3_FinalLanding = 3, // Final approach descent to touchdown
        Side4_FlyAway = 4       // Mid-landing go-around and fly-away climb (Mode 3)
    }

    /// <summary>
    /// Slide 07: VOR & Circling Approaches — VM(C) (ICAO Doc 8168 / PANS-OPS).
    /// Flight Path:
    /// 1. Aircraft coming inbound on runway centerline.
    /// 2. Moving away from runway: smooth curved right turn from Meeting_point to Straight_start.
    /// 3. Flying side of the runway: pure straight level downwind leg from Straight_start to Descend_start.
    /// 4. Approaching runway from opposite side while descending: smooth curved base turn from Descend_start to Landing_meet.
    /// 5. Landing: straight final approach descent along runway centerline from Landing_meet to Opposite_land(touchdown).
    /// </summary>
    public class Slide07_CirclingApproachesController : MonoBehaviour
    {
        [Header("Slide 07 Status")]
        [SerializeField] private bool isSlide07Active = false;
        [SerializeField] private Slide07FlightMode defaultEntryMode = Slide07FlightMode.DirectVor09;
        [SerializeField] private Slide07FlightMode activeMode = Slide07FlightMode.DirectVor09;
        public bool IsSlide07Active => isSlide07Active;
        public Slide07FlightMode ActiveMode => activeMode;
        public bool FollowAircraftInSideView => aircraftSlide07 != null &&
            ((activeMode == Slide07FlightMode.DirectVor09 && followAircraftInDirectVorSideView) ||
             (activeMode != Slide07FlightMode.DirectVor09 && followAircraftInCirclingSideView));

        [Header("User Scene Points (Under Points_for_Slide07)")]
        [Tooltip("Transform of Meeting_point (where aircraft departs centerline and turns right)")]
        [SerializeField] private Transform pointMeeting;
        [Tooltip("Transform of Straight_start (start of straight flight along side of runway)")]
        [SerializeField] private Transform pointStraightStart;
        [Tooltip("Transform of Descend_start (where base turn descent commences)")]
        [SerializeField] private Transform pointDescendStart;
        [Tooltip("Transform of Landing_meet (where base turn aligns with opposite final approach)")]
        [SerializeField] private Transform pointLandingMeet;
        [Tooltip("Transform of Opposite_land(touchdown) (touchdown on opposite runway surface)")]
        [SerializeField] private Transform pointOppositeLand;
        [Tooltip("Optional transform of Fly_away/Right_turn (custom destination for Mode 3 right turn fly-away)")]
        [SerializeField] private Transform pointFlyAway;

        [Header("Circling Pattern Scale & Altitude Tuning")]
        [Tooltip("Additional altitude (Y) added to circling inbound, downwind, and base waypoints")]
        [SerializeField] private float circlingAltitudeOffset = 1200f;
        [Tooltip("Additional lateral offset (-X) to enlarge the circling downwind width")]
        [SerializeField] private float circlingLateralExpansion = 2800f;
        [Tooltip("Additional longitudinal extension (-Z) to enlarge the circling pattern length")]
        [SerializeField] private float circlingLengthExpansion = 2500f;
        [Tooltip("Vertical lift (units) applied to Mode 2 Circle South 07L touchdown & rollout so the aircraft sits on the runway surface")]
        [SerializeField] private float circleOppositeLandYOffset = 55f;

        [Header("Wheel of Brisbane Downwind Trigger (Object Hidden)")]
        [Tooltip("World position of the removed Wheel of Brisbane used to trigger downwind heavy rain/fog & climbing missed approach")]
        [SerializeField] private Vector3 brisbaneTriggerPos = new Vector3(-9524f, 95f, -5130f);

        [Header("Mode 3 Lost Visual Climbing Left-Turn Tuning (Inspector Controlled)")]
        [Tooltip("Altitude gain above circling downwind altitude during the climbing left turn missed approach")]
        [SerializeField] private float lostVisualClimbGain = 2600f;
        [Tooltip("Z distance past the runway threshold for the missed approach climb-out")]
        [SerializeField] private float lostVisualMissedExitOffsetZ = 9000f;

        [Header("Dedicated Slide 07 Aircraft")]
        [SerializeField] private GameObject aircraftSlide07;
        [Tooltip("Aircraft scale multiplier in Inspector (Scale 500)")]
        [Range(10f, 2000f)]
        [SerializeField] private float aircraftScaleMultiplier = 500f;
        [SerializeField] private Vector3 aircraftScale = new Vector3(500f, 500f, 500f);
        [SerializeField] private Vector3 aircraftEulerOffset = new Vector3(-90f, 0f, 0f);

        [Header("Flight Speed & Controls (Inspector Adjustable)")]
        [Tooltip("Flight speed in world units per second for Circling South & Lost Visual (default 1800 gives ~40s per lap)")]
        [SerializeField] private float flightSpeedWorldUnits = 1800f;
        [Tooltip("Dedicated aircraft speed for Mode 1: Direct VOR RWY 09 (default 600 gives ~11s approach, slower than circling)")]
        [SerializeField] private float directVorFlightSpeed = 600f;
        [Tooltip("Speed multiplier slider (0.1x to 5.0x)")]
        [Range(0.1f, 5.0f)]
        [SerializeField] private float flightSpeedMultiplier = 1.0f;
        [Tooltip("Realistic circling airliner speed scale (slows pattern from 1.5x race speed down to ~145-160 kt visual pacing)")]
        [Range(0.2f, 1.5f)]
        [SerializeField] private float circlingSpeedScale = 0.48f;
        [SerializeField] private bool isPaused = false;
        public bool IsPaused => isPaused;
        public float FlightSpeedMultiplier { get => flightSpeedMultiplier; set => flightSpeedMultiplier = value; }
        public float DirectVorFlightSpeed { get => directVorFlightSpeed; set => directVorFlightSpeed = value; }

        [Header("Mode 1: Direct VOR RWY 09 (Slide 07 Exclusive Touchdown & Rollout)")]
        [Tooltip("Transform of Touchdown_point for Runway 09 (auto-found in scene)")]
        [SerializeField] private Transform touchdownPointTransform;
        [Tooltip("Touchdown world position on runway surface (Slide 07 exclusive Y = 240 -> 242.4 at main-gear touchdown)")]
        [SerializeField] private Vector3 touchdownWorldPos = new Vector3(-845f, 240f, 192f);
        [Tooltip("Slide 07 exclusive Direct VOR touchdown base Y (aircraft touches down at +2.4 = 242.4)")]
        [SerializeField] private float directVorTouchdownY = 240f;
        [Tooltip("Slide 07 exclusive Direct VOR aircraft Y after nose-down derotation on runway rollout")]
        [SerializeField] private float directVorRolloutY = 210f;
        [Tooltip("Extra rollout distance (units) after nosewheel lowers to 0 deg")]
        [SerializeField] private float extraRolloutAfterNoseDown = 250f;
        private float prevDustDistance = 6000f;
        [SerializeField] private float directStartDistance = 6000f;
        [SerializeField] private float glidepathAngle = 3.0f;
        [SerializeField] private float currentDirectDistance = 6000f;

        [Header("Mode 1 Side Profile View (Matches Slide 01 Approach View)")]
        [SerializeField] private bool followAircraftInDirectVorSideView = true;
        [SerializeField] private Vector3 sideViewMode1FollowOffset = new Vector3(1700f, 260f, 0f);
        [Tooltip("Dedicated Side Profile camera position for Mode 1 straight-in approach (used when follow is disabled)")]
        [SerializeField] private Vector3 sideViewMode1Position = new Vector3(7381f, 622f, 3056f);
        [SerializeField] private Vector3 sideViewMode1Euler = new Vector3(8f, -90f, 0f);

        [Header("Mode 2 & 3 Side Cam Follow (Circling & Go-Around)")]
        [SerializeField] private bool followAircraftInCirclingSideView = true;
        [SerializeField] private float sideCamZoomMultiplier = 2.6f;
        [SerializeField] private float circlingSideFollowDistance = 2600f;
        [SerializeField] private float circlingSideFollowHeight = 520f;
        [SerializeField] private float circlingSideFollowTrailOffset = 450f;
        [SerializeField] private float circlingSideFollowLookHeight = 15f;
        [SerializeField] private float sideFollowSmoothSpeed = 2.5f;

        [Header("Mode 3 Lost Visual Gradual Weather Build-Up (Inspector Tweakable)")]
        [SerializeField] private bool enableLostVisualFog = true;
        [Tooltip("Fraction of path to Wheel trigger where weather begins building up (0 = from start of path)")]
        [Range(0f, 0.95f)]
        [SerializeField] private float lostVisualBuildUpStartFraction = 0.0f;
        [Range(0f, 0.01f)]
        [SerializeField] private float lostVisualFogDensity = 0.00035f;
        [SerializeField] private Color lostVisualFogColor = new Color(0.28f, 0.31f, 0.36f, 1f);
        [Range(0f, 1f)]
        [SerializeField] private float lostVisualPeakRainIntensity = 1.0f;
        [Range(10f, 80f)]
        [SerializeField] private float lostVisualStartRainSpeed = 32f;
        [Range(10f, 80f)]
        [SerializeField] private float lostVisualMaxRainSpeed = 80f;
        [Range(0.02f, 1f)]
        [SerializeField] private float lostVisualStartRainSize = 0.25f;
        [Range(0.02f, 1f)]
        [SerializeField] private float lostVisualMaxRainSize = 1.0f;
        [Range(0f, 1f)]
        [SerializeField] private float lostVisualPeakCloudCoverage = 1.0f;
        [Range(0f, 1f)]
        [SerializeField] private float lostVisualPeakCloudDensity = 1.0f;
        [Range(0f, 1f)]
        [SerializeField] private float lostVisualPeakWindStrength = 0.85f;
        [Range(0f, 1f)]
        [SerializeField] private float lostVisualPeakFogIntensity = 0.007f;
        [Tooltip("Keep ONLY the Slide 07 aircraft visible without fog during Lost Visual while the world fades into fog")]
        [SerializeField] private bool keepAircraftVisibleInFog = true;
        [Tooltip("Optional custom no-fog URP Lit shader (auto-finds ATPL/URP Lit (No Fog) if left unassigned)")]
        [SerializeField] private Shader aircraftNoFogShader;

        [Header("Circling Flight Progress")]
        [SerializeField] private float currentDistanceAlongPath = 0f;
        [SerializeField] private float totalPathDistance = 0f;

        [Header("Flight Path Line Aesthetics (Inspector Controlled)")]
        [Tooltip("Width of the 3D flight trajectory lines in world units (Requested to increase line width)")]
        [Range(10f, 200f)]
        [SerializeField] private float pathLineWidth = 45f;
        public float PathLineWidth { get => pathLineWidth; set => pathLineWidth = value; }

        [Header("3D Text Labels Settings")]
        [Tooltip("If true, 3D billboard TextMesh labels are spawned in the scene. Kept false by default to remove 3D text in Slide 07.")]
        [SerializeField] private bool show3DTexts = false;
        public bool Show3DTexts { get => show3DTexts; set => show3DTexts = value; }

        [Header("Cockpit POV Tuning for Slide 07 (Inspector Controlled)")]
        [Tooltip("Distance forward ahead of aircraft center to place cockpit camera")]
        [SerializeField] private float cockpitForwardOffset = 110f;
        [Tooltip("Height above aircraft center to place cockpit camera")]
        [SerializeField] private float cockpitHeightOffset = 20f;
        [Tooltip("Downward pitch angle (degrees) to look through windshield down towards horizon")]
        [SerializeField] private float cockpitPitchOffset = 2.0f;

        [Header("Dedicated Overhead Top / Radar View for Slide 07")]
        [SerializeField] private Vector3 topViewPosition = new Vector3(-4300f, 25000f, -14500f);
        [SerializeField] private Vector3 topViewEuler = new Vector3(90f, 180f, 0f);

        [Header("4 Side Profile Views for Mode 2 & 3 (Inspector Controlled)")]
        [SerializeField] private Slide07SideViewMode sideViewMode = Slide07SideViewMode.AutoByPhase;

        [Tooltip("Side View 1: Inbound approach & break-off till Straight_start")]
        [SerializeField] private Vector3 sideView1Position = new Vector3(4500f, 3400f, 350f);
        [SerializeField] private Vector3 sideView1Euler = new Vector3(8f, -95f, 0f);

        [Tooltip("Side View 2: Downwind leg & sweeping descending base turn till Landing_meet")]
        [SerializeField] private Vector3 sideView2Position = new Vector3(8500f, 4800f, -22000f);
        [SerializeField] private Vector3 sideView2Euler = new Vector3(12f, -90f, 0f);

        [Tooltip("Side View 3: Final approach descent, threshold crossing & touchdown on RWY 27")]
        [SerializeField] private Vector3 sideView3Position = new Vector3(4500f, 2200f, -17500f);
        [SerializeField] private Vector3 sideView3Euler = new Vector3(9f, -90f, 0f);

        [Tooltip("Side View 4: Mid-landing go-around pull-up & fly-away climb past runway (Mode 3)")]
        [SerializeField] private Vector3 sideView4Position = new Vector3(5500f, 3200f, -8000f);
        [SerializeField] private Vector3 sideView4Euler = new Vector3(8f, -95f, 0f);

        // Milestone distances along paths
        private float distToStraightStart = 0f;
        private float distToLandingMeet = 0f;
        private float distToOppositeLandTouchdown = 0f;
        private float distToMidLandGA = 0f;
        private float distToWheelGoAround = 0f;

        // Mode 3 camera lock & pro weather state
        private bool isLostVisualCameraLocked = false;
        private bool wasInLostVisualStorm = false;
        private Vector3 lockedLostVisualCamPos;
        private Vector3 lockedLostVisualCamEuler;

        // Active flight rotation & direction (for dynamic cockpit & side-follow tracking)
        private Quaternion currentFlightRot = Quaternion.identity;
        private float currentRollAngle = 0f;
        private Vector3 currentFlightForward = Vector3.back;
        private Vector3 smoothedSideFollowForward = Vector3.back;

        // Legacy compatibility
        [SerializeField] private Vector3 orbitViewPosition = new Vector3(1800f, 1350f, -1200f);
        [SerializeField] private Vector3 orbitViewEuler = new Vector3(25f, -125f, 0f);

        // Sampled path structures
        private struct PathSample
        {
            public Vector3 position;
            public Vector3 forward;
            public float cumulativeDistance;
        }

        private List<PathSample> mode2Samples = new List<PathSample>();
        private List<PathSample> mode3Samples = new List<PathSample>();

        // Path Line Renderers
        private LineRenderer directVorLine;
        private LineRenderer circlingLine;
        private LineRenderer missedApproachLine;

        // 3D Text Labels
        private TextMesh labelProhibitedSector;
        private TextMesh labelRwy09;
        private TextMesh labelRwy27;
        private TextMesh labelWind;
        private TextMesh labelActivePath;

        private GameObject slide07Root;
        private Slide07RainOverlay rainOverlay;

        [Header("Screen Space Images")]
        [SerializeField] private GameObject screenSpaceImagesRoot;
        [SerializeField] private GameObject imgDirectVor;
        [SerializeField] private GameObject imgCirclingSouth;
        [SerializeField] private GameObject imgLostVisual;

        // Cached other slide aircraft
        private GameObject slide01And02Aircraft;
        private GameObject slide03Aircraft;
        private GameObject slide04Aircraft;
        private GameObject slide05Aircraft;
        private GameObject slide06Aircraft;

        // Tracking user point movements & inspector tuning
        private Vector3 lastMeetingPos;
        private Vector3 lastStraightStartPos;
        private Vector3 lastDescendStartPos;
        private Vector3 lastLandingMeetPos;
        private Vector3 lastOppositeLandPos;
        private Vector3 lastFlyAwayPos;
        private float lastCirclingAltOffset;
        private float lastCirclingLatExp;
        private float lastCirclingLenExp;
        private float lastCircleOppositeLandYOffset;
        private float lastLostVisualClimbGain;
        private float lastLostVisualExitOffsetZ;

        // Cached materials for fog-exempt aircraft visibility during Mode 3 Lost Visual
        private readonly Dictionary<Renderer, Material[]> originalAircraftMaterials = new Dictionary<Renderer, Material[]>();
        private readonly Dictionary<Renderer, Material[]> noFogAircraftMaterials = new Dictionary<Renderer, Material[]>();
        private bool isAircraftNoFogActive = false;

        // Cached skybox & camera state for seamless Lost Visual fog sky blending
        [SerializeField] [Range(0.01f, 1.0f)] private float skyboxSolidFogThreshold = 0.08f;
        private Material savedOriginalSkybox;
        private Material runtimeFogSkyboxMat;
        private bool hasCachedSkyboxProps = false;
        private Color origSkyboxTint = new Color(0.5f, 0.5f, 0.5f, 1f);
        private float origSkyboxExposure = 1f;
        private Color origSkyboxSkyTint = new Color(0.5f, 0.5f, 0.5f, 1f);
        private Color origSkyboxGroundColor = new Color(0.369f, 0.349f, 0.341f, 1f);
        private float origSkyboxAtmosphere = 1f;
        private readonly Dictionary<Camera, CameraClearFlags> savedCameraClearFlags = new Dictionary<Camera, CameraClearFlags>();
        private readonly Dictionary<Camera, Color> savedCameraBgColors = new Dictionary<Camera, Color>();

        private void Awake()
        {
            FindSceneReferences();
            BuildCleanCircuitPaths();
        }

        private void Start()
        {
            if (isSlide07Active)
            {
                ActivateSlide07();
            }
        }

        public void FindSceneReferences()
        {
            if (slide01And02Aircraft == null) slide01And02Aircraft = GameObject.Find("Low Poly Filler Flight");
            if (slide03Aircraft == null) slide03Aircraft = GameObject.Find("Low Poly Filler Flight_ for_slide_03");
            if (slide04Aircraft == null) slide04Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_04");
            if (slide05Aircraft == null) slide05Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_05");
            if (slide06Aircraft == null) slide06Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_06");

            // Look up User Scene Points under "Points_for_Slide07"
            GameObject pointsRoot = GameObject.Find("Points_for_Slide07");
            if (pointsRoot != null)
            {
                if (pointMeeting == null) pointMeeting = pointsRoot.transform.Find("Meeting_point");
                if (pointStraightStart == null) pointStraightStart = pointsRoot.transform.Find("Straight_start");
                if (pointDescendStart == null) pointDescendStart = pointsRoot.transform.Find("Descend_start");
                if (pointLandingMeet == null) pointLandingMeet = pointsRoot.transform.Find("Landing_meet");
                if (pointOppositeLand == null) pointOppositeLand = pointsRoot.transform.Find("Opposite_land(touchdown)");
                if (pointFlyAway == null)
                {
                    pointFlyAway = pointsRoot.transform.Find("Fly_away");
                    if (pointFlyAway == null) pointFlyAway = pointsRoot.transform.Find("FlyAway");
                    if (pointFlyAway == null) pointFlyAway = pointsRoot.transform.Find("Right_turn");
                }
            }

            // Unified Runway 1 Touchdown Point (matches Slide 02)
            touchdownWorldPos = ATPL_LandingKinematics.Runway1TouchdownPos;

            HideWheelOfBrisbane();
            EnsureSlide07AircraftExists();
        }

        private void HideWheelOfBrisbane()
        {
            GameObject wheel = GameObject.Find("Wheel of Brisbane") ?? GameObject.Find("WheelOfBrisbane");
            if (wheel != null && wheel.activeSelf)
            {
                wheel.SetActive(false);
            }
        }

        private void EnsureSlide07AircraftExists()
        {
            Vector3 targetScale = (aircraftScaleMultiplier > 0.01f)
                ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                : aircraftScale;

            if (aircraftSlide07 != null)
            {
                aircraftSlide07.transform.localScale = targetScale;
                return;
            }

            var existing = GameObject.Find("Low Poly Filler Flight_for_slide_07");
            if (existing != null)
            {
                aircraftSlide07 = existing;
                aircraftSlide07.transform.localScale = targetScale;
                return;
            }

            GameObject template = GameObject.Find("Low Poly Filler Flight");
            if (template == null) template = GameObject.Find("Low Poly Filler Flight (5)");
            if (template != null)
            {
                aircraftSlide07 = Instantiate(template);
                aircraftSlide07.name = "Low Poly Filler Flight_for_slide_07";
                aircraftSlide07.transform.localScale = targetScale;
            }
        }

        #region Clean Circuit Path Generation (Zero Extra Turns)

        /// <summary>
        /// Builds the smooth, natural flight path:
        /// 1. Aircraft coming inbound on centerline.
        /// 2. Moving away from runway: smooth single curve to Straight_start.
        /// 3. Flying side of the runway: pure straight level line to Descend_start.
        /// 4. Approaching runway from opposite side while descending: smooth single curved U-turn to Landing_meet.
        /// 5. Landing: straight final approach descent to Opposite_land(touchdown).
        /// </summary>
        public void BuildCleanCircuitPaths()
        {
            Vector3 pMeeting = (pointMeeting != null ? pointMeeting.position : new Vector3(-811f, 2413f, 2304f))
                + new Vector3(0f, circlingAltitudeOffset, 0f);
            Vector3 pStraightStart = (pointStraightStart != null ? pointStraightStart.position : new Vector3(-7955f, 2413f, -1620f))
                + new Vector3(-circlingLateralExpansion, circlingAltitudeOffset, 0f);
            Vector3 pDescendStart = (pointDescendStart != null ? pointDescendStart.position : new Vector3(-7955f, 2413f, -19571f))
                + new Vector3(-circlingLateralExpansion, circlingAltitudeOffset, -circlingLengthExpansion);
            Vector3 pLandingMeet = (pointLandingMeet != null ? pointLandingMeet.position : new Vector3(-785f, 1562f, -30966f))
                + new Vector3(0f, circlingAltitudeOffset * 0.5f, -circlingLengthExpansion);
            Vector3 pOppositeLand = (pointOppositeLand != null ? pointOppositeLand.position : new Vector3(-785f, 164f, -14920f))
                + new Vector3(0f, circleOppositeLandYOffset, 0f);

            lastMeetingPos = pointMeeting != null ? pointMeeting.position : pMeeting;
            lastStraightStartPos = pointStraightStart != null ? pointStraightStart.position : pStraightStart;
            lastDescendStartPos = pointDescendStart != null ? pointDescendStart.position : pDescendStart;
            lastLandingMeetPos = pointLandingMeet != null ? pointLandingMeet.position : pLandingMeet;
            lastOppositeLandPos = pointOppositeLand != null ? pointOppositeLand.position : pOppositeLand;
            if (pointFlyAway != null) lastFlyAwayPos = pointFlyAway.position;
            lastCirclingAltOffset = circlingAltitudeOffset;
            lastCirclingLatExp = circlingLateralExpansion;
            lastCirclingLenExp = circlingLengthExpansion;
            lastCircleOppositeLandYOffset = circleOppositeLandYOffset;
            lastLostVisualClimbGain = lostVisualClimbGain;
            lastLostVisualExitOffsetZ = lostVisualMissedExitOffsetZ;

            List<Vector3> rawPositions = new List<Vector3>();

            // Establish consistent realistic circling downwind & final geometry:
            float downwindX = pStraightStart.x;
            float downwindY = pStraightStart.y;
            float turnR = Mathf.Max(1500f, Mathf.Abs(pLandingMeet.x - downwindX) * 0.5f);

            // Break-off leg: smooth 45°/60° transition from runway centerline to parallel downwind
            float breakOffAdvanceZ = Mathf.Max(5500f, Mathf.Abs(pMeeting.x - downwindX) * 0.85f);
            float effectiveStraightStartZ = Mathf.Min(pStraightStart.z, pMeeting.z - breakOffAdvanceZ);

            // Base turn semicircle center Z sits right at pLandingMeet.z so 180° arc exits cleanly onto final (+Z)
            float baseCenterZ = Mathf.Min(pDescendStart.z - 2500f, pLandingMeet.z);
            float baseEndY = pLandingMeet.y;

            // --- SEGMENT 1: Inbound straight-in to Meeting_point (constant level MDA/H) ---
            Vector3 inboundStart = new Vector3(pMeeting.x, downwindY, pMeeting.z + 5000f);
            int inboundSteps = 20;
            for (int i = 0; i < inboundSteps; i++)
            {
                float t = i / (float)inboundSteps;
                rawPositions.Add(Vector3.Lerp(inboundStart, new Vector3(pMeeting.x, downwindY, pMeeting.z), t));
            }

            // --- SEGMENT 2: Realistic Break-Off to Parallel Downwind (Constant Altitude) ---
            // Smooth S-free diagonal transition from heading -Z at Meeting_point to heading -Z at downwindX
            Vector3 pBreakStart = new Vector3(pMeeting.x, downwindY, pMeeting.z);
            Vector3 pDownwindEntry = new Vector3(downwindX, downwindY, effectiveStraightStartZ);
            float breakLeadZ = breakOffAdvanceZ * 0.45f;
            Vector3 b1 = pBreakStart + new Vector3(0f, 0f, -breakLeadZ);
            Vector3 b2 = pDownwindEntry + new Vector3(0f, 0f, breakLeadZ);

            int turn1Steps = 45;
            for (int i = 0; i < turn1Steps; i++)
            {
                float t = i / (float)turn1Steps;
                rawPositions.Add(EvaluateCubicBezier(pBreakStart, b1, b2, pDownwindEntry, t));
            }

            // --- SEGMENT 3: Straight & Level Downwind Leg (Parallel to Runway at MDA/H) ---
            Vector3 pDownwindEnd = new Vector3(downwindX, downwindY, baseCenterZ);
            int downwindSteps = 55;
            for (int i = 0; i < downwindSteps; i++)
            {
                float t = i / (float)downwindSteps;
                rawPositions.Add(Vector3.Lerp(pDownwindEntry, pDownwindEnd, t));
            }

            // --- SEGMENT 4: Constant-Radius 180° Semicircular Base Turn (Downwind -> Final Approach) ---
            // Smooth 180° left turn centered at (baseCenterX, baseCenterZ) exiting directly onto (pLandingMeet.x, baseCenterZ) heading +Z
            float baseCenterX = (downwindX + pLandingMeet.x) * 0.5f;
            float finalHorizDist = Mathf.Max(1f, Vector3.Distance(
                new Vector3(pLandingMeet.x, 0f, baseCenterZ),
                new Vector3(pOppositeLand.x, 0f, pOppositeLand.z)));
            float finalSlopePerMeter = (baseEndY - pOppositeLand.y) / finalHorizDist;
            float baseArcLength = Mathf.PI * turnR;
            // Match Segment 5 descent slope at t=1 so there is zero sudden drop after finishing the turn
            float endTangentY = -Mathf.Clamp(finalSlopePerMeter * baseArcLength, 0f, Mathf.Max(0f, (downwindY - baseEndY) * 1.8f));

            int baseTurnSteps = 56;
            for (int i = 0; i < baseTurnSteps; i++)
            {
                float t = i / (float)baseTurnSteps;
                float t2 = t * t;
                float t3 = t2 * t;
                float ang = (180f + 180f * t) * Mathf.Deg2Rad; // 180° (-X, heading -Z) -> 270° (-Z, heading +X) -> 360° (+X, heading +Z)
                float x = baseCenterX + turnR * Mathf.Cos(ang);
                float z = baseCenterZ + turnR * Mathf.Sin(ang);
                float hermiteY = ((2f * t3 - 3f * t2 + 1f) * downwindY)
                               + ((-2f * t3 + 3f * t2) * baseEndY)
                               + ((t3 - t2) * endTangentY);
                float y = Mathf.Clamp(hermiteY, Mathf.Min(downwindY, baseEndY), Mathf.Max(downwindY, baseEndY));
                rawPositions.Add(new Vector3(x, y, z));
            }

            // --- SEGMENT 5: Straight Final Approach Descent (baseCenterZ -> Opposite_land touchdown) ---
            Vector3 pFinalStart = new Vector3(pLandingMeet.x, baseEndY, baseCenterZ);
            int finalSteps = 50;
            for (int i = 0; i < finalSteps; i++)
            {
                float t = i / (float)finalSteps;
                rawPositions.Add(Vector3.Lerp(pFinalStart, pOppositeLand, t));
            }

            // --- SEGMENT 6: Runway Touchdown & Rollout ---
            Vector3 rolloutEnd = new Vector3(pOppositeLand.x, pOppositeLand.y, pOppositeLand.z + 3500f);
            int rolloutSteps = 15;
            for (int i = 0; i <= rolloutSteps; i++)
            {
                float t = i / (float)rolloutSteps;
                rawPositions.Add(Vector3.Lerp(pOppositeLand, rolloutEnd, t));
            }

            // Build parameterized Mode 2 samples with forward tangents and cumulative arc length
            mode2Samples = BuildParameterizedSamples(rawPositions);

            if (mode2Samples != null && mode2Samples.Count > 0)
            {
                int straightStartIdx = Mathf.Clamp(inboundSteps + turn1Steps - 1, 0, mode2Samples.Count - 1);
                int landingMeetIdx = Mathf.Clamp(inboundSteps + turn1Steps + downwindSteps + baseTurnSteps - 1, 0, mode2Samples.Count - 1);
                int touchdownIdx = Mathf.Clamp(inboundSteps + turn1Steps + downwindSteps + baseTurnSteps + finalSteps, 0, mode2Samples.Count - 1);
                distToStraightStart = mode2Samples[straightStartIdx].cumulativeDistance;
                distToLandingMeet = mode2Samples[landingMeetIdx].cumulativeDistance;
                distToOppositeLandTouchdown = mode2Samples[touchdownIdx].cumulativeDistance;
            }

            // --- MODE 3: Lost Visual at Downwind Wheel Area -> Realistic Climbing Left Turn Missed Approach ---
            // Flies Inbound, Break-Off, and Downwind straight & level until the Wheel of Brisbane downwind area,
            // then initiates a steady wings-level TOGA pitch-up followed by a clean constant-radius 180° climbing left turn onto +Z missed approach.
            List<Vector3> m3Raw = new List<Vector3>();

            // 1. Copy Inbound & Break-Off
            int preDownwindSteps = inboundSteps + turn1Steps;
            for (int i = 0; i < preDownwindSteps; i++)
            {
                m3Raw.Add(rawPositions[i]);
            }

            // 2. Straight & level downwind leg up to Wheel trigger point
            float wheelTargetZ = Mathf.Clamp(brisbaneTriggerPos.z, pDownwindEnd.z + 4000f, pDownwindEntry.z - 3500f);
            int wheelDownwindSteps = 24;
            for (int i = 0; i <= wheelDownwindSteps; i++)
            {
                float frac = i / (float)wheelDownwindSteps;
                m3Raw.Add(Vector3.Lerp(pDownwindEntry, new Vector3(downwindX, downwindY, wheelTargetZ), frac));
            }

            int wheelSampleIndex = m3Raw.Count - 1;
            Vector3 wheelDownwindPos = m3Raw[wheelSampleIndex];

            // 3a. Wings-level TOGA pitch-up transition straight along -Z (1,800m, smoothly reaching +5.5° climb pitch)
            float climbGrad = 0.095f; // ~5.4° realistic airliner missed approach climb gradient
            Vector3 togaPullUpEnd = new Vector3(downwindX, downwindY + 120f, wheelTargetZ - 1800f);
            int pullUpSteps = 14;
            for (int i = 1; i <= pullUpSteps; i++)
            {
                float t = i / (float)pullUpSteps;
                float y = downwindY + 120f * (t * t); // smooth C1 tangent from 0° level into steady climb
                m3Raw.Add(new Vector3(downwindX, y, Mathf.Lerp(wheelTargetZ, togaPullUpEnd.z, t)));
            }

            // 3b. Clean constant-radius 180° climbing LEFT turn onto Runway Missed Approach track (pMeeting.x, heading +Z)
            float mTurnCenterX = (downwindX + pMeeting.x) * 0.5f;
            float mTurnRadius = Mathf.Abs(pMeeting.x - downwindX) * 0.5f;
            float mTurnCenterZ = togaPullUpEnd.z;
            float mArcLength = Mathf.PI * mTurnRadius;
            float mArcEndY = togaPullUpEnd.y + mArcLength * climbGrad;

            int missedArcSteps = 56;
            for (int i = 1; i <= missedArcSteps; i++)
            {
                float t = i / (float)missedArcSteps;
                float ang = (180f + 180f * t) * Mathf.Deg2Rad;
                float x = mTurnCenterX + mTurnRadius * Mathf.Cos(ang);
                float z = mTurnCenterZ + mTurnRadius * Mathf.Sin(ang);
                float y = Mathf.Lerp(togaPullUpEnd.y, mArcEndY, t); // steady constant climb rate throughout turn!
                m3Raw.Add(new Vector3(x, y, z));
            }

            // 3c. Straight climb-out along missed approach track (+Z) at same constant climb gradient
            Vector3 missedAlignPos = new Vector3(pMeeting.x, mArcEndY, mTurnCenterZ);
            float climbOutDist = Mathf.Max(8000f, (pMeeting.z + lostVisualMissedExitOffsetZ) - mTurnCenterZ);
            Vector3 missedExitPos = new Vector3(pMeeting.x, mArcEndY + climbOutDist * climbGrad, mTurnCenterZ + climbOutDist);
            int climbExitSteps = 32;
            for (int i = 1; i <= climbExitSteps; i++)
            {
                float t = i / (float)climbExitSteps;
                m3Raw.Add(Vector3.Lerp(missedAlignPos, missedExitPos, t));
            }

            mode3Samples = BuildParameterizedSamples(m3Raw);

            if (mode3Samples != null && mode3Samples.Count > 0 && wheelSampleIndex < mode3Samples.Count)
            {
                distToWheelGoAround = mode3Samples[wheelSampleIndex].cumulativeDistance;
                distToMidLandGA = distToWheelGoAround;
            }

            // Update Line Renderers
            if (circlingLine != null)
            {
                circlingLine.positionCount = mode2Samples.Count;
                for (int i = 0; i < mode2Samples.Count; i++)
                {
                    circlingLine.SetPosition(i, mode2Samples[i].position);
                }
            }

            if (missedApproachLine != null)
            {
                missedApproachLine.positionCount = mode3Samples.Count;
                for (int i = 0; i < mode3Samples.Count; i++)
                {
                    missedApproachLine.SetPosition(i, mode3Samples[i].position);
                }
            }
        }

        private List<PathSample> BuildParameterizedSamples(List<Vector3> pts)
        {
            List<PathSample> samples = new List<PathSample>();
            if (pts == null || pts.Count < 2) return samples;

            float dist = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                if (i > 0)
                {
                    dist += Vector3.Distance(pts[i - 1], pts[i]);
                }

                Vector3 fwd;
                if (i < pts.Count - 1)
                {
                    fwd = (pts[i + 1] - pts[i]).normalized;
                }
                else
                {
                    fwd = (pts[i] - pts[i - 1]).normalized;
                }

                if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;

                samples.Add(new PathSample
                {
                    position = pts[i],
                    forward = fwd,
                    cumulativeDistance = dist
                });
            }
            return samples;
        }

        private Vector3 EvaluateCubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = Mathf.Clamp01(t);
            float omt = 1f - u;
            return (omt * omt * omt) * p0 +
                   (3f * omt * omt * u) * p1 +
                   (3f * omt * u * u) * p2 +
                   (u * u * u) * p3;
        }

        private Vector3 EvaluateCatmullRom4(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = Mathf.Clamp01(t);
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * u +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * (u * u) +
                (-p0 + 3f * p1 - 3f * p2 + p3) * (u * u * u)
            );
        }

        private bool HasAnyUserPointMoved()
        {
            if (pointMeeting != null && (pointMeeting.position - lastMeetingPos).sqrMagnitude > 0.1f) return true;
            if (pointStraightStart != null && (pointStraightStart.position - lastStraightStartPos).sqrMagnitude > 0.1f) return true;
            if (pointDescendStart != null && (pointDescendStart.position - lastDescendStartPos).sqrMagnitude > 0.1f) return true;
            if (pointLandingMeet != null && (pointLandingMeet.position - lastLandingMeetPos).sqrMagnitude > 0.1f) return true;
            if (pointOppositeLand != null && (pointOppositeLand.position - lastOppositeLandPos).sqrMagnitude > 0.1f) return true;
            if (pointFlyAway != null && (pointFlyAway.position - lastFlyAwayPos).sqrMagnitude > 0.1f) return true;
            if (Mathf.Abs(circlingAltitudeOffset - lastCirclingAltOffset) > 0.1f) return true;
            if (Mathf.Abs(circlingLateralExpansion - lastCirclingLatExp) > 0.1f) return true;
            if (Mathf.Abs(circlingLengthExpansion - lastCirclingLenExp) > 0.1f) return true;
            if (Mathf.Abs(circleOppositeLandYOffset - lastCircleOppositeLandYOffset) > 0.1f) return true;
            if (Mathf.Abs(lostVisualClimbGain - lastLostVisualClimbGain) > 0.1f) return true;
            if (Mathf.Abs(lostVisualMissedExitOffsetZ - lastLostVisualExitOffsetZ) > 0.1f) return true;
            return false;
        }

        #endregion

        public void ActivateSlide07()
        {
            isSlide07Active = true;
            FindSceneReferences();
            EnsureSlide07AircraftExists();
            IsolateOtherSlideAircraft();

            if (aircraftSlide07 != null)
            {
                aircraftSlide07.SetActive(true);
            }

            currentDirectDistance = directStartDistance;
            currentDistanceAlongPath = 0f;

            BuildCleanCircuitPaths();
            BuildVisualDioramaElements();
            if (!show3DTexts)
            {
                Remove3DTexts();
            }
            activeMode = defaultEntryMode;
            SetFlightMode(activeMode);
            UpdateAvionicsHUD();

            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.SetCameraView(ATPLCameraView.SideProfile, immediate: true);
            }

            var wsCheck = GameObject.Find("Slide07_world_space_images") ?? GameObject.Find("Slide07_World_Space_Images");
            if (wsCheck != null) wsCheck.SetActive(true);

            UpdateScreenSpaceImages();
        }

        public void DeactivateSlide07()
        {
            isSlide07Active = false;
            if (rainOverlay != null) rainOverlay.Clear();

            if (aircraftSlide07 != null)
            {
                aircraftSlide07.SetActive(false);
            }

            if (slide07Root != null)
            {
                slide07Root.SetActive(false);
            }

            if (screenSpaceImagesRoot != null)
            {
                screenSpaceImagesRoot.SetActive(false);
            }

            var wsCheck = GameObject.Find("Slide07_world_space_images") ?? GameObject.Find("Slide07_World_Space_Images");
            if (wsCheck != null) wsCheck.SetActive(false);

            // Restore base aircraft for Slide 01 and Slide 02
            if (slide01And02Aircraft != null)
            {
                slide01And02Aircraft.SetActive(true);
            }

            // Restore normal cockpit far clip plane and clear fog/rain when deactivating Slide 07
            isLostVisualCameraLocked = false;
            SetAircraftNoFogVisibility(false);
            RestoreSkyboxFog();
            RenderSettings.fog = false;
            ApplyProWeatherStorm(false);
            SetCockpitCameraFarClip(10000f);
        }

        private void OnDestroy()
        {
            RestoreSkyboxFog();
            SetAircraftNoFogVisibility(false);
            foreach (var mats in noFogAircraftMaterials.Values)
            {
                if (mats == null) continue;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null) Destroy(mats[i]);
                }
            }
            noFogAircraftMaterials.Clear();
            originalAircraftMaterials.Clear();
        }

        public void FindScreenSpaceImages()
        {
            if (screenSpaceImagesRoot == null)
            {
                screenSpaceImagesRoot = GameObject.Find("Slide07_images") ?? GameObject.Find("Slide07_Images");
                if (screenSpaceImagesRoot == null)
                {
                    var all = Resources.FindObjectsOfTypeAll<GameObject>();
                    foreach (var go in all)
                    {
                        if (go.scene.isLoaded && (go.name == "Slide07_images" || go.name == "Slide07_Images"))
                        {
                            screenSpaceImagesRoot = go;
                            break;
                        }
                    }
                }
            }

            if (screenSpaceImagesRoot != null)
            {
                Transform tDirect = screenSpaceImagesRoot.transform.Find("Direct_VOR");
                Transform tCircle = screenSpaceImagesRoot.transform.Find("Circling_South");
                Transform tLost = screenSpaceImagesRoot.transform.Find("Lost_Visual");

                if (tDirect != null) imgDirectVor = tDirect.gameObject;
                if (tCircle != null) imgCirclingSouth = tCircle.gameObject;
                if (tLost != null) imgLostVisual = tLost.gameObject;
            }
        }

        public void UpdateScreenSpaceImages()
        {
            if (screenSpaceImagesRoot == null || imgDirectVor == null || imgCirclingSouth == null || imgLostVisual == null)
            {
                FindScreenSpaceImages();
            }

            if (screenSpaceImagesRoot != null)
            {
                screenSpaceImagesRoot.SetActive(isSlide07Active);
            }

            if (!isSlide07Active) return;

            if (imgDirectVor != null) imgDirectVor.SetActive(activeMode == Slide07FlightMode.DirectVor09);
            if (imgCirclingSouth != null) imgCirclingSouth.SetActive(activeMode == Slide07FlightMode.CircleSouth27);
            if (imgLostVisual != null) imgLostVisual.SetActive(activeMode == Slide07FlightMode.LostVisualGoAround);
        }

        private void IsolateOtherSlideAircraft()
        {
            if (slide01And02Aircraft != null) slide01And02Aircraft.SetActive(false);
            if (slide03Aircraft != null) slide03Aircraft.SetActive(false);
            if (slide04Aircraft != null) slide04Aircraft.SetActive(false);
            if (slide05Aircraft != null) slide05Aircraft.SetActive(false);
            if (slide06Aircraft != null) slide06Aircraft.SetActive(false);
        }

        public void SetFlightMode(Slide07FlightMode mode)
        {
            activeMode = mode;
            currentDirectDistance = directStartDistance;
            currentDistanceAlongPath = 0f;
            currentFlightForward = Vector3.back;
            smoothedSideFollowForward = Vector3.back;
            isLostVisualCameraLocked = false;
            ApplyProWeatherStorm(false);
            if (rainOverlay != null) rainOverlay.Clear();

            // Slide 07: Set Cockpit_POV_Camera far clip to 100000 for Lost Visual Contact (Go-Around), otherwise 10000
            if (activeMode == Slide07FlightMode.LostVisualGoAround)
            {
                SetCockpitCameraFarClip(100000f);
            }
            else
            {
                SetCockpitCameraFarClip(10000f);
            }

            ApplyModeFog();
            UpdateHeavyRain();
            UpdateAircraftFogExemption();
            UpdatePathVisibility();
            UpdateLabels();
            UpdateAvionicsHUD();
            UpdateScreenSpaceImages();
        }

        private void UpdateAircraftFogExemption()
        {
            bool shouldExempt = isSlide07Active &&
                                activeMode == Slide07FlightMode.LostVisualGoAround &&
                                keepAircraftVisibleInFog;
            SetAircraftNoFogVisibility(shouldExempt);
        }

        private void SetAircraftNoFogVisibility(bool enabled)
        {
            if (enabled == isAircraftNoFogActive) return;
            if (aircraftSlide07 == null) return;

            Shader noFogShader = null;
            if (enabled)
            {
                noFogShader = aircraftNoFogShader != null ? aircraftNoFogShader : Shader.Find("ATPL/URP Lit (No Fog)");
#if UNITY_EDITOR
                if (noFogShader == null)
                {
                    noFogShader = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/Project Files/Art/Shaders/ATPL_Lit_NoFog.shader");
                }
#endif
                if (noFogShader == null) return;
                aircraftNoFogShader = noFogShader;
            }

            Renderer[] renderers = aircraftSlide07.GetComponentsInChildren<Renderer>(true);
            for (int rIdx = 0; rIdx < renderers.Length; rIdx++)
            {
                Renderer r = renderers[rIdx];
                if (r == null) continue;

                if (!originalAircraftMaterials.TryGetValue(r, out Material[] origMats))
                {
                    origMats = r.sharedMaterials;
                    originalAircraftMaterials[r] = origMats;
                }

                if (enabled)
                {
                    if (!noFogAircraftMaterials.TryGetValue(r, out Material[] noFogMats) || noFogMats == null || noFogMats.Length != origMats.Length)
                    {
                        noFogMats = new Material[origMats.Length];
                        for (int m = 0; m < origMats.Length; m++)
                        {
                            Material src = origMats[m];
                            if (src == null) continue;
                            Material clone = new Material(src)
                            {
                                name = src.name + "_NoFog",
                                shader = noFogShader
                            };
                            noFogMats[m] = clone;
                        }
                        noFogAircraftMaterials[r] = noFogMats;
                    }
                    r.sharedMaterials = noFogMats;
                }
                else if (origMats != null)
                {
                    r.sharedMaterials = origMats;
                }
            }

            isAircraftNoFogActive = enabled;
        }

        private void SetCockpitCameraFarClip(float farDist)
        {
            var camObj = GameObject.Find("Cockpit_POV_Camera");
            if (camObj != null)
            {
                var cam = camObj.GetComponent<Camera>();
                if (cam != null) cam.farClipPlane = farDist;
            }
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null) camCtrl.UpdateCockpitCameraFarClip();
        }

        private float GetLostVisualWeatherProgress()
        {
            if (activeMode != Slide07FlightMode.LostVisualGoAround || distToWheelGoAround <= 0f)
                return 0f;

            float buildStartDist = distToWheelGoAround * Mathf.Clamp(lostVisualBuildUpStartFraction, 0f, 0.95f);
            float rawT = Mathf.InverseLerp(buildStartDist, distToWheelGoAround, currentDistanceAlongPath);
            return Mathf.SmoothStep(0f, 1f, rawT);
        }

        private void ApplyModeFog()
        {
            var wm = WeatherManager.Instance != null ? WeatherManager.Instance : FindFirstObjectByType<WeatherManager>();
            if (wm != null)
            {
                // WeatherManager / WeatherFogController drives RenderSettings.fog when present
                return;
            }

            float weatherT = GetLostVisualWeatherProgress();
            float fogCurve = weatherT * weatherT * weatherT;
            if (enableLostVisualFog && weatherT > 0.0001f)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = Color.Lerp(new Color(0.65f, 0.72f, 0.82f, 1f), lostVisualFogColor, weatherT);
                RenderSettings.fogDensity = Mathf.Lerp(0f, lostVisualFogDensity, fogCurve);
            }
            else
            {
                RenderSettings.fog = false;
            }
        }

        private void ApplyProWeatherStorm(bool stormActive)
        {
            if (!stormActive)
            {
                wasInLostVisualStorm = true; // Ensure reset branch executes when clearing explicitly
            }
            ApplyProWeatherProgress(stormActive ? 1f : 0f);
        }

        private void ApplyProWeatherProgress(float weatherT)
        {
            float t = Mathf.Clamp01(weatherT);
            float fogCurve = t * t * t; // Imperceptible onset from 0 -> 0.007 without far-horizon pop
            Color currentFogColor = Color.Lerp(new Color(0.65f, 0.72f, 0.82f, 1f), lostVisualFogColor, t);

            var wm = WeatherManager.Instance != null ? WeatherManager.Instance : FindFirstObjectByType<WeatherManager>();

            if (activeMode == Slide07FlightMode.LostVisualGoAround && isSlide07Active)
            {
                if (wm != null)
                {
                    // The particle rain stays off here; lost visual uses its own continuous rain (Slide07RainOverlay)
                    wm.SetRainIntensity(0f);
                    wm.SetBaseRainSpeed(Mathf.Lerp(lostVisualStartRainSpeed, lostVisualMaxRainSpeed, t));
                    wm.SetRainParticleSize(Mathf.Lerp(lostVisualStartRainSize, lostVisualMaxRainSize, t));
                    wm.SetCloudCoverage(Mathf.Lerp(0.2f, lostVisualPeakCloudCoverage, t));
                    wm.SetCloudDensity(Mathf.Lerp(0.25f, lostVisualPeakCloudDensity, t));
                    wm.SetWindStrength(Mathf.Lerp(0.15f, lostVisualPeakWindStrength, t));
                    wm.SetFogColor(currentFogColor);
                    wm.SetFogIntensity((enableLostVisualFog && t > 0.0001f) ? Mathf.Lerp(0f, lostVisualPeakFogIntensity, fogCurve) : 0f);
                }
                if (enableLostVisualFog)
                {
                    ApplySkyboxFog(t, currentFogColor);
                }
                else
                {
                    RestoreSkyboxFog();
                }
                wasInLostVisualStorm = true;
            }
            else if (wasInLostVisualStorm)
            {
                wasInLostVisualStorm = false;
                if (wm != null)
                {
                    wm.SetWeather(WeatherType.Sunny, 0.5f);
                    wm.SetRainIntensity(0f);
                    wm.SetBaseRainSpeed(40f);
                    wm.SetRainParticleSize(0.25f);
                    wm.SetFogIntensity(0f);
                }
                RestoreSkyboxFog();
            }
        }

        private void ApplySkyboxFog(float weatherT, Color currentFogColor)
        {
            if (weatherT <= 0.001f)
            {
                RestoreSkyboxFog();
                return;
            }

            if (!hasCachedSkyboxProps)
            {
                savedOriginalSkybox = RenderSettings.skybox;
                if (savedOriginalSkybox != null)
                {
                    runtimeFogSkyboxMat = new Material(savedOriginalSkybox)
                    {
                        name = savedOriginalSkybox.name + "_Slide07FogRuntime"
                    };
                    if (runtimeFogSkyboxMat.HasProperty("_Tint")) origSkyboxTint = runtimeFogSkyboxMat.GetColor("_Tint");
                    if (runtimeFogSkyboxMat.HasProperty("_Exposure")) origSkyboxExposure = runtimeFogSkyboxMat.GetFloat("_Exposure");
                    if (runtimeFogSkyboxMat.HasProperty("_SkyTint")) origSkyboxSkyTint = runtimeFogSkyboxMat.GetColor("_SkyTint");
                    if (runtimeFogSkyboxMat.HasProperty("_GroundColor")) origSkyboxGroundColor = runtimeFogSkyboxMat.GetColor("_GroundColor");
                    if (runtimeFogSkyboxMat.HasProperty("_AtmosphereThickness")) origSkyboxAtmosphere = runtimeFogSkyboxMat.GetFloat("_AtmosphereThickness");
                    RenderSettings.skybox = runtimeFogSkyboxMat;
                }
                hasCachedSkyboxProps = true;
            }

            // Suppress ATC tower beacon beams while Lost Visual fog is active
            CloudWatch.AirportAnimator.SuppressBeams = true;

            float skyBlend = Mathf.Clamp01(weatherT * 12f);
            if (runtimeFogSkyboxMat != null)
            {
                if (runtimeFogSkyboxMat.HasProperty("_Tint"))
                {
                    Color targetTint = new Color(currentFogColor.r * 0.5f, currentFogColor.g * 0.5f, currentFogColor.b * 0.5f, 1f);
                    runtimeFogSkyboxMat.SetColor("_Tint", Color.Lerp(origSkyboxTint, targetTint, skyBlend));
                }
                if (runtimeFogSkyboxMat.HasProperty("_Exposure"))
                {
                    runtimeFogSkyboxMat.SetFloat("_Exposure", Mathf.Lerp(origSkyboxExposure, Mathf.Max(0.45f, origSkyboxExposure * 0.7f), skyBlend));
                }
                if (runtimeFogSkyboxMat.HasProperty("_SkyTint"))
                {
                    runtimeFogSkyboxMat.SetColor("_SkyTint", Color.Lerp(origSkyboxSkyTint, currentFogColor, skyBlend));
                }
                if (runtimeFogSkyboxMat.HasProperty("_GroundColor"))
                {
                    runtimeFogSkyboxMat.SetColor("_GroundColor", Color.Lerp(origSkyboxGroundColor, currentFogColor, skyBlend));
                }
                if (runtimeFogSkyboxMat.HasProperty("_AtmosphereThickness"))
                {
                    runtimeFogSkyboxMat.SetFloat("_AtmosphereThickness", Mathf.Lerp(origSkyboxAtmosphere, 2.5f, skyBlend));
                }
            }

            // Switch to solid fog background right as the distant horizon disappears into scene fog
            float fogOpacityAtHorizon = RenderSettings.fog
                ? 1f - Mathf.Exp(-Mathf.Pow(Mathf.Max(0f, RenderSettings.fogDensity) * 18000f, 2f))
                : 0f;
            bool useSolidFogBg = weatherT >= skyboxSolidFogThreshold || fogOpacityAtHorizon >= 0.65f;
            var cams = Camera.allCameras;
            for (int i = 0; i < cams.Length; i++)
            {
                Camera cam = cams[i];
                if (cam == null) continue;

                if (!savedCameraClearFlags.ContainsKey(cam))
                {
                    savedCameraClearFlags[cam] = cam.clearFlags;
                    savedCameraBgColors[cam] = cam.backgroundColor;
                }

                cam.backgroundColor = currentFogColor;
                cam.clearFlags = useSolidFogBg ? CameraClearFlags.SolidColor : savedCameraClearFlags[cam];
            }
        }

        private void RestoreSkyboxFog()
        {
            CloudWatch.AirportAnimator.SuppressBeams = false;

            if (hasCachedSkyboxProps)
            {
                if (savedOriginalSkybox != null)
                {
                    RenderSettings.skybox = savedOriginalSkybox;
                }
                if (runtimeFogSkyboxMat != null)
                {
                    Destroy(runtimeFogSkyboxMat);
                    runtimeFogSkyboxMat = null;
                }
                savedOriginalSkybox = null;
                hasCachedSkyboxProps = false;
            }

            if (savedCameraClearFlags.Count > 0)
            {
                foreach (var kvp in savedCameraClearFlags)
                {
                    if (kvp.Key != null) kvp.Key.clearFlags = kvp.Value;
                }
                savedCameraClearFlags.Clear();
            }

            if (savedCameraBgColors.Count > 0)
            {
                foreach (var kvp in savedCameraBgColors)
                {
                    if (kvp.Key != null) kvp.Key.backgroundColor = kvp.Value;
                }
                savedCameraBgColors.Clear();
            }
        }

        private void UpdateHeavyRain()
        {
            ApplyProWeatherProgress(GetLostVisualWeatherProgress());
        }

        private void UpdateRainOverlay()
        {
            if (rainOverlay == null)
            {
                var rainObject = new GameObject("Slide07_RainOverlay");
                rainObject.transform.SetParent(transform, false);
                rainOverlay = rainObject.AddComponent<Slide07RainOverlay>();
            }
            // builds up with the fog and stays heavy through the go-around
            rainOverlay.Show(GetLostVisualWeatherProgress() * lostVisualPeakRainIntensity);
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        private void Update()
        {
            if (!isSlide07Active) return;

            // Live Inspector fog & rain updates for Mode 3 (Lost Visual Go-Around)
            UpdateAircraftFogExemption();
            if (activeMode == Slide07FlightMode.LostVisualGoAround)
            {
                ApplyModeFog();
                UpdateHeavyRain();
                UpdateRainOverlay();
            }

            // Live User Points tracking (rebuilds clean path if user moves points in Scene view)
            if (HasAnyUserPointMoved())
            {
                BuildCleanCircuitPaths();
                UpdateLabels();
            }

            // Live Inspector scaling
            if (aircraftSlide07 != null)
            {
                Vector3 targetScale = (aircraftScaleMultiplier > 0.01f)
                    ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                    : aircraftScale;
                if (aircraftSlide07.transform.localScale != targetScale)
                {
                    aircraftSlide07.transform.localScale = targetScale;
                }
            }

            // Live Line Width updating from Inspector
            if (directVorLine != null && directVorLine.startWidth != pathLineWidth)
            {
                directVorLine.startWidth = pathLineWidth;
                directVorLine.endWidth = pathLineWidth;
            }
            if (circlingLine != null && circlingLine.startWidth != pathLineWidth)
            {
                circlingLine.startWidth = pathLineWidth;
                circlingLine.endWidth = pathLineWidth;
            }
            if (missedApproachLine != null && missedApproachLine.startWidth != pathLineWidth)
            {
                missedApproachLine.startWidth = pathLineWidth;
                missedApproachLine.endWidth = pathLineWidth;
            }

            if (!isPaused && aircraftSlide07 != null)
            {
                switch (activeMode)
                {
                    case Slide07FlightMode.DirectVor09:
                        UpdateDirectVorKinematics();
                        break;
                    case Slide07FlightMode.CircleSouth27:
                        UpdateParameterizedFlightKinematics(mode2Samples);
                        break;
                    case Slide07FlightMode.LostVisualGoAround:
                        UpdateParameterizedFlightKinematics(mode3Samples);
                        break;
                }
            }

            Vector3 flatFwd = new Vector3(currentFlightForward.x, 0f, currentFlightForward.z);
            if (flatFwd.sqrMagnitude > 0.001f)
            {
                flatFwd.Normalize();
                smoothedSideFollowForward = Vector3.Slerp(smoothedSideFollowForward, flatFwd, Time.deltaTime * Mathf.Max(0.5f, sideFollowSmoothSpeed));
                if (smoothedSideFollowForward.sqrMagnitude > 0.001f) smoothedSideFollowForward.Normalize();
            }
        }

        private void LateUpdate()
        {
            if (!isSlide07Active) return;
            BillboardAllLabels();
        }

        #region Kinematics & Movement

        /// <summary>
        /// Mode 1: Direct VOR RWY 09 (Matches exact linear descent mechanics and aircraft speed of Slide 01).
        /// </summary>
        private void UpdateDirectVorKinematics()
        {
            float dt = Time.deltaTime;
            // Dedicated physical aircraft speed for Direct VOR (slower than circling speed)
            float speed = directVorFlightSpeed * flightSpeedMultiplier;
            currentDirectDistance -= speed * dt;

            // Continuous loop: rolls out past touchdown, then loops back
            if (currentDirectDistance < -(1500f + Mathf.Max(0f, extraRolloutAfterNoseDown)))
            {
                currentDirectDistance = directStartDistance;
            }

            float settleY = aircraftSlide07 != null
                ? ATPL_LandingKinematics.GetRolloutSettleForScale(aircraftSlide07.transform.localScale.x)
                : 0f;
            ATPL_LandingKinematics.EvaluateUnifiedLanding(
                currentDirectDistance, glidepathAngle, out float heightAboveTouchdown, out float unityEulerPitchX, settleY);

            float planeZ = touchdownWorldPos.z + currentDirectDistance;
            float planeY = touchdownWorldPos.y + heightAboveTouchdown;

            Vector3 pos = new Vector3(touchdownWorldPos.x, planeY, planeZ);

            aircraftSlide07.transform.position = pos;

            Quaternion trackRot = Quaternion.Euler(unityEulerPitchX, 180f, 0f);
            currentFlightRot = trackRot;
            currentFlightForward = Vector3.back;
            Quaternion baseMeshFix = Quaternion.Euler(aircraftEulerOffset);
            aircraftSlide07.transform.rotation = trackRot * baseMeshFix;

            ATPL_LandingKinematics.TriggerTouchdownDustIfCrossed(
                ref prevDustDistance, currentDirectDistance, touchdownWorldPos, Vector3.back, aircraftSlide07.transform.localScale.x);
        }

        /// <summary>
        /// Moves the aircraft at a constant, uniform physical speed along the clean circuit path.
        /// Evaluates true yaw, pitch, and smooth banking roll into turns.
        /// </summary>
        private void UpdateParameterizedFlightKinematics(List<PathSample> samples)
        {
            if (samples == null || samples.Count < 2) return;

            float totalDist = samples[samples.Count - 1].cumulativeDistance;
            if (totalDist < 1f) return;

            totalPathDistance = totalDist;

            // Advance distance smoothly at realistic airliner circling speed (decelerates cleanly on rollout)
            float dt = Time.deltaTime;
            float speed = flightSpeedWorldUnits * flightSpeedMultiplier * Mathf.Max(0.2f, circlingSpeedScale);
            if (activeMode == Slide07FlightMode.CircleSouth27 && distToOppositeLandTouchdown > 0f && currentDistanceAlongPath > distToOppositeLandTouchdown)
            {
                float rolloutSpan = Mathf.Max(1f, totalDist - distToOppositeLandTouchdown);
                float decelT = Mathf.Clamp01((currentDistanceAlongPath - distToOppositeLandTouchdown) / rolloutSpan);
                speed *= Mathf.Lerp(1.0f, 0.42f, decelT);
            }
            currentDistanceAlongPath += speed * dt;
            if (currentDistanceAlongPath >= totalDist)
            {
                currentDistanceAlongPath -= totalDist;
                isLostVisualCameraLocked = false;
                // Restart already facing the inbound track, so the aircraft and camera do not swing round
                currentFlightRot = Quaternion.identity;
                currentRollAngle = 0f;
                currentFlightForward = Vector3.back;
                smoothedSideFollowForward = Vector3.back;
            }

            // Interpolate position and forward tangent along sampled path
            InterpolateSampledPath(samples, currentDistanceAlongPath, out Vector3 pos, out Vector3 forward, out float turnRate);
            if (forward.sqrMagnitude > 0.001f) currentFlightForward = forward.normalized;

            // Lock the side camera at the moment Mode 3 enters the climbing missed approach
            if (activeMode == Slide07FlightMode.LostVisualGoAround &&
                distToWheelGoAround > 0f &&
                currentDistanceAlongPath >= distToWheelGoAround &&
                !isLostVisualCameraLocked)
            {
                lockedLostVisualCamPos = ComputeSideFollowPosition();
                lockedLostVisualCamEuler = ComputeSideFollowEuler(lockedLostVisualCamPos);
                isLostVisualCameraLocked = true;
            }

            // Smooth lookahead bank calculation (avoids single-segment roller-coaster spikes)
            InterpolateSampledPath(samples, Mathf.Min(totalDist, currentDistanceAlongPath + 360f), out _, out Vector3 aheadFwd, out _);
            float horizSpeed = Mathf.Sqrt(forward.x * forward.x + forward.z * forward.z);
            float pitch = -Mathf.Atan2(forward.y, Mathf.Max(0.001f, horizSpeed)) * Mathf.Rad2Deg;
            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            float aheadYaw = Mathf.Atan2(aheadFwd.x, aheadFwd.z) * Mathf.Rad2Deg;
            float yawDelta = Mathf.DeltaAngle(yaw, aheadYaw);

            // Gentle airliner circling bank (max 16°, slow roll-in/out)
            float targetRoll = Mathf.Clamp(-yawDelta * 0.7f, -16f, 16f);

            // Apply realistic flare, rear-wheel rollout hold, and slow derotation when landing in Mode 2
            if (activeMode == Slide07FlightMode.CircleSouth27 && distToOppositeLandTouchdown > 0f)
            {
                float distToTd = distToOppositeLandTouchdown - currentDistanceAlongPath;
                if (distToTd <= ATPL_LandingKinematics.DefaultNoseUpTrimStartDistance)
                {
                    ATPL_LandingKinematics.EvaluatePitchAndLift(
                        distToTd, 3.0f, out float pivotLift, out float unityEulerPitchX);
                    pos.y += pivotLift;
                    pitch = unityEulerPitchX;
                    targetRoll = 0f;
                }
                else if (distToTd <= 8000f && forward.y < -0.005f)
                {
                    // Smoothly blend into +2.5 deg A320 nose-up over 8,000 m -> 5,500 m
                    float distBlend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((8000f - distToTd) / 2500f));
                    float slopePitch = -Mathf.Atan2(forward.y, Mathf.Max(0.001f, horizSpeed)) * Mathf.Rad2Deg;
                    pitch = Mathf.Lerp(slopePitch, -ATPL_LandingKinematics.DefaultNoseUpTrimDeg, distBlend);
                }
            }

            aircraftSlide07.transform.position = pos;
            currentRollAngle = Mathf.MoveTowards(currentRollAngle, targetRoll, dt * 10f);

            Quaternion targetFlightRot = Quaternion.Euler(pitch, yaw, currentRollAngle);
            if (currentDistanceAlongPath < 1f || currentFlightRot == Quaternion.identity)
            {
                currentFlightRot = targetFlightRot;
            }
            else
            {
                currentFlightRot = Quaternion.Slerp(currentFlightRot, targetFlightRot, dt * 3.8f);
            }
            Quaternion baseMeshFix = Quaternion.Euler(aircraftEulerOffset);
            aircraftSlide07.transform.rotation = currentFlightRot * baseMeshFix;
        }

        private void InterpolateSampledPath(List<PathSample> samples, float dist, out Vector3 pos, out Vector3 forward, out float turnRate)
        {
            // Binary search or linear scan for the matching segment
            int low = 0;
            int high = samples.Count - 1;

            while (low <= high)
            {
                int mid = (low + high) / 2;
                if (samples[mid].cumulativeDistance < dist)
                {
                    low = mid + 1;
                }
                else
                {
                    high = mid - 1;
                }
            }

            int idx = Mathf.Clamp(low - 1, 0, samples.Count - 2);
            PathSample sA = samples[idx];
            PathSample sB = samples[idx + 1];

            float segLen = sB.cumulativeDistance - sA.cumulativeDistance;
            float t = (segLen > 0.001f) ? (dist - sA.cumulativeDistance) / segLen : 0f;
            t = Mathf.Clamp01(t);

            pos = Vector3.Lerp(sA.position, sB.position, t);
            forward = Vector3.Slerp(sA.forward, sB.forward, t);

            // Compute turn rate (difference in yaw over segment distance)
            float yawA = Mathf.Atan2(sA.forward.x, sA.forward.z) * Mathf.Rad2Deg;
            float yawB = Mathf.Atan2(sB.forward.x, sB.forward.z) * Mathf.Rad2Deg;
            float dYaw = Mathf.DeltaAngle(yawA, yawB);
            turnRate = (segLen > 0.001f) ? (dYaw / segLen) * 350f : 0f;
        }

        #endregion

        #region Visual Diorama Elements (Labels & Lines Only)

        public void Remove3DTexts()
        {
            if (labelProhibitedSector != null) { Destroy(labelProhibitedSector.gameObject); labelProhibitedSector = null; }
            if (labelRwy09 != null) { Destroy(labelRwy09.gameObject); labelRwy09 = null; }
            if (labelRwy27 != null) { Destroy(labelRwy27.gameObject); labelRwy27 = null; }
            if (labelWind != null) { Destroy(labelWind.gameObject); labelWind = null; }
            if (labelActivePath != null) { Destroy(labelActivePath.gameObject); labelActivePath = null; }

            if (slide07Root != null)
            {
                TextMesh[] texts = slide07Root.GetComponentsInChildren<TextMesh>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i] != null && texts[i].gameObject != null)
                    {
                        Destroy(texts[i].gameObject);
                    }
                }
            }
        }

        private void BuildVisualDioramaElements()
        {
            if (slide07Root != null)
            {
                slide07Root.SetActive(true);
                if (!show3DTexts) Remove3DTexts();
                return;
            }

            slide07Root = new GameObject("Slide07_CirclingDioramaRoot");

            if (show3DTexts)
            {
                Vector3 pMeeting = pointMeeting != null ? pointMeeting.position : new Vector3(-811f, 2413f, 2304f);
                Vector3 pOppositeLand = pointOppositeLand != null ? pointOppositeLand.position : new Vector3(-785f, 164f, -14920f);
                Vector3 pStraightStart = pointStraightStart != null ? pointStraightStart.position : new Vector3(-7955f, 2413f, -1620f);
                Vector3 pDescendStart = pointDescendStart != null ? pointDescendStart.position : new Vector3(-7955f, 2413f, -19571f);

                // 1. Prohibited Circling Sector Label (High Terrain Hazard)
                labelProhibitedSector = CreateTextMesh(slide07Root.transform, "Label_ProhibitedSector",
                    "PROHIBITED CIRCLING SECTOR\n<size=20>(High Terrain Ignored in OCH)</size>",
                    new Vector3(4500f, 3200f, -8000f), new Color(1f, 0.25f, 0.25f), 32, 2.2f);

                // 2. RWY 09 Threshold Callout Label (Tailwind Alert)
                labelRwy09 = CreateTextMesh(slide07Root.transform, "Label_Rwy09",
                    "RWY 25R THRESHOLD\n<size=20><color=#FF4444>⚠️ 22 kt Tailwind!</color></size>",
                    touchdownWorldPos + new Vector3(0f, 350f, 400f), new Color(1f, 0.4f, 0.4f), 30, 2.0f);

                // 3. RWY 27 Threshold Callout Label (Landing Runway with Headwind)
                labelRwy27 = CreateTextMesh(slide07Root.transform, "Label_Rwy27",
                    "RWY 07L THRESHOLD\n<size=20><color=#00FF88>✓ 22 kt Headwind — Landing RWY</color></size>",
                    pOppositeLand + new Vector3(0f, 350f, -400f), new Color(0.2f, 1f, 0.6f), 30, 2.0f);

                // 4. Surface Wind Indicator Banner
                labelWind = CreateTextMesh(slide07Root.transform, "Label_SurfaceWind",
                    "SURFACE WIND: 070° / 22 kt\n<size=20><color=#FFD700>(Tailwind on RWY 25R -> Circle to Land RWY 07L!)</color></size>",
                    new Vector3((pMeeting.x + pStraightStart.x) * 0.5f, pStraightStart.y + 1200f, (pMeeting.z + pDescendStart.z) * 0.5f),
                    new Color(1f, 0.85f, 0.2f), 34, 2.4f);

                // 5. Dynamic Active Path Mode Banner
                labelActivePath = CreateTextMesh(slide07Root.transform, "Label_ActivePathMode",
                    "ACTIVE CIRCLING MANOEUVRE",
                    new Vector3((pMeeting.x + pStraightStart.x) * 0.5f, pStraightStart.y + 350f, (pStraightStart.z + pDescendStart.z) * 0.5f),
                    Color.white, 30, 2.0f);
            }
            else
            {
                Remove3DTexts();
            }

            // 6. Build 3D Flight Path Lines
            BuildPathLines();
        }

        private void BuildPathLines()
        {
            // Mode 1 (Direct VOR 09) and Mode 2 (Circle South 27) lines removed per QC request
            directVorLine = null;
            circlingLine = null;

            // Mode 3: Lost Visual Go-Around Spline Line (Violet)
            missedApproachLine = CreateLine(slide07Root.transform, "Line_LostVisualGoAround", new Color(0.62f, 0.22f, 0.95f, 0.95f), pathLineWidth);
            if (mode3Samples != null && mode3Samples.Count > 0)
            {
                missedApproachLine.positionCount = mode3Samples.Count;
                for (int i = 0; i < mode3Samples.Count; i++)
                {
                    missedApproachLine.SetPosition(i, mode3Samples[i].position);
                }
            }
        }

        private void UpdatePathVisibility()
        {
            if (directVorLine != null) directVorLine.gameObject.SetActive(activeMode == Slide07FlightMode.DirectVor09);
            if (circlingLine != null) circlingLine.gameObject.SetActive(activeMode == Slide07FlightMode.CircleSouth27);
            if (missedApproachLine != null) missedApproachLine.gameObject.SetActive(activeMode == Slide07FlightMode.LostVisualGoAround);
        }

        private void UpdateLabels()
        {
            if (!show3DTexts) return;
            if (labelActivePath == null) return;

            Vector3 pMeeting = pointMeeting != null ? pointMeeting.position : new Vector3(-811f, 2413f, 2304f);
            Vector3 pStraightStart = pointStraightStart != null ? pointStraightStart.position : new Vector3(-7955f, 2413f, -1620f);
            Vector3 pDescendStart = pointDescendStart != null ? pointDescendStart.position : new Vector3(-7955f, 2413f, -19571f);
            Vector3 pOppositeLand = pointOppositeLand != null ? pointOppositeLand.position : new Vector3(-785f, 164f, -14920f);

            switch (activeMode)
            {
                case Slide07FlightMode.DirectVor09:
                    labelActivePath.text = "<color=#38BDF8>DIRECT VOR RADIAL TRACK TO RWY 25R VIA DME STEP-DOWN FIXES</color>\n<size=20><color=#FF4444>⚠️ WARNING: 22 kt Tailwind Exceeds Safe Landing Limits!</color></size>";
                    labelActivePath.color = new Color(0.22f, 0.74f, 0.97f);
                    labelActivePath.transform.position = new Vector3(touchdownWorldPos.x, touchdownWorldPos.y + 400f, touchdownWorldPos.z + 2500f);
                    break;

                case Slide07FlightMode.CircleSouth27:
                    labelActivePath.text = "<color=#10B981>CIRCLING AT MDA/H -> STRAIGHT DOWNWIND -> BASE TURN -> FINAL RWY 07L</color>\n<size=20><color=#00FF88>✓ Visual Circuit Protected Right of Field</color></size>";
                    labelActivePath.color = new Color(0.06f, 0.85f, 0.5f);
                    labelActivePath.transform.position = new Vector3((pMeeting.x + pStraightStart.x) * 0.5f, pStraightStart.y + 350f, (pStraightStart.z + pDescendStart.z) * 0.5f);
                    break;

                case Slide07FlightMode.LostVisualGoAround:
                    labelActivePath.text = "<color=#F59E0B>🚨 LOST VISUAL ON DOWNWIND -> TOGA & CLIMBING LEFT TURN!</color>\n<size=20><color=#FFCC00>Climbing Turn Toward the Runway to Missed Approach Altitude</color></size>";
                    labelActivePath.color = new Color(0.96f, 0.62f, 0.1f);
                    labelActivePath.transform.position = new Vector3(pOppositeLand.x + 2500f, pOppositeLand.y + 1400f, pOppositeLand.z + 1000f);
                    break;
            }
        }

        private void BillboardAllLabels()
        {
            if (!show3DTexts) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            Billboard(labelProhibitedSector, cam);
            Billboard(labelRwy09, cam);
            Billboard(labelRwy27, cam);
            Billboard(labelWind, cam);
            Billboard(labelActivePath, cam);
        }

        private void Billboard(TextMesh tm, Camera cam)
        {
            if (tm == null) return;
            Vector3 dir = tm.transform.position - cam.transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                tm.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            }
        }

        private TextMesh CreateTextMesh(Transform parent, string name, string text, Vector3 pos, Color color, int fontSize, float charSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.color = color;
            tm.fontSize = fontSize;
            tm.characterSize = charSize;
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.fontStyle = FontStyle.Bold;
            return tm;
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
            lr.startColor = color;
            lr.endColor = color;
            return lr;
        }

        private Material CreateLineMaterial(Color color)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (s == null) s = Shader.Find("Legacy Shaders/Particles/Alpha Blended Premultiply");
            if (s == null) s = Shader.Find("Unlit/Color");

            Material m = new Material(s);
            m.color = color;
            return m;
        }

        #endregion

        #region Avionics HUD Integration

        private void UpdateAvionicsHUD()
        {
            var hud = FindFirstObjectByType<ATPL_AvionicsHUD>();
            if (hud == null) return;

            if (aircraftSlide07 != null)
            {
                hud.SetActiveAircraft(aircraftSlide07.transform);
            }

            Vector3 pMeeting = pointMeeting != null ? pointMeeting.position : new Vector3(-811f, 2413f, 2304f);
            hud.SetRunwayThreshold(pMeeting);

            switch (activeMode)
            {
                case Slide07FlightMode.DirectVor09:
                    hud.SetDirectNeedles(0f, 0f, false);
                    break;
                case Slide07FlightMode.CircleSouth27:
                    hud.SetDirectNeedles(0f, 0f, false);
                    break;
                case Slide07FlightMode.LostVisualGoAround:
                    hud.SetDirectNeedles(0f, 0f, true);
                    break;
            }
        }

        #endregion

        #region Camera Transform Accessors for ATPL_CameraController

        public Slide07SideViewMode ActiveSideViewMode => sideViewMode;

        public void SetSideViewMode(Slide07SideViewMode mode)
        {
            sideViewMode = mode;
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.SetCameraView(ATPLCameraView.SideProfile);
            }
        }

        public Vector3 GetActiveTopViewPosition()
        {
            return topViewPosition;
        }

        public Vector3 GetActiveTopViewEuler()
        {
            return topViewEuler;
        }

        private Vector3 ComputeSideFollowPosition()
        {
            if (aircraftSlide07 == null) return sideView1Position;

            float zoom = Mathf.Max(1f, sideCamZoomMultiplier);
            Vector3 flatFwd = new Vector3(smoothedSideFollowForward.x, 0f, smoothedSideFollowForward.z);
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.back;
            flatFwd.Normalize();
            Vector3 sideNormal = Vector3.Cross(Vector3.up, flatFwd).normalized;
            return aircraftSlide07.transform.position
                + sideNormal * (circlingSideFollowDistance * zoom)
                + Vector3.up * (circlingSideFollowHeight * zoom)
                - flatFwd * (circlingSideFollowTrailOffset * zoom);
        }

        private Vector3 ComputeSideFollowEuler(Vector3 camPos)
        {
            if (aircraftSlide07 == null) return sideView1Euler;

            Vector3 lookTarget = aircraftSlide07.transform.position + Vector3.up * circlingSideFollowLookHeight;
            Vector3 dir = lookTarget - camPos;
            if (dir.sqrMagnitude > 0.001f)
            {
                return Quaternion.LookRotation(dir.normalized, Vector3.up).eulerAngles;
            }
            return sideView1Euler;
        }

        /// <summary>
        /// Provides 4 distinct side views across the circuit:
        /// Side 1: Till Straight_start (Break-off / departure)
        /// Side 2: Till Landing_meet (Downwind & Base turn)
        /// Side 3: Final Approach descent to Touchdown (Mode 2) / till mid-landing (Mode 3)
        /// Side 4: Fly-Away Go-Around climb over and past runway (Mode 3)
        /// When in AutoByPhase mode, smoothly transitions as aircraft progresses.
        /// </summary>
        public Vector3 GetActiveSideViewPosition()
        {
            // Mode 1: Dedicated straight-in side view matching Slide 01
            if (activeMode == Slide07FlightMode.DirectVor09)
            {
                if (followAircraftInDirectVorSideView && aircraftSlide07 != null)
                {
                    return aircraftSlide07.transform.position + sideViewMode1FollowOffset;
                }
                return sideViewMode1Position;
            }

            if (activeMode == Slide07FlightMode.LostVisualGoAround && isLostVisualCameraLocked)
            {
                return lockedLostVisualCamPos;
            }

            if (followAircraftInCirclingSideView && aircraftSlide07 != null)
            {
                return ComputeSideFollowPosition();
            }

            switch (sideViewMode)
            {
                case Slide07SideViewMode.Side1_BreakOff:
                    return sideView1Position;
                case Slide07SideViewMode.Side2_DownwindBase:
                    return sideView2Position;
                case Slide07SideViewMode.Side3_FinalLanding:
                    return sideView3Position;
                case Slide07SideViewMode.Side4_FlyAway:
                    return sideView4Position;
                case Slide07SideViewMode.AutoByPhase:
                default:
                    if (activeMode == Slide07FlightMode.DirectVor09)
                        return sideView1Position;

                    if (activeMode == Slide07FlightMode.CircleSouth27)
                    {
                        if (currentDistanceAlongPath < distToStraightStart)
                            return sideView1Position;
                        else if (currentDistanceAlongPath < distToLandingMeet)
                            return sideView2Position;
                        else
                            return sideView3Position;
                    }

                    if (activeMode == Slide07FlightMode.LostVisualGoAround)
                    {
                        if (currentDistanceAlongPath < distToStraightStart)
                            return sideView1Position;
                        else if (currentDistanceAlongPath < distToLandingMeet)
                            return sideView2Position;
                        else if (currentDistanceAlongPath < distToMidLandGA)
                            return sideView3Position;
                        else
                            return sideView4Position;
                    }
                    return sideView1Position;
            }
        }

        public Vector3 GetActiveSideViewEuler()
        {
            // Mode 1: Dedicated straight-in side view matching Slide 01
            if (activeMode == Slide07FlightMode.DirectVor09)
            {
                return sideViewMode1Euler;
            }

            if (activeMode == Slide07FlightMode.LostVisualGoAround && isLostVisualCameraLocked)
            {
                return lockedLostVisualCamEuler;
            }

            if (followAircraftInCirclingSideView && aircraftSlide07 != null)
            {
                Vector3 camPos = ComputeSideFollowPosition();
                return ComputeSideFollowEuler(camPos);
            }

            switch (sideViewMode)
            {
                case Slide07SideViewMode.Side1_BreakOff:
                    return sideView1Euler;
                case Slide07SideViewMode.Side2_DownwindBase:
                    return sideView2Euler;
                case Slide07SideViewMode.Side3_FinalLanding:
                    return sideView3Euler;
                case Slide07SideViewMode.Side4_FlyAway:
                    return sideView4Euler;
                case Slide07SideViewMode.AutoByPhase:
                default:
                    if (activeMode == Slide07FlightMode.DirectVor09)
                        return sideView1Euler;

                    if (activeMode == Slide07FlightMode.CircleSouth27)
                    {
                        if (currentDistanceAlongPath < distToStraightStart)
                            return sideView1Euler;
                        else if (currentDistanceAlongPath < distToLandingMeet)
                            return sideView2Euler;
                        else
                            return sideView3Euler;
                    }

                    if (activeMode == Slide07FlightMode.LostVisualGoAround)
                    {
                        if (currentDistanceAlongPath < distToStraightStart)
                            return sideView1Euler;
                        else if (currentDistanceAlongPath < distToLandingMeet)
                            return sideView2Euler;
                        else if (currentDistanceAlongPath < distToMidLandGA)
                            return sideView3Euler;
                        else
                            return sideView4Euler;
                    }
                    return sideView1Euler;
            }
        }

        /// <summary>
        /// True Cockpit POV: Positioned inside aircraft nose looking forward along flight path, banking with wings.
        /// </summary>
        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraftSlide07 != null)
            {
                Vector3 trueForward = currentFlightRot * Vector3.forward;
                Vector3 trueUp = currentFlightRot * Vector3.up;
                return aircraftSlide07.transform.position + (trueUp * cockpitHeightOffset) + (trueForward * cockpitForwardOffset);
            }
            return new Vector3(-811f, 2430f, 2350f);
        }

        public Vector3 GetActiveCockpitViewEuler()
        {
            Quaternion camRot = currentFlightRot * Quaternion.Euler(cockpitPitchOffset, 0f, 0f);
            return camRot.eulerAngles;
        }

        // Legacy compatibility
        public Vector3 GetActiveOrbitViewPosition() => sideView1Position;
        public Vector3 GetActiveOrbitViewEuler() => sideView1Euler;

        #endregion
    }
}
