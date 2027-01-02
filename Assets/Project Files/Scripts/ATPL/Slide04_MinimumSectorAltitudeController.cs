using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

namespace ATPL.Core
{
    /// <summary>
    /// Slide 04: Minimum Sector Altitudes (MSA - 25 NM Sectors & Radar Quadrants).
    /// Implements ICAO PANS-OPS / FAA TERPS 25 NM sector wedges centered on VOR/DME (VHP1).
    /// Features:
    /// - 25 NM Animated Radius Vector + 360° Boundary Circle drawn at SW height on entry with callout card
    /// - Automatic sequential walkthrough of all 4 sectors:
    ///     Step 1: Cam 1 focuses on controlling obstacle (Peak) with height callout
    ///     Step 2: Cam 2 side profile with animated 1,000 FT white MOC pillar line drawing strictly from peak upward
    /// - 1,000 FT clearance line is strictly 1,000 FT (304.8 world units) on ALL four sectors
    /// - SW sector wedge plane sits directly at/above the top of the white clearance line
    /// - Mountain peak in SW sector directly linked to the user's "Peak" child GameObject
    /// - Unified Single Top View with 3D Orbit Camera (Pan left/right, Tilt pitch, Zoom in/out via New Input System)
    /// - Orbit center matching exact default top overview focus point (74, 150, -3440)
    /// - Sharp UI Overlay Callout Card for crisp display on all resolutions and WebGL
    /// - Complete backward compatibility with ATPL_CameraController and ATPL_UIManager
    /// </summary>
    public class Slide04_MinimumSectorAltitudeController : MonoBehaviour
    {
        public enum Slide04CameraMode
        {
            TopOverview,
            ObstacleView,
            ClearanceView
        }

        [Header("Slide 04 Status")]
        [SerializeField] private bool isSlide04Active = false;
        [SerializeField] private bool isOverviewMode = true;
        [SerializeField] private int activeSectorIndex = 0; // 0=NE, 1=SE, 2=SW, 3=NW
        [SerializeField] private Slide04CameraMode currentCameraMode = Slide04CameraMode.TopOverview;
        public bool IsSlide04Active => isSlide04Active;
        public bool IsOverviewMode => isOverviewMode;
        public int ActiveSectorIndex => activeSectorIndex;
        public Slide04CameraMode CurrentCameraMode => currentCameraMode;

        [Header("3D Assets Separation (Slide 04 Specific)")]
        [Tooltip("Original shared 3D Assets (enabled for Slides 01-03, 05-16; disabled on Slide 04)")]
        [SerializeField] private GameObject original3DAssets;
        [Tooltip("Dedicated 3D Assets for Slide 04 only (enabled for Slide 04; disabled for other slides)")]
        [SerializeField] private GameObject slide043DAssets;
        [Tooltip("Optional Environment GameObject disabled exclusively during Slide 04 (auto-found by name)")]
        [SerializeField] private GameObject environmentObject;
        [Tooltip("Additional GameObjects to disable exclusively during Slide 04 (automatically restored on exit)")]
        [SerializeField] private List<GameObject> objectsToDisableDuringSlide04 = new List<GameObject>();
        private bool wasEnvironmentActive = true;
        private readonly Dictionary<GameObject, bool> savedExtraDisabledStates = new Dictionary<GameObject, bool>();

        private class CachedVisualComponents
        {
            public Renderer[] renderers;
            public bool[] rendererStates;
            public Light[] lights;
            public bool[] lightStates;
            public Canvas[] canvases;
            public bool[] canvasStates;
        }
        private readonly Dictionary<GameObject, CachedVisualComponents> cachedExtraVisuals = new Dictionary<GameObject, CachedVisualComponents>();
        private bool hasAttemptedSceneRefScan = false;

        [Header("Scene Re-Scaling for WebGL (10 -> 1 on Slide 04)")]
        [SerializeField] private Transform assetsRoot;
        [SerializeField] private Transform runwayRoot;
        [SerializeField] private Transform vorStation;

        [Tooltip("Scale applied to 3D Assets and Runway during Slide 04")]
        [SerializeField] private Vector3 slide04DioramaScale = Vector3.one;
        [Tooltip("Scale restored to 3D Assets and Runway when leaving Slide 04")]
        [SerializeField] private Vector3 standardDioramaScale = new Vector3(10f, 10f, 10f);

        [Tooltip("Slide 04 VOR Position (VHP1) - Exact placement from Unity Editor")]
        [SerializeField] private Vector3 slide04VorPos = new Vector3(803f, 117f, -3256f);
        [Tooltip("Slide 04 VOR Scale (VHP1) - Exact placement from Unity Editor")]
        [SerializeField] private Vector3 slide04VorScale = new Vector3(250f, 250f, 250f);

        private Vector3 prevAssetsScale = new Vector3(10f, 10f, 10f);
        private Vector3 prevRunwayScale = new Vector3(10f, 10f, 10f);
        private Vector3 prevVorPos = new Vector3(803f, 117f, -3256f);
        private Vector3 prevVorScale = new Vector3(250f, 250f, 250f);

        [Header("25 NM Sector Geometry")]
        [Tooltip("Radius of the 25 NM protected area in world units (4,630 units = 25 NM at 10:1 scale)")]
        [Range(1000f, 10000f)]
        [SerializeField] private float radiusWorldUnits = 4630f;
        public float RadiusWorldUnits => radiusWorldUnits;

        [Tooltip("Minimum Obstacle Clearance (MOC) in world units (representing 1,000 FT)")]
        [SerializeField] private float mocWorldUnits = 304.8f; // 1,000 FT / 3.28084 = 304.8 world units

        [Header("25 NM Animated Boundary Circle & Radius Vector")]
        [SerializeField] private LineRenderer circle25NmLine;
        [SerializeField] private LineRenderer radius25NmLine;
        [SerializeField] private float radiusLineAnimationDuration = 0.8f;
        [SerializeField] private float circle25NmAnimationDuration = 1.8f;
        [SerializeField] private Color circle25NmColor = new Color(0.12f, 0.90f, 1.0f, 0.98f);
        [SerializeField] private float circle25NmLineWidth = 30f;
        [SerializeField] private float radius25NmLineWidth = 24f;

        [Header("+5 NM Buffer Area Circle (White Line)")]
        [SerializeField] private LineRenderer buffer5NmLine;
        [Tooltip("Buffer distance in world units (926 units = 5 NM at 10:1 scale, making 30 NM total radius)")]
        [SerializeField] private float buffer5NmWorldUnits = 926f;
        [SerializeField] private float buffer5NmAnimationDuration = 1.4f;
        [SerializeField] private Color buffer5NmColor = Color.white;
        [SerializeField] private float buffer5NmLineWidth = 24f;
        public float Buffer5NmWorldUnits => buffer5NmWorldUnits;
        public float TotalProtectedRadiusWorldUnits => radiusWorldUnits + buffer5NmWorldUnits;

        [Header("Sector Controlling Obstacle Buildings & Mountain")]
        [SerializeField] private GameObject buildingNE; // North_east_building
        [SerializeField] private GameObject buildingSE; // South_east_building
        [SerializeField] private GameObject buildingSW; // Mountain (or South_west_building)
        [SerializeField] private GameObject buildingNW; // North_west_building
        [SerializeField] private Transform mountainPeakTransform; // User's "Peak" child object
        [Tooltip("Highlight material 'Pulse' assigned to referenced buildings and mountain")]
        [SerializeField] private Material pulseMaterial;

        [Header("Obstacle Heights in Feet (Chairman / Pilot Tuned - Inspector Maintained)")]
        [Tooltip("NE Peak: 2,850 FT + 1,000 FT MOC = 3,850 FT MSA")]
        [SerializeField] private float peakFeetNE = 2850f;
        [Tooltip("SE Peak: 2,350 FT + 1,000 FT MOC = 3,350 FT MSA")]
        [SerializeField] private float peakFeetSE = 2350f;
        [Tooltip("SW Peak (Mountain): 3,400 FT + 1,000 FT MOC = 4,400 FT MSA")]
        [SerializeField] private float peakFeetSW = 3400f;
        [Tooltip("NW Peak: 3,000 FT + 1,000 FT MOC = 4,000 FT MSA")]
        [SerializeField] private float peakFeetNW = 3000f;
        [Tooltip("Uniform Minimum Obstacle Clearance (1,000 FT)")]
        [SerializeField] private float mocFeet = 1000f;
        public float MocFeet => mocFeet;

        [Header("Manual Peak Height Overrides (0 = Use feet converted)")]
        [SerializeField] private float manualPeakHeightNE = 0f;
        [SerializeField] private float manualPeakHeightSE = 0f;
        [SerializeField] private float manualPeakHeightSW = 0f;
        [SerializeField] private float manualPeakHeightNW = 0f;

        [Header("Sector Ceiling Height Offsets (Inspector Tuned)")]
        [Tooltip("Height offset in world units applied to North-East sector cake plane")]
        [SerializeField] private float heightOffsetNE = 0f;
        [Tooltip("Height offset in world units applied to South-East sector cake plane")]
        [SerializeField] private float heightOffsetSE = 0f;
        [Tooltip("Height offset in world units applied to South-West sector cake plane")]
        [SerializeField] private float heightOffsetSW = 0f;
        [Tooltip("Height offset in world units applied to North-West sector cake plane")]
        [SerializeField] private float heightOffsetNW = 0f;

        [Header("Obstacle MOC Pillar Clearance Lines (Peak-Only 1,000 FT)")]
        [SerializeField] private bool uniformPillarHeight = true;
        [SerializeField] private float pillarHeightWorldUnits = 304.8f; // Exactly 1,000 FT in world units

        [Header("Chairman Presentation Walkthrough")]
        [SerializeField] private bool autoPlayWalkthroughOnEntry = true;
        [SerializeField] private float stepDuration = 2.5f;
        [SerializeField] private float clearanceLineAnimDuration = 1.2f;
        [SerializeField] private float cameraTransitionDuration = 0.8f;

        private Coroutine walkthroughCoroutine;
        private Coroutine sectorWalkthroughCoroutine;
        private Coroutine cameraTransitionCoroutine;
        private Coroutine circleAnimCoroutine;
        private bool isWalkthroughRunning = false;
        public bool IsWalkthroughRunning => isWalkthroughRunning;

        [Header("Dedicated Obstacle Camera Views (Cam View 1)")]
        [SerializeField] private Vector3 obstacleViewPositionNE = new Vector3(-350f, 850f, -1450f);
        [SerializeField] private Vector3 obstacleViewEulerNE = new Vector3(25f, -90f, 0f);

        [SerializeField] private Vector3 obstacleViewPositionSE = new Vector3(3200f, 800f, -1450f);
        [SerializeField] private Vector3 obstacleViewEulerSE = new Vector3(25f, -90f, 0f);

        [SerializeField] private Vector3 obstacleViewPositionSW = new Vector3(2027f, 1600f, -7100f);
        [SerializeField] private Vector3 obstacleViewEulerSW = new Vector3(25f, 0f, 0f);

        [SerializeField] private Vector3 obstacleViewPositionNW = new Vector3(-3400f, 1550f, -4650f);
        [SerializeField] private Vector3 obstacleViewEulerNW = new Vector3(25f, 90f, 0f);

        [Header("Dedicated Side Clearance Camera Views (Cam View 2)")]
        [SerializeField] private Vector3 sideViewPositionNE = new Vector3(500f, 1500f, -1450f);
        [SerializeField] private Vector3 sideViewEulerNE = new Vector3(15f, -90f, 0f);

        [SerializeField] private Vector3 sideViewPositionSE = new Vector3(3800f, 1500f, -1450f);
        [SerializeField] private Vector3 sideViewEulerSE = new Vector3(15f, -90f, 0f);

        [SerializeField] private Vector3 sideViewPositionSW = new Vector3(4254f, 3002f, -8351f);
        [SerializeField] private Vector3 sideViewEulerSW = new Vector3(30f, 0f, 0f);

        [SerializeField] private Vector3 sideViewPositionNW = new Vector3(-4871f, 2216f, -4650f);
        [SerializeField] private Vector3 sideViewEulerNW = new Vector3(15f, 90f, 0f);

        [Header("3D Orbit Camera (Unified Single Top View)")]
        [SerializeField] private bool enable3DOrbit = true;
        [Tooltip("Center of orbit matches default top overview focus point")]
        [SerializeField] private Vector3 orbitCenter = new Vector3(74f, 150f, -3440f);
        [SerializeField] private Vector3 overviewTopPosition = new Vector3(74f, 5387f, -3440f);
        [SerializeField] private Vector3 overviewTopEuler = new Vector3(90f, -90f, 0f);
        [SerializeField] private bool useExactOverviewQuaternion = true;

        [Range(0.01f, 1.0f)]
        [SerializeField] private float orbitYawSensitivity = 0.15f;
        [Range(0.01f, 1.0f)]
        [SerializeField] private float orbitPitchSensitivity = 0.10f;
        [SerializeField] private float orbitZoomSensitivity = 350f;
        [SerializeField] private float minOrbitDistance = 2200f;
        [SerializeField] private float maxOrbitDistance = 7800f;
        [SerializeField] private float minOrbitPitch = 55f;
        [SerializeField] private float maxOrbitPitch = 90f;

