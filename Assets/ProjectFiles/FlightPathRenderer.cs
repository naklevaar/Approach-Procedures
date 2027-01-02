using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events; // <-- NEW

public class FlightPathRenderer : MonoBehaviour
{
    [Serializable]
    public class PathSegmentSet
    {
        [Tooltip("Identifier name for this phase (e.g., Approach, Runway, Climbout)")]
        public string segmentName = "Segment Set";

        [Header("Waypoints")]
        public Transform startPoint;

        [Tooltip("Add as many middle points as required to control the curve.")]
        public List<Transform> middlePoints = new List<Transform>();

        public Transform endPoint;

        [Header("Curve Settings")]
        [Range(0f, 2f)]
        [Tooltip("0 = straight, 1 = normal curve, 2 = stronger/exaggerated curve.")]
        public float bendAmount = 1f;

        [Header("Materials for this Set")]
        [Tooltip("Specific material applied to the line between these points")]
        public Material lineMaterial;

        [Tooltip("Common material applied to the two dots (start and end)")]
        public Material dotsMaterial;
    }

    [Header("Sequence Control")]
    [Tooltip("If true, the path builds automatically in Start(). Turn OFF when an external action calls BuildPath().")]
    [SerializeField] private bool autoBuildOnStart = true;

    [Tooltip("If true, the aircraft (if assigned) flies along the path after it builds. Turn OFF when the aircraft is driven by an Animator.")]
    [SerializeField] private bool autoMoveAircraftOnBuild = true;

    [Tooltip("If true, line positions are recomputed every frame (use only if waypoints move at runtime).")]
    [SerializeField] private bool liveUpdate = false;

    [Header("Flight Path Sets")]
    [SerializeField] private List<PathSegmentSet> segmentSets = new List<PathSegmentSet>();

    [Header("Line Settings")]
    [SerializeField] private float lineWidth = 0.35f;

    [Range(10, 200)]
    [SerializeField] private int curveResolution = 80;

    [Header("Smooth Drawing")]
    [Tooltip("When enabled, each line is drawn one after another.")]
    [SerializeField] private bool drawLinesOneByOne = false;

    [Tooltip("Time taken to draw each line.")]
    [SerializeField] private float lineDrawDuration = 1.0f;

    [Tooltip("Delay between finishing one line and starting the next.")]
    [SerializeField] private float delayBetweenLines = 0.1f;

    [Header("Dot Settings")]
    [SerializeField] private bool showDots = true;
    [SerializeField] private float dotScale = 0.6f;
    [SerializeField] private GameObject customDotPrefab;

    [Header("Safe Fallback")]
    [SerializeField] private Material defaultFallbackMaterial;

    [Header("Aircraft Movement")]
    [SerializeField] private GameObject aircraft;
    [SerializeField] private float aircraftSpeed = 5f;

    [Tooltip("Default duration (in seconds) for flying a segment.")]
    [SerializeField] private float segmentFlyDuration = 5f;

    [Tooltip("Aircraft X rotation base value.")]
    [SerializeField] private float aircraftBaseXRotation = -90f;

    [Tooltip("Maximum X rotation adjustment based on flight path height.")]
    [SerializeField] private float aircraftMaxXAdjustment = 15f;

    [Header("Flight Banking & Smoothing")]
    [Tooltip("Strength of banking into turns.")]
    [SerializeField] private float bankStrength = 0.6f;

    [Tooltip("Maximum wing bank angle in degrees.")]
    [SerializeField] private float maxBankAngle = 25f;

    [Tooltip("Smoothing speed for rotational transitions.")]
    [SerializeField] private float rotationSmoothSpeed = 12f;

    [Header("Events")]
    [Tooltip("Fires exactly when all lines have finished drawing.")]
    public UnityEvent onLinesDrawn; // <-- NEW

    // runtime
    private readonly List<GameObject> activeInstances = new List<GameObject>();
    // Index matches segmentSets index. Null where a set was invalid/skipped.
    private readonly List<LineRenderer> segmentLines = new List<LineRenderer>();

    private Coroutine drawingRoutine;
    private Coroutine aircraftMovementRoutine;
    private bool isBuilding;
    private Material cachedFallback;

    public bool IsBuilding => isBuilding;

    // =========================================================
    // LIFECYCLE
    // =========================================================

    private void Start()
    {
        if (autoBuildOnStart)
            BuildPath(null, false);
    }

