using System;
using System.Collections.Generic;
using UnityEngine;
using WeatherSystem;

namespace ATPL.Core
{
    public enum Slide08GatePhase
    {
        ApproachingGate = 0,       // Sliders locked at 1000 ft & 550 m until aircraft reaches just before Gate 1 (1,000 ft)
        PausedAtGate = 1,          // Paused right before Gate 1; Alt (300..1000) & RVR (200..800) unlocked; wait for Play Out
        ApproachingDaDhGate = 2,   // Passed Gate 1 legally; flying down glidepath toward Gate 2 (DA/DH near tower); sliders locked
        PausedAtDaDhGate = 3,      // Paused right before DA/DH Gate 2; Alt locked at 200 ft, ONLY RVR (200..800) unlocked
        PlayingScenario = 4        // Executing Go-Around from Gate 1, Go-Around from Gate 2, or Landing
    }
    /// <summary>
    /// Slide 08 Controller: Procedural Rules & Limitations (8.11 & 8.12 — 1,000 ft Approach Ban)
    /// 
    /// Oxford ATPL / EASA CAT.OP.MPA.305 Mandate:
    /// - Required Minima: RVR 550 m (CAT I ILS).
    /// - 1,000 ft AAL Approach Ban Gate: A pilot cannot continue an approach past 1,000 ft AAL
    ///   unless reported RVR is at or above required minima (>= 550 m).
    /// - Below 1,000 ft Continuation: If RVR drops below minima AFTER passing below 1,000 ft AAL,
    ///   the approach ban does not apply; the approach may be continued to land.
    /// 
    /// Pilot Directives for Slide 08:
    /// 1. Exactly driven by the 2 HTML sliders:
    ///    - Aircraft Altitude (AAL): 300 ft to 1,800 ft (determines if above or below 1,000 ft gate).
    ///    - ATC Reported RVR: 200 m to 800 m (required minima 550 m).
    /// 2. If Aircraft Alt < 1,000 ft OR Reported RVR >= 550 m -> Aircraft LANDS (same trajectory as Slide 01).
    /// 3. If Aircraft Alt >= 1,000 ft AND Reported RVR < 550 m -> Approach Ban is active (Ring glows RED).
    ///    As per pilot directive: "it passes the ring but does the missed approach procedure...
    ///    like try to land but mid landing goes away just like our mode 3 in slide 07".
    /// 4. 3 Camera Views: Cockpit POV, Side Profile, and Top Radar view.
    /// </summary>
    public class Slide08_ApproachBanController : MonoBehaviour
    {
        [Header("Slide 08 Active State")]
        [SerializeField] private bool isSlide08Active = false;
        public bool IsSlide08Active => isSlide08Active;

        [Header("HTML Sliders (State Evaluator)")]
        [Tooltip("Aircraft Height AAL in feet (300 ft to 1,000 ft when unlocked; locked at 1,000 ft before gate)")]
        [Range(300f, 1000f)]
        [SerializeField] private float aircraftAltAAL = 1000f;

        [Tooltip("ATC Reported RVR in meters (200 m to 800 m; locked at 550 m before gate)")]
        [Range(200f, 800f)]
        [SerializeField] private float reportedRVR = 550f;

        [Tooltip("Required CAT I RVR Minima in meters")]
        [SerializeField] private float requiredRVR = 550f;

        [Header("Approach Ban Gate Pause & Slider Lock Tuning")]
        [SerializeField] private float gateAltLockFeet = 1000f;
        [SerializeField] private float gateAltMinFeet = 300f;
        [SerializeField] private float rvrLockMeters = 550f;
        [SerializeField] private float pauseDistanceBeforeGate = 700f;
        [SerializeField] private Slide08GatePhase gatePhase = Slide08GatePhase.ApproachingGate;

        [Header("RVR-Driven Weather Integration (WeatherManager)")]
        [SerializeField] private bool enableRvrWeather = true;
        [SerializeField] private Color rvrFogColor = new Color(0.32f, 0.36f, 0.42f, 1f);
        [Range(0f, 0.05f)]
        [SerializeField] private float maxRvrFogIntensity = 0.0085f;
        [Tooltip("Keep Slide 08 aircraft visible through heavy RVR fog (uses ATPL/URP Lit (No Fog))")]
        [SerializeField] private bool keepAircraftVisibleInFog = true;
        [SerializeField] private Shader aircraftNoFogShader;
        [SerializeField] private float rvrMinRainSpeed = 28f;
        [SerializeField] private float rvrMaxRainSpeed = 80f;
        [SerializeField] private float rvrMinRainSize = 0.25f;
        [SerializeField] private float rvrMaxRainSize = 1.0f;
        [SerializeField] private float rvrMinCloudCoverage = 0.15f;
        [SerializeField] private float rvrMaxCloudCoverage = 1.0f;

        public float AircraftAltAAL
        {
            get => aircraftAltAAL;
            set
            {
                if (gatePhase != Slide08GatePhase.PausedAtGate) return;
                aircraftAltAAL = Mathf.Clamp(value, gateAltMinFeet, gateAltLockFeet);
                OnSliderValuesChanged();
            }
        }
        public float ReportedRVR
        {
            get => reportedRVR;
            set
            {
                if (!IsRvrSliderUnlocked) return;
                reportedRVR = Mathf.Clamp(value, 200f, 800f);
                OnSliderValuesChanged();
            }
        }
        public float RequiredRVR => requiredRVR;
        public Slide08GatePhase GatePhase => gatePhase;
        public bool IsAltSliderUnlocked => gatePhase == Slide08GatePhase.PausedAtGate;
        public bool IsRvrSliderUnlocked => gatePhase == Slide08GatePhase.PausedAtGate || gatePhase == Slide08GatePhase.PausedAtDaDhGate;
        public bool AreSlidersUnlocked => IsRvrSliderUnlocked;
        public bool CanPlayOut => gatePhase == Slide08GatePhase.PausedAtGate || gatePhase == Slide08GatePhase.PausedAtDaDhGate;

        public event Action OnGatePhaseOrValuesChanged;

        public bool IsBelow1000 => aircraftAltAAL < 1000f;
        public bool IsRvrLegal => reportedRVR >= requiredRVR;
        public bool WillPassGate1 => IsBelow1000 || IsRvrLegal;
        public bool WillLand => (gatePhase == Slide08GatePhase.PausedAtDaDhGate || gatePhase == Slide08GatePhase.ApproachingDaDhGate)
            ? (runwayInSight ?? true)
            : (gatePhase == Slide08GatePhase.PlayingScenario ? (playingSamples == landingSamples) : WillPassGate1);

        [Header("Runway 09 Geometry (Matches Slide 07 Direct VOR Touchdown & Rollout)")]
        [Tooltip("Transform of Touchdown_point for Runway 09 (auto-found in scene)")]
        [SerializeField] private Transform touchdownPointTransform;
        [Tooltip("Touchdown world position on runway surface (Slide 08 Y = 240 -> 242.4 at main-gear touchdown)")]
        [SerializeField] private Vector3 touchdownWorldPos = new Vector3(-845f, 240f, 192f);
        [Tooltip("Slide 08 touchdown base Y (aircraft touches down at +2.4 = 242.4)")]
        [SerializeField] private float slide08TouchdownY = 240f;
        [Tooltip("Slide 08 aircraft Y after nose-down derotation on runway rollout")]
        [SerializeField] private float slide08RolloutY = 210f;
        [Tooltip("Extra rollout distance (units) after nosewheel lowers to 0 deg")]
        [SerializeField] private float extraRolloutAfterNoseDown = 250f;
        private float landingTouchdownCumDist = 0f;
        private float prevDustDistance = 20000f;
        [SerializeField] private float glidepathAngle = 3.0f;
        [SerializeField] private float approachStartDistance = 20000f;
        [SerializeField] private float currentApproachDistance = 20000f;