        private float orbitYaw = 0f;
        private float orbitPitch = 90f;
        private float orbitDistance = 5237f;
        private bool isOrbitDragging = false;
        private Vector2 lastPointerPos;
        private float lastPinchDist = -1f;

        // Current camera state interpolated smoothly
        private Vector3 currentCamPosition;
        private Quaternion currentCamRotation;
        private bool isCameraInterpolating = false;

        [Header("Visual Styling - Piece of Cake Wedges")]
        [Range(2f, 40f)]
        [SerializeField] private float activeBoundaryLineWidth = 18f;
        [Range(1f, 20f)]
        [SerializeField] private float inactiveBoundaryLineWidth = 6f;

        [Header("Dedicated Slide 04 Aircraft")]
        [SerializeField] private GameObject aircraftSlide04;
        [Range(50f, 3000f)]
        [SerializeField] private float aircraftScaleMultiplier = 400f;
        [SerializeField] private Vector3 aircraftScale = new Vector3(400f, 400f, 400f);
        [SerializeField] private Vector3 aircraftEulerOffset = new Vector3(-90f, 0f, 0f);

        [Header("25 NM Sector Orbit Flight (Inspector Adjustable)")]
        [Tooltip("Radius around the VOR center along which the Slide 04 aircraft circles (defaults to 25 NM = 4630).")]
        [Range(1000f, 10000f)]
        [SerializeField] private float aircraftOrbitRadius = 4630f;

        [Header("Plane Cam (Slide 04 Exclusive Follow Side View)")]
        [Tooltip("Radial outward distance from the aircraft to the Plane Cam (looking inward at the aircraft's side).")]
        [SerializeField] private float planeCamRadialDistance = 950f;
        [Tooltip("Vertical height offset above the aircraft for Plane Cam.")]
        [SerializeField] private float planeCamHeightOffset = 180f;
        [Tooltip("Target offset relative to the aircraft for Plane Cam look-at.")]
        [SerializeField] private Vector3 planeCamLookOffset = new Vector3(0f, 20f, 0f);

        [Header("Racetrack Visual Styling & Holding Flight")]
        [Range(2f, 50f)]
        [SerializeField] private float racetrackLineWidth = 14f;
        [Range(1f, 30f)]
        [SerializeField] private float inactiveRacetrackLineWidth = 5f;
        [SerializeField] private bool showAllRacetrackPaths = true;
        [SerializeField] private Color activeRacetrackColor = new Color(1.0f, 0.95f, 0.20f, 1.0f);
        [SerializeField] private Color inactiveRacetrackColor = new Color(1.0f, 1.0f, 1.0f, 0.35f);

        [Range(20f, 1500f)]
        [SerializeField] private float racetrackAltitudeOffset = 180f;
        [Range(200f, 3000f)]
        [SerializeField] private float racetrackLegLength = 1200f;
        [Range(100f, 1500f)]
        [SerializeField] private float racetrackTurnRadius = 400f;
        [Range(60f, 350f)]
        [SerializeField] private float racetrackSpeedKnots = 160f;
        [Range(0.2f, 5.0f)]
        [SerializeField] private float racetrackSpeedMultiplier = 1.8f;
        [Range(10f, 40f)]
        [SerializeField] private float racetrackBankAngle = 25f;
        [SerializeField] private bool isPaused = false;
        public bool IsPaused => isPaused;

        [Header("Sharp UI Overlay Callout Card")]
        [SerializeField] private GameObject calloutCardRoot;
        [SerializeField] private TextMeshProUGUI calloutBadgeText;
        [SerializeField] private TextMeshProUGUI calloutHeaderText;
        [SerializeField] private TextMeshProUGUI calloutDetailText;
        [SerializeField] private Image calloutAccentBar;
        [SerializeField] private CanvasGroup calloutCanvasGroup;

        // Visual Runtime Structure
        private GameObject slide04Root;
        private SectorVisualData[] sectorVisuals = new SectorVisualData[4];
        private float orbitBearingDeg = 0f;
        private Vector3 currentOrbitOutward = Vector3.right;
        private GameObject slide01And02Aircraft;
        private ATPL_CameraController cachedCamCtrl;

        [Header("World Space Sector Images (Badges)")]
        [SerializeField] private GameObject worldSpaceImagesRoot;
        [SerializeField] private GameObject badgeNE;
        [SerializeField] private GameObject badgeSE;
        [SerializeField] private GameObject badgeSW;
        [SerializeField] private GameObject badgeNW;

        private static readonly Color[] SectorColors = new Color[4]
        {
            new Color(0.12f, 0.85f, 1.00f, 1f), // 0: NE - Cyan
            new Color(1.00f, 0.65f, 0.10f, 1f), // 1: SE - Amber/Orange
            new Color(0.92f, 0.35f, 0.95f, 1f), // 2: SW - Magenta/Purple
            new Color(0.15f, 0.92f, 0.45f, 1f)  // 3: NW - Emerald Green
        };

        private static readonly string[] SectorNames = new string[4]
        {
            "NORTH-EAST SECTOR (000° – 090°)",
            "SOUTH-EAST SECTOR (090° – 180°)",
            "SOUTH-WEST SECTOR (180° – 270°)",
            "NORTH-WEST SECTOR (270° – 360°)"
        };

        private class SectorVisualData
        {
            public GameObject rootObj;
            public MeshFilter planeFilter;
            public MeshRenderer planeRenderer;
            public LineRenderer arcLine;
            public LineRenderer radialLineA;
            public LineRenderer radialLineB;
            public LineRenderer clearancePillarLine;
            public LineRenderer racetrackPathLine;
            public float peakHeight;
            public float msaAltitude;
            public Vector3 obstacleWorldPos;
            public float clearanceProgress = 1f; // 0 to 1 for animated MOC pillar
        }

        #region Unity Lifecycle

        private void Awake()
        {
            FindSceneReferences();
            PrewarmExtraVisualsCache();
            ResolveAndHideCalloutCardIfInactive();
            currentCamPosition = overviewTopPosition;
            currentCamRotation = useExactOverviewQuaternion ? new Quaternion(0.5f, -0.5f, 0.5f, 0.5f) : Quaternion.Euler(overviewTopEuler);
            orbitDistance = Vector3.Distance(overviewTopPosition, orbitCenter);
        }

        private void Start()
        {
            FindSceneReferences();

            if (isSlide04Active)
            {
                ActivateSlide04();
            }
            else
            {
                if (slide043DAssets != null) slide043DAssets.SetActive(false);
                if (original3DAssets != null) original3DAssets.SetActive(true);
                ResolveAndHideCalloutCardIfInactive();
            }
        }

        private void OnDisable()
        {
            DisableAllObstaclePulses();
        }

        private void ResolveAndHideCalloutCardIfInactive()
        {
            if (calloutCardRoot == null)
            {
                calloutCardRoot = GameObject.Find("Slide04_CalloutCard");
            }
            if (!isSlide04Active && calloutCardRoot != null && calloutCardRoot.activeSelf)
            {
                calloutCardRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (!isSlide04Active)
            {
                ResolveAndHideCalloutCardIfInactive();
                return;
            }

            // Keep Slide 04 disabled objects (including Low Poly Filler Flight & Environment) disabled if another script re-enables them
            if (slide01And02Aircraft != null && slide01And02Aircraft.activeSelf)
            {
                slide01And02Aircraft.SetActive(false);
            }
            if (environmentObject != null && environmentObject.activeSelf)
            {
                environmentObject.SetActive(false);
            }

            // 1. Maintain live aircraft scaling
            if (aircraftSlide04 != null)
            {
                Vector3 targetScale = (aircraftScaleMultiplier > 0.01f)
                    ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                    : aircraftScale;
                if (aircraftSlide04.transform.localScale != targetScale)
                {
                    aircraftSlide04.transform.localScale = targetScale;
                }
            }

            // 2. Handle 3D Orbit Input whenever Top Radar view is active (both Overview and selected-sector Top View)
            if (cachedCamCtrl == null) cachedCamCtrl = FindFirstObjectByType<ATPL_CameraController>();
            bool isTopRadarActive = (cachedCamCtrl == null || cachedCamCtrl.CurrentView == ATPLCameraView.TopRadar);
            if (enable3DOrbit && isTopRadarActive && !isWalkthroughRunning)
            {
                currentCameraMode = Slide04CameraMode.TopOverview;
                HandleOrbitInput();
            }

            // 3. Update aircraft circling 25 NM radius (full circle in overview, selected sector loop when sector chosen)
            UpdateSectorOrbitFlight();
        }

        #endregion

        #region Slide Lifecycle

        public void ActivateSlide04()
        {
            isSlide04Active = true;
            isPaused = false;
            currentCameraMode = Slide04CameraMode.TopOverview;
            FindSceneReferences();

            // 1. Enable dedicated Slide 04 assets and disable original 3D assets & Environment
            if (original3DAssets != null) original3DAssets.SetActive(false);
            if (slide043DAssets != null) slide043DAssets.SetActive(true);
            ResolveEnvironmentObject();
            if (environmentObject != null)
            {
                wasEnvironmentActive = environmentObject.activeSelf;
                environmentObject.SetActive(false);
            }
            savedExtraDisabledStates.Clear();
            HideConfiguredObjectsVisually();

            // Initialize and disable all obstacle pulse highlights
            InitializeObstaclePulseMaterials();

            // 2. Apply scale reduction for WebGL
            ApplyDioramaScaling(true);

            // 3. Hide Slide 01/02/03 aircraft
            if (slide01And02Aircraft != null) slide01And02Aircraft.SetActive(false);
            var s3 = FindFirstObjectByType<Slide03_SpeedCategoriesController>();
            if (s3 != null) s3.DeactivateSlide03();

            // 4. Build or activate diorama
            if (slide04Root == null)
            {
                BuildSlide04Diorama();
            }
            else
            {
                slide04Root.SetActive(true);
            }

            // 5. Activate dedicated aircraft
            if (aircraftSlide04 != null)
            {
                Vector3 targetScale = (aircraftScaleMultiplier > 0.01f)
                    ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                    : aircraftScale;
                aircraftSlide04.transform.localScale = targetScale;
                aircraftSlide04.SetActive(true);
            }

            // Reset 25 NM orbit bearing
            orbitBearingDeg = 0f;

            // 6. Reset 3D Orbit to default neutral overview
            ResetOrbitToDefault();
            currentCamPosition = overviewTopPosition;
            currentCamRotation = useExactOverviewQuaternion ? new Quaternion(0.5f, -0.5f, 0.5f, 0.5f) : Quaternion.Euler(overviewTopEuler);

            // 7. Initialize Callout Card UI
            EnsureCalloutCardUIExists();

            // 8. Update visuals
            isOverviewMode = true;
            UpdateDioramaVisuals();
            UpdateWorldSpaceBadges();

            // 9. Camera switch to Slide 04 Overview Top View
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.SetCameraView(ATPLCameraView.TopRadar, immediate: true);
            }

            // 10. Start Walkthrough Coroutine (25 NM Animated Circle -> 4 Sectors Walkthrough)
            StopAllSlide04Coroutines();
            if (autoPlayWalkthroughOnEntry)
            {
                walkthroughCoroutine = StartCoroutine(RunSlide04FullWalkthrough());
            }
            else
            {
                SetSectorsVisible(true);
                Update25NmCircle(1f);
                Update5NmBufferCircle(1f);
                ShowCalloutCard(
                    "ICAO 25 NM MINIMUM SECTOR ALTITUDE",
                    "25 NM PROTECTED RADIUS + 5 NM BUFFER (30 NM TOTAL)",
                    "CENTER: VOR/DME [VHP1] • 1,000 FT MOC BUFFER ABOVE HIGHEST OBSTACLE",
                    circle25NmColor
                );
            }
        }

        public void DeactivateSlide04()
        {
            isSlide04Active = false;
            isPaused = false;
            isWalkthroughRunning = false;

            StopAllSlide04Coroutines();

            // Restore scales for WebGL
            ApplyDioramaScaling(false);

            // Disable dedicated Slide 04 assets and restore original
            DisableAllObstaclePulses();
            if (slide043DAssets != null) slide043DAssets.SetActive(false);
            if (original3DAssets != null) original3DAssets.SetActive(true);
            if (environmentObject != null) environmentObject.SetActive(wasEnvironmentActive);
            RestoreConfiguredObjectsVisually();
            foreach (var kvp in savedExtraDisabledStates)
            {
                if (kvp.Key != null) kvp.Key.SetActive(kvp.Value);
            }
            savedExtraDisabledStates.Clear();

            // Hide aircraft & diorama
            if (aircraftSlide04 != null) aircraftSlide04.SetActive(false);
            if (slide04Root != null) slide04Root.SetActive(false);
            if (worldSpaceImagesRoot != null) worldSpaceImagesRoot.SetActive(false);

            // Hide Callout Card
            HideCalloutCard();

            // Restore Slide 01/02 aircraft
            if (slide01And02Aircraft != null) slide01And02Aircraft.SetActive(true);
            HideCalloutCard();
        }

