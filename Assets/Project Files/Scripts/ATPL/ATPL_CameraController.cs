using UnityEngine;

namespace ATPL.Core
{
    public class ATPL_CameraController : MonoBehaviour
    {
        [Header("Target Tracking")]
        [SerializeField] private Transform aircraftTarget;
        [SerializeField] private Camera targetCamera;

        [Header("Multi-Camera Rig Support (Optional)")]
        [SerializeField] private Camera cockpitCamera;
        [SerializeField] private Camera sideCamera;
        [SerializeField] private Camera topCamera;

        [Header("Cockpit First-Person POV Settings")]
        [SerializeField] private float cockpitForwardDistance = 8.5f; // Places camera right at the nose/windshield
        [SerializeField] private float cockpitHeightOffset = 2.2f;    // Eye-level above fuselage center
        [SerializeField] private float cockpitDownwardPitch = 3.0f;   // 3-degree downward sight picture

        [Header("Side Profile Static Transform (Inspector Controlled)")]
        [Tooltip("Fixed position for side profile camera (Static, does NOT follow plane)")]
        [SerializeField] private Vector3 sideProfileStaticPosition = new Vector3(8f, 320f, 1200f);
        [Tooltip("Fixed Euler rotation for side profile camera (Framing 3-degree glidepath and runway)")]
        [SerializeField] private Vector3 sideProfileStaticEuler = new Vector3(8f, -115f, 0f);

        [Header("Side View Camera Drag Panning (Pilot Feature)")]
        [Tooltip("Sensitivity for horizontal mouse drag panning in side view")]
        [SerializeField] private float sideCamPanSensitivity = 2.0f;
        [Tooltip("Maximum horizontal pan distance in world units")]
        [SerializeField] private float sideCamPanLimit = 4000f;
        [Tooltip("Current horizontal pan offset (live Inspector adjustable)")]
        [SerializeField] private float sideCamPanOffset = 0f;
        public float SideCamPanOffset { get => sideCamPanOffset; set => sideCamPanOffset = value; }

        private Vector3 lastMousePosition;
        private bool isDraggingSideCam = false;

        [Header("Top Radar Settings (Oxford ATPL Placement)")]
        [SerializeField] private Vector3 topRadarPosition = new Vector3(-535f, 7540f, 2159f);
        [SerializeField] private Quaternion topRadarRotation = new Quaternion(0.6946584f, 0f, 0f, 0.7193398f);

        [Header("Global Side Cam Clipping Planes")]
        [Tooltip("Default near clip plane for Side Camera on all slides except Slide 04 (default) and Slide 10 (250).")]
        [SerializeField] private float globalSideNearClip = 100f;

        [Header("Slide 07 Circle South Clipping Planes")]
        [SerializeField] private float slide07CircleSouthNearClip = 50f;
        [SerializeField] private float slide07CircleSouthFarClip = 100000f;

        [Header("Transition Smoothing")]
        [SerializeField] private float transitionSpeed = 4.0f;
        [SerializeField] private ATPLCameraView currentView = ATPLCameraView.Cockpit;

        private Vector3 desiredPosition;
        private Quaternion desiredRotation;
        private bool isTransitioning = false;
        private float transitionProgress = 1f;
        private Vector3 transitionStartPosition;
        private Quaternion transitionStartRotation;
        private bool suppressSideCamPan = false;

        // Cached slide controller references to avoid 16x FindFirstObjectByType per frame
        private Slide01_ProblemFramingController cachedS1;
        private Slide02_StraightInAndMinimaController cachedS2;
        private Slide03_SpeedCategoriesController cachedS3;
        private Slide04_MinimumSectorAltitudeController cachedS4;
        private Slide05_ILSGlideslopeController cachedS5;
        private Slide06_PrecisionCategoriesController cachedS6;
        private Slide07_CirclingApproachesController cachedS7;
        private Slide08_ApproachBanController cachedS8;
        private Slide09_ProcedureDesignCharacteristicsController cachedS9;
        private Slide10_NavigationAidsFixesTolerancesController cachedS10;
        private Slide11_StandardTerminalArrivalController cachedS11;
        private Slide12_FiveApproachSegmentsController cachedS12;
        private Slide13_MinimaDatumStackerController cachedS13;
        private Slide14_TrackReversalsController cachedS14;
        private Slide15_MissedApproachSegmentsController cachedS15;
        private Slide16_RNAVBasicTController cachedS16;
        private int lastControllerCacheFrame = -100;

