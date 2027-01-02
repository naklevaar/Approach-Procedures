using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MHCockpit.ModuleUI;

namespace ATPL.Core
{
    /// <summary>
    /// ATPL_CinematicIntroController:
    /// Orchestrates the project's cinematic intro sequence:
    /// 1. Dual-Camera Missed Approach Cinematic Sequence:
    ///    - Option A: Quarter-Chase Tracking Shot (Aviation pursuit, tracks approach and go-around,
    ///      camera stops following near threshold while jet roars and climbs away into the sky).
    ///    - Option B: Runway Threshold / Airshow Low-Angle Shot (Ground camera near threshold tracking
    ///      inbound descent overhead into climbing departure).
    ///    - Both sequences run 5.8 seconds with TOGA engine spool-up and real-world ICAO momentum dip.
    ///    - Interactive real-time toggle between Mode A and Mode B for pilot review.
    /// 2. Interactive "Skip Intro" button and Camera Switcher during the sweep.
    /// 3. Glassmorphism Briefing Title Card with accurate 15-module curriculum pillars and
    ///    "ENTER FLIGHT DECK" CTA button.
    /// 4. Seamless coordination with Slide 01 and UI Guide Tour.
    /// </summary>
    public class ATPL_CinematicIntroController : MonoBehaviour
    {
        public static ATPL_CinematicIntroController Instance { get; private set; }

        public static bool IsIntroActive => Instance != null && Instance.isIntroRunning;

        public enum IntroState
        {
            NotStarted,
            FlybySweep,
            TitlePanel,
            TransitioningToCurriculum,
            Completed
        }

        public enum IntroCameraSequence
        {
            QuarterChaseTracking = 0,    // Option A: Cinematic pursuit, camera stops translation, jet climbs away
            RunwayThresholdLowAngle = 1  // Option B: Low-angle threshold ground tracking shot
        }

        [Header("Intro Configuration")]
        [SerializeField] private bool autoPlayOnStart = true;
        [Tooltip("Flyby cinematic duration (tuned to 5.8s, within the 5.5-6.0s window)")]
        [SerializeField] private float flybyDuration = 5.8f;
        [SerializeField] private float fadeDuration = 0.4f;

        [Header("Camera Mode Selection")]
        [Tooltip("Active camera sequence: Locked to Option B (Runway Threshold Low Angle)")]
        [SerializeField] private IntroCameraSequence cameraSequence = IntroCameraSequence.RunwayThresholdLowAngle;

        [Header("Runway & Airfield Coordinates (Runway 18 Centerline X = -842)")]
        [SerializeField] private Vector3 runwayThresholdPos = new Vector3(-842f, 135f, 316f);
        [SerializeField] private Vector3 titlePanelBeautyCamPos = new Vector3(-804f, 178f, -40f);
        [SerializeField] private Vector3 titlePanelBeautyCamEuler = new Vector3(-3.0f, 170f, -1.2f);

        [Header("Runtime State")]
        [SerializeField] private IntroState currentState = IntroState.NotStarted;
        private bool isIntroRunning = false;
        private float flybyTimer = 0f;

        // Dedicated Intro Aircraft Instance
        private GameObject introAircraftInstance;
        private Transform introAircraftTransform;

        // Quarter-chase fixed camera position saved when camera stops following
        private Vector3 chaseStoppedCamPos = Vector3.zero;
        private bool hasRecordedStopPos = false;

        // References
        private ATPL_CameraController cameraController;
        private AudioSource ambientAudioSource;
        private Canvas introCanvas;
        private CanvasGroup introUIRoot;
        private CanvasGroup skipButtonCG;
        private CanvasGroup watermarkCG;
        private CanvasGroup briefingCardCG;
        private RectTransform briefingCardRect;
        private TextMeshProUGUI camToggleBtnText;
        private TextMeshProUGUI briefingCamToggleBtnText;

        // Main UI roots hidden during intro
        private CanvasGroup mainAtplUIRootCG;
        private CanvasGroup mainModuleUICG;
        private CanvasGroup canvasScreenSpaceCG;

        [Header("Panel Background Asset")]
        [SerializeField] private Sprite level1PanelSprite;

        // Procedural UI sprites
        private static Sprite roundedBoxSprite;
        private static Sprite pillSprite;
        private static Sprite circleSprite;

        public IntroCameraSequence CurrentCameraSequence => cameraSequence;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Lock Option B (Runway Threshold Low Angle) as requested
            cameraSequence = IntroCameraSequence.RunwayThresholdLowAngle;
            PlayerPrefs.SetInt("Intro.CameraSequence", (int)IntroCameraSequence.RunwayThresholdLowAngle);
            PlayerPrefs.Save();

            // Suppress GuideTour premature start during intro
            GuideTour.SuppressAutoStart = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitializeIfMissing()
        {
            if (Instance == null && FindFirstObjectByType<ATPL_CinematicIntroController>() == null)
            {
                var systemsObj = GameObject.Find("ATPL_Systems");
                if (systemsObj != null)
                {
                    systemsObj.AddComponent<ATPL_CinematicIntroController>();
                }
                else
                {
                    var go = new GameObject("ATPL_CinematicIntroController");
                    go.AddComponent<ATPL_CinematicIntroController>();
                }
            }
        }

        private void Start()
        {
            FindReferences();

            if (autoPlayOnStart)
            {
                StartIntroSequence();
            }
        }

        public void FindReferences()
        {
            if (cameraController == null)
            {
                cameraController = FindFirstObjectByType<ATPL_CameraController>();
            }

            // Hide other static aircraft from runway and scene
            HideAllOtherAircraft();

            // Find main training UI roots to suppress during cinematic flyby
            var atplRootObj = GameObject.Find("ATPL_UI_Root");
            if (atplRootObj != null)
            {
                mainAtplUIRootCG = atplRootObj.GetComponent<CanvasGroup>();
                if (mainAtplUIRootCG == null) mainAtplUIRootCG = atplRootObj.AddComponent<CanvasGroup>();
            }

            GameObject moduleUiObj = null;
            var canvasScreenSpace = GameObject.Find("Canvas Screen Space");
            if (canvasScreenSpace != null)
            {
                canvasScreenSpaceCG = canvasScreenSpace.GetComponent<CanvasGroup>();
                if (canvasScreenSpaceCG == null) canvasScreenSpaceCG = canvasScreenSpace.AddComponent<CanvasGroup>();

                var rootInCanvas = canvasScreenSpace.GetComponentInChildren<ModuleUIRoot>(true);
                if (rootInCanvas != null)
                {
                    moduleUiObj = rootInCanvas.gameObject;
                }
                else
                {
                    var childModule = canvasScreenSpace.transform.Find("ModuleUI");
                    if (childModule != null) moduleUiObj = childModule.gameObject;
                }
            }
            if (moduleUiObj == null)
            {
                var anyRoot = FindFirstObjectByType<ModuleUIRoot>(FindObjectsInactive.Include);
                if (anyRoot != null) moduleUiObj = anyRoot.gameObject;
            }
            if (moduleUiObj == null) moduleUiObj = GameObject.Find("ModuleUI Canvas");

            if (moduleUiObj != null)
            {
                mainModuleUICG = moduleUiObj.GetComponent<CanvasGroup>();
                if (mainModuleUICG == null) mainModuleUICG = moduleUiObj.AddComponent<CanvasGroup>();
            }

            SetupAudioSource();
            BuildIntroUIIfMissing();
        }

