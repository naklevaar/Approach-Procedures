using System;
using System.Collections;
using UnityEngine;

/// Shows a satellite and two parallel arrows between it and the aircraft
/// (satellite -> aircraft, then aircraft -> satellite), drawn with LineRenderers.
/// Arrowheads are made with the line's width curve, so no meshes or UI images are needed.
/// Arrows are anchored to the two transforms, so they follow if either one moves.
public class SatelliteLinkVisual : MonoBehaviour
{
    [Header("Objects")]
    [Tooltip("Satellite model (hidden at start, pops in when Play() is called).")]
    [SerializeField] private Transform satellite;

    [Tooltip("Aircraft transform the arrows point to / start from.")]
    [SerializeField] private Transform aircraft;

    [Header("Arrows (one LineRenderer each)")]
    [SerializeField] private LineRenderer satelliteToAircraft;
    [SerializeField] private LineRenderer aircraftToSatellite;

    [Header("Layout (all in WORLD units - match your scene scale)")]
    [Tooltip("World direction that looks 'sideways' on screen. The two arrows are pushed apart along this (made perpendicular to the link automatically).")]
    [SerializeField] private Vector3 offsetDirection = Vector3.right;

    [Tooltip("How far each arrow is pushed away from the centre line. Total gap between arrows = 2 x this.")]
    [SerializeField] private float parallelOffset = 0.4f;

    [Tooltip("Space left between each arrow end and the model, so arrows don't sink into the satellite/aircraft.")]
    [SerializeField] private float endGap = 0.5f;

    [Header("Arrow Look")]
    [Tooltip("Width of the arrow shaft (world units).")]
    [SerializeField] private float lineWidth = 0.2f;

    [Range(0.05f, 0.5f)]
    [Tooltip("Arrowhead length as a fraction of the arrow's length.")]
    [SerializeField] private float headLength = 0.2f;

    [Tooltip("Arrowhead width = shaft width x this.")]
    [SerializeField] private float headWidthMultiplier = 2.5f;

    [Header("Timing")]
    [SerializeField] private float satellitePopDuration = 0.5f;
    [SerializeField] private float arrowDrawDuration = 1f;
    [SerializeField] private float delayBetweenArrows = 0.3f;
    [SerializeField] private AnimationCurve ease = AnimationCurve.EaseInOut(0, 0, 1, 1);

    private class Arrow
    {
        public LineRenderer line;
        public Transform from;
        public Transform to;
        public float sideSign;
        public float progress;
    }

    private Arrow arrowA; // satellite -> aircraft
    private Arrow arrowB; // aircraft -> satellite
    private Vector3 satelliteScale = Vector3.one;
    private Coroutine routine;

    // =========================================================
    // SETUP
    // =========================================================

    private void Awake()
    {
        if (satellite != null)
            satelliteScale = satellite.localScale;

        arrowA = new Arrow { line = satelliteToAircraft, from = satellite, to = aircraft, sideSign = 1f };
        arrowB = new Arrow { line = aircraftToSatellite, from = aircraft, to = satellite, sideSign = -1f };

        ConfigureLine(arrowA);
        ConfigureLine(arrowB);

        HideAll();
    }