        private void EnsureSlideControllersCached()
        {
            if (Time.frameCount - lastControllerCacheFrame < 60) return;
            lastControllerCacheFrame = Time.frameCount;
            if (cachedS1 == null) cachedS1 = FindFirstObjectByType<Slide01_ProblemFramingController>();
            if (cachedS2 == null) cachedS2 = FindFirstObjectByType<Slide02_StraightInAndMinimaController>();
            if (cachedS3 == null) cachedS3 = FindFirstObjectByType<Slide03_SpeedCategoriesController>();
            if (cachedS4 == null) cachedS4 = FindFirstObjectByType<Slide04_MinimumSectorAltitudeController>();
            if (cachedS5 == null) cachedS5 = FindFirstObjectByType<Slide05_ILSGlideslopeController>();
            if (cachedS6 == null) cachedS6 = FindFirstObjectByType<Slide06_PrecisionCategoriesController>();
            if (cachedS7 == null) cachedS7 = FindFirstObjectByType<Slide07_CirclingApproachesController>();
            if (cachedS8 == null) cachedS8 = FindFirstObjectByType<Slide08_ApproachBanController>();
            if (cachedS9 == null) cachedS9 = FindFirstObjectByType<Slide09_ProcedureDesignCharacteristicsController>();
            if (cachedS10 == null) cachedS10 = FindFirstObjectByType<Slide10_NavigationAidsFixesTolerancesController>();
            if (cachedS11 == null) cachedS11 = FindFirstObjectByType<Slide11_StandardTerminalArrivalController>();
            if (cachedS12 == null) cachedS12 = FindFirstObjectByType<Slide12_FiveApproachSegmentsController>();
            if (cachedS13 == null) cachedS13 = FindFirstObjectByType<Slide13_MinimaDatumStackerController>();
            if (cachedS14 == null) cachedS14 = FindFirstObjectByType<Slide14_TrackReversalsController>();
            if (cachedS15 == null) cachedS15 = FindFirstObjectByType<Slide15_MissedApproachSegmentsController>();
            if (cachedS16 == null) cachedS16 = FindFirstObjectByType<Slide16_RNAVBasicTController>();
        }

        [Header("Far Clip Tuning (Slide 10 Override)")]
        [SerializeField] private float normalCockpitFarClip = 10000f;
        [SerializeField] private float slide10CockpitFarClip = 100000f;

