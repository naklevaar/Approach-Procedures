using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    public enum Slide13Facility
    {
        ILS,
        LOC,
        VOR_DME,
        VOR,
        NDB_DME,
        NDB
    }

    /// <summary>
    /// Slide 13: System Minima & Minima Calculations (Oxford ATPL Figures 8.12 - 8.16 & HTML Game Spec).
    /// Features:
    /// 1. Interactive 3D Datum Stacker over 'tower -2 (1)':
    ///    - Maximum tower scale z = 700 corresponds to the 400 ft Dominant Obstacle Height.
    ///    - Model deformation: tower localScale.z shrinks and increases with the slider (localScale.x and localScale.y stay fixed at 700).
    ///    - Red Box encases the tower: width and depth are fixed, ONLY the height increases/decreases with the slider.
    ///    - Sky-Blue MOC Box (160' ILS / 246' NPA) stacked directly on top of the red box.
    ///    - Green Holographic Governed Minima Plane (DA/MDA) across the approach.
    ///    - Yellow and extraneous planes completely hidden.
    /// 2. Aircraft Flight Simulation & Smooth Landing Line (Matching HTML Spec):
    ///    - Glowing Cyan approach line (LineRenderer like Slide 01).
    ///    - Follows HTML profile: approach descent -> level clearance shelf over tower -> smooth continuous descent to land after passing tower!
    ///    - Line and aircraft altitude dynamically shift vertically with the obstacle slider in real-time.
    ///    - Groundspeed slider (90-200 kt) controls forward speed and ROD (GS * 5.2 ft/min).
    /// </summary>
    public class Slide13_MinimaDatumStackerController : MonoBehaviour
    {
        [Header("Active State")]
        [SerializeField] private bool isSlide13Active = false;
        public bool IsSlide13Active => isSlide13Active;

        [Header("Facility & System Minima (ICAO Table 8.12)")]
        [SerializeField] private Slide13Facility activeFacility = Slide13Facility.VOR_DME;
        [SerializeField] private float obstacleHeightFt = 180f;
        [SerializeField] private float groundSpeedKnots = 140f;
        [SerializeField] private bool isThresholdDepressed = false;
        [SerializeField] private float aerodromeElevationFt = 450f;
        [SerializeField] private float thresholdElevationFt = 447f;

        [Header("Scene Object Links")]
        [SerializeField] private Transform towerObstacle;
        [SerializeField] private Vector3 baseTowerScale = new Vector3(700f, 700f, 700f);
        [SerializeField] private Vector3 towerBasePos = new Vector3(-333f, 122f, 6243f);
        [SerializeField] private Vector3 runwayThresholdPos = new Vector3(-842f, 135f, 316f);
        [SerializeField] private float groundBaseY = 122f;

        [Header("Tower Dimensions (Scale z = 700 represents 400 ft)")]
        [SerializeField] private float maxTowerMeshHeight = 85f; // height at localScale.z = 700
        [SerializeField] private float fixedBoxWidth = 160f;     // fixed box width
        [SerializeField] private float fixedBoxDepth = 160f;     // fixed box depth

        [Header("Aircraft & Flight Simulation")]
        [SerializeField] private GameObject aircraftSlide13;
        [SerializeField] private float aircraftScaleMultiplier = 2000f;
        [Tooltip("Vertical height offset from runway threshold Y so scale 2000 landing gear rests cleanly on the tarmac")]
        [SerializeField] private float landingGearYOffset = 26f;
        [Tooltip("Vertical clearance of the aircraft approach flight path above the green Governed Minima Plane")]
        [SerializeField] private float aircraftClearanceAboveMinimaPlane = 80f;
        [SerializeField] private float flightProgressDistance = 8500f; // meters from threshold
        [SerializeField] private float startApproachDistance = 8500f;
        [Tooltip("Extra rollout distance (units) after nosewheel lowers to 0 deg")]
        [SerializeField] private float extraRolloutAfterNoseDown = 250f;
        [SerializeField] private float flightSpeedMultiplier = 2.0f;
        [SerializeField] private bool isPaused = false;

        [Header("Camera Views (Slide 13 Proportional Framing)")]
        [SerializeField] private Vector3 sideViewPosition = new Vector3(-829f, 1222f, 9114f);
        [SerializeField] private Vector3 sideViewEuler = new Vector3(7f, 180f, 0f);
        [SerializeField] private Vector3 topViewPosition = new Vector3(-500f, 5500f, 4500f);
        [SerializeField] private Vector3 topViewEuler = new Vector3(90f, 180f, 0f);
        [SerializeField] private float cockpitForwardOffset = 220f;
        [SerializeField] private float cockpitHeightOffset = 40f;
        [SerializeField] private float cockpitPitchOffset = 2f;

        [Header("Side Camera Zoom (Mouse Scroll / Touch Pinch)")]
        [SerializeField] private float sideCamZoomOffset = 0f;
        [SerializeField] private float sideCamZoomSensitivity = 120f;
        [SerializeField] private float sideCamMinZoom = -4000f; // Zoom back
        [SerializeField] private float sideCamMaxZoom = 6000f;  // Zoom forward into approach

        [Header("World Space Placard Image")]
        [SerializeField] private GameObject worldSpaceImageRoot;
        [SerializeField] private RectTransform placardRect;
        [SerializeField] private TMPro.TextMeshProUGUI placardText;
        [SerializeField] private UnityEngine.UI.Image placardImage;
        [SerializeField] private Sprite greenBoxSprite;
        [SerializeField] private Sprite yellowBoxSprite;
        [SerializeField] private float placardYOffset = 0f;
        private float placardInitialX = -693f;
        private float placardInitialZ = 7207f;
        private bool hasCachedPlacardInitialPos = false;

        // Visual diorama objects
        [Header("3D Text Visibility")]
        [SerializeField] private bool show3DTexts = false;
        public bool Show3DTexts { get => show3DTexts; set => show3DTexts = value; }

        private GameObject slide13Root;
        private GameObject dopBoxObj;
        private GameObject mocBoxObj;
        private GameObject governedMinimaPlaneObj;
        private GameObject billboardTextObj;
        private TextMesh billboardTextMesh;
        private LineRenderer flightPathLine;

        private GameObject slide01And02Aircraft;
        private Coroutine flightRoutine;
        private Quaternion currentFlightRot = Quaternion.identity;
        [Header("Slide 12 Side Cam 3D Orbit")]
        [SerializeField] private float orbitYaw = -65f;
        [SerializeField] private float orbitPitch = 14f;
        [SerializeField] private float orbitDistance = 850f;
        [SerializeField] private float orbitSensitivity = 0.28f;
        [SerializeField] private float minOrbitDistance = 250f;
        [SerializeField] private float maxOrbitDistance = 4000f;
        private bool isOrbitDragging = false;
        private Vector3 lastOrbitMousePos;

        private Vector3[] cachedSplinePoints = new Vector3[241];
        private ATPL_CameraController cachedCameraController;
        private Camera cachedMainCamera;
        private Renderer[] cachedAircraftRenderers;
        private GameObject cachedRenderersOwner;
        private bool hasInitializedFlightRotation = false;

        // Public getters for telemetry & UI
        public Slide13Facility ActiveFacility => activeFacility;
        public float ObstacleHeightFt => obstacleHeightFt;
        public float GroundSpeedKnots => groundSpeedKnots;
        public bool IsThresholdDepressed => isThresholdDepressed;
        public bool IsPaused => isPaused;

        public int SystemMinimumFt
        {
            get
            {
                switch (activeFacility)
                {
                    case Slide13Facility.ILS: return 200;
                    case Slide13Facility.LOC: return 250;
                    case Slide13Facility.VOR_DME: return 250;
                    case Slide13Facility.VOR: return 300;
                    case Slide13Facility.NDB_DME: return 300;
                    case Slide13Facility.NDB: return 350;
                    default: return 250;
                }
            }
        }

        public bool IsPrecision => activeFacility == Slide13Facility.ILS;

        public float MocFt => IsPrecision ? 160f : 246f; // 246 ft = 75 m for NPA with FAF

        public float OchFt => obstacleHeightFt + MocFt;

        public float RawMdhFt => Mathf.Max(OchFt, SystemMinimumFt);

        public float GovernedDhOrMdhFt => IsPrecision ? RawMdhFt : Mathf.Ceil(RawMdhFt / 10f) * 10f;

        public float ReferenceDatumFt => (IsPrecision || isThresholdDepressed) ? thresholdElevationFt : aerodromeElevationFt;

        public float FinalDaOrMdaFt => ReferenceDatumFt + GovernedDhOrMdhFt;

        public float RateOfDescentFtMin => Mathf.Round(groundSpeedKnots * 5.2f);

        private void Awake()
        {
            FindSceneReferences();
        }

        public void FindSceneReferences()
        {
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
                    baseTowerScale = new Vector3(700f, 700f, 700f);
                    towerBasePos = towerObstacle.position;
                    groundBaseY = towerBasePos.y;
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

        public void ActivateSlide13()
        {
            isSlide13Active = true;
            isPaused = false;
            runwayThresholdPos = ATPL_LandingKinematics.Runway1TouchdownPos;
            flightProgressDistance = startApproachDistance;

            FindSceneReferences();
            FindWorldSpaceImageReferences();
            if (worldSpaceImageRoot != null)
            {
                worldSpaceImageRoot.SetActive(true);
            }

            // Hide baseline slide 01/02 aircraft to prevent duplicate visuals
            if (slide01And02Aircraft != null)
            {
                slide01And02Aircraft.SetActive(false);
            }

            IsolateOtherSlideAircraft();
            HideYellowAndExtraneousPlanes();
            EnsureDedicatedAircraft();
            EnsureSlide13Diorama();
            if (!show3DTexts)
            {
                Remove3DTexts();
            }

            hasInitializedFlightRotation = false;
            UpdateDatumStackerVisuals();
            PositionAircraft(flightProgressDistance);

            // Bind camera controller to slide 13 views
            if (cachedCameraController == null) cachedCameraController = FindFirstObjectByType<ATPL_CameraController>();
            if (cachedMainCamera == null) cachedMainCamera = Camera.main;
            if (cachedCameraController != null)
            {
                cachedCameraController.SetAircraftTarget(aircraftSlide13 != null ? aircraftSlide13.transform : null);
                cachedCameraController.SetCameraView(ATPLCameraView.SideProfile, immediate: true);
            }

            if (flightRoutine != null) StopCoroutine(flightRoutine);
            flightRoutine = StartCoroutine(ApproachDescentRoutine());
        }

        public void DeactivateSlide13()
        {
            isSlide13Active = false;
            if (flightRoutine != null)
            {
                StopCoroutine(flightRoutine);
                flightRoutine = null;
            }

            if (slide13Root != null)
            {
                slide13Root.SetActive(false);
            }

            if (worldSpaceImageRoot != null)
            {
                worldSpaceImageRoot.SetActive(false);
            }

            if (aircraftSlide13 != null)
            {
                aircraftSlide13.SetActive(false);
            }

            // Restore tower base scale & position
            if (towerObstacle != null)
            {
                towerObstacle.localScale = baseTowerScale;
                towerObstacle.position = towerBasePos;
            }

            // Restore baseline aircraft
            if (slide01And02Aircraft != null)
            {
                slide01And02Aircraft.SetActive(true);
            }
        }

        private void HideYellowAndExtraneousPlanes()
        {
            string[] toHide = new string[]
            {
                "Highlight DA/DH plane",
                "Highlight NPA/MDH plane",
                "DA_DH_Gate_200ft",
                "MDA_Plane_Label",
                "Slide02_Visuals_Root"
            };

            foreach (var n in toHide)
            {
                var go = GameObject.Find(n);
                if (go != null) go.SetActive(false);
            }

            var all = Resources.FindObjectsOfTypeAll<GameObject>();
            foreach (var go in all)
            {
                if (go.scene.isLoaded)
                {
                    if (go.name == "Highlight DA/DH plane" || go.name == "Highlight NPA/MDH plane" || go.name.Contains("DA/DH plane"))
                    {
                        go.SetActive(false);
                    }
                }
            }
        }

        public void SelectFacility(Slide13Facility facility)
        {
            activeFacility = facility;
            UpdateDatumStackerVisuals();
            PositionAircraft(flightProgressDistance);
        }

        public void SetObstacleHeight(float heightFt)
        {
            obstacleHeightFt = Mathf.Clamp(heightFt, 50f, 400f);
            UpdateDatumStackerVisuals();
            // Immediate real-time aircraft altitude and path update as slider moves
            PositionAircraft(flightProgressDistance);
        }

        public void SetGroundSpeed(float speedKt)
        {
            groundSpeedKnots = Mathf.Clamp(speedKt, 90f, 220f);
            if (billboardTextMesh != null)
            {
                UpdateDatumStackerVisuals();
            }
        }

        public void SetThresholdDepressed(bool depressed)
        {
            isThresholdDepressed = depressed;
            thresholdElevationFt = depressed ? (aerodromeElevationFt - 12f) : (aerodromeElevationFt - 3f);
            UpdateDatumStackerVisuals();
            PositionAircraft(flightProgressDistance);
        }

        public void ToggleThresholdDepressed()
        {
            SetThresholdDepressed(!isThresholdDepressed);
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
        }

        private void EnsureDedicatedAircraft()
        {
            if (aircraftSlide13 != null)
            {
                aircraftSlide13.SetActive(true);
                aircraftSlide13.transform.localScale = Vector3.one * aircraftScaleMultiplier;
                return;
            }

            var existing = GameObject.Find("Low Poly Filler Flight_for_slide_13");
            if (existing != null)
            {
                aircraftSlide13 = existing;
                aircraftSlide13.SetActive(true);
                aircraftSlide13.transform.localScale = Vector3.one * aircraftScaleMultiplier;
                return;
            }

            GameObject template = null;
            var candidates = new string[]
            {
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
                aircraftSlide13 = Instantiate(template);
                aircraftSlide13.name = "Low Poly Filler Flight_for_slide_13";
                aircraftSlide13.transform.localScale = Vector3.one * aircraftScaleMultiplier;
                aircraftSlide13.SetActive(true);
            }
            else
            {
                Debug.LogError("[Slide 13] Could not find template to instantiate aircraft!");
            }
        }

        private void IsolateOtherSlideAircraft()
        {
            string[] extra = new string[]
            {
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

            foreach (var n in extra)
            {
                var go = GameObject.Find(n);
                if (go != null && go != aircraftSlide13) go.SetActive(false);
            }
        }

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

        private void EnsureSlide13Diorama()
        {
            if (slide13Root == null)
            {
                slide13Root = new GameObject("Slide13_DioramaRoot");
                slide13Root.transform.position = Vector3.zero;
            }
            slide13Root.SetActive(true);

            // 1. Red DOP Box encasing the tower
            if (dopBoxObj == null)
            {
                dopBoxObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dopBoxObj.name = "Slide13_DOP_Box_Red";
                dopBoxObj.transform.SetParent(slide13Root.transform);
                var col = dopBoxObj.GetComponent<Collider>();
                if (col != null) Destroy(col);

                var rend = dopBoxObj.GetComponent<Renderer>();
                rend.material = CreateBoxMaterial(new Color(1.0f, 0.15f, 0.15f, 0.45f));
            }

            // 2. Sky-Blue MOC Box atop the red box
            if (mocBoxObj == null)
            {
                mocBoxObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mocBoxObj.name = "Slide13_MOC_Box_Blue";
                mocBoxObj.transform.SetParent(slide13Root.transform);
                var col = mocBoxObj.GetComponent<Collider>();
                if (col != null) Destroy(col);

                var rend = mocBoxObj.GetComponent<Renderer>();
                rend.material = CreateBoxMaterial(new Color(0.15f, 0.65f, 1.0f, 0.50f));
            }

            // 3. Green Governed Minima Plane
            if (governedMinimaPlaneObj == null)
            {
                governedMinimaPlaneObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                governedMinimaPlaneObj.name = "Slide13_Governed_Minima_Plane";
                governedMinimaPlaneObj.transform.SetParent(slide13Root.transform);
                var col = governedMinimaPlaneObj.GetComponent<Collider>();
                if (col != null) Destroy(col);

                var rend = governedMinimaPlaneObj.GetComponent<Renderer>();
                rend.material = CreateBoxMaterial(new Color(0.06f, 0.85f, 0.45f, 0.40f));
            }

            // 4. Glowing Cyan Approach Flight Line removed per QC request
            flightPathLine = null;

            // 5. Billboard 3D Text (Disabled if show3DTexts is false)
            if (show3DTexts && billboardTextObj == null)
            {
                billboardTextObj = new GameObject("Slide13_DatumStacker_Billboard");
                billboardTextObj.transform.SetParent(slide13Root.transform);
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

            if (slide13Root != null)
            {
                var textMeshes = slide13Root.GetComponentsInChildren<TextMesh>(true);
                foreach (var tm in textMeshes)
                {
                    if (tm != null && tm.gameObject != null)
                    {
                        Destroy(tm.gameObject);
                    }
                }
            }
        }

        public void UpdateDatumStackerVisuals()
        {
            if (towerObstacle == null) FindSceneReferences();

            // Fraction of maximum 400 ft dominant obstacle height:
            // Slider value 400 ft = 1.0 fraction.
            float sliderFraction = Mathf.Clamp(obstacleHeightFt / 400f, 0.125f, 1.0f);

            // 1. MODEL DEFORMATION (Pilot Requirement):
            // Only tower scale.z shrinks/increases up to 700 max (which represents 400 ft Dominant Obstacle Height).
            // Tower scale.x and scale.y stay fixed at 700 so width never expands!
            if (towerObstacle != null)
            {
                towerObstacle.localScale = new Vector3(
                    700f,                           // Fixed width (X)
                    700f,                           // Fixed depth (Y in local space)
                    700f * sliderFraction           // Height (Z in local space) scales up to 700 max!
                );

                // Anchor base of tower to ground level (y = 122m)
                Renderer[] rends = towerObstacle.GetComponentsInChildren<Renderer>();
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    float yShift = groundBaseY - b.min.y;
                    towerObstacle.position = new Vector3(towerBasePos.x, towerObstacle.position.y + yShift, towerBasePos.z);
                    maxTowerMeshHeight = b.size.y;
                }
                else
                {
                    towerObstacle.position = towerBasePos;
                }
            }

            // Current tower height in world meters:
            float currentTowerHeight = maxTowerMeshHeight;
            float centerX = towerBasePos.x;
            float centerZ = towerBasePos.z;

            // Measure tower bounds for accurate centering
            if (towerObstacle != null)
            {
                Renderer[] rends = towerObstacle.GetComponentsInChildren<Renderer>();
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    centerX = b.center.x;
                    centerZ = b.center.z;
                    currentTowerHeight = b.size.y;
                }
            }

            // 2. RED BOX (Dominant Obstacle Box):
            // Width and Depth are FIXED (160m x 160m) snugly encasing the tower!
            // ONLY the height of the box increases/decreases dynamically with the slider!
            if (dopBoxObj != null)
            {
                dopBoxObj.transform.position = new Vector3(centerX, groundBaseY + (currentTowerHeight * 0.5f), centerZ);
                dopBoxObj.transform.localScale = new Vector3(fixedBoxWidth, currentTowerHeight, fixedBoxDepth);
            }

            // 3. SKY-BLUE BOX (MOC Clearance):
            // Fixed width and depth matching the red box, sitting flush directly atop the red box!
            // Height represents MOC (160' ILS / 246' NPA) scaled to the scene tower proportion (400' = maxTowerMeshHeight / sliderFraction)
            float baseFullTowerHeight = currentTowerHeight / sliderFraction;
            float mocMeters = baseFullTowerHeight * (MocFt / 400f);
            float redBoxTopY = groundBaseY + currentTowerHeight;

            if (mocBoxObj != null)
            {
                mocBoxObj.transform.position = new Vector3(centerX, redBoxTopY + (mocMeters * 0.5f), centerZ);
                mocBoxObj.transform.localScale = new Vector3(fixedBoxWidth, mocMeters, fixedBoxDepth);
            }

            // 4. GREEN GOVERNED MINIMA PLANE across final approach
            float sysMinMeters = baseFullTowerHeight * (SystemMinimumFt / 400f);
            float governedHeightMeters = Mathf.Max(currentTowerHeight + mocMeters, sysMinMeters);
            float finalMinimaY = groundBaseY + governedHeightMeters;

            if (governedMinimaPlaneObj != null)
            {
                governedMinimaPlaneObj.transform.position = new Vector3(
                    (runwayThresholdPos.x + centerX) * 0.5f,
                    finalMinimaY,
                    centerZ
                );
                governedMinimaPlaneObj.transform.localScale = new Vector3(1800f, 3.5f, 1200f);
            }

            // 5. Dynamic Approach Flight Spline Line (Matching HTML Spec: smooth descent to land after passing tower)
            UpdateFlightPathSpline(finalMinimaY);

            // 6. World Space Placard Image (Moves and updates text dynamically as sliders move)
            UpdateWorldSpacePlacard(finalMinimaY);

            // 7. 3D Billboard Telemetry Tag
            if (billboardTextMesh != null)
            {
                string tagType = IsPrecision ? "PRECISION DA/DH" : "NON-PRECISION MDA/MDH";
                string datumStr = isThresholdDepressed ? "THR ELEV (DEP > 7FT)" : "AD ELEVATION";
                billboardTextMesh.text =
                    $"<b>{tagType}</b>\n" +
                    $"<color=#10b981>MINIMA: {FinalDaOrMdaFt:F0} FT MSL ({GovernedDhOrMdhFt:F0} FT AGL)</color>\n" +
                    $"OCH: {OchFt:F0} FT (Obs {obstacleHeightFt:F0}' + MOC {MocFt:F0}')  |  SysMin: {SystemMinimumFt} FT\n" +
                    $"Datum: {datumStr} ({ReferenceDatumFt:F0} FT)  |  ROD (3°): {RateOfDescentFtMin:F0} FT/MIN";

                float stackTopY = redBoxTopY + mocMeters;
                billboardTextObj.transform.position = new Vector3(centerX, stackTopY + 45f, centerZ);
                billboardTextObj.transform.rotation = Quaternion.Euler(15f, -90f, 0f);
            }
        }

        /// <summary>
        /// Generates a single continuous descending approach path all the way to touchdown
        /// (no level-off shelf over the minima plane), followed by runway rollout.
        /// Passes above clearanceShelfY at the tower/minima plane exit (rwyZ + 4500f) and
        /// extrapolates that exact constant slope back to approach entry (rwyZ + 8500f).
        /// </summary>
        private void UpdateFlightPathSpline(float finalMinimaY)
        {
            float clearanceShelfY = finalMinimaY + aircraftClearanceAboveMinimaPlane;
            float touchdownY = runwayThresholdPos.y;
            float rwyZ = runwayThresholdPos.z;
            float entryDist = Mathf.Max(startApproachDistance, 8500f);
            float rolloutDist = 1350f + Mathf.Max(0f, extraRolloutAfterNoseDown);

            // Constant descent slope anchored so the aircraft clears the minima plane/tower at rwyZ + 4500f
            // and touches down exactly at (rwyZ, touchdownY).
            const float clearanceRefDist = 4500f;
            float slope = Mathf.Max(0.01f, (clearanceShelfY - touchdownY) / clearanceRefDist);

            const int descentSamples = 200;
            const int rolloutSamples = 40;
            int totalSamples = descentSamples + rolloutSamples + 1; // 241

            if (cachedSplinePoints == null || cachedSplinePoints.Length != totalSamples)
            {
                cachedSplinePoints = new Vector3[totalSamples];
            }

            for (int i = 0; i <= descentSamples; i++)
            {
                float t = (float)i / descentSamples;
                float dist = Mathf.Lerp(entryDist, 0f, t);
                float y = touchdownY + slope * dist;
                cachedSplinePoints[i] = new Vector3(runwayThresholdPos.x, y, rwyZ + dist);
            }

            for (int i = 1; i <= rolloutSamples; i++)
            {
                float t = (float)i / rolloutSamples;
                float z = rwyZ - rolloutDist * t;
                cachedSplinePoints[descentSamples + i] = new Vector3(runwayThresholdPos.x, touchdownY, z);
            }

            if (flightPathLine != null)
            {
                flightPathLine.positionCount = totalSamples;
                flightPathLine.SetPositions(cachedSplinePoints);
            }
        }

        private Vector3 EvaluateCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2.0f * p1) +
                (-p0 + p2) * t +
                (2.0f * p0 - 5.0f * p1 + 4.0f * p2 - p3) * t2 +
                (-p0 + 3.0f * p1 - 3.0f * p2 + p3) * t3
            );
        }

        private IEnumerator ApproachDescentRoutine()
        {
            while (true)
            {
                if (!isPaused && aircraftSlide13 != null)
                {
                    // Convert groundspeed knots to forward velocity along approach
                    float metersPerSecond = groundSpeedKnots * 0.51444f * flightSpeedMultiplier;
                    flightProgressDistance -= metersPerSecond * Time.deltaTime;

                    if (flightProgressDistance < -(1350f + Mathf.Max(0f, extraRolloutAfterNoseDown)))
                    {
                        flightProgressDistance = startApproachDistance;
                        hasInitializedFlightRotation = false;
                    }

                    PositionAircraft(flightProgressDistance);
                }
                yield return null;
            }
        }

        public void PositionAircraft(float distFromThreshold)
        {
            if (aircraftSlide13 == null || cachedSplinePoints == null || cachedSplinePoints.Length < 2) return;

            float targetZ = runwayThresholdPos.z + distFromThreshold;

            // Find segment in cachedSplinePoints corresponding to targetZ
            int n = cachedSplinePoints.Length;
            Vector3 planePos = cachedSplinePoints[0];
            Vector3 forwardDir = new Vector3(0f, 0f, -1f);

            if (targetZ >= cachedSplinePoints[0].z)
            {
                planePos = cachedSplinePoints[0];
                forwardDir = (cachedSplinePoints[1] - cachedSplinePoints[0]).normalized;
            }
            else if (targetZ <= cachedSplinePoints[n - 1].z)
            {
                planePos = cachedSplinePoints[n - 1] + new Vector3(0f, 0f, targetZ - cachedSplinePoints[n - 1].z);
                forwardDir = new Vector3(0f, 0f, -1f);
            }
            else
            {
                for (int i = 0; i < n - 1; i++)
                {
                    float zA = cachedSplinePoints[i].z;
                    float zB = cachedSplinePoints[i + 1].z;

                    if (zA >= targetZ && targetZ >= zB)
                    {
                        float t = (zA == zB) ? 0f : (zA - targetZ) / (zA - zB);
                        planePos = Vector3.Lerp(cachedSplinePoints[i], cachedSplinePoints[i + 1], t);

                        Vector3 segDir = (cachedSplinePoints[i + 1] - cachedSplinePoints[i]).normalized;
                        Vector3 nextDir = (i + 2 < n)
                            ? (cachedSplinePoints[i + 2] - cachedSplinePoints[i + 1]).normalized
                            : segDir;
                        forwardDir = Vector3.Slerp(segDir, nextDir, t);
                        break;
                    }
                }
            }

            float touchdownY = runwayThresholdPos.y;
            float descentRun = Mathf.Max(1f, cachedSplinePoints[0].z - runwayThresholdPos.z);
            float descentDrop = Mathf.Max(0.1f, cachedSplinePoints[0].y - touchdownY);
            float descentDeg = Mathf.Atan2(descentDrop, descentRun) * Mathf.Rad2Deg;

            Quaternion targetRot;
            if (distFromThreshold <= ATPL_LandingKinematics.DefaultNoseUpTrimStartDistance)
            {
                float settleY = aircraftSlide13 != null
                    ? ATPL_LandingKinematics.GetRolloutSettleForScale(aircraftSlide13.transform.localScale.x)
                    : 0f;
                ATPL_LandingKinematics.EvaluatePitchAndLift(
                    distFromThreshold, descentDeg, out float pivotLift, out float unityEulerPitchX);

                if (distFromThreshold <= 0f)
                {
                    planePos.y = touchdownY + pivotLift + ATPL_LandingKinematics.EvaluateUnifiedRolloutSettle(distFromThreshold, settleY);
                }
                else
                {
                    planePos.y = Mathf.Max(planePos.y, touchdownY) + pivotLift;
                }

                targetRot = Quaternion.Euler(unityEulerPitchX, 180f, 0f);
            }
            else
            {
                // Smoothly transition from 0 deg level over the minima plane to +2.5 deg A320 descent pitch
                float slopeBlend = Mathf.Clamp01(-forwardDir.y / 0.04f);
                float approachPitchX = Mathf.Lerp(0f, -ATPL_LandingKinematics.DefaultNoseUpTrimDeg, slopeBlend);
                targetRot = Quaternion.Euler(approachPitchX, 180f, 0f);
            }

            aircraftSlide13.transform.position = planePos;

            if (!hasInitializedFlightRotation)
            {
                currentFlightRot = targetRot;
                hasInitializedFlightRotation = true;
            }
            else
            {
                currentFlightRot = Quaternion.Slerp(currentFlightRot, targetRot, Time.deltaTime * 5f);
            }
            aircraftSlide13.transform.rotation = currentFlightRot * Quaternion.Euler(-90f, 0f, 0f);
        }

        public void FindWorldSpaceImageReferences()
        {
            if (worldSpaceImageRoot == null)
            {
                worldSpaceImageRoot = GameObject.Find("Slide12_image")
                                   ?? GameObject.Find("Slide12_Image")
                                   ?? GameObject.Find("Slide12_world_space_image")
                                   ?? GameObject.Find("Slide12_World_Space_Image");
                if (worldSpaceImageRoot == null)
                {
                    var all = Resources.FindObjectsOfTypeAll<GameObject>();
                    foreach (var go in all)
                    {
                        if (go.scene.isLoaded && (go.name == "Slide12_image" || go.name == "Slide12_Image" ||
                                                  go.name == "Slide12_world_space_image" || go.name == "Slide12_World_Space_Image"))
                        {
                            worldSpaceImageRoot = go;
                            break;
                        }
                    }
                }
            }

            if (worldSpaceImageRoot != null)
            {
                if (placardRect == null)
                {
                    var rects = worldSpaceImageRoot.GetComponentsInChildren<RectTransform>(true);
                    foreach (var r in rects)
                    {
                        if (r.gameObject != worldSpaceImageRoot)
                        {
                            placardRect = r;
                            break;
                        }
                    }
                }

                if (placardImage == null && placardRect != null)
                {
                    placardImage = placardRect.GetComponent<UnityEngine.UI.Image>();
                }

                if (placardText == null)
                {
                    placardText = worldSpaceImageRoot.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                }

                if (placardRect != null && !hasCachedPlacardInitialPos)
                {
                    placardInitialX = placardRect.position.x;
                    placardInitialZ = placardRect.position.z;
                    hasCachedPlacardInitialPos = true;
                }

                if (greenBoxSprite == null || yellowBoxSprite == null)
                {
                    var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
                    foreach (var s in sprites)
                    {
                        if (s.name == "Text box ( g )" && greenBoxSprite == null) greenBoxSprite = s;
                        else if (s.name == "Text box ( y )" && yellowBoxSprite == null) yellowBoxSprite = s;
                    }
                }
            }
        }

        private void UpdateWorldSpacePlacard(float finalMinimaY)
        {
            if (worldSpaceImageRoot == null || placardRect == null || placardText == null)
            {
                FindWorldSpaceImageReferences();
            }

            if (worldSpaceImageRoot != null)
            {
                worldSpaceImageRoot.SetActive(isSlide13Active);
            }

            if (placardRect != null && isSlide13Active)
            {
                var parentCanvas = placardRect.GetComponentInParent<Canvas>();
                bool isWorldSpaceCanvas = parentCanvas != null && parentCanvas.renderMode == RenderMode.WorldSpace;
                if (isWorldSpaceCanvas)
                {
                    placardRect.position = new Vector3(placardInitialX, finalMinimaY + placardYOffset, placardInitialZ);
                    placardRect.rotation = Quaternion.Euler(0f, 180f, 0f);
                }

                bool sysMinGoverns = SystemMinimumFt >= OchFt;

                if (placardImage != null)
                {
                    if (sysMinGoverns && greenBoxSprite != null)
                    {
                        placardImage.sprite = greenBoxSprite;
                    }
                    else if (!sysMinGoverns && yellowBoxSprite != null)
                    {
                        placardImage.sprite = yellowBoxSprite;
                    }
                }

                if (placardText != null)
                {
                    string label = IsPrecision ? "DA/DH" : "MDA/MDH";
                    placardText.text = $"{label}: {FinalDaOrMdaFt:F0} ft ({GovernedDhOrMdhFt:F0} ft) | OCH: {OchFt:F0} ft vs SysMin: {SystemMinimumFt} ft";
                    placardText.color = sysMinGoverns ? new Color(0.06f, 0.73f, 0.51f, 1f) : new Color(0.96f, 0.62f, 0.04f, 1f);
                }
            }
        }

        private void Update()
        {
            if (isSlide13Active)
            {
                HandleSideCameraZoom();
            }

            if (billboardTextObj != null)
            {
                if (cachedMainCamera == null) cachedMainCamera = Camera.main;
                if (cachedMainCamera != null)
                {
                    billboardTextObj.transform.rotation = Quaternion.LookRotation(billboardTextObj.transform.position - cachedMainCamera.transform.position);
                }
            }
        }

        private void HandleSideCameraZoom()
        {
            if (cachedCameraController == null) cachedCameraController = FindFirstObjectByType<ATPL_CameraController>();
            if (cachedCameraController != null && cachedCameraController.CurrentView != ATPLCameraView.SideProfile)
            {
                isOrbitDragging = false;
                return;
            }

            bool overUI = UnityEngine.EventSystems.EventSystem.current != null &&
                          UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {
                if (!overUI)
                {
                    isOrbitDragging = true;
                    lastOrbitMousePos = Input.mousePosition;
                }
            }
            else if (Input.GetMouseButtonUp(0) || Input.GetMouseButtonUp(1))
            {
                isOrbitDragging = false;
            }

            if (isOrbitDragging && (Input.GetMouseButton(0) || Input.GetMouseButton(1)))
            {
                Vector3 delta = Input.mousePosition - lastOrbitMousePos;
                lastOrbitMousePos = Input.mousePosition;
                orbitYaw += delta.x * orbitSensitivity;
                orbitPitch = Mathf.Clamp(orbitPitch - delta.y * orbitSensitivity, 5f, 75f);
            }

            if (overUI) return;

            float scroll = Input.mouseScrollDelta.y;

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
                orbitDistance = Mathf.Clamp(orbitDistance - scroll * sideCamZoomSensitivity, minOrbitDistance, maxOrbitDistance);
            }
        }

        #region Camera Accessors for ATPL_CameraController

        private Vector3 GetOrbitFocusPoint()
        {
            if (aircraftSlide13 != null)
            {
                return aircraftSlide13.transform.position + Vector3.up * 20f;
            }
            return runwayThresholdPos + Vector3.up * 40f;
        }

        public Vector3 GetActiveSideViewPosition()
        {
            Vector3 focus = GetOrbitFocusPoint();
            Quaternion orbitRot = Quaternion.Euler(orbitPitch, orbitYaw, 0f);
            return focus + orbitRot * new Vector3(0f, 0f, -orbitDistance);
        }

        public Vector3 GetActiveSideViewEuler()
        {
            Vector3 focus = GetOrbitFocusPoint();
            Vector3 pos = GetActiveSideViewPosition();
            Vector3 dir = focus - pos;
            if (dir.sqrMagnitude < 0.001f) return sideViewEuler;
            return Quaternion.LookRotation(dir.normalized, Vector3.up).eulerAngles;
        }

        public Vector3 GetActiveTopViewPosition() => topViewPosition;
        public Vector3 GetActiveTopViewEuler() => topViewEuler;

        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraftSlide13 == null) return new Vector3(-842f, 350f, 3500f);
            Vector3 trueForward = currentFlightRot * Vector3.forward;
            Vector3 trueUp = currentFlightRot * Vector3.up;
            return aircraftSlide13.transform.position + (trueUp * cockpitHeightOffset) + (trueForward * cockpitForwardOffset);
        }

        public Vector3 GetActiveCockpitViewEuler()
        {
            return (currentFlightRot * Quaternion.Euler(cockpitPitchOffset, 0f, 0f)).eulerAngles;
        }

        #endregion
    }
}