        private void ResolveEnvironmentObject()
        {
            if (environmentObject != null) return;
            environmentObject = GameObject.Find("Environemnt") ?? GameObject.Find("Environment");
            if (environmentObject == null && !hasAttemptedSceneRefScan)
            {
                foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
                {
                    if (go.scene.isLoaded && (go.name == "Environemnt" || go.name == "Environment"))
                    {
                        environmentObject = go;
                        break;
                    }
                }
            }
        }

        private CachedVisualComponents GetOrCacheVisuals(GameObject go)
        {
            if (go == null) return null;
            if (!cachedExtraVisuals.TryGetValue(go, out var entry))
            {
                entry = new CachedVisualComponents
                {
                    renderers = go.GetComponentsInChildren<Renderer>(true),
                    lights = go.GetComponentsInChildren<Light>(true),
                    canvases = go.GetComponentsInChildren<Canvas>(true)
                };
                entry.rendererStates = new bool[entry.renderers.Length];
                entry.lightStates = new bool[entry.lights.Length];
                entry.canvasStates = new bool[entry.canvases.Length];
                cachedExtraVisuals[go] = entry;
            }
            return entry;
        }

        private void PrewarmExtraVisualsCache()
        {
            if (objectsToDisableDuringSlide04 == null) return;
            for (int i = 0; i < objectsToDisableDuringSlide04.Count; i++)
            {
                GetOrCacheVisuals(objectsToDisableDuringSlide04[i]);
            }
        }

        private void HideConfiguredObjectsVisually()
        {
            CloudWatch.AirportAnimator.SuppressBeams = true;
            if (objectsToDisableDuringSlide04 == null) return;
            for (int i = 0; i < objectsToDisableDuringSlide04.Count; i++)
            {
                GameObject go = objectsToDisableDuringSlide04[i];
                if (go == null) continue;

                var entry = GetOrCacheVisuals(go);
                bool hasVisuals = entry != null &&
                    ((entry.renderers != null && entry.renderers.Length > 0) ||
                     (entry.lights != null && entry.lights.Length > 0) ||
                     (entry.canvases != null && entry.canvases.Length > 0));

                if (!hasVisuals)
                {
                    if (!savedExtraDisabledStates.ContainsKey(go))
                        savedExtraDisabledStates[go] = go.activeSelf;
                    if (go.activeSelf) go.SetActive(false);
                    continue;
                }

                for (int r = 0; r < entry.renderers.Length; r++)
                {
                    var rend = entry.renderers[r];
                    if (rend == null) continue;
                    entry.rendererStates[r] = rend.enabled;
                    if (rend.enabled) rend.enabled = false;
                }
                for (int l = 0; l < entry.lights.Length; l++)
                {
                    var lt = entry.lights[l];
                    if (lt == null) continue;
                    entry.lightStates[l] = lt.enabled;
                    if (lt.enabled) lt.enabled = false;
                }
                for (int c = 0; c < entry.canvases.Length; c++)
                {
                    var cv = entry.canvases[c];
                    if (cv == null) continue;
                    entry.canvasStates[c] = cv.enabled;
                    if (cv.enabled) cv.enabled = false;
                }
            }
        }

        private void RestoreConfiguredObjectsVisually()
        {
            CloudWatch.AirportAnimator.SuppressBeams = false;
            if (objectsToDisableDuringSlide04 == null) return;
            for (int i = 0; i < objectsToDisableDuringSlide04.Count; i++)
            {
                GameObject go = objectsToDisableDuringSlide04[i];
                if (go == null || !cachedExtraVisuals.TryGetValue(go, out var entry) || entry == null) continue;

                for (int r = 0; r < entry.renderers.Length; r++)
                {
                    var rend = entry.renderers[r];
                    if (rend != null) rend.enabled = entry.rendererStates[r];
                }
                for (int l = 0; l < entry.lights.Length; l++)
                {
                    var lt = entry.lights[l];
                    if (lt != null) lt.enabled = entry.lightStates[l];
                }
                for (int c = 0; c < entry.canvases.Length; c++)
                {
                    var cv = entry.canvases[c];
                    if (cv != null) cv.enabled = entry.canvasStates[c];
                }
            }
        }

        #endregion

        #region Walkthrough Coroutine & Sequences

        private IEnumerator RunSlide04FullWalkthrough()
        {
            isWalkthroughRunning = true;
            isOverviewMode = true;
            currentCameraMode = Slide04CameraMode.TopOverview;

            // Camera is at neutral Top Overview
            currentCamPosition = overviewTopPosition;
            currentCamRotation = useExactOverviewQuaternion ? new Quaternion(0.5f, -0.5f, 0.5f, 0.5f) : Quaternion.Euler(overviewTopEuler);

            // Hide sectors during initial 25 NM circle drawing so the circle drawing is unmistakably visible!
            SetSectorsVisible(false);

            Vector3 center = GetVorCenterPosition();
            float swHeight = GetSectorVisualPlaneAltitude(2) + 25f;
            Vector3 centerAtHeight = new Vector3(center.x, swHeight, center.z);
            Vector3 northPerimeter = GetPointFromBearing(center, 0f, radiusWorldUnits, swHeight);

            // --- Phase 1A: Animate Radius Vector Drawing from VOR out to 25 NM (North) ---
            ShowCalloutCard(
                "ICAO 25 NM MINIMUM SECTOR ALTITUDE (MSA)",
                "25 NAUTICAL MILES (46.3 KM) RADIUS",
                "CENTER: VOR/DME [VHP1] (ELEV: 384 FT) • EXTENDING 25 NM PROTECTED RADIUS VECTOR",
                circle25NmColor
            );

            if (radius25NmLine != null)
            {
                radius25NmLine.gameObject.SetActive(true);
                radius25NmLine.positionCount = 2;
                radius25NmLine.SetPosition(0, centerAtHeight);
                radius25NmLine.SetPosition(1, centerAtHeight);

                float radElapsed = 0f;
                while (radElapsed < radiusLineAnimationDuration)
                {
                    radElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(radElapsed / radiusLineAnimationDuration);
                    float ease = 1f - (1f - t) * (1f - t);
                    Vector3 currentRadPt = Vector3.Lerp(centerAtHeight, northPerimeter, ease);
                    radius25NmLine.SetPosition(1, currentRadPt);
                    yield return null;
                }
                radius25NmLine.SetPosition(1, northPerimeter);
            }

            // --- Phase 1B: Animate 25 NM Circle Sweeping 360° from VOR Station ---
            ShowCalloutCard(
                "ICAO 25 NM MINIMUM SECTOR ALTITUDE (MSA)",
                "DRAWING 25 NAUTICAL MILES BUFFER (360°)",
                "ICAO PANS-OPS / FAA TERPS PROTECTED BOUNDARY ENCLOSING ALL 4 SECTORS",
                circle25NmColor
            );

            if (circle25NmLine != null)
            {
                circle25NmLine.gameObject.SetActive(true);
                float circleElapsed = 0f;
                while (circleElapsed < circle25NmAnimationDuration)
                {
                    circleElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(circleElapsed / circle25NmAnimationDuration);
                    // Ease out cubic
                    float ease = 1f - Mathf.Pow(1f - t, 3f);
                    Update25NmCircle(ease);
                    yield return null;
                }
                Update25NmCircle(1f);
            }

            yield return new WaitForSeconds(0.25f);

            // --- Phase 1B.2: Animate +5 NM Buffer Circle (White Line) Sweeping 360° ---
            ShowCalloutCard(
                "ICAO +5 NM BUFFER AREA (30 NM TOTAL)",
                "DRAWING 5 NAUTICAL MILES BUFFER (WHITE LINE)",
                "OUTER SAFETY BUFFER EXTENDING 5 NM BEYOND 25 NM SECTOR BOUNDARY",
                Color.white
            );

            if (buffer5NmLine != null)
            {
                buffer5NmLine.gameObject.SetActive(true);
                float bufElapsed = 0f;
                while (bufElapsed < buffer5NmAnimationDuration)
                {
                    bufElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(bufElapsed / buffer5NmAnimationDuration);
                    float ease = 1f - Mathf.Pow(1f - t, 3f);
                    Update5NmBufferCircle(ease);
                    yield return null;
                }
                Update5NmBufferCircle(1f);
            }

            ShowCalloutCard(
                "ICAO 25 NM MINIMUM SECTOR ALTITUDE (MSA)",
                "25 NAUTICAL MILES (46.3 KM) PROTECTED AIRSPACE",
                "ESTABLISHED AROUND VOR/DME [VHP1] • DIVIDING INTO 4 CONTROLLING SECTORS",
                circle25NmColor
            );

            yield return new WaitForSeconds(0.9f);

            // --- Phase 1C: Reveal 4 Sector Wedges ---
            SetSectorsVisible(true);
            UpdateDioramaVisuals();
            UpdateWorldSpaceBadges();

            yield return new WaitForSeconds(0.6f);

            // --- Phase 2: Sequential Walkthrough of All 4 Sectors (NE -> SE -> SW -> NW) ---
            for (int sec = 0; sec < 4; sec++)
            {
                sectorWalkthroughCoroutine = StartCoroutine(PlaySingleSectorWalkthrough(sec));
                yield return sectorWalkthroughCoroutine;
                sectorWalkthroughCoroutine = null;
            }

            // --- Phase 3: Transition to Unified 3D Orbit Top View ---
            currentCameraMode = Slide04CameraMode.TopOverview;
            isOverviewMode = true;
            ResetOrbitToDefault();
            UpdateDioramaVisuals();
            UpdateWorldSpaceBadges();

            yield return StartTrackedCameraTransition(GetCurrentOrbitPosition(), GetCurrentOrbitRotation(), 1.0f);

            isWalkthroughRunning = false;

            ShowCalloutCard(
                "ICAO 25 NM MINIMUM SECTOR ALTITUDES",
                "ALL 4 SECTORS PROTECTED • 3D ORBIT VIEW ACTIVE",
                "DRAG TO ORBIT LEFT/RIGHT/TILT • SCROLL OR PINCH TO ZOOM • SELECT ANY SECTOR",
                circle25NmColor
            );
        }

        private IEnumerator PlaySingleSectorWalkthrough(int secIdx)
        {
            activeSectorIndex = secIdx;
            isOverviewMode = false;
            UpdateDioramaVisuals();
            UpdateWorldSpaceBadges();

            string secName = GetSectorName(secIdx);
            string obsName = GetSectorObstacleName(secIdx);
            float peakFt = GetSectorDisplayPeakFeet(secIdx);
            float msaFt = GetSectorDisplayMSAFeet(secIdx);
            Color secCol = GetSectorColor(secIdx);

            // Step 1: Obstacle View (Cam View 1)
            currentCameraMode = Slide04CameraMode.ObstacleView;
            SetSectorClearanceProgress(secIdx, 0f); // Pillar starts at peak
            Vector3 obsCamPos = GetObstacleViewPosition(secIdx);
            Quaternion obsCamRot = GetObstacleViewRotation(secIdx);

            ShowCalloutCard(
                $"{secName}",
                $"CONTROLLING OBSTACLE: {obsName.ToUpper()}",
                $"PEAK ELEVATION: {peakFt:F0} FT • HIGHEST DETERMINING ELEVATION IN SECTOR",
                secCol
            );

            // Enable Pulse highlight on this sector's controlling obstacle
            SetObstaclePulse(secIdx, true);

            yield return StartTrackedCameraTransition(obsCamPos, obsCamRot, cameraTransitionDuration);
            yield return new WaitForSeconds(Mathf.Max(0.5f, stepDuration - cameraTransitionDuration));

            // Step 2: 1,000 FT Clearance View (Cam View 2)
            currentCameraMode = Slide04CameraMode.ClearanceView;
            Vector3 sideCamPos = GetSideViewPosition(secIdx);
            Quaternion sideCamRot = Quaternion.Euler(GetSideViewEuler(secIdx));

            ShowCalloutCard(
                $"{secName} CLEARANCE BUFFER",
                "+1,000 FT (300 m) MINIMUM OBSTACLE CLEARANCE",
                $"ESTABLISHED SECTOR MSA: {msaFt:F0} FT ({peakFt:F0} FT PEAK + 1,000 FT MOC)",
                Color.white
            );

            yield return StartTrackedCameraTransition(sideCamPos, sideCamRot, cameraTransitionDuration);

            // Animate white line drawing upward strictly from peak by 1,000 FT
            float lineElapsed = 0f;
            while (lineElapsed < clearanceLineAnimDuration)
            {
                lineElapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(lineElapsed / clearanceLineAnimDuration);
                // Ease out quad
                float ease = 1f - (1f - progress) * (1f - progress);
                SetSectorClearanceProgress(secIdx, ease);
                yield return null;
            }
            SetSectorClearanceProgress(secIdx, 1f);

            // After white line animates, disable Pulse on this obstacle so original material is restored
            SetObstaclePulse(secIdx, false);

            yield return new WaitForSeconds(Mathf.Max(0.5f, stepDuration - clearanceLineAnimDuration));
        }