        public ATPLCameraView CurrentView => currentView;
        public Vector3 SideProfileStaticPosition { get => sideProfileStaticPosition; set => sideProfileStaticPosition = value; }
        public Vector3 SideProfileStaticEuler { get => sideProfileStaticEuler; set => sideProfileStaticEuler = value; }

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main != null ? Camera.main : GetComponent<Camera>();
            }
            if (cockpitCamera == null)
            {
                GameObject go = GameObject.Find("Cockpit_POV_Camera");
                if (go != null) cockpitCamera = go.GetComponent<Camera>();
            }
            FindAircraftIfMissing();
            UpdateCockpitCameraFarClip();
        }

        public void SetAircraftTarget(Transform target)
        {
            aircraftTarget = target;
            if (currentView == ATPLCameraView.Cockpit)
            {
                CalculateViewTransforms();
            UpdateCockpitCameraFarClip();
                if (cockpitCamera != null)
                {
                    cockpitCamera.transform.position = desiredPosition;
                    cockpitCamera.transform.rotation = desiredRotation;
                }
                else if (targetCamera != null)
                {
                    targetCamera.transform.position = desiredPosition;
                    targetCamera.transform.rotation = desiredRotation;
                }
            }
        }

        public void FindAircraftIfMissing()
        {
            if (aircraftTarget == null)
            {
                GameObject plane = GameObject.Find("Low Poly Filler Flight");
                if (plane == null) plane = GameObject.Find("Low Poly Filler Flight (5)");
                if (plane != null) aircraftTarget = plane.transform;
            }
        }

        public void ResetSideCamPan()
        {
            sideCamPanOffset = 0f;
            isDraggingSideCam = false;
        }

        private void Update()
        {
            HandleSideCamDragPan();
        }

        private bool isPointerDownOverUI = false;

        public bool IsPointerOverUIOrSlider()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                if (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject() ||
                    UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != null)
                {
                    return true;
                }
            }

            Vector2 mousePos = Input.mousePosition;

            // Check all active Sliders in the scene to guarantee panning is blocked when touching any slider
            var sliders = FindObjectsByType<UnityEngine.UI.Slider>(FindObjectsSortMode.None);
            foreach (var sl in sliders)
            {
                if (sl != null && sl.gameObject.activeInHierarchy)
                {
                    RectTransform rt = sl.GetComponent<RectTransform>();
                    if (rt != null && RectTransformUtility.RectangleContainsScreenPoint(rt, mousePos))
                    {
                        return true;
                    }
                }
            }

            // Check Interactive Drawer right panel
            var drawerObj = GameObject.Find("InteractiveDrawer");
            if (drawerObj != null && drawerObj.activeInHierarchy)
            {
                RectTransform dRt = drawerObj.GetComponent<RectTransform>();
                if (dRt != null && RectTransformUtility.RectangleContainsScreenPoint(dRt, mousePos))
                {
                    return true;
                }
            }

            return false;
        }

        private void HandleSideCamDragPan()
        {
            if (currentView != ATPLCameraView.SideProfile || suppressSideCamPan)
            {
                isDraggingSideCam = false;
                isPointerDownOverUI = false;
                if (suppressSideCamPan) sideCamPanOffset = 0f;
                return;
            }

            bool mouseDown = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);
            bool mouseHeld = Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2);
            bool mouseUp = Input.GetMouseButtonUp(0) || Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2);

            if (mouseDown)
            {
                if (IsPointerOverUIOrSlider())
                {
                    isPointerDownOverUI = true;
                    isDraggingSideCam = false;
                    return;
                }

                isPointerDownOverUI = false;
                isDraggingSideCam = true;
                lastMousePosition = Input.mousePosition;
            }
            else if (mouseHeld)
            {
                if (isPointerDownOverUI || IsPointerOverUIOrSlider())
                {
                    isDraggingSideCam = false;
                    return;
                }

                if (isDraggingSideCam)
                {
                    Vector3 delta = Input.mousePosition - lastMousePosition;
                    lastMousePosition = Input.mousePosition;

                    sideCamPanOffset -= delta.x * sideCamPanSensitivity;
                    sideCamPanOffset = Mathf.Clamp(sideCamPanOffset, -sideCamPanLimit, sideCamPanLimit);
                    isTransitioning = false;
                }
            }
            else if (mouseUp)
            {
                isDraggingSideCam = false;
                isPointerDownOverUI = false;
            }
        }

        private void Start()
        {
            SetCameraView(currentView, true);
        }

        public void MoveToCustomTransform(Vector3 pos, Quaternion rot)
        {
            currentView = ATPLCameraView.Custom;
            desiredPosition = pos;
            desiredRotation = rot;

            if (cockpitCamera != null && sideCamera != null && topCamera != null)
            {
                cockpitCamera.gameObject.SetActive(false);
                sideCamera.gameObject.SetActive(false);
                topCamera.gameObject.SetActive(true);
                topCamera.transform.position = pos;
                topCamera.transform.rotation = rot;
                return;
            }

            if (targetCamera != null)
            {
                targetCamera.transform.position = pos;
                targetCamera.transform.rotation = rot;
                isTransitioning = false;
            }
        }

        public void SetIntroCameraTransform(Vector3 pos, Quaternion rot)
        {
            currentView = ATPLCameraView.Intro;
            desiredPosition = pos;
            desiredRotation = rot;

            if (cockpitCamera != null && sideCamera != null && topCamera != null)
            {
                cockpitCamera.gameObject.SetActive(false);
                topCamera.gameObject.SetActive(false);
                sideCamera.gameObject.SetActive(true);
                sideCamera.transform.position = pos;
                sideCamera.transform.rotation = rot;
                if (hasCachedDefaultSideClip && Mathf.Abs(sideCamera.nearClipPlane - defaultSideNearClip) > 0.1f)
                {
                    sideCamera.nearClipPlane = defaultSideNearClip;
                }
                return;
            }

            if (targetCamera != null)
            {
                targetCamera.transform.position = pos;
                targetCamera.transform.rotation = rot;
                isTransitioning = false;
            }
        }

        public void SetCameraView(ATPLCameraView view, bool immediate = false)
        {
            if (currentView != view)
            {
                sideCamPanOffset = 0f;
            }
            currentView = view;
            CalculateViewTransforms();
            UpdateCockpitCameraFarClip();

            // If user has 3 dedicated cameras assigned, toggle them
            if (cockpitCamera != null && sideCamera != null && topCamera != null)
            {
                cockpitCamera.gameObject.SetActive(view == ATPLCameraView.Cockpit);
                sideCamera.gameObject.SetActive(view == ATPLCameraView.SideProfile || view == ATPLCameraView.PlaneCam);
                topCamera.gameObject.SetActive(view == ATPLCameraView.TopRadar);

                Camera activeRigCam = GetActiveCameraForCurrentView();
                if (immediate)
                {
                    if (activeRigCam != null)
                    {
                        activeRigCam.transform.position = desiredPosition;
                        activeRigCam.transform.rotation = desiredRotation;
                    }
                    isTransitioning = false;
                    transitionProgress = 1f;
                }
                else
                {
                    BeginTransitionFrom(activeRigCam, restartIfActive: true);
                }
                return;
            }

            if (immediate && targetCamera != null)
            {
                targetCamera.transform.position = desiredPosition;
                targetCamera.transform.rotation = desiredRotation;
                isTransitioning = false;
                transitionProgress = 1f;
            }
            else
            {
                BeginTransitionFrom(targetCamera, restartIfActive: true);
            }
        }

        private Camera GetActiveCameraForCurrentView()
        {
            if (cockpitCamera != null && sideCamera != null && topCamera != null)
            {
                switch (currentView)
                {
                    case ATPLCameraView.Cockpit: return cockpitCamera;
                    case ATPLCameraView.SideProfile:
                    case ATPLCameraView.PlaneCam: return sideCamera;
                    case ATPLCameraView.TopRadar: return topCamera;
                }
            }
            return targetCamera;
        }

        private void BeginTransitionFrom(Camera cam, bool restartIfActive)
        {
            if (isTransitioning && !restartIfActive) return;

            if (cam != null)
            {
                transitionStartPosition = cam.transform.position;
                transitionStartRotation = cam.transform.rotation;
            }
            else
            {
                transitionStartPosition = desiredPosition;
                transitionStartRotation = desiredRotation;
            }
            transitionProgress = 0f;
            isTransitioning = true;
        }

        private void CalculateViewTransforms()
        {
            switch (currentView)
            {
                case ATPLCameraView.Cockpit:
                    EnsureSlideControllersCached();
                    var s16Cockpit = cachedS16;
                    var s15Cockpit = cachedS15;
                    var s14Cockpit = cachedS14;
                    var s13Cockpit = cachedS13;
                    var s12Cockpit = cachedS12;
                    var s11Cockpit = cachedS11;
                    var s10Cockpit = cachedS10;
                    var s09Cockpit = cachedS9;
                    var s8Cockpit = cachedS8;
                    var s7Cockpit = cachedS7;
                    var s6Cockpit = cachedS6;
                    var s5Cockpit = cachedS5;
                    var s2Cockpit = cachedS2;
                    var s1Cockpit = cachedS1;

                    if (s16Cockpit != null && s16Cockpit.IsSlide16Active)
                    {
                        desiredPosition = s16Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s16Cockpit.GetActiveCockpitViewEuler());
                        isTransitioning = false;
                    }
                    else if (s15Cockpit != null && s15Cockpit.IsSlide15Active)
                    {
                        desiredPosition = s15Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s15Cockpit.GetActiveCockpitViewEuler());
                        isTransitioning = false;
                    }
                    else if (s14Cockpit != null && s14Cockpit.IsSlide14Active)
                    {
                        desiredPosition = s14Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s14Cockpit.GetActiveCockpitViewEuler());
                        isTransitioning = false; // Directly track scale 2000 aircraft cockpit
                    }
                    else if (s13Cockpit != null && s13Cockpit.IsSlide13Active)
                    {
                        desiredPosition = s13Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s13Cockpit.GetActiveCockpitViewEuler());
                        isTransitioning = false; // Directly track scale 2000 aircraft cockpit
                    }
                    else if (s12Cockpit != null && s12Cockpit.IsSlide12Active)
                    {
                        desiredPosition = s12Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s12Cockpit.GetActiveCockpitViewEuler());
                        isTransitioning = false; // Directly track scale 2000 aircraft cockpit
                    }
                    else if (s11Cockpit != null && s11Cockpit.IsSlide11Active)
                    {
                        desiredPosition = s11Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s11Cockpit.GetActiveCockpitViewEuler());
                        isTransitioning = false; // Directly track scale 2000 aircraft cockpit
                    }
                    else if (s10Cockpit != null && s10Cockpit.IsSlide10Active)
                    {
                        desiredPosition = s10Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s10Cockpit.GetActiveCockpitViewEuler());
                        isTransitioning = false;
                    }
                    else if (s09Cockpit != null && s09Cockpit.IsSlide09Active)
                    {
                        desiredPosition = s09Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s09Cockpit.GetActiveCockpitViewEuler());
                        isTransitioning = false;
                    }
                    else if (s8Cockpit != null && s8Cockpit.IsSlide08Active)
                    {
                        desiredPosition = s8Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s8Cockpit.GetActiveCockpitViewEuler());
                        isTransitioning = false; // Directly track aircraft cockpit
                    }
                    else if (s7Cockpit != null && s7Cockpit.IsSlide07Active)
                    {
                        desiredPosition = s7Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s7Cockpit.GetActiveCockpitViewEuler());
                        isTransitioning = false; // Directly track aircraft cockpit
                    }
                    else if (s6Cockpit != null && s6Cockpit.IsSlide06Active)
                    {
                        desiredPosition = s6Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s6Cockpit.GetActiveCockpitViewEuler());
                    }
                    else if (s5Cockpit != null && s5Cockpit.IsSlide05Active)
                    {
                        desiredPosition = s5Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s5Cockpit.GetActiveCockpitViewEuler());
                    }
                    else if (s2Cockpit != null && s2Cockpit.IsSlide02Active)
                    {
                        desiredPosition = s2Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s2Cockpit.GetActiveCockpitViewEuler());
                        isTransitioning = false;
                    }
                    else if (s1Cockpit != null && s1Cockpit.IsSlide01Active)
                    {
                        desiredPosition = s1Cockpit.GetActiveCockpitViewPosition();
                        desiredRotation = Quaternion.Euler(s1Cockpit.GetActiveCockpitViewEuler());
                        isTransitioning = false;
                    }
                    else if (aircraftTarget != null)
                    {
                        Vector3 flightDir = new Vector3(0f, 0f, -1f);
                        desiredPosition = aircraftTarget.position + (flightDir * cockpitForwardDistance) + (Vector3.up * cockpitHeightOffset);
                        desiredRotation = Quaternion.Euler(cockpitDownwardPitch, 180f, 0f);
                    }
                    else
                    {
                        desiredPosition = new Vector3(-842f, 182f, 1500f);
                        desiredRotation = Quaternion.Euler(3f, 180f, 0f);
                    }
                    break;

                case ATPLCameraView.SideProfile:
                    EnsureSlideControllersCached();
                    var s16Side = cachedS16;
                    var s15Side = cachedS15;
                    var s14Side = cachedS14;
                    var s13Side = cachedS13;
                    var s12Side = cachedS12;
                    var s11Side = cachedS11;
                    var s10Side = cachedS10;
                    var s09Side = cachedS9;
                    var s8Side = cachedS8;
                    var s7Side = cachedS7;
                    var s6Side = cachedS6;
                    var s5Side = cachedS5;
                    var s4Side = cachedS4;
                    var s3Side = cachedS3;
                    var s2Side = cachedS2;
                    var s1Side = cachedS1;

                    suppressSideCamPan = false;
                    if (s16Side != null && s16Side.IsSlide16Active)
                    {
                        Vector3 targetSidePos = s16Side.GetActiveSideViewPosition();
                        Quaternion targetSideRot = Quaternion.Euler(s16Side.GetActiveSideViewEuler());
                        if (targetCamera != null && !isTransitioning && Vector3.Distance(targetCamera.transform.position, targetSidePos) > 300f)
                        {
                            BeginTransitionFrom(GetActiveCameraForCurrentView(), restartIfActive: false);
                        }
                        desiredPosition = targetSidePos;
                        desiredRotation = targetSideRot;
                    }
                    else if (s15Side != null && s15Side.IsSlide15Active)
                    {
                        suppressSideCamPan = s15Side.FollowAircraftInSideView;
                        Vector3 targetSidePos = s15Side.GetActiveSideViewPosition();
                        Quaternion targetSideRot = Quaternion.Euler(s15Side.GetActiveSideViewEuler());
                        if (!suppressSideCamPan && targetCamera != null && !isTransitioning && Vector3.Distance(targetCamera.transform.position, targetSidePos) > 300f)
                        {
                            BeginTransitionFrom(GetActiveCameraForCurrentView(), restartIfActive: false);
                        }
                        desiredPosition = targetSidePos;
                        desiredRotation = targetSideRot;
                    }
                    else if (s14Side != null && s14Side.IsSlide14Active)
                    {
                        suppressSideCamPan = s14Side.FollowAircraftInSideView;
                        Vector3 targetSidePos = s14Side.GetActiveSideViewPosition();
                        Quaternion targetSideRot = Quaternion.Euler(s14Side.GetActiveSideViewEuler());
                        if (!suppressSideCamPan && targetCamera != null && !isTransitioning && Vector3.Distance(targetCamera.transform.position, targetSidePos) > 300f)
                        {
                            BeginTransitionFrom(GetActiveCameraForCurrentView(), restartIfActive: false);
                        }
                        desiredPosition = targetSidePos;
                        desiredRotation = targetSideRot;
                    }
                    else if (s13Side != null && s13Side.IsSlide13Active)
                    {
                        suppressSideCamPan = true;
                        desiredPosition = s13Side.GetActiveSideViewPosition();
                        desiredRotation = Quaternion.Euler(s13Side.GetActiveSideViewEuler());
                    }
                    else if (s12Side != null && s12Side.IsSlide12Active)
                    {
                        suppressSideCamPan = s12Side.FollowAircraftInSideView;
                        Vector3 targetSidePos = s12Side.GetActiveSideViewPosition();
                        Quaternion targetSideRot = Quaternion.Euler(s12Side.GetActiveSideViewEuler());
                        if (!suppressSideCamPan && targetCamera != null && !isTransitioning && Vector3.Distance(targetCamera.transform.position, targetSidePos) > 300f)
                        {
                            BeginTransitionFrom(GetActiveCameraForCurrentView(), restartIfActive: false);
                        }
                        desiredPosition = targetSidePos;
                        desiredRotation = targetSideRot;
                    }
                    else if (s11Side != null && s11Side.IsSlide11Active)
                    {
                        suppressSideCamPan = s11Side.FollowAircraftInSideView;
                        Vector3 targetSidePos = s11Side.GetActiveSideViewPosition();
                        Quaternion targetSideRot = Quaternion.Euler(s11Side.GetActiveSideViewEuler());
                        if (!suppressSideCamPan && targetCamera != null && !isTransitioning && Vector3.Distance(targetCamera.transform.position, targetSidePos) > 300f)
                        {
                            BeginTransitionFrom(GetActiveCameraForCurrentView(), restartIfActive: false);
                        }
                        desiredPosition = targetSidePos;
                        desiredRotation = targetSideRot;
                    }
                    else if (s10Side != null && s10Side.IsSlide10Active)
                    {
                        suppressSideCamPan = s10Side.FollowAircraftInSideView;
                        desiredPosition = s10Side.GetActiveFixViewPosition();
                        desiredRotation = Quaternion.Euler(s10Side.GetActiveFixViewEuler());
                    }
                    else if (s09Side != null && s09Side.IsSlide09Active)
                    {
                        suppressSideCamPan = true;
                        desiredPosition = s09Side.GetActiveSideViewPosition();
                        desiredRotation = Quaternion.Euler(s09Side.GetActiveSideViewEuler());
                    }
                    else if (s8Side != null && s8Side.IsSlide08Active)
                    {
                        suppressSideCamPan = s8Side.FollowAircraftInSideView;
                        Vector3 targetSidePos = s8Side.GetActiveSideViewPosition();
                        Quaternion targetSideRot = Quaternion.Euler(s8Side.GetActiveSideViewEuler());
                        if (!suppressSideCamPan && targetCamera != null && !isTransitioning && Vector3.Distance(targetCamera.transform.position, targetSidePos) > 300f)
                        {
                            BeginTransitionFrom(GetActiveCameraForCurrentView(), restartIfActive: false);
                        }
                        desiredPosition = targetSidePos;
                        desiredRotation = targetSideRot;
                    }
                    else if (s7Side != null && s7Side.IsSlide07Active)
                    {
                        suppressSideCamPan = s7Side.FollowAircraftInSideView;
                        Vector3 targetSidePos = s7Side.GetActiveSideViewPosition();
                        Quaternion targetSideRot = Quaternion.Euler(s7Side.GetActiveSideViewEuler());
                        if (!suppressSideCamPan && targetCamera != null && !isTransitioning && Vector3.Distance(targetCamera.transform.position, targetSidePos) > 300f)
                        {
                            BeginTransitionFrom(GetActiveCameraForCurrentView(), restartIfActive: false);
                        }
                        desiredPosition = targetSidePos;
                        desiredRotation = targetSideRot;
                    }
                    else if (s6Side != null && s6Side.IsSlide06Active)
                    {
                        desiredPosition = s6Side.GetActiveSideViewPosition();
                        desiredRotation = Quaternion.Euler(s6Side.GetActiveSideViewEuler());
                    }
                    else if (s5Side != null && s5Side.IsSlide05Active)
                    {
                        suppressSideCamPan = s5Side.FollowAircraftInSideView;
                        desiredPosition = s5Side.GetActiveSideViewPosition();
                        desiredRotation = Quaternion.Euler(s5Side.GetActiveSideViewEuler());
                    }
                    else if (s4Side != null && s4Side.IsSlide04Active)
                    {
                        desiredPosition = s4Side.GetActiveSideViewPosition();
                        desiredRotation = Quaternion.Euler(s4Side.GetActiveSideViewEuler());
                    }
                    else if (s3Side != null && s3Side.IsSlide03Active)
                    {
                        desiredPosition = s3Side.SideViewPosition;
                        desiredRotation = Quaternion.Euler(s3Side.SideViewEuler);
                    }
                    else if (s2Side != null && s2Side.IsSlide02Active)
                    {
                        suppressSideCamPan = s2Side.FollowAircraftInSideView;
                        desiredPosition = s2Side.GetActiveSideViewPosition();
                        desiredRotation = Quaternion.Euler(s2Side.GetActiveSideViewEuler());
                    }
                    else if (s1Side != null && s1Side.IsSlide01Active)
                    {
                        suppressSideCamPan = s1Side.FollowAircraftInSideView;
                        desiredPosition = s1Side.GetActiveSideViewPosition();
                        desiredRotation = Quaternion.Euler(s1Side.GetActiveSideViewEuler());
                    }
                    else
                    {
                        desiredPosition = sideProfileStaticPosition;
                        desiredRotation = Quaternion.Euler(sideProfileStaticEuler);
                    }

                    // Keep aircraft centered in Side View when following; otherwise allow horizontal drag pan.
                    if (suppressSideCamPan)
                    {
                        sideCamPanOffset = 0f;
                    }
                    else
                    {
                        Vector3 rightDir = desiredRotation * Vector3.right;
                        rightDir.y = 0f;
                        if (rightDir.sqrMagnitude > 0.001f)
                        {
                            rightDir.Normalize();
                            desiredPosition += rightDir * sideCamPanOffset;
                        }
                    }
                    break;

                case ATPLCameraView.TopRadar:
                    EnsureSlideControllersCached();
                    var s16Top = cachedS16;
                    var s15Top = cachedS15;
                    var s14Top = cachedS14;
                    var s13Top = cachedS13;
                    var s12Top = cachedS12;
                    var s11Top = cachedS11;
                    var s10Top = cachedS10;
                    var s09Top = cachedS9;
                    var s8Top = cachedS8;
                    var s7Top = cachedS7;
                    var s6Top = cachedS6;
                    var s5Top = cachedS5;
                    var s4Top = cachedS4;
                    var s3Top = cachedS3;
                    var s2Top = cachedS2;
                    var s1Top = cachedS1;

                    if (s16Top != null && s16Top.IsSlide16Active)
                    {
                        desiredPosition = s16Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s16Top.GetActiveTopViewEuler());
                    }
                    else if (s15Top != null && s15Top.IsSlide15Active)
                    {
                        desiredPosition = s15Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s15Top.GetActiveTopViewEuler());
                    }
                    else if (s14Top != null && s14Top.IsSlide14Active)
                    {
                        desiredPosition = s14Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s14Top.GetActiveTopViewEuler());
                    }
                    else if (s13Top != null && s13Top.IsSlide13Active)
                    {
                        desiredPosition = s13Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s13Top.GetActiveTopViewEuler());
                    }
                    else if (s12Top != null && s12Top.IsSlide12Active)
                    {
                        desiredPosition = s12Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s12Top.GetActiveTopViewEuler());
                    }
                    else if (s11Top != null && s11Top.IsSlide11Active)
                    {
                        desiredPosition = s11Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s11Top.GetActiveTopViewEuler());
                    }
                    else if (s10Top != null && s10Top.IsSlide10Active)
                    {
                        desiredPosition = s10Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s10Top.GetActiveTopViewEuler());
                    }
                    else if (s09Top != null && s09Top.IsSlide09Active)
                    {
                        desiredPosition = s09Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s09Top.GetActiveTopViewEuler());
                    }
                    else if (s8Top != null && s8Top.IsSlide08Active)
                    {
                        desiredPosition = s8Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s8Top.GetActiveTopViewEuler());
                    }
                    else if (s7Top != null && s7Top.IsSlide07Active)
                    {
                        desiredPosition = s7Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s7Top.GetActiveTopViewEuler());
                    }
                    else if (s6Top != null && s6Top.IsSlide06Active)
                    {
                        desiredPosition = s6Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s6Top.GetActiveTopViewEuler());
                    }
                    else if (s5Top != null && s5Top.IsSlide05Active)
                    {
                        desiredPosition = s5Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s5Top.GetActiveTopViewEuler());
                    }
                    else if (s4Top != null && s4Top.IsSlide04Active)
                    {
                        desiredPosition = s4Top.GetActiveTopViewPosition();
                        desiredRotation = s4Top.GetActiveTopViewRotation();
                    }
                    else if (s3Top != null && s3Top.IsSlide03Active)
                    {
                        desiredPosition = s3Top.TopViewPosition;
                        desiredRotation = Quaternion.Euler(s3Top.TopViewEuler);
                    }
                    else if (s2Top != null && s2Top.IsSlide02Active)
                    {
                        desiredPosition = s2Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s2Top.GetActiveTopViewEuler());
                    }
                    else if (s1Top != null && s1Top.IsSlide01Active)
                    {
                        desiredPosition = s1Top.GetActiveTopViewPosition();
                        desiredRotation = Quaternion.Euler(s1Top.GetActiveTopViewEuler());
                    }
                    else
                    {
                        desiredPosition = topRadarPosition;
                        desiredRotation = topRadarRotation;
                    }
                    break;

                case ATPLCameraView.PlaneCam:
                    var s4Plane = FindFirstObjectByType<Slide04_MinimumSectorAltitudeController>();
                    if (s4Plane != null && s4Plane.IsSlide04Active)
                    {
                        suppressSideCamPan = true;
                        desiredPosition = s4Plane.GetActivePlaneCamPosition();
                        desiredRotation = s4Plane.GetActivePlaneCamRotation();
                    }
                    else
                    {
                        desiredPosition = sideProfileStaticPosition;
                        desiredRotation = Quaternion.Euler(sideProfileStaticEuler);
                    }
                    break;

                case ATPLCameraView.Custom:
                    // Preserved via MoveToCustomTransform
                    break;

                case ATPLCameraView.Intro:
                    // Preserved via SetIntroCameraTransform
                    break;
            }
        }

        private void LateUpdate()
        {
            if (currentView == ATPLCameraView.Intro)
            {
                if (sideCamera != null && sideCamera.gameObject.activeSelf)
                {
                    sideCamera.transform.position = desiredPosition;
                    sideCamera.transform.rotation = desiredRotation;
                }
                else if (targetCamera != null)
                {
                    targetCamera.transform.position = desiredPosition;
                    targetCamera.transform.rotation = desiredRotation;
                }
                return;
            }

            if (currentView == ATPLCameraView.Custom)
            {
                if (topCamera != null && topCamera.gameObject.activeSelf)
                {
                    topCamera.transform.position = desiredPosition;
                    topCamera.transform.rotation = desiredRotation;
                }
                else if (targetCamera != null)
                {
                    targetCamera.transform.position = desiredPosition;
                    targetCamera.transform.rotation = desiredRotation;
                }
                return;
            }

            CalculateViewTransforms();
            UpdateCockpitCameraFarClip();

            // If using separate cameras, update active one
            if (cockpitCamera != null && currentView == ATPLCameraView.Cockpit)
            {
                cockpitCamera.transform.position = desiredPosition;
                cockpitCamera.transform.rotation = desiredRotation;
                return;
            }
            if (sideCamera != null && (currentView == ATPLCameraView.SideProfile || currentView == ATPLCameraView.PlaneCam))
            {
                ApplySmoothedOrDirectTransform(sideCamera);
                return;
            }
            if (topCamera != null && currentView == ATPLCameraView.TopRadar)
            {
                ApplySmoothedOrDirectTransform(topCamera);
                return;
            }

            // Single Main Camera lerp
            if (targetCamera == null) return;
            ApplySmoothedOrDirectTransform(targetCamera);
        }

        private void ApplySmoothedOrDirectTransform(Camera cam)
        {
            if (cam == null) return;

            if (isTransitioning)
            {
                // Time-bounded SmoothStep blend guarantees convergence even while tracking moving aircraft.
                float stepRate = Mathf.Max(0.5f, transitionSpeed * 0.45f);
                transitionProgress = Mathf.MoveTowards(transitionProgress, 1f, Time.deltaTime * stepRate);
                float eased = Mathf.SmoothStep(0f, 1f, transitionProgress);

                cam.transform.position = Vector3.Lerp(transitionStartPosition, desiredPosition, eased);
                cam.transform.rotation = Quaternion.Slerp(transitionStartRotation, desiredRotation, eased);

                if (transitionProgress >= 1f)
                {
                    cam.transform.position = desiredPosition;
                    cam.transform.rotation = desiredRotation;
                    isTransitioning = false;
                }
            }
            else
            {
                cam.transform.position = desiredPosition;
                cam.transform.rotation = desiredRotation;
            }
        }

        private bool hasCachedDefaultSideClip = false;
        private float defaultSideNearClip = 0.5f;
        private float defaultSideFarClip = 100000f;

        public void UpdateCockpitCameraFarClip()
        {
            if (cockpitCamera == null)
            {
                var camObj = GameObject.Find("Cockpit_POV_Camera");
                if (camObj != null) cockpitCamera = camObj.GetComponent<Camera>();
            }
            if (cockpitCamera == null) return;

            bool isSlide10 = false;
            var master = FindFirstObjectByType<ATPL_MasterController>();
            if (master != null && master.CurrentScene != null)
            {
                if (master.CurrentScene.id == 10) isSlide10 = true;
            }
            if (!isSlide10)
            {
                var ui = FindFirstObjectByType<ATPL_UIManager>();
                if (ui != null && ui.ActiveSceneData != null)
                {
                    if (ui.ActiveSceneData.id == 10) isSlide10 = true;
                }
            }
            if (!isSlide10)
            {
                var s11 = FindFirstObjectByType<Slide11_StandardTerminalArrivalController>();
                if (s11 != null && s11.IsSlide11Active) isSlide10 = true;
            }
            if (!isSlide10)
            {
                var s10 = FindFirstObjectByType<Slide10_NavigationAidsFixesTolerancesController>();
                if (s10 != null && s10.IsSlide10Active) isSlide10 = true;
            }

            bool isSlide08 = false;
            var s08 = FindFirstObjectByType<Slide08_ApproachBanController>();
            if (s08 != null && s08.IsSlide08Active) isSlide08 = true;
            if (!isSlide08)
            {
                if (master != null && master.CurrentScene != null && master.CurrentScene.id == 8) isSlide08 = true;
                else if (FindFirstObjectByType<ATPL_UIManager>()?.ActiveSceneData?.id == 8) isSlide08 = true;
            }

            float targetFar = normalCockpitFarClip;

            // Slide 10, Slide 08, or Slide 07 Lost Visual Go-Around: elevate far clip to 100,000
            bool shouldElevateFar = isSlide10 || isSlide08;
            var s07 = FindFirstObjectByType<Slide07_CirclingApproachesController>();
            if (s07 != null && s07.IsSlide07Active && s07.ActiveMode == Slide07FlightMode.LostVisualGoAround)
            {
                shouldElevateFar = true;
            }

            if (shouldElevateFar)
            {
                targetFar = slide10CockpitFarClip; // 100000f
            }

            float targetNear = shouldElevateFar ? 15f : 5f;
            bool isSlide07CircleSouth = s07 != null && s07.IsSlide07Active && s07.ActiveMode == Slide07FlightMode.CircleSouth27;
            if (isSlide07CircleSouth)
            {
                targetNear = slide07CircleSouthNearClip;
                targetFar = slide07CircleSouthFarClip;
            }

            if (Mathf.Abs(cockpitCamera.nearClipPlane - targetNear) > 0.1f)
            {
                cockpitCamera.nearClipPlane = targetNear;
            }

            if (Mathf.Abs(cockpitCamera.farClipPlane - targetFar) > 1f)
            {
                cockpitCamera.farClipPlane = targetFar;
            }

            if (sideCamera != null)
            {
                if (!hasCachedDefaultSideClip)
                {
                    defaultSideNearClip = sideCamera.nearClipPlane;
                    defaultSideFarClip = sideCamera.farClipPlane;
                    hasCachedDefaultSideClip = true;
                }

                bool isIntroActive = currentView == ATPLCameraView.Intro || ATPL_CinematicIntroController.IsIntroActive;
                var s04 = cachedS4 != null ? cachedS4 : FindFirstObjectByType<Slide04_MinimumSectorAltitudeController>();
                bool isSlide04Msa = s04 != null && s04.IsSlide04Active;
                var s14 = cachedS14 != null ? cachedS14 : FindFirstObjectByType<Slide14_TrackReversalsController>();
                bool isSlide13TrackReversal = s14 != null && s14.IsSlide14Active;
                bool isSlide10Star = isSlide10;
                float targetSideNear = (isSlide10Star || isSlide13TrackReversal)
                    ? 250f
                    : ((isSlide04Msa || isIntroActive) ? defaultSideNearClip : globalSideNearClip);
                float targetSideFar = isSlide07CircleSouth
                    ? slide07CircleSouthFarClip
                    : (isSlide10Star ? slide10CockpitFarClip : defaultSideFarClip);

                if (Mathf.Abs(sideCamera.nearClipPlane - targetSideNear) > 0.1f)
                {
                    sideCamera.nearClipPlane = targetSideNear;
                }
                if (Mathf.Abs(sideCamera.farClipPlane - targetSideFar) > 1f)
                {
                    sideCamera.farClipPlane = targetSideFar;
                }
            }
        }
    }
}