        [Header("1,000 ft Approach Ban Gate Geometry")]
        [Tooltip("World position of the 1,000 ft Approach Ban Gate ring on 3° glidepath")]
        [SerializeField] private Vector3 banGatePosition = new Vector3(-842f, 850f, 12700f);
        [Tooltip("Radius of the holographic 1,000 ft Approach Ban ring")]
        [SerializeField] private float banGateRadius = 380f;
        [SerializeField] private float banGateLineWidth = 28f;

        [Header("200 ft DA/DH Gate Geometry")]
        private const float UnitsPerFoot = 0.72f;   // same visual height scale as the 1,000 ft gate
        private float daDhGateDistance;             // worked out from the altitude below
        [Tooltip("DA/DH altitude: sets where the second gate sits on the glidepath")]
        [SerializeField] private float daDhGateAltFeet = 200f;
        [Tooltip("Distance before DA/DH Gate where aircraft pauses for Minima check")]
        [SerializeField] private float pauseDistanceBeforeDaDhGate = 550f;
        [Tooltip("Radius of the holographic DA/DH Gate ring")]
        [SerializeField] private float daDhGateRadius = 320f;
        [SerializeField] private float daDhGateLineWidth = 24f;
        [SerializeField] private Vector3 daDhGatePosition = new Vector3(-845f, 475f, 4692f);

        [Header("Missed Approach (PANS-OPS / ICAO Standard Procedure Tuning)")]
        [Tooltip("Distance before runway threshold where missed approach is initiated (CAT I DH / MAPt zone)")]
        [SerializeField] private float missedApproachInitiationDist = 2500f;
        [Tooltip("Distance past runway threshold along extended centerline before initiating climbing right turn")]
        [SerializeField] private float straightClimbOverRunwayDist = 5500f;
        [Tooltip("Climb path angle (degrees) during missed approach climb (standard 5.0° to 5.5°)")]
        [Range(3.0f, 8.0f)]
        [SerializeField] private float missedApproachClimbAngle = 5.2f;
        [Tooltip("Turn radius for right climbing turn away from airfield into southern sector")]
        [SerializeField] private float missedApproachTurnRadius = 8500f;
        [Tooltip("Turn angle (degrees) to the right toward southern holding area")]
        [Range(30f, 90f)]
        [SerializeField] private float missedApproachTurnAngle = 65f;
        [Tooltip("Final straight climb-out distance along outbound track")]
        [SerializeField] private float outboundClimbDistance = 18000f;

        [Header("Dedicated Slide 08 Aircraft")]
        [SerializeField] private GameObject aircraftSlide08;
        [Tooltip("Aircraft scale multiplier in Inspector (Scale 500)")]
        [Range(1f, 2000f)]
        [SerializeField] private float aircraftScaleMultiplier = 500f;
        [SerializeField] private Vector3 aircraftScale = new Vector3(500f, 500f, 500f);
        [SerializeField] private Vector3 aircraftEulerOffset = new Vector3(-90f, 0f, 0f);

        [Header("Flight Speed & Controls (Inspector Adjustable)")]
        [Tooltip("Flight speed in world units per second (matches Slide 07 physical speed)")]
        [SerializeField] private float flightSpeedWorldUnits = 1800f;
        [Range(0.1f, 5.0f)]
        [SerializeField] private float flightSpeedMultiplier = 1.0f;
        [SerializeField] private bool isPaused = false;
        public bool IsPaused => isPaused;
        public float FlightSpeedMultiplier { get => flightSpeedMultiplier; set => flightSpeedMultiplier = value; }

        [Header("Flight Path Line Aesthetics (Inspector Controlled)")]
        [Range(10f, 200f)]
        [SerializeField] private float pathLineWidth = 45f;
        public float PathLineWidth { get => pathLineWidth; set => pathLineWidth = value; }

        [Header("Cockpit POV Tuning for Slide 08 (Inspector Controlled)")]
        [SerializeField] private float cockpitForwardOffset = 110f;
        [SerializeField] private float cockpitHeightOffset = 20f;
        [SerializeField] private float cockpitPitchOffset = 2.0f;

        [Header("Camera Views for Slide 08 (Inspector Controlled)")]
        [SerializeField] private bool followAircraftInSideView = true;
        [Header("Go-Around Side Camera Stop (Inspector Tweakable)")]
        [Tooltip("Stop following the aircraft in Side View once it climbs up during a go-around, letting it fly away")]
        [SerializeField] private bool stopSideCamFollowOnGoAround = true;
        [Tooltip("Where along the go-around climb-up the side camera stops (0 = initiation, 1.0 = end of climb-up / turn entry, >1 = into right turn)")]
        [Range(0.1f, 2.0f)]
        [SerializeField] private float goAroundCamStopClimbFraction = 0.95f;
        [Tooltip("Target Euler rotation the side camera smoothly rotates to when stopping on go-around")]
        [SerializeField] private Vector3 goAroundCamStopTargetEuler = new Vector3(5.185f, 220.213f, 0f);
        [Tooltip("Duration (seconds) for the smooth rotation when the side camera stops on go-around")]
        [Range(0.2f, 5.0f)]
        [SerializeField] private float goAroundCamRotateDuration = 1.75f;
        [SerializeField] private Vector3 sideViewFollowOffset = new Vector3(1100f, 200f, 0f);
        [SerializeField] private Vector3 sideViewPosition = new Vector3(8500f, 2200f, 8500f);
        [SerializeField] private Vector3 sideViewEuler = new Vector3(8f, -90f, 0f);
        [SerializeField] private Vector3 topViewPosition = new Vector3(-842f, 18000f, 6000f);
        [SerializeField] private Vector3 topViewEuler = new Vector3(90f, 180f, 0f);
        public bool FollowAircraftInSideView => followAircraftInSideView && aircraftSlide08 != null;

        // Active flight rotation (for dynamic cockpit tracking)
        private Quaternion currentFlightRot = Quaternion.identity;
        private float currentRollAngle = 0f;

        // Answer at the DA/DH gate; null until the pilot has chosen
        private bool? runwayInSight;
        public bool? RunwayInSight => runwayInSight;
        public bool IsGoingAroundFromDaDh => gatePhase == Slide08GatePhase.PlayingScenario && playingSamples == missedApproachGate2Samples;
        public bool IsGoingAroundFromGate1 => gatePhase == Slide08GatePhase.PlayingScenario && playingSamples == missedApproachGate1Samples;

        // Sampled path structures for missed approach
        private struct PathSample
        {
            public Vector3 position;
            public Vector3 forward;
            public float cumulativeDistance;
        }

        private List<PathSample> landingSamples = new List<PathSample>();
        private List<PathSample> missedApproachGate1Samples = new List<PathSample>();
        private List<PathSample> missedApproachGate2Samples = new List<PathSample>();
        private List<PathSample> playingSamples = null;
        private float currentDistanceAlongPath = 0f;
        private float gateCumDist = 0f;
        private float gatePauseCumDist = 0f;
        private float daDhGateCumDist = 0f;
        private float daDhGatePauseCumDist = 0f;
        private float gate1ClimbStartCumDist = 0f;
        private float gate1ClimbEndCumDist = 0f;
        private float gate2ClimbStartCumDist = 0f;
        private float gate2ClimbEndCumDist = 0f;
        private bool hasStoppedSideCamForGoAround = false;
        private float goAroundCamRotateElapsed = 0f;
        private Vector3 frozenSideCamPos = Vector3.zero;
        private bool wasSlide08WeatherActive = false;
        [SerializeField] [Range(0.5f, 1.0f)] private float skyboxSolidFogThreshold = 0.85f;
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
        private readonly Dictionary<Renderer, Material[]> originalAircraftMaterials = new Dictionary<Renderer, Material[]>();
        private readonly Dictionary<Renderer, Material[]> noFogAircraftMaterials = new Dictionary<Renderer, Material[]>();
        private bool isAircraftNoFogActive = false;

