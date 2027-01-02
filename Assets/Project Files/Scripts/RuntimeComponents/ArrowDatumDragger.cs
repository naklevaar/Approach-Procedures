using System;
using UnityEngine;
using DG.Tweening;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TutorialFramework.RuntimeComponents
{
    /// Free XY drag with optional clamps, snap to nearest marker on release.
    /// Used by ArrowDatumAction (Scene 05) to let the learner build the OCA/OCH arrow.
    [DisallowMultipleComponent]
    public class ArrowDatumDragger : MonoBehaviour
    {
        [Header("Anchors & Markers")]
        public Transform topAnchor;                       // where the shaft connects at the top
        public Transform shaftTransform;                  // optional: shaft object (with LineRenderer)
        public LineRenderer shaftLine;                    // optional: line renderer for the shaft
        public Transform[] markers = new Transform[2];    // [0] = OCA (lower/MSL), [1] = OCH (upper/threshold)

        [Header("Snap & Clamp")]
        public float snapRadius = 2f;
        public float minY = float.NegativeInfinity;
        public float maxY = float.PositiveInfinity;
        public float minX = float.NegativeInfinity;
        public float maxX = float.PositiveInfinity;
        public bool showShaftDuringDrag = true;

        [Header("Tween Timings")]
        public float snapDuration = 0.25f;
        public float returnDuration = 0.3f;

        [Header("Events")]
        public Action<int> OnSnappedToMarker;   // 0 or 1
        public Action OnReleasedFar;
        public Action OnFirstDrag;

        private Vector3 startPosition;
        private Camera cam;
        private bool isDragging;
        private bool locked;
        private bool firstDragFired;
        private Plane dragPlane;
        private Vector3 dragOffset;
        private int currentMarker = -1;
        private Tween activeTween;

        public bool HasSnapped => currentMarker >= 0;
        public int CurrentMarkerIndex => currentMarker;

        public void Configure(
            Transform anchor,
            Transform shaft,
            LineRenderer line,
            Transform markerOCA,
            Transform markerOCH,
            float radius,
            float clampMinY, float clampMaxY,
            float clampMinX, float clampMaxX)
        {
            topAnchor = anchor;
            shaftTransform = shaft;
            shaftLine = line;
            if (markers == null || markers.Length != 2) markers = new Transform[2];
            markers[0] = markerOCA;
            markers[1] = markerOCH;
            snapRadius = radius;
            minY = clampMinY;
            maxY = clampMaxY;
            minX = clampMinX;
            maxX = clampMaxX;

            startPosition = transform.position;
            cam = Camera.main;
            currentMarker = -1;
            locked = false;
            firstDragFired = false;
            enabled = true;

            UpdateShaft();
        }

        public void Teardown()
        {
            enabled = false;
            isDragging = false;
            if (activeTween != null && activeTween.IsActive()) { activeTween.Kill(); activeTween = null; }
        }

        public void BounceBack(Action onDone = null)
        {
            locked = true;
            currentMarker = -1;
            if (activeTween != null && activeTween.IsActive()) activeTween.Kill();
            activeTween = transform.DOMove(startPosition, returnDuration).SetEase(Ease.OutQuad)
                .OnComplete(() => { locked = false; onDone?.Invoke(); });
        }

        private void Update()
        {
            if (locked) { UpdateShaft(); return; }
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Vector2 screenPos = Vector2.zero;
            bool isDown = false, isHeld = false, isUp = false;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                screenPos = Mouse.current.position.ReadValue();
                isDown = Mouse.current.leftButton.wasPressedThisFrame;
                isHeld = Mouse.current.leftButton.isPressed;
                isUp = Mouse.current.leftButton.wasReleasedThisFrame;
            }
            else if (Touchscreen.current != null)
            {
                screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                isDown = Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
                isHeld = Touchscreen.current.primaryTouch.press.isPressed;
                isUp = Touchscreen.current.primaryTouch.press.wasReleasedThisFrame;
            }
#else
            screenPos = Input.mousePosition;
            isDown = Input.GetMouseButtonDown(0);
            isHeld = Input.GetMouseButton(0);
            isUp = Input.GetMouseButtonUp(0);
#endif

            if (isDown && !isDragging)
            {
                Ray ray = cam.ScreenPointToRay(screenPos);
                if (Physics.Raycast(ray, out RaycastHit hit))
                {
                    if (hit.transform == transform || hit.transform.IsChildOf(transform))
                    {
                        BeginDrag(screenPos);
                    }
                }
            }
            else if (isHeld && isDragging)
            {
                UpdateDrag(screenPos);
            }
            else if (isUp && isDragging)
            {
                EndDrag();
            }

            UpdateShaft();
        }

        private void BeginDrag(Vector2 screenPos)
        {
            if (activeTween != null && activeTween.IsActive()) activeTween.Kill();

            dragPlane = new Plane(-cam.transform.forward, transform.position);
            Ray ray = cam.ScreenPointToRay(screenPos);
            if (dragPlane.Raycast(ray, out float enter))
                dragOffset = transform.position - ray.GetPoint(enter);
            else dragOffset = Vector3.zero;

            isDragging = true;
            currentMarker = -1;

            if (!firstDragFired)
            {
                firstDragFired = true;
                OnFirstDrag?.Invoke();
            }
        }

        private void UpdateDrag(Vector2 screenPos)
        {
            Ray ray = cam.ScreenPointToRay(screenPos);
            if (dragPlane.Raycast(ray, out float enter))
            {
                Vector3 p = ray.GetPoint(enter) + dragOffset;
                p.x = Mathf.Clamp(p.x, minX, maxX);
                p.y = Mathf.Clamp(p.y, minY, maxY);
                transform.position = p;
            }
        }

        private void EndDrag()
        {
            isDragging = false;

            int nearest = -1;
            float nearestDist = float.MaxValue;

            for (int i = 0; i < markers.Length; i++)
            {
                if (markers[i] == null) continue;
                float d = Vector3.Distance(transform.position, markers[i].position);
                if (d <= snapRadius && d < nearestDist)
                {
                    nearestDist = d;
                    nearest = i;
                }
            }

            if (nearest >= 0)
            {
                Transform m = markers[nearest];
                currentMarker = nearest;
                locked = true;
                if (activeTween != null && activeTween.IsActive()) activeTween.Kill();
                activeTween = transform.DOMove(m.position, snapDuration).SetEase(Ease.OutBack)
                    .OnComplete(() =>
                    {
                        locked = false;
                        OnSnappedToMarker?.Invoke(nearest);
                    });
            }
            else
            {
                currentMarker = -1;
                OnReleasedFar?.Invoke();
            }
        }

        private void UpdateShaft()
        {
            if (topAnchor == null || shaftLine == null) return;

            if (!showShaftDuringDrag && !HasSnapped && !isDragging)
            {
                shaftLine.positionCount = 0;
                return;
            }

            shaftLine.positionCount = 2;
            shaftLine.SetPosition(0, topAnchor.position);
            shaftLine.SetPosition(1, transform.position);
        }
    }
}