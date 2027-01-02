const fs = require('fs');

const code = `using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class MissedApproachFlightController : MonoBehaviour
{
    [System.Serializable]
    public class PathSegmentStyle
    {
        public string segmentName = "Segment";
        [Tooltip("Color of this specific path segment (Point i to Point i+1).")]
        public Color segmentColor = Color.white;
        [Tooltip("Show an arrowhead at the end of this segment.")]
        public bool showArrowAtEnd = true;
    }

    [System.Serializable]
    public class FlightPhase
    {
        [Header("Phase Identification")]
        public string phaseName = "Phase";
        [Tooltip("Waypoint index along pathWaypoints where the aircraft stops at the end of this phase.")]
        public int targetWaypointIndex = 1;

        [Header("Phase Aircraft Rotation")]
        [Tooltip("Specific Euler rotation (X, Y, Z) for the aircraft during this phase.")]
        public Vector3 phaseRotationEuler = Vector3.zero;
        [Tooltip("If true, snaps to this phase's rotation immediately when the phase starts.")]
        public bool snapRotationOnPhaseStart = false;

        [Header("Phase Visual Label (Image / Card / Text)")]
        [Tooltip("Visual label/image activated immediately when this phase button is clicked.")]
        public GameObject phaseLabelObject;

        [Header("Vertical Clearance Line (Aircraft -> Bottom Point)")]
        public bool drawVerticalLineOnArrival = false;
        public Transform bottomGroundPoint;
        public bool startLineFromAircraft = true;
        public Color verticalLineColor = Color.white;
        [Tooltip("3D text or label object activated after the vertical clearance line finishes drawing.")]
        public GameObject clearanceLabelObject;

        [Header("Button & Dropdown Panel")]
        public Button phaseButton;
        public CanvasGroup dropdownPanel;
        public TMP_Text contentText;
        [TextArea(3, 8)]
        public string typewriterText = "Phase explanation goes here...";

        [Header("Phase Voice Overs")]
        public List<AudioClip> voiceOverClips = new List<AudioClip>();

        [HideInInspector] public Vector3 originalButtonScale;
    }

    [Header("Aircraft & Waypoints")]
    [SerializeField] private Transform aircraft;
    [SerializeField] private LineRenderer pathLineRenderer;
    [SerializeField] private List<Transform> pathWaypoints = new List<Transform>();

    [Header("Aircraft Scaling")]
    [SerializeField] private float aircraftScale = 100f;
    [SerializeField] private bool enforceAircraftScale = true;

    [Header("Line Renderer & Arrow Styling")]
    [SerializeField] private Material lineMaterial;
    [SerializeField, Min(0.01f)] private float pathLineWidth = 0.35f;
    [SerializeField, Min(0.05f)] private float arrowLength = 1.8f;
    [SerializeField, Min(0.05f)] private float arrowWingWidth = 1.0f;
    [SerializeField] private List<PathSegmentStyle> segmentStyles = new List<PathSegmentStyle>();

    [Header("Vertical Clearance Line Settings")]
    [SerializeField] private Material verticalLineMaterial;
    [Tooltip("Width of the vertical dotted ground clearance lines.")]
    [SerializeField, Min(0.01f)] private float verticalLineWidth = 0.85f;
    [SerializeField, Min(0.05f)] private float verticalLineDrawDuration = 0.5f;
    [SerializeField] private bool dualArrowsOnVerticalLine = true;
    [SerializeField] private LineTextureMode verticalLineTextureMode = LineTextureMode.Tile;
    [Tooltip("Keep labels from earlier phases visible as user clicks through all buttons.")]
    [SerializeField] private bool keepPreviousLabelsVisible = true;

    [Header("Initial Static State (At Waypoint 0)")]
    [SerializeField] private bool snapToStartOnAwake = true;
    [SerializeField] private Vector3 initialStartRotationEuler = Vector3.zero;

    [Header("Aircraft Flight Settings")]
    [Tooltip("Units per second the aircraft travels along a segment.")]
    [SerializeField] private float flightSpeed = 40f;
    [SerializeField] private float rotationSmoothSpeed = 6f;

    [Header("UI Progression Setup")]
    [SerializeField] private FlightPhase[] flightPhases = new FlightPhase[3];
    [SerializeField] private float typewriterSpeed = 0.03f;
    [SerializeField] private float uiAnimationSpeed = 0.4f;

    [Header("Navigation & Next Button")]
    [SerializeField] private Button nextButton;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioSource voiceOverAudioSource;
    [SerializeField] private AudioSource typingAudioSource;
    [SerializeField] private AudioClip typingClickSFX;

    private int currentPhaseIndex = 0;
    private int currentWaypointIndex = 0;
    private bool isExecutingPhase = false;
    private Coroutine activeFlightCoroutine;
    private Coroutine activeTypewriterCoroutine;
    private Coroutine activeVoiceOverCoroutine;

    private Transform segmentsRoot;
    private Transform verticalLinesRoot;
    private readonly List<LineRenderer> generatedSegmentLines = new List<LineRenderer>();
    private readonly List<LineRenderer> generatedArrowLines = new List<LineRenderer>();
    private readonly HashSet<int> drawnSegments = new HashSet<int>();
    private Material cachedRuntimeMaterial;

    private void Awake()
    {
        EnsureContainers();

        if (Application.isPlaying)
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

            if (enforceAircraftScale && aircraft != null)
            {
                aircraft.localScale = Vector3.one * aircraftScale;
            }

            ClearVerticalLines();
            InitializeUIState();

            if (snapToStartOnAwake && pathWaypoints.Count > 0 && aircraft != null && pathWaypoints[0] != null)
            {
                aircraft.position = pathWaypoints[0].position;
                aircraft.rotation = Quaternion.Euler(initialStartRotationEuler);
            }
        }
    }

    private void OnEnable()
    {
        EnsureContainers();

        if (Application.isPlaying)
        {
            ResetPhases();
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        isExecutingPhase = false;

        if (voiceOverAudioSource != null && voiceOverAudioSource.isPlaying)
            voiceOverAudioSource.Stop();
    }

    private void Update()
    {
        SyncSegmentStylesCount();
        RebuildAndRefreshPathSegments();

        if (enforceAircraftScale && aircraft != null)
        {
            aircraft.localScale = Vector3.one * aircraftScale;
        }

#if UNITY_EDITOR
        if (!Application.isPlaying && snapToStartOnAwake && pathWaypoints.Count > 0 && aircraft != null && pathWaypoints[0] != null)
        {
            aircraft.position = pathWaypoints[0].position;
            aircraft.rotation = Quaternion.Euler(initialStartRotationEuler);
        }
#endif
    }

    private void LateUpdate()
    {
        if (Application.isPlaying)
        {
            // Lock Next button until all phases have completed
            if (currentPhaseIndex < flightPhases.Length)
            {
                if (nextButton != null && nextButton.interactable)
                    nextButton.interactable = false;

                var tutUI = FindFirstObjectByType<TutorialFramework.RuntimeComponents.TutorialUIManager>();
                if (tutUI != null) tutUI.SetNextButtonState(false);

                var navUI = FindFirstObjectByType<TutorialFramework.RuntimeComponents.SlideNavigationUI>();
                if (navUI != null) navUI.SetNextButtonState(false);
            }
        }
    }

    private Material GetActiveLineMaterial()
    {
        if (lineMaterial != null) return lineMaterial;
        if (pathLineRenderer != null && pathLineRenderer.sharedMaterial != null)
            return pathLineRenderer.sharedMaterial;

        if (cachedRuntimeMaterial == null)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Unlit/Color");
            cachedRuntimeMaterial = new Material(s);
        }
        return cachedRuntimeMaterial;
    }

    private void EnsureContainers()
    {
        if (pathLineRenderer != null)
            pathLineRenderer.enabled = false;

        Transform existingSeg = transform.Find("GeneratedPathSegments");
        if (existingSeg == null)
        {
            GameObject go = new GameObject("GeneratedPathSegments");
            go.transform.SetParent(transform, false);
            segmentsRoot = go.transform;
        }
        else segmentsRoot = existingSeg;

        Transform existingVert = transform.Find("GeneratedVerticalLines");
        if (existingVert == null)
        {
            GameObject go = new GameObject("GeneratedVerticalLines");
            go.transform.SetParent(transform, false);
            verticalLinesRoot = go.transform;
        }
        else verticalLinesRoot = existingVert;
    }

    private void SyncSegmentStylesCount()
    {
        if (pathWaypoints == null) return;
        int neededSegments = Mathf.Max(0, pathWaypoints.Count - 1);

        Color[] defaultColors = new Color[]
        {
            Color.white,
            new Color(0.25f, 0.9f, 1f, 1f),
            new Color(1f, 0.85f, 0.25f, 1f),
            new Color(0.3f, 1f, 0.5f, 1f)
        };

        while (segmentStyles.Count < neededSegments)
        {
            int idx = segmentStyles.Count;
            segmentStyles.Add(new PathSegmentStyle
            {
                segmentName = $"Point {idx} -> Point {idx + 1}",
                segmentColor = defaultColors[idx % defaultColors.Length],
                showArrowAtEnd = true
            });
        }
    }

    private void RebuildAndRefreshPathSegments()
    {
        if (pathWaypoints == null || pathWaypoints.Count < 2) return;
        EnsureContainers();

        int segCount = pathWaypoints.Count - 1;

        while (generatedSegmentLines.Count < segCount)
        {
            int idx = generatedSegmentLines.Count;
            LineRenderer segLR = CreateChildLineRenderer($"PathSegment_{idx}", segmentsRoot);
            generatedSegmentLines.Add(segLR);

            LineRenderer arrowLR = CreateChildLineRenderer($"PathArrow_{idx}", segmentsRoot);
            generatedArrowLines.Add(arrowLR);
        }

        for (int i = 0; i < generatedSegmentLines.Count; i++)
        {
            bool active = i < segCount && pathWaypoints[i] != null && pathWaypoints[i + 1] != null;

            // -----------------------------------------------------
            // PLAY MODE: only reveal segments that have been drawn
            // -----------------------------------------------------
            if (Application.isPlaying)
            {
                if (!drawnSegments.Contains(i))
                {
                    if (generatedSegmentLines[i] != null) generatedSegmentLines[i].gameObject.SetActive(false);
                    if (generatedArrowLines[i] != null) generatedArrowLines[i].gameObject.SetActive(false);
                }
                continue;
            }

            // -----------------------------------------------------
            // EDIT MODE: show all segments for preview
            // -----------------------------------------------------
            if (generatedSegmentLines[i] != null) generatedSegmentLines[i].gameObject.SetActive(active);
            if (generatedArrowLines[i] != null) generatedArrowLines[i].gameObject.SetActive(active && segmentStyles[i].showArrowAtEnd);

            if (!active) continue;

            Vector3 startPos = pathWaypoints[i].position;
            Vector3 endPos = pathWaypoints[i + 1].position;
            PathSegmentStyle style = segmentStyles[i];

            LineRenderer lr = generatedSegmentLines[i];
            ConfigureLineRenderer(lr, style.segmentColor, pathLineWidth);
            lr.positionCount = 2;
            lr.SetPosition(0, startPos);
            lr.SetPosition(1, endPos);

            if (style.showArrowAtEnd && generatedArrowLines[i] != null)
            {
                LineRenderer arrow = generatedArrowLines[i];
                ConfigureLineRenderer(arrow, style.segmentColor, pathLineWidth);
                SetArrowPositions(arrow, startPos, endPos, arrowLength, arrowWingWidth);
            }
        }
    }

    private void SetArrowPositions(LineRenderer arrowLR, Vector3 fromPos, Vector3 tipPos, float length, float wingSpread)
    {
        Vector3 dir = (tipPos - fromPos).normalized;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;

        Vector3 sideAxis = Vector3.Cross(dir, Vector3.forward).normalized;
        if (sideAxis.sqrMagnitude < 0.01f)
            sideAxis = Vector3.Cross(dir, Vector3.up).normalized;

        Vector3 baseCenter = tipPos - dir * length;
        Vector3 leftWing = baseCenter + sideAxis * wingSpread;
        Vector3 rightWing = baseCenter - sideAxis * wingSpread;

        arrowLR.positionCount = 3;
        arrowLR.SetPosition(0, leftWing);
        arrowLR.SetPosition(1, tipPos);
        arrowLR.SetPosition(2, rightWing);
    }

    private LineRenderer CreateChildLineRenderer(string objName, Transform parent)
    {
        Transform existing = parent.Find(objName);
        GameObject go = existing != null ? existing.gameObject : new GameObject(objName);
        go.transform.SetParent(parent, false);

        LineRenderer lr = go.GetComponent<LineRenderer>();
        if (lr == null) lr = go.AddComponent<LineRenderer>();

        lr.useWorldSpace = true;
        lr.numCapVertices = 4;
        lr.numCornerVertices = 4;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        return lr;
    }

    private void ConfigureLineRenderer(LineRenderer lr, Color color, float width, Material customMaterial = null)
    {
        if (lr == null) return;
        lr.sharedMaterial = customMaterial != null ? customMaterial : GetActiveLineMaterial();
        lr.startWidth = width;
        lr.endWidth = width;
        lr.startColor = color;
        lr.endColor = color;
    }

    private void ClearVerticalLines()
    {
        if (verticalLinesRoot == null) return;
        for (int i = verticalLinesRoot.childCount - 1; i >= 0; i--)
        {
            if (Application.isPlaying) Destroy(verticalLinesRoot.GetChild(i).gameObject);
            else DestroyImmediate(verticalLinesRoot.GetChild(i).gameObject);
        }

        if (flightPhases != null)
        {
            foreach (var phase in flightPhases)
            {
                if (phase.clearanceLabelObject != null)
                    phase.clearanceLabelObject.SetActive(false);
            }
        }
    }

    private void InitializeUIState()
    {
        if (nextButton != null) nextButton.interactable = false;

        for (int i = 0; i < flightPhases.Length; i++)
        {
            int phaseIdx = i;
            FlightPhase phase = flightPhases[i];

            if (phase.phaseButton != null)
            {
                phase.originalButtonScale = phase.phaseButton.transform.localScale;
                phase.phaseButton.interactable = (i == 0);

                phase.phaseButton.onClick.RemoveAllListeners();
                phase.phaseButton.onClick.AddListener(() => OnPhaseButtonClicked(phaseIdx));
            }

            if (phase.phaseLabelObject != null)
                phase.phaseLabelObject.SetActive(false);

            if (phase.dropdownPanel != null)
            {
                phase.dropdownPanel.alpha = 0f;
                phase.dropdownPanel.gameObject.SetActive(false);
            }

            if (phase.contentText != null)
                phase.contentText.text = string.Empty;

            if (phase.clearanceLabelObject != null)
                phase.clearanceLabelObject.SetActive(false);
        }
    }

    private void OnPhaseButtonClicked(int phaseIndex)
    {
        if (isExecutingPhase || phaseIndex != currentPhaseIndex) return;
        StartCoroutine(ExecutePhaseSequence(phaseIndex));
    }

    private IEnumerator ExecutePhaseSequence(int phaseIndex)
    {
        isExecutingPhase = true;
        FlightPhase currentPhase = flightPhases[phaseIndex];

        if (currentPhase.phaseButton != null)
            currentPhase.phaseButton.interactable = false;

        // If not keeping older labels, hide them
        if (!keepPreviousLabelsVisible)
        {
            for (int i = 0; i < flightPhases.Length; i++)
            {
                if (i != phaseIndex && flightPhases[i].phaseLabelObject != null)
                    flightPhases[i].phaseLabelObject.SetActive(false);
            }
        }

        // 1. Immediately activate phase visual label (Image / Card / Text)
        if (currentPhase.phaseLabelObject != null)
        {
            currentPhase.phaseLabelObject.SetActive(true);
            CanvasGroup cg = currentPhase.phaseLabelObject.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                StartCoroutine(FadeInCanvasGroup(cg, 0.35f));
            }
            else
            {
                StartCoroutine(PopInTransform(currentPhase.phaseLabelObject.transform, 0.3f));
            }
        }

        // 2. Dropdown panel pop-in (if assigned)
        if (currentPhase.dropdownPanel != null)
            yield return StartCoroutine(AnimateDropdownDown(currentPhase));

        // 3. Typewriter + Voice-over + Aircraft/Drawing in parallel
        if (activeTypewriterCoroutine != null) StopCoroutine(activeTypewriterCoroutine);
        activeTypewriterCoroutine = StartCoroutine(TypewriterRoutine(currentPhase));

        if (activeVoiceOverCoroutine != null) StopCoroutine(activeVoiceOverCoroutine);
        activeVoiceOverCoroutine = StartCoroutine(PlayPhaseVoiceOversRoutine(currentPhase));

        if (activeFlightCoroutine != null) StopCoroutine(activeFlightCoroutine);
        yield return StartCoroutine(MoveAircraftForPhase(currentPhase));

        // 4. Vertical clearance line -> activates clearanceLabelObject (3D Text) upon finishing!
        if (currentPhase.drawVerticalLineOnArrival && currentPhase.bottomGroundPoint != null)
            yield return StartCoroutine(AnimateVerticalClearanceLine(currentPhase, phaseIndex));

        // 5. Wait for typewriter and voice-overs to finish
        if (activeTypewriterCoroutine != null) yield return activeTypewriterCoroutine;
        if (activeVoiceOverCoroutine != null) yield return activeVoiceOverCoroutine;

        // 6. Unlock next phase or Next button
        currentPhaseIndex++;
        if (currentPhaseIndex < flightPhases.Length)
        {
            FlightPhase nextPhase = flightPhases[currentPhaseIndex];
            if (nextPhase.phaseButton != null)
            {
                nextPhase.phaseButton.interactable = true;
                StartCoroutine(ButtonPopHighlight(nextPhase.phaseButton.transform));
            }
        }
        else
        {
            if (nextButton != null)
            {
                nextButton.interactable = true;
                StartCoroutine(ButtonPopHighlight(nextButton.transform));
            }

            var tutUI = FindFirstObjectByType<TutorialFramework.RuntimeComponents.TutorialUIManager>();
            if (tutUI != null) tutUI.SetNextButtonState(true);

            var navUI = FindFirstObjectByType<TutorialFramework.RuntimeComponents.SlideNavigationUI>();
            if (navUI != null) navUI.SetNextButtonState(true);
        }

        isExecutingPhase = false;
    }

    private IEnumerator PlayPhaseVoiceOversRoutine(FlightPhase phase)
    {
        if (phase.voiceOverClips == null || phase.voiceOverClips.Count == 0 || voiceOverAudioSource == null)
            yield break;

        for (int i = 0; i < phase.voiceOverClips.Count; i++)
        {
            AudioClip clip = phase.voiceOverClips[i];
            if (clip == null) continue;

            voiceOverAudioSource.Stop();
            voiceOverAudioSource.clip = clip;
            voiceOverAudioSource.Play();

            yield return new WaitForSeconds(clip.length);
            while (voiceOverAudioSource.isPlaying) yield return null;
        }
    }

    private IEnumerator AnimateVerticalClearanceLine(FlightPhase phase, int phaseIndex)
    {
        EnsureContainers();

        Vector3 topStart = phase.startLineFromAircraft && aircraft != null
            ? aircraft.position
            : pathWaypoints[Mathf.Clamp(phase.targetWaypointIndex, 0, pathWaypoints.Count - 1)].position;

        Vector3 bottomEnd = phase.bottomGroundPoint.position;

        LineRenderer vertLR = CreateChildLineRenderer($"VerticalClearanceLine_{phaseIndex}", verticalLinesRoot);
        ConfigureLineRenderer(vertLR, phase.verticalLineColor, verticalLineWidth, verticalLineMaterial);
        vertLR.textureMode = verticalLineTextureMode;
        vertLR.positionCount = 2;
        vertLR.SetPosition(0, topStart);
        vertLR.SetPosition(1, topStart);

        LineRenderer bottomArrow = CreateChildLineRenderer($"VerticalBottomArrow_{phaseIndex}", verticalLinesRoot);
        ConfigureLineRenderer(bottomArrow, phase.verticalLineColor, verticalLineWidth, verticalLineMaterial);

        LineRenderer topArrow = null;
        if (dualArrowsOnVerticalLine)
        {
            topArrow = CreateChildLineRenderer($"VerticalTopArrow_{phaseIndex}", verticalLinesRoot);
            ConfigureLineRenderer(topArrow, phase.verticalLineColor, verticalLineWidth, verticalLineMaterial);
            SetArrowPositions(topArrow, bottomEnd, topStart, arrowLength * 1.1f, arrowWingWidth * 1.1f);
        }

        float elapsed = 0f;
        while (elapsed < verticalLineDrawDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / verticalLineDrawDuration);
            Vector3 currentEnd = Vector3.Lerp(topStart, bottomEnd, t);

            vertLR.SetPosition(1, currentEnd);
            SetArrowPositions(bottomArrow, topStart, currentEnd, arrowLength * 1.1f, arrowWingWidth * 1.1f);
            yield return null;
        }

        vertLR.SetPosition(1, bottomEnd);
        SetArrowPositions(bottomArrow, topStart, bottomEnd, arrowLength * 1.1f, arrowWingWidth * 1.1f);

        // Clearance label / 3D text activates when the vertical line finishes drawing!
        if (phase.clearanceLabelObject != null)
        {
            phase.clearanceLabelObject.SetActive(true);
            CanvasGroup cg = phase.clearanceLabelObject.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                StartCoroutine(FadeInCanvasGroup(cg, 0.35f));
            }
            else
            {
                StartCoroutine(PopInTransform(phase.clearanceLabelObject.transform, 0.3f));
            }
        }
    }

    private IEnumerator FadeInCanvasGroup(CanvasGroup cg, float duration)
    {
        if (cg == null) yield break;
        cg.alpha = 0f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            cg.alpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }
        cg.alpha = 1f;
    }

    private IEnumerator PopInTransform(Transform target, float duration)
    {
        if (target == null) yield break;
        Vector3 finalScale = target.localScale;
        target.localScale = Vector3.zero;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smooth = Mathf.Sin(t * Mathf.PI * 0.5f);
            target.localScale = Vector3.LerpUnclamped(Vector3.zero, finalScale, smooth);
            yield return null;
        }
        target.localScale = finalScale;
    }

    private IEnumerator AnimateDropdownDown(FlightPhase phase)
    {
        if (phase.dropdownPanel == null) yield break;

        phase.dropdownPanel.gameObject.SetActive(true);
        RectTransform rt = phase.dropdownPanel.GetComponent<RectTransform>();

        Vector2 finalPos = rt.anchoredPosition;
        Vector2 startPos = finalPos + new Vector2(0f, 35f);

        rt.anchoredPosition = startPos;
        phase.dropdownPanel.alpha = 0f;

        float elapsed = 0f;
        while (elapsed < uiAnimationSpeed)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / uiAnimationSpeed);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            rt.anchoredPosition = Vector2.Lerp(startPos, finalPos, smoothT);
            phase.dropdownPanel.alpha = smoothT;
            yield return null;
        }

        rt.anchoredPosition = finalPos;
        phase.dropdownPanel.alpha = 1f;
    }

    private IEnumerator TypewriterRoutine(FlightPhase phase)
    {
        if (phase.contentText == null) yield break;

        phase.contentText.text = string.Empty;
        string fullText = phase.typewriterText;

        for (int i = 0; i <= fullText.Length; i++)
        {
            phase.contentText.text = fullText.Substring(0, i);

            if (typingAudioSource != null && typingClickSFX != null && i % 2 == 0)
                typingAudioSource.PlayOneShot(typingClickSFX);

            yield return new WaitForSeconds(typewriterSpeed);
        }
    }

    private IEnumerator MoveAircraftForPhase(FlightPhase phase)
    {
        int targetIndex = phase.targetWaypointIndex;
        if (aircraft == null || pathWaypoints == null || targetIndex >= pathWaypoints.Count)
            yield break;

        Quaternion phaseTargetRotation = Quaternion.Euler(phase.phaseRotationEuler);

        if (phase.snapRotationOnPhaseStart)
            aircraft.rotation = phaseTargetRotation;

        while (currentWaypointIndex < targetIndex)
        {
            int nextWaypoint = currentWaypointIndex + 1;
            if (pathWaypoints[nextWaypoint] == null)
            {
                currentWaypointIndex = nextWaypoint;
                continue;
            }

            Vector3 startPos = pathWaypoints[currentWaypointIndex].position;
            Vector3 endPos = pathWaypoints[nextWaypoint].position;

            yield return StartCoroutine(DrawAndMoveSegment(
                currentWaypointIndex,
                startPos,
                endPos,
                phaseTargetRotation,
                phase.snapRotationOnPhaseStart));

            currentWaypointIndex = nextWaypoint;
        }

        aircraft.rotation = phaseTargetRotation;
    }

    /// <summary>
    /// Draws one segment progressively while moving the aircraft along with the drawing tip.
    /// </summary>
    private IEnumerator DrawAndMoveSegment(int segmentIndex, Vector3 startPos, Vector3 endPos, Quaternion targetRotation, bool snapRotation)
    {
        drawnSegments.Add(segmentIndex);

        LineRenderer lr = generatedSegmentLines[segmentIndex];
        LineRenderer arrow = (segmentIndex < generatedArrowLines.Count) ? generatedArrowLines[segmentIndex] : null;
        PathSegmentStyle style = segmentStyles[segmentIndex];

        lr.gameObject.SetActive(true);
        lr.positionCount = 2;
        lr.SetPosition(0, startPos);
        lr.SetPosition(1, startPos);
        ConfigureLineRenderer(lr, style.segmentColor, pathLineWidth);

        if (arrow != null)
        {
            arrow.gameObject.SetActive(style.showArrowAtEnd);
            if (style.showArrowAtEnd)
            {
                ConfigureLineRenderer(arrow, style.segmentColor, pathLineWidth);
                SetArrowPositions(arrow, startPos, startPos, arrowLength, arrowWingWidth);
            }
        }

        float distance = Vector3.Distance(startPos, endPos);
        float duration = distance / Mathf.Max(0.01f, flightSpeed);

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 currentTip = Vector3.Lerp(startPos, endPos, t);

            lr.SetPosition(1, currentTip);

            if (arrow != null && style.showArrowAtEnd)
                SetArrowPositions(arrow, startPos, currentTip, arrowLength, arrowWingWidth);

            if (aircraft != null)
            {
                aircraft.position = currentTip;
                if (!snapRotation)
                {
                    aircraft.rotation = Quaternion.Slerp(
                        aircraft.rotation,
                        targetRotation,
                        rotationSmoothSpeed * Time.deltaTime);
                }
            }

            yield return null;
        }

        lr.SetPosition(1, endPos);
        if (arrow != null && style.showArrowAtEnd)
            SetArrowPositions(arrow, startPos, endPos, arrowLength, arrowWingWidth);
        if (aircraft != null)
            aircraft.position = endPos;
    }

    private IEnumerator ButtonPopHighlight(Transform btnTransform)
    {
        if (btnTransform == null) yield break;

        Vector3 original = btnTransform.localScale;
        Vector3 targetPop = original * 1.18f;

        float t = 0f;
        while (t < 0.25f)
        {
            t += Time.deltaTime;
            btnTransform.localScale = Vector3.Lerp(original, targetPop, t / 0.25f);
            yield return null;
        }

        t = 0f;
        while (t < 0.2f)
        {
            t += Time.deltaTime;
            btnTransform.localScale = Vector3.Lerp(targetPop, original, t / 0.2f);
            yield return null;
        }

        btnTransform.localScale = original;
    }

    /// <summary>
    /// Public reset - call if you re-enter the slide and want to start fresh.
    /// </summary>
    public void ResetPhases()
    {
        StopAllCoroutines();
        currentPhaseIndex = 0;
        currentWaypointIndex = 0;
        isExecutingPhase = false;
        drawnSegments.Clear();

        if (enforceAircraftScale && aircraft != null)
        {
            aircraft.localScale = Vector3.one * aircraftScale;
        }

        if (aircraft != null && pathWaypoints.Count > 0 && pathWaypoints[0] != null)
        {
            aircraft.position = pathWaypoints[0].position;
            aircraft.rotation = Quaternion.Euler(initialStartRotationEuler);
        }

        // Hide all segments
        for (int i = 0; i < generatedSegmentLines.Count; i++)
        {
            if (generatedSegmentLines[i] != null) generatedSegmentLines[i].gameObject.SetActive(false);
            if (generatedArrowLines[i] != null) generatedArrowLines[i].gameObject.SetActive(false);
        }

        ClearVerticalLines();

        // Reset and hide all visual labels
        if (flightPhases != null)
        {
            foreach (var phase in flightPhases)
            {
                if (phase.phaseLabelObject != null)
                    phase.phaseLabelObject.SetActive(false);
                if (phase.clearanceLabelObject != null)
                    phase.clearanceLabelObject.SetActive(false);
            }
        }

        InitializeUIState();

        var tutUI = FindFirstObjectByType<TutorialFramework.RuntimeComponents.TutorialUIManager>();
        if (tutUI != null) tutUI.SetNextButtonState(false);

        var navUI = FindFirstObjectByType<TutorialFramework.RuntimeComponents.SlideNavigationUI>();
        if (navUI != null) navUI.SetNextButtonState(false);
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (pathWaypoints != null && pathWaypoints.Count >= 2)
        {
            for (int i = 0; i < pathWaypoints.Count - 1; i++)
            {
                if (pathWaypoints[i] != null && pathWaypoints[i + 1] != null)
                {
                    Gizmos.color = (i < segmentStyles.Count) ? segmentStyles[i].segmentColor : Color.magenta;
                    Gizmos.DrawLine(pathWaypoints[i].position, pathWaypoints[i + 1].position);
                    Gizmos.DrawSphere(pathWaypoints[i].position, 0.4f);
                }
            }

            if (pathWaypoints[pathWaypoints.Count - 1] != null)
                Gizmos.DrawSphere(pathWaypoints[pathWaypoints.Count - 1].position, 0.4f);
        }

        if (flightPhases != null && pathWaypoints != null)
        {
            foreach (var phase in flightPhases)
            {
                if (phase.drawVerticalLineOnArrival && phase.bottomGroundPoint != null &&
                    phase.targetWaypointIndex >= 0 && phase.targetWaypointIndex < pathWaypoints.Count &&
                    pathWaypoints[phase.targetWaypointIndex] != null)
                {
                    Gizmos.color = phase.verticalLineColor;
                    Handles.color = phase.verticalLineColor;
                    Handles.DrawDottedLine(pathWaypoints[phase.targetWaypointIndex].position, phase.bottomGroundPoint.position, 4f);
                    Gizmos.DrawSphere(phase.bottomGroundPoint.position, 0.35f);
                }
            }
        }
    }

    public void CaptureInitialRotationFromAircraft()
    {
        if (aircraft == null) return;
        initialStartRotationEuler = aircraft.localEulerAngles;
        EditorUtility.SetDirty(this);
    }

    public void CapturePhaseRotationFromAircraft(int phaseIndex)
    {
        if (aircraft == null || flightPhases == null || phaseIndex < 0 || phaseIndex >= flightPhases.Length) return;
        flightPhases[phaseIndex].phaseRotationEuler = aircraft.localEulerAngles;
        EditorUtility.SetDirty(this);
    }
#endif
}

#if UNITY_EDITOR
[CustomEditor(typeof(MissedApproachFlightController))]
public class MissedApproachFlightControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        MissedApproachFlightController controller = (MissedApproachFlightController)target;
        SerializedProperty phasesProp = serializedObject.FindProperty("flightPhases");

        EditorGUILayout.Space(12);
        EditorGUILayout.LabelField("Quick Phase Rotation Capture", EditorStyles.boldLabel);

        if (GUILayout.Button("Capture Aircraft Rotation -> Initial Start (Waypoint 0)", GUILayout.Height(26)))
        {
            Undo.RecordObject(controller, "Capture Initial Start Rotation");
            controller.CaptureInitialRotationFromAircraft();
        }

        if (phasesProp != null)
        {
            for (int i = 0; i < phasesProp.arraySize; i++)
            {
                SerializedProperty phaseProp = phasesProp.GetArrayElementAtIndex(i);
                SerializedProperty nameProp = phaseProp.FindPropertyRelative("phaseName");
                string label = (nameProp != null && !string.IsNullOrEmpty(nameProp.stringValue))
                    ? nameProp.stringValue
                    : $"Phase {i + 1}";

                if (GUILayout.Button($"Capture Aircraft Rotation -> {label} (Element {i})", GUILayout.Height(26)))
                {
                    Undo.RecordObject(controller, $"Capture {label} Rotation");
                    controller.CapturePhaseRotationFromAircraft(i);
                }
            }
        }
    }
}
#endif
`;

fs.writeFileSync('Assets/Project Files/Scripts/MY_new/MissedApproachFlightController.cs', code, 'utf8');
console.log('Successfully updated MissedApproachFlightController.cs');
