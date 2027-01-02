using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SmoothAutoLineDrawer : MonoBehaviour
{
    [Header("Line Renderer")]
    [SerializeField] private LineRenderer lineRenderer;

    [Header("Points")]
    [SerializeField] private Transform[] points;

    [Header("Dotted Line")]
    [SerializeField] private LineRenderer dottedLineRenderer;
    [SerializeField] private Transform[] dottedPoints;

    [Header("Dotted Line Settings")]
    [SerializeField] private float dashLength = 0.5f;
    [SerializeField] private float gapLength = 0.3f;

    [Header("Drawing Settings")]
    [SerializeField] private float drawSpeed = 2f;

    [Header("Smoothness")]
    [SerializeField] private float smoothness = 0.02f;

    private Coroutine drawCoroutine;
    private Coroutine dottedDrawCoroutine;

    private List<LineRenderer> dottedSegments = new List<LineRenderer>();

    private void OnEnable()
    {
        ResetLine();
        ResetDottedLine();

        StartDrawing();
        StartDottedDrawing();
    }

    private void OnDisable()
    {
        StopDrawing();
        StopDottedDrawing();
    }

    // =========================================================
    // NORMAL LINE
    // =========================================================

    public void StartDrawing()
    {
        if (drawCoroutine != null)
        {
            StopCoroutine(drawCoroutine);
        }

        drawCoroutine = StartCoroutine(DrawLine());
    }

    public void StopDrawing()
    {
        if (drawCoroutine != null)
        {
            StopCoroutine(drawCoroutine);
            drawCoroutine = null;
        }
    }

    public void ResetLine()
    {
        if (lineRenderer == null)
            return;

        lineRenderer.positionCount = 0;
    }

    private IEnumerator DrawLine()
    {
        if (lineRenderer == null)
        {
            Debug.LogError("Line Renderer is not assigned.");
            yield break;
        }

        if (points == null || points.Length < 2)
        {
            Debug.LogWarning("At least 2 Points are required.");
            yield break;
        }

        lineRenderer.positionCount = 1;
        lineRenderer.SetPosition(0, points[0].position);

        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector3 startPoint = points[i].position;
            Vector3 endPoint = points[i + 1].position;

            float distance = Vector3.Distance(startPoint, endPoint);

            if (distance <= 0.001f)
                continue;

            float duration = distance / drawSpeed;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(elapsed / duration);
                t = Mathf.SmoothStep(0f, 1f, t);

                Vector3 currentPosition = Vector3.Lerp(
                    startPoint,
                    endPoint,
                    t
                );

                lineRenderer.positionCount = i + 2;

                for (int p = 0; p <= i; p++)
                {
                    lineRenderer.SetPosition(
                        p,
                        points[p].position
                    );
                }

                lineRenderer.SetPosition(
                    i + 1,
                    currentPosition
                );

                yield return null;
            }

            lineRenderer.SetPosition(
                i + 1,
                endPoint
            );

            if (smoothness > 0)
            {
                yield return new WaitForSeconds(smoothness);
            }
        }

        drawCoroutine = null;
    }

    // =========================================================
    // DOTTED LINE
    // =========================================================

    public void StartDottedDrawing()
    {
        if (dottedDrawCoroutine != null)
        {
            StopCoroutine(dottedDrawCoroutine);
        }

        dottedDrawCoroutine = StartCoroutine(DrawDottedLine());
    }

    public void StopDottedDrawing()
    {
        if (dottedDrawCoroutine != null)
        {
            StopCoroutine(dottedDrawCoroutine);
            dottedDrawCoroutine = null;
        }
    }

    public void ResetDottedLine()
    {
        foreach (LineRenderer segment in dottedSegments)
        {
            if (segment != null)
            {
                Destroy(segment.gameObject);
            }
        }

        dottedSegments.Clear();

        if (dottedLineRenderer != null)
        {
            dottedLineRenderer.positionCount = 0;
            dottedLineRenderer.enabled = false;
        }
    }

    private IEnumerator DrawDottedLine()
    {
        if (dottedLineRenderer == null)
        {
            Debug.LogWarning("Dotted Line Renderer is not assigned.");
            yield break;
        }

        if (dottedPoints == null || dottedPoints.Length < 2)
        {
            Debug.LogWarning("At least 2 Dotted Points are required.");
            yield break;
        }

        if (dashLength <= 0f)
        {
            dashLength = 0.5f;
        }

        if (gapLength < 0f)
        {
            gapLength = 0.3f;
        }

        // Hide template LineRenderer
        dottedLineRenderer.positionCount = 0;
        dottedLineRenderer.enabled = false;

        for (int i = 0; i < dottedPoints.Length - 1; i++)
        {
            Vector3 startPoint = dottedPoints[i].position;
            Vector3 endPoint = dottedPoints[i + 1].position;

            float distance = Vector3.Distance(
                startPoint,
                endPoint
            );

            if (distance <= 0.001f)
                continue;

            Vector3 direction =
                (endPoint - startPoint).normalized;

            float currentDistance = 0f;

            while (currentDistance < distance)
            {
                // -----------------------------
                // DASH START
                // -----------------------------

                float remainingDistance =
                    distance - currentDistance;

                float currentDashLength =
                    Mathf.Min(
                        dashLength,
                        remainingDistance
                    );

                Vector3 dashStart =
                    startPoint +
                    direction * currentDistance;

                Vector3 dashEnd =
                    startPoint +
                    direction *
                    (currentDistance + currentDashLength);

                // Create dash
                LineRenderer dash =
                    CreateDottedSegment();

                dottedSegments.Add(dash);

                // Initially show only the start
                dash.positionCount = 2;
                dash.SetPosition(0, dashStart);
                dash.SetPosition(1, dashStart);

                // Smoothly draw this dash
                float dashDuration =
                    currentDashLength / drawSpeed;

                float elapsed = 0f;

                while (elapsed < dashDuration)
                {
                    elapsed += Time.deltaTime;

                    float t =
                        Mathf.Clamp01(
                            elapsed / dashDuration
                        );

                    t = Mathf.SmoothStep(0f, 1f, t);

                    Vector3 currentPosition =
                        Vector3.Lerp(
                            dashStart,
                            dashEnd,
                            t
                        );

                    dash.SetPosition(
                        1,
                        currentPosition
                    );

                    yield return null;
                }

                // Make sure dash reaches exact end
                dash.SetPosition(
                    1,
                    dashEnd
                );

                // Move forward by dash + gap
                currentDistance +=
                    currentDashLength + gapLength;

                if (smoothness > 0f)
                {
                    yield return new WaitForSeconds(
                        smoothness
                    );
                }
            }
        }

        dottedDrawCoroutine = null;
    }

    // =========================================================
    // CREATE EACH DASH SEGMENT
    // =========================================================

    private LineRenderer CreateDottedSegment()
    {
        GameObject dashObject =
            new GameObject("DottedSegment");

        dashObject.transform.SetParent(
            transform,
            true
        );

        LineRenderer newLine =
            dashObject.AddComponent<LineRenderer>();

        // Copy LineRenderer settings
        newLine.material =
            dottedLineRenderer.material;

        newLine.startWidth =
            dottedLineRenderer.startWidth;

        newLine.endWidth =
            dottedLineRenderer.endWidth;

        newLine.widthMultiplier =
            dottedLineRenderer.widthMultiplier;

        newLine.startColor =
            dottedLineRenderer.startColor;

        newLine.endColor =
            dottedLineRenderer.endColor;

        newLine.numCapVertices =
            dottedLineRenderer.numCapVertices;

        newLine.numCornerVertices =
            dottedLineRenderer.numCornerVertices;

        newLine.alignment =
            dottedLineRenderer.alignment;

        newLine.textureMode =
            dottedLineRenderer.textureMode;

        newLine.shadowCastingMode =
            dottedLineRenderer.shadowCastingMode;

        newLine.receiveShadows =
            dottedLineRenderer.receiveShadows;

        newLine.generateLightingData =
            dottedLineRenderer.generateLightingData;

        return newLine;
    }
}