    private void Update()
    {
        if (!liveUpdate || isBuilding) return;

        int count = Mathf.Min(segmentLines.Count, segmentSets.Count);
        for (int i = 0; i < count; i++)
        {
            LineRenderer lr = segmentLines[i];
            PathSegmentSet set = segmentSets[i];
            if (lr == null || !IsValid(set)) continue;

            List<Vector3> pts = GenerateSmoothCurvePoints(i, set);
            lr.positionCount = pts.Count;
            lr.SetPositions(pts.ToArray());
        }
    }

    // =========================================================
    // PUBLIC API
    // =========================================================

    [ContextMenu("Rebuild Flight Path")]
    public void BuildFlightPath()
    {
        BuildPath(null, false);
    }

    /// Builds dots + lines. If drawLinesOneByOne is on (and instant is false),
    /// each line animates in sequence. onComplete fires when everything is drawn.
    public void BuildPath(Action onComplete, bool instant = false)
    {
        StopRoutines();

        if (aircraft != null && autoMoveAircraftOnBuild)
            aircraft.SetActive(false);

        ClearInstances();

        if (segmentSets == null || segmentSets.Count == 0)
        {
            onComplete?.Invoke();
            onLinesDrawn?.Invoke(); // <-- NEW: Fire event even if there are no lines
            return;
        }

        Material fallback = GetFallbackMaterial();

        if (showDots)
            CreateAllDots(fallback);

        isBuilding = true;
        drawingRoutine = StartCoroutine(BuildLinesRoutine(fallback, onComplete, instant));
    }

    /// Removes every line and dot and stops any drawing in progress.
    public void ClearPath()
    {
        StopRoutines();
        ClearInstances();
    }

    public void HideAllSegments()
    {
        foreach (var lr in segmentLines)
            if (lr != null) lr.enabled = false;
    }

    /// Cumulative: shows lines 0..index, hides the rest.
    public void RevealSegment(int index)
    {
        for (int i = 0; i < segmentLines.Count; i++)
            if (segmentLines[i] != null)
                segmentLines[i].enabled = i <= index;
    }

    public void RevealAllSegments()
    {
        foreach (var lr in segmentLines)
            if (lr != null) lr.enabled = true;
    }

    // =========================================================
    // BUILD
    // =========================================================

    private void CreateAllDots(Material fallback)
    {
        for (int i = 0; i < segmentSets.Count; i++)
        {
            PathSegmentSet set = segmentSets[i];
            if (!IsValid(set)) continue;

            Material dotMat = set.dotsMaterial != null ? set.dotsMaterial : fallback;

            // Only Start and End dots (no middle-point dots).
            CreateDot(set.startPoint.position, set.segmentName + "_StartDot", dotMat);
            CreateDot(set.endPoint.position, set.segmentName + "_EndDot", dotMat);
        }
    }

    private IEnumerator BuildLinesRoutine(Material fallback, Action onComplete, bool instant)
    {
        for (int i = 0; i < segmentSets.Count; i++)
        {
            PathSegmentSet set = segmentSets[i];

            if (!IsValid(set))
            {
                segmentLines.Add(null); // keep indices aligned with segmentSets
                continue;
            }

            Material lineMat = set.lineMaterial != null ? set.lineMaterial : fallback;
            List<Vector3> points = GenerateSmoothCurvePoints(i, set);

            GameObject lineObj = new GameObject(set.segmentName + "_Line");
            lineObj.transform.SetParent(transform, false);
            activeInstances.Add(lineObj);

            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.startWidth = lineWidth;
            lr.endWidth = lineWidth;
            lr.numCapVertices = 8;
            lr.numCornerVertices = 8;
            lr.material = lineMat;
            lr.positionCount = 0;

            segmentLines.Add(lr);

            if (drawLinesOneByOne && !instant)
            {
                yield return StartCoroutine(DrawLineSmoothly(lr, points));

                if (delayBetweenLines > 0f)
                    yield return new WaitForSeconds(delayBetweenLines);
            }
            else
            {
                lr.positionCount = points.Count;
                lr.SetPositions(points.ToArray());
            }
        }

        isBuilding = false;
        drawingRoutine = null;

        if (autoMoveAircraftOnBuild)
            StartAircraftMovement();

        onComplete?.Invoke();
        onLinesDrawn?.Invoke(); // <-- NEW: Fire event when all lines are drawn
    }

