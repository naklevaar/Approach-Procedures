using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;
using DG.Tweening;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class SequentialPathSetController : MonoBehaviour
{
    public enum PathSegmentType
    {
        Straight,
        Curved
    }

    [System.Serializable]
    public class PathSegment
    {
        [Tooltip("Starting waypoint Transform for this segment (used if manual waypoints are preferred).")]
        public Transform startPoint;

        [Tooltip("Ending waypoint Transform for this segment.")]
        public Transform endPoint;

        [Tooltip("Straight line or Curved Bezier arc between start and end.")]
        public PathSegmentType segmentType = PathSegmentType.Straight;

        [Header("Curve Settings (If Curved)")]
        public Transform curveControlPoint;
        public Vector3 curveOffset = new Vector3(0f, 5f, 0f);
        [Range(4, 60)] public int curveResolution = 24;

        [Header("Slide 10 Leg Configuration")]
        [TextArea(2, 4)]
        [Tooltip("Text displayed on the dedicated UI card for this leg.")]
        public string legUIText = "";

        [Tooltip("3D Text GameObject in the scene for this leg (e.g. 070°, 025°, etc.). Enabled when leg starts.")]
        public GameObject leg3DText;

        [Tooltip("Voice-over AudioClip played for this specific leg.")]
        public AudioClip voiceOverClip;

        [Tooltip("Flight duration in seconds if voiceOverClip is null.")]
        public float defaultDuration = 6.0f;

        public Vector3 GetControlPointPosition()
        {
            if (curveControlPoint != null)
                return curveControlPoint.position;

            if (startPoint != null && endPoint != null)
                return (startPoint.position + endPoint.position) * 0.5f + curveOffset;

            return Vector3.zero;
        }

        public List<Vector3> GetEvaluatedPoints()
        {
            List<Vector3> pts = new List<Vector3>();
            if (startPoint == null || endPoint == null) return pts;

            if (segmentType == PathSegmentType.Straight)
            {
                pts.Add(startPoint.position);
                pts.Add(endPoint.position);
            }
            else
            {
                int steps = Mathf.Max(4, curveResolution);
                Vector3 p0 = startPoint.position;
                Vector3 p1 = GetControlPointPosition();
                Vector3 p2 = endPoint.position;

                for (int i = 0; i <= steps; i++)
                {
                    float t = (float)i / steps;
                    pts.Add(EvaluateQuadraticBezier(p0, p1, p2, t));
                }
            }
            return pts;
        }

        private static Vector3 EvaluateQuadraticBezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
        {
            float u = 1f - t;
            return (u * u * p0) + (2f * u * t * p1) + (t * t * p2);
        }
    }

    [System.Serializable]
    public class PathSet
    {
        public string setName = "Set";

        [Header("UI Button")]
        public Button setButton;

        [Header("Turn UI Image")]
        [Tooltip("UI Image GameObject enabled for this specific turn, and disabled when the next turn button is pressed.")]
        public GameObject turnUIImage;
        [HideInInspector] public GameObject turnUIPanel;

        public GameObject GetTurnImage()
        {
            if (turnUIImage != null) return turnUIImage;
            if (turnUIPanel != null) return turnUIPanel;
            return null;
        }

        [Header("Line Styling")]
        public Color lineColor = new Color(1f, 0.18f, 0.18f, 0.95f); // Red completed
        public Color activeLineColor = new Color(1f, 0.92f, 0.016f, 1f); // Bright Yellow active
        [Min(0.01f)] public float lineWidth = 3.5f;
        [Min(0.1f)] public float drawSpeed = 40f;

        [Header("Dotted Line Settings")]
        public bool isDottedLine = true;
        public Texture2D dotTexture;
        public float dotDensity = 10f;

        [Header("Segments (Legs)")]
        public List<PathSegment> segments = new List<PathSegment>();

        [Header("Events")]
        public UnityEvent OnSetStartDrawing;
        public UnityEvent OnSetFinishedDrawing;

        [HideInInspector] public LineRenderer completedLineRenderer;
        [HideInInspector] public LineRenderer activeLegLineRenderer;
        [HideInInspector] public LineRenderer activeLineRenderer { get => activeLegLineRenderer; set => activeLegLineRenderer = value; }
        [HideInInspector] public Material uniqueCompletedMaterial;
        [HideInInspector] public Material uniqueActiveMaterial;
    }

    [Header("Slide 10 Intro Voice-Over & Buttons")]
    [Tooltip("Intro voice-over played when Slide 10 enters before buttons appear.")]
    public AudioClip introVoiceOverClip;
    [Tooltip("Intro voice-over played when Racetrack button is clicked before flight.")]
    public AudioClip racetrackIntroClip;
    [Tooltip("The GameObject containing the procedure buttons (e.g. Slide02_buttons or Scene_11_buttons).")]
    public GameObject buttonsPanel;

    [Header("Dedicated UI Card Panel")]
    [Tooltip("Parent GameObject 'Scene_11_UI_text_Panel' (auto-found if unassigned).")]
    [SerializeField] private GameObject uiTextPanelParent;
    [Tooltip("Panel UI Image 'UI_Image'.")]
    [SerializeField] private GameObject uiImagePanel;
    [Tooltip("TextMeshProUGUI inside UI_Image.")]
    [SerializeField] private TextMeshProUGUI legDescriptionTMP;
    [Tooltip("Standard UI Text inside UI_Image (fallback).")]
    [SerializeField] private Text legDescriptionText;

    [Header("Flight Accuracy (Code vs Manual Waypoints)")]
    [Tooltip("When true, mathematically computes the exact ICAO course reversals and flight paths according to the TL specifications.")]
    public bool usePreciseProceduralFlight = true;
    public float centerlineX = 581.8f;
    public float flightElevationY = 100.0f;
    public float vorZ = -1769.1f;
    public float reversalStartZ = -2250.0f;
    public float standardTurnRadius = 38.0f;

    [Header("Off-Screen Fly-In Settings")]
    [Tooltip("When true, the aircraft flies in from off-screen before starting the first leg without drawing a line.")]
    public bool flyInFromOffScreen = true;
    [Tooltip("When true, 45°, 80°, and Base Turn arrive from the right side along a smooth curve.")]
    public bool flyInCurvedFromRight = true;
    [Tooltip("Horizontal offset (East/Right) for curved arrival start.")]
    public float flyInRightOffsetX = 380.0f;
    [Tooltip("Northward offset for curved arrival start.")]
    public float flyInNorthOffsetZ = 600.0f;
    [Tooltip("Straight fly-in distance for procedures without curve.")]
    public float flyInDistance = 650.0f;
    [Tooltip("Fly-in arrival duration in seconds.")]
    public float flyInDuration = 3.0f;

    [Header("Base Turn Dimensions")]
    [Tooltip("Outbound divergence angle in degrees for Base Turn.")]
    public float baseTurnAngle = 20.0f;
    [Tooltip("Turn radius in meters for Base Turn.")]
    public float baseTurnRadius = 65.0f;

    [Header("Runway Descent & Landing Settings")]
    public bool landOnRunway = true;
    public float runwayElevationY = 1.8f;
    public float descentStartZ = -1800.0f;
    public float runwayTouchdownZ = -1225.0f;
    public float runwayRolloutEndZ = -1075.0f;

    [Header("Landing Camera Zoom")]
    public bool zoomCameraOnLanding = true;
    public float cameraTransitionDuration = 1.3f;
    public float cameraHoldAfterRollout = 2.0f;

    [Header("General Line Settings")]
    [SerializeField] private Material sharedLineMaterial;
    [SerializeField] private bool hidePreviousSetOnNextClick = true;

    [Header("Navigation & Next Button")]
    [SerializeField] private Button nextButton;

    [Header("Skip Mechanism")]
    [Tooltip("UI Button that skips the Slide 10 intro VO or the current ongoing procedure.")]
    [SerializeField] private Button skipButton;

    [Header("Audio")]
    [SerializeField] private AudioSource voiceOverAudioSource;

    [Header("Aircraft Flight Settings")]
    [SerializeField] private GameObject aircraft;
    [SerializeField] private float aircraftScale = 100f;
    [SerializeField] private float aircraftBaseXRotation = -90f;
    [Range(0f, 60f)] [SerializeField] private float maxBankAngle = 25f;
    [Range(0f, 2f)] [SerializeField] private float bankStrength = 0.6f;
    [SerializeField] private float rotationSmoothSpeed = 12f;

    [Header("Path Sets (4 Procedures)")]
    public List<PathSet> pathSets = new List<PathSet>();

    [Header("Global Completion Event")]
    public UnityEvent OnAllSetsCompleted;

    // Runtime state
    private int currentUnlockedSetIndex = 0;
    private int activeDrawingSetIndex = -1;
    private bool isDrawing = false;
    private Coroutine activeDrawCoroutine = null;
    private Coroutine activeIntroCoroutine = null;
    private Transform linesContainer;
    private Vector3 overviewCamPos;
    private Quaternion overviewCamRot;
    private bool capturedOverviewCam = false;

    private void Awake()
    {
        EnsureReferences();
        ClearAllLines();
    }

    private void OnEnable()
    {
        EnsureReferences();
        ClearAllLines();
        SetupButtonListeners();

        if (Application.isPlaying)
        {
            // 1. Hide buttons beforehand while intro VO plays
            SetButtonsPanelVisible(false);

            // 2. Hide turn UI images and all 3D texts
            DisableAllTurnUIImages();
            DisableAllLeg3DTexts();

            // 3. Start Intro VO Sequence
            if (activeIntroCoroutine != null) StopCoroutine(activeIntroCoroutine);
            activeIntroCoroutine = StartCoroutine(Slide10IntroRoutine());
        }
    }

    private void OnDisable()
    {
        if (Application.isPlaying)
        {
            if (activeDrawCoroutine != null)
            {
                StopCoroutine(activeDrawCoroutine);
                activeDrawCoroutine = null;
            }
            if (activeIntroCoroutine != null)
            {
                StopCoroutine(activeIntroCoroutine);
                activeIntroCoroutine = null;
            }
            if (aircraft != null) aircraft.SetActive(false);
            DisableAllLeg3DTexts();
            DisableAllTurnUIImages();
            isDrawing = false;
            activeDrawingSetIndex = -1;
        }
    }

    private void Start()
    {
        SetupButtonListeners();
        EnsureAudioClipsAssigned();
        EnsureLineMaterial();
    }

    // =========================================================
    // SLIDE 10 INTRO & BUTTON UNLOCKING
    // =========================================================

    private IEnumerator Slide10IntroRoutine()
    {
        SetButtonsPanelVisible(false);
        SetAllButtonsInteractable(false);

        float voDuration = (introVoiceOverClip != null) ? Mathf.Max(1.0f, introVoiceOverClip.length) : 0.6f;

        if (introVoiceOverClip != null && voiceOverAudioSource != null)
        {
            voiceOverAudioSource.Stop();
            voiceOverAudioSource.clip = introVoiceOverClip;
            voiceOverAudioSource.Play();
        }

        // Continually enforce buttons are hidden during the full intro VO
        float elapsed = 0f;
        while (elapsed < voDuration)
        {
            elapsed += Time.deltaTime;
            SetButtonsPanelVisible(false);
            yield return null;
        }

        // Brief 0.25s settling pause
        yield return new WaitForSeconds(0.25f);

        // Capture settled Slide 10 overview camera position!
        if (Camera.main != null)
        {
            overviewCamPos = Camera.main.transform.position;
            overviewCamRot = Camera.main.transform.rotation;
            capturedOverviewCam = true;
        }

        // NOW show buttons panel!
        SetButtonsPanelVisible(true);

        // Unlock Button 1 (45°/180°), keep 2, 3, 4 locked/greyed out
        currentUnlockedSetIndex = Mathf.Max(currentUnlockedSetIndex, 0);
        UpdateButtonInteractableStates();
    }

    public void SetButtonsPanelVisible(bool visible)
    {
        EnsureButtonsPanelReference();
        if (buttonsPanel != null)
        {
            buttonsPanel.SetActive(visible);
        }

        for (int i = 0; i < pathSets.Count; i++)
        {
            if (pathSets[i].setButton != null)
            {
                pathSets[i].setButton.gameObject.SetActive(visible);
                if (pathSets[i].setButton.transform.parent != null)
                {
                    pathSets[i].setButton.transform.parent.gameObject.SetActive(visible);
                }
            }
        }
    }

    private void EnsureButtonsPanelReference()
    {
        if (buttonsPanel == null)
        {
            GameObject go = GameObject.Find("Slide02_buttons");
            if (go == null) go = GameObject.Find("Scene_11_buttons");
            if (go == null) go = GameObject.Find("Scene 11_buttons");

            if (go == null && pathSets.Count > 0 && pathSets[0].setButton != null)
            {
                Transform p = pathSets[0].setButton.transform.parent;
                if (p != null) go = p.gameObject;
            }

            buttonsPanel = go;
        }
    }

    private void SetupButtonListeners()
    {
        for (int i = 0; i < pathSets.Count; i++)
        {
            int index = i;
            if (pathSets[i].setButton != null)
            {
                pathSets[i].setButton.onClick.RemoveAllListeners();
                pathSets[i].setButton.onClick.AddListener(() => TriggerSetDrawing(index));
            }
        }

        EnsureSkipButtonReference();
    }

    private void UpdateButtonInteractableStates()
    {
        for (int i = 0; i < pathSets.Count; i++)
        {
            if (pathSets[i].setButton != null)
            {
                bool canClick = (i <= currentUnlockedSetIndex) && !isDrawing;
                pathSets[i].setButton.interactable = canClick;
            }
        }
    }

    private void SetAllButtonsInteractable(bool interactable)
    {
        for (int i = 0; i < pathSets.Count; i++)
        {
            if (pathSets[i].setButton != null)
            {
                pathSets[i].setButton.interactable = interactable && (i <= currentUnlockedSetIndex);
            }
        }
    }

    // =========================================================
    // DEDICATED UI CARD PANEL
    // =========================================================

    private void EnsureUIPanelReferences()
    {
        if (uiTextPanelParent == null)
        {
            Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == "Scene_11_UI_text_Panel" && all[i].gameObject.scene.IsValid())
                {
                    uiTextPanelParent = all[i].gameObject;
                    break;
                }
            }
        }

        if (uiTextPanelParent != null)
        {
            if (uiImagePanel == null)
            {
                Transform t = uiTextPanelParent.transform.Find("UI_Image");
                if (t != null) uiImagePanel = t.gameObject;
                else uiImagePanel = uiTextPanelParent;
            }

            if (legDescriptionTMP == null)
            {
                if (uiImagePanel != null)
                    legDescriptionTMP = uiImagePanel.GetComponentInChildren<TextMeshProUGUI>(true);
                if (legDescriptionTMP == null && uiTextPanelParent != null)
                    legDescriptionTMP = uiTextPanelParent.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (legDescriptionText == null)
            {
                if (uiImagePanel != null)
                    legDescriptionText = uiImagePanel.GetComponentInChildren<Text>(true);
                if (legDescriptionText == null && uiTextPanelParent != null)
                    legDescriptionText = uiTextPanelParent.GetComponentInChildren<Text>(true);
            }
        }
    }

    public void SetCardText(string content)
    {
        EnsureUIPanelReferences();

        if (uiTextPanelParent != null && !uiTextPanelParent.activeSelf)
            uiTextPanelParent.SetActive(true);

        if (uiImagePanel != null && !uiImagePanel.activeSelf)
            uiImagePanel.SetActive(true);

        if (legDescriptionTMP != null)
        {
            if (!legDescriptionTMP.gameObject.activeSelf)
                legDescriptionTMP.gameObject.SetActive(true);
            legDescriptionTMP.text = content;
        }
        else if (legDescriptionText != null)
        {
            if (!legDescriptionText.gameObject.activeSelf)
                legDescriptionText.gameObject.SetActive(true);
            legDescriptionText.text = content;
        }
    }

    public void HideCard()
    {
        if (uiImagePanel != null)
        {
            uiImagePanel.SetActive(false);
        }
    }

    public void EnableTurnUIImage(PathSet set)
    {
        DisableAllTurnUIImages();

        if (set == null) return;
        GameObject img = set.GetTurnImage();
        if (img != null)
        {
            if (img.transform.parent != null && !img.transform.parent.gameObject.activeSelf)
                img.transform.parent.gameObject.SetActive(true);
            img.SetActive(true);
        }
    }

    public void DisableAllTurnUIImages()
    {
        HideCard();

        for (int i = 0; i < pathSets.Count; i++)
        {
            if (pathSets[i] != null)
            {
                GameObject img = pathSets[i].GetTurnImage();
                if (img != null)
                {
                    img.SetActive(false);
                }
            }
        }
    }

    // =========================================================
    // 3D TEXT LABELS (PER LEG)
    // =========================================================

    public void DisableAllLeg3DTexts()
    {
        for (int s = 0; s < pathSets.Count; s++)
        {
            if (pathSets[s].segments != null)
            {
                for (int l = 0; l < pathSets[s].segments.Count; l++)
                {
                    if (pathSets[s].segments[l].leg3DText != null)
                    {
                        pathSets[s].segments[l].leg3DText.SetActive(false);
                    }
                }
            }
        }
    }

    // =========================================================
    // LINE RENDERING & EXECUTION
    // =========================================================

    public void ClearAllLines()
    {
        EnsureContainer();
        if (linesContainer != null)
        {
            for (int i = 0; i < linesContainer.childCount; i++)
            {
                Transform child = linesContainer.GetChild(i);
                if (child != null)
                {
                    child.gameObject.SetActive(false);
                    LineRenderer lr = child.GetComponent<LineRenderer>();
                    if (lr != null)
                    {
                        lr.positionCount = 0;
                    }
                }
            }
        }
    }

    private void EnsureContainer()
    {
        if (linesContainer == null)
        {
            Transform existing = transform.Find("GeneratedSetLines");
            if (existing == null)
            {
                GameObject go = new GameObject("GeneratedSetLines");
                go.transform.SetParent(transform, false);
                linesContainer = go.transform;
            }
            else
            {
                linesContainer = existing;
            }
        }
    }

    private void EnsureLineMaterial()
    {
        if (sharedLineMaterial == null)
        {
#if UNITY_EDITOR
            sharedLineMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Project Files/Scripts/MY/Shaders/linerenderf.mat");
#endif
        }
    }

    private void EnsureDualLineRenderers(int setIndex, PathSet set)
    {
        EnsureContainer();
        EnsureLineMaterial();

        // 1. Completed Line (Base Red)
        string completedName = $"CompletedLine_{setIndex}_{set.setName}";
        Transform tComp = linesContainer.Find(completedName);
        GameObject goComp = tComp != null ? tComp.gameObject : new GameObject(completedName);
        if (tComp == null) goComp.transform.SetParent(linesContainer, false);

        LineRenderer lrComp = goComp.GetComponent<LineRenderer>();
        if (lrComp == null) lrComp = goComp.AddComponent<LineRenderer>();

        SetupLineRenderer(lrComp, set.lineColor, set.lineWidth, set.isDottedLine, set.dotTexture, set.dotDensity, ref set.uniqueCompletedMaterial);
        set.completedLineRenderer = lrComp;

        // 2. Active Leg Line (Glowing Yellow)
        string activeName = $"ActiveLegLine_{setIndex}_{set.setName}";
        Transform tAct = linesContainer.Find(activeName);
        GameObject goAct = tAct != null ? tAct.gameObject : new GameObject(activeName);
        if (tAct == null) goAct.transform.SetParent(linesContainer, false);

        LineRenderer lrAct = goAct.GetComponent<LineRenderer>();
        if (lrAct == null) lrAct = goAct.AddComponent<LineRenderer>();

        SetupLineRenderer(lrAct, set.activeLineColor, set.lineWidth, set.isDottedLine, set.dotTexture, set.dotDensity, ref set.uniqueActiveMaterial);
        set.activeLegLineRenderer = lrAct;
    }

    private void SetupLineRenderer(LineRenderer lr, Color col, float width, bool isDotted, Texture2D texture, float density, ref Material uniqueMat)
    {
        if (lr == null) return;
        lr.useWorldSpace = true;
        lr.alignment = LineAlignment.View; // Always face camera so line is bold and visible
        lr.startWidth = width;
        lr.endWidth = width;
        lr.widthMultiplier = width;
        lr.numCapVertices = 4;
        lr.numCornerVertices = 4;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;

        if (uniqueMat == null)
        {
            if (sharedLineMaterial != null)
                uniqueMat = new Material(sharedLineMaterial);
            else
            {
                Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                uniqueMat = new Material(s);
            }
        }

        // Apply Color across all possible shader property channels for URP
        uniqueMat.color = col;
        if (uniqueMat.HasProperty("_BaseColor")) uniqueMat.SetColor("_BaseColor", col);
        if (uniqueMat.HasProperty("_Color")) uniqueMat.SetColor("_Color", col);
        if (uniqueMat.HasProperty("_EmissionColor")) uniqueMat.SetColor("_EmissionColor", col);

        if (isDotted && texture != null)
        {
            uniqueMat.mainTexture = texture;
            lr.textureMode = LineTextureMode.Tile;
            uniqueMat.mainTextureScale = new Vector2(density, 1f);
        }
        else
        {
            lr.textureMode = LineTextureMode.Stretch;
        }

        lr.material = uniqueMat;
        lr.startColor = col;
        lr.endColor = col;
    }

    public void TriggerSetDrawing(int setIndex)
    {
        if (setIndex < 0 || setIndex >= pathSets.Count) return;
        if (isDrawing) return;

        // Ensure settled Slide 10 overview camera is captured
        if (Camera.main != null && (!capturedOverviewCam || setIndex == 0))
        {
            overviewCamPos = Camera.main.transform.position;
            overviewCamRot = Camera.main.transform.rotation;
            capturedOverviewCam = true;
        }

        if (activeDrawCoroutine != null)
            StopCoroutine(activeDrawCoroutine);

        activeDrawCoroutine = StartCoroutine(ExecuteProcedureSequence(setIndex));
    }

    private IEnumerator ExecuteProcedureSequence(int setIndex)
    {
        isDrawing = true;
        activeDrawingSetIndex = setIndex;
        PathSet activeSet = pathSets[setIndex];
        SetAllButtonsInteractable(false);

        // Hide all previous lines & turn UI images
        ClearAllLines();
        DisableAllLeg3DTexts();
        DisableAllTurnUIImages();

        // Enable this turn's UI image
        EnableTurnUIImage(activeSet);

        EnsureDualLineRenderers(setIndex, activeSet);

        activeSet.completedLineRenderer.gameObject.SetActive(true);
        activeSet.completedLineRenderer.positionCount = 0;

        activeSet.activeLegLineRenderer.gameObject.SetActive(true);
        activeSet.activeLegLineRenderer.positionCount = 0;

        EnsureAircraft();
        EnsureAudioSource();

        activeSet.OnSetStartDrawing?.Invoke();
        List<Vector3> cumulativeCompletedPoints = new List<Vector3>();

        // Dynamically auto-detect runway world coordinates if moved
        DetectRunwayCoordinates();

        // Get legs: either mathematically precise code curves or manual waypoints
        List<List<Vector3>> allLegPoints = GetProcedureLegsPoints(setIndex, activeSet);

        // Racetrack Intro Preview Sequence (if Racetrack procedure)
        bool isRacetrack = (setIndex == 3) || activeSet.setName.ToLower().Contains("holding") || activeSet.setName.ToLower().Contains("racetrack");
        if (isRacetrack)
        {
            // 1. Hide aircraft
            if (aircraft != null) aircraft.SetActive(false);

            // 2. Show all racetrack lines preview
            List<Vector3> fullPatternPoints = new List<Vector3>();
            for (int l = 0; l < allLegPoints.Count; l++)
            {
                for (int p = 0; p < allLegPoints[l].Count; p++)
                {
                    if (fullPatternPoints.Count == 0 || Vector3.Distance(fullPatternPoints[fullPatternPoints.Count - 1], allLegPoints[l][p]) > 0.001f)
                    {
                        fullPatternPoints.Add(allLegPoints[l][p]);
                    }
                }
            }
            activeSet.completedLineRenderer.positionCount = fullPatternPoints.Count;
            activeSet.completedLineRenderer.SetPositions(fullPatternPoints.ToArray());

            // 3. UI Card Text for Racetrack Intro (fallback if no UI Image assigned)
            if (activeSet.GetTurnImage() == null)
            {
                SetCardText(" A racetrack pattern is similar to a holding pattern but differs in terms of operating speeds and outbound timing. It consists of two parallel legs and two 180° turns.");
            }

            // 4. Play Racetrack Intro VO
            if (racetrackIntroClip != null && voiceOverAudioSource != null)
            {
                voiceOverAudioSource.Stop();
                voiceOverAudioSource.clip = racetrackIntroClip;
                voiceOverAudioSource.Play();
                float introDur = Mathf.Max(1.0f, racetrackIntroClip.length);
                yield return new WaitForSeconds(introDur);
            }
            else
            {
                yield return new WaitForSeconds(6.0f);
            }

            yield return new WaitForSeconds(0.4f);

            // 5. Clear preview line and ensure turn UI image is active
            activeSet.completedLineRenderer.positionCount = 0;
            EnableTurnUIImage(activeSet);
        }

        // Off-Screen Fly-In Sequence (Aircraft flies in plain without lines to join procedure start)
        if (flyInFromOffScreen && allLegPoints.Count > 0 && allLegPoints[0].Count > 0)
        {
            Vector3 flyInEnd = allLegPoints[0][0];
            List<Vector3> flyInTrajectory = new List<Vector3>();

            if (!isRacetrack && flyInCurvedFromRight)
            {
                // Smooth curved arrival entering from the right side off-screen
                Vector3 p0 = new Vector3(flyInEnd.x + flyInRightOffsetX, flightElevationY, flyInEnd.z + flyInNorthOffsetZ);
                Vector3 p1 = new Vector3(flyInEnd.x + flyInRightOffsetX * 0.58f, flightElevationY, flyInEnd.z + flyInNorthOffsetZ * 0.58f);
                Vector3 p2 = new Vector3(flyInEnd.x, flightElevationY, flyInEnd.z + flyInNorthOffsetZ * 0.27f);
                Vector3 p3 = flyInEnd;

                int steps = 36;
                for (int i = 0; i <= steps; i++)
                {
                    float t = (float)i / steps;
                    flyInTrajectory.Add(EvaluateCubicBezier(p0, p1, p2, p3, t));
                }
            }
            else
            {
                // Linear fly-in
                Vector3 flyInStart = isRacetrack
                    ? new Vector3(centerlineX, flightElevationY, flyInEnd.z - flyInDistance)
                    : new Vector3(centerlineX, flightElevationY, flyInEnd.z + flyInDistance);

                flyInTrajectory.Add(flyInStart);
                flyInTrajectory.Add(flyInEnd);
            }

            // Ensure NO line is drawn during fly-in
            activeSet.activeLegLineRenderer.positionCount = 0;
            activeSet.completedLineRenderer.positionCount = 0;

            if (aircraft != null)
            {
                aircraft.SetActive(false); // momentarily deactivate to prevent flash from previous position
                aircraft.transform.position = flyInTrajectory[0];
                Vector3 initDir = (flyInTrajectory[1] - flyInTrajectory[0]).normalized;
                aircraft.transform.rotation = CalculateAircraftRotation(initDir, 0f);
                aircraft.SetActive(true);
            }

            float totalFlyInDist = 0f;
            for (int p = 0; p < flyInTrajectory.Count - 1; p++)
                totalFlyInDist += Vector3.Distance(flyInTrajectory[p], flyInTrajectory[p + 1]);

            float flyInSpeed = Mathf.Max(1.0f, totalFlyInDist / Mathf.Max(0.5f, flyInDuration));
            float currentBank = 0f;

            for (int p = 0; p < flyInTrajectory.Count - 1; p++)
            {
                Vector3 pStart = flyInTrajectory[p];
                Vector3 pEnd = flyInTrajectory[p + 1];
                float segDist = Vector3.Distance(pStart, pEnd);

                if (segDist > 0.0001f)
                {
                    float traveled = 0f;
                    Vector3 segDir = (pEnd - pStart).normalized;

                    while (traveled < segDist)
                    {
                        traveled += flyInSpeed * Time.deltaTime;
                        float t = Mathf.Clamp01(traveled / segDist);
                        Vector3 curPos = Vector3.Lerp(pStart, pEnd, t);

                        if (aircraft != null)
                        {
                            aircraft.transform.position = curPos;

                            // Smooth banking physics along curve
                            int lookAheadIdx = Mathf.Min(flyInTrajectory.Count - 1, p + 2);
                            Vector3 lookAheadDir = (flyInTrajectory[lookAheadIdx] - pEnd).normalized;
                            if (lookAheadDir.sqrMagnitude < 0.0001f) lookAheadDir = segDir;

                            float curYaw = Mathf.Atan2(-segDir.x, -segDir.z) * Mathf.Rad2Deg;
                            float nextYaw = Mathf.Atan2(-lookAheadDir.x, -lookAheadDir.z) * Mathf.Rad2Deg;
                            float yawDiff = Mathf.DeltaAngle(curYaw, nextYaw);

                            float targetBank = Mathf.Clamp(-yawDiff * bankStrength, -maxBankAngle, maxBankAngle);
                            currentBank = Mathf.Lerp(currentBank, targetBank, Time.deltaTime * 6f);

                            Quaternion targetRot = CalculateAircraftRotation(segDir, currentBank);
                            aircraft.transform.rotation = Quaternion.Slerp(aircraft.transform.rotation, targetRot, Time.deltaTime * rotationSmoothSpeed);
                        }

                        yield return null;
                    }

                    if (aircraft != null)
                    {
                        aircraft.transform.position = pEnd;
                    }
                }
            }

            if (aircraft != null)
            {
                aircraft.transform.position = flyInEnd;
                // Align perfectly level with Southbound Leg 1 heading (or North for Racetrack)
                Vector3 finalHeading = isRacetrack ? Vector3.forward : Vector3.back;
                aircraft.transform.rotation = CalculateAircraftRotation(finalHeading, 0f);
            }
        }

        // Sequential Leg-by-Leg Execution
        for (int l = 0; l < allLegPoints.Count; l++)
        {
            List<Vector3> legPoints = allLegPoints[l];
            if (legPoints == null || legPoints.Count < 2) continue;

            PathSegment segConfig = (l < activeSet.segments.Count) ? activeSet.segments[l] : null;

            // 1. UI Text is kept static for the entire turn so slow readers can read all steps at once
            // (individual per-leg text replacements removed per manager specification)

            // 2. Enable 3D Text for this leg
            if (segConfig != null && segConfig.leg3DText != null)
            {
                segConfig.leg3DText.SetActive(true);
            }

            // 3. Play Leg Voice-Over Audio
            float legDuration = (segConfig != null) ? segConfig.defaultDuration : 6.0f;
            if (segConfig != null && segConfig.voiceOverClip != null && voiceOverAudioSource != null)
            {
                voiceOverAudioSource.Stop();
                voiceOverAudioSource.clip = segConfig.voiceOverClip;
                voiceOverAudioSource.Play();
                legDuration = Mathf.Max(1.0f, segConfig.voiceOverClip.length);
            }

            // 4. Calculate dynamic flight speed to finish with VO
            float totalLegDist = 0f;
            for (int p = 0; p < legPoints.Count - 1; p++)
                totalLegDist += Vector3.Distance(legPoints[p], legPoints[p + 1]);

            float dynamicSpeed = Mathf.Max(0.1f, totalLegDist / legDuration);

            // 5. Draw glowing Yellow active line and fly aircraft
            List<Vector3> activeDrawnPoints = new List<Vector3> { legPoints[0] };
            activeSet.activeLegLineRenderer.positionCount = 1;
            activeSet.activeLegLineRenderer.SetPosition(0, legPoints[0]);

            float currentBank = 0f;
            bool isLandingLeg = landOnRunway && (l == allLegPoints.Count - 1);
            bool zoomTriggered = false;

            for (int p = 0; p < legPoints.Count - 1; p++)
            {
                Vector3 pStart = legPoints[p];
                Vector3 pEnd = legPoints[p + 1];
                float segDist = Vector3.Distance(pStart, pEnd);

                if (segDist > 0.0001f)
                {
                    float traveled = 0f;
                    Vector3 segDir = (pEnd - pStart).normalized;

                    activeDrawnPoints.Add(pStart);
                    activeSet.activeLegLineRenderer.positionCount = activeDrawnPoints.Count;

                    // Trigger smooth landing camera framing 2 seconds late into final descent
                    if (isLandingLeg && zoomCameraOnLanding && !zoomTriggered && Camera.main != null && pStart.z >= descentStartZ)
                    {
                        zoomTriggered = true;
                        DOVirtual.DelayedCall(2.0f, () =>
                        {
                            if (Camera.main != null && isDrawing)
                            {
                                Vector3 spotterPos = new Vector3(centerlineX + 35f, runwayElevationY + 18f, runwayTouchdownZ - 50f);
                                Camera.main.transform.DOMove(spotterPos, cameraTransitionDuration).SetEase(Ease.InOutCubic);
                                Camera.main.transform.DOLookAt(new Vector3(centerlineX, runwayElevationY + 2f, runwayTouchdownZ + 80f), cameraTransitionDuration).SetEase(Ease.InOutCubic);
                            }
                        });
                    }

                    while (traveled < segDist)
                    {
                        traveled += dynamicSpeed * Time.deltaTime;
                        float t = Mathf.Clamp01(traveled / segDist);
                        Vector3 currentTip = Vector3.Lerp(pStart, pEnd, t);

                        activeDrawnPoints[activeDrawnPoints.Count - 1] = currentTip;
                        activeSet.activeLegLineRenderer.SetPosition(activeDrawnPoints.Count - 1, currentTip);

                        if (aircraft != null)
                        {
                            aircraft.SetActive(true);
                            aircraft.transform.position = currentTip;

                            // Smooth banking physics
                            int lookAheadIdx = Mathf.Min(legPoints.Count - 1, p + 2);
                            Vector3 lookAheadDir = (legPoints[lookAheadIdx] - pEnd).normalized;
                            if (lookAheadDir.sqrMagnitude < 0.0001f) lookAheadDir = segDir;

                            float currentYaw = Mathf.Atan2(-segDir.x, -segDir.z) * Mathf.Rad2Deg;
                            float futureYaw = Mathf.Atan2(-lookAheadDir.x, -lookAheadDir.z) * Mathf.Rad2Deg;
                            float yawDelta = Mathf.DeltaAngle(currentYaw, futureYaw);

                            float targetBank = Mathf.Clamp(-yawDelta * bankStrength, -maxBankAngle, maxBankAngle);
                            currentBank = Mathf.Lerp(currentBank, targetBank, Time.deltaTime * 6f);

                            Quaternion targetRot = CalculateAircraftRotation(segDir, currentBank);
                            aircraft.transform.rotation = Quaternion.Slerp(aircraft.transform.rotation, targetRot, Time.deltaTime * rotationSmoothSpeed);
                        }

                        yield return null;
                    }

                    activeDrawnPoints[activeDrawnPoints.Count - 1] = pEnd;
                    activeSet.activeLegLineRenderer.SetPosition(activeDrawnPoints.Count - 1, pEnd);

                    if (aircraft != null)
                    {
                        aircraft.transform.position = pEnd;
                    }
                }
            }

            // 6. Leg Complete: Transfer active Yellow points to permanent Red completed line!
            for (int ptIdx = 0; ptIdx < legPoints.Count; ptIdx++)
            {
                if (cumulativeCompletedPoints.Count == 0 || Vector3.Distance(cumulativeCompletedPoints[cumulativeCompletedPoints.Count - 1], legPoints[ptIdx]) > 0.001f)
                {
                    cumulativeCompletedPoints.Add(legPoints[ptIdx]);
                }
            }

            activeSet.completedLineRenderer.positionCount = cumulativeCompletedPoints.Count;
            activeSet.completedLineRenderer.SetPositions(cumulativeCompletedPoints.ToArray());

            // Clear yellow active line for next leg
            activeSet.activeLegLineRenderer.positionCount = 0;

            // Wait if voice-over audio is still finishing
            if (voiceOverAudioSource != null && voiceOverAudioSource.isPlaying)
            {
                while (voiceOverAudioSource.isPlaying)
                    yield return null;
            }

            yield return new WaitForSeconds(0.25f);
        }

        // Return camera to overview if zoomed in for landing
        if (zoomCameraOnLanding && Camera.main != null && capturedOverviewCam)
        {
            yield return new WaitForSeconds(cameraHoldAfterRollout);
            Camera.main.transform.DOMove(overviewCamPos, cameraTransitionDuration).SetEase(Ease.InOutCubic);
            Camera.main.transform.DORotate(overviewCamRot.eulerAngles, cameraTransitionDuration).SetEase(Ease.InOutCubic);
            yield return new WaitForSeconds(cameraTransitionDuration);
        }

        // Procedure Set Complete!
        activeSet.OnSetFinishedDrawing?.Invoke();

        // Unlock next procedure button
        if (setIndex == currentUnlockedSetIndex)
        {
            currentUnlockedSetIndex++;
        }

        isDrawing = false;
        activeDrawingSetIndex = -1;
        UpdateButtonInteractableStates();

        // Check if all procedures completed
        if (currentUnlockedSetIndex >= pathSets.Count)
        {
            OnAllSetsCompleted?.Invoke();
            UnlockNextButton();
        }
    }

    // =========================================================
    // SKIP MECHANISM
    // =========================================================

    private void EnsureSkipButtonReference()
    {
        if (skipButton == null)
        {
            Button[] allButtons = Resources.FindObjectsOfTypeAll<Button>();
            for (int i = 0; i < allButtons.Length; i++)
            {
                if (!allButtons[i].gameObject.scene.IsValid()) continue;
                string bName = allButtons[i].name.ToLower();
                if (bName == "skip" || bName == "skip_button" || bName == "skipbutton" || bName == "btn_skip" || bName.Contains("skip"))
                {
                    skipButton = allButtons[i];
                    break;
                }
            }
        }

        if (skipButton != null)
        {
            skipButton.onClick.RemoveListener(SkipCurrentSequence);
            skipButton.onClick.AddListener(SkipCurrentSequence);
        }
    }

    public void SkipCurrentSequence()
    {
        // 1. Skip Intro VO sequence if intro is currently running
        if (activeIntroCoroutine != null || (voiceOverAudioSource != null && voiceOverAudioSource.isPlaying && !isDrawing))
        {
            if (activeIntroCoroutine != null)
            {
                StopCoroutine(activeIntroCoroutine);
                activeIntroCoroutine = null;
            }

            if (voiceOverAudioSource != null)
            {
                voiceOverAudioSource.Stop();
            }

            // Capture overview camera position if not already captured
            if (Camera.main != null && !capturedOverviewCam)
            {
                overviewCamPos = Camera.main.transform.position;
                overviewCamRot = Camera.main.transform.rotation;
                capturedOverviewCam = true;
            }

            // Immediately display buttons panel and unlock Button 1 (45°)
            SetButtonsPanelVisible(true);
            currentUnlockedSetIndex = Mathf.Max(currentUnlockedSetIndex, 0);
            UpdateButtonInteractableStates();

            // Clear any active lines and disable turn UI images
            ClearAllLines();
            DisableAllLeg3DTexts();
            DisableAllTurnUIImages();
            return;
        }

        // 2. Skip current turn sequence if drawing/flight is in progress
        if (isDrawing && activeDrawingSetIndex >= 0 && activeDrawingSetIndex < pathSets.Count)
        {
            int setIndex = activeDrawingSetIndex;
            PathSet activeSet = pathSets[setIndex];

            // Stop drawing coroutine and active audio VO
            if (activeDrawCoroutine != null)
            {
                StopCoroutine(activeDrawCoroutine);
                activeDrawCoroutine = null;
            }

            if (voiceOverAudioSource != null)
            {
                voiceOverAudioSource.Stop();
            }

            // Kill camera tweens and ensure camera stays where it was (overview position)
            if (Camera.main != null)
            {
                Camera.main.transform.DOKill();
                if (capturedOverviewCam)
                {
                    Camera.main.transform.position = overviewCamPos;
                    Camera.main.transform.rotation = overviewCamRot;
                }
            }

            // Ensure runway coordinates and line renderers exist
            DetectRunwayCoordinates();
            EnsureDualLineRenderers(setIndex, activeSet);

            // Directly show all lines for this procedure in permanent red
            List<List<Vector3>> allLegPoints = GetProcedureLegsPoints(setIndex, activeSet);
            List<Vector3> fullPatternPoints = new List<Vector3>();
            for (int l = 0; l < allLegPoints.Count; l++)
            {
                for (int p = 0; p < allLegPoints[l].Count; p++)
                {
                    if (fullPatternPoints.Count == 0 || Vector3.Distance(fullPatternPoints[fullPatternPoints.Count - 1], allLegPoints[l][p]) > 0.001f)
                    {
                        fullPatternPoints.Add(allLegPoints[l][p]);
                    }
                }
            }

            activeSet.completedLineRenderer.gameObject.SetActive(true);
            activeSet.completedLineRenderer.positionCount = fullPatternPoints.Count;
            activeSet.completedLineRenderer.SetPositions(fullPatternPoints.ToArray());

            activeSet.activeLegLineRenderer.gameObject.SetActive(true);
            activeSet.activeLegLineRenderer.positionCount = 0;

            // Position aircraft as already landed at runway rollout end
            EnsureAircraft();
            if (aircraft != null)
            {
                Vector3 finalLandedPos = new Vector3(centerlineX, runwayElevationY, runwayRolloutEndZ);
                aircraft.transform.position = finalLandedPos;
                aircraft.transform.rotation = CalculateAircraftRotation(Vector3.forward, 0f);
                aircraft.SetActive(true);
            }

            // Enable all 3D texts for this turn
            if (activeSet.segments != null)
            {
                for (int s = 0; s < activeSet.segments.Count; s++)
                {
                    if (activeSet.segments[s].leg3DText != null)
                    {
                        activeSet.segments[s].leg3DText.SetActive(true);
                    }
                }
            }

            // Ensure this turn's UI image remains enabled
            EnableTurnUIImage(activeSet);

            // Unlock next procedure button
            if (setIndex == currentUnlockedSetIndex)
            {
                currentUnlockedSetIndex++;
            }

            isDrawing = false;
            activeDrawingSetIndex = -1;
            UpdateButtonInteractableStates();

            activeSet.OnSetFinishedDrawing?.Invoke();

            // If all procedures completed, trigger completion event and unlock next button
            if (currentUnlockedSetIndex >= pathSets.Count)
            {
                OnAllSetsCompleted?.Invoke();
                UnlockNextButton();
            }
        }
    }

    private Quaternion CalculateAircraftRotation(Vector3 forwardDir, float bankAngle)
    {
        if (forwardDir.sqrMagnitude < 0.0001f) forwardDir = Vector3.forward;
        Quaternion lookRot = Quaternion.LookRotation(forwardDir, Vector3.up);
        Quaternion bankRot = Quaternion.AngleAxis(bankAngle, forwardDir);
        Quaternion baseRot = Quaternion.Euler(aircraftBaseXRotation, 0f, 0f);
        return bankRot * lookRot * baseRot;
    }

    private static Vector3 EvaluateCubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float u = 1f - t;
        float tt = t * t;
        float uu = u * u;
        float uuu = uu * u;
        float ttt = tt * t;
        return (uuu * p0) + (3f * uu * t * p1) + (3f * u * tt * p2) + (ttt * p3);
    }

    private void UnlockNextButton()
    {
        if (nextButton != null)
        {
            nextButton.interactable = true;
            nextButton.gameObject.SetActive(true);
        }

        var tutUI = FindFirstObjectByType<TutorialFramework.RuntimeComponents.TutorialUIManager>();
        if (tutUI != null) tutUI.SetNextButtonState(true);

        var navUI = FindFirstObjectByType<TutorialFramework.RuntimeComponents.SlideNavigationUI>();
        if (navUI != null) navUI.SetNextButtonState(true);
    }

    // =========================================================
    // DYNAMIC RUNWAY DETECTION
    // =========================================================

    private void DetectRunwayCoordinates()
    {
        // Enforce the first right runway coordinates (+10 units right)
        centerlineX = 581.8f;
        flightElevationY = 100.0f;
        vorZ = -1769.1f;
        reversalStartZ = -2250.0f;
        standardTurnRadius = 38.0f;

        landOnRunway = true;
        runwayElevationY = 1.8f;
        descentStartZ = -1800.0f;
        runwayTouchdownZ = -1225.0f; // pushed 225 units ahead onto runway
        runwayRolloutEndZ = -1075.0f;
    }

    // =========================================================
    // MATHEMATICALLY PRECISE FLIGHT PATHS & LANDING
    // =========================================================

    private List<List<Vector3>> GetProcedureLegsPoints(int setIndex, PathSet set)
    {
        if (!usePreciseProceduralFlight)
        {
            List<List<Vector3>> manualLegs = new List<List<Vector3>>();
            for (int i = 0; i < set.segments.Count; i++)
                manualLegs.Add(set.segments[i].GetEvaluatedPoints());
            return manualLegs;
        }

        switch (setIndex)
        {
            case 0: return GenerateLegs45_180();
            case 1: return GenerateLegs80_260();
            case 2: return GenerateLegsBaseTurn();
            case 3: return GenerateLegsRacetrack();
            default:
                List<List<Vector3>> fallback = new List<List<Vector3>>();
                for (int i = 0; i < set.segments.Count; i++)
                    fallback.Add(set.segments[i].GetEvaluatedPoints());
                return fallback;
        }
    }

    private List<List<Vector3>> GenerateLegs45_180()
    {
        List<List<Vector3>> legs = new List<List<Vector3>>();
        float X0 = centerlineX;
        float Y = flightElevationY;
        float R = standardTurnRadius;

        // Leg 1: Outbound along designated course (here, 070°)
        List<Vector3> leg1 = new List<Vector3>
        {
            new Vector3(X0, Y, vorZ),
            new Vector3(X0, Y, reversalStartZ)
        };
        legs.Add(leg1);

        // Leg 2: Turns to prescribed side by 45° (here, 025°) and continues for 1 minute (timed)
        List<Vector3> leg2 = new List<Vector3>();
        Vector3 C1 = new Vector3(X0 - R, Y, reversalStartZ);
        for (int i = 0; i <= 15; i++)
        {
            float ang = (-45f * i / 15f) * Mathf.Deg2Rad;
            leg2.Add(new Vector3(C1.x + R * Mathf.Cos(ang), Y, C1.z + R * Mathf.Sin(ang)));
        }
        Vector3 P1 = leg2[leg2.Count - 1];
        Vector3 dir1 = new Vector3(-Mathf.Sqrt(0.5f), 0, -Mathf.Sqrt(0.5f));
        float L1 = 110f;
        Vector3 P2 = P1 + dir1 * L1;
        leg2.Add(P2);
        legs.Add(leg2);

        // Leg 3: Executes a 180° turn (here, 205°) in the OPPOSITE (LEFT) direction to intercept inbound course
        List<Vector3> leg3 = new List<Vector3>();
        Vector3 normLeft = new Vector3(Mathf.Sqrt(0.5f), 0, -Mathf.Sqrt(0.5f));
        Vector3 C2 = P2 + normLeft * R;
        for (int i = 0; i <= 24; i++)
        {
            float ang = (135f + 180f * i / 24f) * Mathf.Deg2Rad;
            leg3.Add(new Vector3(C2.x + R * Mathf.Cos(ang), Y, C2.z + R * Mathf.Sin(ang)));
        }
        Vector3 P3 = leg3[leg3.Count - 1];
        Vector3 dir3 = new Vector3(Mathf.Sqrt(0.5f), 0, Mathf.Sqrt(0.5f));
        float targetX = (X0 - R) + R * Mathf.Sqrt(0.5f);
        float L2 = Mathf.Max(10f, (targetX - P3.x) / Mathf.Sqrt(0.5f));
        Vector3 P4 = P3 + dir3 * L2;
        leg3.Add(P4);
        legs.Add(leg3);

        // Leg 4: Establish on final approach course (here, 250°) turning LEFT and LAND ON RUNWAY!
        List<Vector3> leg4 = new List<Vector3>();
        Vector3 C3 = new Vector3(X0 - R, Y, P4.z - R * Mathf.Sin(-45f * Mathf.Deg2Rad));
        for (int i = 0; i <= 15; i++)
        {
            float ang = (-45f + 45f * i / 15f) * Mathf.Deg2Rad;
            leg4.Add(new Vector3(C3.x + R * Mathf.Cos(ang), Y, C3.z + R * Mathf.Sin(ang)));
        }

        if (landOnRunway)
        {
            // Glideslope descent towards touchdown on runway
            Vector3 finalEntry = leg4[leg4.Count - 1];
            float startZ = Mathf.Min(finalEntry.z, descentStartZ);
            leg4.Add(new Vector3(X0, Y, startZ));

            int descentSteps = 24;
            for (int i = 1; i <= descentSteps; i++)
            {
                float t = (float)i / descentSteps;
                float z = Mathf.Lerp(startZ, runwayTouchdownZ, t);
                float y = Mathf.Lerp(Y, runwayElevationY, t);
                leg4.Add(new Vector3(X0, y, z));
            }

            // Runway Rollout
            leg4.Add(new Vector3(X0, runwayElevationY, runwayRolloutEndZ));
        }
        else
        {
            leg4.Add(new Vector3(X0, Y, vorZ));
        }

        legs.Add(leg4);
        return legs;
    }

    private List<List<Vector3>> GenerateLegs80_260()
    {
        List<List<Vector3>> legs = new List<List<Vector3>>();
        float X0 = centerlineX;
        float Y = flightElevationY;
        float R1 = 45f;
        float cos80 = Mathf.Cos(80f * Mathf.Deg2Rad);
        float R2 = R1 * (1f - cos80) / (1f + cos80);

        // Leg 1: Outbound straight leg from fix
        legs.Add(new List<Vector3>
        {
            new Vector3(X0, Y, vorZ),
            new Vector3(X0, Y, reversalStartZ)
        });

        // Leg 2: 80° turn to indicated side
        List<Vector3> leg2 = new List<Vector3>();
        Vector3 C1 = new Vector3(X0 - R1, Y, reversalStartZ);
        for (int i = 0; i <= 20; i++)
        {
            float ang = (-80f * i / 20f) * Mathf.Deg2Rad;
            leg2.Add(new Vector3(C1.x + R1 * Mathf.Cos(ang), Y, C1.z + R1 * Mathf.Sin(ang)));
        }
        legs.Add(leg2);

        // Leg 3: 260° reversal turn
        List<Vector3> leg3 = new List<Vector3>();
        Vector3 C2 = new Vector3(C1.x + (R1 + R2) * Mathf.Cos(-80f * Mathf.Deg2Rad), Y, C1.z + (R1 + R2) * Mathf.Sin(-80f * Mathf.Deg2Rad));
        for (int i = 0; i <= 36; i++)
        {
            float ang = (100f + 260f * i / 36f) * Mathf.Deg2Rad;
            leg3.Add(new Vector3(C2.x + R2 * Mathf.Cos(ang), Y, C2.z + R2 * Mathf.Sin(ang)));
        }
        legs.Add(leg3);

        // Leg 4: Inbound final intercept & landing
        List<Vector3> leg4 = new List<Vector3>();
        if (landOnRunway)
        {
            leg4.Add(new Vector3(X0, Y, C2.z));
            float startZ = Mathf.Min(C2.z, descentStartZ);
            if (C2.z < startZ)
            {
                leg4.Add(new Vector3(X0, Y, startZ));
            }
            int steps = 24;
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                float z = Mathf.Lerp(startZ, runwayTouchdownZ, t);
                float y = Mathf.Lerp(Y, runwayElevationY, t);
                leg4.Add(new Vector3(X0, y, z));
            }
            leg4.Add(new Vector3(X0, runwayElevationY, runwayRolloutEndZ));
        }
        else
        {
            leg4.Add(new Vector3(X0, Y, C2.z));
            leg4.Add(new Vector3(X0, Y, vorZ));
        }
        legs.Add(leg4);

        return legs;
    }

    private List<List<Vector3>> GenerateLegsBaseTurn()
    {
        List<List<Vector3>> legs = new List<List<Vector3>>();
        float X0 = centerlineX;
        float Y = flightElevationY;
        float theta = baseTurnAngle * Mathf.Deg2Rad;
        float R = baseTurnRadius;
        float L = R * (1f + Mathf.Cos(theta)) / Mathf.Sin(theta);

        // Leg 1: Outbound track diverging from the fix on designated course (here, 110°)
        Vector3 dir = new Vector3(-Mathf.Sin(theta), 0f, -Mathf.Cos(theta));
        Vector3 pStart = new Vector3(X0, Y, vorZ);
        Vector3 pEnd = pStart + dir * L;
        legs.Add(new List<Vector3> { pStart, pEnd });

        // Leg 2: Rate one teardrop turn towards inbound course/final approach course (here, 250°) while maintaining altitude (untimed)
        List<Vector3> leg2 = new List<Vector3>();
        Vector3 C = new Vector3(X0 - R, Y, pEnd.z - R * Mathf.Sin(theta));
        float startAng = (180f - baseTurnAngle) * Mathf.Deg2Rad;
        float endAng = 360f * Mathf.Deg2Rad;
        int turnSteps = 30;
        for (int i = 0; i <= turnSteps; i++)
        {
            float ang = Mathf.Lerp(startAng, endAng, (float)i / turnSteps);
            leg2.Add(new Vector3(C.x + R * Mathf.Cos(ang), Y, C.z + R * Mathf.Sin(ang)));
        }
        legs.Add(leg2);

        // Leg 3: Final approach interception, glideslope descent, touchdown on runway, rollout to stop
        List<Vector3> leg3 = new List<Vector3>();
        Vector3 rolloutPt = leg2[leg2.Count - 1]; // Exactly (X0, Y, C.z)
        leg3.Add(rolloutPt);

        if (landOnRunway)
        {
            float startZ = Mathf.Min(rolloutPt.z, descentStartZ);
            if (rolloutPt.z < startZ)
            {
                leg3.Add(new Vector3(X0, Y, startZ));
            }

            int descentSteps = 24;
            for (int i = 1; i <= descentSteps; i++)
            {
                float t = (float)i / descentSteps;
                float z = Mathf.Lerp(startZ, runwayTouchdownZ, t);
                float y = Mathf.Lerp(Y, runwayElevationY, t);
                leg3.Add(new Vector3(X0, y, z));
            }

            // Runway Rollout to full stop
            leg3.Add(new Vector3(X0, runwayElevationY, runwayRolloutEndZ));
        }
        else
        {
            leg3.Add(new Vector3(X0, Y, vorZ));
        }
        legs.Add(leg3);

        return legs;
    }

    private List<List<Vector3>> GenerateLegsRacetrack()
    {
        List<List<Vector3>> legs = new List<List<Vector3>>();
        float X0 = centerlineX;
        float Y = flightElevationY;
        float R = standardTurnRadius;

        // Leg 1: Inbound along track towards runway, then 180° right turn over fix
        List<Vector3> leg1 = new List<Vector3>();
        leg1.Add(new Vector3(X0, Y, reversalStartZ));
        leg1.Add(new Vector3(X0, Y, vorZ));

        Vector3 C1 = new Vector3(X0 + R, Y, vorZ);
        int turnSteps = 24;
        for (int i = 0; i <= turnSteps; i++)
        {
            float ang = (180f - 180f * (float)i / turnSteps) * Mathf.Deg2Rad;
            leg1.Add(new Vector3(C1.x + R * Mathf.Cos(ang), Y, C1.z + R * Mathf.Sin(ang)));
        }
        legs.Add(leg1);

        // Leg 2: Parallel outbound straight leg
        Vector3 pOutStart = leg1[leg1.Count - 1]; // (X0 + 2R, Y, vorZ)
        Vector3 pOutEnd = new Vector3(pOutStart.x, Y, reversalStartZ);
        legs.Add(new List<Vector3> { pOutStart, pOutEnd });

        // Leg 3: 180° turn back to intercept final approach course (landing line)
        List<Vector3> leg3 = new List<Vector3>();
        Vector3 C2 = new Vector3(X0 + R, Y, reversalStartZ);
        for (int i = 0; i <= turnSteps; i++)
        {
            float ang = (-180f * (float)i / turnSteps) * Mathf.Deg2Rad;
            leg3.Add(new Vector3(C2.x + R * Mathf.Cos(ang), Y, C2.z + R * Mathf.Sin(ang)));
        }
        legs.Add(leg3);

        // Leg 4: Establish on final approach course, glideslope descent, touchdown and rollout
        List<Vector3> leg4 = new List<Vector3>();
        Vector3 inPt = leg3[leg3.Count - 1]; // Exactly (X0, Y, reversalStartZ)
        leg4.Add(inPt);

        if (landOnRunway)
        {
            float startZ = Mathf.Min(inPt.z, descentStartZ);
            if (inPt.z < startZ)
            {
                leg4.Add(new Vector3(X0, Y, startZ));
            }

            int descentSteps = 24;
            for (int i = 1; i <= descentSteps; i++)
            {
                float t = (float)i / descentSteps;
                float z = Mathf.Lerp(startZ, runwayTouchdownZ, t);
                float y = Mathf.Lerp(Y, runwayElevationY, t);
                leg4.Add(new Vector3(X0, y, z));
            }

            // Runway Rollout to full stop
            leg4.Add(new Vector3(X0, runwayElevationY, runwayRolloutEndZ));
        }
        else
        {
            leg4.Add(new Vector3(X0, Y, vorZ));
        }
        legs.Add(leg4);

        return legs;
    }

    // =========================================================
    // INITIALIZATION & AUDIO FALLBACKS
    // =========================================================

    private void EnsureReferences()
    {
        EnsureContainer();
        EnsureAircraft();
        EnsureAudioSource();
        EnsureUIPanelReferences();
        EnsureButtonsPanelReference();
        EnsureAudioClipsAssigned();
        EnsureLineMaterial();
    }

    private void EnsureAudioSource()
    {
        if (voiceOverAudioSource == null)
        {
            voiceOverAudioSource = GetComponent<AudioSource>();
            if (voiceOverAudioSource == null)
            {
                voiceOverAudioSource = gameObject.AddComponent<AudioSource>();
                voiceOverAudioSource.playOnAwake = false;
            }
        }
    }

    private void EnsureAircraft()
    {
        if (aircraft == null)
        {
            Transform t = transform.Find("Tie");
            if (t != null) aircraft = t.gameObject;
        }

        if (aircraft != null)
        {
            aircraft.transform.localScale = Vector3.one * aircraftScale;
        }
    }

    private void EnsureAudioClipsAssigned()
    {
#if UNITY_EDITOR
        bool changed = false;

        // Auto-assign intro VO if missing
        if (introVoiceOverClip == null)
        {
            AudioClip intro = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Project Files/Audio_clips/Slide10.mp3");
            if (intro != null)
            {
                introVoiceOverClip = intro;
                changed = true;
            }
        }

        // Auto-assign 45/180 clips and texts if set 0 has 4 segments
        if (pathSets.Count > 0)
        {
            string[] audioPaths = new string[]
            {
                "Assets/Project Files/Audio_clips/Slide_10/45_1.mp3",
                "Assets/Project Files/Audio_clips/Slide_10/45_2.mp3",
                "Assets/Project Files/Audio_clips/Slide_10/45_3.mp3",
                "Assets/Project Files/Audio_clips/Slide_10/45_4.mp3"
            };

            string[] bulletTexts = new string[]
            {
                " A/C flies outbound on designated course (here, 070°)",
                " Turns to the prescribed side by 45° (here, 025°) and continues for 1 minute (timed procedure).",
                " Executes a 180° turn (here, 205°) to intercept inbound course.",
                " This is essential for establishing on final approach course (here, 250°)"
            };

            while (pathSets[0].segments.Count < 4)
            {
                pathSets[0].segments.Add(new PathSegment());
                changed = true;
            }

            for (int s = 0; s < 4; s++)
            {
                PathSegment seg = pathSets[0].segments[s];
                if (seg.voiceOverClip == null)
                {
                    AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPaths[s]);
                    if (clip != null)
                    {
                        seg.voiceOverClip = clip;
                        changed = true;
                    }
                }
                if (string.IsNullOrEmpty(seg.legUIText))
                {
                    seg.legUIText = bulletTexts[s];
                    changed = true;
                }
            }
        }

        // Auto-assign 80/260 clips and texts if set 1 exists
        if (pathSets.Count > 1)
        {
            string[] audioPaths80 = new string[]
            {
                "Assets/Project Files/Audio_clips/Slide_10/80_1.mp3",
                "Assets/Project Files/Audio_clips/Slide_10/80_2.mp3",
                "Assets/Project Files/Audio_clips/Slide_10/80_3.mp3",
                "Assets/Project Files/Audio_clips/Slide_10/80_4.mp3"
            };

            string[] bulletTexts80 = new string[]
            {
                " A/C flies outbound on designated course (070°)",
                " Turns to the prescribed side by 80° (here, 350°)",
                " On reaching wings level, immediately initiates a turn of 260° in the opposite direction (250°) to intercept the inbound course. (Untimed procedure)",
                " This is used to quickly establish on the final approach course (here, 250°)"
            };

            while (pathSets[1].segments.Count < 4)
            {
                pathSets[1].segments.Add(new PathSegment());
                changed = true;
            }

            for (int s = 0; s < 4; s++)
            {
                PathSegment seg = pathSets[1].segments[s];
                if (seg.voiceOverClip == null)
                {
                    AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPaths80[s]);
                    if (clip != null)
                    {
                        seg.voiceOverClip = clip;
                        changed = true;
                    }
                }
                if (string.IsNullOrEmpty(seg.legUIText))
                {
                    seg.legUIText = bulletTexts80[s];
                    changed = true;
                }
            }
        }

        // Auto-assign Base turn clips and texts if set 2 exists
        if (pathSets.Count > 2)
        {
            string[] audioPathsBase = new string[]
            {
                "Assets/Project Files/Audio_clips/Slide_10/Base_1.mp3",
                "Assets/Project Files/Audio_clips/Slide_10/Base_2.mp3",
                "Assets/Project Files/Audio_clips/Slide_10/Base_3.mp3"
            };

            string[] bulletTextsBase = new string[]
            {
                " A/C flies outbound on designated course (here, 110°)",
                " Turns towards the inbound course or final approach course (here, 250°) while maintaining altitude. (untimed)",
                " On interception, the aircraft is configured for landing and the approach is flown as per the published gradient."
            };

            while (pathSets[2].segments.Count < 3)
            {
                pathSets[2].segments.Add(new PathSegment());
                changed = true;
            }

            for (int s = 0; s < 3; s++)
            {
                PathSegment seg = pathSets[2].segments[s];
                if (seg.voiceOverClip == null)
                {
                    AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPathsBase[s]);
                    if (clip != null)
                    {
                        seg.voiceOverClip = clip;
                        changed = true;
                    }
                }
                if (string.IsNullOrEmpty(seg.legUIText))
                {
                    seg.legUIText = bulletTextsBase[s];
                    changed = true;
                }
            }
        }

        // Auto-assign Racetrack intro VO if missing
        if (racetrackIntroClip == null)
        {
            AudioClip rtIntro = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Project Files/Audio_clips/Slide_10/Racetrack_intro.mp3");
            if (rtIntro != null)
            {
                racetrackIntroClip = rtIntro;
                changed = true;
            }
        }

        // Auto-assign Racetrack clips and texts if set 3 exists
        if (pathSets.Count > 3)
        {
            string[] audioPathsRace = new string[]
            {
                "Assets/Project Files/Audio_clips/Slide_10/Racetrack_1.mp3",
                "Assets/Project Files/Audio_clips/Slide_10/Racetrack_2.mp3",
                "Assets/Project Files/Audio_clips/Slide_10/Racetrack_3.mp3",
                "Assets/Project Files/Audio_clips/Slide_10/Racetrack_4.mp3"
            };

            string[] bulletTextsRace = new string[]
            {
                " Aircraft flies inbound towards the fix (here, 250°) and initiates right turn of 180° (here, 070°)",
                " Follows outbound track (070°) for 1 minute.",
                " Turns right by 180° to intercept final approach course (here, 250°)",
                " Primarily used for sequencing aircraft for landing."
            };

            while (pathSets[3].segments.Count < 4)
            {
                pathSets[3].segments.Add(new PathSegment());
                changed = true;
            }

            for (int s = 0; s < 4; s++)
            {
                PathSegment seg = pathSets[3].segments[s];
                if (seg.voiceOverClip == null)
                {
                    AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPathsRace[s]);
                    if (clip != null)
                    {
                        seg.voiceOverClip = clip;
                        changed = true;
                    }
                }
                if (string.IsNullOrEmpty(seg.legUIText))
                {
                    seg.legUIText = bulletTextsRace[s];
                    changed = true;
                }
            }
        }

        if (changed)
        {
            EditorUtility.SetDirty(this);
        }
#endif
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(SequentialPathSetController))]
public class SequentialPathSetControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        SequentialPathSetController controller = (SequentialPathSetController)target;
        GUILayout.Space(10);

        if (GUILayout.Button("Auto-Assign Audio Clips & Default Texts"))
        {
            System.Reflection.MethodInfo mi = typeof(SequentialPathSetController).GetMethod("EnsureAudioClipsAssigned", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (mi != null) mi.Invoke(controller, null);
        }

        if (GUILayout.Button("Clear All Drawn Lines"))
        {
            controller.ClearAllLines();
        }
    }
}
#endif