        // Live Inspector tracking for DA/DH gate
        private float lastDaDhGateDistance = -1f;
        private float lastDaDhGateRadius = -1f;
        private float lastDaDhGateLineWidth = -1f;

        // 3D Visual Objects
        [Header("3D Text Visibility")]
        [SerializeField] private bool show3DTexts = false;
        public bool Show3DTexts { get => show3DTexts; set => show3DTexts = value; }

        private GameObject slide08Root;
        private LineRenderer banGateRing;
        private LineRenderer daDhGateRing;
        private LineRenderer landingPathLine;
        private LineRenderer missedApproachPathLine;
        private TextMesh labelBanGate;
        private TextMesh labelDaDhGate;
        private TextMesh labelBanStatus;
        private TextMesh labelRwy09;
        private TextMesh labelMAPt;
        private TextMesh labelClimbTurn;

        // Cached other slide aircraft
        private GameObject slide01And02Aircraft;
        private GameObject slide03Aircraft;
        private GameObject slide04Aircraft;
        private GameObject slide05Aircraft;
        private GameObject slide06Aircraft;
        private GameObject slide07Aircraft;

        private void Awake()
        {
            FindSceneReferences();
            BuildFlightPaths();
        }

        private void Start()
        {
            if (isSlide08Active)
            {
                ActivateSlide08();
            }
        }

        private void OnValidate()
        {
            UpdateDaDhGateWorldPosition();
            if (Application.isPlaying && isSlide08Active)
            {
                SyncLiveDaDhGateInspectorChanges();
            }
        }

        private void UpdateDaDhGateWorldPosition()
        {
            float rad = glidepathAngle * Mathf.Deg2Rad;
            float daDhHeight = daDhGateAltFeet * UnitsPerFoot;
            daDhGateDistance = daDhHeight / Mathf.Tan(rad);
            daDhGatePosition = new Vector3(
                touchdownWorldPos.x,
                touchdownWorldPos.y + daDhHeight,
                touchdownWorldPos.z + daDhGateDistance);
        }

        private void SyncLiveDaDhGateInspectorChanges()
        {
            if (Mathf.Approximately(lastDaDhGateDistance, daDhGateDistance) &&
                Mathf.Approximately(lastDaDhGateRadius, daDhGateRadius) &&
                Mathf.Approximately(lastDaDhGateLineWidth, daDhGateLineWidth))
            {
                return;
            }

            lastDaDhGateDistance = daDhGateDistance;
            lastDaDhGateRadius = daDhGateRadius;
            lastDaDhGateLineWidth = daDhGateLineWidth;

            UpdateDaDhGateWorldPosition();
            BuildFlightPaths();
            RefreshDaDhGateRingTransform();
            if (gatePhase == Slide08GatePhase.PausedAtDaDhGate)
            {
                currentDistanceAlongPath = daDhGatePauseCumDist;
                PositionAircraftOnSamples(landingSamples, currentDistanceAlongPath);
            }
            UpdateVisualsAndLines();
        }

        public void FindSceneReferences()
        {
            if (slide01And02Aircraft == null) slide01And02Aircraft = GameObject.Find("Low Poly Filler Flight");
            if (slide03Aircraft == null) slide03Aircraft = GameObject.Find("Low Poly Filler Flight_ for_slide_03");
            if (slide04Aircraft == null) slide04Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_04");
            if (slide05Aircraft == null) slide05Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_05");
            if (slide06Aircraft == null) slide06Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_06");
            if (slide07Aircraft == null) slide07Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_07");

            // Unified Runway 1 Touchdown Point (matches Slide 02)
            touchdownWorldPos = ATPL_LandingKinematics.Runway1TouchdownPos;

            // Calculate exact 1,000 ft Gate position on 3° glidepath if at default
            float rad = glidepathAngle * Mathf.Deg2Rad;
            float gateHeight = 1000f * 0.72f; // Scaled visual AAL height
            float gateDist = gateHeight / Mathf.Tan(rad);
            banGatePosition = new Vector3(touchdownWorldPos.x, touchdownWorldPos.y + gateHeight, touchdownWorldPos.z + gateDist);

            UpdateDaDhGateWorldPosition();

            EnsureSlide08AircraftExists();
        }

        private void EnsureSlide08AircraftExists()
        {
            Vector3 targetScale = (aircraftScaleMultiplier > 0.01f)
                ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                : aircraftScale;

            if (aircraftSlide08 != null)
            {
                aircraftSlide08.transform.localScale = targetScale;
                return;
            }

            var existing = GameObject.Find("Low Poly Filler Flight_for_slide_08");
            if (existing != null)
            {
                aircraftSlide08 = existing;
                aircraftSlide08.transform.localScale = targetScale;
                return;
            }

            GameObject template = GameObject.Find("Low Poly Filler Flight");
            if (template == null) template = GameObject.Find("Low Poly Filler Flight (5)");
            if (template != null)
            {
                aircraftSlide08 = Instantiate(template);
                aircraftSlide08.name = "Low Poly Filler Flight_for_slide_08";
                aircraftSlide08.transform.localScale = targetScale;
            }
        }

        private void IsolateOtherSlideAircraft()
        {
            if (slide01And02Aircraft != null) slide01And02Aircraft.SetActive(false);
            if (slide03Aircraft != null) slide03Aircraft.SetActive(false);
            if (slide04Aircraft != null) slide04Aircraft.SetActive(false);
            if (slide05Aircraft != null) slide05Aircraft.SetActive(false);
            if (slide06Aircraft != null) slide06Aircraft.SetActive(false);
            if (slide07Aircraft != null) slide07Aircraft.SetActive(false);
        }

        public void ActivateSlide08()
        {
            isSlide08Active = true;
            SetCockpitCameraFarClip(100000f);
            FindSceneReferences();
            EnsureSlide08AircraftExists();
            IsolateOtherSlideAircraft();

            if (aircraftSlide08 != null)
            {
                aircraftSlide08.SetActive(true);
                if (keepAircraftVisibleInFog)
                {
                    SetAircraftNoFogVisibility(true);
                }
            }

            BuildFlightPaths();
            BuildVisualDioramaElements();
            if (!show3DTexts)
            {
                Remove3DTexts();
            }

            RestartPreGateApproach();

            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.SetCameraView(ATPLCameraView.SideProfile, immediate: true);
            }
        }

        public void RestartPreGateApproach()
        {
            aircraftAltAAL = gateAltLockFeet;
            reportedRVR = rvrLockMeters;
            gatePhase = Slide08GatePhase.ApproachingGate;
            playingSamples = null;
            runwayInSight = null;
            currentRollAngle = 0f;
            hasStoppedSideCamForGoAround = false;
            goAroundCamRotateElapsed = 0f;
            isPaused = false;
            currentApproachDistance = approachStartDistance;
            currentDistanceAlongPath = 0f;

            ApplyRvrWeather();
            UpdateVisualsAndLines();
            PositionAircraftOnSamples(landingSamples, 0f);
            OnGatePhaseOrValuesChanged?.Invoke();
        }

        /// <summary>The DA/DH decision: land if the runway is in sight, otherwise go around.</summary>
        public void AnswerRunwayInSight(bool inSight)
        {
            if (gatePhase != Slide08GatePhase.PausedAtDaDhGate) return;
            runwayInSight = inSight;
            PlayOutScenario();
        }