        public void SelectSector(int index)
        {
            DisableAllObstaclePulses();
            StopAllSlide04Coroutines();

            // Reset side camera drag pan offset so sector framing is accurate
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.ResetSideCamPan();
            }

            // Keep both 25 NM and buffer circles fully drawn in background while viewing sector
            Update25NmCircle(1f);
            Update5NmBufferCircle(1f);

            int secIdx = Mathf.Clamp(index, 0, 3);
            orbitBearingDeg = secIdx * 90f;

            if (camCtrl != null && camCtrl.CurrentView == ATPLCameraView.PlaneCam)
            {
                // The obstacle and white line moves use the top camera: start it from where Plane Cam is now
                currentCamPosition = GetActivePlaneCamPosition();
                currentCamRotation = GetActivePlaneCamRotation();
                isWalkthroughRunning = true;
                camCtrl.SetCameraView(ATPLCameraView.TopRadar, immediate: true);
                var ui = FindFirstObjectByType<ATPL_UIManager>();
                if (ui != null) ui.HighlightCameraViewButton(ATPLCameraView.TopRadar);
            }

            walkthroughCoroutine = StartCoroutine(PlaySelectedSectorAndReturn(secIdx));
        }

        public void SetSector(int index)
        {
            SelectSector(index);
        }

        private IEnumerator PlaySelectedSectorAndReturn(int secIdx)
        {
            isWalkthroughRunning = true;
            SetSectorsVisible(true);
            sectorWalkthroughCoroutine = StartCoroutine(PlaySingleSectorWalkthrough(secIdx));
            yield return sectorWalkthroughCoroutine;
            sectorWalkthroughCoroutine = null;

            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            bool isSideCamOn = (camCtrl != null && camCtrl.CurrentView == ATPLCameraView.SideProfile);

            if (isSideCamOn)
            {
                // In Side Cam view: Remain in side profile clearance view; do NOT transition to top overview
                currentCameraMode = Slide04CameraMode.ClearanceView;
                isWalkthroughRunning = false;
                isOverviewMode = false;
                activeSectorIndex = secIdx;
                UpdateDioramaVisuals();
                UpdateWorldSpaceBadges();

                // Seamlessly hold exact side view position and rotation for this sector
                Vector3 sideCamPos = GetSideViewPosition(secIdx);
                Quaternion sideCamRot = Quaternion.Euler(GetSideViewEuler(secIdx));
                currentCamPosition = sideCamPos;
                currentCamRotation = sideCamRot;

                string secName = GetSectorName(secIdx);
                float msaFt = GetSectorDisplayMSAFeet(secIdx);
                ShowCalloutCard(
                    $"{secName}",
                    $"MINIMUM SECTOR ALTITUDE: {msaFt:F0} FT",
                    "SECTOR 25 NM PATROL ACTIVE • SIDE PROFILE VIEW",
                    GetSectorColor(secIdx)
                );
            }
            else
            {
                // Finish on Plane Cam with that sector highlighted and aircraft flying
                currentCameraMode = Slide04CameraMode.ClearanceView;
                isWalkthroughRunning = false;
                isOverviewMode = false;
                activeSectorIndex = secIdx;
                UpdateDioramaVisuals();
                UpdateWorldSpaceBadges();

                if (camCtrl != null) camCtrl.SetCameraView(ATPLCameraView.PlaneCam, immediate: true);
                var ui = FindFirstObjectByType<ATPL_UIManager>();
                if (ui != null) ui.HighlightCameraViewButton(ATPLCameraView.PlaneCam);

                string secName = GetSectorName(secIdx);
                float msaFt = GetSectorDisplayMSAFeet(secIdx);
                ShowCalloutCard(
                    $"{secName}",
                    $"MINIMUM SECTOR ALTITUDE: {msaFt:F0} FT",
                    string.Empty,
                    GetSectorColor(secIdx)
                );
            }
        }

        public void SetOverviewMode()
        {
            SetOverviewMode(true);
        }

        public void SetOverviewMode(bool animateCircles)
        {
            DisableAllObstaclePulses();
            StopAllSlide04Coroutines();

            isWalkthroughRunning = false;
            isOverviewMode = true;
            currentCameraMode = Slide04CameraMode.TopOverview;
            SetSectorsVisible(true);
            ResetOrbitToDefault();
            UpdateDioramaVisuals();
            UpdateWorldSpaceBadges();

            StartTrackedCameraTransition(overviewTopPosition, useExactOverviewQuaternion ? new Quaternion(0.5f, -0.5f, 0.5f, 0.5f) : Quaternion.Euler(overviewTopEuler), 0.6f);

            if (animateCircles)
            {
                circleAnimCoroutine = StartCoroutine(AnimateBoundaryAndBufferCirclesRoutine());
            }
            else
            {
                Update25NmCircle(1f);
                Update5NmBufferCircle(1f);
                ShowCalloutCard(
                    "ICAO 25 NM MINIMUM SECTOR ALTITUDES",
                    "25 NM PROTECTED AREA + 5 NM BUFFER (30 NM TOTAL)",
                    "DRAG TO ORBIT LEFT/RIGHT • SCROLL/PINCH TO ZOOM • SELECT SECTOR TO INSPECT",
                    circle25NmColor
                );
            }
        }

        private Coroutine StartTrackedCameraTransition(Vector3 targetPos, Quaternion targetRot, float duration)
        {
            if (cameraTransitionCoroutine != null)
            {
                StopCoroutine(cameraTransitionCoroutine);
                cameraTransitionCoroutine = null;
            }
            cameraTransitionCoroutine = StartCoroutine(SmoothTransitionCamera(targetPos, targetRot, duration));
            return cameraTransitionCoroutine;
        }

        private void StopAllSlide04Coroutines()
        {
            if (circleAnimCoroutine != null)
            {
                StopCoroutine(circleAnimCoroutine);
                circleAnimCoroutine = null;
            }
            if (walkthroughCoroutine != null)
            {
                StopCoroutine(walkthroughCoroutine);
                walkthroughCoroutine = null;
            }
            if (sectorWalkthroughCoroutine != null)
            {
                StopCoroutine(sectorWalkthroughCoroutine);
                sectorWalkthroughCoroutine = null;
            }
            if (cameraTransitionCoroutine != null)
            {
                StopCoroutine(cameraTransitionCoroutine);
                cameraTransitionCoroutine = null;
            }
        }

        public void PlayCircleDrawingAnimation()
        {
            if (circleAnimCoroutine != null) StopCoroutine(circleAnimCoroutine);
            circleAnimCoroutine = StartCoroutine(AnimateBoundaryAndBufferCirclesRoutine());
        }

        public IEnumerator AnimateBoundaryAndBufferCirclesRoutine()
        {
            EnsureCircleLinesExist();

            Vector3 center = GetVorCenterPosition();
            float swHeight = GetSectorVisualPlaneAltitude(2) + 25f;
            Vector3 centerAtHeight = new Vector3(center.x, swHeight, center.z);
            Vector3 northPerimeter = GetPointFromBearing(center, 0f, radiusWorldUnits, swHeight);

            // Hide lines before starting draw animation
            Update25NmCircle(0f);
            Update5NmBufferCircle(0f);

            // Phase 1: Radius Vector from VOR out to 25 NM (North)
            ShowCalloutCard(
                "ICAO 25 NM MINIMUM SECTOR ALTITUDE (MSA)",
                "25 NAUTICAL MILES (46.3 KM) RADIUS",
                "CENTER: VOR/DME [VHP1] (ELEV: 384 FT) • EXTENDING 25 NM PROTECTED RADIUS VECTOR",
                circle25NmColor
            );

            if (radius25NmLine != null)
            {
                radius25NmLine.gameObject.SetActive(true);
                radius25NmLine.positionCount = 2;
                radius25NmLine.SetPosition(0, centerAtHeight);
                radius25NmLine.SetPosition(1, centerAtHeight);

                float radElapsed = 0f;
                while (radElapsed < radiusLineAnimationDuration)
                {
                    radElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(radElapsed / radiusLineAnimationDuration);
                    float ease = 1f - (1f - t) * (1f - t);
                    Vector3 currentRadPt = Vector3.Lerp(centerAtHeight, northPerimeter, ease);
                    radius25NmLine.SetPosition(1, currentRadPt);
                    yield return null;
                }
                radius25NmLine.SetPosition(1, northPerimeter);
            }

            // Phase 2: Animate 25 NM Circle Sweeping 360° from VOR Station
            ShowCalloutCard(
                "ICAO 25 NM MINIMUM SECTOR ALTITUDE (MSA)",
                "DRAWING 25 NAUTICAL MILES BUFFER (360°)",
                "ICAO PANS-OPS / FAA TERPS PROTECTED BOUNDARY ENCLOSING ALL 4 SECTORS",
                circle25NmColor
            );

            if (circle25NmLine != null)
            {
                circle25NmLine.gameObject.SetActive(true);
                float circleElapsed = 0f;
                while (circleElapsed < circle25NmAnimationDuration)
                {
                    circleElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(circleElapsed / circle25NmAnimationDuration);
                    float ease = 1f - Mathf.Pow(1f - t, 3f);
                    Update25NmCircle(ease);
                    yield return null;
                }
                Update25NmCircle(1f);
            }

            yield return new WaitForSeconds(0.25f);

            // Phase 3: Animate +5 NM Buffer Circle (White Line) Sweeping 360° AFTER 25 NM finishes!
            ShowCalloutCard(
                "ICAO +5 NM BUFFER AREA (30 NM TOTAL)",
                "DRAWING 5 NAUTICAL MILES BUFFER (WHITE LINE)",
                "OUTER SAFETY BUFFER EXTENDING 5 NM BEYOND 25 NM SECTOR BOUNDARY",
                Color.white
            );

            if (buffer5NmLine != null)
            {
                buffer5NmLine.gameObject.SetActive(true);
                float bufElapsed = 0f;
                while (bufElapsed < buffer5NmAnimationDuration)
                {
                    bufElapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(bufElapsed / buffer5NmAnimationDuration);
                    float ease = 1f - Mathf.Pow(1f - t, 3f);
                    Update5NmBufferCircle(ease);
                    yield return null;
                }
                Update5NmBufferCircle(1f);
            }

            ShowCalloutCard(
                "ICAO 25 NM MINIMUM SECTOR ALTITUDES",
                "25 NM PROTECTED AREA + 5 NM BUFFER (30 NM TOTAL)",
                "DRAG TO ORBIT LEFT/RIGHT • SCROLL/PINCH TO ZOOM • SELECT SECTOR TO INSPECT",
                circle25NmColor
            );
        }

        public void SetSectorsVisible(bool visible)
        {
            if (sectorVisuals != null)
            {
                for (int i = 0; i < sectorVisuals.Length; i++)
                {
                    if (sectorVisuals[i] != null && sectorVisuals[i].rootObj != null)
                    {
                        sectorVisuals[i].rootObj.SetActive(visible);
                    }
                }
            }
            if (worldSpaceImagesRoot != null)
            {
                worldSpaceImagesRoot.SetActive(visible && isSlide04Active);
            }
            if (aircraftSlide04 != null)
            {
                aircraftSlide04.SetActive(visible && isSlide04Active);
            }
        }

        private IEnumerator SmoothTransitionCamera(Vector3 targetPos, Quaternion targetRot, float duration)
        {
            isCameraInterpolating = true;
            Vector3 startPos = currentCamPosition;
            Quaternion startRot = currentCamRotation;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = Mathf.SmoothStep(0f, 1f, t);
                currentCamPosition = Vector3.Lerp(startPos, targetPos, ease);
                currentCamRotation = Quaternion.Slerp(startRot, targetRot, ease);
                yield return null;
            }

