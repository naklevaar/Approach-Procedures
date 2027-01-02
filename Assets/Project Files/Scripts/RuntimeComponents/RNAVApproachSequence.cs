
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// RNAV visual teaching sequence for Unity 6.3.
///
/// 1. Left VOR reference point -> convergence point.
/// 2. Right VOR reference point -> convergence point.
/// 3. Aircraft -> convergence point -> runway endpoint.
///
/// Plays once and leaves all three lines visible.
/// This is a visual teaching illustration, not real RNAV guidance.
/// </summary>
public class RNAVApproachSequence : MonoBehaviour
{
    [Header("UI Trigger")]
    [SerializeField] private Button showPathButton;

    [Header("Reference Points")]
    [SerializeField] private Transform leftVORLineStart;
    [SerializeField] private Transform rightVORLineStart;
    [SerializeField] private Transform convergencePoint;
    [SerializeField] private Transform aircraftPoint;
    [SerializeField] private Transform runwayEndPoint;

    [Header("Line Renderers")]
    [SerializeField] private LineRenderer leftVORLine;
    [SerializeField] private LineRenderer rightVORLine;
    [SerializeField] private LineRenderer aircraftToRunwayLine;

    [Header("Animation Timing")]
    [Min(0.1f)]
    [SerializeField] private float firstLineDuration = 1.5f;

    [Min(0.1f)]
    [SerializeField] private float secondLineDuration = 1.5f;

    [Min(0.1f)]
    [SerializeField] private float aircraftPathDuration = 2.5f;

    [Min(0f)]
    [SerializeField] private float pauseBetweenLines = 0.25f;

    [Header("Line Placement")]
    [Tooltip("Vertical offset to help prevent the lines from clipping into the ground.")]
    [SerializeField] private float heightOffset = 0.15f;

    private bool hasPlayed;
    private bool isPlaying;

    private void Awake()
    {
        ConfigureLine(leftVORLine);
        ConfigureLine(rightVORLine);
        ConfigureLine(aircraftToRunwayLine);

        if (showPathButton != null)
        {
            showPathButton.onClick.AddListener(PlaySequence);
        }
        else
        {
            Debug.LogWarning(
                "[RNAVApproachSequence] Show Path Button is not assigned.",
                this);
        }
    }

    private void OnDestroy()
    {
        if (showPathButton != null)
        {
            showPathButton.onClick.RemoveListener(PlaySequence);
        }
    }

    public void PlaySequence()
    {
        if (hasPlayed || isPlaying)
            return;

        if (!ValidateAssignments())
            return;

        StartCoroutine(PlaySequenceRoutine());
    }

    private IEnumerator PlaySequenceRoutine()
    {
        isPlaying = true;

        if (showPathButton != null)
            showPathButton.interactable = false;

        Vector3 meetingPoint = GetPosition(convergencePoint);

        // STAGE 1: Draw from the left VOR reference point.
        yield return DrawLine(
            leftVORLine,
            new Vector3[]
            {
                GetPosition(leftVORLineStart),
                meetingPoint
            },
            firstLineDuration);

        if (pauseBetweenLines > 0f)
            yield return new WaitForSeconds(pauseBetweenLines);

        // STAGE 2: Draw from the right VOR reference point.
        yield return DrawLine(
            rightVORLine,
            new Vector3[]
            {
                GetPosition(rightVORLineStart),
                meetingPoint
            },
            secondLineDuration);

        if (pauseBetweenLines > 0f)
            yield return new WaitForSeconds(pauseBetweenLines);

        // STAGE 3: Aircraft -> meeting point -> runway.
        // The middle vertex is exactly the same convergence point.
        yield return DrawLine(
            aircraftToRunwayLine,
            new Vector3[]
            {
                GetPosition(aircraftPoint),
                meetingPoint,
                GetPosition(runwayEndPoint)
            },
            aircraftPathDuration);

        // Keep all three completed lines visible.
        hasPlayed = true;
        isPlaying = false;

        // The sequence plays only once.
        if (showPathButton != null)
            showPathButton.interactable = false;
    }

    private IEnumerator DrawLine(
        LineRenderer line,
        Vector3[] pathPoints,
        float duration)
    {
        if (line == null || pathPoints == null || pathPoints.Length < 2)
            yield break;

        line.enabled = true;
        line.useWorldSpace = true;
        line.positionCount = pathPoints.Length;

        // Begin with a line of zero visible length.
        for (int i = 0; i < pathPoints.Length; i++)
            line.SetPosition(i, pathPoints[0]);

        float totalLength = GetPathLength(pathPoints);
        float elapsed = 0f;
        duration = Mathf.Max(0.1f, duration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / duration);
            float currentDistance = progress * totalLength;

            UpdateDrawnPath(line, pathPoints, currentDistance);

            yield return null;
        }

        // Guarantee exact final positions.
        for (int i = 0; i < pathPoints.Length; i++)
            line.SetPosition(i, pathPoints[i]);
    }

    private void UpdateDrawnPath(
        LineRenderer line,
        Vector3[] points,
        float distance)
    {
        line.SetPosition(0, points[0]);

        float remainingDistance = distance;

        for (int i = 1; i < points.Length; i++)
        {
            float segmentLength =
                Vector3.Distance(points[i - 1], points[i]);

            if (remainingDistance >= segmentLength)
            {
                line.SetPosition(i, points[i]);
                remainingDistance -= segmentLength;
            }
            else
            {
                float t = segmentLength > 0.0001f
                    ? remainingDistance / segmentLength
                    : 1f;

                Vector3 currentTip =
                    Vector3.Lerp(points[i - 1], points[i], t);

                line.SetPosition(i, currentTip);

                // Keep later vertices at the moving tip until reached.
                for (int j = i + 1; j < points.Length; j++)
                    line.SetPosition(j, currentTip);

                return;
            }
        }
    }

    private float GetPathLength(Vector3[] points)
    {
        float total = 0f;

        for (int i = 1; i < points.Length; i++)
        {
            total += Vector3.Distance(
                points[i - 1],
                points[i]);
        }

        return total;
    }

    private Vector3 GetPosition(Transform point)
    {
        return point.position + Vector3.up * heightOffset;
    }

    private void ConfigureLine(LineRenderer line)
    {
        if (line == null)
            return;

        line.useWorldSpace = true;
        line.positionCount = 0;
        line.enabled = false;
        line.numCapVertices = 4;
        line.numCornerVertices = 4;
    }

    private bool ValidateAssignments()
    {
        if (leftVORLineStart == null ||
            rightVORLineStart == null ||
            convergencePoint == null ||
            aircraftPoint == null ||
            runwayEndPoint == null)
        {
            Debug.LogError(
                "[RNAVApproachSequence] Assign all five reference points.",
                this);

            return false;
        }

        if (leftVORLine == null ||
            rightVORLine == null ||
            aircraftToRunwayLine == null)
        {
            Debug.LogError(
                "[RNAVApproachSequence] Assign all three Line Renderers.",
                this);

            return false;
        }

        return true;
    }
}