        public void PlayOutScenario()
        {
            if (gatePhase == Slide08GatePhase.PausedAtGate)
            {
                if (WillPassGate1)
                {
                    // Passed Gate 1 legally -> continue down glidepath to Gate 2 (DA/DH near tower)
                    gatePhase = Slide08GatePhase.ApproachingDaDhGate;
                    playingSamples = null;
                }
                else
                {
                    // Approach Ban Active at 1,000 ft Gate -> Go Around right from Gate 1!
                    playingSamples = missedApproachGate1Samples;
                    hasStoppedSideCamForGoAround = false;
                    goAroundCamRotateElapsed = 0f;
                    gatePhase = Slide08GatePhase.PlayingScenario;
                }
                isPaused = false;
                UpdateVisualsAndLines();
                OnGatePhaseOrValuesChanged?.Invoke();
                return;
            }

            if (gatePhase == Slide08GatePhase.PausedAtDaDhGate && runwayInSight.HasValue)
            {
                // At DA/DH: runway in sight -> land on RWY 25R; not in sight -> go around
                playingSamples = runwayInSight.Value ? landingSamples : missedApproachGate2Samples;
                hasStoppedSideCamForGoAround = false;
                goAroundCamRotateElapsed = 0f;
                gatePhase = Slide08GatePhase.PlayingScenario;
                isPaused = false;
                UpdateVisualsAndLines();
                OnGatePhaseOrValuesChanged?.Invoke();
            }
        }

        public void DeactivateSlide08()
        {
            isSlide08Active = false;

            if (aircraftSlide08 != null)
            {
                aircraftSlide08.SetActive(false);
            }

            if (slide08Root != null)
            {
                slide08Root.SetActive(false);
            }

            // Restore base aircraft for Slide 01 and Slide 02
            if (slide01And02Aircraft != null)
            {
                slide01And02Aircraft.SetActive(true);
            }

            ClearRvrWeather();
            SetAircraftNoFogVisibility(false);

            // Restore Cockpit_POV_Camera far clipping plane to normal 10000 when leaving Slide 08
            SetCockpitCameraFarClip(10000f);
        }

        private void SetCockpitCameraFarClip(float farDist)
        {
            var camObj = GameObject.Find("Cockpit_POV_Camera");
            if (camObj != null)
            {
                var cam = camObj.GetComponent<Camera>();
                if (cam != null) cam.farClipPlane = farDist;
            }
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        public void OnSliderValuesChanged()
        {
            if (gatePhase == Slide08GatePhase.PausedAtGate)
            {
                currentDistanceAlongPath = EvaluateDistanceForAlt(aircraftAltAAL);
                PositionAircraftOnSamples(landingSamples, currentDistanceAlongPath);
            }
            else if (gatePhase == Slide08GatePhase.PausedAtDaDhGate)
            {
                currentDistanceAlongPath = daDhGatePauseCumDist;
                PositionAircraftOnSamples(landingSamples, currentDistanceAlongPath);
            }
            ApplyRvrWeather();
            UpdateVisualsAndLines();
            OnGatePhaseOrValuesChanged?.Invoke();
        }

        private List<PathSample> GetActivePreviewSamples()
        {
            if (gatePhase == Slide08GatePhase.PausedAtDaDhGate)
            {
                return WillLand ? landingSamples : missedApproachGate2Samples;
            }
            if (gatePhase == Slide08GatePhase.ApproachingDaDhGate)
            {
                return landingSamples;
            }
            if (gatePhase == Slide08GatePhase.PlayingScenario && playingSamples != null)
            {
                return playingSamples;
            }
            return WillPassGate1 ? landingSamples : missedApproachGate1Samples;
        }

        private float EvaluateDistanceForAlt(float altFeet)
        {
            if (altFeet >= gateAltLockFeet) return gatePauseCumDist;
            float rad = glidepathAngle * Mathf.Deg2Rad;
            float horizDist = Mathf.Max(altFeet, gateAltMinFeet) * UnitsPerFoot / Mathf.Tan(rad);
            float cumDist = (approachStartDistance - horizDist) / Mathf.Max(0.1f, Mathf.Cos(rad));
            return Mathf.Clamp(cumDist, gatePauseCumDist, daDhGatePauseCumDist);
        }

        private void ApplyRvrWeather()
        {
            if (!enableRvrWeather || !isSlide08Active) return;

            // Lower RVR (200m) -> heaviest rain/fog (1.0); Higher RVR (800m) -> clear/minimal rain (0.0)
            float weatherT = Mathf.InverseLerp(800f, 200f, Mathf.Clamp(reportedRVR, 200f, 800f));
            float fogCurve = Mathf.Pow(weatherT, 1.4f);

            Color currentFogColor = Color.Lerp(new Color(0.65f, 0.72f, 0.82f, 1f), rvrFogColor, weatherT);
            float currentFogDensity = weatherT > 0.001f ? Mathf.Lerp(0f, maxRvrFogIntensity, fogCurve) : 0f;

            var wm = WeatherManager.Instance != null ? WeatherManager.Instance : FindFirstObjectByType<WeatherManager>();
            if (wm != null)
            {
                // Rain removed from Step 8 per request (fog, skybox fog & clouds remain)
                wm.SetRainIntensity(0f);
                wm.SetBaseRainSpeed(Mathf.Lerp(rvrMinRainSpeed, rvrMaxRainSpeed, weatherT));
                wm.SetRainParticleSize(Mathf.Lerp(rvrMinRainSize, rvrMaxRainSize, weatherT));
                wm.SetCloudCoverage(Mathf.Lerp(rvrMinCloudCoverage, rvrMaxCloudCoverage, weatherT));
                wm.SetCloudDensity(Mathf.Lerp(0.2f, 1.0f, weatherT));
                wm.SetWindStrength(Mathf.Lerp(0.15f, 0.75f, weatherT));
                wm.SetFogColor(currentFogColor);
                wm.SetFogIntensity(currentFogDensity);
                wasSlide08WeatherActive = true;
            }
            else if (weatherT > 0.001f)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = currentFogColor;
                RenderSettings.fogDensity = currentFogDensity;
                wasSlide08WeatherActive = true;
            }
            else
            {
                RenderSettings.fog = false;
            }

            ApplySkyboxFog(weatherT, fogCurve, currentFogColor);
        }