            currentCamPosition = targetPos;
            currentCamRotation = targetRot;
            isCameraInterpolating = false;
        }

        #endregion

        #region 3D Orbit Camera Input Handling

        private void HandleOrbitInput()
        {
            if (isCameraInterpolating || isWalkthroughRunning) return;

            // Discard pointer if clicking over UI buttons
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                isOrbitDragging = false;
                return;
            }

            Vector2 pointerPos = Vector2.zero;
            bool isDown = false;
            bool isHeld = false;
            bool isUp = false;
            bool hasPointer = false;

            // 1. Touchscreen (Mobile Device & Unity Device Simulator)
            if (Touchscreen.current != null)
            {
                var touches = Touchscreen.current.touches;
                if (touches.Count >= 2 && touches[0].press.isPressed && touches[1].press.isPressed)
                {
                    Vector2 t0 = touches[0].position.ReadValue();
                    Vector2 t1 = touches[1].position.ReadValue();
                    float currentDist = Vector2.Distance(t0, t1);
                    if (lastPinchDist > 0.01f)
                    {
                        float delta = currentDist - lastPinchDist;
                        orbitDistance = Mathf.Clamp(orbitDistance - delta * 4.0f, minOrbitDistance, maxOrbitDistance);
                    }
                    lastPinchDist = currentDist;
                    isOrbitDragging = false;
                    return;
                }
                else
                {
                    lastPinchDist = -1f;
                    for (int i = 0; i < touches.Count; i++)
                    {
                        var t = touches[i];
                        if (t.press.isPressed || t.press.wasPressedThisFrame || t.press.wasReleasedThisFrame)
                        {
                            pointerPos = t.position.ReadValue();
                            isDown = t.press.wasPressedThisFrame;
                            isUp = t.press.wasReleasedThisFrame;
                            isHeld = t.press.isPressed;
                            hasPointer = true;
                            break;
                        }
                    }
                }
            }

            // 2. Mouse (Unity Game View & Desktop)
            if (!hasPointer && Mouse.current != null)
            {
                var mouse = Mouse.current;
                if (mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame || mouse.leftButton.wasReleasedThisFrame)
                {
                    pointerPos = mouse.position.ReadValue();
                    isDown = mouse.leftButton.wasPressedThisFrame;
                    isUp = mouse.leftButton.wasReleasedThisFrame;
                    isHeld = mouse.leftButton.isPressed;
                    hasPointer = true;
                }

                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    orbitDistance = Mathf.Clamp(orbitDistance - scrollY * (orbitZoomSensitivity * 0.01f), minOrbitDistance, maxOrbitDistance);
                }
            }

            // Process pointer drag
            if (hasPointer)
            {
                if (isDown || (!isOrbitDragging && isHeld))
                {
                    isOrbitDragging = true;
                    lastPointerPos = pointerPos;
                    return;
                }
                if (isUp || !isHeld)
                {
                    isOrbitDragging = false;
                    return;
                }
                if (isOrbitDragging)
                {
                    Vector2 delta = pointerPos - lastPointerPos;
                    orbitYaw += delta.x * orbitYawSensitivity;
                    orbitPitch = Mathf.Clamp(orbitPitch - delta.y * orbitPitchSensitivity, minOrbitPitch, maxOrbitPitch);
                    lastPointerPos = pointerPos;
                }
            }
            else
            {
                isOrbitDragging = false;
            }

            // Drive currentCamPosition and currentCamRotation to orbit values
            currentCamPosition = GetCurrentOrbitPosition();
            currentCamRotation = GetCurrentOrbitRotation();
        }

        public Vector3 GetCurrentOrbitPosition()
        {
            Quaternion rot = Quaternion.Euler(orbitPitch, orbitYaw - 90f, 0f);
            Vector3 offset = rot * (Vector3.back * orbitDistance);
            return orbitCenter + offset;
        }

        public Quaternion GetCurrentOrbitRotation()
        {
            if (Mathf.Abs(orbitYaw) < 0.05f && Mathf.Abs(orbitPitch - 90f) < 0.05f && useExactOverviewQuaternion)
            {
                return new Quaternion(0.5f, -0.5f, 0.5f, 0.5f);
            }
            return Quaternion.Euler(orbitPitch, orbitYaw - 90f, 0f);
        }

        public void ResetOrbitToDefault()
        {
            orbitYaw = 0f;
            orbitPitch = 90f;
            orbitDistance = Vector3.Distance(overviewTopPosition, orbitCenter);
            isOrbitDragging = false;
            lastPinchDist = -1f;
        }

        #endregion

        #region Camera Helper Methods for ATPL_CameraController

        public Vector3 GetActiveTopViewPosition()
        {
            if (isCameraInterpolating || isWalkthroughRunning)
            {
                return currentCamPosition;
            }
            return GetCurrentOrbitPosition();
        }

        public Quaternion GetActiveTopViewRotation()
        {
            if (isCameraInterpolating || isWalkthroughRunning)
            {
                return currentCamRotation;
            }
            return GetCurrentOrbitRotation();
        }

        public Vector3 GetActiveSideViewPosition()
        {
            if (isCameraInterpolating || isWalkthroughRunning)
            {
                return currentCamPosition;
            }
            return GetSideViewPosition(activeSectorIndex);
        }

        public Vector3 GetActiveSideViewEuler()
        {
            if (isCameraInterpolating || isWalkthroughRunning)
            {
                return currentCamRotation.eulerAngles;
            }
            return GetSideViewEuler(activeSectorIndex);
        }

        public Vector3 GetActivePlaneCamPosition()
        {
            if (aircraftSlide04 != null)
            {
                Vector3 outward = currentOrbitOutward.sqrMagnitude > 0.001f ? currentOrbitOutward.normalized : Vector3.right;
                return aircraftSlide04.transform.position + outward * planeCamRadialDistance + Vector3.up * planeCamHeightOffset;
            }
            return GetSideViewPosition(activeSectorIndex);
        }

        public Quaternion GetActivePlaneCamRotation()
        {
            if (aircraftSlide04 != null)
            {
                Vector3 camPos = GetActivePlaneCamPosition();
                Vector3 target = aircraftSlide04.transform.position + planeCamLookOffset;
                Vector3 dir = target - camPos;
                if (dir.sqrMagnitude > 0.001f)
                {
                    return Quaternion.LookRotation(dir.normalized, Vector3.up);
                }
            }
            return Quaternion.Euler(GetSideViewEuler(activeSectorIndex));
        }

        public Vector3 GetSideViewPosition(int index)
        {
            switch (index)
            {
                case 0: return sideViewPositionNE;
                case 1: return sideViewPositionSE;
                case 2: return sideViewPositionSW;
                case 3: return sideViewPositionNW;
                default: return sideViewPositionNE;
            }
        }

        public Vector3 GetSideViewEuler(int index)
        {
            switch (index)
            {
                case 0: return sideViewEulerNE;
                case 1: return sideViewEulerSE;
                case 2: return sideViewEulerSW;
                case 3: return sideViewEulerNW;
                default: return sideViewEulerNE;
            }
        }

        public Vector3 GetObstacleViewPosition(int index)
        {
            if (index == 2)
            {
                Transform peakTr = GetMountainPeakTransform();
                if (peakTr != null)
                {
                    // Focus on the mountain peak looking slightly down from south
                    return peakTr.position + new Vector3(0f, 350f, -1300f);
                }
            }
            switch (index)
            {
                case 0: return obstacleViewPositionNE;
                case 1: return obstacleViewPositionSE;
                case 2: return obstacleViewPositionSW;
                case 3: return obstacleViewPositionNW;
                default: return obstacleViewPositionNE;
            }
        }

        public Quaternion GetObstacleViewRotation(int index)
        {
            if (index == 2)
            {
                Transform peakTr = GetMountainPeakTransform();
                if (peakTr != null)
                {
                    Vector3 camPos = GetObstacleViewPosition(index);
                    Vector3 lookTarget = peakTr.position + Vector3.up * 60f;
                    return Quaternion.LookRotation((lookTarget - camPos).normalized);
                }
            }
            switch (index)
            {
                case 0: return Quaternion.Euler(obstacleViewEulerNE);
                case 1: return Quaternion.Euler(obstacleViewEulerSE);
                case 2: return Quaternion.Euler(obstacleViewEulerSW);
                case 3: return Quaternion.Euler(obstacleViewEulerNW);
                default: return Quaternion.Euler(obstacleViewEulerNE);
            }
        }

        #endregion

        #region Diorama Construction & Visuals

        private void BuildSlide04Diorama()
        {
            slide04Root = new GameObject("Slide04_MSA_25NM_Diorama");

            for (int i = 0; i < 4; i++)
            {
                sectorVisuals[i] = CreateSectorWedgeVisual(i);
            }

            // 1. Build Dedicated 25 NM Radius Vector Line
            GameObject radiusObj = new GameObject("Slide04_25NM_RadiusLine");
            radiusObj.transform.SetParent(slide04Root.transform, false);
            radius25NmLine = radiusObj.AddComponent<LineRenderer>();
            radius25NmLine.material = CreateLineMaterial(circle25NmColor, true);
            radius25NmLine.startColor = circle25NmColor;
            radius25NmLine.endColor = circle25NmColor;
            radius25NmLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            radius25NmLine.receiveShadows = false;
            radius25NmLine.useWorldSpace = true;
            radius25NmLine.startWidth = radius25NmLineWidth;
            radius25NmLine.endWidth = radius25NmLineWidth;
            radius25NmLine.numCornerVertices = 4;
            radius25NmLine.numCapVertices = 4;

            // 2. Build Dedicated 25 NM Boundary Circle Line
            GameObject circleObj = new GameObject("Slide04_25NM_BoundaryCircle");
            circleObj.transform.SetParent(slide04Root.transform, false);
            circle25NmLine = circleObj.AddComponent<LineRenderer>();
            circle25NmLine.material = CreateLineMaterial(circle25NmColor, true);
            circle25NmLine.startColor = circle25NmColor;
            circle25NmLine.endColor = circle25NmColor;
            circle25NmLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            circle25NmLine.receiveShadows = false;
            circle25NmLine.useWorldSpace = true;
            circle25NmLine.startWidth = circle25NmLineWidth;
            circle25NmLine.endWidth = circle25NmLineWidth;
            circle25NmLine.numCornerVertices = 4;
            circle25NmLine.numCapVertices = 4;

            // 3. Build Dedicated +5 NM Buffer Circle Line (White Line)
            GameObject bufferObj = new GameObject("Slide04_5NM_BufferCircle");
            bufferObj.transform.SetParent(slide04Root.transform, false);
            buffer5NmLine = bufferObj.AddComponent<LineRenderer>();
            buffer5NmLine.material = CreateLineMaterial(buffer5NmColor, false);
            buffer5NmLine.startColor = buffer5NmColor;
            buffer5NmLine.endColor = buffer5NmColor;
            buffer5NmLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            buffer5NmLine.receiveShadows = false;
            buffer5NmLine.useWorldSpace = true;
            buffer5NmLine.startWidth = buffer5NmLineWidth;
            buffer5NmLine.endWidth = buffer5NmLineWidth;
            buffer5NmLine.numCornerVertices = 4;
            buffer5NmLine.numCapVertices = 4;

            UpdateDioramaVisuals();
            Update25NmCircle(1f);
            Update5NmBufferCircle(1f);
        }

        public void EnsureCircleLinesExist()
        {
            if (slide04Root == null) return;

            if (radius25NmLine == null)
            {
                Transform t = slide04Root.transform.Find("Slide04_25NM_RadiusLine");
                if (t != null) radius25NmLine = t.GetComponent<LineRenderer>();
            }
            if (circle25NmLine == null)
            {
                Transform t = slide04Root.transform.Find("Slide04_25NM_BoundaryCircle");
                if (t != null) circle25NmLine = t.GetComponent<LineRenderer>();
            }
            if (buffer5NmLine == null)
            {
                Transform t = slide04Root.transform.Find("Slide04_5NM_BufferCircle");
                if (t != null)
                {
                    buffer5NmLine = t.GetComponent<LineRenderer>();
                }
                else
                {
                    GameObject bufferObj = new GameObject("Slide04_5NM_BufferCircle");
                    bufferObj.transform.SetParent(slide04Root.transform, false);
                    buffer5NmLine = bufferObj.AddComponent<LineRenderer>();
                    buffer5NmLine.material = CreateLineMaterial(buffer5NmColor, false);
                    buffer5NmLine.startColor = buffer5NmColor;
                    buffer5NmLine.endColor = buffer5NmColor;
                    buffer5NmLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    buffer5NmLine.receiveShadows = false;
                    buffer5NmLine.useWorldSpace = true;
                    buffer5NmLine.startWidth = buffer5NmLineWidth;
                    buffer5NmLine.endWidth = buffer5NmLineWidth;
                    buffer5NmLine.numCornerVertices = 4;
                    buffer5NmLine.numCapVertices = 4;
                }
            }
        }

        public void Update25NmCircle(float drawProgress = 1f)
        {
            if (circle25NmLine == null) EnsureCircleLinesExist();
            if (circle25NmLine == null) return;

            if (drawProgress <= 0.0001f)
            {
                circle25NmLine.positionCount = 0;
                return;
            }

            Vector3 center = GetVorCenterPosition();
            float swHeight = GetSectorVisualPlaneAltitude(2) + 25f; // Floating right above SW ceiling

            int totalSegments = 120;
            int activeSegments = Mathf.Clamp(Mathf.RoundToInt(totalSegments * drawProgress), 2, totalSegments);

            circle25NmLine.positionCount = activeSegments + (drawProgress >= 0.999f ? 1 : 0);
            circle25NmLine.loop = (drawProgress >= 0.999f);

            for (int i = 0; i < activeSegments; i++)
            {
                float angle = (float)i / totalSegments * 360f;
                Vector3 pt = GetPointFromBearing(center, angle, radiusWorldUnits, swHeight);
                circle25NmLine.SetPosition(i, pt);
            }

            if (drawProgress >= 0.999f)
            {
                Vector3 firstPt = GetPointFromBearing(center, 0f, radiusWorldUnits, swHeight);
                circle25NmLine.SetPosition(activeSegments, firstPt);
            }
        }

        public void Update5NmBufferCircle(float drawProgress = 1f)
        {
            if (buffer5NmLine == null) EnsureCircleLinesExist();
            if (buffer5NmLine == null) return;

            if (drawProgress <= 0.0001f)
            {
                buffer5NmLine.positionCount = 0;
                return;
            }

            Vector3 center = GetVorCenterPosition();
            float swHeight = GetSectorVisualPlaneAltitude(2) + 25f; // Floating right above SW ceiling
            float bufferRadius = radiusWorldUnits + buffer5NmWorldUnits; // 25 NM + 5 NM = 30 NM

            int totalSegments = 140;
            int activeSegments = Mathf.Clamp(Mathf.RoundToInt(totalSegments * drawProgress), 2, totalSegments);

            buffer5NmLine.positionCount = activeSegments + (drawProgress >= 0.999f ? 1 : 0);
            buffer5NmLine.loop = (drawProgress >= 0.999f);

            for (int i = 0; i < activeSegments; i++)
            {
                float angle = (float)i / totalSegments * 360f;
                Vector3 pt = GetPointFromBearing(center, angle, bufferRadius, swHeight);
                buffer5NmLine.SetPosition(i, pt);
            }

            if (drawProgress >= 0.999f)
            {
                Vector3 firstPt = GetPointFromBearing(center, 0f, bufferRadius, swHeight);
                buffer5NmLine.SetPosition(activeSegments, firstPt);
            }
        }

        private SectorVisualData CreateSectorWedgeVisual(int sectorIndex)
        {
            SectorVisualData data = new SectorVisualData();

            GameObject secObj = new GameObject($"Sector_{GetSectorAcronym(sectorIndex)}_Wedge");
            secObj.transform.SetParent(slide04Root.transform, false);
            data.rootObj = secObj;

            // 1. Procedural 3D Fan Mesh (Cake top plane)
            GameObject planeObj = new GameObject("Cake_TopPlane");
            planeObj.transform.SetParent(secObj.transform, false);
            data.planeFilter = planeObj.AddComponent<MeshFilter>();
            data.planeRenderer = planeObj.AddComponent<MeshRenderer>();
            data.planeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            data.planeRenderer.receiveShadows = false;
            data.planeRenderer.material = CreateTransparentUnlitMaterial(SectorColors[sectorIndex]);

            // 2. Arc Outline LineRenderer
            data.arcLine = CreateLineObject(secObj.transform, "Arc_BoundaryLine", SectorColors[sectorIndex]);
            data.arcLine.useWorldSpace = true;
            data.arcLine.loop = false;

            // 3. Radial Boundary Line A
            data.radialLineA = CreateLineObject(secObj.transform, "Radial_Line_Start", SectorColors[sectorIndex]);
            data.radialLineA.useWorldSpace = true;

            // 4. Radial Boundary Line B
            data.radialLineB = CreateLineObject(secObj.transform, "Radial_Line_End", SectorColors[sectorIndex]);
            data.radialLineB.useWorldSpace = true;

            // 5. Controlling Obstacle Pillar & MOC Clearance Line (1,000 FT Line Peak-Only)
            data.clearancePillarLine = CreateLineObject(secObj.transform, "Obstacle_MOC_Pillar", Color.white, true);
            data.clearancePillarLine.useWorldSpace = true;

            return data;
        }

        private LineRenderer CreateLineObject(Transform parent, string name, Color color, bool isGlow = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.material = CreateLineMaterial(color, isGlow);
            lr.startColor = color;
            lr.endColor = color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCornerVertices = 4;
            lr.numCapVertices = 4;
            return lr;
        }

        private Material CreateLineMaterial(Color color, bool isGlow = false)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            Material mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", isGlow ? color * 2.0f : color);
                mat.EnableKeyword("_EMISSION");
            }
            return mat;
        }

        private Material CreateTransparentUnlitMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            Material mat = new Material(shader);
            mat.SetFloat("_Surface", 1);
            mat.SetFloat("_Blend", 0);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            return mat;
        }

        private void SetSectorClearanceProgress(int sectorIndex, float progress)
        {
            if (sectorVisuals != null && sectorIndex >= 0 && sectorIndex < sectorVisuals.Length && sectorVisuals[sectorIndex] != null)
            {
                sectorVisuals[sectorIndex].clearanceProgress = Mathf.Clamp01(progress);
                UpdateDioramaVisuals();
            }
        }

        public void UpdateDioramaVisuals()
        {
            if (sectorVisuals == null || sectorVisuals[0] == null) return;

            Vector3 center = GetVorCenterPosition();
            float currentRadius = radiusWorldUnits;
            int arcSegments = 24;

            for (int i = 0; i < 4; i++)
            {
                SectorVisualData sec = sectorVisuals[i];
                if (sec == null) continue;

                bool isActive = (i == activeSectorIndex);
                Color baseColor = SectorColors[i];

                sec.obstacleWorldPos = GetBuildingWorldPos(i);

                // 1. Calculate obstacle peak in 3D world space
                float peakY = CalculateBuildingPeak(i);
                Vector3 obsPeak = (i == 2 && GetMountainPeakTransform() != null)
                    ? GetMountainPeakTransform().position
                    : new Vector3(sec.obstacleWorldPos.x, peakY, sec.obstacleWorldPos.z);

                sec.peakHeight = obsPeak.y;

                // 2. 1,000 FT Clearance MOC top (strictly 1,000 FT = 304.8 units above peak)
                Vector3 mocTop = obsPeak + Vector3.up * pillarHeightWorldUnits;

                // 3. Sector MSA plane MUST sit directly at/above the white clearance line (mocTop.y)!
                float msa = mocTop.y + GetSectorHeightOffset(i);
                sec.msaAltitude = msa;

                float startBearing = i * 90f;
                float endBearing = (i + 1) * 90f;

                float lineWidth = isOverviewMode ? (activeBoundaryLineWidth * 0.70f) : (isActive ? activeBoundaryLineWidth : inactiveBoundaryLineWidth);

                // Radial Line A
                Vector3 startPerimeterPoint = GetPointFromBearing(center, startBearing, currentRadius, msa);
                Vector3 centerAtMsa = new Vector3(center.x, msa, center.z);
                sec.radialLineA.positionCount = 2;
                sec.radialLineA.SetPosition(0, centerAtMsa);
                sec.radialLineA.SetPosition(1, startPerimeterPoint);
                sec.radialLineA.startWidth = lineWidth;
                sec.radialLineA.endWidth = lineWidth;
                Color radialColor = baseColor;
                radialColor.a = isOverviewMode ? 0.75f : (isActive ? 1.0f : 0.35f);
                sec.radialLineA.material.color = radialColor;
                sec.radialLineA.startColor = radialColor;
                sec.radialLineA.endColor = radialColor;

                // Radial Line B
                Vector3 endPerimeterPoint = GetPointFromBearing(center, endBearing, currentRadius, msa);
                sec.radialLineB.positionCount = 2;
                sec.radialLineB.SetPosition(0, centerAtMsa);
                sec.radialLineB.SetPosition(1, endPerimeterPoint);
                sec.radialLineB.startWidth = lineWidth;
                sec.radialLineB.endWidth = lineWidth;
                sec.radialLineB.material.color = radialColor;
                sec.radialLineB.startColor = radialColor;
                sec.radialLineB.endColor = radialColor;

                // Arc Line
                sec.arcLine.positionCount = arcSegments + 1;
                sec.arcLine.startWidth = lineWidth;
                sec.arcLine.endWidth = lineWidth;
                sec.arcLine.material.color = radialColor;
                sec.arcLine.startColor = radialColor;
                sec.arcLine.endColor = radialColor;

                List<Vector3> meshVertices = new List<Vector3>();
                meshVertices.Add(centerAtMsa);

                for (int s = 0; s <= arcSegments; s++)
                {
                    float bearing = Mathf.Lerp(startBearing, endBearing, (float)s / arcSegments);
                    Vector3 pt = GetPointFromBearing(center, bearing, currentRadius, msa);
                    sec.arcLine.SetPosition(s, pt);
                    meshVertices.Add(pt);
                }

                // 4. Procedural Top Plane Mesh (Sits exactly at/above the top of the white line!)
                UpdateSectorMesh(sec.planeFilter, meshVertices);

                // Plane color alpha
                Color planeCol = baseColor;
                planeCol.a = isOverviewMode ? 0.18f : (isActive ? 0.32f : 0.08f);
                sec.planeRenderer.material.color = planeCol;
                if (sec.planeRenderer.material.HasProperty("_BaseColor"))
                    sec.planeRenderer.material.SetColor("_BaseColor", planeCol);

                // 5. Obstacle Pillar & Animated MOC Marker (1,000 FT Line Peak-Only!)
                Vector3 currentMocPos = Vector3.Lerp(obsPeak, mocTop, sec.clearanceProgress);

                sec.clearancePillarLine.positionCount = 2;
                sec.clearancePillarLine.SetPosition(0, obsPeak);
                sec.clearancePillarLine.SetPosition(1, currentMocPos);

                sec.clearancePillarLine.startWidth = isActive ? 16f : 6f;
                sec.clearancePillarLine.endWidth = isActive ? 16f : 6f;
                Color pillarCol = isActive ? Color.white : new Color(1f, 1f, 1f, 0.40f);
                sec.clearancePillarLine.material.color = pillarCol;
                sec.clearancePillarLine.startColor = pillarCol;
                sec.clearancePillarLine.endColor = pillarCol;
                if (sec.clearancePillarLine.material.HasProperty("_BaseColor"))
                    sec.clearancePillarLine.material.SetColor("_BaseColor", pillarCol);

                if (sec.racetrackPathLine != null)
                {
                    sec.racetrackPathLine.gameObject.SetActive(false);
                }
            }
        }

        private void UpdateSectorMesh(MeshFilter mf, List<Vector3> worldPoints)
        {
            if (mf == null || worldPoints.Count < 3) return;

            Mesh mesh = mf.sharedMesh;
            if (mesh == null)
            {
                mesh = new Mesh();
                mesh.name = "SectorWedgeMesh";
                mf.sharedMesh = mesh;
            }
            mesh.Clear();

            Transform parent = mf.transform;
            Vector3[] localVerts = new Vector3[worldPoints.Count];
            for (int p = 0; p < worldPoints.Count; p++)
            {
                localVerts[p] = parent.InverseTransformPoint(worldPoints[p]);
            }

            List<int> triangles = new List<int>();
            int segCount = worldPoints.Count - 1;
            for (int s = 1; s < segCount; s++)
            {
                triangles.Add(0);
                triangles.Add(s);
                triangles.Add(s + 1);

                triangles.Add(0);
                triangles.Add(s + 1);
                triangles.Add(s);
            }

            mesh.vertices = localVerts;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        #endregion

        #region Sharp UI Overlay Callout Card

        private GameObject FindUIObjectInScene(string objName)
        {
            var allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
            foreach (var t in allTransforms)
            {
                if (t != null && t.gameObject.scene.isLoaded && t.gameObject.name == objName)
                {
                    return t.gameObject;
                }
            }
            return null;
        }

        private void BindCalloutCardChildren()
        {
            if (calloutCardRoot == null) return;

            if (calloutCanvasGroup == null) calloutCanvasGroup = calloutCardRoot.GetComponent<CanvasGroup>();
            if (calloutCanvasGroup == null) calloutCanvasGroup = calloutCardRoot.AddComponent<CanvasGroup>();
            calloutCanvasGroup.ignoreParentGroups = true;
            calloutCanvasGroup.blocksRaycasts = false;

            if (calloutBadgeText == null)
                calloutBadgeText = calloutCardRoot.transform.Find("BadgeText")?.GetComponent<TextMeshProUGUI>();
            if (calloutHeaderText == null)
                calloutHeaderText = calloutCardRoot.transform.Find("HeaderText")?.GetComponent<TextMeshProUGUI>();
            if (calloutDetailText == null)
                calloutDetailText = calloutCardRoot.transform.Find("DetailText")?.GetComponent<TextMeshProUGUI>();
            if (calloutAccentBar == null)
                calloutAccentBar = calloutCardRoot.transform.Find("AccentBar")?.GetComponent<Image>();

            if (calloutBadgeText == null || calloutHeaderText == null || calloutDetailText == null || calloutAccentBar == null)
            {
                foreach (var t in calloutCardRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (calloutBadgeText == null && t.name == "BadgeText") calloutBadgeText = t.GetComponent<TextMeshProUGUI>();
                    else if (calloutHeaderText == null && t.name == "HeaderText") calloutHeaderText = t.GetComponent<TextMeshProUGUI>();
                    else if (calloutDetailText == null && t.name == "DetailText") calloutDetailText = t.GetComponent<TextMeshProUGUI>();
                    else if (calloutAccentBar == null && t.name == "AccentBar") calloutAccentBar = t.GetComponent<Image>();
                }
            }
        }

        private void EnsureCalloutCardUIExists()
        {
            if (calloutCardRoot != null)
            {
                BindCalloutCardChildren();
                return;
            }

            // Check if Slide04_CalloutCard already exists anywhere out in the hierarchy
            GameObject existingObj = FindUIObjectInScene("Slide04_CalloutCard");
            if (existingObj != null)
            {
                calloutCardRoot = existingObj;
                BindCalloutCardChildren();
                return;
            }

            Canvas targetCanvas = null;
            var canvases = Resources.FindObjectsOfTypeAll<Canvas>();
            foreach (var c in canvases)
            {
                if (c.gameObject.scene.isLoaded && c.isRootCanvas && c.name == "Canvas Screen Space")
                {
                    targetCanvas = c;
                    break;
                }
            }
            if (targetCanvas == null)
            {
                foreach (var c in canvases)
                {
                    if (c.gameObject.scene.isLoaded && c.isRootCanvas && c.gameObject.activeInHierarchy && c.name.Contains("ModuleUI"))
                    {
                        targetCanvas = c;
                        break;
                    }
                }
            }
            if (targetCanvas == null && canvases.Length > 0)
            {
                foreach (var c in canvases)
                {
                    if (c.gameObject.scene.isLoaded && c.renderMode == RenderMode.ScreenSpaceOverlay)
                    {
                        targetCanvas = c;
                        break;
                    }
                }
            }

            if (targetCanvas == null) return;

            // Check if existing
            Transform existing = targetCanvas.transform.Find("Slide04_CalloutCard");
            if (existing != null)
            {
                calloutCardRoot = existing.gameObject;
                calloutCanvasGroup = calloutCardRoot.GetComponent<CanvasGroup>();
                calloutBadgeText = calloutCardRoot.transform.Find("BadgeText")?.GetComponent<TextMeshProUGUI>();
                calloutHeaderText = calloutCardRoot.transform.Find("HeaderText")?.GetComponent<TextMeshProUGUI>();
                calloutDetailText = calloutCardRoot.transform.Find("DetailText")?.GetComponent<TextMeshProUGUI>();
                calloutAccentBar = calloutCardRoot.transform.Find("AccentBar")?.GetComponent<Image>();
                return;
            }

            // Create new Callout Card Panel
            calloutCardRoot = new GameObject("Slide04_CalloutCard");
            calloutCardRoot.transform.SetParent(targetCanvas.transform, false);

            RectTransform rt = calloutCardRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -80f);
            rt.sizeDelta = new Vector2(620f, 115f);

            Image bg = calloutCardRoot.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.08f, 0.15f, 0.90f);
            bg.raycastTarget = false;

            calloutCanvasGroup = calloutCardRoot.AddComponent<CanvasGroup>();
            calloutCanvasGroup.interactable = false;
            calloutCanvasGroup.blocksRaycasts = false;

            // Accent Bar (left strip)
            GameObject barObj = new GameObject("AccentBar");
            barObj.transform.SetParent(calloutCardRoot.transform, false);
            RectTransform barRt = barObj.AddComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 0f);
            barRt.anchorMax = new Vector2(0f, 1f);
            barRt.pivot = new Vector2(0f, 0.5f);
            barRt.anchoredPosition = Vector2.zero;
            barRt.sizeDelta = new Vector2(6f, 0f);
            calloutAccentBar = barObj.AddComponent<Image>();
            calloutAccentBar.color = circle25NmColor;
            calloutAccentBar.raycastTarget = false;

            // Badge Text
            GameObject badgeObj = new GameObject("BadgeText");
            badgeObj.transform.SetParent(calloutCardRoot.transform, false);
            RectTransform bRt = badgeObj.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 1f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.pivot = new Vector2(0f, 1f);
            bRt.anchoredPosition = new Vector2(24f, -14f);
            bRt.sizeDelta = new Vector2(-40f, 22f);
            calloutBadgeText = badgeObj.AddComponent<TextMeshProUGUI>();
            calloutBadgeText.fontSize = 12f;
            calloutBadgeText.fontStyle = FontStyles.Bold;
            calloutBadgeText.color = circle25NmColor;
            calloutBadgeText.alignment = TextAlignmentOptions.Left;
            calloutBadgeText.raycastTarget = false;

            // Header Text
            GameObject headerObj = new GameObject("HeaderText");
            headerObj.transform.SetParent(calloutCardRoot.transform, false);
            RectTransform hRt = headerObj.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0f, 1f);
            hRt.anchoredPosition = new Vector2(24f, -38f);
            hRt.sizeDelta = new Vector2(-40f, 32f);
            calloutHeaderText = headerObj.AddComponent<TextMeshProUGUI>();
            calloutHeaderText.fontSize = 19f;
            calloutHeaderText.fontStyle = FontStyles.Bold;
            calloutHeaderText.color = Color.white;
            calloutHeaderText.alignment = TextAlignmentOptions.Left;
            calloutHeaderText.raycastTarget = false;

            // Detail Text
            GameObject detailObj = new GameObject("DetailText");
            detailObj.transform.SetParent(calloutCardRoot.transform, false);
            RectTransform dRt = detailObj.AddComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 0f);
            dRt.anchorMax = new Vector2(1f, 0f);
            dRt.pivot = new Vector2(0f, 0f);
            dRt.anchoredPosition = new Vector2(24f, 14f);
            dRt.sizeDelta = new Vector2(-40f, 26f);
            calloutDetailText = detailObj.AddComponent<TextMeshProUGUI>();
            calloutDetailText.fontSize = 13.5f;
            calloutDetailText.color = new Color(0.75f, 0.85f, 0.95f, 0.95f);
            calloutDetailText.alignment = TextAlignmentOptions.Left;
            calloutDetailText.raycastTarget = false;
        }

        public void ShowCalloutCard(string badge, string header, string detail, Color accent)
        {
            if (!isSlide04Active)
            {
                HideCalloutCard();
                return;
            }
            EnsureCalloutCardUIExists();
            if (calloutCardRoot == null) return;

            calloutCardRoot.SetActive(true);
            calloutCardRoot.transform.SetAsLastSibling();

            for (int i = 0; i < calloutCardRoot.transform.childCount; i++)
            {
                calloutCardRoot.transform.GetChild(i).gameObject.SetActive(true);
            }

            if (calloutBadgeText != null) { calloutBadgeText.text = badge; calloutBadgeText.color = accent; }
            if (calloutHeaderText != null) { calloutHeaderText.text = header; }
            if (calloutDetailText != null) { calloutDetailText.text = detail; }
            if (calloutAccentBar != null) { calloutAccentBar.color = accent; }
            if (calloutCanvasGroup != null)
            {
                calloutCanvasGroup.ignoreParentGroups = true;
                calloutCanvasGroup.alpha = 1f;
                calloutCanvasGroup.blocksRaycasts = false;
            }
        }

        public void HideCalloutCard()
        {
            if (calloutCardRoot != null)
            {
                calloutCardRoot.SetActive(false);
            }
        }

        #endregion

        #region Coordinate Geometry & Obstacle Lookup

        public Vector3 GetVorCenterPosition()
        {
            if (vorStation != null) return vorStation.position;
            return slide04VorPos;
        }

        public Transform GetMountainPeakTransform()
        {
            if (mountainPeakTransform != null) return mountainPeakTransform;

            if (buildingSW != null)
            {
                Transform p = buildingSW.transform.Find("Peak");
                if (p != null) { mountainPeakTransform = p; return p; }
                p = FindInChildren(buildingSW.transform, "Peak");
                if (p != null) { mountainPeakTransform = p; return p; }
            }

            GameObject peakGo = FindGameObjectEvenIfInactive("Peak");
            if (peakGo != null)
            {
                mountainPeakTransform = peakGo.transform;
                return mountainPeakTransform;
            }

            return null;
        }

        public float CalculateBuildingPeak(int sectorIndex)
        {
            if (mocFeet > 0.01f) mocWorldUnits = mocFeet / 3.28084f;
            if (uniformPillarHeight) pillarHeightWorldUnits = mocWorldUnits;

            float feet = 1200f;
            switch (sectorIndex)
            {
                case 0: feet = peakFeetNE; if (manualPeakHeightNE > 0.01f) return manualPeakHeightNE; break;
                case 1: feet = peakFeetSE; if (manualPeakHeightSE > 0.01f) return manualPeakHeightSE; break;
                case 2: feet = peakFeetSW; if (manualPeakHeightSW > 0.01f) return manualPeakHeightSW; break;
                case 3: feet = peakFeetNW; if (manualPeakHeightNW > 0.01f) return manualPeakHeightNW; break;
            }
            return feet / 3.28084f; // Convert exact feet to world units
        }

        public float GetSectorHeightOffset(int sectorIndex)
        {
            switch (sectorIndex)
            {
                case 0: return heightOffsetNE;
                case 1: return heightOffsetSE;
                case 2: return heightOffsetSW;
                case 3: return heightOffsetNW;
                default: return 0f;
            }
        }

        private Vector3 GetBuildingWorldPos(int sectorIndex)
        {
            if (sectorIndex == 2)
            {
                Transform peakTr = GetMountainPeakTransform();
                if (peakTr != null)
                {
                    return peakTr.position;
                }
            }

            GameObject bObj = null;
            switch (sectorIndex)
            {
                case 0: bObj = buildingNE; break;
                case 1: bObj = buildingSE; break;
                case 2: bObj = buildingSW; break;
                case 3: bObj = buildingNW; break;
            }
            return (bObj != null) ? bObj.transform.position : GetVorCenterPosition();
        }

        public Vector3 GetPointFromBearing(Vector3 center, float bearingDeg, float dist, float yAltitude)
        {
            float rad = bearingDeg * Mathf.Deg2Rad;
            float dx = -dist * Mathf.Cos(rad);
            float dz = dist * Mathf.Sin(rad);
            return new Vector3(center.x + dx, yAltitude, center.z + dz);
        }

        /// <summary>
        /// Returns the exact 3D world space altitude of the sector wedge cake plane.
        /// Guaranteed to sit directly at/above the top of the 1,000 FT white clearance line.
        /// </summary>
        public float GetSectorVisualPlaneAltitude(int index)
        {
            if (sectorVisuals != null && index >= 0 && index < sectorVisuals.Length && sectorVisuals[index] != null)
            {
                return sectorVisuals[index].msaAltitude;
            }
            if (index == 2 && GetMountainPeakTransform() != null)
            {
                return GetMountainPeakTransform().position.y + mocWorldUnits + heightOffsetSW;
            }
            return CalculateBuildingPeak(index) + mocWorldUnits + GetSectorHeightOffset(index);
        }

        public float GetSectorPeakHeight(int index)
        {
            return GetSectorDisplayPeakFeet(index) / 3.28084f;
        }

        public float GetSectorMSAAltitude(int index)
        {
            return GetSectorDisplayMSAFeet(index) / 3.28084f;
        }

        public float GetSectorDisplayPeakFeet(int index)
        {
            switch (index)
            {
                case 0: return peakFeetNE;
                case 1: return peakFeetSE;
                case 2: return peakFeetSW;
                case 3: return peakFeetNW;
                default: return 1200f;
            }
        }

        public float GetSectorDisplayMSAFeet(int index)
        {
            // ICAO Doc 8168 (PANS-OPS): round MSA up to the next 100 ft increment
            float rawMsa = GetSectorDisplayPeakFeet(index) + mocFeet;
            return Mathf.Ceil(rawMsa / 100f) * 100f;
        }

        public string GetSectorName(int index)
        {
            return SectorNames[Mathf.Clamp(index, 0, 3)];
        }

        public Color GetSectorColor(int index)
        {
            return SectorColors[Mathf.Clamp(index, 0, 3)];
        }

        public string GetSectorObstacleName(int index)
        {
            string raw;
            switch (index)
            {
                case 0: raw = buildingNE != null ? buildingNE.name : "North-East Building"; break;
                case 1: raw = buildingSE != null ? buildingSE.name : "South-East Building"; break;
                case 2: raw = "Mountain Peak"; break;
                case 3: raw = buildingNW != null ? buildingNW.name : "North-West Building"; break;
                default: raw = "Controlling Obstacle"; break;
            }
            return raw.Replace("_", " ");
        }

        private string GetSectorAcronym(int index)
        {
            switch (index)
            {
                case 0: return "NE";
                case 1: return "SE";
                case 2: return "SW";
                case 3: return "NW";
                default: return "NE";
            }
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        #endregion

        #region Racetrack Flight Procedure

        public List<Vector3> CalculateRacetrackPoints(int sectorIndex, int arcSubdivisions = 24)
        {
            List<Vector3> points = new List<Vector3>();
            float msa = GetSectorVisualPlaneAltitude(sectorIndex);
            float flightY = msa + racetrackAltitudeOffset;

            float L = racetrackLegLength;
            float r = racetrackTurnRadius;

            Vector3 center = GetVorCenterPosition();
            float midBearing = sectorIndex * 90f + 45f;
            Vector3 patternCenter = GetPointFromBearing(center, midBearing, radiusWorldUnits * 0.55f, flightY);

            Vector3 fwdPt = GetPointFromBearing(center, midBearing + 5f, radiusWorldUnits * 0.55f, flightY);
            Vector3 fwdDir = (fwdPt - patternCenter);
            fwdDir.y = 0f;
            fwdDir = fwdDir.normalized;

            Vector3 rightDir = Vector3.Cross(Vector3.up, fwdDir);
            rightDir.y = 0f;
            rightDir = rightDir.normalized;

            // Inbound Straight
            points.Add(patternCenter - (fwdDir * (L * 0.5f)) - (rightDir * r));
            points.Add(patternCenter + (fwdDir * (L * 0.5f)) - (rightDir * r));

            // Turn 1
            Vector3 turnCenter1 = patternCenter + (fwdDir * (L * 0.5f));
            for (int k = 0; k <= arcSubdivisions; k++)
            {
                float ang = -Mathf.PI * 0.5f + (Mathf.PI * (float)k / arcSubdivisions);
                Vector3 p = turnCenter1 + (rightDir * (r * Mathf.Sin(ang))) + (fwdDir * (r * Mathf.Cos(ang)));
                p.y = flightY;
                points.Add(p);
            }

            // Outbound Straight
            points.Add(patternCenter + (fwdDir * (L * 0.5f)) + (rightDir * r));
            points.Add(patternCenter - (fwdDir * (L * 0.5f)) + (rightDir * r));

            // Turn 2
            Vector3 turnCenter2 = patternCenter - (fwdDir * (L * 0.5f));
            for (int k = 0; k <= arcSubdivisions; k++)
            {
                float ang = Mathf.PI * 0.5f + (Mathf.PI * (float)k / arcSubdivisions);
                Vector3 p = turnCenter2 + (rightDir * (r * Mathf.Sin(ang))) + (fwdDir * (r * Mathf.Cos(ang)));
                p.y = flightY;
                points.Add(p);
            }

            return points;
        }

        private void UpdateSectorOrbitFlight()
        {
            if (aircraftSlide04 == null) return;

            float r = Mathf.Max(100f, aircraftOrbitRadius);
            float speedUnitsPerSec = racetrackSpeedKnots * 0.514444f * 0.1f * racetrackSpeedMultiplier * 10f;
            float omegaDeg = (speedUnitsPerSec / r) * Mathf.Rad2Deg;

            if (!isPaused)
            {
                orbitBearingDeg += omegaDeg * Time.deltaTime;
            }

            float flightY;
            if (isOverviewMode)
            {
                orbitBearingDeg = Mathf.Repeat(orbitBearingDeg, 360f);
                flightY = GetSectorVisualPlaneAltitude(2) + racetrackAltitudeOffset;
            }
            else
            {
                float startBearing = activeSectorIndex * 90f;
                orbitBearingDeg = startBearing + Mathf.Repeat(orbitBearingDeg - startBearing, 90f);
                flightY = GetSectorVisualPlaneAltitude(activeSectorIndex) + racetrackAltitudeOffset;
            }

            Vector3 center = GetVorCenterPosition();
            Vector3 planePos = GetPointFromBearing(center, orbitBearingDeg, r, flightY);
            aircraftSlide04.transform.position = planePos;

            float rad = orbitBearingDeg * Mathf.Deg2Rad;
            Vector3 tangentDir = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad)).normalized;
            Vector3 toCenter = center - planePos;
            toCenter.y = 0f;
            if (toCenter.sqrMagnitude > 0.001f)
            {
                toCenter.Normalize();
                currentOrbitOutward = -toCenter;
            }

            Vector3 upVector = Vector3.up;
            if (Mathf.Abs(racetrackBankAngle) > 0.01f && toCenter.sqrMagnitude > 0.001f)
            {
                float bankRad = racetrackBankAngle * Mathf.Deg2Rad;
                upVector = (Vector3.up * Mathf.Cos(bankRad) + toCenter * Mathf.Sin(bankRad)).normalized;
            }

            if (tangentDir.sqrMagnitude > 0.001f)
            {
                Quaternion flightLook = Quaternion.LookRotation(tangentDir, upVector);
                aircraftSlide04.transform.rotation = flightLook * Quaternion.Euler(aircraftEulerOffset);
            }
        }

        #endregion

        #region Scene Reference Finding & Badges

        public void FindSceneReferences()
        {
            if (slide043DAssets == null)
            {
                slide043DAssets = FindGameObjectEvenIfInactive("3D Assets_for_slide04_only") ?? GameObject.Find("3D Assets_for_slide04_only");
            }

            if (original3DAssets == null)
            {
                original3DAssets = FindGameObjectEvenIfInactive("3D Assets (1)") ?? FindGameObjectEvenIfInactive("3D Assets");
            }

            if (assetsRoot == null)
            {
                if (slide043DAssets != null) assetsRoot = slide043DAssets.transform;
                else if (original3DAssets != null) assetsRoot = original3DAssets.transform;
            }

            if (runwayRoot == null)
            {
                var go = GameObject.Find("CAT2 Runway-3") ?? GameObject.Find("CAT2 Runway-2");
                if (go != null) runwayRoot = go.transform;
            }

            if (vorStation == null)
            {
                var go = GameObject.Find("VHP1 (1)") ?? GameObject.Find("VHP1");
                if (go != null) vorStation = go.transform;
            }

            if (buildingNE == null && !hasAttemptedSceneRefScan) buildingNE = FindGameObjectEvenIfInactive("North_east_building");
            if (buildingSE == null && !hasAttemptedSceneRefScan) buildingSE = FindGameObjectEvenIfInactive("South_east_building");
            if (buildingSW == null && !hasAttemptedSceneRefScan)
            {
                // Prefer the user's recently added mountain model for SW!
                buildingSW = FindGameObjectEvenIfInactive("mountain");
                if (buildingSW == null) buildingSW = FindGameObjectEvenIfInactive("South_west_building");
            }
            if (buildingNW == null && !hasAttemptedSceneRefScan) buildingNW = FindGameObjectEvenIfInactive("North_west_building");
            hasAttemptedSceneRefScan = true;

            // Look up Peak child directly
            GetMountainPeakTransform();

            if (slide01And02Aircraft == null)
            {
                slide01And02Aircraft = GameObject.Find("Low Poly Filler Flight");
            }

            EnsureSlide04AircraftExists();
            FindWorldSpaceImages();
        }

        public void FindWorldSpaceImages()
        {
            if (worldSpaceImagesRoot == null)
            {
                worldSpaceImagesRoot = FindGameObjectEvenIfInactive("Slide04_world_space_images") ??
                                       FindGameObjectEvenIfInactive("Slide04_World_Space_Images");
            }

            if (worldSpaceImagesRoot != null)
            {
                if (badgeNE == null) { Transform t = worldSpaceImagesRoot.transform.Find("NE"); if (t != null) badgeNE = t.gameObject; }
                if (badgeSE == null) { Transform t = worldSpaceImagesRoot.transform.Find("SE"); if (t != null) badgeSE = t.gameObject; }
                if (badgeSW == null) { Transform t = worldSpaceImagesRoot.transform.Find("SW"); if (t != null) badgeSW = t.gameObject; }
                if (badgeNW == null) { Transform t = worldSpaceImagesRoot.transform.Find("NW"); if (t != null) badgeNW = t.gameObject; }
            }
        }

        public void UpdateWorldSpaceBadges()
        {
            if (worldSpaceImagesRoot == null) FindWorldSpaceImages();
            if (worldSpaceImagesRoot != null) worldSpaceImagesRoot.SetActive(isSlide04Active);

            if (!isSlide04Active) return;

            if (badgeNE != null) badgeNE.SetActive(isOverviewMode || activeSectorIndex == 0);
            if (badgeSE != null) badgeSE.SetActive(isOverviewMode || activeSectorIndex == 1);
            if (badgeSW != null) badgeSW.SetActive(isOverviewMode || activeSectorIndex == 2);
            if (badgeNW != null) badgeNW.SetActive(isOverviewMode || activeSectorIndex == 3);
        }

        private void EnsureSlide04AircraftExists()
        {
            Vector3 targetScale = (aircraftScaleMultiplier > 0.01f)
                ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                : aircraftScale;

            if (aircraftSlide04 != null)
            {
                aircraftSlide04.transform.localScale = targetScale;
                return;
            }

            var existing = GameObject.Find("Low Poly Filler Flight_for_slide_04");
            if (existing != null)
            {
                aircraftSlide04 = existing;
                aircraftSlide04.transform.localScale = targetScale;
                return;
            }

            GameObject template = GameObject.Find("Low Poly Filler Flight_ for_slide_03") ?? GameObject.Find("Low Poly Filler Flight");
            if (template != null)
            {
                aircraftSlide04 = Instantiate(template);
                aircraftSlide04.name = "Low Poly Filler Flight_for_slide_04";
                aircraftSlide04.transform.localScale = targetScale;
                aircraftSlide04.SetActive(false);
            }
        }

        private void ApplyDioramaScaling(bool forSlide04)
        {
            if (forSlide04)
            {
                if (runwayRoot != null)
                {
                    prevRunwayScale = runwayRoot.localScale;
                    runwayRoot.localScale = slide04DioramaScale;
                }
                if (vorStation != null)
                {
                    prevVorPos = vorStation.position;
                    prevVorScale = vorStation.localScale;
                    vorStation.position = slide04VorPos;
                    vorStation.localScale = slide04VorScale;
                }
            }
            else
            {
                if (runwayRoot != null) runwayRoot.localScale = standardDioramaScale;
                if (vorStation != null)
                {
                    vorStation.position = prevVorPos;
                    vorStation.localScale = prevVorScale;
                }
            }
        }

        private GameObject FindGameObjectEvenIfInactive(string name)
        {
            var activeObj = GameObject.Find(name);
            if (activeObj != null) return activeObj;

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.isLoaded)
            {
                var roots = scene.GetRootGameObjects();
                foreach (var root in roots)
                {
                    if (root.name == name) return root;
                    var found = FindInChildren(root.transform, name);
                    if (found != null) return found.gameObject;
                }
            }
            return null;
        }

        private Transform FindInChildren(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == name) return child;
                var found = FindInChildren(child, name);
                if (found != null) return found;
            }
            return null;
        }

        #endregion

        #region Obstacle Pulse Highlight Management

        private class ObstacleRendererData
        {
            public Renderer renderer;
            public Material[] baseMaterials;
            public Material[] pulsedMaterials;
        }

        private List<ObstacleRendererData>[] sectorObstacleRenderers;

        private void InitializeObstaclePulseMaterials()
        {
            if (pulseMaterial == null)
            {
#if UNITY_EDITOR
                pulseMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Project Files/Scripts/MY/Shaders/Pulse.mat");
#endif
            }

            sectorObstacleRenderers = new List<ObstacleRendererData>[4];
            for (int sec = 0; sec < 4; sec++)
            {
                sectorObstacleRenderers[sec] = new List<ObstacleRendererData>();
                GameObject obsObj = GetObstacleObject(sec);
                if (obsObj == null) continue;

                Renderer[] renderers = obsObj.GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers)
                {
                    if (r == null || r is LineRenderer || r is TrailRenderer) continue;

                    var sharedMats = r.sharedMaterials;
                    if (sharedMats == null || sharedMats.Length == 0) continue;

                    Material foundPulse = pulseMaterial;
                    List<Material> baseList = new List<Material>();
                    foreach (var m in sharedMats)
                    {
                        if (m != null && m.name.IndexOf("Pulse", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            foundPulse = m;
                            if (pulseMaterial == null) pulseMaterial = m;
                        }
                        else if (m != null)
                        {
                            baseList.Add(m);
                        }
                    }

                    if (baseList.Count == 0 && sharedMats.Length > 0 && sharedMats[0] != null)
                    {
                        baseList.Add(sharedMats[0]);
                    }

                    List<Material> pulseList = new List<Material>(baseList);
                    if (foundPulse != null)
                    {
                        pulseList.Add(foundPulse);
                    }

                    var data = new ObstacleRendererData
                    {
                        renderer = r,
                        baseMaterials = baseList.ToArray(),
                        pulsedMaterials = pulseList.ToArray()
                    };

                    sectorObstacleRenderers[sec].Add(data);
                }
            }

            DisableAllObstaclePulses();
        }

        private GameObject GetObstacleObject(int sectorIndex)
        {
            FindSceneReferences();
            switch (sectorIndex)
            {
                case 0: return buildingNE;
                case 1: return buildingSE;
                case 2: return buildingSW;
                case 3: return buildingNW;
                default: return null;
            }
        }

        public void SetObstaclePulse(int secIdx, bool enable)
        {
            if (sectorObstacleRenderers == null || sectorObstacleRenderers.Length <= secIdx || sectorObstacleRenderers[secIdx] == null || sectorObstacleRenderers[secIdx].Count == 0)
            {
                InitializeObstaclePulseMaterials();
            }

            if (sectorObstacleRenderers != null && secIdx >= 0 && secIdx < sectorObstacleRenderers.Length)
            {
                var list = sectorObstacleRenderers[secIdx];
                if (list != null)
                {
                    foreach (var item in list)
                    {
                        if (item != null && item.renderer != null)
                        {
                            item.renderer.sharedMaterials = enable ? item.pulsedMaterials : item.baseMaterials;
                        }
                    }
                }
            }
        }

        public void DisableAllObstaclePulses()
        {
            if (sectorObstacleRenderers == null) return;

            for (int sec = 0; sec < sectorObstacleRenderers.Length; sec++)
            {
                var list = sectorObstacleRenderers[sec];
                if (list != null)
                {
                    foreach (var item in list)
                    {
                        if (item != null && item.renderer != null)
                        {
                            item.renderer.sharedMaterials = item.baseMaterials;
                        }
                    }
                }
            }
        }

        #endregion
    }
}
