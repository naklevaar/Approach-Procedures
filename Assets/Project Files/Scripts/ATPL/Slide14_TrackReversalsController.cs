using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace ATPL.Core
{
    public enum Slide14ReversalType
    {
        Turn45_180 = 0,
        Turn80_260 = 1,
        BaseTurn = 2,
        Racetrack = 3
    }

    public enum Slide14AircraftCategory
    {
        CatAB_60s = 0,
        CatCDE_75s = 1
    }

    /// <summary>
    /// Slide 14: Track Reversals & Procedure Turns (ICAO Doc 8168 / Oxford ATPL Chapter 8, Figures 8.17 to 8.23).
    /// Features:
    /// - Progressive Line Drawing: Aircraft moving CREATES the line dynamically in real-time (matching Slide 10 in MainScene).
    /// - Starts directly ABOVE VOR/DME "VHP1 (1)" at an altitude of 2000 FT (Inspector configurable).
    /// - 4 Analytical Procedure Turns (Pure Tangent Geometry with NO S-blends or kinks):
    ///     1. 45°/180° Procedure Turn (45° breakout -> timed leg -> 180° reversal -> intercept -> 45° rollout onto Runway 09)
    ///     2. 80°/260° Procedure Turn (80° breakout -> exact tangent 260° reversal circle rolling out cleanly on Runway 09)
    ///     3. Base Turn / Teardrop (20° outbound divergence leg -> pure rate-one circular teardrop arc rolling out on Runway 09)
    ///     4. Racetrack Pattern (Parallel outbound leg at VOR X=803 -> 180° semicircle -> inbound leg along Runway 09 X=-842)
    /// - True Runway 09 Landing: Inbound descent at 3° CDFA into Runway 09 touchdown (X=-842, Y=148, Z=316) and level rollout to Z=-200.
    /// - High Visibility: Thick line width (16m) and scale 1000 aircraft (matching Slide 01).
    /// </summary>
    public class Slide14_TrackReversalsController : MonoBehaviour
    {
        [Header("Slide 14 Activation State")]
        [SerializeField] private bool isSlide14Active = false;
        public bool IsSlide14Active => isSlide14Active;

        [Header("Active Procedure Mode")]
        [SerializeField] private Slide14ReversalType activeType = Slide14ReversalType.Turn45_180;
        [SerializeField] private Slide14AircraftCategory activeCategory = Slide14AircraftCategory.CatCDE_75s;

        [Header("VOR Overhead Starting Parameters (Inspector Adjustable)")]
        [Tooltip("Starting altitude in FEET above VOR elevation (Default: 1200 FT for a gentle, shallow descent)")]
        [SerializeField] private float vorOverheadAltitudeFeet = 1200.0f;
        [Tooltip("Additional altitude in FEET added to all reversal patterns (Step 13: +2000 FT)")]
        [SerializeField] private float patternExtraAltitudeFeet = 2000.0f;
        public float VorOverheadAltitudeFeet
        {
            get => vorOverheadAltitudeFeet;
            set
            {
                vorOverheadAltitudeFeet = Mathf.Clamp(value, 500f, 10000f);
                if (isSlide14Active)
                {
                    BuildActiveProcedureSpline();
                    ReplayProcedure();
                }
            }
        }

        [Header("Scene Object Links")]
        [Tooltip("VOR/DME facility in the scene (VHP1 (1)). All paths originate above this fix.")]
        [SerializeField] private Transform vorStation;
        [Tooltip("Fallback / Target VOR Position on Runway 09 Centerline ahead of the runway")]
        [SerializeField] private Vector3 defaultVorPos = new Vector3(-842f, 117f, 4479f);

        [Header("Runway 09 Alignment (Exact Slide 01 Match)")]
        [Tooltip("Runway 09 Centerline X (matches Slide 01: X = -845)")]
        [SerializeField] private float runwayCenterlineX = -845.0f;
        [Tooltip("Runway 09 Touchdown threshold point (matches Slide 01: X=-845, Y=185, Z=192)")]
        [SerializeField] private Vector3 runwayTouchdownPos = new Vector3(-845f, 185f, 192f);
        [Tooltip("Runway 09 Rollout end point past touchdown")]
        [SerializeField] private Vector3 runwayRolloutPos = new Vector3(-845f, 185f, -200f);
        [Tooltip("Minimum rollout distance past touchdown on runway before coming to a stop (meters)")]
        [SerializeField] private float runwayRolloutLength = 1550.0f;
        [Tooltip("Minimum ground speed factor at end of rollout before stopping")]
        [Range(0.02f, 0.5f)]
        [SerializeField] private float rolloutMinSpeedMultiplier = 0.08f;
        [Tooltip("Seconds to hold stationary at the end of runway rollout before looping")]
        [SerializeField] private float rolloutStopHoldSeconds = 1.2f;
        [Tooltip("Level stabilization distance (units) after aligning onto centerline before descending (45° & 80° turns)")]
        [SerializeField] private float levelAfterAlignDistance = 1200f;
        [Tooltip("Extra +Z distance pushing Base Turn farther from the runway (near the 45° turn start)")]
        [SerializeField] private float baseTurnExtraDistanceZ = 4500f;
        private float prevDustDistance = 5000f;

        [Header("Procedure Turn Dimensions (Scaled to Airport Diorama)")]
        [Tooltip("Outbound straight tracking distance North from VOR before turn breakout")]
        [SerializeField] private float outboundTrackDistance = 2000.0f;
        [Tooltip("Standard Rate-1 turn radius in meters")]
        [SerializeField] private float standardTurnRadius = 900.0f;
        [Tooltip("Timed leg length along 45° for Cat A/B (60s)")]
        [SerializeField] private float timedLegCatAB = 2200.0f;
        [Tooltip("Timed leg length along 45° for Cat C/D/E (75s)")]
        [SerializeField] private float timedLegCatCDE = 2600.0f;
        [Tooltip("Length multiplier for the 1-min / 75s timed 45° outbound leg")]
        [Range(1f, 4f)]
        [SerializeField] private float turn45TimedLegScale = 1.90f;
        [Tooltip("Radius multiplier for the initial 45° breakout turn")]
        [Range(0.5f, 3f)]
        [SerializeField] private float turn45BreakoutRadiusScale = 1.35f;
        [Tooltip("Radius multiplier for the big 180° reversal turn after the timed 45° leg")]
        [Range(0.5f, 3.5f)]
        [SerializeField] private float turn45ReversalRadiusScale = 1.70f;
        [Tooltip("Radius multiplier for the final 45° alignment turn onto the runway centerline")]
        [Range(0.5f, 3.5f)]
        [SerializeField] private float turn45AlignRadiusScale = 1.60f;

        [Header("80°/260° Turn Radius (Slide 10 Math)")]
        [SerializeField] private float r80TurnRadius1 = 600.0f;
        [Tooltip("Scale multiplier to enlarge the 80°/260° procedure turn")]
        [SerializeField] private float r80SizeMultiplier = 1.65f;

        [Header("Base Turn Dimensions (Slide 10 Math)")]
        [Tooltip("Outbound divergence angle in degrees for Base Turn (e.g. 20°)")]
        [SerializeField] private float baseTurnAngle = 20.0f;
        [Tooltip("Outbound straight diverging leg length in meters (Scaled for prominence)")]
        [SerializeField] private float baseTurnOutboundDistance = 4600.0f;
        [Tooltip("Analytically computed rate-one circular teardrop radius in meters")]
        [SerializeField] private float baseTurnRadius = 811.0f;

        [Header("Racetrack Holding Pattern (Pilot Specifications)")]
        [Tooltip("Racetrack holding altitude offset in FEET above procedure turns (Pilot spec: 2000-3000 FT, Default: 2500 FT)")]
        [SerializeField] private float racetrackAltitudeOffsetFeet = 2500.0f;
        public float RacetrackAltitudeOffsetFeet
        {
            get => racetrackAltitudeOffsetFeet;
            set
            {
                racetrackAltitudeOffsetFeet = Mathf.Clamp(value, 1500f, 4000f);
                if (isSlide14Active && activeType == Slide14ReversalType.Racetrack)
                {
                    BuildActiveProcedureSpline();
                    ReplayProcedure();
                }
            }
        }
        [Tooltip("Racetrack straight leg length in meters directly above runway")]
        [SerializeField] private float racetrackLegLength = 3200.0f;
        [Tooltip("Racetrack holding turn radius in meters (Rate 1 turn = 900m)")]
        [SerializeField] private float racetrackTurnRadius = 900.0f;

        [Header("Aircraft Simulation")]
        [SerializeField] private GameObject aircraftSlide14;
        [Tooltip("Aircraft scale: 1000f to match Slide 01")]
        [SerializeField] private float aircraftScaleMultiplier = 1000.0f;
        [SerializeField] private float flightSpeedKnots = 150.0f;
        [SerializeField] private float flightSpeedMultiplier = 2.5f;
        [SerializeField] private float maxBankAngle = 25.0f;
        [Tooltip("Roll rate in degrees per second for smooth entry and exit from bank")]
        [SerializeField] private float bankSmoothSpeed = 20.0f;
        [SerializeField] private bool isPaused = false;

        [Header("Camera Views - Procedure Turns (Top Radar & Side Overview)")]
        [SerializeField] private bool followAircraftInSideView = true;
        [SerializeField] private Vector3 sideViewFollowOffset = new Vector3(1800f, 382f, 0f);
        [SerializeField] private Vector3 topRadarPosition = new Vector3(-20f, 9500f, 1600f);
        [SerializeField] private Vector3 topRadarEuler = new Vector3(90f, 180f, 0f);
        [SerializeField] private Vector3 sideViewPosition = new Vector3(4500f, 1800f, 2000f);
        [SerializeField] private Vector3 sideViewEuler = new Vector3(12f, -90f, 0f);

        [Header("Camera Views - Cockpit View Settings")]
        [Tooltip("Forward distance from aircraft origin to cockpit eye point")]
        [SerializeField] private float cockpitForwardOffset = 110.0f;
        [Tooltip("Vertical height above aircraft origin to cockpit eye point")]
        [SerializeField] private float cockpitHeightOffset = 20.0f;
        [Tooltip("Gently downward/forward pitch angle for cockpit camera")]
        [SerializeField] private float cockpitPitchOffset = 2.0f;

        [Header("Camera Views - Racetrack Holding Pattern (Dedicated Framing)")]
        [SerializeField] private Vector3 sideViewRacetrackFollowOffset = new Vector3(1800f, 317f, 0f);
        [SerializeField] private Vector3 topRadarRacetrackPosition = new Vector3(58f, 8500f, 1300f);
        [SerializeField] private Vector3 topRadarRacetrackEuler = new Vector3(90f, 180f, 0f);
        [SerializeField] private Vector3 sideViewRacetrackPosition = new Vector3(4800f, 2200f, 1300f);
        [SerializeField] private Vector3 sideViewRacetrackEuler = new Vector3(10f, -90f, 0f);

        public bool FollowAircraftInSideView => followAircraftInSideView && aircraftSlide14 != null;

        [Header("Visual Styling (High Visibility Dynamic Trail)")]
        [SerializeField] private Color pathColor45 = new Color(0.1f, 0.85f, 1.0f, 1.0f);     // Cyan
        [SerializeField] private Color pathColor80 = new Color(1.0f, 0.82f, 0.1f, 1.0f);     // Gold
        [SerializeField] private Color pathColorBase = new Color(0.2f, 1.0f, 0.45f, 1.0f);   // Emerald
        [SerializeField] private Color pathColorRace = new Color(0.95f, 0.35f, 1.0f, 1.0f);  // Magenta
        [SerializeField] private float pathLineWidth = 16.0f;

        // Visual diorama root & line renderers
        [Header("3D Text Visibility")]
        [SerializeField] private bool show3DTexts = false;
        public bool Show3DTexts { get => show3DTexts; set => show3DTexts = value; }

        private GameObject slide14Root;
        private LineRenderer procedurePathLine;
        private GameObject billboardRoot;
        private TextMesh vorLabelTextMesh;
        private TextMesh procedureBadgeTextMesh;

        [Header("Screen Space Images")]
        [SerializeField] private GameObject screenSpaceImagesRoot;
        [SerializeField] private GameObject img45Turn;
        [SerializeField] private GameObject img80Turn;
        [SerializeField] private GameObject imgBaseTurn;
        [SerializeField] private GameObject imgRacetrackTurn;

        [Header("45 Turn Dynamic Text")]
        [SerializeField] private TextMeshProUGUI tmp45TurnText;
        [SerializeField] private string text45TurnDefault = "45°/180° PROCEDURE TURN";
        [SerializeField] private string text45TurnActiveLeg = "Fly for 1 minute";
        [Tooltip("If true, triggers 'Fly for 1 minute' as soon as the aircraft begins turning towards 45°. If false, triggers once established on the 45° leg heading.")]
        [SerializeField] private bool triggerOnTurnArcStart = false;

        private int leg45TurnStartIndex = -1;
        private int leg45StartIndex = -1;
        private int leg45EndIndex = -1;
        private float leg45TurnStartDist = 0f;
        private float leg45StartDist = 0f;
        private float leg45EndDist = 0f;

        // Path sampling & animation
        private List<Vector3> currentSplinePoints = new List<Vector3>();
        private List<float> cumulativeDistances = new List<float>();
        private float totalPathDistance = 0f;
        private float currentDistanceAlongPath = 0f;
        private int touchdownPointIndex = -1;
        private float touchdownSplineDistance = -1f;
        private float rolloutStopElapsed = 0f;
        private float currentBankAngle = 0f;
        private float currentHeading = 0f;
        private float currentDisplayHeading = 0f;
        private float currentAltitudeFeet = 0f;
        private string currentPhaseDescription = "INITIAL APPROACH OVERHEAD VOR";
        public float CurrentAltitudeFeet => currentAltitudeFeet;
        public float CurrentDisplayHeading => currentDisplayHeading;
        private Coroutine flightRoutine;
        private Quaternion currentFlightRot = Quaternion.identity;
        private GameObject slide01And02Aircraft;

        // Public getters for Telemetry & UI
        public Slide14ReversalType ActiveType => activeType;
        public Slide14AircraftCategory ActiveCategory => activeCategory;
        public float FlightSpeedKnots => flightSpeedKnots;
        public float CurrentHeading => currentHeading;
        public float CurrentBankAngle => currentBankAngle;
        public bool IsPaused => isPaused;
        public string CurrentPhaseDescription => currentPhaseDescription;

        private void Awake()
        {
            runwayTouchdownPos = ATPL_LandingKinematics.Runway1TouchdownPos;
            runwayCenterlineX = runwayTouchdownPos.x;
            runwayRolloutPos = new Vector3(runwayTouchdownPos.x, runwayTouchdownPos.y, -200f);

            FindSceneReferences();
        }

        public void FindSceneReferences()
        {
            if (vorStation == null)
            {
                var vorObj = GameObject.Find("VHP1 (1)");
                if (vorObj == null) vorObj = GameObject.Find("VHP1");
                if (vorObj == null) vorObj = GameObject.Find("VPH1 (1)");
                if (vorObj == null)
                {
                    var all = Resources.FindObjectsOfTypeAll<GameObject>();
                    foreach (var go in all)
                    {
                        if (go.scene.isLoaded && (go.name == "VHP1 (1)" || go.name == "VHP1" || go.name == "VPH1 (1)"))
                        {
                            vorObj = go;
                            break;
                        }
                    }
                }
                if (vorObj != null)
                {
                    vorStation = vorObj.transform;
                }
            }

            if (slide01And02Aircraft == null)
            {
                slide01And02Aircraft = GameObject.Find("Low Poly Filler Flight");
                if (slide01And02Aircraft == null)
                {
                    var all = Resources.FindObjectsOfTypeAll<GameObject>();
                    foreach (var go in all)
                    {
                        if (go.scene.isLoaded && go.name == "Low Poly Filler Flight")
                        {
                            slide01And02Aircraft = go;
                            break;
                        }
                    }
                }
            }
        }

        public void ActivateSlide14()
        {
            isSlide14Active = true;
            isPaused = false;
            currentDistanceAlongPath = 0f;
            currentBankAngle = 0f;
            currentFlightRot = Quaternion.identity;

            runwayTouchdownPos = ATPL_LandingKinematics.Runway1TouchdownPos;
            runwayCenterlineX = runwayTouchdownPos.x;
            runwayRolloutPos = new Vector3(runwayTouchdownPos.x, runwayTouchdownPos.y, -200f);

            FindSceneReferences();
            PositionVorOnRunwayApproach();

            EnsureDedicatedAircraft();
            IsolateOtherSlideAircraft();
            EnsureSlide14Diorama();
            if (!show3DTexts)
            {
                Remove3DTexts();
            }

            BuildActiveProcedureSpline();
            PositionAircraftAtDistance(0f);
            UpdateDrawnLineUpToDistance(0f);
            UpdateScreenSpaceImages();

            // Bind camera controller to Side Profile view
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.SetAircraftTarget(aircraftSlide14 != null ? aircraftSlide14.transform : null);
                camCtrl.SetCameraView(ATPLCameraView.SideProfile, immediate: true);
            }

            if (flightRoutine != null) StopCoroutine(flightRoutine);
            flightRoutine = StartCoroutine(ProcedureFlightRoutine());
        }

        private void OnDisable()
        {
            Reset45TurnText();
        }

        public void DeactivateSlide14()
        {
            isSlide14Active = false;
            Reset45TurnText();
            if (flightRoutine != null)
            {
                StopCoroutine(flightRoutine);
                flightRoutine = null;
            }

            if (slide14Root != null) slide14Root.SetActive(false);
            if (aircraftSlide14 != null) aircraftSlide14.SetActive(false);

            if (screenSpaceImagesRoot != null)
            {
                screenSpaceImagesRoot.SetActive(false);
            }

            // Restore baseline aircraft
            if (slide01And02Aircraft != null) slide01And02Aircraft.SetActive(true);
        }

        public void FindScreenSpaceImages()
        {
            if (screenSpaceImagesRoot == null)
            {
                screenSpaceImagesRoot = GameObject.Find("Slide13_images") ?? GameObject.Find("Slide13_Images");
                if (screenSpaceImagesRoot == null)
                {
                    var all = Resources.FindObjectsOfTypeAll<GameObject>();
                    foreach (var go in all)
                    {
                        if (go.scene.isLoaded && (go.name == "Slide13_images" || go.name == "Slide13_Images"))
                        {
                            screenSpaceImagesRoot = go;
                            break;
                        }
                    }
                }
            }

            if (screenSpaceImagesRoot != null)
            {
                Transform t45 = screenSpaceImagesRoot.transform.Find("45 Turn");
                Transform t80 = screenSpaceImagesRoot.transform.Find("80 Turn");
                Transform tBase = screenSpaceImagesRoot.transform.Find("Base Turn");
                Transform tRace = screenSpaceImagesRoot.transform.Find("Racetrack Turn");

                if (t45 != null)
                {
                    img45Turn = t45.gameObject;
                    if (tmp45TurnText == null)
                    {
                        tmp45TurnText = img45Turn.GetComponentInChildren<TextMeshProUGUI>(true);
                    }
                }
                if (t80 != null) img80Turn = t80.gameObject;
                if (tBase != null) imgBaseTurn = tBase.gameObject;
                if (tRace != null) imgRacetrackTurn = tRace.gameObject;
            }
        }

        public void UpdateScreenSpaceImages()
        {
            Reset45TurnText();
            if (screenSpaceImagesRoot == null || img45Turn == null || img80Turn == null || imgBaseTurn == null || imgRacetrackTurn == null)
            {
                FindScreenSpaceImages();
            }

            if (screenSpaceImagesRoot != null)
            {
                screenSpaceImagesRoot.SetActive(isSlide14Active);
            }

            if (!isSlide14Active) return;

            if (img45Turn != null) img45Turn.SetActive(activeType == Slide14ReversalType.Turn45_180);
            if (img80Turn != null) img80Turn.SetActive(activeType == Slide14ReversalType.Turn80_260);
            if (imgBaseTurn != null) imgBaseTurn.SetActive(activeType == Slide14ReversalType.BaseTurn);
            if (imgRacetrackTurn != null) imgRacetrackTurn.SetActive(activeType == Slide14ReversalType.Racetrack);
        }

        private void EnsureDedicatedAircraft()
        {
            if (aircraftSlide14 != null)
            {
                aircraftSlide14.transform.localScale = Vector3.one * aircraftScaleMultiplier;
                aircraftSlide14.SetActive(true);
                return;
            }

            var all = Resources.FindObjectsOfTypeAll<GameObject>();

            // Check if existing dedicated aircraft already in scene
            foreach (var go in all)
            {
                if (go.scene.isLoaded && go.name == "Low Poly Filler Flight_for_slide_14")
                {
                    aircraftSlide14 = go;
                    aircraftSlide14.transform.localScale = Vector3.one * aircraftScaleMultiplier;
                    aircraftSlide14.SetActive(true);
                    return;
                }
            }

            // Find template even if inactive
            GameObject template = slide01And02Aircraft;
            if (template == null)
            {
                string[] candidates = new string[]
                {
                    "Low Poly Filler Flight",
                    "Low Poly Filler Flight (5)",
                    "Low Poly Filler Flight_for_slide_13",
                    "Low Poly Filler Flight_for_slide_12",
                    "Low Poly Filler Flight_for_slide_11",
                    "Low Poly Filler Flight_for_slide_08",
                    "Low Poly Filler Flight_ for_slide_03"
                };

                foreach (var c in candidates)
                {
                    foreach (var go in all)
                    {
                        if (go.scene.isLoaded && go.name == c)
                        {
                            template = go;
                            break;
                        }
                    }
                    if (template != null) break;
                }
            }

            if (template != null)
            {
                aircraftSlide14 = Instantiate(template);
                aircraftSlide14.name = "Low Poly Filler Flight_for_slide_14";
                aircraftSlide14.transform.localScale = Vector3.one * aircraftScaleMultiplier;
                aircraftSlide14.SetActive(true);
            }
            else
            {
                Debug.LogError("[Slide 14] Could not find template to instantiate aircraft!");
            }
        }

        private void IsolateOtherSlideAircraft()
        {
            string[] extra = new string[]
            {
                "Low Poly Filler Flight_for_slide_13",
                "Low Poly Filler Flight_for_slide_12",
                "Low Poly Filler Flight_for_slide_11",
                "Low Poly Filler Flight_for_slide_08",
                "Low Poly Filler Flight_for_slide_07",
                "Low Poly Filler Flight_for_slide_06",
                "Low Poly Filler Flight_for_slide_05",
                "Low Poly Filler Flight_for_slide_04",
                "Low Poly Filler Flight_ for_slide_03",
                "Low Poly Filler Flight",
                "Low Poly Filler Flight (5)",
                "A320_General",
                "F-15Eagle"
            };

            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var n in extra)
            {
                foreach (var go in all)
                {
                    if (go.scene.isLoaded && go.name == n && go != aircraftSlide14)
                    {
                        go.SetActive(false);
                    }
                }
            }
        }

        private Material CreateLineMaterial(Color color)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            Material mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            return mat;
        }

        private void EnsureSlide14Diorama()
        {
            if (slide14Root == null)
            {
                slide14Root = new GameObject("Slide14_DioramaRoot");
                slide14Root.transform.position = Vector3.zero;
            }
            slide14Root.SetActive(true);

            // 1. Procedure LineRenderer
            if (procedurePathLine == null)
            {
                GameObject lineObj = new GameObject("Slide14_ProcedureFlightPath_Line");
                lineObj.transform.SetParent(slide14Root.transform, false);
                procedurePathLine = lineObj.AddComponent<LineRenderer>();
                procedurePathLine.material = CreateLineMaterial(pathColor45);
                procedurePathLine.startWidth = pathLineWidth;
                procedurePathLine.endWidth = pathLineWidth;
                procedurePathLine.useWorldSpace = true;
            }

            // 2. In-Scene 3D Labels (Disabled if show3DTexts is false)
            if (show3DTexts && billboardRoot == null)
            {
                billboardRoot = new GameObject("Slide14_BillboardsRoot");
                billboardRoot.transform.SetParent(slide14Root.transform, false);

                // VOR Fix Billboard
                GameObject vorLabelObj = new GameObject("Label_VOR_Facility");
                vorLabelObj.transform.SetParent(billboardRoot.transform, false);
                vorLabelTextMesh = vorLabelObj.AddComponent<TextMesh>();
                vorLabelTextMesh.fontSize = 28;
                vorLabelTextMesh.characterSize = 5.0f;
                vorLabelTextMesh.anchor = TextAnchor.MiddleCenter;
                vorLabelTextMesh.alignment = TextAlignment.Center;
                vorLabelTextMesh.color = new Color(0.0f, 0.95f, 1.0f);

                // Active Procedure Status Billboard
                GameObject statusObj = new GameObject("Label_ActiveProcedure");
                statusObj.transform.SetParent(billboardRoot.transform, false);
                procedureBadgeTextMesh = statusObj.AddComponent<TextMesh>();
                procedureBadgeTextMesh.fontSize = 32;
                procedureBadgeTextMesh.characterSize = 6.0f;
                procedureBadgeTextMesh.anchor = TextAnchor.MiddleCenter;
                procedureBadgeTextMesh.alignment = TextAlignment.Center;
                procedureBadgeTextMesh.color = Color.white;
            }
        }

        public void Remove3DTexts()
        {
            if (billboardRoot != null)
            {
                Destroy(billboardRoot);
                billboardRoot = null;
                vorLabelTextMesh = null;
                procedureBadgeTextMesh = null;
            }

            if (slide14Root != null)
            {
                var textMeshes = slide14Root.GetComponentsInChildren<TextMesh>(true);
                foreach (var tm in textMeshes)
                {
                    if (tm != null && tm.gameObject != null)
                    {
                        Destroy(tm.gameObject);
                    }
                }
            }
        }

        /// <summary>
        /// Explicitly positions the VOR facility (VHP1 (1)) on the exact Runway 09 centerline path
        /// ahead of the threshold (X = runwayCenterlineX = -842, Y = 117, Z = 4479), scale (150, 150, 150).
        /// Matches Slide 10 in MainScene where the VOR sits directly on the extended centerline path,
        /// ensuring the aircraft starts above the VOR, flies outbound, reverses course, and joins the
        /// exact same path for landing.
        /// </summary>
        public void PositionVorOnRunwayApproach()
        {
            if (vorStation == null)
            {
                runwayTouchdownPos = ATPL_LandingKinematics.Runway1TouchdownPos;
            runwayCenterlineX = runwayTouchdownPos.x;
            runwayRolloutPos = new Vector3(runwayTouchdownPos.x, runwayTouchdownPos.y, -200f);

            FindSceneReferences();
            }
            if (vorStation != null)
            {
                Vector3 targetPos = new Vector3(runwayCenterlineX, 117.0f, defaultVorPos.z);
                vorStation.position = targetPos;
                vorStation.localScale = new Vector3(150.0f, 150.0f, 150.0f);
            }
        }

        /// <summary>
        /// World position of the scene's VOR station (VHP1 (1)).
        /// Preserved on the Runway 09 centerline (X=-842, Y=117, Z=4479, Scale 150).
        /// </summary>
        public Vector3 GetVorAnchorPosition()
        {
            PositionVorOnRunwayApproach();
            if (vorStation != null)
            {
                return vorStation.position;
            }
            return new Vector3(runwayCenterlineX, 117.0f, defaultVorPos.z);
        }

        private void OnValidate()
        {
            PositionVorOnRunwayApproach();
            if (isSlide14Active && currentSplinePoints != null && currentSplinePoints.Count > 0)
            {
                BuildActiveProcedureSpline();
            }
        }

        #region Reversal Geometry Spline Generators (Pure Analytical Geometry)

        /// <summary>
        /// Rebuilds the continuous, unbroken flight spline for the active procedure turn.
        /// - Starts directly ABOVE the VOR "VHP1 (1)" at (803, Y + vorOverheadAltitudeFeet * 0.3048, -3256).
        /// - Flies straight outbound from VOR heading North (+Z).
        /// - Executes the procedure turn using pure tangent analytical circles from Slide 10 in MainScene.
        /// - Merges tangentially onto the Runway 09 extended centerline (X = -842) heading South (-Z).
        /// - Glideslope descends at 3° CDFA into Runway 09 touchdown (Z = 316) and rolls out on the tarmac!
        /// </summary>
        public void BuildActiveProcedureSpline()
        {
            if (procedurePathLine == null) EnsureSlide14Diorama();

            Vector3 vorPos = GetVorAnchorPosition();
            float startY = vorPos.y + ((vorOverheadAltitudeFeet + patternExtraAltitudeFeet) * 0.3048f);
            float Xvor = vorPos.x;
            float Zvor = vorPos.z;
            float Xrwy = runwayCenterlineX; // -842f

            currentSplinePoints.Clear();
            touchdownPointIndex = -1;
            touchdownSplineDistance = -1f;

            switch (activeType)
            {
                case Slide14ReversalType.Turn45_180:
                    Generate45_180Spline(Xvor, Zvor, startY, Xrwy);
                    procedurePathLine.material.color = pathColor45;
                    break;

                case Slide14ReversalType.Turn80_260:
                    Generate80_260Spline(Xvor, Zvor, startY, Xrwy);
                    procedurePathLine.material.color = pathColor80;
                    break;

                case Slide14ReversalType.BaseTurn:
                    GenerateBaseTurnSpline(Xvor, Zvor, startY, Xrwy);
                    procedurePathLine.material.color = pathColorBase;
                    break;

                case Slide14ReversalType.Racetrack:
                    GenerateRacetrackSpline(Xvor, Zvor, startY, Xrwy);
                    procedurePathLine.material.color = pathColorRace;
                    break;
            }

            procedurePathLine.startWidth = pathLineWidth;
            procedurePathLine.endWidth = pathLineWidth;

            // Precalculate cumulative distances for binary-search sampling and smooth kinematics
            RecalculateCumulativeDistances();

            if (activeType == Slide14ReversalType.Turn45_180)
            {
                if (leg45StartIndex >= 0 && leg45StartIndex < cumulativeDistances.Count &&
                    leg45EndIndex >= 0 && leg45EndIndex < cumulativeDistances.Count)
                {
                    leg45StartDist = cumulativeDistances[leg45StartIndex];
                    leg45EndDist = cumulativeDistances[leg45EndIndex];
                }
                if (leg45TurnStartIndex >= 0 && leg45TurnStartIndex < cumulativeDistances.Count)
                {
                    leg45TurnStartDist = cumulativeDistances[leg45TurnStartIndex];
                }
            }

            UpdateInSceneLabels();
        }

        private void RecalculateCumulativeDistances()
        {
            cumulativeDistances.Clear();
            if (currentSplinePoints == null || currentSplinePoints.Count == 0)
            {
                totalPathDistance = 0f;
                return;
            }

            cumulativeDistances.Add(0f);
            float acc = 0f;
            for (int i = 0; i < currentSplinePoints.Count - 1; i++)
            {
                acc += Vector3.Distance(currentSplinePoints[i], currentSplinePoints[i + 1]);
                cumulativeDistances.Add(acc);
            }
            totalPathDistance = acc;
            touchdownSplineDistance = (touchdownPointIndex >= 0 && touchdownPointIndex < cumulativeDistances.Count)
                ? cumulativeDistances[touchdownPointIndex]
                : -1f;
        }

        private void AddSubdividedStraightLine(Vector3 start, Vector3 end, int steps)
        {
            if (steps < 1) steps = 1;
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                currentSplinePoints.Add(Vector3.Lerp(start, end, t));
            }
        }

        /// <summary>
        /// 1. 45°/180° Procedure Turn (Slide 10 MainScene Math):
        /// - Starts directly ABOVE VOR (Xvor, Y, Zvor).
        /// - Leg 1: Outbound straight track along VOR radial heading North (+Z) to ZturnStart.
        /// - Leg 2: 45° right turn arc.
        /// - Timed leg along (1/sqrt(2), 0, 1/sqrt(2)) (Cat A/B 60s vs Cat C/D/E 75s).
        /// - Leg 3: 180° reversal turn to the LEFT.
        /// - Intercept straight leg along (-1/sqrt(2), 0, -1/sqrt(2)) directly to Runway 09 re-entry circle.
        /// - Leg 4: 45° left turn rolling out tangentially onto Runway 09 centerline (Xrwy = -842) heading South (-Z)!
        /// - Continuous gentle descent starts the moment the aircraft begins the turn, down into Runway 09 touchdown (Z = 316) and rollout!
        /// </summary>
        private void Generate45_180Spline(float Xvor, float Zvor, float Y, float Xrwy)
        {
            float baseR = standardTurnRadius;
            float rBreak = baseR * Mathf.Max(0.5f, turn45BreakoutRadiusScale);
            float rRev = baseR * Mathf.Max(0.5f, turn45ReversalRadiusScale);
            float rAlign = baseR * Mathf.Max(0.5f, turn45AlignRadiusScale);
            float cos45 = Mathf.Sqrt(0.5f);

            float ZturnStart = Zvor + outboundTrackDistance;
            float rawTimedLeg = ((activeCategory == Slide14AircraftCategory.CatAB_60s) ? timedLegCatAB : timedLegCatCDE)
                * Mathf.Max(1f, turn45TimedLegScale);

            // Guarantee positive inbound 45° intercept leg (L2 >= 450m) even if reversal/align radii are scaled up
            float targetX = (Xrwy + rAlign) - rAlign * cos45;
            float p1x = Xvor + rBreak * (1f - cos45);
            float minTimedLeg = ((targetX - p1x) / cos45) + (2f * rRev) + 450f;
            float timedLegLength = Mathf.Max(rawTimedLeg, minTimedLeg);

            // Precompute how far north Leg 4 rolls out past ZturnStart, then start the turn AT the previous rolloutExitZ
            float p1zOffset = rBreak * cos45;
            float p2zOffset = p1zOffset + timedLegLength * cos45;
            float c2zOffset = p2zOffset + rRev * cos45;
            float p3xPreview = (p1x + timedLegLength * cos45) - (2f * rRev * cos45);
            float p3zOffset = c2zOffset + rRev * cos45;
            float l2Preview = Mathf.Max(50f, (p3xPreview - targetX) / cos45);
            float p4zOffset = p3zOffset - l2Preview * cos45;
            float turnSpanZ = p4zOffset - rAlign * cos45;
            float oldRolloutExitZ = ZturnStart + turnSpanZ;
            ZturnStart = oldRolloutExitZ;

            // Start directly at the previous descent point (no outbound stem near the runway)
            Vector3 pTurnStart = new Vector3(Xvor, Y, ZturnStart);
            currentSplinePoints.Add(pTurnStart);
            int turnStartIndex = currentSplinePoints.Count - 1;
            leg45TurnStartIndex = turnStartIndex;

            // Leg 2: Smooth 45° right breakout turn arc
            Vector3 C1 = new Vector3(Xvor + rBreak, Y, ZturnStart);
            int arc1Steps = 72;
            for (int i = 1; i <= arc1Steps; i++)
            {
                float ang = (180f - (45f * i / arc1Steps)) * Mathf.Deg2Rad;
                currentSplinePoints.Add(new Vector3(C1.x + rBreak * Mathf.Cos(ang), Y, C1.z + rBreak * Mathf.Sin(ang)));
            }

            // Longer timed straight leg along heading 045° (1 min Cat A/B or 75s Cat C/D/E)
            leg45StartIndex = currentSplinePoints.Count - 1;
            Vector3 P1 = currentSplinePoints[currentSplinePoints.Count - 1];
            Vector3 dir45 = new Vector3(cos45, 0f, cos45);
            Vector3 P2 = P1 + dir45 * timedLegLength;
            AddSubdividedStraightLine(P1, P2, 48);
            leg45EndIndex = currentSplinePoints.Count - 1;

            // Leg 3: Big, wide 180° reversal turn to the LEFT (prevents abrupt U-turn)
            Vector3 normLeft = new Vector3(-cos45, 0f, cos45);
            Vector3 C2 = P2 + normLeft * rRev;
            int arc2Steps = 180;
            for (int i = 1; i <= arc2Steps; i++)
            {
                float ang = (-45f + (180f * i / arc2Steps)) * Mathf.Deg2Rad;
                currentSplinePoints.Add(new Vector3(C2.x + rRev * Mathf.Cos(ang), Y, C2.z + rRev * Mathf.Sin(ang)));
            }

            Vector3 P3 = currentSplinePoints[currentSplinePoints.Count - 1];
            Vector3 dirIntercept = new Vector3(-cos45, 0f, -cos45);
            float L2 = Mathf.Max(50f, (P3.x - targetX) / cos45);
            Vector3 P4 = P3 + dirIntercept * L2;
            AddSubdividedStraightLine(P3, P4, 36);

            // Leg 4: Wide 45° left turn to roll out tangentially onto Runway 25R centerline (Xrwy)
            Vector3 C3 = new Vector3(Xrwy + rAlign, Y, P4.z - rAlign * cos45);
            int arc3Steps = 84;
            for (int i = 1; i <= arc3Steps; i++)
            {
                float ang = (135f + (45f * i / arc3Steps)) * Mathf.Deg2Rad;
                currentSplinePoints.Add(new Vector3(C3.x + rAlign * Mathf.Cos(ang), Y, C3.z + rAlign * Mathf.Sin(ang)));
            }

            // Inbound approach: pass back over start point (oldRolloutExitZ), fly level 1200 units, then descend to Runway 25R
            int descentStartIndex = currentSplinePoints.Count - 1;
            AppendFinalApproachAndLanding(Xrwy, Y, descentStartIndex, levelAfterAlignDistance, oldRolloutExitZ);
        }

        /// <summary>
        /// 2. 80°/260° Procedure Turn (Pure Tangent Circles - Zero Kinks / Zero S-blends):
        /// - Starts directly ABOVE VOR (Xvor, Y, Zvor).
        /// - Leg 1: Outbound straight track along VOR radial heading North (+Z) to ZturnStart.
        /// - Leg 2: 80° right turn arc (radius R1 = 600m) sweeping 180° -> 100°.
        /// - Leg 3: 260° reversal turn arc of radius R2 calculated analytically so that Circle 2 is externally
        ///   tangent to Circle 1 and rolls out DIRECTLY and TANGENTIALLY onto Runway 09 centerline (Xrwy = -842) heading South (-Z)!
        ///   Formula: R2 = ( (Xvor - Xrwy) + R1*(1 - cos80) ) / (1 + cos80)
        /// - Continuous gentle descent starts the moment the aircraft begins the turn, down into Runway 09 touchdown (Z = 316) and rollout!
        /// </summary>
        private void Generate80_260Spline(float Xvor, float Zvor, float Y, float Xrwy)
        {
            float R1 = r80TurnRadius1 * Mathf.Max(0.5f, r80SizeMultiplier);
            float cos80 = Mathf.Cos(80f * Mathf.Deg2Rad);
            // Analytically exact tangent radius to roll out precisely on Xrwy without any fake S-blend
            float R2 = ((Xvor - Xrwy) + R1 * (1f - cos80)) / (1f + cos80);
            float ZturnStart = Zvor + outboundTrackDistance;

            // Precompute how far north Leg 3 rolls out past ZturnStart, then start the turn AT the previous rolloutExitZ
            float turnSpanZ = (R1 + R2) * Mathf.Sin(100f * Mathf.Deg2Rad);
            float oldRolloutExitZ = ZturnStart + turnSpanZ;
            ZturnStart = oldRolloutExitZ;

            // Start directly at the previous descent point (no outbound stem near the runway)
            Vector3 pTurnStart = new Vector3(Xvor, Y, ZturnStart);
            currentSplinePoints.Add(pTurnStart);
            int turnStartIndex = currentSplinePoints.Count - 1;

            // Leg 2: 80° right turn arc (sweeps 180° -> 100°) (0.833° per step)
            Vector3 C1 = new Vector3(Xvor + R1, Y, ZturnStart);
            int arc1Steps = 96;
            for (int i = 1; i <= arc1Steps; i++)
            {
                float ang = (180f - (80f * i / arc1Steps)) * Mathf.Deg2Rad;
                currentSplinePoints.Add(new Vector3(C1.x + R1 * Mathf.Cos(ang), Y, C1.z + R1 * Mathf.Sin(ang)));
            }

            // Leg 3: 260° reversal turn (tangent circle C2 externally tangent to C1 at 100°) (1.08° per step)
            Vector3 C2 = new Vector3(C1.x + (R1 + R2) * Mathf.Cos(100f * Mathf.Deg2Rad), Y, C1.z + (R1 + R2) * Mathf.Sin(100f * Mathf.Deg2Rad));
            int arc2Steps = 240;
            for (int i = 1; i <= arc2Steps; i++)
            {
                // Sweeps 260° counter-clockwise from -80° to 180°
                float ang = (-80f + (260f * i / arc2Steps)) * Mathf.Deg2Rad;
                currentSplinePoints.Add(new Vector3(C2.x + R2 * Mathf.Cos(ang), Y, C2.z + R2 * Mathf.Sin(ang)));
            }

            // Inbound approach: pass back over start point (oldRolloutExitZ), fly level 1200 units, then descend to Runway 25R
            int descentStartIndex = currentSplinePoints.Count - 1;
            AppendFinalApproachAndLanding(Xrwy, Y, descentStartIndex, levelAfterAlignDistance, oldRolloutExitZ);
        }

        /// <summary>
        /// 3. Base Turn / Teardrop (Slide 10 Exact Analytic Tangent Circle Derivation):
        /// - Starts directly ABOVE VOR (Xvor, Y, Zvor).
        /// - Leg 1: Outbound straight track along VOR radial heading North (+Z) to ZturnStart.
        /// - Leg 2: Outbound straight diverging leg along heading 020° (vector: [sin(theta), 0, cos(theta)]) for length L = 5800m.
        /// - Leg 3: Pure rate-one circular teardrop arc sweeping left from -theta (-20°) to 180° (a 200° continuous left turn).
        ///   The radius R (~1023m, width ~2045m) is analytically derived so that the circle connects with 100% C1 tangency at the outbound track exit
        ///   and rolls out DIRECTLY and TANGENTIALLY onto Runway 09 centerline (Xrwy = -842) heading South (-Z)!
        ///   Formula: R = ( (Xvor - Xrwy) + L * sin(theta) ) / (1 + cos(theta))
        /// - Continuous gentle descent starts the moment the aircraft begins the turn, down into Runway 09 touchdown (Z = 316) and rollout!
        /// </summary>
        private void GenerateBaseTurnSpline(float Xvor, float Zvor, float Y, float Xrwy)
        {
            float theta = baseTurnAngle * Mathf.Deg2Rad;
            float baseShiftZ = Mathf.Max(0f, baseTurnExtraDistanceZ);
            float ZturnStart = Zvor + outboundTrackDistance + baseShiftZ;
            float L = baseTurnOutboundDistance;

            float DX = Xvor - Xrwy;
            // Exact analytic radius ensuring pure C1 tangency at both ends
            float R = (DX + L * Mathf.Sin(theta)) / (1f + Mathf.Cos(theta));
            baseTurnRadius = R;

            // Leg 1: Outbound straight track shifted farther away from the runway heading North (+Z)
            Vector3 pStart = new Vector3(Xvor, Y, Zvor + baseShiftZ);
            Vector3 pTurnStart = new Vector3(Xvor, Y, ZturnStart);
            currentSplinePoints.Add(pStart);
            AddSubdividedStraightLine(pStart, pTurnStart, 40);
            int turnStartIndex = currentSplinePoints.Count - 1;

            // Leg 2: Outbound straight diverging leg along heading 020°
            Vector3 dir = new Vector3(Mathf.Sin(theta), 0f, Mathf.Cos(theta));
            Vector3 pEnd = pTurnStart + dir * L;
            AddSubdividedStraightLine(pTurnStart, pEnd, 60);

            // Leg 3: Pure rate-one circular teardrop arc (1.0° per step)
            // Center of circle: inward normal to the left of dir is (-cos(theta), 0, sin(theta))
            Vector3 normLeft = new Vector3(-Mathf.Cos(theta), 0f, Mathf.Sin(theta));
            Vector3 C = pEnd + normLeft * R;

            int turnSteps = 200;
            for (int i = 1; i <= turnSteps; i++)
            {
                float ang = Mathf.Lerp(-theta, 180f * Mathf.Deg2Rad, (float)i / turnSteps);
                currentSplinePoints.Add(new Vector3(C.x + R * Mathf.Cos(ang), Y, C.z + R * Mathf.Sin(ang)));
            }

            // Inbound approach & continuous descent into Runway 09 landing
            AppendFinalApproachAndLanding(Xrwy, Y, turnStartIndex);
        }

        /// <summary>
        /// 4. Racetrack Pattern (Pilot Specifications):
        /// - Positioned directly ABOVE RUNWAY 09 (centered over runway centerline Xrwy = -842).
        /// - Altitude: 2000-3000 FT ABOVE the rest of the lines (Holding Stack at +2500 FT).
        /// - Consists of two parallel straight legs and two rate-one 180° turns forming a closed oval.
        /// - Inbound Leg: directly overhead Runway 09 centerline heading South (180°).
        /// - South Holding Turn: 180° rate-1 turn over runway rollout end.
        /// - Outbound Leg: parallel straight leg heading North (360°).
        /// - North Intercept Turn: 180° rate-1 turn back onto Runway 09 centerline.
        /// </summary>
        private void GenerateRacetrackSpline(float Xvor, float Zvor, float startY, float Xrwy)
        {
            float Yrace = startY + (racetrackAltitudeOffsetFeet * 0.3048f);
            float R = racetrackTurnRadius;
            float Zsouth = runwayRolloutPos.z - 100.0f; // -300f (above south end of runway)
            float Znorth = Zsouth + racetrackLegLength; // e.g. -300 + 3200 = 2900f (above runway approach)

            // Circle centers for the two 180° rate-1 turns
            Vector3 C_south = new Vector3(Xrwy + R, Yrace, Zsouth);
            Vector3 C_north = new Vector3(Xrwy + R, Yrace, Znorth);

            int turnSteps = 180;

            // Leg 1: Inbound straight leg directly OVERHEAD Runway 09 centerline heading South (-Z)
            Vector3 pInStart = new Vector3(Xrwy, Yrace, Znorth);
            Vector3 pInEnd = new Vector3(Xrwy, Yrace, Zsouth);
            currentSplinePoints.Add(pInStart);
            AddSubdividedStraightLine(pInStart, pInEnd, 60);

            // Leg 2: South 180° Holding Turn (curves counter-clockwise to parallel outbound track) (1.0° per step)
            for (int i = 1; i <= turnSteps; i++)
            {
                float ang = (180f + (180f * i / turnSteps)) * Mathf.Deg2Rad;
                currentSplinePoints.Add(new Vector3(C_south.x + R * Mathf.Cos(ang), Yrace, C_south.z + R * Mathf.Sin(ang)));
            }

            // Leg 3: Parallel Outbound straight leg heading North (+Z) at X = Xrwy + 2R
            Vector3 pOutStart = currentSplinePoints[currentSplinePoints.Count - 1];
            Vector3 pOutEnd = new Vector3(Xrwy + 2f * R, Yrace, Znorth);
            AddSubdividedStraightLine(pOutStart, pOutEnd, 60);

            // Leg 4: North 180° Turn back to intercept Runway 09 centerline (1.0° per step)
            for (int i = 1; i <= turnSteps; i++)
            {
                float ang = (0f + (180f * i / turnSteps)) * Mathf.Deg2Rad;
                currentSplinePoints.Add(new Vector3(C_north.x + R * Mathf.Cos(ang), Yrace, C_north.z + R * Mathf.Sin(ang)));
            }
        }

        /// <summary>
        /// Appends the straight inbound approach along Runway 09 centerline from turn rollout down to
        /// touchdown and rollout, and applies a gentle, normal continuous descent profile starting the
        /// exact moment the turn begins down to the runway threshold.
        /// </summary>
        private void AppendFinalApproachAndLanding(float X0, float startY, int turnStartIndex, float extraLevelAfterAlign = 0f, float levelUntilPastZ = float.NaN)
        {
            Vector3 rolloutExit = currentSplinePoints[currentSplinePoints.Count - 1];
            rolloutExit.x = X0;
            rolloutExit.y = startY;

            float touchdownZ = runwayTouchdownPos.z;
            float touchdownY = runwayTouchdownPos.y;
            float rolloutEndZ = Mathf.Min(runwayRolloutPos.z, touchdownZ - Mathf.Max(400f, runwayRolloutLength));

            // Fly level back over levelUntilPastZ (the start point) + extraLevelAfterAlign (1200 units), then start descending
            float approachStartZ = rolloutExit.z;
            if (!float.IsNaN(levelUntilPastZ) || extraLevelAfterAlign > 0f)
            {
                float anchorZ = !float.IsNaN(levelUntilPastZ) ? Mathf.Min(rolloutExit.z, levelUntilPastZ) : rolloutExit.z;
                float targetStartZ = anchorZ - Mathf.Max(0f, extraLevelAfterAlign);
                approachStartZ = Mathf.Clamp(targetStartZ, touchdownZ + 500f, rolloutExit.z);
                if (rolloutExit.z - approachStartZ > 1f)
                {
                    Vector3 levelEnd = new Vector3(X0, startY, approachStartZ);
                    AddSubdividedStraightLine(rolloutExit, levelEnd, 24);
                    turnStartIndex = currentSplinePoints.Count - 1;
                }
            }

            // Add straight approach points along Runway 25R centerline heading South (-Z)
            int approachSteps = 60;
            for (int i = 1; i <= approachSteps; i++)
            {
                float t = (float)i / approachSteps;
                float z = Mathf.Lerp(approachStartZ, touchdownZ, t);
                currentSplinePoints.Add(new Vector3(X0, startY, z));
            }

            int touchdownIndex = currentSplinePoints.Count - 1;
            touchdownPointIndex = touchdownIndex;

            // Runway Rollout past touchdown
            int rolloutSteps = 30;
            for (int i = 1; i <= rolloutSteps; i++)
            {
                float t = (float)i / rolloutSteps;
                float z = Mathf.Lerp(touchdownZ, rolloutEndZ, t);
                currentSplinePoints.Add(new Vector3(X0, touchdownY, z));
            }

            // Apply continuous, gentle normal descent starting the moment the aircraft starts making the turn!
            ApplyDescentProfileFromTurnStart(turnStartIndex, startY, touchdownY, touchdownIndex);
        }

        /// <summary>
        /// Scales the elevation (Y) of the procedure spline smoothly from startY down to touchdownY,
        /// starting at turnStartIndex (the exact moment the aircraft begins making the turn).
        /// Uses a shallow, blended S-curve across the entire distance to produce a very gentle, realistic
        /// descent gradient (~1.2° to 2.2° CDFA) without any steep drops, easing into touchdown and runway rollout.
        /// </summary>
        private void ApplyDescentProfileFromTurnStart(int turnStartIndex, float startY, float touchdownY, int touchdownIndex)
        {
            if (turnStartIndex < 0 || touchdownIndex <= turnStartIndex || touchdownIndex >= currentSplinePoints.Count) return;

            // 1. Calculate cumulative horizontal (2D XZ) path distance from turnStartIndex to touchdownIndex
            float totalDescentPathDist = 0f;
            float[] cumDist = new float[touchdownIndex - turnStartIndex + 1];
            cumDist[0] = 0f;

            for (int i = turnStartIndex; i < touchdownIndex; i++)
            {
                Vector3 pA = currentSplinePoints[i];
                Vector3 pB = currentSplinePoints[i + 1];
                float seg2D = Mathf.Sqrt((pB.x - pA.x) * (pB.x - pA.x) + (pB.z - pA.z) * (pB.z - pA.z));
                totalDescentPathDist += seg2D;
                cumDist[i - turnStartIndex + 1] = totalDescentPathDist;
            }

            if (totalDescentPathDist < 10.0f) return;

            // 2. Apply gentle, shallow descent profile (~1.2° to 2.2° gradient)
            // Blends linear descent and SmoothStep ease to eliminate any steep dive appearance
            for (int i = turnStartIndex; i <= touchdownIndex; i++)
            {
                float u = Mathf.Clamp01(cumDist[i - turnStartIndex] / totalDescentPathDist);
                float tSmooth = u * u * (3.0f - 2.0f * u); // SmoothStep ease
                float t = Mathf.Lerp(u, tSmooth, 0.5f);     // 50% linear + 50% smooth ease
                float y = Mathf.Lerp(startY, touchdownY, t);

                Vector3 pt = currentSplinePoints[i];
                pt.y = y;
                currentSplinePoints[i] = pt;
            }

            // Rollout points past touchdownIndex remain firmly on runway elevation
            for (int i = touchdownIndex + 1; i < currentSplinePoints.Count; i++)
            {
                Vector3 pt = currentSplinePoints[i];
                pt.y = touchdownY;
                currentSplinePoints[i] = pt;
            }
        }

        #endregion

        #region In-Scene Billboards & Telemetry

        private void UpdateInSceneLabels()
        {
            Vector3 vorPos = GetVorAnchorPosition();

            if (vorLabelTextMesh != null)
            {
                vorLabelTextMesh.text =
                    "<b>VOR / DME [VHP1]</b>\n" +
                    "<size=20><color=#00E5FF>INITIAL APPROACH FIX (IAF)</color></size>\n" +
                    $"<size=16><color=#94A3B8>Elev: {vorPos.y * 3.28084f:F0} FT | Overhead: {vorOverheadAltitudeFeet:F0} FT</color></size>";

                vorLabelTextMesh.transform.position = vorPos + new Vector3(0f, 180f, 0f);
            }

            if (procedureBadgeTextMesh != null)
            {
                string procTitle = "";
                string subInfo = "";

                switch (activeType)
                {
                    case Slide14ReversalType.Turn45_180:
                        procTitle = "45° / 180° PROCEDURE TURN";
                        string catTime = (activeCategory == Slide14AircraftCategory.CatAB_60s) ? "Cat A/B (1 MIN / 60s)" : "Cat C/D/E (1 MIN 15s / 75s)";
                        subInfo = $"Overhead VOR -> Outbound -> {catTime} -> Inbound RWY 25R";
                        break;

                    case Slide14ReversalType.Turn80_260:
                        procTitle = "80° / 260° PROCEDURE TURN";
                        subInfo = "Overhead VOR -> Outbound -> Immediate 260° -> Inbound RWY 25R";
                        break;

                    case Slide14ReversalType.BaseTurn:
                        procTitle = "BASE TURN / TEARDROP";
                        subInfo = $"Overhead VOR -> Outbound {baseTurnAngle}° (L={baseTurnOutboundDistance:F0}m, R={baseTurnRadius:F0}m) -> Continuous Descent to RWY 25R";
                        break;

                    case Slide14ReversalType.Racetrack:
                        procTitle = "RACETRACK PATTERN";
                        subInfo = $"Overhead Runway 25R | Holding Stack +{racetrackAltitudeOffsetFeet:F0} FT | Rate-1 Turns";
                        break;
                }

                procedureBadgeTextMesh.text =
                    $"<b><color=#FFE500>{procTitle}</color></b>\n" +
                    $"<size=20><color=#FFFFFF>{subInfo}</color></size>";

                float badgeY = (activeType == Slide14ReversalType.Racetrack) ? 1550f : 750f;
                procedureBadgeTextMesh.transform.position = new Vector3(runwayCenterlineX + 900f, badgeY, 3800f);
            }
        }

        #endregion

        #region Progressive Line Drawing & Flight Kinematics Loop

        private IEnumerator ProcedureFlightRoutine()
        {
            while (true)
            {
                if (!isPaused && aircraftSlide14 != null && currentSplinePoints.Count > 1 && totalPathDistance > 1f)
                {
                    float metersPerSecond = flightSpeedKnots * 0.51444f * flightSpeedMultiplier;
                    float rolloutSpeedScale = 1.0f;
                    if (activeType != Slide14ReversalType.Racetrack &&
                        touchdownSplineDistance > 0f &&
                        currentDistanceAlongPath >= touchdownSplineDistance)
                    {
                        float rolloutSpan = Mathf.Max(1f, totalPathDistance - touchdownSplineDistance);
                        float decelT = Mathf.Clamp01((currentDistanceAlongPath - touchdownSplineDistance) / rolloutSpan);
                        rolloutSpeedScale = Mathf.Lerp(1.0f, Mathf.Clamp(rolloutMinSpeedMultiplier, 0.02f, 0.5f), Mathf.SmoothStep(0f, 1f, decelT));
                    }

                    currentDistanceAlongPath += metersPerSecond * rolloutSpeedScale * Time.deltaTime;

                    if (currentDistanceAlongPath >= totalPathDistance)
                    {
                        if (activeType != Slide14ReversalType.Racetrack && rolloutStopHoldSeconds > 0f && rolloutStopElapsed < rolloutStopHoldSeconds)
                        {
                            currentDistanceAlongPath = totalPathDistance;
                            rolloutStopElapsed += Time.deltaTime;
                        }
                        else
                        {
                            // Completed full procedure turn, rollout deceleration, and stop -> restart loop
                            ResetPlaybackState();
                            PositionAircraftAtDistance(0f);
                        }
                    }

                    PositionAircraftAtDistance(currentDistanceAlongPath);
                    UpdateDrawnLineUpToDistance(currentDistanceAlongPath);
                }
                yield return null;
            }
        }

        /// <summary>
        /// Updates the LineRenderer to dynamically draw the procedure line behind the moving aircraft
        /// using fast precalculated cumulative distances.
        /// </summary>
        private void UpdateDrawnLineUpToDistance(float distance)
        {
            if (procedurePathLine == null || currentSplinePoints == null || currentSplinePoints.Count < 2) return;
            if (cumulativeDistances == null || cumulativeDistances.Count != currentSplinePoints.Count)
            {
                RecalculateCumulativeDistances();
            }

            List<Vector3> drawnPoints = new List<Vector3>();
            drawnPoints.Add(currentSplinePoints[0]);

            int index = cumulativeDistances.BinarySearch(distance);
            int upToIndex = (index >= 0) ? index : ((~index) - 1);

            for (int i = 1; i <= upToIndex && i < currentSplinePoints.Count; i++)
            {
                drawnPoints.Add(currentSplinePoints[i]);
            }

            if (upToIndex >= 0 && upToIndex < currentSplinePoints.Count - 1)
            {
                float segStart = cumulativeDistances[upToIndex];
                float segEnd = cumulativeDistances[upToIndex + 1];
                float segLen = segEnd - segStart;
                float t = segLen > 0.0001f ? Mathf.Clamp01((distance - segStart) / segLen) : 0f;
                Vector3 tip = Vector3.Lerp(currentSplinePoints[upToIndex], currentSplinePoints[upToIndex + 1], t);
                drawnPoints.Add(tip);
            }

            procedurePathLine.positionCount = drawnPoints.Count;
            procedurePathLine.SetPositions(drawnPoints.ToArray());
        }

        /// <summary>
        /// Samples a continuous position along the active procedure spline at the specified cumulative distance
        /// in O(log N) using precalculated cumulative distance binary search.
        /// </summary>
        public Vector3 SampleSplinePosition(float dist)
        {
            if (currentSplinePoints == null || currentSplinePoints.Count == 0) return Vector3.zero;
            if (currentSplinePoints.Count == 1) return currentSplinePoints[0];
            if (cumulativeDistances == null || cumulativeDistances.Count != currentSplinePoints.Count)
            {
                RecalculateCumulativeDistances();
            }

            dist = Mathf.Clamp(dist, 0f, totalPathDistance);

            int index = cumulativeDistances.BinarySearch(dist);
            if (index >= 0)
            {
                return currentSplinePoints[index];
            }

            int nextIndex = ~index;
            if (nextIndex <= 0) return currentSplinePoints[0];
            if (nextIndex >= currentSplinePoints.Count) return currentSplinePoints[currentSplinePoints.Count - 1];

            int prevIndex = nextIndex - 1;
            float segStartDist = cumulativeDistances[prevIndex];
            float segEndDist = cumulativeDistances[nextIndex];
            float segLength = segEndDist - segStartDist;

            float t = segLength > 0.0001f ? (dist - segStartDist) / segLength : 0f;
            return Vector3.Lerp(currentSplinePoints[prevIndex], currentSplinePoints[nextIndex], t);
        }

        /// <summary>
        /// Positions and orients the aircraft smoothly along the procedure path.
        /// - Symmetric central difference sampling eliminates chord discretization jumps.
        /// - Anticipatory yaw rate calculation for natural Rate-1 banking.
        /// - Mathf.MoveTowards roll rate limiter prevents any banking oscillation or wobble.
        /// - True Quaternion.Slerp smoothing on currentFlightRot locks both the aircraft mesh
        ///   and cockpit camera together with zero jitter or desynchronization.
        /// </summary>
        public void PositionAircraftAtDistance(float distance)
        {
            if (aircraftSlide14 == null || currentSplinePoints == null || currentSplinePoints.Count < 2) return;

            Vector3 planePos = SampleSplinePosition(distance);

            // 1. Continuous forward tangent via symmetric central difference (cancels chord kinks)
            float sampleWindow = 45.0f;
            Vector3 aheadPos = SampleSplinePosition(Mathf.Min(totalPathDistance, distance + sampleWindow));
            Vector3 backPos = SampleSplinePosition(Mathf.Max(0f, distance - sampleWindow));
            Vector3 forwardVec = aheadPos - backPos;
            if (forwardVec.sqrMagnitude < 0.001f)
            {
                forwardVec = (distance + sampleWindow < totalPathDistance) ? (aheadPos - planePos) : (planePos - backPos);
            }
            Vector3 horizForward = new Vector3(forwardVec.x, 0f, forwardVec.z).normalized;
            if (horizForward.sqrMagnitude < 0.0001f) horizForward = Vector3.forward;

            // 2. Heading in degrees (0..360) + Display Heading (070° outbound -> 115°/150°/090° -> 250° RWY 25R inbound)
            float curYaw = Mathf.Atan2(horizForward.x, horizForward.z) * Mathf.Rad2Deg;
            if (curYaw < 0f) curYaw += 360f;
            currentHeading = curYaw;
            if (activeType != Slide14ReversalType.Racetrack)
            {
                // Reciprocal of RWY 25R (250°) is 070° outbound:
                // 070° outbound -> +45° turn = 115° | +80° turn = 150° | +20° base = 090° -> 250° aligned on RWY 25R
                currentDisplayHeading = Mathf.Repeat(curYaw + 70f, 360f);
            }
            else
            {
                currentDisplayHeading = curYaw;
            }

            // 3. Anticipatory bank kinematics with wide symmetric window for smooth real-life roll-in/roll-out
            float lookAheadBankDist = 260.0f;
            Vector3 futureAhead = SampleSplinePosition(Mathf.Min(totalPathDistance, distance + lookAheadBankDist + 80.0f));
            Vector3 futureBack = SampleSplinePosition(Mathf.Min(totalPathDistance, distance + lookAheadBankDist - 80.0f));
            Vector3 futureForward = (futureAhead - futureBack);
            Vector3 futureHoriz = new Vector3(futureForward.x, 0f, futureForward.z).normalized;
            if (futureHoriz.sqrMagnitude < 0.0001f) futureHoriz = horizForward;

            float futureYaw = Mathf.Atan2(futureHoriz.x, futureHoriz.z) * Mathf.Rad2Deg;
            if (futureYaw < 0f) futureYaw += 360f;
            float yawDelta = Mathf.DeltaAngle(curYaw, futureYaw);

            // Rate-1 turn target bank angle (smoothly ramped, max 25°)
            float targetBank = Mathf.Clamp(yawDelta * 1.4f, -maxBankAngle, maxBankAngle);

            // 4. Wings-level rollout constraint & realistic flare/touchdown/nose-drop on runway
            bool onFinalInbound = (Mathf.Abs(planePos.x - runwayCenterlineX) < 150f && Vector3.Dot(horizForward, Vector3.back) > 0.7f);
            float distToTd = planePos.z - runwayTouchdownPos.z;
            Quaternion lookRot = Quaternion.LookRotation(horizForward, Vector3.up);

            if (activeType != Slide14ReversalType.Racetrack &&
                onFinalInbound &&
                distToTd <= ATPL_LandingKinematics.DefaultNoseUpTrimStartDistance)
            {
                targetBank = 0f;
                horizForward = new Vector3(0f, 0f, -1f);
                ATPL_LandingKinematics.EvaluatePitchAndLift(
                    distToTd, 2.0f, out float pivotLift, out float unityEulerPitchX);
                if (distToTd <= 0f)
                {
                    float settleY = aircraftSlide14 != null
                        ? ATPL_LandingKinematics.GetRolloutSettleForScale(aircraftSlide14.transform.localScale.x)
                        : 0f;
                    planePos.y = runwayTouchdownPos.y + pivotLift + ATPL_LandingKinematics.EvaluateUnifiedRolloutSettle(distToTd, settleY);
                }
                else
                {
                    planePos.y = Mathf.Max(planePos.y, runwayTouchdownPos.y) + pivotLift;
                }
                lookRot = Quaternion.Euler(unityEulerPitchX, 180f, 0f);
            }

            // 5. MoveTowards bank rate limiter - gentle Rate-1 roll entry/exit with zero abrupt snap
            float effectiveBankSpeed = Mathf.Min(bankSmoothSpeed, 14.0f);
            currentBankAngle = Mathf.MoveTowards(currentBankAngle, targetBank, Time.deltaTime * effectiveBankSpeed);

            // Update flight phase description
            UpdateFlightPhase(planePos);

            // Update 45 Turn Text banner ("Fly for 1 minute" while on 45° leg, otherwise "45°/180° PROCEDURE TURN")
            Update45TurnText(distance);

            aircraftSlide14.transform.position = planePos;

            // 6. True Slerp-Smoothed Flight Rotation (negative angle banks INTO turn in Unity left-handed coords)
            Quaternion bankRot = Quaternion.AngleAxis(-currentBankAngle, horizForward);
            Quaternion targetFlightRot = bankRot * lookRot;

            if (distance < 1.0f || currentFlightRot == Quaternion.identity)
            {
                currentFlightRot = targetFlightRot;
            }
            else
            {
                currentFlightRot = Quaternion.Slerp(currentFlightRot, targetFlightRot, Time.deltaTime * 5.0f);
            }

            Quaternion baseRot = Quaternion.Euler(-90f, 0f, 0f);
            aircraftSlide14.transform.rotation = currentFlightRot * baseRot;
        }

        private void UpdateFlightPhase(Vector3 planePos)
        {
            Vector3 vorPos = GetVorAnchorPosition();
            float altFt = planePos.y * 3.28084f;
            currentAltitudeFeet = altFt;

            if (activeType == Slide14ReversalType.Racetrack)
            {
                if (Mathf.Abs(planePos.x - runwayCenterlineX) < 150f && Mathf.Abs(currentHeading - 180f) < 30f)
                {
                    currentPhaseDescription = "RACETRACK INBOUND (OVERHEAD RUNWAY 25R)";
                }
                else if (Mathf.Abs(planePos.x - (runwayCenterlineX + 2f * racetrackTurnRadius)) < 150f && (currentHeading < 30f || currentHeading > 330f))
                {
                    currentPhaseDescription = "RACETRACK OUTBOUND (PARALLEL LEG)";
                }
                else
                {
                    currentPhaseDescription = "RACETRACK HOLDING TURN (RATE 1)";
                }
                return;
            }

            if (planePos.z <= runwayTouchdownPos.z + 10f && Mathf.Abs(planePos.x - runwayCenterlineX) < 50f)
            {
                currentPhaseDescription = "RUNWAY TOUCHDOWN & ROLLOUT (RWY 25R)";
            }
            else if (planePos.z <= 4200f && Mathf.Abs(currentHeading - 180f) < 25f && Mathf.Abs(planePos.x - runwayCenterlineX) < 150f)
            {
                currentPhaseDescription = "FINAL APPROACH GLIDESLOPE DESCENT";
            }
            else if (Mathf.Abs(currentHeading - 180f) < 20f && Mathf.Abs(planePos.x - runwayCenterlineX) < 200f)
            {
                currentPhaseDescription = "ESTABLISHED INBOUND ON RUNWAY 25R";
            }
            else if (Vector3.Distance(new Vector3(planePos.x, 0f, planePos.z), new Vector3(vorPos.x, 0f, vorPos.z)) < 800f && planePos.z <= vorPos.z + 200f)
            {
                currentPhaseDescription = "OVERHEAD VOR FACILITY";
            }
            else if (Mathf.Abs(currentHeading - 360f) < 20f || currentHeading < 15f)
            {
                currentPhaseDescription = "OUTBOUND TRACKING FROM VOR";
            }
            else
            {
                currentPhaseDescription = "PROCEDURE TURN REVERSAL & DESCENT";
            }
        }

        private void Update45TurnText(float distance)
        {
            if (activeType != Slide14ReversalType.Turn45_180)
            {
                Reset45TurnText();
                return;
            }

            if (tmp45TurnText == null && img45Turn != null)
            {
                tmp45TurnText = img45Turn.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (tmp45TurnText == null) return;

            float triggerStart = triggerOnTurnArcStart ? leg45TurnStartDist : leg45StartDist;
            bool isOn45Leg = (distance >= triggerStart && distance <= leg45EndDist && leg45EndDist > triggerStart);
            string targetText = isOn45Leg ? text45TurnActiveLeg : text45TurnDefault;

            if (tmp45TurnText.text != targetText)
            {
                tmp45TurnText.text = targetText;
            }
        }

        public void Reset45TurnText()
        {
            if (tmp45TurnText == null && img45Turn != null)
            {
                tmp45TurnText = img45Turn.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (tmp45TurnText != null && !string.IsNullOrEmpty(text45TurnDefault))
            {
                if (tmp45TurnText.text != text45TurnDefault)
                {
                    tmp45TurnText.text = text45TurnDefault;
                }
            }
        }

        private void Update()
        {
            // Billboard in-scene text towards main camera
            if (billboardRoot != null)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    Quaternion rot = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
                    if (vorLabelTextMesh != null) vorLabelTextMesh.transform.rotation = rot;
                    if (procedureBadgeTextMesh != null) procedureBadgeTextMesh.transform.rotation = rot;
                }
            }
        }

        #endregion

        #region Public Control Actions

        private void ResetPlaybackState()
        {
            rolloutStopElapsed = 0f;
            currentDistanceAlongPath = 0f;
            currentBankAngle = 0f;
            currentFlightRot = Quaternion.identity;
        }

        public void SelectReversalType(Slide14ReversalType type)
        {
            Reset45TurnText();
            activeType = type;
            ResetPlaybackState();
            BuildActiveProcedureSpline();
            PositionAircraftAtDistance(0f);
            if (aircraftSlide14 != null) aircraftSlide14.transform.rotation = currentFlightRot * Quaternion.Euler(-90f, 0f, 0f);
            UpdateDrawnLineUpToDistance(0f);
            UpdateScreenSpaceImages();

            // Refocus camera smoothly to match the active procedure (e.g. dedicated Racetrack framing)
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.SetCameraView(camCtrl.CurrentView, immediate: false);
            }
        }

        public void SelectCategory(Slide14AircraftCategory cat)
        {
            Reset45TurnText();
            activeCategory = cat;
            if (activeType == Slide14ReversalType.Turn45_180)
            {
                ResetPlaybackState();
                BuildActiveProcedureSpline();
                PositionAircraftAtDistance(0f);
                UpdateDrawnLineUpToDistance(0f);
            }
        }

        public void SetFlightSpeedKnots(float knots)
        {
            flightSpeedKnots = Mathf.Clamp(knots, 90f, 250f);
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        public void ReplayProcedure()
        {
            ResetPlaybackState();
            isPaused = false;
            PositionAircraftAtDistance(0f);
            UpdateDrawnLineUpToDistance(0f);
        }

        #endregion

        #region Camera Accessors for ATPL_CameraController

        public Vector3 GetActiveTopViewPosition() => (activeType == Slide14ReversalType.Racetrack) ? topRadarRacetrackPosition : topRadarPosition;
        public Vector3 GetActiveTopViewEuler() => (activeType == Slide14ReversalType.Racetrack) ? topRadarRacetrackEuler : topRadarEuler;

        public Vector3 GetActiveSideViewPosition()
        {
            if (followAircraftInSideView && aircraftSlide14 != null)
            {
                Vector3 offset = (activeType == Slide14ReversalType.Racetrack)
                    ? sideViewRacetrackFollowOffset
                    : sideViewFollowOffset;
                return aircraftSlide14.transform.position + offset;
            }
            return (activeType == Slide14ReversalType.Racetrack) ? sideViewRacetrackPosition : sideViewPosition;
        }
        public Vector3 GetActiveSideViewEuler() => (activeType == Slide14ReversalType.Racetrack) ? sideViewRacetrackEuler : sideViewEuler;

        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraftSlide14 == null) return new Vector3(runwayCenterlineX, 750f, 3500f);
            Vector3 trueForward = currentFlightRot * Vector3.forward;
            Vector3 trueUp = currentFlightRot * Vector3.up;
            return aircraftSlide14.transform.position + (trueUp * cockpitHeightOffset) + (trueForward * cockpitForwardOffset);
        }

        public Vector3 GetActiveCockpitViewEuler()
        {
            if (aircraftSlide14 == null) return new Vector3(3f, 180f, 0f);
            return (currentFlightRot * Quaternion.Euler(cockpitPitchOffset, 0f, 0f)).eulerAngles;
        }

        #endregion
    }
}