        private void ApplySkyboxFog(float weatherT, float fogCurve, Color currentFogColor)
        {
            if (weatherT <= 0.001f)
            {
                RestoreSkyboxFog();
                return;
            }

            // Lazily cache and clone the active skybox so the project asset is never modified
            if (!hasCachedSkyboxProps)
            {
                savedOriginalSkybox = RenderSettings.skybox;
                if (savedOriginalSkybox != null)
                {
                    runtimeFogSkyboxMat = new Material(savedOriginalSkybox)
                    {
                        name = savedOriginalSkybox.name + "_Slide08FogRuntime"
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

            float skyBlend = Mathf.Clamp01(Mathf.Lerp(0f, 1f, Mathf.Pow(weatherT, 1.15f)));
            if (runtimeFogSkyboxMat != null)
            {
                if (runtimeFogSkyboxMat.HasProperty("_Tint"))
                {
                    // Skybox/6 Sided multiplies _Tint * 2, so scale target fog color by 0.5 for neutral brightness match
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

            // Apply seamless fog background to all active cameras (Cockpit POV, Side Profile, Top Radar)
            bool useSolidFogBg = weatherT >= skyboxSolidFogThreshold;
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

        private void ClearRvrWeather()
        {
            RestoreSkyboxFog();
            if (!wasSlide08WeatherActive) return;
            wasSlide08WeatherActive = false;

            var wm = WeatherManager.Instance != null ? WeatherManager.Instance : FindFirstObjectByType<WeatherManager>();
            if (wm != null)
            {
                wm.SetWeather(WeatherType.Sunny, 0.5f);
                wm.SetRainIntensity(0f);
                wm.SetBaseRainSpeed(40f);
                wm.SetRainParticleSize(0.25f);
                wm.SetFogIntensity(0f);
            }
            RenderSettings.fog = false;
        }

        #region Flight Path Generation (Glidepath & Mid-Landing Fly-Away)

        private void BuildFlightPaths()
        {
            float rad = glidepathAngle * Mathf.Deg2Rad;

            // 1. Full Landing Path (Straight-in 3° slope to touchdown & rollout - Slide 01 parity)
            List<Vector3> landPts = new List<Vector3>();
            int landSteps = 100;
            for (int i = 0; i <= landSteps; i++)
            {
                float t = i / (float)landSteps;
                float dist = Mathf.Lerp(approachStartDistance, 0f, t);
                float height = dist * Mathf.Tan(rad);
                landPts.Add(new Vector3(touchdownWorldPos.x, touchdownWorldPos.y + height, touchdownWorldPos.z + dist));
            }
            // Rollout along runway concrete
            int rolloutSteps = 25;
            for (int i = 1; i <= rolloutSteps; i++)
            {
                float t = i / (float)rolloutSteps;
                float rolloutDist = Mathf.Lerp(0f, 1500f + Mathf.Max(0f, extraRolloutAfterNoseDown), t);
                landPts.Add(new Vector3(touchdownWorldPos.x, touchdownWorldPos.y, touchdownWorldPos.z - rolloutDist));
            }
            landingSamples = BuildParameterizedSamples(landPts);
            landingTouchdownCumDist = (landSteps < landingSamples.Count) ? landingSamples[landSteps].cumulativeDistance : 0f;

            float slopeCos = Mathf.Max(0.1f, Mathf.Cos(rad));
            float gateHorizDist = Mathf.Max(0f, banGatePosition.z - touchdownWorldPos.z);
            gateCumDist = Mathf.Max(0f, (approachStartDistance - gateHorizDist) / slopeCos);
            gatePauseCumDist = Mathf.Clamp(gateCumDist - pauseDistanceBeforeGate, 100f, gateCumDist);

            UpdateDaDhGateWorldPosition();
            float daDhHorizDist = Mathf.Max(0f, daDhGatePosition.z - touchdownWorldPos.z);
            daDhGateCumDist = Mathf.Max(gateCumDist + 100f, (approachStartDistance - daDhHorizDist) / slopeCos);
            daDhGatePauseCumDist = Mathf.Clamp(daDhGateCumDist - pauseDistanceBeforeDaDhGate, gateCumDist + 50f, daDhGateCumDist);

            // 2. Missed Approach paths starting directly at each gate (Gate 1 = 1,000 ft, Gate 2 = DA/DH near tower)
            missedApproachGate1Samples = BuildMissedApproachFromDist(gateHorizDist, rad, out gate1ClimbStartCumDist, out gate1ClimbEndCumDist);
            missedApproachGate2Samples = BuildMissedApproachFromDist(daDhHorizDist, rad, out gate2ClimbStartCumDist, out gate2ClimbEndCumDist);

            // Immediately update LineRenderers if diorama is active
            if (landingPathLine != null && landingSamples != null && landingSamples.Count > 0)
            {
                landingPathLine.positionCount = landingSamples.Count;
                for (int i = 0; i < landingSamples.Count; i++)
                {
                    landingPathLine.SetPosition(i, landingSamples[i].position);
                }
            }

            RefreshMissedApproachLineRenderer();
        }

        private List<PathSample> BuildMissedApproachFromDist(float initiationDist, float glideRad, out float climbStartCumDist, out float climbEndCumDist)
        {
            List<Vector3> missPts = new List<Vector3>();

            // Stage 1: Inbound 3.0° descent from approachStartDistance down to the gate initiation point
            int s1Steps = 60;
            for (int i = 0; i <= s1Steps; i++)
            {
                float t = i / (float)s1Steps;
                float dist = Mathf.Lerp(approachStartDistance, initiationDist, t);
                float height = dist * Mathf.Tan(glideRad);
                missPts.Add(new Vector3(touchdownWorldPos.x, touchdownWorldPos.y + height, touchdownWorldPos.z + dist));
            }

            // Stage 2: Smooth flare & climb on extended runway centerline directly from the gate point
            Vector3 gaPos = missPts[missPts.Count - 1];
            float climbRad = missedApproachClimbAngle * Mathf.Deg2Rad;
            float s2EndZ = touchdownWorldPos.z - straightClimbOverRunwayDist;
            float L = Mathf.Max(500f, gaPos.z - s2EndZ);
            float y0 = gaPos.y;
            float y1 = Mathf.Max(touchdownWorldPos.y + 850f, y0 + L * 0.6f * Mathf.Tan(climbRad));
            float m0 = -L * Mathf.Tan(glideRad);
            float m1 = L * Mathf.Tan(climbRad);

            int s2Steps = 40;
            for (int i = 1; i <= s2Steps; i++)
            {
                float u = i / (float)s2Steps;
                float z = gaPos.z - u * L;
                float y = EvaluateCubicHermite(y0, y1, m0, m1, u);
                missPts.Add(new Vector3(touchdownWorldPos.x, y, z));
            }

            // Stage 3: Climbing right turn away from airport
            Vector3 turnStart = missPts[missPts.Count - 1];
            int s3Steps = 50;
            for (int i = 1; i <= s3Steps; i++)
            {
                float t = i / (float)s3Steps;
                float angleRad = (t * missedApproachTurnAngle) * Mathf.Deg2Rad;
                float dx = -missedApproachTurnRadius * (1f - Mathf.Cos(angleRad));
                float dz = -missedApproachTurnRadius * Mathf.Sin(angleRad);
                float horizDist = missedApproachTurnRadius * angleRad;
                float y = turnStart.y + horizDist * Mathf.Tan(climbRad);
                missPts.Add(new Vector3(turnStart.x + dx, y, turnStart.z + dz));
            }

            // Stage 4: Outbound straight climb along final heading
            Vector3 s4Start = missPts[missPts.Count - 1];
            float finalAngleRad = missedApproachTurnAngle * Mathf.Deg2Rad;
            float dirX = -Mathf.Sin(finalAngleRad);
            float dirZ = -Mathf.Cos(finalAngleRad);
            int s4Steps = 45;
            for (int i = 1; i <= s4Steps; i++)
            {
                float t = i / (float)s4Steps;
                float d = outboundClimbDistance * t;
                float y = s4Start.y + d * Mathf.Tan(climbRad);
                missPts.Add(new Vector3(s4Start.x + dirX * d, y, s4Start.z + dirZ * d));
            }

            List<PathSample> result = BuildParameterizedSamples(missPts);
            climbStartCumDist = (s1Steps < result.Count) ? result[s1Steps].cumulativeDistance : 0f;
            int s2EndIdx = s1Steps + s2Steps;
            climbEndCumDist = (s2EndIdx < result.Count) ? result[s2EndIdx].cumulativeDistance : climbStartCumDist;
            return result;
        }

        private void RefreshMissedApproachLineRenderer()
        {
            if (missedApproachPathLine == null) return;
            List<PathSample> activeMiss = (gatePhase == Slide08GatePhase.PausedAtDaDhGate ||
                                           (gatePhase == Slide08GatePhase.PlayingScenario && playingSamples == missedApproachGate2Samples))
                ? missedApproachGate2Samples
                : missedApproachGate1Samples;

            if (activeMiss != null && activeMiss.Count > 0)
            {
                missedApproachPathLine.positionCount = activeMiss.Count;
                for (int i = 0; i < activeMiss.Count; i++)
                {
                    missedApproachPathLine.SetPosition(i, activeMiss[i].position);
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

                if (fwd.sqrMagnitude < 0.0001f) fwd = -Vector3.forward;

                samples.Add(new PathSample
                {
                    position = pts[i],
                    forward = fwd,
                    cumulativeDistance = dist
                });
            }
            return samples;
        }

        private float EvaluateCubicHermite(float p0, float p1, float v0, float v1, float u)
        {
            float u2 = u * u;
            float u3 = u2 * u;
            return (2f * u3 - 3f * u2 + 1f) * p0 +
                   (u3 - 2f * u2 + u) * v0 +
                   (-2f * u3 + 3f * u2) * p1 +
                   (u3 - u2) * v1;
        }

        #endregion

        #region Visual Diorama Elements (Ring, Lines & Labels)

        private void BuildVisualDioramaElements()
        {
            if (slide08Root != null)
            {
                slide08Root.SetActive(true);
                return;
            }

            slide08Root = new GameObject("Slide08_ApproachBanDioramaRoot");

            // 1. 3D 1,000 ft Approach Ban Gate Ring (standing in XY plane perpendicular to -Z approach)
            GameObject ringObj = new GameObject("BanGateRing_1000ft");
            ringObj.transform.SetParent(slide08Root.transform, false);
            ringObj.transform.position = banGatePosition;

            banGateRing = ringObj.AddComponent<LineRenderer>();
            banGateRing.useWorldSpace = false;
            banGateRing.loop = true;
            banGateRing.positionCount = 64;
            banGateRing.startWidth = banGateLineWidth;
            banGateRing.endWidth = banGateLineWidth;
            banGateRing.material = CreateUnlitMaterial(Color.yellow);

            for (int i = 0; i < 64; i++)
            {
                float angle = i * Mathf.PI * 2f / 64f;
                float x = Mathf.Cos(angle) * banGateRadius;
                float y = Mathf.Sin(angle) * banGateRadius;
                banGateRing.SetPosition(i, new Vector3(x, y, 0f));
            }

            // 1b. 3D 200 ft DA/DH Gate Ring (Near Tower - live Inspector tweakable)
            GameObject daDhRingObj = new GameObject("DaDhGateRing_200ft");
            daDhRingObj.transform.SetParent(slide08Root.transform, false);
            daDhRingObj.transform.position = daDhGatePosition;

            daDhGateRing = daDhRingObj.AddComponent<LineRenderer>();
            daDhGateRing.useWorldSpace = false;
            daDhGateRing.loop = true;
            daDhGateRing.positionCount = 64;
            daDhGateRing.startWidth = daDhGateLineWidth;
            daDhGateRing.endWidth = daDhGateLineWidth;
            daDhGateRing.material = CreateUnlitMaterial(Color.green);
            RefreshDaDhGateRingTransform();

            lastDaDhGateDistance = daDhGateDistance;
            lastDaDhGateRadius = daDhGateRadius;
            lastDaDhGateLineWidth = daDhGateLineWidth;

            // 2. 3D Text Labels (Disabled if show3DTexts is false)
            if (show3DTexts)
            {
                labelBanGate = CreateTextMesh(slide08Root.transform, "Label_BanGate",
                    "1,000 FT AAL APPROACH BAN GATE\n<size=20><color=#FCD34D>(CAT.OP.MPA.305 CUT-OFF)</color></size>",
                    banGatePosition + new Vector3(0f, banGateRadius + 220f, 0f), new Color(1f, 0.85f, 0.2f), 32, 2.2f);

                labelDaDhGate = CreateTextMesh(slide08Root.transform, "Label_DaDhGate",
                    "200 FT DA/DH GATE\n<size=20><color=#38BDF8>(MINIMA CHECK — GO AROUND IF NO VISUAL)</color></size>",
                    daDhGatePosition + new Vector3(0f, daDhGateRadius + 200f, 0f), new Color(0.22f, 0.74f, 0.97f), 30, 2.0f);

                labelBanStatus = CreateTextMesh(slide08Root.transform, "Label_BanStatus",
                    "APPROACH STATUS",
                    banGatePosition + new Vector3(0f, -banGateRadius - 160f, 0f), Color.white, 30, 2.0f);

                labelRwy09 = CreateTextMesh(slide08Root.transform, "Label_Rwy09",
                    "RWY 25R THRESHOLD\n<size=20><color=#00FF88>CAT I Touchdown Zone</color></size>",
                    touchdownWorldPos + new Vector3(0f, 350f, 400f), new Color(0.2f, 1f, 0.6f), 30, 2.0f);

                float maptDist = missedApproachInitiationDist;
                Vector3 maptPos = new Vector3(touchdownWorldPos.x, touchdownWorldPos.y + (maptDist * Mathf.Tan(glidepathAngle * Mathf.Deg2Rad)), touchdownWorldPos.z + maptDist);
                labelMAPt = CreateTextMesh(slide08Root.transform, "Label_MAPt",
                    "MISSED APPROACH POINT (MAPt)\n<size=20><color=#FCD34D>Straight Climb Ahead on Runway Heading</color></size>",
                    maptPos + new Vector3(0f, 260f, 0f), new Color(1f, 0.85f, 0.2f), 28, 2.0f);

                Vector3 turnStartPos = new Vector3(touchdownWorldPos.x, touchdownWorldPos.y + 850f, touchdownWorldPos.z - straightClimbOverRunwayDist);
                labelClimbTurn = CreateTextMesh(slide08Root.transform, "Label_ClimbTurn",
                    "CLIMBING TURN TO SAFE SECTOR\n<size=20><color=#10B981>Right Turn Away from Northern Mountain Hazard</color></size>",
                    turnStartPos + new Vector3(0f, 350f, 0f), new Color(0.3f, 0.9f, 1f), 28, 2.0f);
            }

            // 7. Flight Path Lines
            landingPathLine = CreateLine(slide08Root.transform, "Line_LandingPath", new Color(0.06f, 0.85f, 0.5f, 0.95f), pathLineWidth);
            if (landingSamples != null && landingSamples.Count > 0)
            {
                landingPathLine.positionCount = landingSamples.Count;
                for (int i = 0; i < landingSamples.Count; i++)
                {
                    landingPathLine.SetPosition(i, landingSamples[i].position);
                }
            }

            missedApproachPathLine = CreateLine(slide08Root.transform, "Line_MissedApproachPath", new Color(0.96f, 0.62f, 0.1f, 0.95f), pathLineWidth);
            RefreshMissedApproachLineRenderer();
        }

        private void RefreshDaDhGateRingTransform()
        {
            if (daDhGateRing == null) return;
            daDhGateRing.transform.position = daDhGatePosition;
            daDhGateRing.startWidth = daDhGateLineWidth;
            daDhGateRing.endWidth = daDhGateLineWidth;
            for (int i = 0; i < 64; i++)
            {
                float angle = i * Mathf.PI * 2f / 64f;
                float x = Mathf.Cos(angle) * daDhGateRadius;
                float y = Mathf.Sin(angle) * daDhGateRadius;
                daDhGateRing.SetPosition(i, new Vector3(x, y, 0f));
            }
            if (labelDaDhGate != null)
            {
                labelDaDhGate.transform.position = daDhGatePosition + new Vector3(0f, daDhGateRadius + 200f, 0f);
            }
        }

        private void UpdateVisualsAndLines()
        {
            bool gate1Cleared = WillPassGate1;
            bool cleared = WillLand;

            Color greenCol = new Color(0.1f, 0.85f, 0.4f, 1f);
            Color redCol = new Color(0.95f, 0.2f, 0.2f, 1f);

            // Gate 1 Ring Color (1,000 ft Approach Ban Gate)
            Color gate1Color = (gatePhase == Slide08GatePhase.ApproachingDaDhGate || gatePhase == Slide08GatePhase.PausedAtDaDhGate)
                ? greenCol
                : (gate1Cleared ? greenCol : redCol);
            if (banGateRing != null)
            {
                banGateRing.material.color = gate1Color;
                banGateRing.startColor = gate1Color;
                banGateRing.endColor = gate1Color;
            }

            // Gate 2 Ring Color (DA/DH Gate near tower)
            Color gate2Color = !runwayInSight.HasValue ? Color.yellow : (runwayInSight.Value ? greenCol : redCol);
            if (daDhGateRing != null)
            {
                daDhGateRing.material.color = gate2Color;
                daDhGateRing.startColor = gate2Color;
                daDhGateRing.endColor = gate2Color;
            }

            RefreshMissedApproachLineRenderer();

            // Update Path Line Visibility
            if (landingPathLine != null)
            {
                landingPathLine.gameObject.SetActive(cleared);
                landingPathLine.startWidth = pathLineWidth;
                landingPathLine.endWidth = pathLineWidth;
            }
            if (missedApproachPathLine != null)
            {
                missedApproachPathLine.gameObject.SetActive(!cleared);
                missedApproachPathLine.startWidth = pathLineWidth;
                missedApproachPathLine.endWidth = pathLineWidth;
            }

            // Update Labels
            if (labelMAPt != null)
            {
                labelMAPt.gameObject.SetActive(!cleared);
            }
            if (labelClimbTurn != null)
            {
                labelClimbTurn.gameObject.SetActive(!cleared);
            }

            if (labelBanStatus != null)
            {
                if (cleared)
                {
                    string reason = IsRvrLegal
                        ? "✓ RVR ≥ 550m MINIMA — CLEARED TO PASS GATE & LAND"
                        : "✓ ALREADY BELOW 1,000 FT — LEGAL TO CONTINUE TO DA & LAND";
                    labelBanStatus.text = $"<color=#10B981><b>STATUS: CLEARED TO LAND</b></color>\n<size=20>{reason}</size>";
                }
                else
                {
                    labelBanStatus.text = "<color=#EF4444><b>STATUS: ⚠️ APPROACH BAN ACTIVE!</b></color>\n<size=20><color=#FCD34D>Aircraft > 1,000 ft with RVR < 550m — Missed Approach Mandated!</color></size>";
                }
            }

            // Update Avionics HUD
            var hud = FindFirstObjectByType<ATPL_AvionicsHUD>();
            if (hud != null && aircraftSlide08 != null)
            {
                hud.SetActiveAircraft(aircraftSlide08.transform);
                hud.SetRunwayThreshold(touchdownWorldPos);
                hud.SetDirectNeedles(0f, 0f, !cleared);
            }
        }

        #endregion

        #region Update & Kinematics Loop

        private void Update()
        {
            if (!isSlide08Active) return;

            SyncLiveDaDhGateInspectorChanges();

            // Live Inspector scaling
            if (aircraftSlide08 != null)
            {
                Vector3 targetScale = (aircraftScaleMultiplier > 0.01f)
                    ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                    : aircraftScale;
                if (aircraftSlide08.transform.localScale != targetScale)
                {
                    aircraftSlide08.transform.localScale = targetScale;
                }
            }

            if (!isPaused && aircraftSlide08 != null)
            {
                switch (gatePhase)
                {
                    case Slide08GatePhase.ApproachingGate:
                        UpdateApproachingGate();
                        break;
                    case Slide08GatePhase.PausedAtGate:
                        PositionAircraftOnSamples(landingSamples, currentDistanceAlongPath);
                        break;
                    case Slide08GatePhase.ApproachingDaDhGate:
                        UpdateApproachingDaDhGate();
                        break;
                    case Slide08GatePhase.PausedAtDaDhGate:
                        PositionAircraftOnSamples(landingSamples, currentDistanceAlongPath);
                        break;
                    case Slide08GatePhase.PlayingScenario:
                        UpdateParameterizedFlightKinematics(playingSamples ?? (WillLand ? landingSamples : missedApproachGate2Samples));
                        break;
                }
            }
        }

        private void LateUpdate()
        {
            if (!isSlide08Active) return;
            BillboardAllLabels();
        }

        private void UpdateApproachingGate()
        {
            if (landingSamples == null || landingSamples.Count < 2) return;

            float speed = flightSpeedWorldUnits * flightSpeedMultiplier;
            currentDistanceAlongPath += speed * Time.deltaTime;
            if (currentDistanceAlongPath >= gatePauseCumDist)
            {
                currentDistanceAlongPath = gatePauseCumDist;
                gatePhase = Slide08GatePhase.PausedAtGate;
                PositionAircraftOnSamples(landingSamples, currentDistanceAlongPath);
                UpdateVisualsAndLines();
                OnGatePhaseOrValuesChanged?.Invoke();
                return;
            }

            PositionAircraftOnSamples(landingSamples, currentDistanceAlongPath);
        }

        private void UpdateApproachingDaDhGate()
        {
            if (landingSamples == null || landingSamples.Count < 2) return;

            float speed = flightSpeedWorldUnits * flightSpeedMultiplier;
            currentDistanceAlongPath += speed * Time.deltaTime;
            if (currentDistanceAlongPath >= daDhGatePauseCumDist)
            {
                currentDistanceAlongPath = daDhGatePauseCumDist;
                aircraftAltAAL = daDhGateAltFeet;
                gatePhase = Slide08GatePhase.PausedAtDaDhGate;
                PositionAircraftOnSamples(landingSamples, currentDistanceAlongPath);
                UpdateVisualsAndLines();
                OnGatePhaseOrValuesChanged?.Invoke();
                return;
            }

            PositionAircraftOnSamples(landingSamples, currentDistanceAlongPath);
        }

        private void UpdateParameterizedFlightKinematics(List<PathSample> samples)
        {
            if (samples == null || samples.Count < 2) return;

            float totalDist = samples[samples.Count - 1].cumulativeDistance;
            if (totalDist < 1f) return;

            float dt = Time.deltaTime;
            float speed = flightSpeedWorldUnits * flightSpeedMultiplier;
            if (WillLand && landingTouchdownCumDist > 0f && currentDistanceAlongPath >= landingTouchdownCumDist)
            {
                float rolloutSpan = Mathf.Max(1f, totalDist - landingTouchdownCumDist);
                float decelT = Mathf.Clamp01((currentDistanceAlongPath - landingTouchdownCumDist) / rolloutSpan);
                speed *= Mathf.Lerp(1.0f, 0.14f, Mathf.SmoothStep(0f, 1f, decelT));
            }

            currentDistanceAlongPath += speed * dt;
            if (currentDistanceAlongPath >= totalDist)
            {
                // Completed full Play Out scenario -> reset to Pre-Gate approach with locked sliders
                RestartPreGateApproach();
                return;
            }

            PositionAircraftOnSamples(samples, currentDistanceAlongPath);

            if (stopSideCamFollowOnGoAround && !hasStoppedSideCamForGoAround && samples != landingSamples && aircraftSlide08 != null)
            {
                float climbStart = (samples == missedApproachGate2Samples) ? gate2ClimbStartCumDist : gate1ClimbStartCumDist;
                float climbEnd = (samples == missedApproachGate2Samples) ? gate2ClimbEndCumDist : gate1ClimbEndCumDist;
                float stopCumDist = Mathf.Lerp(climbStart, climbEnd, goAroundCamStopClimbFraction);
                if (currentDistanceAlongPath >= stopCumDist)
                {
                    hasStoppedSideCamForGoAround = true;
                    goAroundCamRotateElapsed = 0f;
                    frozenSideCamPos = aircraftSlide08.transform.position + sideViewFollowOffset;
                }
            }

            if (hasStoppedSideCamForGoAround && goAroundCamRotateElapsed < goAroundCamRotateDuration)
            {
                goAroundCamRotateElapsed += dt;
            }
        }

        private void PositionAircraftOnSamples(List<PathSample> samples, float dist)
        {
            if (aircraftSlide08 == null || samples == null || samples.Count < 2) return;

            InterpolateSampledPath(samples, dist, out Vector3 pos, out Vector3 forward, out float turnRate);

            float horizSpeed = Mathf.Sqrt(forward.x * forward.x + forward.z * forward.z);
            float pitch = -Mathf.Atan2(forward.y, Mathf.Max(0.001f, horizSpeed)) * Mathf.Rad2Deg;

            if (samples == landingSamples && landingTouchdownCumDist > 0f)
            {
                float distToTd = landingTouchdownCumDist - dist;
                if (distToTd <= ATPL_LandingKinematics.DefaultNoseUpTrimStartDistance)
                {
                    float settleY = aircraftSlide08 != null
                        ? ATPL_LandingKinematics.GetRolloutSettleForScale(aircraftSlide08.transform.localScale.x)
                        : 0f;
                    ATPL_LandingKinematics.EvaluateUnifiedLanding(
                        distToTd, glidepathAngle, out float heightAboveTouchdown, out float unityEulerPitchX, settleY);
                    float blendT = Mathf.SmoothStep(0f, 1f,
                        1f - Mathf.Clamp01((distToTd - ATPL_LandingKinematics.DefaultFlareStartDistance) /
                        Mathf.Max(1f, ATPL_LandingKinematics.DefaultNoseUpTrimStartDistance - ATPL_LandingKinematics.DefaultFlareStartDistance)));
                    pos.y = Mathf.Lerp(pos.y, touchdownWorldPos.y + heightAboveTouchdown, blendT);
                    pitch = unityEulerPitchX;
                }
                else
                {
                    // Phase 1: Actual A320 +2.5 deg nose-up stabilized approach through both gates (no nose-down dive or snap)
                    pitch = -ATPL_LandingKinematics.DefaultNoseUpTrimDeg;
                }
            }
            else if (samples != landingSamples)
            {
                // Go-around: keep the approach attitude, then rise with the climb. Never drop the nose.
                pitch = Mathf.Min(pitch, -ATPL_LandingKinematics.DefaultNoseUpTrimDeg);
            }

            aircraftSlide08.transform.position = pos;

            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;

            // Bank roll into turns (smoothly proportional to rate of turn)
            float targetRoll = Mathf.Clamp(-turnRate * 8.0f, -28f, 28f);
            currentRollAngle = Mathf.MoveTowards(currentRollAngle, targetRoll, Time.deltaTime * 10f);

            Quaternion flightRot = Quaternion.Euler(pitch, yaw, currentRollAngle);
            currentFlightRot = flightRot;
            Quaternion baseMeshFix = Quaternion.Euler(aircraftEulerOffset);
            aircraftSlide08.transform.rotation = flightRot * baseMeshFix;
        }

        private void InterpolateSampledPath(List<PathSample> samples, float dist, out Vector3 pos, out Vector3 forward, out float turnRate)
        {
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

            float yawA = Mathf.Atan2(sA.forward.x, sA.forward.z) * Mathf.Rad2Deg;
            float yawB = Mathf.Atan2(sB.forward.x, sB.forward.z) * Mathf.Rad2Deg;
            float dYaw = Mathf.DeltaAngle(yawA, yawB);
            turnRate = (segLen > 0.001f) ? (dYaw / segLen) * 350f : 0f;
        }

        private void BillboardAllLabels()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            Billboard(labelBanGate, cam);
            Billboard(labelDaDhGate, cam);
            Billboard(labelBanStatus, cam);
            Billboard(labelRwy09, cam);
            Billboard(labelMAPt, cam);
            Billboard(labelClimbTurn, cam);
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

        #endregion

        #region Helpers & Cameras

        public void Remove3DTexts()
        {
            if (labelBanGate != null) { Destroy(labelBanGate.gameObject); labelBanGate = null; }
            if (labelDaDhGate != null) { Destroy(labelDaDhGate.gameObject); labelDaDhGate = null; }
            if (labelBanStatus != null) { Destroy(labelBanStatus.gameObject); labelBanStatus = null; }
            if (labelRwy09 != null) { Destroy(labelRwy09.gameObject); labelRwy09 = null; }
            if (labelMAPt != null) { Destroy(labelMAPt.gameObject); labelMAPt = null; }
            if (labelClimbTurn != null) { Destroy(labelClimbTurn.gameObject); labelClimbTurn = null; }

            if (slide08Root != null)
            {
                var textMeshes = slide08Root.GetComponentsInChildren<TextMesh>(true);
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
            GameObject lineObj = new GameObject(name);
            lineObj.transform.SetParent(parent, false);

            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.material = CreateUnlitMaterial(color);
            lr.startColor = color;
            lr.endColor = color;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        private TextMesh CreateTextMesh(Transform parent, string name, string text, Vector3 pos, Color color, int fontSize, float charSize)
        {
            GameObject txtObj = new GameObject(name);
            txtObj.transform.SetParent(parent, false);
            txtObj.transform.position = pos;

            TextMesh tm = txtObj.AddComponent<TextMesh>();
            tm.text = text;
            tm.color = color;
            tm.fontSize = fontSize;
            tm.characterSize = charSize;
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;

            MeshRenderer mr = txtObj.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            return tm;
        }

        private Material CreateUnlitMaterial(Color color)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (s == null) s = Shader.Find("Legacy Shaders/Particles/Alpha Blended Premultiply");
            if (s == null) s = Shader.Find("Unlit/Color");

            Material m = new Material(s);
            m.color = color;
            return m;
        }

        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraftSlide08 != null)
            {
                Vector3 trueForward = currentFlightRot * Vector3.forward;
                Vector3 trueUp = currentFlightRot * Vector3.up;
                return aircraftSlide08.transform.position + (trueUp * cockpitHeightOffset) + (trueForward * cockpitForwardOffset);
            }
            return new Vector3(-842f, 182f, 1500f);
        }

        public Vector3 GetActiveCockpitViewEuler()
        {
            Vector3 trueForward = currentFlightRot * Vector3.forward;
            Vector3 trueUp = currentFlightRot * Vector3.up;
            if (trueForward.sqrMagnitude > 0.001f)
            {
                Quaternion lookRot = Quaternion.LookRotation(trueForward, trueUp);
                return lookRot.eulerAngles + new Vector3(cockpitPitchOffset, 0f, 0f);
            }
            return new Vector3(cockpitPitchOffset, 180f, 0f);
        }

        public Vector3 GetActiveSideViewPosition()
        {
            if (stopSideCamFollowOnGoAround && hasStoppedSideCamForGoAround)
            {
                return frozenSideCamPos;
            }
            if (followAircraftInSideView && aircraftSlide08 != null)
            {
                return aircraftSlide08.transform.position + sideViewFollowOffset;
            }
            return sideViewPosition;
        }

        private void SetAircraftNoFogVisibility(bool enabled)
        {
            if (enabled == isAircraftNoFogActive) return;
            if (aircraftSlide08 == null) return;

            Shader noFogShader = null;
            if (enabled)
            {
                noFogShader = aircraftNoFogShader != null ? aircraftNoFogShader : Shader.Find("ATPL/URP Lit (No Fog)");
                if (noFogShader == null) return;
            }

            Renderer[] renderers = aircraftSlide08.GetComponentsInChildren<Renderer>(true);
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
                            noFogMats[m] = new Material(src)
                            {
                                name = src.name + "_NoFog",
                                shader = noFogShader
                            };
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
        public Vector3 GetActiveSideViewEuler()
        {
            if (stopSideCamFollowOnGoAround && hasStoppedSideCamForGoAround)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(goAroundCamRotateElapsed / Mathf.Max(0.01f, goAroundCamRotateDuration)));
                Quaternion qStart = Quaternion.Euler(sideViewEuler);
                Quaternion qEnd = Quaternion.Euler(goAroundCamStopTargetEuler);
                return Quaternion.Slerp(qStart, qEnd, t).eulerAngles;
            }
            return sideViewEuler;
        }

        public Vector3 GetActiveTopViewPosition() => topViewPosition;
        public Vector3 GetActiveTopViewEuler() => topViewEuler;

        #endregion
    }
}

