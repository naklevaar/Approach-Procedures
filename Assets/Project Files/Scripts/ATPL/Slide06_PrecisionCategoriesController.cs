using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ATPL.Core
{
    public enum PrecisionCategory
    {
        CatI = 0,
        CatII = 1,
        CatIIIA = 2,
        CatIIIB = 3,
        CatIIIC = 4
    }

    [System.Serializable]
    public class PrecisionCategoryConfig
    {
        public string name;
        public float decisionHeightFeet;
        public float rvrMeters;
        public float fogDensity;
        public Color accentColor;
        [TextArea(1, 3)] public string visualReferencesRequired;
        [TextArea(1, 3)] public string pilotActionDescription;
    }

    /// <summary>
    /// Slide 06: Precision Approach Categories (CAT I, II, IIIA, IIIB, IIIC).
    /// Features:
    /// - 5 Stepped 3D Decision Height (DH) Holographic Gates/Bars along the 3.0° glidepath.
    /// - Real-time atmospheric RVR Fog simulation matching each category (550m, 300m, 200m, 75m, 0m).
    /// - Aircraft is positioned statically at the selected category's Decision Height gate on the glidepath.
    /// - Cockpit POV camera lets the pilot directly observe the visual picture and runway lights through the fog at DH.
    /// - Side profile camera supports smooth zoom in/out (mouse scroll / touch) to inspect the aircraft through the fog.
    /// - 5 Category action buttons and highlighted ICAO minima table.
    /// - Full integration with ATPL_AvionicsHUD (Radio Altimeter shows exact DH, DME shows distance, Minima text updates).
    /// </summary>
    public class Slide06_PrecisionCategoriesController : MonoBehaviour
    {
        [Header("Slide 06 Status")]
        [SerializeField] private bool isSlide06Active = false;
        [SerializeField] private int activeCategoryIndex = 0; // 0 = CAT I, 1 = CAT II, 2 = CAT IIIA, 3 = CAT IIIB, 4 = CAT IIIC

        public bool IsSlide06Active => isSlide06Active;
        public int ActiveCategoryIndex => activeCategoryIndex;

        [Header("Runway & Glidepath Anchors")]
        [Tooltip("Exact world position of the runway touchdown point (DH 0 FT / CAT IIIC)")]
        [SerializeField] private Vector3 touchdownWorldPos = new Vector3(-863f, 135f, -914f);
        [Tooltip("Target world position of CAT 1 aircraft & gate at DH 200 FT (User requested Vector3(-863, 423, 3985))")]
        [SerializeField] private Vector3 cat1TargetWorldPos = new Vector3(-863f, 423f, 3985f);
        [SerializeField] private float glidepathAngle = 3.0f; // Standard 3.0° ILS Glideslope
        [SerializeField] private float baseApproachHeading = 180f; // Heading toward runway

        [Header("Per-Category Gate Positions (Editable in Inspector)")]
        [Tooltip("Uses the stepped positions below: CAT II moved above red lights, CAT IIIA at old CAT II (threshold), CAT IIIB at old IIIA, CAT IIIC at old IIIB.")]
        [SerializeField] private bool useSteppedCategoryPositions = true;
        [SerializeField] private Vector3[] steppedCategoryPositions = new Vector3[]
        {
            new Vector3(-863f, 423f, 3985f),     // CAT I (DH 200 FT)
            new Vector3(-863f, 351f, 2760f),     // CAT II (Right side, above red approach lights)
            new Vector3(-863f, 279f, 1535.5f),   // CAT IIIA (At former CAT II threshold pos)
            new Vector3(-863f, 207f, 310.75f),   // CAT IIIB (At former CAT IIIA pos)
            new Vector3(-863f, 163.8f, -424.1f)  // CAT IIIC (At former CAT IIIB pos)
        };

        [Header("Per-Category World Positions (Legacy Overrides)")]
        [Tooltip("Enable to use the custom world positions below instead of glidepath calculation")]
        [SerializeField] private bool useCustomCategoryPositions = false;
        [Tooltip("Per-category positions along the glidepath (CAT I, II, IIIA, IIIB, IIIC)")]
        [SerializeField] private Vector3[] customCategoryPositions = new Vector3[]
        {
            new Vector3(-863f, 423f, 3985f),    // CAT I (DH 200 FT)
            new Vector3(-863f, 279f, 1535.5f),  // CAT II (DH 100 FT)
            new Vector3(-863f, 207f, 310.75f),  // CAT IIIA (DH 50 FT)
            new Vector3(-863f, 163.8f, -424.1f),// CAT IIIB (DH 20 FT)
            new Vector3(-863f, 135f, -914f)     // CAT IIIC (DH 0 FT / Touchdown)
        };

        [Header("3D Decision Height (DH) Gates / Bars")]
        [Tooltip("Lateral width of the 3D gate crossbars across the approach path")]
        [SerializeField] private float gateBarWidth = 450f;
        [Tooltip("Thickness of the gate crossbar")]
        [SerializeField] private float gateBarThickness = 10f;
        [SerializeField] private float inactiveBarAlpha = 0.22f;

        [Header("Fog Configuration & Tuning (RVR Simulation)")]
        [Tooltip("Enable or disable real-time atmospheric fog simulation")]
        [SerializeField] private bool enableFog = true;
        [Tooltip("Global multiplier for fog density (lower = clearer view, 0 = no fog)")]
        [Range(0.0f, 2.0f)]
        [SerializeField] private float fogDensityMultiplier = 1.0f;
        [SerializeField] private Color fogColor = new Color(0.38f, 0.44f, 0.54f, 1.0f);
        [SerializeField] private float fogTransitionSpeed = 4.0f;

        [Header("Category Configurations (ICAO PANS-OPS)")]
        [SerializeField] private PrecisionCategoryConfig[] categories = new PrecisionCategoryConfig[]
        {
            new PrecisionCategoryConfig
            {
                name = "CAT I",
                decisionHeightFeet = 200f,
                rvrMeters = 550f,
                fogDensity = 0.0006f,
                accentColor = new Color(0.10f, 0.85f, 0.50f, 1.0f), // Emerald Green
                visualReferencesRequired = "Approach lighting system (ALS), threshold, or TDZ clearly visible.",
                pilotActionDescription = "At 200 FT DH: Confirm visual contact with runway environment to continue, else Go-Around."
            },
            new PrecisionCategoryConfig
            {
                name = "CAT II",
                decisionHeightFeet = 100f,
                rvrMeters = 300f,
                fogDensity = 0.0012f,
                accentColor = new Color(0.22f, 0.74f, 0.97f, 1.0f), // Cyan
                visualReferencesRequired = "At least 3 consecutive lights (centerline/approach) + lateral crossbar.",
                pilotActionDescription = "At 100 FT DH: Requires visual segment including lateral element. Autocoupled approach."
            },
            new PrecisionCategoryConfig
            {
                name = "CAT IIIA",
                decisionHeightFeet = 50f,
                rvrMeters = 200f,
                fogDensity = 0.0024f,
                accentColor = new Color(0.96f, 0.62f, 0.04f, 1.0f), // Amber Gold
                visualReferencesRequired = "At least 3 consecutive centerline lights visible.",
                pilotActionDescription = "At 50 FT DH: Automatic landing (fail-passive). Runway threshold lights appear right before flare."
            },
            new PrecisionCategoryConfig
            {
                name = "CAT IIIB",
                decisionHeightFeet = 20f,
                rvrMeters = 75f,
                fogDensity = 0.0050f,
                accentColor = new Color(0.66f, 0.33f, 0.97f, 1.0f), // Purple
                visualReferencesRequired = "Visual reference not required for flare; rollout guidance engaged.",
                pilotActionDescription = "At 20 FT / Alert Height: Fail-operational autoland & rollout. Ground lights flash past at touchdown."
            },
            new PrecisionCategoryConfig
            {
                name = "CAT IIIC",
                decisionHeightFeet = 0f,
                rvrMeters = 0f,
                fogDensity = 0.0100f,
                accentColor = new Color(0.94f, 0.27f, 0.27f, 1.0f), // Red
                visualReferencesRequired = "Zero visual references required (blind autoland & automated taxi).",
                pilotActionDescription = "0 FT DH / 0m RVR: Pure blind landing, rollout, and guidance to gate."
            }
        };

        [Header("Category Display Images (Inspector Configurable)")]
        [Tooltip("Assign 5 GameObjects/Images (Index 0 = CAT I, 1 = CAT II, 2 = CAT IIIA, 3 = CAT IIIB, 4 = CAT IIIC). When a category button is clicked, only its corresponding image is enabled!")]
        [SerializeField] private GameObject[] categoryImages = new GameObject[5];
        [Tooltip("Assign 5 UI Image components (Index 0 = CAT I, 1 = CAT II, etc.)")]
        [SerializeField] private UnityEngine.UI.Image[] categoryUIImages = new UnityEngine.UI.Image[5];
        [Tooltip("Optional: Single Image component whose sprite updates to the active category sprite")]
        [SerializeField] private UnityEngine.UI.Image targetCategoryDisplayImage;
        [SerializeField] private Sprite[] categorySprites = new Sprite[5];

        [Header("Dedicated Slide 06 Aircraft")]
        [SerializeField] private GameObject aircraftSlide06;
        [Tooltip("Aircraft scale multiplier in Inspector (Scale 500)")]
        [Range(10f, 2000f)]
        [SerializeField] private float aircraftScaleMultiplier = 500f;
        [SerializeField] private Vector3 aircraftScale = new Vector3(500f, 500f, 500f);
        [SerializeField] private Vector3 aircraftEulerOffset = new Vector3(-90f, 0f, 0f);

        [Header("Cockpit Camera Tuning")]
        [Tooltip("Forward distance ahead of aircraft along heading 180° (-Z direction)")]
        [Range(-100f, 400f)]
        [SerializeField] private float cockpitCamForwardAhead = 120f;
        [Range(-50f, 150f)]
        [SerializeField] private float cockpitCamHeightOffset = 18f;
        [Range(-50f, 50f)]
        [SerializeField] private float cockpitCamLateralOffset = 0f;

        [Header("Side Profile Camera Tuning & Zoom (Mouse Scroll / Touch)")]
        [Tooltip("Exact world position of the Side Profile camera (User requested Vector3(-5, 281, -70))")]
        [SerializeField] private Vector3 sideViewPosition = new Vector3(-5f, 281f, -70f);
        [Tooltip("Euler rotation of the Side Profile camera")]
        [SerializeField] private Vector3 sideViewEuler = new Vector3(8.5f, -68f, 0f);
        [Tooltip("Current zoom offset along camera forward vector (controlled by mouse scroll / touch)")]
        [SerializeField] private float sideCamZoomOffset = 0f;
        [SerializeField] private float sideCamZoomSensitivity = 30f;
        [SerializeField] private float sideCamMinZoom = -600f; // Zoom back
        [SerializeField] private float sideCamMaxZoom = 800f; // Zoom close through fog

        [Header("Top Radar Camera Tuning")]
        [SerializeField] private Vector3 topViewPosition = new Vector3(-863f, 4800f, 1535f);
        [SerializeField] private Vector3 topViewEuler = new Vector3(90f, 180f, 0f);

        // Runtime Diorama References
        [Header("3D Text Visibility")]
        [SerializeField] private bool show3DTexts = false;
        public bool Show3DTexts { get => show3DTexts; set => show3DTexts = value; }

        private GameObject slide06Root;
        private GameObject[] gateBarObjects;
        private LineRenderer[] gateBarLines;
        private LineRenderer[] gatePillarLines;
        private TextMesh[] gateLabels;
        private LineRenderer glidepathLine;

        private Vector3 lastCat1Pos;
        private Vector3 lastTouchdownPos;
        private bool lastUseCustomPos;
        private Vector3 lastSteppedPosHash;

        // Cached other slide aircraft to isolate
        private GameObject slide01And02Aircraft;
        private GameObject slide03Aircraft;
        private GameObject slide04Aircraft;
        private GameObject slide05Aircraft;

        private float currentFogDensity = 0.0035f;
        private float targetFogDensity = 0.0035f;

        private void Awake()
        {
            FindSceneReferences();
        }

        private void Start()
        {
            if (isSlide06Active)
            {
                ActivateSlide06();
            }
        }

        public void FindSceneReferences()
        {
            if (slide01And02Aircraft == null) slide01And02Aircraft = GameObject.Find("Low Poly Filler Flight");
            if (slide03Aircraft == null) slide03Aircraft = GameObject.Find("Low Poly Filler Flight_ for_slide_03");
            if (slide04Aircraft == null) slide04Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_04");
            if (slide05Aircraft == null) slide05Aircraft = GameObject.Find("Low Poly Filler Flight_for_slide_05");

            if (touchdownWorldPos == Vector3.zero)
            {
                GameObject tdObj = GameObject.Find("Touchdown_point");
                if (tdObj != null)
                {
                    touchdownWorldPos = tdObj.transform.position;
                }
            }

            EnsureSlide06AircraftExists();
        }

        private void EnsureSlide06AircraftExists()
        {
            Vector3 targetScale = (aircraftScaleMultiplier > 0.01f)
                ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                : aircraftScale;

            if (aircraftSlide06 != null)
            {
                aircraftSlide06.transform.localScale = targetScale;
                return;
            }

            var existing = GameObject.Find("Low Poly Filler Flight_for_slide_06");
            if (existing != null)
            {
                aircraftSlide06 = existing;
                aircraftSlide06.transform.localScale = targetScale;
                return;
            }

            // Clone from base low poly filler flight
            GameObject template = GameObject.Find("Low Poly Filler Flight");
            if (template == null) template = GameObject.Find("Low Poly Filler Flight (5)");
            if (template != null)
            {
                aircraftSlide06 = Instantiate(template);
                aircraftSlide06.name = "Low Poly Filler Flight_for_slide_06";
                aircraftSlide06.transform.localScale = targetScale;
                aircraftSlide06.SetActive(false);
            }
        }

        #region Slide Lifecycle

        public void ActivateSlide06()
        {
            isSlide06Active = true;
            FindSceneReferences();

            // 1. Hide aircraft from previous slides
            if (slide01And02Aircraft != null) slide01And02Aircraft.SetActive(false);
            if (slide03Aircraft != null) slide03Aircraft.SetActive(false);
            if (slide04Aircraft != null) slide04Aircraft.SetActive(false);
            if (slide05Aircraft != null) slide05Aircraft.SetActive(false);

            var s5 = FindFirstObjectByType<Slide05_ILSGlideslopeController>();
            if (s5 != null && s5.IsSlide05Active) s5.DeactivateSlide05();

            var s4 = FindFirstObjectByType<Slide04_MinimumSectorAltitudeController>();
            if (s4 != null && s4.IsSlide04Active) s4.DeactivateSlide04();

            var s3 = FindFirstObjectByType<Slide03_SpeedCategoriesController>();
            if (s3 != null && s3.IsSlide03Active) s3.DeactivateSlide03();

            var s2 = FindFirstObjectByType<Slide02_StraightInAndMinimaController>();
            if (s2 != null) s2.DeactivateSlide02();

            // 2. Build or activate diorama
            if (slide06Root == null)
            {
                BuildSlide06Diorama();
            }
            else
            {
                slide06Root.SetActive(true);
            }

            if (!show3DTexts)
            {
                Remove3DTexts();
            }

            // 3. Activate dedicated Slide 06 aircraft
            if (aircraftSlide06 != null)
            {
                Vector3 targetScale = (aircraftScaleMultiplier > 0.01f)
                    ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                    : aircraftScale;
                aircraftSlide06.transform.localScale = targetScale;
                aircraftSlide06.SetActive(true);
            }

            // 4. Initialize category
            SetCategory(activeCategoryIndex);

            // 5. Switch to default Cockpit view
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null)
            {
                camCtrl.SetCameraView(ATPLCameraView.Cockpit, immediate: true);
            }

            var wsCheck = GameObject.Find("Slide06_world_space_images") ?? GameObject.Find("Slide06_World_Space_Images");
            if (wsCheck != null) wsCheck.SetActive(true);
        }

        public void DeactivateSlide06()
        {
            isSlide06Active = false;

            if (slide06Root != null)
            {
                slide06Root.SetActive(false);
            }

            var wsCheck = GameObject.Find("Slide06_world_space_images") ?? GameObject.Find("Slide06_World_Space_Images");
            if (wsCheck != null) wsCheck.SetActive(false);

            if (aircraftSlide06 != null) aircraftSlide06.SetActive(false);
            if (slide01And02Aircraft != null) slide01And02Aircraft.SetActive(true);

            // Hide all category images on exit
            HideAllCategoryImages();

            // Clear fog on slide exit
            RenderSettings.fog = false;
        }

        #endregion

        #region Interactive Category Selection

        public void SetCategory(int index)
        {
            if (index < 0 || index >= categories.Length) return;
            activeCategoryIndex = index;

            var config = categories[index];
            targetFogDensity = enableFog ? (config.fogDensity * fogDensityMultiplier) : 0f;

            // Apply Fog instantly on entry or smoothly
            RenderSettings.fog = enableFog;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = fogColor;
            currentFogDensity = targetFogDensity;
            RenderSettings.fogDensity = currentFogDensity;

            // Update Gates Highlighting
            UpdateGateVisuals();

            // Position Aircraft Statically at the Selected Category's Decision Height Gate
            PositionAircraftAtDecisionHeight(index);

            // Enable image for this CAT button and disable others
            UpdateCategoryImages(index);

            // Sync Avionics HUD
            SyncAvionicsHUD(index);

            // Refresh Camera if in Cockpit or Side view
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl != null && (camCtrl.CurrentView == ATPLCameraView.Cockpit || camCtrl.CurrentView == ATPLCameraView.SideProfile))
            {
                camCtrl.SetCameraView(camCtrl.CurrentView, immediate: false);
            }
        }

        /// <summary>
        /// Enables the Inspector-assigned image for the clicked Category button and disables all others.
        /// </summary>
        public void UpdateCategoryImages(int activeCat)
        {
            for (int i = 0; i < 5; i++)
            {
                bool isSelected = (i == activeCat);

                if (categoryImages != null && i < categoryImages.Length && categoryImages[i] != null)
                {
                    categoryImages[i].SetActive(isSelected);
                }

                if (categoryUIImages != null && i < categoryUIImages.Length && categoryUIImages[i] != null)
                {
                    categoryUIImages[i].gameObject.SetActive(isSelected);
                }
            }

            if (targetCategoryDisplayImage != null && categorySprites != null && activeCat < categorySprites.Length)
            {
                if (categorySprites[activeCat] != null)
                {
                    targetCategoryDisplayImage.sprite = categorySprites[activeCat];
                    targetCategoryDisplayImage.gameObject.SetActive(true);
                }
            }

            // Also synchronize Slide06_world_space_images (if present in scene)
            var wsCheck = GameObject.Find("Slide06_world_space_images") ?? GameObject.Find("Slide06_World_Space_Images");
            if (wsCheck != null)
            {
                foreach (Transform child in wsCheck.transform)
                {
                    string cName = child.name.ToLower();
                    int catIdx = -1;
                    if (cName.Contains("cat e") || cName.Contains("cate") || cName.Contains("cat_e") || cName.Contains("iiic") || cName.Contains("3c")) catIdx = 4;
                    else if (cName.Contains("cat d") || cName.Contains("catd") || cName.Contains("cat_d") || cName.Contains("iiib") || cName.Contains("3b")) catIdx = 3;
                    else if (cName.Contains("cat c") || cName.Contains("catc") || cName.Contains("cat_c") || cName.Contains("iiia") || cName.Contains("3a")) catIdx = 2;
                    else if (cName.Contains("cat b") || cName.Contains("catb") || cName.Contains("cat_b") || cName.Contains("catii") || cName.Contains("cat ii") || cName.Contains("cat_ii") || cName.Contains("cat2") || cName.Contains("cat 2") || cName.Contains("cat_2")) catIdx = 1;
                    else if (cName.Contains("cat a") || cName.Contains("cata") || cName.Contains("cat_a") || cName.Contains("cati") || cName.Contains("cat i") || cName.Contains("cat_i") || cName.Contains("cat1") || cName.Contains("cat 1") || cName.Contains("cat_1")) catIdx = 0;

                    if (catIdx >= 0)
                    {
                        child.gameObject.SetActive(catIdx == activeCat);
                    }
                }
            }
        }

        public void HideAllCategoryImages()
        {
            for (int i = 0; i < 5; i++)
            {
                if (categoryImages != null && i < categoryImages.Length && categoryImages[i] != null)
                {
                    categoryImages[i].SetActive(false);
                }
                if (categoryUIImages != null && i < categoryUIImages.Length && categoryUIImages[i] != null)
                {
                    categoryUIImages[i].gameObject.SetActive(false);
                }
            }
            if (targetCategoryDisplayImage != null)
            {
                targetCategoryDisplayImage.gameObject.SetActive(false);
            }

            var wsCheck = GameObject.Find("Slide06_world_space_images") ?? GameObject.Find("Slide06_World_Space_Images");
            if (wsCheck != null)
            {
                foreach (Transform child in wsCheck.transform)
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        #endregion

        #region Procedural Diorama & Gate Construction

        public Vector3 GetCategoryWorldPosition(int index)
        {
            if (useSteppedCategoryPositions && steppedCategoryPositions != null && index >= 0 && index < steppedCategoryPositions.Length)
            {
                if (steppedCategoryPositions[index] != Vector3.zero)
                {
                    return steppedCategoryPositions[index];
                }
            }

            if (useCustomCategoryPositions && customCategoryPositions != null && index >= 0 && index < customCategoryPositions.Length)
            {
                if (customCategoryPositions[index] != Vector3.zero)
                {
                    return customCategoryPositions[index];
                }
            }

            if (index < 0 || index >= categories.Length) return cat1TargetWorldPos;

            // Stepped glidepath interpolation from Touchdown (DH 0 FT) to CAT I (DH 200 FT):
            // CAT I   (200 FT) -> 1.00 -> Vector3(-863, 423, 3985)
            // CAT II  (100 FT) -> 0.50 -> Vector3(-863, 279, 1535.5)
            // CAT IIIA (50 FT) -> 0.25 -> Vector3(-863, 207, 310.75)
            // CAT IIIB (20 FT) -> 0.10 -> Vector3(-863, 163.8, -424.1)
            // CAT IIIC  (0 FT) -> 0.00 -> Vector3(-863, 135, -914)
            float maxDh = categories[0].decisionHeightFeet;
            float dh = categories[index].decisionHeightFeet;
            float t = (maxDh > 0.01f) ? Mathf.Clamp01(dh / maxDh) : 0f;

            return Vector3.Lerp(touchdownWorldPos, cat1TargetWorldPos, t);
        }

        private void BuildSlide06Diorama()
        {
            slide06Root = new GameObject("Slide06_PrecisionCategories_Diorama");

            int numCats = categories.Length;
            gateBarObjects = new GameObject[numCats];
            gateBarLines = new LineRenderer[numCats];
            gatePillarLines = new LineRenderer[numCats];
            gateLabels = new TextMesh[numCats];

            // 1. Nominal Glidepath Reference Line removed per QC request
            glidepathLine = null;

            // 2. Build the 5 Stepped Decision Height (DH) Gates
            for (int i = 0; i < numCats; i++)
            {
                var cat = categories[i];
                Vector3 gateCenter = GetCategoryWorldPosition(i);

                GameObject gateObj = new GameObject($"DH_Gate_{cat.name.Replace(" ", "_")}");
                gateObj.transform.SetParent(slide06Root.transform, false);
                gateBarObjects[i] = gateObj;

                // Horizontal Crossbar Line
                LineRenderer barLine = CreateLine(gateObj.transform, "Gate_Crossbar", cat.accentColor, gateBarThickness);
                Vector3 leftPt = gateCenter + new Vector3(-gateBarWidth * 0.5f, 0f, 0f);
                Vector3 rightPt = gateCenter + new Vector3(gateBarWidth * 0.5f, 0f, 0f);
                barLine.positionCount = 2;
                barLine.SetPosition(0, leftPt);
                barLine.SetPosition(1, rightPt);
                gateBarLines[i] = barLine;

                // Vertical Support Pillars down to ground level (touchdownWorldPos.y)
                LineRenderer pillarLine = CreateLine(gateObj.transform, "Gate_Pillars", new Color(cat.accentColor.r, cat.accentColor.g, cat.accentColor.b, 0.35f), 4f);
                pillarLine.positionCount = 4;
                pillarLine.SetPosition(0, new Vector3(leftPt.x, touchdownWorldPos.y, leftPt.z));
                pillarLine.SetPosition(1, leftPt);
                pillarLine.SetPosition(2, rightPt);
                pillarLine.SetPosition(3, new Vector3(rightPt.x, touchdownWorldPos.y, rightPt.z));
                gatePillarLines[i] = pillarLine;

                // 3D Billboard Text Label (Disabled if show3DTexts is false)
                if (show3DTexts)
                {
                    GameObject textObj = new GameObject("Gate_Label");
                    textObj.transform.SetParent(gateObj.transform, false);
                    textObj.transform.position = gateCenter + new Vector3(0f, 25f, 0f);

                    TextMesh tm = textObj.AddComponent<TextMesh>();
                    tm.fontSize = 24;
                    tm.characterSize = 1.4f;
                    tm.alignment = TextAlignment.Center;
                    tm.anchor = TextAnchor.MiddleCenter;
                    tm.fontStyle = FontStyle.Bold;
                    tm.color = cat.accentColor;
                    tm.text = (cat.decisionHeightFeet > 0f)
                        ? $"{cat.name} DECISION HEIGHT\n<size=18>DH: {cat.decisionHeightFeet:F0} FT | MIN RVR: {cat.rvrMeters:F0}m</size>"
                        : $"{cat.name} (ZERO MINIMA)\n<size=18>NO DH (0 FT) | NO RVR (0m) | BLIND AUTOLAND</size>";

                    gateLabels[i] = tm;
                }
            }

            UpdateGateVisuals();
        }

        public void Remove3DTexts()
        {
            if (gateLabels != null)
            {
                for (int i = 0; i < gateLabels.Length; i++)
                {
                    if (gateLabels[i] != null && gateLabels[i].gameObject != null)
                    {
                        Destroy(gateLabels[i].gameObject);
                        gateLabels[i] = null;
                    }
                }
            }

            if (slide06Root != null)
            {
                var textMeshes = slide06Root.GetComponentsInChildren<TextMesh>(true);
                foreach (var tm in textMeshes)
                {
                    if (tm != null && tm.gameObject != null)
                    {
                        Destroy(tm.gameObject);
                    }
                }
            }
        }

        public void UpdateGateTransforms()
        {
            if (gateBarObjects == null || gateBarLines == null) return;

            for (int i = 0; i < categories.Length; i++)
            {
                if (gateBarObjects[i] == null) continue;
                Vector3 gateCenter = GetCategoryWorldPosition(i);
                Vector3 leftPt = gateCenter + new Vector3(-gateBarWidth * 0.5f, 0f, 0f);
                Vector3 rightPt = gateCenter + new Vector3(gateBarWidth * 0.5f, 0f, 0f);

                if (gateBarLines[i] != null)
                {
                    gateBarLines[i].SetPosition(0, leftPt);
                    gateBarLines[i].SetPosition(1, rightPt);
                }

                if (gatePillarLines[i] != null)
                {
                    gatePillarLines[i].SetPosition(0, new Vector3(leftPt.x, touchdownWorldPos.y, leftPt.z));
                    gatePillarLines[i].SetPosition(1, leftPt);
                    gatePillarLines[i].SetPosition(2, rightPt);
                    gatePillarLines[i].SetPosition(3, new Vector3(rightPt.x, touchdownWorldPos.y, rightPt.z));
                }

                if (gateLabels != null && i < gateLabels.Length && gateLabels[i] != null)
                {
                    gateLabels[i].transform.position = gateCenter + new Vector3(0f, 25f, 0f);
                }
            }

            if (glidepathLine != null)
            {
                Vector3 pathDir = (cat1TargetWorldPos - touchdownWorldPos).normalized;
                glidepathLine.SetPosition(0, touchdownWorldPos);
                glidepathLine.SetPosition(1, cat1TargetWorldPos + pathDir * 600f);
            }
        }

        private void UpdateGateVisuals()
        {
            if (gateBarLines == null) return;

            for (int i = 0; i < categories.Length; i++)
            {
                bool isSelected = (i == activeCategoryIndex);
                var cat = categories[i];

                if (gateBarLines[i] != null)
                {
                    Color c = isSelected ? cat.accentColor : new Color(0.40f, 0.48f, 0.58f, inactiveBarAlpha);
                    gateBarLines[i].material.color = c;
                    gateBarLines[i].startWidth = isSelected ? gateBarThickness * 1.5f : gateBarThickness;
                    gateBarLines[i].endWidth = gateBarLines[i].startWidth;
                }

                if (gatePillarLines[i] != null)
                {
                    Color pc = isSelected
                        ? new Color(cat.accentColor.r, cat.accentColor.g, cat.accentColor.b, 0.65f)
                        : new Color(0.3f, 0.35f, 0.45f, 0.15f);
                    gatePillarLines[i].material.color = pc;
                }

                if (gateLabels[i] != null)
                {
                    if (!show3DTexts)
                    {
                        gateLabels[i].gameObject.SetActive(false);
                    }
                    else
                    {
                        var wsCheck = GameObject.Find("Slide06_world_space_images") ?? GameObject.Find("Slide06_World_Space_Images");
                        if (wsCheck != null)
                        {
                            gateLabels[i].gameObject.SetActive(false);
                        }
                        else
                        {
                            gateLabels[i].gameObject.SetActive(true);
                            gateLabels[i].color = isSelected ? cat.accentColor : new Color(0.6f, 0.65f, 0.75f, 0.4f);
                        }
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

        #endregion

        #region Aircraft Positioning & Rotation

        /// <summary>
        /// Positions the aircraft statically at the exact Decision Height gate along the glidepath,
        /// oriented wings-level heading 180° straight down the runway, pitched down along the descent slope.
        /// </summary>
        private void PositionAircraftAtDecisionHeight(int index)
        {
            if (aircraftSlide06 == null || index < 0 || index >= categories.Length) return;

            Vector3 gatePos = GetCategoryWorldPosition(index);
            aircraftSlide06.transform.position = gatePos;

            // Calculate exact pitch angle of the glidepath from Touchdown to CAT 1
            Vector3 delta = cat1TargetWorldPos - touchdownWorldPos;
            float glidepathPitchDeg = (delta.z > 0.1f) ? (Mathf.Atan2(delta.y, delta.z) * Mathf.Rad2Deg) : glidepathAngle;

            // Stabilized wings-level orientation: pitch down along descent, heading 180° down runway
            Quaternion worldRot = Quaternion.Euler(-glidepathPitchDeg, baseApproachHeading, 0f);
            Quaternion modelCorrection = Quaternion.Euler(aircraftEulerOffset);
            aircraftSlide06.transform.rotation = worldRot * modelCorrection;
        }

        private void SyncAvionicsHUD(int index)
        {
            var hud = FindFirstObjectByType<ATPL_AvionicsHUD>();
            if (hud == null || index < 0 || index >= categories.Length) return;

            var cat = categories[index];
            hud.SetRunwayThreshold(touchdownWorldPos);
            if (aircraftSlide06 != null)
            {
                hud.SetActiveAircraft(aircraftSlide06.transform);
            }
            hud.SetDirectNeedles(0f, 0f, false); // Exactly on-centerline and on-glidepath at DH
        }

        #endregion

        #region Update & Side Camera Zoom Control

        private void Update()
        {
            if (!isSlide06Active) return;

            // 1. Live Sizing in Inspector (Scale 500)
            if (aircraftSlide06 != null)
            {
                Vector3 targetScale = (aircraftScaleMultiplier > 0.01f)
                    ? new Vector3(aircraftScaleMultiplier, aircraftScaleMultiplier, aircraftScaleMultiplier)
                    : aircraftScale;
                if (aircraftSlide06.transform.localScale != targetScale)
                {
                    aircraftSlide06.transform.localScale = targetScale;
                }
            }

            // 2. Live Gate & Aircraft updates if Inspector anchors or stepped positions change
            Vector3 steppedHash = ComputeSteppedPositionsHash();
            if (lastCat1Pos != cat1TargetWorldPos || lastTouchdownPos != touchdownWorldPos || lastUseCustomPos != useCustomCategoryPositions || lastSteppedPosHash != steppedHash)
            {
                lastCat1Pos = cat1TargetWorldPos;
                lastTouchdownPos = touchdownWorldPos;
                lastUseCustomPos = useCustomCategoryPositions;
                lastSteppedPosHash = steppedHash;
                UpdateGateTransforms();
                PositionAircraftAtDecisionHeight(activeCategoryIndex);
            }

            // 3. Smooth Fog Transition & Live Tuning
            float desiredDensity = (enableFog && activeCategoryIndex >= 0 && activeCategoryIndex < categories.Length)
                ? categories[activeCategoryIndex].fogDensity * fogDensityMultiplier
                : 0f;

            if (enableFog)
            {
                if (!RenderSettings.fog)
                {
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.Exponential;
                    RenderSettings.fogColor = fogColor;
                }
                if (Mathf.Abs(currentFogDensity - desiredDensity) > 0.00002f)
                {
                    currentFogDensity = Mathf.Lerp(currentFogDensity, desiredDensity, Time.deltaTime * fogTransitionSpeed);
                    RenderSettings.fogDensity = currentFogDensity;
                }
            }
            else
            {
                if (RenderSettings.fog) RenderSettings.fog = false;
            }

            // 3. User Feature: Side View Camera Zoom In/Out via Mouse Scroll Wheel / Touch Pinch
            HandleSideCameraZoom();
        }

        private Vector3 ComputeSteppedPositionsHash()
        {
            Vector3 sum = Vector3.zero;
            if (steppedCategoryPositions != null)
            {
                for (int i = 0; i < steppedCategoryPositions.Length; i++)
                {
                    sum += steppedCategoryPositions[i] * (i + 1);
                }
            }
            return sum;
        }

        private void HandleSideCameraZoom()
        {
            var camCtrl = FindFirstObjectByType<ATPL_CameraController>();
            if (camCtrl == null || camCtrl.CurrentView != ATPLCameraView.SideProfile) return;

            float scroll = Input.mouseScrollDelta.y;

            // Touch pinch zoom support for touchscreens
            if (Input.touchCount == 2)
            {
                Touch t0 = Input.GetTouch(0);
                Touch t1 = Input.GetTouch(1);

                Vector2 prevT0 = t0.position - t0.deltaPosition;
                Vector2 prevT1 = t1.position - t1.deltaPosition;

                float prevMag = (prevT0 - prevT1).magnitude;
                float curMag = (t0.position - t1.position).magnitude;
                scroll = (curMag - prevMag) * 0.02f;
            }

            if (Mathf.Abs(scroll) > 0.01f)
            {
                sideCamZoomOffset += scroll * sideCamZoomSensitivity;
                sideCamZoomOffset = Mathf.Clamp(sideCamZoomOffset, sideCamMinZoom, sideCamMaxZoom);
            }
        }

        private void LateUpdate()
        {
            if (!isSlide06Active) return;

            Camera cam = Camera.main;
            if (cam == null || gateLabels == null) return;

            // Orient 3D gate labels toward the active camera
            for (int i = 0; i < gateLabels.Length; i++)
            {
                if (gateLabels[i] == null) continue;
                Vector3 dir = gateLabels[i].transform.position - cam.transform.position;
                if (dir.sqrMagnitude > 0.001f)
                {
                    gateLabels[i].transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
                }
            }
        }

        #endregion

        #region Camera Views

        public Vector3 GetActiveCockpitViewPosition()
        {
            if (aircraftSlide06 != null)
            {
                // Positioned right ahead of the cockpit windshield looking down the runway into the fog
                Vector3 pos = aircraftSlide06.transform.position;
                return new Vector3(pos.x + cockpitCamLateralOffset, pos.y + cockpitCamHeightOffset, pos.z - cockpitCamForwardAhead);
            }
            return touchdownWorldPos + new Vector3(0f, 50f, 600f);
        }

        public Vector3 GetActiveCockpitViewEuler()
        {
            Vector3 delta = cat1TargetWorldPos - touchdownWorldPos;
            float glidepathPitchDeg = (delta.z > 0.1f) ? (Mathf.Atan2(delta.y, delta.z) * Mathf.Rad2Deg) : glidepathAngle;
            return new Vector3(-glidepathPitchDeg, baseApproachHeading, 0f);
        }

        public Vector3 GetActiveSideViewPosition()
        {
            Quaternion rot = Quaternion.Euler(sideViewEuler);
            // Uses exact world position requested by user: Vector3(-5, 281, -70), plus user scroll/pinch zoom along camera forward
            return sideViewPosition + (rot * Vector3.forward * sideCamZoomOffset);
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

        #region Public Getters for UI

        public PrecisionCategoryConfig GetCategoryConfig(int index)
        {
            if (index >= 0 && index < categories.Length) return categories[index];
            return categories[0];
        }

        #endregion
    }
}