        private void HideAllOtherAircraft()
        {
            string[] aircraftNames = new string[]
            {
                "Low Poly Filler Flight",
                "Low Poly Filler Flight (1)",
                "Low Poly Filler Flight (5)",
                "Low Poly Filler Flight_for_slide_01",
                "Low Poly Filler Flight_for_slide_02",
                "Low Poly Filler Flight_for_slide_03",
                "Low Poly Filler Flight_for_slide_04",
                "Low Poly Filler Flight_for_slide_05",
                "Low Poly Filler Flight_for_slide_06",
                "Low Poly Filler Flight_for_slide_07",
                "Low Poly Filler Flight_for_slide_08",
                "Low Poly Filler Flight_for_slide_11",
                "Low Poly Filler Flight_for_slide_12",
                "Low Poly Filler Flight_for_slide_13",
                "A320_General",
                "F-15Eagle"
            };

            foreach (var name in aircraftNames)
            {
                var go = GameObject.Find(name);
                if (go != null && go != introAircraftInstance)
                {
                    go.SetActive(false);
                }
            }

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.isLoaded)
            {
                var rootObjs = scene.GetRootGameObjects();
                foreach (var root in rootObjs)
                {
                    if (root == introAircraftInstance) continue;
                    if (root.name.Contains("Low Poly Filler Flight") || root.name.Contains("A320") || root.name.Contains("Aircraft"))
                    {
                        root.SetActive(false);
                    }
                    var children = root.GetComponentsInChildren<Transform>(true);
                    foreach (var child in children)
                    {
                        if (child.gameObject == introAircraftInstance) continue;
                        if (child.name.StartsWith("Low Poly Filler Flight", StringComparison.OrdinalIgnoreCase))
                        {
                            child.gameObject.SetActive(false);
                        }
                    }
                }
            }
        }

        private void SetupAudioSource()
        {
            ambientAudioSource = GetComponent<AudioSource>();
            if (ambientAudioSource == null) ambientAudioSource = gameObject.AddComponent<AudioSource>();

            ambientAudioSource.playOnAwake = false;
            ambientAudioSource.loop = true;
            ambientAudioSource.spatialBlend = 0f; // 2D ambient / cockpit master
            ambientAudioSource.volume = 0.30f;
            ambientAudioSource.pitch = 0.95f;

            AudioClip jetClip = Resources.Load<AudioClip>("Aircraft_Sound");
#if UNITY_EDITOR
            if (jetClip == null)
            {
                jetClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Project Files/Scripts/MY/Audio/Aircraft_Sound.mp3");
            }
#endif
            if (jetClip != null)
            {
                ambientAudioSource.clip = jetClip;
            }
        }

        private void EnsureIntroAircraft()
        {
            if (introAircraftInstance == null)
            {
                GameObject templatePlane = FindGameObjectEvenIfInactive("Low Poly Filler Flight");
                if (templatePlane == null) templatePlane = FindGameObjectEvenIfInactive("Low Poly Filler Flight (5)");
                if (templatePlane == null) templatePlane = FindGameObjectEvenIfInactive("Low Poly Filler Flight (1)");

#if UNITY_EDITOR
                if (templatePlane == null)
                {
                    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Low Poly Filler Flight.prefab");
                    if (prefab != null)
                    {
                        introAircraftInstance = Instantiate(prefab);
                    }
                }
#endif
                if (introAircraftInstance == null && templatePlane != null)
                {
                    introAircraftInstance = Instantiate(templatePlane);
                }

                if (introAircraftInstance != null)
                {
                    introAircraftInstance.name = "Intro_MissedApproach_Aircraft";

                    // Remove extraneous components that could conflict
                    var audioSources = introAircraftInstance.GetComponents<AudioSource>();
                    foreach (var a in audioSources) Destroy(a);

                    var colliders = introAircraftInstance.GetComponents<Collider>();
                    foreach (var c in colliders) Destroy(c);

                    var scripts = introAircraftInstance.GetComponents<MonoBehaviour>();
                    foreach (var s in scripts)
                    {
                        if (s != null && (s.GetType().Name.Contains("HUD") || s.GetType().Name.Contains("Slide")))
                        {
                            Destroy(s);
                        }
                    }

                    introAircraftTransform = introAircraftInstance.transform;
                    introAircraftTransform.localScale = new Vector3(800f, 800f, 800f);
                }
            }

            if (introAircraftInstance != null)
            {
                introAircraftInstance.SetActive(true);
            }
        }

        public void StartIntroSequence()
        {
            isIntroRunning = true;
            currentState = IntroState.FlybySweep;
            flybyTimer = 0f;
            hasRecordedStopPos = false;

            // Ensure runway is clean of any stray aircraft
            HideAllOtherAircraft();

            // Spawn/activate dedicated intro aircraft
            EnsureIntroAircraft();

            // Clear fog on start so intro is crisp and scenic
            RenderSettings.fog = false;

            // Hide main training UI completely during intro (only Intro_UI_Container + SkipButton remain visible)
            SetCanvasGroupState(mainAtplUIRootCG, 0f, false);
            SetCanvasGroupState(mainModuleUICG, 0f, false);
            SetCanvasGroupState(canvasScreenSpaceCG, 0f, false);

            // Show intro UI
            if (introUIRoot != null)
            {
                introUIRoot.gameObject.SetActive(true);
                introUIRoot.ignoreParentGroups = true;
                introUIRoot.transform.SetAsLastSibling();
                SetCanvasGroupState(introUIRoot, 1f, true);
                if (skipButtonCG != null)
                {
                    skipButtonCG.gameObject.SetActive(true);
                    SetCanvasGroupState(skipButtonCG, 1f, true);
                }
                if (watermarkCG != null)
                {
                    watermarkCG.gameObject.SetActive(true);
                    SetCanvasGroupState(watermarkCG, 1f, false);
                }
                if (briefingCardCG != null)
                {
                    briefingCardCG.gameObject.SetActive(true);
                    SetCanvasGroupState(briefingCardCG, 0f, false);
                }
                if (briefingCardRect != null) briefingCardRect.localScale = Vector3.one * 0.94f;
            }

            UpdateCameraToggleButtonsUI();

            // Start ambient jet turbine audio
            if (ambientAudioSource != null && ambientAudioSource.clip != null)
            {
                ambientAudioSource.volume = 0.28f;
                ambientAudioSource.pitch = 0.95f;
                ambientAudioSource.Play();
            }

            // Position aircraft and camera for t = 0
            EvaluateIntroFrame(0f);
        }

        private void Update()
        {
            // Hotkeys for testing both camera sequences and replaying
            HandleInputKeys();

            if (!isIntroRunning) return;

            if (currentState == IntroState.FlybySweep)
            {
                flybyTimer += Time.deltaTime;
                float t = Mathf.Clamp(flybyTimer, 0f, flybyDuration);

                EvaluateIntroFrame(t);

                if (flybyTimer >= flybyDuration)
                {
                    ShowTitlePanel();
                }
            }
        }

