using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    /// <summary>
    /// Slide 09: Procedure Design & Physical Characteristics (Oxford ATPL Figures 8.3 & 8.4 • ICAO Doc 8168 PANS-OPS).
    /// Features:
    /// 1. Exactly 3 Protected Surface Planes forming the iconic Figure 8.4 cross-sectional trough:
    ///    - Central Green Plane (#10B981): Primary Area (50% of total width) at 100% full MOC ceiling (1,000 ft / 300 m).
    ///    - Left Yellow Plane (#F59E0B): Left Secondary Area (outer 25% width), sloping down from 100% MOC to 0% MOC at outer edge.
    ///    - Right Yellow Plane (#F59E0B): Right Secondary Area (outer 25% width), sloping down from 100% MOC to 0% MOC at outer edge.
    /// 2. Slide 13 Datum Stacker Mechanism adapted for 'tower -2 (1)' obstacle:
    ///    - Red Box encasing the tower snugly (fixed width and depth).
    ///    - Sky-Blue MOC Box stacked on top of the red box:
    ///      * In Primary Area (0% - 50% offset): Stays at full 100% MOC (touches green plane).
    ///      * In Secondary Area (50% - 100% offset): Linearly tapers down to 0 ft (touches sloping yellow plane).
    /// 3. Sliders:
    ///    - Slider 1: Obstacle Lateral Offset (0% - 100% of half-width).
    ///    - Slider 2: Along-Track Slicer Position (10% - 95% along approach).
    ///    - Inspector Checkbox 'lockTowerToInitialPosition':
    ///      * When TRUE: Tower stays at its established Z position; Slicer plane moves along-track.
    ///      * When FALSE: Tower moves along-track together with the slicer!
    /// 4. Continuous Aircraft Flight:
    ///    - Dedicated aircraft flies continuously down the runway centerline at a safe altitude above the primary plane, looping smoothly without interruption.
    /// </summary>
    public class Slide09_ProcedureDesignCharacteristicsController : MonoBehaviour
    {
        [Header("Active State")]
        [SerializeField] private bool isSlide09Active = false;
        public bool IsSlide09Active => isSlide09Active;

        [Header("Corridor Geometry & Dimensions")]
        [SerializeField] private Vector3 runwayThresholdPos = new Vector3(-842f, 135f, 316f);
        [SerializeField] private float groundBaseY = 122f;
        [SerializeField] private float corridorStartZ = 8500f;
        [SerializeField] private float corridorEndZ = 3500f;
        [SerializeField] private float corridorHalfWidth = 1200f; // Total half-width (Primary 600m + Secondary 600m)
        [SerializeField] private float primaryAreaRatio = 0.5f;   // Central 50% is Primary
        [Tooltip("1,000 FT Minimum Obstacle Clearance height in scene units, placed strictly ABOVE the tower peak")]
        [SerializeField] private float fullMocMeters = 300f;      // 100% MOC height in scene units (1,000 ft = 300 m)

        [Header("Interactive Parameters")]
        [Range(0f, 100f)]
        [SerializeField] private float obstacleLateralPercent = 42f; // Default 42% (starts right at tower -2 (1) location)
        [Range(10f, 95f)]
        [SerializeField] private float alongTrackSlicerPercent = 55f;
        [Tooltip("When TRUE, tower stays at its initial baseline Z; when FALSE, tower moves along-track with Slider 2")]
        [SerializeField] private bool lockTowerToInitialPosition = true;
        [Tooltip("When TRUE, tower stays locked at baseline X; when FALSE, slider 1 moves tower laterally")]
        [SerializeField] private bool lockTowerXToInitialPosition = false;

        [Header("Obstacle Tower & Slide 13 Stacker")]
        [SerializeField] private Transform towerObstacle;
        [SerializeField] private Vector3 towerBasePos = new Vector3(-333f, 122f, 6243f);
        [SerializeField] private Vector3 baseTowerScale = new Vector3(700f, 700f, 700f);
        [SerializeField] private float fixedBoxWidth = 160f;
        [SerializeField] private float fixedBoxDepth = 160f;

        [Header("Aircraft & Continuous Flight")]
        [SerializeField] private GameObject aircraftSlide09;
        [SerializeField] private Vector3 aircraftEulerOffset = new Vector3(-90f, 0f, 0f);
        [SerializeField] private float aircraftScaleMultiplier = 2000f;
        [SerializeField] private float flightSpeed = 350f;
        [SerializeField] private float aircraftClearanceAbovePrimary = 40f;
        [SerializeField] private float currentAircraftZ = 8500f;
        [Tooltip("Extra rollout distance (units) after nosewheel lowers to 0 deg")]
        [SerializeField] private float extraRolloutAfterNoseDown = 250f;
        [SerializeField] private bool isPaused = false;
        private bool hasInitializedFlightRotation = false;
        private Quaternion currentFlightRot = Quaternion.identity;

        [Header("Camera Views")]
        [SerializeField] private Vector3 frontViewPosition = new Vector3(-842f, 850f, 2200f);
        [SerializeField] private Vector3 frontViewEuler = new Vector3(14f, 0f, 0f);
        [SerializeField] private Vector3 topViewPosition = new Vector3(-842f, 6500f, 6000f);
        [SerializeField] private Vector3 topViewEuler = new Vector3(90f, 180f, 0f);
        [SerializeField] private Vector3 sideViewPosition = new Vector3(-875f, 1788f, 10333f);
        [SerializeField] private Vector3 sideViewEuler = new Vector3(9f, 180f, 0f);
        [SerializeField] private float cockpitForwardOffset = 180f;
        [SerializeField] private float cockpitHeightOffset = 35f;

        [Header("Side Camera 3D Orbit, Pan & Zoom")]
        [SerializeField] private bool enableSideOrbitCam = true;
        [SerializeField] private float orbitDefaultDistance = 7500f;
        [SerializeField] private float minOrbitDistance = 1200f;
        [SerializeField] private float maxOrbitDistance = 18000f;
        [SerializeField] private float orbitSensitivity = 0.25f;
        [SerializeField] private float minOrbitPitch = 3f;
        [SerializeField] private float maxOrbitPitch = 75f;
        [SerializeField] private float orbitPanSensitivity = 6.0f;
        [SerializeField] private float orbitPanLimit = 5000f;
        [SerializeField] private float sideCamZoomOffset = 0f;
        [SerializeField] private float sideCamZoomSensitivity = 250f;
        [SerializeField] private float sideCamMinZoom = -4000f; // Zoom back
        [SerializeField] private float sideCamMaxZoom = 6000f;  // Zoom forward into corridor

        private Vector3 orbitBasePivot = new Vector3(-875f, 615f, 2925f);
        private Vector3 orbitPanOffset = Vector3.zero;
        private float orbitYaw = 180f;
        private float orbitPitch = 9f;
        private float orbitDistance = 7500f;
        private bool isOrbitDragging = false;
        private bool isPanDragging = false;
        private bool isOrbitPointerOverUI = false;
        private Vector3 lastOrbitMousePos = Vector3.zero;

        [Header("World Space Image Placard")]
        [SerializeField] private GameObject worldSpaceImageRoot;
        [SerializeField] private RectTransform slicerPlacardRect;
        [SerializeField] private TMPro.TextMeshProUGUI slicerPlacardText;
        [SerializeField] private UnityEngine.UI.Image slicerPlacardImage;

        private float currentCalculatedCeilingY = 492f; // Updated dynamically from tower height + 1,000 ft MOC

        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraftSlide09 != null)
            {
                return aircraftSlide09.transform.position + new Vector3(0f, cockpitHeightOffset, -cockpitForwardOffset);
            }
            return new Vector3(-842f, currentCalculatedCeilingY + aircraftClearanceAbovePrimary, 6000f);
        }

        public Vector3 GetActiveCockpitViewEuler() => new Vector3(2f, 180f, 0f);
        public Vector3 GetActiveSideViewPosition()
        {
            if (enableSideOrbitCam)
            {
                Quaternion rot = Quaternion.Euler(orbitPitch, orbitYaw, 0f);
                return (orbitBasePivot + orbitPanOffset) - (rot * Vector3.forward * orbitDistance);
            }
            Quaternion legacyRot = Quaternion.Euler(sideViewEuler);
            return sideViewPosition + (legacyRot * Vector3.forward * sideCamZoomOffset);
        }
        public Vector3 GetActiveSideViewEuler() => enableSideOrbitCam ? new Vector3(orbitPitch, orbitYaw, 0f) : sideViewEuler;
        public Vector3 GetActiveTopViewPosition() => topViewPosition;
        public Vector3 GetActiveTopViewEuler() => topViewEuler;
        public Vector3 GetActiveFrontViewPosition() => new Vector3(frontViewPosition.x, currentCalculatedCeilingY + 150f, frontViewPosition.z);
        public Vector3 GetActiveFrontViewEuler() => frontViewEuler;

        // Visual Diorama GameObjects
        [Header("3D Text Visibility")]
        [SerializeField] private bool show3DTexts = false;
        public bool Show3DTexts { get => show3DTexts; set => show3DTexts = value; }

        private GameObject slide09Root;
        private GameObject primaryPlaneObj;
        private GameObject leftSecondaryPlaneObj;
        private GameObject rightSecondaryPlaneObj;
        private GameObject slicerPlaneObj;
        private GameObject dopBoxObj;
        private GameObject mocBoxObj;
        private GameObject mocArrowRoot;
        private GameObject mocArrowShaft;
        private GameObject mocArrowTopHead;
        private GameObject mocArrowBottomHead;
        private GameObject billboardTextObj;
        private TextMesh billboardTextMesh;

        // Cached original transform of tower & baseline aircraft
        private Vector3 originalTowerPos;
        private Vector3 originalTowerScale;
        private bool hasCachedTowerTransform = false;
        private GameObject baselineAircraft;
        private List<GameObject> otherActiveAircraft = new List<GameObject>();

        // Public getters for UI
        public float ObstacleLateralPercent => obstacleLateralPercent;
        public float AlongTrackSlicerPercent => alongTrackSlicerPercent;
        public bool LockTowerToInitialPosition
        {
            get => lockTowerToInitialPosition;
            set
            {
                lockTowerToInitialPosition = value;
                UpdateDioramaTransforms();
            }
        }
        public bool IsPaused => isPaused;

        public bool IsInPrimaryArea => obstacleLateralPercent <= (primaryAreaRatio * 100f);

        public float RequiredMocPercent
        {
            get
            {
                float primThreshold = primaryAreaRatio * 100f; // 50%
                if (obstacleLateralPercent <= primThreshold) return 100f;
                float secWidth = 100f - primThreshold; // 50%
                float excess = obstacleLateralPercent - primThreshold;
                float fractionRemaining = Mathf.Clamp01(1f - (excess / secWidth));
                return fractionRemaining * 100f;
            }
        }

        public float RequiredMocFeet => Mathf.Round(RequiredMocPercent * 10f); // 100% = 1,000 ft

        private void Awake()
        {
            FindSceneReferences();
        }

        private void Start()
        {
            if (isSlide09Active)
            {
                ActivateSlide09();
            }
        }

        private void Update()
        {
            if (!isSlide09Active) return;

            // Side view 3D orbit, lateral pan & scroll/pinch zoom
            HandleSideOrbitPanAndZoom();

            // Continuous Aircraft Flight & Unified Runway 1 Landing
            if (!isPaused && aircraftSlide09 != null)
            {
                Vector3 td = ATPL_LandingKinematics.Runway1TouchdownPos;
                float rolloutEndZ = td.z - (1350f + Mathf.Max(0f, extraRolloutAfterNoseDown));
                currentAircraftZ -= flightSpeed * Time.deltaTime;
                if (currentAircraftZ < rolloutEndZ)
                {
                    currentAircraftZ = corridorStartZ;
                    hasInitializedFlightRotation = false;
                }

                float shelfY = currentCalculatedCeilingY + aircraftClearanceAbovePrimary;
                float distToTd = currentAircraftZ - td.z;
                float descentSpanZ = Mathf.Max(1f, corridorEndZ - td.z);
                float descentDeg = Mathf.Atan2(Mathf.Max(0.1f, shelfY - td.y), descentSpanZ) * Mathf.Rad2Deg;

                float planeX = runwayThresholdPos.x;
                float planeY = shelfY;
                float pitchX = 0f;

                if (currentAircraftZ <= corridorEndZ)
                {
                    float xBlend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((corridorEndZ - currentAircraftZ) / descentSpanZ));
                    planeX = Mathf.Lerp(runwayThresholdPos.x, td.x, xBlend);

                    if (distToTd <= ATPL_LandingKinematics.DefaultNoseUpTrimStartDistance)
                    {
                        float settleY = ATPL_LandingKinematics.GetRolloutSettleForScale(aircraftSlide09.transform.localScale.x);
                        ATPL_LandingKinematics.EvaluateUnifiedLanding(
                            distToTd, descentDeg, out float heightOffset, out float unityEulerPitchX, settleY);
                        planeY = td.y + heightOffset;
                        pitchX = unityEulerPitchX;
                    }
                    else
                    {
                        float tDesc = Mathf.Clamp01((corridorEndZ - currentAircraftZ) / descentSpanZ);
                        planeY = Mathf.Lerp(shelfY, td.y, tDesc);
                        float pitchBlend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((corridorEndZ - currentAircraftZ) / 700f));
                        pitchX = Mathf.Lerp(0f, -ATPL_LandingKinematics.DefaultNoseUpTrimDeg, pitchBlend);
                    }
                }

                aircraftSlide09.transform.position = new Vector3(planeX, planeY, currentAircraftZ);

                Quaternion targetFlightRot = Quaternion.Euler(pitchX, 180f, 0f);
                if (!hasInitializedFlightRotation)
                {
                    currentFlightRot = targetFlightRot;
                    hasInitializedFlightRotation = true;
                }
                else
                {
                    currentFlightRot = Quaternion.Slerp(currentFlightRot, targetFlightRot, Time.deltaTime * 5f);
                }
                aircraftSlide09.transform.rotation = currentFlightRot * Quaternion.Euler(aircraftEulerOffset);
            }

            // Billboard camera face
            if (billboardTextObj != null && Camera.main != null)
            {
                billboardTextObj.transform.rotation = Quaternion.LookRotation(billboardTextObj.transform.position - Camera.main.transform.position);
            }
        }

        public void ResetSideOrbitCamera()
        {
            orbitYaw = sideViewEuler.y;
            orbitPitch = Mathf.Clamp(sideViewEuler.x, minOrbitPitch, maxOrbitPitch);
            orbitDistance = Mathf.Clamp(orbitDefaultDistance, minOrbitDistance, maxOrbitDistance);
            orbitBasePivot = sideViewPosition + (Quaternion.Euler(sideViewEuler) * Vector3.forward * orbitDistance);
            orbitPanOffset = Vector3.zero;
            sideCamZoomOffset = 0f;
            isOrbitDragging = false;
            isPanDragging = false;
            isOrbitPointerOverUI = false;
        }

        private void HandleSideOrbitPanAndZoom()
        {
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null && camCtrl.CurrentView != ATPLCameraView.SideProfile)
            {
                isOrbitDragging = false;
                isPanDragging = false;
                isOrbitPointerOverUI = false;
                return;
            }

            bool pointerOverUI = camCtrl != null
                ? camCtrl.IsPointerOverUIOrSlider()
                : (UnityEngine.EventSystems.EventSystem.current != null &&
                   UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject());

            if (enableSideOrbitCam)
            {
                bool leftDown = Input.GetMouseButtonDown(0);
                bool rightOrMidDown = Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);

                if (leftDown || rightOrMidDown)
                {
                    if (pointerOverUI)
                    {
                        isOrbitPointerOverUI = true;
                        isOrbitDragging = false;
                        isPanDragging = false;
                    }
                    else
                    {
                        isOrbitPointerOverUI = false;
                        isOrbitDragging = leftDown;
                        isPanDragging = rightOrMidDown;
                        lastOrbitMousePos = Input.mousePosition;
                    }
                }
                else if (Input.GetMouseButton(0) && isOrbitDragging)
                {
                    if (isOrbitPointerOverUI || pointerOverUI)
                    {
                        isOrbitDragging = false;
                    }
                    else
                    {
                        Vector3 delta = Input.mousePosition - lastOrbitMousePos;
                        lastOrbitMousePos = Input.mousePosition;
                        orbitYaw += delta.x * orbitSensitivity;
                        orbitPitch = Mathf.Clamp(orbitPitch - delta.y * orbitSensitivity, minOrbitPitch, maxOrbitPitch);
                    }
                }
                else if ((Input.GetMouseButton(1) || Input.GetMouseButton(2)) && isPanDragging)
                {
                    if (isOrbitPointerOverUI || pointerOverUI)
                    {
                        isPanDragging = false;
                    }
                    else
                    {
                        Vector3 delta = Input.mousePosition - lastOrbitMousePos;
                        lastOrbitMousePos = Input.mousePosition;
                        Quaternion yawRot = Quaternion.Euler(0f, orbitYaw, 0f);
                        Vector3 camRight = yawRot * Vector3.right;
                        Vector3 camFwd = yawRot * Vector3.forward;
                        orbitPanOffset -= (camRight * delta.x + camFwd * delta.y) * orbitPanSensitivity;
                        orbitPanOffset.x = Mathf.Clamp(orbitPanOffset.x, -orbitPanLimit, orbitPanLimit);
                        orbitPanOffset.z = Mathf.Clamp(orbitPanOffset.z, -orbitPanLimit, orbitPanLimit);
                    }
                }

                if (Input.GetMouseButtonUp(0)) isOrbitDragging = false;
                if (Input.GetMouseButtonUp(1) || Input.GetMouseButtonUp(2)) isPanDragging = false;
                if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1) && !Input.GetMouseButton(2))
                {
                    isOrbitPointerOverUI = false;
                }
            }

            if (pointerOverUI) return;

            float scroll = Input.mouseScrollDelta.y;

            // Touch pinch zoom support for touchscreens
            if (Input.touchCount == 2)
            {
                Touch t0 = Input.GetTouch(0);
                Touch t1 = Input.GetTouch(1);
                Vector2 prev0 = t0.position - t0.deltaPosition;
                Vector2 prev1 = t1.position - t1.deltaPosition;
                float prevMag = (prev0 - prev1).magnitude;
                float curMag = (t0.position - t1.position).magnitude;
                scroll = (curMag - prevMag) * 0.05f;
            }

            if (Mathf.Abs(scroll) > 0.01f)
            {
                if (enableSideOrbitCam)
                {
                    orbitDistance = Mathf.Clamp(orbitDistance - scroll * sideCamZoomSensitivity, minOrbitDistance, maxOrbitDistance);
                }
                else
                {
                    sideCamZoomOffset = Mathf.Clamp(sideCamZoomOffset + scroll * sideCamZoomSensitivity, sideCamMinZoom, sideCamMaxZoom);
                }
            }
        }

        public void FindSceneReferences()
        {
            if (baselineAircraft == null)
            {
                baselineAircraft = GameObject.Find("Low Poly Filler Flight");
                if (baselineAircraft == null) baselineAircraft = GameObject.Find("Low Poly Filler Flight (5)");
                if (baselineAircraft == null) baselineAircraft = GameObject.Find("Low Poly Filler Flight_2");
            }

            if (towerObstacle == null)
            {
                var tObj = GameObject.Find("tower -2 (1)");
                if (tObj == null) tObj = GameObject.Find("tower -2");
                if (tObj == null)
                {
                    var all = Resources.FindObjectsOfTypeAll<GameObject>();
                    foreach (var go in all)
                    {
                        if (go.scene.isLoaded && (go.name == "tower -2 (1)" || go.name == "tower -2"))
                        {
                            tObj = go;
                            break;
                        }
                    }
                }
                if (tObj != null)
                {
                    towerObstacle = tObj.transform;
                    if (!hasCachedTowerTransform)
                    {
                        originalTowerPos = towerObstacle.position;
                        originalTowerScale = towerObstacle.localScale;
                        hasCachedTowerTransform = true;
                    }
                }
            }

            FindWorldSpaceImageReferences();
        }

        public void FindWorldSpaceImageReferences()
        {
            if (worldSpaceImageRoot == null)
            {
                worldSpaceImageRoot = GameObject.Find("Slide09_image") ??
                                      GameObject.Find("Slide09_Image") ??
                                      GameObject.Find("Slide09_world_space_image") ??
                                      GameObject.Find("Slide09_World_Space_Image");
                if (worldSpaceImageRoot == null)
                {
                    var all = Resources.FindObjectsOfTypeAll<GameObject>();
                    foreach (var go in all)
                    {
                        if (go.scene.isLoaded &&
                            (go.name.Equals("Slide09_image", System.StringComparison.OrdinalIgnoreCase) ||
                             go.name.Equals("Slide09_world_space_image", System.StringComparison.OrdinalIgnoreCase)))
                        {
                            worldSpaceImageRoot = go;
                            break;
                        }
                    }
                }
            }

            if (worldSpaceImageRoot != null)
            {
                if (slicerPlacardRect == null)
                {
                    var img = worldSpaceImageRoot.GetComponentInChildren<UnityEngine.UI.Image>(true);
                    if (img != null)
                    {
                        slicerPlacardImage = img;
                        slicerPlacardRect = img.GetComponent<RectTransform>();
                    }
                }

                if (slicerPlacardText == null)
                {
                    slicerPlacardText = worldSpaceImageRoot.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                }
            }
        }

        #region Activation & Lifecycle

        public void ActivateSlide09()
        {
            isSlide09Active = true;
            isPaused = false;
            aircraftScaleMultiplier = 1000f;
            currentAircraftZ = corridorStartZ;
            hasInitializedFlightRotation = false;

            FindSceneReferences();
            EnsureDedicatedAircraft();
            IsolateOtherSlideAircraft();

            EnsureSlide09Diorama();
            if (!show3DTexts)
            {
                Remove3DTexts();
            }
            UpdateDioramaTransforms();

            // Setup Camera View to Side Perspective (Vector3(-875, 1788, 10333)) with 3D Orbit
            ResetSideOrbitCamera();
            var cam = FindFirstObjectByType<ATPL_CameraController>();
            if (cam != null)
            {
                cam.SetCameraView(ATPLCameraView.SideProfile, immediate: true);
                cam.transform.position = GetActiveSideViewPosition();
                cam.transform.rotation = Quaternion.Euler(GetActiveSideViewEuler());
            }

            // Update UI
            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdateSlide09UI(this);
            }
        }

        public void DeactivateSlide09()
        {
            isSlide09Active = false;

            if (slide09Root != null)
            {
                slide09Root.SetActive(false);
            }

            if (aircraftSlide09 != null)
            {
                aircraftSlide09.SetActive(false);
            }

            if (worldSpaceImageRoot != null)
            {
                worldSpaceImageRoot.SetActive(false);
            }

            // Restore baseline aircraft & any other slide aircraft
            if (baselineAircraft != null)
            {
                baselineAircraft.SetActive(true);
            }
            foreach (var go in otherActiveAircraft)
            {
                if (go != null) go.SetActive(true);
            }
            otherActiveAircraft.Clear();

            // Restore tower transform non-destructively
            if (towerObstacle != null && hasCachedTowerTransform)
            {
                towerObstacle.position = originalTowerPos;
                towerObstacle.localScale = originalTowerScale;
            }
        }

        #endregion

        #region User Interactions & Slider Controls

        public void SetObstacleLateralPercent(float pct)
        {
            obstacleLateralPercent = Mathf.Clamp(pct, 0f, 100f);
            UpdateDioramaTransforms();

            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdateSlide09UI(this);
            }
        }

        public void SetAlongTrackSlicerPercent(float pct)
        {
            alongTrackSlicerPercent = Mathf.Clamp(pct, 10f, 95f);
            UpdateDioramaTransforms();

            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdateSlide09UI(this);
            }
        }

        public void ToggleLockTowerPosition()
        {
            LockTowerToInitialPosition = !lockTowerToInitialPosition;
            var ui = FindFirstObjectByType<ATPL_UIManager>();
            if (ui != null)
            {
                ui.UpdateSlide09UI(this);
            }
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        #endregion

        #region Diorama Construction & Procedural Geometry

        private Material CreateBoxMaterial(Color color)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            Material mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0);
            if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            return mat;
        }

        private void EnsureSlide09Diorama()
        {
            if (slide09Root == null)
            {
                slide09Root = new GameObject("Slide09_DioramaRoot");
                slide09Root.transform.position = Vector3.zero;
            }
            slide09Root.SetActive(true);

            // 1. Central Green Primary Area Plane (#10B981)
            if (primaryPlaneObj == null)
            {
                primaryPlaneObj = CreateCorridorMesh("Slide09_Primary_Plane", new Color(0.06f, 0.73f, 0.51f, 0.40f));
                primaryPlaneObj.transform.SetParent(slide09Root.transform, false);
            }

            // 2. Left Yellow Secondary Area Plane (#F59E0B)
            if (leftSecondaryPlaneObj == null)
            {
                leftSecondaryPlaneObj = CreateCorridorMesh("Slide09_Left_Secondary_Plane", new Color(0.96f, 0.62f, 0.04f, 0.38f));
                leftSecondaryPlaneObj.transform.SetParent(slide09Root.transform, false);
            }

            // 3. Right Yellow Secondary Area Plane (#F59E0B)
            if (rightSecondaryPlaneObj == null)
            {
                rightSecondaryPlaneObj = CreateCorridorMesh("Slide09_Right_Secondary_Plane", new Color(0.96f, 0.62f, 0.04f, 0.38f));
                rightSecondaryPlaneObj.transform.SetParent(slide09Root.transform, false);
            }

            // 4. Slicer Laser Cutting Plane removed per Step 9 feedback
            if (slicerPlaneObj != null)
            {
                Destroy(slicerPlaneObj);
                slicerPlaneObj = null;
            }

            // 5. Red Obstacle Box encasing the tower
            if (dopBoxObj == null)
            {
                dopBoxObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dopBoxObj.name = "Slide09_DOP_Box_Red";
                dopBoxObj.transform.SetParent(slide09Root.transform, false);
                var col = dopBoxObj.GetComponent<Collider>();
                if (col != null) Destroy(col);
                var rend = dopBoxObj.GetComponent<Renderer>();
                rend.material = CreateBoxMaterial(new Color(1.0f, 0.15f, 0.15f, 0.50f));
            }

            // 6. Sky-Blue MOC Box stacked atop the red box
            if (mocBoxObj == null)
            {
                mocBoxObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mocBoxObj.name = "Slide09_MOC_Box_Blue";
                mocBoxObj.transform.SetParent(slide09Root.transform, false);
                var col = mocBoxObj.GetComponent<Collider>();
                if (col != null) Destroy(col);
                var rend = mocBoxObj.GetComponent<Renderer>();
                rend.material = CreateBoxMaterial(new Color(0.15f, 0.65f, 1.0f, 0.55f));
            }

            // 6b. Vertical Dimension Indicator Arrows on the Sky-Blue MOC Box
            if (mocArrowRoot == null)
            {
                mocArrowRoot = new GameObject("Slide09_MOC_Arrows");
                mocArrowRoot.transform.SetParent(slide09Root.transform, false);
                Material arrowMat = CreateBoxMaterial(new Color(1.0f, 1.0f, 1.0f, 0.95f));

                mocArrowShaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mocArrowShaft.name = "Shaft";
                mocArrowShaft.transform.SetParent(mocArrowRoot.transform, false);
                if (mocArrowShaft.TryGetComponent<Collider>(out var c1)) Destroy(c1);
                mocArrowShaft.GetComponent<Renderer>().material = arrowMat;

                mocArrowTopHead = CreateArrowCone("TopArrowHead", mocArrowRoot.transform, arrowMat, pointingUp: true);
                mocArrowBottomHead = CreateArrowCone("BottomArrowHead", mocArrowRoot.transform, arrowMat, pointingUp: false);
            }

            // 7. Billboard 3D Readout Text (Disabled if show3DTexts is false)
            if (show3DTexts && billboardTextObj == null)
            {
                billboardTextObj = new GameObject("Slide09_Billboard_Text");
                billboardTextObj.transform.SetParent(slide09Root.transform, false);
                billboardTextMesh = billboardTextObj.AddComponent<TextMesh>();
                billboardTextMesh.fontSize = 32;
                billboardTextMesh.characterSize = 6.0f;
                billboardTextMesh.anchor = TextAnchor.MiddleCenter;
                billboardTextMesh.alignment = TextAlignment.Center;
                billboardTextMesh.color = Color.white;
            }
        }

        public void Remove3DTexts()
        {
            if (billboardTextObj != null)
            {
                Destroy(billboardTextObj);
                billboardTextObj = null;
                billboardTextMesh = null;
            }

            if (slide09Root != null)
            {
                var textMeshes = slide09Root.GetComponentsInChildren<TextMesh>(true);
                foreach (var tm in textMeshes)
                {
                    if (tm != null && tm.gameObject != null)
                    {
                        Destroy(tm.gameObject);
                    }
                }
            }
        }

        private GameObject CreateArrowCone(string name, Transform parent, Material mat, bool pointingUp)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.material = mat;

            Mesh m = new Mesh();
            m.name = name + "_Mesh";
            float dir = pointingUp ? 1f : 0f;
            float baseY = pointingUp ? 0f : 1f;
            // 4-sided pyramid arrowhead from baseY to dir
            Vector3 tip = new Vector3(0f, dir, 0f);
            Vector3 b0 = new Vector3(-0.5f, baseY, -0.5f);
            Vector3 b1 = new Vector3(0.5f, baseY, -0.5f);
            Vector3 b2 = new Vector3(0.5f, baseY, 0.5f);
            Vector3 b3 = new Vector3(-0.5f, baseY, 0.5f);

            m.vertices = new Vector3[]
            {
                b0, b1, tip,
                b1, b2, tip,
                b2, b3, tip,
                b3, b0, tip,
                b0, b3, b2, b1
            };
            if (pointingUp)
            {
                m.triangles = new int[]
                {
                    0, 2, 1,  3, 5, 4,  6, 8, 7,  9, 11, 10,
                    12, 13, 14,  12, 14, 15
                };
            }
            else
            {
                m.triangles = new int[]
                {
                    0, 1, 2,  3, 4, 5,  6, 7, 8,  9, 10, 11,
                    12, 14, 13,  12, 15, 14
                };
            }
            m.RecalculateNormals();
            mf.sharedMesh = m;
            return go;
        }

        private GameObject CreateCorridorMesh(string name, Color color)
        {
            GameObject obj = new GameObject(name);
            MeshFilter mf = obj.AddComponent<MeshFilter>();
            MeshRenderer mr = obj.AddComponent<MeshRenderer>();
            mr.material = CreateBoxMaterial(color);
            return obj;
        }

        public void UpdateDioramaTransforms()
        {
            EnsureSlide09Diorama();

            float centerX = runwayThresholdPos.x;
            float zStart = corridorStartZ;
            float zEnd = corridorEndZ;
            float primHalf = corridorHalfWidth * primaryAreaRatio; // 600m
            float totalHalf = corridorHalfWidth;                   // 1200m
            float yGround = groundBaseY;

            // 1. Slicer & Tower Positioning
            float slicerZ = Mathf.Lerp(zStart, zEnd, alongTrackSlicerPercent / 100f);
            float towerTargetZ = lockTowerToInitialPosition ? towerBasePos.z : slicerZ;
            float towerTargetX = lockTowerXToInitialPosition ? towerBasePos.x : centerX + (corridorHalfWidth * (obstacleLateralPercent / 100f));

            if (towerObstacle != null)
            {
                towerObstacle.position = new Vector3(towerTargetX, towerBasePos.y, towerTargetZ);
            }

            // Measure tower height
            float towerHeight = 75f;
            if (towerObstacle != null)
            {
                Renderer[] rends = towerObstacle.GetComponentsInChildren<Renderer>();
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    towerHeight = b.size.y;
                }
            }

            // Tower peak elevation in world space
            float redBoxTopY = groundBaseY + towerHeight;

            // 2. PRIMARY GREEN PLANE: Exactly 1,000 ft (fullMocMeters = 300m) ABOVE the top of the tower!
            float yMocCeiling = redBoxTopY + fullMocMeters;
            float ySecondaryOuterEdge = redBoxTopY; // Outer edge tapers down to tower height (0 ft MOC above obstacle)
            currentCalculatedCeilingY = yMocCeiling;

            // Rebuild the 3 Surface Meshes
            // 1. Primary Plane: Flat ceiling across central 50% at 1,000 ft above the tower
            BuildQuadMesh(primaryPlaneObj,
                new Vector3(centerX - primHalf, yMocCeiling, zStart),
                new Vector3(centerX + primHalf, yMocCeiling, zStart),
                new Vector3(centerX + primHalf, yMocCeiling, zEnd),
                new Vector3(centerX - primHalf, yMocCeiling, zEnd)
            );

            // 2. Right Secondary Plane: Sloping from Primary edge (1,000 ft above tower) down to tower peak at outer edge (0 ft MOC)
            BuildQuadMesh(rightSecondaryPlaneObj,
                new Vector3(centerX + primHalf, yMocCeiling, zStart),
                new Vector3(centerX + totalHalf, ySecondaryOuterEdge, zStart),
                new Vector3(centerX + totalHalf, ySecondaryOuterEdge, zEnd),
                new Vector3(centerX + primHalf, yMocCeiling, zEnd)
            );

            // 3. Left Secondary Plane: Sloping from Primary edge down to tower peak at outer edge
            BuildQuadMesh(leftSecondaryPlaneObj,
                new Vector3(centerX - totalHalf, ySecondaryOuterEdge, zStart),
                new Vector3(centerX - primHalf, yMocCeiling, zStart),
                new Vector3(centerX - primHalf, yMocCeiling, zEnd),
                new Vector3(centerX - totalHalf, ySecondaryOuterEdge, zEnd)
            );

            // 4. Slicer Laser Plane removed per Step 9 feedback
            if (slicerPlaneObj != null)
            {
                slicerPlaneObj.SetActive(false);
            }

            // 5. Red Box around tower (Fixed width and depth, snug encasing)
            if (dopBoxObj != null)
            {
                dopBoxObj.transform.position = new Vector3(towerTargetX, groundBaseY + (towerHeight * 0.5f), towerTargetZ);
                dopBoxObj.transform.localScale = new Vector3(fixedBoxWidth, towerHeight, fixedBoxDepth);
            }

            // 6. Sky-Blue MOC Box stacked on top of the red box:
            // In Primary Area: 100% height (touches green plane)
            // In Secondary Area: tapers down to 0% (touches sloping yellow plane)
            float currentReqMocMeters = fullMocMeters * (RequiredMocPercent / 100f);

            if (mocBoxObj != null)
            {
                float safeMocMeters = Mathf.Max(2f, currentReqMocMeters);
                mocBoxObj.transform.position = new Vector3(towerTargetX, redBoxTopY + (safeMocMeters * 0.5f), towerTargetZ);
                mocBoxObj.transform.localScale = new Vector3(fixedBoxWidth, safeMocMeters, fixedBoxDepth);
                mocBoxObj.SetActive(currentReqMocMeters > 1f);
            }

            // 6b. Update Vertical Dimension Indicator Arrows along the Sky-Blue MOC Box
            if (mocArrowRoot != null)
            {
                bool showArrows = currentReqMocMeters > 25f;
                mocArrowRoot.SetActive(showArrows);
                if (showArrows)
                {
                    float arrowX = towerTargetX + (fixedBoxWidth * 0.62f);
                    float arrowZ = towerTargetZ + (fixedBoxDepth * 0.58f);
                    float headHeight = Mathf.Min(42f, currentReqMocMeters * 0.28f);
                    float headWidth = 34f;
                    float shaftHeight = Mathf.Max(4f, currentReqMocMeters - headHeight * 1.4f);
                    float centerY = redBoxTopY + (currentReqMocMeters * 0.5f);

                    if (mocArrowShaft != null)
                    {
                        mocArrowShaft.transform.position = new Vector3(arrowX, centerY, arrowZ);
                        mocArrowShaft.transform.localScale = new Vector3(10f, shaftHeight, 10f);
                    }
                    if (mocArrowTopHead != null)
                    {
                        mocArrowTopHead.transform.position = new Vector3(arrowX, redBoxTopY + currentReqMocMeters - headHeight, arrowZ);
                        mocArrowTopHead.transform.localScale = new Vector3(headWidth, headHeight, headWidth);
                    }
                    if (mocArrowBottomHead != null)
                    {
                        mocArrowBottomHead.transform.position = new Vector3(arrowX, redBoxTopY + headHeight, arrowZ);
                        mocArrowBottomHead.transform.localScale = new Vector3(headWidth, headHeight, headWidth);
                    }
                }
            }

            // 7. Billboard 3D Text
            if (billboardTextObj != null && billboardTextMesh != null)
            {
                float textY = redBoxTopY + currentReqMocMeters + 35f;
                billboardTextObj.transform.position = new Vector3(towerTargetX, textY, towerTargetZ);

                string zoneName = IsInPrimaryArea ? "<color=#10B981>PRIMARY AREA (CENTRAL 50%)</color>" : "<color=#F59E0B>SECONDARY AREA (OUTER 25%)</color>";
                billboardTextMesh.text = $"{zoneName}\nLATERAL OFFSET: {obstacleLateralPercent:F0}% ({Mathf.Round(obstacleLateralPercent * 0.04f * 10f) / 10f:F1} NM)\nREQUIRED MOC: {RequiredMocPercent:F0}% ({RequiredMocFeet:F0} FT)";
            }

            // 8. World Space Placard Image (Moves and updates text dynamically as sliders move)
            UpdateWorldSpacePlacard(towerTargetX, slicerZ, yMocCeiling);
        }

        private void UpdateWorldSpacePlacard(float targetX, float targetZ, float ceilingY)
        {
            if (worldSpaceImageRoot == null)
            {
                FindWorldSpaceImageReferences();
            }

            if (worldSpaceImageRoot != null)
            {
                worldSpaceImageRoot.SetActive(isSlide09Active);
            }

            if (slicerPlacardRect != null && isSlide09Active)
            {
                Canvas parentCanvas = slicerPlacardRect.GetComponentInParent<Canvas>();
                bool isScreenSpace = parentCanvas != null && parentCanvas.renderMode != RenderMode.WorldSpace;

                if (!isScreenSpace)
                {
                    // Elevation placed cleanly above the MOC ceiling plane facing the side camera
                    float placardY = ceilingY + 120f;
                    slicerPlacardRect.position = new Vector3(targetX, placardY, targetZ);
                    slicerPlacardRect.rotation = Quaternion.Euler(0f, 180f, 0f);
                }

                if (slicerPlacardText != null)
                {
                    bool inPrimary = IsInPrimaryArea;
                    float reqMocPct = RequiredMocPercent;
                    string zoneStr = inPrimary ? "PRIMARY AREA (100% MOC)" : $"SECONDARY AREA ({reqMocPct:F0}% MOC)";
                    slicerPlacardText.text = $"Offset {obstacleLateralPercent:F0}% -> {zoneStr}";
                    slicerPlacardText.color = inPrimary ? new Color(0.1f, 0.95f, 0.4f, 1f) : new Color(0.96f, 0.62f, 0.15f, 1f);
                }
            }
        }

        private void BuildQuadMesh(GameObject targetObj, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            if (targetObj == null) return;
            MeshFilter mf = targetObj.GetComponent<MeshFilter>();
            if (mf == null) return;

            Mesh mesh = mf.sharedMesh;
            if (mesh == null)
            {
                mesh = new Mesh();
                mesh.name = targetObj.name + "_Mesh";
                mf.sharedMesh = mesh;
            }
            mesh.Clear();

            // Double sided vertices for two-sided rendering
            Vector3[] vertices = new Vector3[]
            {
                p0, p1, p2, p3, // Front
                p0, p3, p2, p1  // Back
            };

            int[] triangles = new int[]
            {
                0, 1, 2, 0, 2, 3, // Front
                4, 5, 6, 4, 6, 7  // Back
            };

            Vector2[] uvs = new Vector2[]
            {
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1),
                new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0)
            };

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uvs;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        #endregion

        #region Dedicated Aircraft Setup & Isolation

        private void EnsureDedicatedAircraft()
        {
            if (aircraftSlide09 != null)
            {
                aircraftSlide09.SetActive(true);
                aircraftSlide09.transform.localScale = Vector3.one * aircraftScaleMultiplier;
                return;
            }

            var existing = GameObject.Find("Low Poly Filler Flight_for_slide_09");
            if (existing != null)
            {
                aircraftSlide09 = existing;
                aircraftSlide09.SetActive(true);
                aircraftSlide09.transform.localScale = Vector3.one * aircraftScaleMultiplier;
                return;
            }

            GameObject template = null;
            var candidates = new string[]
            {
                "Low Poly Filler Flight_for_slide_13",
                "Low Poly Filler Flight_for_slide_12",
                "Low Poly Filler Flight_for_slide_11",
                "Low Poly Filler Flight_for_slide_08",
                "Low Poly Filler Flight",
                "Low Poly Filler Flight (5)"
            };

            foreach (var c in candidates)
            {
                template = GameObject.Find(c);
                if (template != null) break;
            }

            if (template == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (var go in all)
                {
                    if (go.scene.isLoaded && go.name.Contains("Low Poly Filler Flight"))
                    {
                        template = go;
                        break;
                    }
                }
            }

            if (template != null)
            {
                aircraftSlide09 = Instantiate(template);
                aircraftSlide09.name = "Low Poly Filler Flight_for_slide_09";
                aircraftSlide09.transform.localScale = Vector3.one * aircraftScaleMultiplier;
                aircraftSlide09.SetActive(true);
            }
            else
            {
                Debug.LogError("[Slide 09] Could not find template to instantiate aircraft!");
            }
        }

        private void IsolateOtherSlideAircraft()
        {
            otherActiveAircraft.Clear();

            string[] candidateNames = new string[]
            {
                "Low Poly Filler Flight",
                "Low Poly Filler Flight (5)",
                "Low Poly Filler Flight_2",
                "Low Poly Filler Flight_for_slide_16",
                "Low Poly Filler Flight_for_slide_15",
                "Low Poly Filler Flight_for_slide_14",
                "Low Poly Filler Flight_for_slide_13",
                "Low Poly Filler Flight_for_slide_12",
                "Low Poly Filler Flight_for_slide_11",
                "Low Poly Filler Flight_for_slide_08",
                "Low Poly Filler Flight_for_slide_07",
                "Low Poly Filler Flight_for_slide_06",
                "Low Poly Filler Flight_for_slide_05",
                "Low Poly Filler Flight_for_slide_04",
                "Low Poly Filler Flight_ for_slide_03",
                "A320_General",
                "F-15Eagle"
            };

            foreach (var n in candidateNames)
            {
                var go = GameObject.Find(n);
                if (go != null && go != aircraftSlide09)
                {
                    if (go.activeSelf) otherActiveAircraft.Add(go);
                    go.SetActive(false);
                }
            }

            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var go in all)
            {
                if (go.scene.isLoaded && go != aircraftSlide09)
                {
                    if (go.name.StartsWith("Low Poly Filler Flight") || go.name == "A320_General" || go.name == "F-15Eagle")
                    {
                        if (go.activeSelf && !otherActiveAircraft.Contains(go)) otherActiveAircraft.Add(go);
                        go.SetActive(false);
                    }
                }
            }
        }

        #endregion
    }
}