    private void ConfigureLine(Arrow a)
    {
        if (a.line == null) return;

        a.line.useWorldSpace = true;
        a.line.widthMultiplier = lineWidth;

        // Arrow = long thin shaft, then a sudden jump to a wide head that tapers to a point.
        // Keys line up with the vertex fractions used in UpdateArrow().
        float shaftEnd = 0.999f - headLength;
        float headStart = 1f - headLength;

        a.line.widthCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(shaftEnd, 1f),
            new Keyframe(headStart, headWidthMultiplier),
            new Keyframe(1f, 0f)
        );
    }

    // =========================================================
    // PUBLIC API
    // =========================================================

    /// Satellite pops in, arrow 1 draws, arrow 2 draws, then onComplete fires.
    public void Play(Action onComplete = null)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(PlayRoutine(onComplete));
    }

    /// Hides the satellite and arrows (for replay).
    public void ResetVisual()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        HideAll();
    }

    /// Shows the finished state instantly (satellite + both arrows fully drawn). Used by FastForward.
    public void ShowInstant()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        if (satellite != null)
        {
            satellite.localScale = satelliteScale;
            satellite.gameObject.SetActive(true);
        }

        ShowArrowInstant(arrowA);
        ShowArrowInstant(arrowB);
    }

    private void ShowArrowInstant(Arrow a)
    {
        if (a == null || a.line == null) return;

        a.line.enabled = true;
        a.progress = 1f;
        UpdateArrow(a);
    }

    // =========================================================
    // SEQUENCE
    // =========================================================

    private IEnumerator PlayRoutine(Action onComplete)
    {
        HideAll();

        // 1. Satellite pops in
        if (satellite != null)
        {
            satellite.localScale = Vector3.zero;
            satellite.gameObject.SetActive(true);

            float duration = Mathf.Max(0.01f, satellitePopDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = ease.Evaluate(Mathf.Clamp01(elapsed / duration));
                satellite.localScale = Vector3.LerpUnclamped(Vector3.zero, satelliteScale, t);
                yield return null;
            }

            satellite.localScale = satelliteScale;
        }

        // 2. Arrow 1: satellite -> aircraft
        yield return DrawArrow(arrowA);

        if (delayBetweenArrows > 0f)
            yield return new WaitForSeconds(delayBetweenArrows);

        // 3. Arrow 2: aircraft -> satellite
        yield return DrawArrow(arrowB);

        routine = null;
        onComplete?.Invoke();
    }

    private IEnumerator DrawArrow(Arrow a)
    {
        if (a.line == null || a.from == null || a.to == null)
            yield break;

        a.line.enabled = true;

        float duration = Mathf.Max(0.01f, arrowDrawDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            a.progress = Mathf.Max(0.001f, ease.Evaluate(Mathf.Clamp01(elapsed / duration)));
            UpdateArrow(a);
            yield return null;
        }

        a.progress = 1f;
        UpdateArrow(a);
    }

    // =========================================================
    // ARROW GEOMETRY
    // =========================================================

    // Keeps arrows glued to the satellite/aircraft if either moves.
    private void LateUpdate()
    {
        if (arrowA != null && arrowA.progress > 0f) UpdateArrow(arrowA);
        if (arrowB != null && arrowB.progress > 0f) UpdateArrow(arrowB);
    }

    private void UpdateArrow(Arrow a)
    {
        if (a.line == null || a.from == null || a.to == null) return;

        Vector3 fromPos = a.from.position;
        Vector3 toPos = a.to.position;

        Vector3 dir = toPos - fromPos;
        float dist = dir.magnitude;
        if (dist < 0.0001f) return;
        dir /= dist;

        // Sideways push, perpendicular to the link. Fallbacks avoid a zero vector
        // when offsetDirection happens to be parallel to the link.
        Vector3 side = Vector3.ProjectOnPlane(offsetDirection, dir);
        if (side.sqrMagnitude < 0.0001f) side = Vector3.Cross(dir, Vector3.forward);
        if (side.sqrMagnitude < 0.0001f) side = Vector3.Cross(dir, Vector3.right);
        side.Normalize();

        Vector3 offset = side * (parallelOffset * a.sideSign);
        float gap = Mathf.Min(endGap, dist * 0.4f);

        Vector3 start = fromPos + dir * gap + offset;
        Vector3 end = toPos - dir * gap + offset;
        Vector3 tip = Vector3.Lerp(start, end, a.progress);

        // 4 vertices at the same fractions as the width curve keys:
        // start, end of shaft, start of head, tip.
        a.line.positionCount = 4;
        a.line.SetPosition(0, start);
        a.line.SetPosition(1, Vector3.Lerp(start, tip, 0.999f - headLength));
        a.line.SetPosition(2, Vector3.Lerp(start, tip, 1f - headLength));
        a.line.SetPosition(3, tip);
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private void HideAll()
    {
        if (satellite != null)
        {
            satellite.localScale = satelliteScale;
            satellite.gameObject.SetActive(false);
        }

        ResetArrow(arrowA);
        ResetArrow(arrowB);
    }

    private void ResetArrow(Arrow a)
    {
        if (a == null) return;

        a.progress = 0f;

        if (a.line != null)
        {
            a.line.positionCount = 0;
            a.line.enabled = false;
        }
    }
}