        private void HandleInputKeys()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            {
                SetCameraSequence(IntroCameraSequence.QuarterChaseTracking);
                ReplayIntro();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            {
                SetCameraSequence(IntroCameraSequence.RunwayThresholdLowAngle);
                ReplayIntro();
            }
            else if (Input.GetKeyDown(KeyCode.C))
            {
                ToggleCameraSequence();
                ReplayIntro();
            }
            else if (Input.GetKeyDown(KeyCode.R))
            {
                ReplayIntro();
            }
            else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape))
            {
                if (currentState == IntroState.FlybySweep)
                {
                    SkipFlyby();
                }
            }
        }

        // =========================================================================
        // Missed Approach Kinematics & Dual Camera Orchestration
        // =========================================================================

        private void EvaluateIntroFrame(float t)
        {
            // 1. Calculate Aircraft Position, Rotation & Engine Thrust
            CalculateAircraftKinematics(t, out Vector3 planePos, out Quaternion planeRot, out float engineThrust);

            if (introAircraftTransform != null)
            {
                introAircraftTransform.position = planePos;
                introAircraftTransform.rotation = planeRot;
            }

            // 2. Audio Engine Spool-Up Dynamics
            if (ambientAudioSource != null && ambientAudioSource.isPlaying)
            {
                ambientAudioSource.volume = Mathf.Lerp(ambientAudioSource.volume, engineThrust, Time.deltaTime * 6f);
                float targetPitch = Mathf.Lerp(0.95f, 1.18f, Mathf.InverseLerp(0.28f, 0.68f, engineThrust));
                ambientAudioSource.pitch = Mathf.Lerp(ambientAudioSource.pitch, targetPitch, Time.deltaTime * 6f);
            }

            // 3. Evaluate Camera Sequence (Option A or Option B)
            Vector3 camPos;
            Quaternion camRot;

            if (cameraSequence == IntroCameraSequence.QuarterChaseTracking)
            {
                EvaluateQuarterChaseCamera(t, planePos, planeRot, out camPos, out camRot);
            }
            else
            {
                EvaluateThresholdLowAngleCamera(t, planePos, out camPos, out camRot);
            }

            if (cameraController != null)
            {
                cameraController.SetIntroCameraTransform(camPos, camRot);
            }
        }

        /// <summary>
        /// Real-world 3-Phase Missed Approach Kinematics over 5.8 seconds:
        /// Phase 1 (0.0s - 2.4s): Inbound 3.0° glidepath descent toward Runway 18 threshold (X=-842, Z: 1800 -> 420, Y: 255 -> 184).
        /// Phase 2 (2.4s - 3.4s): Go-Around initiation, pitch-up from level/flare to -13° climb (nose UP into sky), safely clears runway (Y: 184 -> 212).
        /// Phase 3 (3.4s - 5.8s): Accelerating positive rate climb out ahead down centerline (Z: 120 -> -2200, Y: 212 -> 530).
        /// </summary>
        private void CalculateAircraftKinematics(float t, out Vector3 position, out Quaternion rotation, out float engineThrust)
        {
            float runwayX = -842.0f;
            Vector3 baseEulerOffset = new Vector3(-90f, 0f, 0f); // Low Poly Filler Flight mesh alignment
            float pitch = 0f;

            if (t <= 2.4f)
            {
                // Phase 1: Inbound Approach Descent (safely airborne, descends towards threshold)
                float u = Mathf.Clamp01(t / 2.4f);

                float z = Mathf.Lerp(1800f, 420f, u);
                // Runway surface is at Y = 150m; aircraft descends from 255m to 184m (always >= 34m above pavement)
                float y = Mathf.Lerp(255f, 184f, u);

                // Note: In Unity heading 180°, positive pitch is nose down, negative pitch is nose up.
                // Descent attitude flares gently to 0° (level) as threshold approaches
                pitch = Mathf.Lerp(2.5f, 0f, u);

                position = new Vector3(runwayX, y, z);
                engineThrust = 0.28f;
            }
            else if (t <= 3.4f)
            {
                // Phase 2: Go-Around Initiation & Rotation
                float u = Mathf.Clamp01((t - 2.4f) / 1.0f);
                float hermite = u * u * (3f - 2f * u);

                float z = Mathf.Lerp(420f, 120f, u);
                // ICAO aerodynamic momentum leveling: nadir is 181.5m (31.5m above runway, NEVER touching ground)
                float dip = Mathf.Sin(u * Mathf.PI) * 2.5f;
                float y = Mathf.Lerp(184f, 212f, hermite) - dip;

                // Smooth pitch-up rotation into missed approach climb:
                // Negative pitch tilts nose visibly UP into the sky
                pitch = Mathf.Lerp(0f, -13.0f, hermite);

                position = new Vector3(runwayX, y, z);
                // TOGA thrust spool
                engineThrust = Mathf.Lerp(0.28f, 0.70f, hermite);
            }
            else
            {
                // Phase 3: Positive Rate Climb Out & Departure Acceleration
                float u = Mathf.Clamp01((t - 3.4f) / 2.4f);
                // Non-linear forward acceleration
                float accel = u * (1.0f + 0.35f * u) / 1.35f;

                float z = Mathf.Lerp(120f, -2200f, accel);
                // Steep positive climb up into the clouds (530m)
                float y = Mathf.Lerp(212f, 530f, u);
                // Solid nose-up climb attitude (visibly pointing up at -13.5°)
                pitch = Mathf.Lerp(-13.0f, -14.5f, u);

                position = new Vector3(runwayX, y, z);
                // High thrust departure
                engineThrust = Mathf.Lerp(0.70f, 0.58f, u);
            }

            Quaternion bodyRot = Quaternion.Euler(pitch, 180f, 0f);
            rotation = bodyRot * Quaternion.Euler(baseEulerOffset);
        }

        /// <summary>
        /// Option A: Quarter-Chase Tracking Shot
        /// Camera tracks in quarter pursuit from starboard rear, captures approach and go-around rotation,
        /// then smoothly stops forward translation near threshold (t ~ 3.7s) and tilts up, watching the jet roar away!
        /// </summary>
        private void EvaluateQuarterChaseCamera(float t, Vector3 planePos, Quaternion planeRot, out Vector3 camPos, out Quaternion camRot)
        {
            // Chase offset relative to aircraft heading 180°:
            // Heading is along -Z. Starboard is +X, rear is +Z, above is +Y.
            Vector3 chaseOffset = new Vector3(68f, 25f, 105f);

            if (t < 3.6f)
            {
                // Active pursuit
                camPos = planePos + chaseOffset;
                Vector3 lookTarget = planePos + new Vector3(-6f, 3f, -18f);
                camRot = Quaternion.LookRotation((lookTarget - camPos).normalized, Vector3.up);
            }
            else
            {
                // Camera decelerates and stops forward translation, smoothly tilting up to watch aircraft fly away
                if (!hasRecordedStopPos)
                {
                    chaseStoppedCamPos = planePos + chaseOffset;
                    hasRecordedStopPos = true;
                }

                float stopU = Mathf.Clamp01((t - 3.6f) / 0.8f);
                float ease = stopU * stopU * (3f - 2f * stopU);

                // Settle at a stable vantage point overlooking runway threshold
                Vector3 finalFixedPos = new Vector3(-774f, 172f, 210f);
                camPos = Vector3.Lerp(chaseStoppedCamPos, finalFixedPos, ease);

                // Dynamically track aircraft nose as it climbs away into sky
                Vector3 lookTarget = planePos + Vector3.up * 4f;
                camRot = Quaternion.LookRotation((lookTarget - camPos).normalized, Vector3.up);
            }
        }

        /// <summary>
        /// Option B: Runway Threshold / Airshow Low-Angle Shot (LOCKED)
        /// Ground-level perspective placed near the threshold lights, watching the inbound descent overhead
        /// and panning up as the engines roar and aircraft climbs straight into departure.
        /// </summary>
        private void EvaluateThresholdLowAngleCamera(float t, Vector3 planePos, out Vector3 camPos, out Quaternion camRot)
        {
            float u = Mathf.Clamp01(t / flybyDuration);
            // Camera is on a tripod mount next to runway edge (X = -796m, 46m east of centerline)
            // Elevation Y = 154m -> 158m sits cleanly above runway pavement (Y = 150m)
            float camX = -796f;
            float camY = Mathf.Lerp(154f, 158f, u);
            // Sits right near the threshold zone
            float camZ = Mathf.Lerp(270f, 210f, u);
            camPos = new Vector3(camX, camY, camZ);

            // Dynamically track the aircraft nose and climb attitude
            Vector3 aimTarget = planePos + new Vector3(0f, 3.0f, -6.0f);
            Vector3 dir = (aimTarget - camPos).normalized;
            camRot = Quaternion.LookRotation(dir, Vector3.up);
        }

        // =========================================================================
        // Sequence Controls & Mode Switching
        // =========================================================================

        public void SetCameraSequence(IntroCameraSequence seq)
        {
            cameraSequence = seq;
            PlayerPrefs.SetInt("Intro.CameraSequence", (int)seq);
            PlayerPrefs.Save();
            UpdateCameraToggleButtonsUI();
        }

        public void ToggleCameraSequence()
        {
            if (cameraSequence == IntroCameraSequence.QuarterChaseTracking)
            {
                SetCameraSequence(IntroCameraSequence.RunwayThresholdLowAngle);
            }
            else
            {
                SetCameraSequence(IntroCameraSequence.QuarterChaseTracking);
            }
        }

        private void UpdateCameraToggleButtonsUI()
        {
            if (briefingCamToggleBtnText != null)
            {
                briefingCamToggleBtnText.text = "REPLAY INTRO \u21BA";
            }
        }

        public void SkipFlyby()
        {
            if (currentState != IntroState.FlybySweep) return;
            ShowTitlePanel();
        }

        public void ShowTitlePanel()
        {
            currentState = IntroState.TitlePanel;

            // Place camera cleanly at beauty framing angle looking over airport
            if (cameraController != null)
            {
                cameraController.SetIntroCameraTransform(titlePanelBeautyCamPos, Quaternion.Euler(titlePanelBeautyCamEuler));
            }

            // Aircraft has soared into the distance; hide it while briefing panel is displayed
            if (introAircraftInstance != null)
            {
                introAircraftInstance.SetActive(false);
            }

            // Fade out flyby UI (Skip button & telemetry)
            StartCoroutine(FadeCanvasGroup(skipButtonCG, 0f, 0.25f, () =>
            {
                if (skipButtonCG != null) skipButtonCG.gameObject.SetActive(false);
            }));
            StartCoroutine(FadeCanvasGroup(watermarkCG, 0f, 0.25f, () =>
            {
                if (watermarkCG != null) watermarkCG.gameObject.SetActive(false);
            }));

            // Smoothly animate in Briefing Title Card
            if (introUIRoot != null)
            {
                introUIRoot.gameObject.SetActive(true);
                introUIRoot.ignoreParentGroups = true;
                introUIRoot.transform.SetAsLastSibling();
                SetCanvasGroupState(introUIRoot, 1f, true);
            }

            if (briefingCardCG != null)
            {
                briefingCardCG.gameObject.SetActive(true);
                briefingCardCG.ignoreParentGroups = true;
                StartCoroutine(FadeAndScaleIn(briefingCardCG, briefingCardRect, 0.45f));
            }

            StartEnterButtonPulse();
        }

        private RectTransform enterFlightDeckButtonRect;
        private Coroutine enterButtonPulseCoroutine;

        private void StartEnterButtonPulse()
        {
            if (enterFlightDeckButtonRect == null && introUIRoot != null)
            {
                Transform btnTr = introUIRoot.transform.Find("Briefing_Title_Panel/Content/BtnContainer/EnterFlightDeck_Button")
                    ?? introUIRoot.transform.Find("Briefing_Title_Panel/BtnContainer/EnterFlightDeck_Button");
                if (btnTr != null) enterFlightDeckButtonRect = btnTr.GetComponent<RectTransform>();
            }
            if (enterFlightDeckButtonRect == null) return;

            StopEnterButtonPulse();
            enterButtonPulseCoroutine = StartCoroutine(PulseEnterButtonRoutine());
        }

        private void StopEnterButtonPulse()
        {
            if (enterButtonPulseCoroutine != null)
            {
                StopCoroutine(enterButtonPulseCoroutine);
                enterButtonPulseCoroutine = null;
            }
            if (enterFlightDeckButtonRect != null)
            {
                enterFlightDeckButtonRect.localScale = Vector3.one;
            }
        }

        private IEnumerator PulseEnterButtonRoutine()
        {
            while (enterFlightDeckButtonRect != null && enterFlightDeckButtonRect.gameObject.activeInHierarchy)
            {
                float s = 1f + 0.05f * (0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 2.8f));
                enterFlightDeckButtonRect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (enterFlightDeckButtonRect != null)
            {
                enterFlightDeckButtonRect.localScale = Vector3.one;
            }
            enterButtonPulseCoroutine = null;
        }

        public void EnterFlightDeck()
        {
            if (currentState == IntroState.TransitioningToCurriculum || currentState == IntroState.Completed) return;
            currentState = IntroState.TransitioningToCurriculum;
            StopEnterButtonPulse();

            StartCoroutine(RoutineEnterFlightDeck());
        }

        private IEnumerator RoutineEnterFlightDeck()
        {
            // 1. Deactivate intro aircraft completely so it never interferes with Slide 01 diorama
            if (introAircraftInstance != null)
            {
                introAircraftInstance.SetActive(false);
            }

            // 2. Fade out briefing card
            if (briefingCardCG != null)
            {
                yield return StartCoroutine(FadeCanvasGroup(briefingCardCG, 0f, fadeDuration, null));
            }

            // 3. Fade out intro root
            if (introUIRoot != null)
            {
                SetCanvasGroupState(introUIRoot, 0f, false);
                introUIRoot.gameObject.SetActive(false);
            }

            // 4. Fade out ambient jet audio
            if (ambientAudioSource != null && ambientAudioSource.isPlaying)
            {
                StartCoroutine(FadeAudio(ambientAudioSource, 0f, 1.2f, () => ambientAudioSource.Stop()));
            }

            // 5. Reveal main ATPL UI, ModuleUI, and Canvas Screen Space panels
            yield return StartCoroutine(FadeCanvasGroup(mainAtplUIRootCG, 1f, fadeDuration, null));
            yield return StartCoroutine(FadeCanvasGroup(canvasScreenSpaceCG, 1f, fadeDuration, null));
            yield return StartCoroutine(FadeCanvasGroup(mainModuleUICG, 1f, fadeDuration, null));

            // 6. Check if user needs the UI Guide Tour
            bool isFirstTimeUser = PlayerPrefs.GetInt("Guide.Seen", 0) == 0;
            if (isFirstTimeUser)
            {
                // Defer Slide 01 voiceover so it doesn't talk over the tour
                ATPL_UIManager.DelayFirstVoiceOverForTour = true;
            }

            // 7. Launch Slide 01 via MasterController
            if (ATPL_MasterController.Instance != null)
            {
                ATPL_MasterController.Instance.StartCurriculum();
            }

            currentState = IntroState.Completed;
            isIntroRunning = false;

            // 8. UI Tour Coordination
            if (isFirstTimeUser)
            {
                yield return new WaitForSeconds(0.8f);

                GuideTour tour = GuideTour.Active != null ? GuideTour.Active : FindFirstObjectByType<GuideTour>();
                if (tour != null)
                {
                    GuideTour.OnTourEnded += HandleTourEnded;
                    tour.StartTour();
                }
                else
                {
                    ATPL_UIManager.DelayFirstVoiceOverForTour = false;
                    if (ATPL_UIManager.Instance != null)
                    {
                        ATPL_UIManager.Instance.PlayVoiceOverForSlide(1);
                    }
                }
            }
            else
            {
                ATPL_UIManager.DelayFirstVoiceOverForTour = false;
            }
        }

        private void HandleTourEnded()
        {
            GuideTour.OnTourEnded -= HandleTourEnded;

            ATPL_UIManager.DelayFirstVoiceOverForTour = false;
            if (ATPL_UIManager.Instance != null)
            {
                ATPL_UIManager.Instance.PlayVoiceOverForSlide(1);
            }
        }

        public void ReplayIntro()
        {
            StopAllCoroutines();
            StartIntroSequence();
        }

        // =========================================================================
        // Animation & Fading Routines
        // =========================================================================

        private IEnumerator FadeCanvasGroup(CanvasGroup cg, float targetAlpha, float duration, Action onComplete)
        {
            if (cg == null)
            {
                onComplete?.Invoke();
                yield break;
            }

            float startAlpha = cg.alpha;
            float elapsed = 0f;

            if (targetAlpha > 0.01f)
            {
                cg.gameObject.SetActive(true);
            }

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                cg.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
                yield return null;
            }

            cg.alpha = targetAlpha;
            cg.blocksRaycasts = targetAlpha > 0.5f;
            cg.interactable = targetAlpha > 0.5f;

            onComplete?.Invoke();
        }

        private IEnumerator FadeAndScaleIn(CanvasGroup cg, RectTransform rect, float duration)
        {
            if (cg == null) yield break;

            cg.alpha = 0f;
            cg.blocksRaycasts = true;
            cg.interactable = true;
            if (rect != null) rect.localScale = Vector3.one * 0.94f;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = elapsed / duration;
                float ease = Mathf.Sin(progress * Mathf.PI * 0.5f);

                cg.alpha = progress;
                if (rect != null) rect.localScale = Vector3.Lerp(Vector3.one * 0.94f, Vector3.one, ease);
                yield return null;
            }

            cg.alpha = 1f;
            if (rect != null) rect.localScale = Vector3.one;
        }

        private IEnumerator FadeAudio(AudioSource src, float targetVol, float duration, Action onComplete = null)
        {
            if (src == null) yield break;
            float startVol = src.volume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                src.volume = Mathf.Lerp(startVol, targetVol, elapsed / duration);
                yield return null;
            }
            src.volume = targetVol;
            onComplete?.Invoke();
        }

        private void SetCanvasGroupState(CanvasGroup cg, float alpha, bool interactable)
        {
            if (cg == null) return;
            if (alpha > 0.001f && !cg.gameObject.activeSelf)
            {
                cg.gameObject.SetActive(true);
            }
            cg.alpha = alpha;
            cg.interactable = interactable;
            cg.blocksRaycasts = interactable;
        }

        // =========================================================================
        // High-Definition Glassmorphic UI Construction
        // =========================================================================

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

        private void BuildIntroUIIfMissing()
        {
            EnsureAssets();

            var canvasObj = GameObject.Find("ATPL_Canvas");
            if (canvasObj == null) canvasObj = GameObject.Find("Canvas Screen Space");
            if (canvasObj == null) canvasObj = GameObject.Find("ModuleUI Canvas");

            if (canvasObj != null)
            {
                introCanvas = canvasObj.GetComponent<Canvas>();
            }

            // Check if Intro_UI_Container already exists out in the hierarchy
            GameObject existingContainer = FindUIObjectInScene("Intro_UI_Container");
            if (existingContainer != null)
            {
                existingContainer.SetActive(true);
                introUIRoot = existingContainer.GetComponent<CanvasGroup>();
                if (introUIRoot == null) introUIRoot = existingContainer.AddComponent<CanvasGroup>();
                introUIRoot.ignoreParentGroups = true;
                existingContainer.transform.SetAsLastSibling();

                // Hook up TopBar Controls
                Transform topBar = existingContainer.transform.Find("TopBar_Controls");
                if (topBar != null)
                {
                    topBar.gameObject.SetActive(true);
                    skipButtonCG = topBar.GetComponent<CanvasGroup>();
                    if (skipButtonCG == null) skipButtonCG = topBar.gameObject.AddComponent<CanvasGroup>();
                    skipButtonCG.ignoreParentGroups = true;

                    Transform skipBtn = topBar.Find("SkipIntro_Button");
                    if (skipBtn != null)
                    {
                        var btn = skipBtn.GetComponent<Button>();
                        if (btn != null)
                        {
                            btn.onClick.RemoveListener(SkipFlyby);
                            btn.onClick.AddListener(SkipFlyby);
                        }
                    }
                }

                // Hook up Telemetry Watermark
                Transform wm = existingContainer.transform.Find("TelemetryWatermark");
                if (wm != null)
                {
                    wm.gameObject.SetActive(true);
                    watermarkCG = wm.GetComponent<CanvasGroup>();
                    if (watermarkCG == null) watermarkCG = wm.gameObject.AddComponent<CanvasGroup>();
                    watermarkCG.ignoreParentGroups = true;
                }

                // Hook up Briefing Title Panel
                Transform panel = existingContainer.transform.Find("Briefing_Title_Panel");
                if (panel != null)
                {
                    panel.gameObject.SetActive(true);
                    briefingCardRect = panel.GetComponent<RectTransform>();
                    briefingCardCG = panel.GetComponent<CanvasGroup>();
                    if (briefingCardCG == null) briefingCardCG = panel.gameObject.AddComponent<CanvasGroup>();
                    briefingCardCG.ignoreParentGroups = true;

                    Transform btnContainer = panel.Find("Content/BtnContainer") ?? panel.Find("BtnContainer");
                    if (btnContainer != null)
                    {
                        Transform enterBtn = btnContainer.Find("EnterFlightDeck_Button");
                        if (enterBtn != null)
                        {
                            enterFlightDeckButtonRect = enterBtn.GetComponent<RectTransform>();
                            var btn = enterBtn.GetComponent<Button>();
                            if (btn != null)
                            {
                                btn.onClick.RemoveListener(EnterFlightDeck);
                                btn.onClick.AddListener(EnterFlightDeck);
                            }
                        }

                        Transform replayBtn = btnContainer.Find("ReplayIntro_Button");
                        if (replayBtn != null)
                        {
                            var btn = replayBtn.GetComponent<Button>();
                            if (btn != null)
                            {
                                btn.onClick.RemoveListener(ReplayIntro);
                                btn.onClick.AddListener(ReplayIntro);
                            }
                        }
                    }
                }

                introUIRoot.alpha = 1f;
                return;
            }

            if (introCanvas == null)
            {
                var newCanvas = new GameObject("Intro_Canvas");
                introCanvas = newCanvas.AddComponent<Canvas>();
                introCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                introCanvas.sortingOrder = 999;
                var scaler = newCanvas.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                newCanvas.AddComponent<GraphicRaycaster>();
            }

            // Master Intro Container
            var containerObj = new GameObject("Intro_UI_Container");
            containerObj.transform.SetParent(introCanvas.transform, false);
            var containerRect = containerObj.AddComponent<RectTransform>();
            containerRect.anchorMin = Vector2.zero;
            containerRect.anchorMax = Vector2.one;
            containerRect.offsetMin = Vector2.zero;
            containerRect.offsetMax = Vector2.zero;

            introUIRoot = containerObj.AddComponent<CanvasGroup>();

            // 1. Top Bar Controls: Camera Mode Toggle & Skip Intro Button
            BuildTopBarControls(containerObj.transform);

            // 2. Lower-Third Telemetry Watermark (Runway 18 Missed Approach)
            BuildWatermark(containerObj.transform);

            // 3. Central Briefing Title Panel (15 Comprehensive Modules)
            BuildBriefingPanel(containerObj.transform);

            introUIRoot.alpha = 1f;
        }

        private void BuildTopBarControls(Transform parent)
        {
            var topBarObj = new GameObject("TopBar_Controls");
            topBarObj.transform.SetParent(parent, false);
            var rt = topBarObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-40f, -40f);
            rt.sizeDelta = new Vector2(165f, 44f);

            // Skip Intro Button (Top-Right)
            var skipObj = new GameObject("SkipIntro_Button");
            skipObj.transform.SetParent(topBarObj.transform, false);
            var srt = skipObj.AddComponent<RectTransform>();
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = Vector2.zero;
            srt.offsetMax = Vector2.zero;

            var sImg = skipObj.AddComponent<Image>();
            sImg.sprite = pillSprite;
            sImg.type = Image.Type.Sliced;
            sImg.color = new Color(0.04f, 0.08f, 0.16f, 0.88f);

            var sBtn = skipObj.AddComponent<Button>();
            var sColors = sBtn.colors;
            sColors.normalColor = Color.white;
            sColors.highlightedColor = new Color(0.2f, 0.8f, 1f, 1f);
            sColors.pressedColor = new Color(0.1f, 0.5f, 0.9f, 1f);
            sBtn.colors = sColors;
            sBtn.onClick.AddListener(SkipFlyby);

            // Skip border
            var sBorderObj = new GameObject("Border");
            sBorderObj.transform.SetParent(skipObj.transform, false);
            var sbrt = sBorderObj.AddComponent<RectTransform>();
            sbrt.anchorMin = Vector2.zero;
            sbrt.anchorMax = Vector2.one;
            sbrt.offsetMin = new Vector2(-1, -1);
            sbrt.offsetMax = new Vector2(1, 1);
            var sbImg = sBorderObj.AddComponent<Image>();
            sbImg.sprite = pillSprite;
            sbImg.type = Image.Type.Sliced;
            sbImg.color = new Color(0.0f, 0.8f, 1.0f, 0.35f);
            sbImg.raycastTarget = false;
            sBorderObj.transform.SetAsFirstSibling();

            var sTextObj = new GameObject("Label");
            sTextObj.transform.SetParent(skipObj.transform, false);
            var str = sTextObj.AddComponent<RectTransform>();
            str.anchorMin = Vector2.zero;
            str.anchorMax = Vector2.one;
            str.offsetMin = Vector2.zero;
            str.offsetMax = Vector2.zero;
            var sTmp = sTextObj.AddComponent<TextMeshProUGUI>();
            sTmp.text = "SKIP INTRO  \u23ED";
            sTmp.fontSize = 13f;
            sTmp.fontStyle = FontStyles.Bold;
            sTmp.alignment = TextAlignmentOptions.Center;
            sTmp.color = Color.white;
            sTmp.characterSpacing = 1.2f;
            sTmp.raycastTarget = false;

            skipButtonCG = topBarObj.AddComponent<CanvasGroup>();
        }

        private void BuildWatermark(Transform parent)
        {
            var wmObj = new GameObject("TelemetryWatermark");
            wmObj.transform.SetParent(parent, false);
            var rt = wmObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(48f, 48f);
            rt.sizeDelta = new Vector2(650f, 70f);

            var tmp = wmObj.AddComponent<TextMeshProUGUI>();
            tmp.text = "<color=#00F0FF><b>\u25CF RUNWAY 18 INSTRUMENT APPROACH (180\u00B0 INBOUND)</b></color>\n<size=12><color=#A0B2C6>ICAO DOC 8168 PANS-OPS FLIGHT PROCEDURES \u2022 MISSED APPROACH & GO-AROUND</color></size>";
            tmp.fontSize = 14f;
            tmp.lineSpacing = 12f;
            tmp.alignment = TextAlignmentOptions.BottomLeft;
            tmp.raycastTarget = false;

            watermarkCG = wmObj.AddComponent<CanvasGroup>();
        }

        private void BuildBriefingPanel(Transform parent)
        {
            var panelObj = new GameObject("Briefing_Title_Panel");
            panelObj.transform.SetParent(parent, false);
            briefingCardRect = panelObj.AddComponent<RectTransform>();
            briefingCardRect.anchorMin = new Vector2(0.5f, 0.5f);
            briefingCardRect.anchorMax = new Vector2(0.5f, 0.5f);
            briefingCardRect.pivot = new Vector2(0.5f, 0.5f);
            briefingCardRect.anchoredPosition = Vector2.zero;
            briefingCardRect.sizeDelta = new Vector2(1040f, 480f);

            briefingCardCG = panelObj.AddComponent<CanvasGroup>();

            // Panel Background using LEVEL 1 panel HUD image
            var cardImg = panelObj.AddComponent<Image>();
            if (level1PanelSprite != null)
            {
                cardImg.sprite = level1PanelSprite;
                cardImg.type = Image.Type.Simple;
                cardImg.preserveAspect = true;
                cardImg.color = Color.white;
            }
            else
            {
                cardImg.sprite = roundedBoxSprite;
                cardImg.type = Image.Type.Sliced;
                cardImg.color = new Color(0.04f, 0.08f, 0.17f, 0.94f);
            }

            // Inner Content Vertical Layout framed cleanly within glowing HUD border
            var contentObj = new GameObject("Content");
            contentObj.transform.SetParent(panelObj.transform, false);
            var crt = contentObj.AddComponent<RectTransform>();
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.one;
            crt.offsetMin = new Vector2(56f, 24f);
            crt.offsetMax = new Vector2(-56f, -32f);

            var vlg = contentObj.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.spacing = 11f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            // 1. Main Title Text
            var titleObj = new GameObject("MainTitle");
            titleObj.transform.SetParent(contentObj.transform, false);
            var tTmp = titleObj.AddComponent<TextMeshProUGUI>();
            tTmp.text = "INSTRUMENT APPROACH PROCEDURES";
            tTmp.fontSize = 28f;
            tTmp.fontStyle = FontStyles.Bold;
            tTmp.alignment = TextAlignmentOptions.Center;
            tTmp.color = Color.white;
            tTmp.characterSpacing = 1.2f;
            titleObj.GetComponent<RectTransform>().sizeDelta = new Vector2(900f, 36f);

            // 2. Subtitle Text
            var subObj = new GameObject("Subtitle");
            subObj.transform.SetParent(contentObj.transform, false);
            var sTmp = subObj.AddComponent<TextMeshProUGUI>();
            sTmp.text = "Interactive 3D Flight Deck Training Engine for Commercial & ATPL Flight Crews";
            sTmp.fontSize = 13.5f;
            sTmp.alignment = TextAlignmentOptions.Center;
            sTmp.color = new Color(0.65f, 0.78f, 0.92f, 1f);
            subObj.GetComponent<RectTransform>().sizeDelta = new Vector2(900f, 20f);

            // 3. Three Curriculum Pillars (15 Modules Verified)
            BuildThreePillarsRow(contentObj.transform);

            // 4. Action Buttons Container: Enter Flight Deck + Replay/Toggle Intro
            BuildBriefingButtonsRow(contentObj.transform);

            // 5. Footer subtext (Updated to 15 Modules)
            var footObj = new GameObject("FooterText");
            footObj.transform.SetParent(contentObj.transform, false);
            var fTmp = footObj.AddComponent<TextMeshProUGUI>();
            fTmp.text = "15 Comprehensive ICAO Modules \u2022 Real-Time Primary Flight Display & 3D Terminal Dioramas";
            fTmp.fontSize = 11f;
            fTmp.alignment = TextAlignmentOptions.Center;
            fTmp.color = new Color(0.45f, 0.58f, 0.72f, 0.85f);
            footObj.GetComponent<RectTransform>().sizeDelta = new Vector2(900f, 16f);
        }

        private void BuildThreePillarsRow(Transform parent)
        {
            var rowObj = new GameObject("PillarsRow");
            rowObj.transform.SetParent(parent, false);
            var rt = rowObj.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(880f, 155f);

            var hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            // Pillar 1: Precision (Modules 01 - 06)
            BuildPillarCard(rowObj.transform,
                "01 \u2014 06",
                "PRECISION (PA)",
                "<b>\u2022 ILS CAT I, II & IIIA/B</b>\n<b>\u2022 Decision Altitude (DA / DH)</b>\n<b>\u2022 3.0\u00B0 Precision Glidepath</b>\n<b>\u2022 Obstacle Clearance (OCH)</b>",
                new Color(0.0f, 0.8f, 0.45f, 1f));

            // Pillar 2: Non-Precision (Modules 07 - 10)
            BuildPillarCard(rowObj.transform,
                "07 \u2014 10",
                "NON-PRECISION (NPA)",
                "<b>\u2022 VOR / NDB / LOC Tracking</b>\n<b>\u2022 Minimum Descent Alt (MDA)</b>\n<b>\u2022 Step-Down Fixes & CDFA</b>\n<b>\u2022 Visual Circling Maneuvering</b>",
                new Color(0.2f, 0.75f, 1.0f, 1f));

            // Pillar 3: Procedures & PBN (Modules 11 - 15)
            BuildPillarCard(rowObj.transform,
                "11 \u2014 15",
                "PROCEDURES & PBN",
                "<b>\u2022 5 Flight Approach Segments</b>\n<b>\u2022 System Minima & OCA/H</b>\n<b>\u2022 Reversals & Missed Approach</b>\n<b>\u2022 Basic-T RNAV & LPV Guidance</b>",
                new Color(0.7f, 0.4f, 1.0f, 1f));
        }

        private void BuildPillarCard(Transform parent, string tag, string title, string bullets, Color accent)
        {
            var cardObj = new GameObject("Pillar_" + tag);
            cardObj.transform.SetParent(parent, false);

            var img = cardObj.AddComponent<Image>();
            img.sprite = roundedBoxSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.07f, 0.12f, 0.24f, 0.85f);

            // Subtle accent border
            var borderObj = new GameObject("Border");
            borderObj.transform.SetParent(cardObj.transform, false);
            var brt = borderObj.AddComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(-1, -1);
            brt.offsetMax = new Vector2(1, 1);
            var bImg = borderObj.AddComponent<Image>();
            bImg.sprite = roundedBoxSprite;
            bImg.type = Image.Type.Sliced;
            bImg.color = new Color(accent.r, accent.g, accent.b, 0.4f);
            bImg.raycastTarget = false;
            borderObj.transform.SetAsFirstSibling();

            var textObj = new GameObject("CardContent");
            textObj.transform.SetParent(cardObj.transform, false);
            var trt = textObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(14, 10);
            trt.offsetMax = new Vector2(-14, -10);

            var vlg = textObj.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 5f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            // Tag & Title
            var headerObj = new GameObject("Header");
            headerObj.transform.SetParent(textObj.transform, false);
            var hTmp = headerObj.AddComponent<TextMeshProUGUI>();
            string hex = ColorUtility.ToHtmlStringRGB(accent);
            hTmp.text = $"<color=#{hex}><size=10.5><b>MODULES {tag}</b></size></color>\n<size=13.5><b>{title}</b></size>";
            hTmp.lineSpacing = 3f;
            hTmp.alignment = TextAlignmentOptions.TopLeft;
            headerObj.GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 36f);

            // Divider
            var divObj = new GameObject("Line");
            divObj.transform.SetParent(textObj.transform, false);
            divObj.AddComponent<RectTransform>().sizeDelta = new Vector2(240f, 1f);
            var divImg = divObj.AddComponent<Image>();
            divImg.color = new Color(accent.r, accent.g, accent.b, 0.3f);

            // Bullets
            var bodyObj = new GameObject("Bullets");
            bodyObj.transform.SetParent(textObj.transform, false);
            var bTmp = bodyObj.AddComponent<TextMeshProUGUI>();
            bTmp.text = bullets;
            bTmp.fontSize = 11f;
            bTmp.lineSpacing = 12f;
            bTmp.alignment = TextAlignmentOptions.TopLeft;
            bTmp.color = new Color(0.85f, 0.92f, 0.98f, 0.95f);
            bodyObj.GetComponent<RectTransform>().sizeDelta = new Vector2(240f, 80f);
        }

        private void BuildBriefingButtonsRow(Transform parent)
        {
            var btnContainer = new GameObject("BtnContainer");
            btnContainer.transform.SetParent(parent, false);
            var cRt = btnContainer.AddComponent<RectTransform>();
            cRt.sizeDelta = new Vector2(880f, 44f);

            var hlg = btnContainer.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            // 1. Primary Action Button [ENTER FLIGHT DECK]
            var enterBtnObj = new GameObject("EnterFlightDeck_Button");
            enterBtnObj.transform.SetParent(btnContainer.transform, false);
            var rt = enterBtnObj.AddComponent<RectTransform>();
            enterFlightDeckButtonRect = rt;
            rt.sizeDelta = new Vector2(320f, 42f);

            var img = enterBtnObj.AddComponent<Image>();
            img.sprite = pillSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.0f, 0.45f, 0.95f, 1f);

            var btn = enterBtnObj.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.2f, 0.9f, 1.0f, 1f);
            colors.pressedColor = new Color(0.0f, 0.35f, 0.8f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(EnterFlightDeck);

            // Outer Neon Glow Border
            var glowObj = new GameObject("GlowBorder");
            glowObj.transform.SetParent(enterBtnObj.transform, false);
            var grt = glowObj.AddComponent<RectTransform>();
            grt.anchorMin = Vector2.zero;
            grt.anchorMax = Vector2.one;
            grt.offsetMin = new Vector2(-2, -2);
            grt.offsetMax = new Vector2(2, 2);
            var gImg = glowObj.AddComponent<Image>();
            gImg.sprite = pillSprite;
            gImg.type = Image.Type.Sliced;
            gImg.color = new Color(0.0f, 0.95f, 1.0f, 0.7f);
            gImg.raycastTarget = false;
            glowObj.transform.SetAsFirstSibling();

            var textObj = new GameObject("Label");
            textObj.transform.SetParent(enterBtnObj.transform, false);
            var trt = textObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = "ENTER FLIGHT DECK  \u2794";
            tmp.fontSize = 14f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.characterSpacing = 1.5f;
            tmp.raycastTarget = false;

            // 2. Secondary Replay Intro Button
            var replayBtnObj = new GameObject("ReplayIntro_Button");
            replayBtnObj.transform.SetParent(btnContainer.transform, false);
            var rrt = replayBtnObj.AddComponent<RectTransform>();
            rrt.sizeDelta = new Vector2(180f, 42f);

            var rImg = replayBtnObj.AddComponent<Image>();
            rImg.sprite = pillSprite;
            rImg.type = Image.Type.Sliced;
            rImg.color = new Color(0.08f, 0.16f, 0.30f, 0.85f);

            var rBtn = replayBtnObj.AddComponent<Button>();
            var rColors = rBtn.colors;
            rColors.normalColor = Color.white;
            rColors.highlightedColor = new Color(0.3f, 0.9f, 1.0f, 1f);
            rColors.pressedColor = new Color(0.1f, 0.5f, 0.9f, 1f);
            rBtn.colors = rColors;
            rBtn.onClick.AddListener(ReplayIntro);

            var rBorderObj = new GameObject("Border");
            rBorderObj.transform.SetParent(replayBtnObj.transform, false);
            var rbrt = rBorderObj.AddComponent<RectTransform>();
            rbrt.anchorMin = Vector2.zero;
            rbrt.anchorMax = Vector2.one;
            rbrt.offsetMin = new Vector2(-1, -1);
            rbrt.offsetMax = new Vector2(1, 1);
            var rbImg = rBorderObj.AddComponent<Image>();
            rbImg.sprite = pillSprite;
            rbImg.type = Image.Type.Sliced;
            rbImg.color = new Color(0.0f, 0.8f, 1.0f, 0.35f);
            rbImg.raycastTarget = false;
            rBorderObj.transform.SetAsFirstSibling();

            var rTextObj = new GameObject("Label");
            rTextObj.transform.SetParent(replayBtnObj.transform, false);
            var rtrt = rTextObj.AddComponent<RectTransform>();
            rtrt.anchorMin = Vector2.zero;
            rtrt.anchorMax = Vector2.one;
            rtrt.offsetMin = Vector2.zero;
            rtrt.offsetMax = Vector2.zero;
            briefingCamToggleBtnText = rTextObj.AddComponent<TextMeshProUGUI>();
            briefingCamToggleBtnText.text = "REPLAY INTRO \u21BA";
            briefingCamToggleBtnText.fontSize = 12f;
            briefingCamToggleBtnText.fontStyle = FontStyles.Bold;
            briefingCamToggleBtnText.alignment = TextAlignmentOptions.Center;
            briefingCamToggleBtnText.color = new Color(0.6f, 0.88f, 1.0f, 1f);
            briefingCamToggleBtnText.raycastTarget = false;

            StartCoroutine(PulseButton(enterBtnObj.transform));
        }

        private IEnumerator PulseButton(Transform target)
        {
            if (target == null) yield break;
            while (true)
            {
                if (currentState == IntroState.TitlePanel && target != null)
                {
                    float wave = Mathf.Sin(Time.unscaledTime * 3.5f) * 0.02f;
                    target.localScale = Vector3.one * (1.0f + wave);
                }
                yield return null;
            }
        }

        // =========================================================================
        // Sprite Generator (Smooth 9-Slice Rounded Rectangles & Pills)
        // =========================================================================

        private void EnsureAssets()
        {
            EnsureProceduralSprites();

#if UNITY_EDITOR
            if (level1PanelSprite == null)
            {
                level1PanelSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/New_UI/LEVEL 1 panel.png");
            }
#endif
        }

        private static void EnsureProceduralSprites()
        {
            if (roundedBoxSprite != null && pillSprite != null && circleSprite != null) return;

            roundedBoxSprite = CreateRoundedRectSprite(64, 64, 16, new Vector4(16, 16, 16, 16));
            pillSprite = CreateRoundedRectSprite(64, 32, 15, new Vector4(16, 16, 16, 16));
            circleSprite = CreateRoundedRectSprite(64, 64, 31, Vector4.zero);
        }

        private static Sprite CreateRoundedRectSprite(int width, int height, int radius, Vector4 border)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[width * height];
            float r = radius;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dist = 0f;
                    if (x < r && y < r)
                        dist = Vector2.Distance(new Vector2(x, y), new Vector2(r, r));
                    else if (x > width - r - 1 && y < r)
                        dist = Vector2.Distance(new Vector2(x, y), new Vector2(width - r - 1, r));
                    else if (x < r && y > height - r - 1)
                        dist = Vector2.Distance(new Vector2(x, y), new Vector2(r, height - r - 1));
                    else if (x > width - r - 1 && y > height - r - 1)
                        dist = Vector2.Distance(new Vector2(x, y), new Vector2(width - r - 1, height - r - 1));

                    float alpha = 1f;
                    if (dist > r)
                    {
                        alpha = Mathf.Clamp01(1f - (dist - r));
                    }

                    colors[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private GameObject FindGameObjectEvenIfInactive(string name)
        {
            var activeObj = GameObject.Find(name);
            if (activeObj != null) return activeObj;

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.isLoaded) return null;

            var roots = scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                if (root.name == name) return root;
                var found = FindInChildren(root.transform, name);
                if (found != null) return found.gameObject;
            }
            return null;
        }

        private Transform FindInChildren(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child.name == name) return child;
                var deeper = FindInChildren(child, name);
                if (deeper != null) return deeper;
            }
            return null;
        }
    }
}