    private IEnumerator DrawLineSmoothly(LineRenderer lr, List<Vector3> points)
    {
        if (lr == null || points == null || points.Count < 2)
            yield break;

        int last = points.Count - 1;
        float duration = Mathf.Max(0.01f, lineDrawDuration);
        float elapsed = 0f;

        lr.positionCount = 1;
        lr.SetPosition(0, points[0]);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            float exact = p * last;
            int done = Mathf.Clamp(Mathf.FloorToInt(exact), 0, last);
            float frac = exact - done;
            bool hasTip = done < last;

            lr.positionCount = done + 1 + (hasTip ? 1 : 0);

            for (int i = 0; i <= done; i++)
                lr.SetPosition(i, points[i]);

            if (hasTip)
                lr.SetPosition(done + 1, Vector3.Lerp(points[done], points[done + 1], frac));

            yield return null;
        }

        lr.positionCount = points.Count;
        lr.SetPositions(points.ToArray());
    }

    // =========================================================
    // CURVE
    // =========================================================

    private List<Vector3> GetControlPointsForSet(int setIndex)
    {
        List<Vector3> cp = new List<Vector3>();
        if (setIndex < 0 || setIndex >= segmentSets.Count) return cp;
        PathSegmentSet s = segmentSets[setIndex];
        if (!IsValid(s)) return cp;

        cp.Add(s.startPoint.position);
        if (s.middlePoints != null)
        {
            for (int i = 0; i < s.middlePoints.Count; i++)
                if (s.middlePoints[i] != null)
                    cp.Add(s.middlePoints[i].position);
        }
        cp.Add(s.endPoint.position);
        return cp;
    }

    private List<Vector3> GenerateSmoothCurvePoints(int index, PathSegmentSet set)
    {
        List<Vector3> cp = GetControlPointsForSet(index);
        List<Vector3> points = new List<Vector3>();
        if (cp.Count < 2) return points;

        // If bendAmount is 0 or near 0, just return the straight segments
        if (set.bendAmount <= 0.01f)
        {
            for (int i = 0; i < cp.Count; i++)
            {
                if (points.Count == 0 || Vector3.Distance(points[points.Count - 1], cp[i]) > 0.001f)
                    points.Add(cp[i]);
            }
            return points;
        }

        int resolution = Mathf.Max(10, curveResolution);
        int n = cp.Count;

        // Look at previous and next set control points for smooth C1 tangent continuity across sets
        List<Vector3> prevSetCp = (index > 0) ? GetControlPointsForSet(index - 1) : null;
        List<Vector3> nextSetCp = (index + 1 < segmentSets.Count) ? GetControlPointsForSet(index + 1) : null;

        for (int seg = 0; seg < n - 1; seg++)
        {
            Vector3 p1 = cp[seg];
            Vector3 p2 = cp[seg + 1];
            Vector3 p0, p3;

            // Determine p0 (preceding tangent control point)
            if (seg > 0)
            {
                p0 = cp[seg - 1];
            }
            else if (prevSetCp != null && prevSetCp.Count >= 2)
            {
                Vector3 prevLast = prevSetCp[prevSetCp.Count - 1];
                if (Vector3.Distance(prevLast, p1) < 0.5f)
                    p0 = prevSetCp[prevSetCp.Count - 2];
                else
                    p0 = prevLast;
            }
            else
            {
                p0 = p1 - (p2 - p1); // natural straight tangent extension
            }

            // Determine p3 (succeeding tangent control point)
            if (seg + 2 < n)
            {
                p3 = cp[seg + 2];
            }
            else if (nextSetCp != null && nextSetCp.Count >= 2)
            {
                Vector3 nextFirst = nextSetCp[0];
                if (Vector3.Distance(nextFirst, p2) < 0.5f)
                    p3 = nextSetCp[1];
                else
                    p3 = nextFirst;
            }
            else
            {
                p3 = p2 + (p2 - p1); // natural straight tangent extension
            }

            int segRes = Mathf.Max(4, resolution / Mathf.Max(1, n - 1));

            for (int step = 0; step <= segRes; step++)
            {
                if (points.Count > 0 && step == 0) continue; // avoid duplicate point

                float t = (float)step / segRes;
                Vector3 curve = EvaluateCentripetalCatmullRom(p0, p1, p2, p3, t);
                Vector3 straight = Vector3.Lerp(p1, p2, t);
                Vector3 pt = Vector3.Lerp(straight, curve, Mathf.Clamp01(set.bendAmount));

                if (points.Count == 0 || Vector3.Distance(points[points.Count - 1], pt) > 0.0001f)
                    points.Add(pt);
            }
        }

        return points;
    }

    /// Centripetal Catmull-Rom spline evaluation (alpha = 0.5).
    /// Guarantees no self-intersections, bulges, or overshoots.
    private Vector3 EvaluateCentripetalCatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        const float alpha = 0.5f;

        float GetT(float tInit, Vector3 a, Vector3 b)
        {
            float d = (b - a).sqrMagnitude;
            return tInit + Mathf.Pow(Mathf.Max(0.0001f, d), alpha * 0.5f);
        }

        float t0 = 0f;
        float t1 = GetT(t0, p0, p1);
        float t2 = GetT(t1, p1, p2);
        float t3 = GetT(t2, p2, p3);

        float evalT = Mathf.Lerp(t1, t2, t);

        Vector3 a1 = (t1 - evalT) / Mathf.Max(0.0001f, t1 - t0) * p0 + (evalT - t0) / Mathf.Max(0.0001f, t1 - t0) * p1;
        Vector3 a2 = (t2 - evalT) / Mathf.Max(0.0001f, t2 - t1) * p1 + (evalT - t1) / Mathf.Max(0.0001f, t2 - t1) * p2;
        Vector3 a3 = (t3 - evalT) / Mathf.Max(0.0001f, t3 - t2) * p2 + (evalT - t2) / Mathf.Max(0.0001f, t3 - t2) * p3;

        Vector3 b1 = (t2 - evalT) / Mathf.Max(0.0001f, t2 - t0) * a1 + (evalT - t0) / Mathf.Max(0.0001f, t2 - t0) * a2;
        Vector3 b2 = (t3 - evalT) / Mathf.Max(0.0001f, t3 - t1) * a2 + (evalT - t1) / Mathf.Max(0.0001f, t3 - t1) * a3;

        Vector3 c = (t2 - evalT) / Mathf.Max(0.0001f, t2 - t1) * b1 + (evalT - t1) / Mathf.Max(0.0001f, t2 - t1) * b2;
        return c;
    }

    // =========================================================
    // AIRCRAFT FLIGHT FOLLOWER
    // =========================================================

    public int SegmentCount => segmentSets != null ? segmentSets.Count : 0;

    public void SetAircraft(GameObject plane)
    {
        aircraft = plane;
    }

    public List<Vector3> GetSegmentCurvePoints(int segmentIndex)
    {
        if (segmentIndex < 0 || segmentIndex >= segmentSets.Count) return new List<Vector3>();
        return GenerateSmoothCurvePoints(segmentIndex, segmentSets[segmentIndex]);
    }

    public Vector3 GetSegmentStartPoint(int segmentIndex)
    {
        if (segmentIndex < 0 || segmentIndex >= segmentSets.Count || segmentSets[segmentIndex].startPoint == null)
            return Vector3.zero;
        return segmentSets[segmentIndex].startPoint.position;
    }

    public Vector3 GetSegmentEndPoint(int segmentIndex)
    {
        if (segmentIndex < 0 || segmentIndex >= segmentSets.Count || segmentSets[segmentIndex].endPoint == null)
            return Vector3.zero;
        return segmentSets[segmentIndex].endPoint.position;
    }

    public void StopAircraftMovement()
    {
        if (aircraftMovementRoutine != null)
        {
            StopCoroutine(aircraftMovementRoutine);
            aircraftMovementRoutine = null;
        }
    }

    public void SnapAircraftTo(Vector3 position, Vector3 forwardDirection)
    {
        if (aircraft == null) return;
        aircraft.SetActive(true);
        aircraft.transform.position = position;
        if (forwardDirection.sqrMagnitude > 0.001f)
            aircraft.transform.rotation = CalculateAircraftRotation(forwardDirection.normalized, 0f);
    }

    /// Flies the aircraft along the exact spline points of a specific segment.
    public Coroutine FlySegment(int segmentIndex, float duration, Action onComplete)
    {
        StopAircraftMovement();

        List<Vector3> pts = GetSegmentCurvePoints(segmentIndex);
        if (pts.Count < 2)
        {
            onComplete?.Invoke();
            return null;
        }

        float dur = duration > 0f ? duration : segmentFlyDuration;
        aircraftMovementRoutine = StartCoroutine(FlyAlongPointsRoutine(pts, dur, onComplete));
        return aircraftMovementRoutine;
    }

    /// Flies the aircraft directly between two world positions (e.g. distant sky to IAF).
    public Coroutine FlyDirect(Vector3 fromPos, Vector3 toPos, float duration, Action onComplete)
    {
        StopAircraftMovement();

        List<Vector3> pts = new List<Vector3> { fromPos, toPos };
        float dur = duration > 0f ? duration : segmentFlyDuration;
        aircraftMovementRoutine = StartCoroutine(FlyAlongPointsRoutine(pts, dur, onComplete));
        return aircraftMovementRoutine;
    }

    private void StartAircraftMovement()
    {
        if (aircraft == null) return;

        StopAircraftMovement();
        aircraftMovementRoutine = StartCoroutine(MoveAircraftAlongPath());
    }

    private IEnumerator MoveAircraftAlongPath()
    {
        List<Vector3> flightPoints = new List<Vector3>();

        for (int i = 0; i < segmentSets.Count; i++)
        {
            PathSegmentSet set = segmentSets[i];
            if (!IsValid(set)) continue;

            List<Vector3> points = GenerateSmoothCurvePoints(i, set);

            for (int p = 0; p < points.Count; p++)
            {
                if (flightPoints.Count > 0 &&
                    Vector3.Distance(flightPoints[flightPoints.Count - 1], points[p]) < 0.001f)
                    continue;

                flightPoints.Add(points[p]);
            }
        }

        if (flightPoints.Count < 2)
        {
            aircraftMovementRoutine = null;
            yield break;
        }

        float totalDuration = segmentSets.Count * segmentFlyDuration;
        yield return StartCoroutine(FlyAlongPointsRoutine(flightPoints, totalDuration, null));
    }

    /// Smooth arc-length flight along polyline with lookahead banking and pitch adjustment.
    private IEnumerator FlyAlongPointsRoutine(List<Vector3> pts, float duration, Action onComplete)
    {
        if (aircraft == null || pts == null || pts.Count < 2)
        {
            aircraftMovementRoutine = null;
            onComplete?.Invoke();
            yield break;
        }

        // Disable Animator if present so it does not overwrite the transform
        Animator anim = aircraft.GetComponent<Animator>();
        if (anim != null) anim.enabled = false;

        aircraft.SetActive(true);

        int count = pts.Count;
        float[] distances = new float[count];
        distances[0] = 0f;
        for (int i = 1; i < count; i++)
        {
            distances[i] = distances[i - 1] + Vector3.Distance(pts[i - 1], pts[i]);
        }

        float totalLength = distances[count - 1];
        if (totalLength <= 0.001f)
        {
            aircraft.transform.position = pts[count - 1];
            aircraftMovementRoutine = null;
            onComplete?.Invoke();
            yield break;
        }

        float totalDuration = Mathf.Max(0.1f, duration);
        float elapsed = 0f;

        Vector3 SamplePosition(float dist)
        {
            if (dist <= 0f) return pts[0];
            if (dist >= totalLength) return pts[count - 1];

            int seg = 0;
            for (int i = 0; i < count - 1; i++)
            {
                if (dist <= distances[i + 1])
                {
                    seg = i;
                    break;
                }
            }

            float segLen = distances[seg + 1] - distances[seg];
            float u = segLen > 0.0001f ? (dist - distances[seg]) / segLen : 0f;
            return Vector3.Lerp(pts[seg], pts[seg + 1], u);
        }

        Vector3 SampleDirection(float dist, float step = 10f)
        {
            Vector3 p1 = SamplePosition(dist);
            Vector3 p2 = SamplePosition(Mathf.Min(totalLength, dist + step));
            Vector3 d = p2 - p1;
            if (d.sqrMagnitude < 0.0001f && dist > step)
            {
                p1 = SamplePosition(dist - step);
                p2 = SamplePosition(dist);
                d = p2 - p1;
            }
            return d.sqrMagnitude > 0.0001f ? d.normalized : Vector3.forward;
        }

        Vector3 initialDir = SampleDirection(0f, 15f);
        aircraft.transform.position = pts[0];
        aircraft.transform.rotation = CalculateAircraftRotation(initialDir, 0f);

        float currentBank = 0f;

        while (elapsed < totalDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / totalDuration);
            // Smooth ease in and out for natural flight sensation
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            float currentDist = smoothT * totalLength;

            Vector3 currentPos = SamplePosition(currentDist);
            Vector3 currentDir = SampleDirection(currentDist, 10f);

            // Turn rate lookahead for natural wing banking
            Vector3 lookAheadDir = SampleDirection(Mathf.Min(totalLength, currentDist + 40f), 10f);
            float currentYaw = Mathf.Atan2(-currentDir.x, -currentDir.z) * Mathf.Rad2Deg;
            float futureYaw = Mathf.Atan2(-lookAheadDir.x, -lookAheadDir.z) * Mathf.Rad2Deg;
            float yawDelta = Mathf.DeltaAngle(currentYaw, futureYaw);

            float targetBank = Mathf.Clamp(-yawDelta * bankStrength, -maxBankAngle, maxBankAngle);
            currentBank = Mathf.Lerp(currentBank, targetBank, Time.deltaTime * 6f);

            Quaternion targetRot = CalculateAircraftRotation(currentDir, currentBank);

            aircraft.transform.position = currentPos;
            aircraft.transform.rotation = Quaternion.Slerp(aircraft.transform.rotation, targetRot, Time.deltaTime * rotationSmoothSpeed);

            yield return null;
        }

        aircraft.transform.position = pts[count - 1];
        Vector3 finalDir = SampleDirection(totalLength - 10f, 10f);
        aircraft.transform.rotation = CalculateAircraftRotation(finalDir, 0f);

        aircraftMovementRoutine = null;
        onComplete?.Invoke();
    }

    public Quaternion CalculateAircraftRotation(Vector3 direction, float bankAngle)
    {
        if (direction.sqrMagnitude < 0.0001f)
            return Quaternion.Euler(aircraftBaseXRotation, 0f, 180f);

        direction.Normalize();

        float horizontalDist = Mathf.Sqrt(direction.x * direction.x + direction.z * direction.z);
        float climbAngle = Mathf.Atan2(direction.y, Mathf.Max(0.001f, horizontalDist)) * Mathf.Rad2Deg;
        float pitchAdjust = Mathf.Clamp(climbAngle, -aircraftMaxXAdjustment, aircraftMaxXAdjustment);

        float yaw = Mathf.Atan2(-direction.x, -direction.z) * Mathf.Rad2Deg;
        float pitch = aircraftBaseXRotation - pitchAdjust;
        float roll = 180f + Mathf.Clamp(bankAngle, -maxBankAngle, maxBankAngle);

        return Quaternion.Euler(pitch, yaw, roll);
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private static bool IsValid(PathSegmentSet set)
    {
        return set != null && set.startPoint != null && set.endPoint != null;
    }

    private void StopRoutines()
    {
        if (drawingRoutine != null)
        {
            StopCoroutine(drawingRoutine);
            drawingRoutine = null;
        }

        if (aircraftMovementRoutine != null)
        {
            StopCoroutine(aircraftMovementRoutine);
            aircraftMovementRoutine = null;
        }

        isBuilding = false;
    }

    private void CreateDot(Vector3 worldPos, string dotName, Material dotMat)
    {
        // If a dot already exists here (end of one set == start of next), just restyle it.
        for (int i = 0; i < activeInstances.Count; i++)
        {
            GameObject existing = activeInstances[i];
            if (existing != null &&
                Vector3.Distance(existing.transform.position, worldPos) < 0.001f)
            {
                Renderer existingRend = existing.GetComponent<Renderer>();
                if (existingRend != null && dotMat != null)
                    existingRend.material = dotMat;
                return;
            }
        }

        GameObject dot;

        if (customDotPrefab != null)
        {
            dot = Instantiate(customDotPrefab, worldPos, Quaternion.identity, transform);
        }
        else
        {
            dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dot.transform.SetParent(transform, true);
        }

        dot.name = dotName;
        dot.transform.position = worldPos;
        dot.transform.localScale = Vector3.one * dotScale;

        Collider col = dot.GetComponent<Collider>();
        if (col != null)
            SafeDestroy(col);

        Renderer rend = dot.GetComponent<Renderer>();
        if (rend != null && dotMat != null)
            rend.material = dotMat;

        activeInstances.Add(dot);
    }

    private void ClearInstances()
    {
        for (int i = activeInstances.Count - 1; i >= 0; i--)
            if (activeInstances[i] != null)
                SafeDestroy(activeInstances[i]);

        activeInstances.Clear();
        segmentLines.Clear();
    }

    private static void SafeDestroy(UnityEngine.Object obj)
    {
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }

    private Material GetFallbackMaterial()
    {
        if (defaultFallbackMaterial != null)
            return defaultFallbackMaterial;

        if (cachedFallback != null)
            return cachedFallback;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        cachedFallback = new Material(shader);
        return cachedFallback;
    }
}