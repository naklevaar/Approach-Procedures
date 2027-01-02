using System;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TutorialFramework.RuntimeComponents
{
    /// One draggable, N drop targets (each target is a collider).
    /// Detection is by raycast on release - target colliders must be on the same layer(s) the raycast hits.
    /// Snap position is the target's transform position.
    [DisallowMultipleComponent]
    public class MultiDropDragger : MonoBehaviour
    {
        [Header("Config (set by action at runtime)")]
        public Transform startPosition;
        public Transform[] targets = new Transform[3];
        public GameObject[] rewards = new GameObject[3];
        public float snapDuration = 0.25f;
        public float holdAtTargetDuration = 2.5f;
        public float returnDuration = 0.4f;

        [Header("Events")]
        public Action OnAllTargetsHit;

        private Camera cam;
        private bool dragging;
        private bool animating;
        private Plane dragPlane;
        private Vector3 dragOffset;
        private Tween activeTween;
        private readonly HashSet<int> hitTargets = new HashSet<int>();

        private void Start()
        {
            cam = Camera.main;
            EnsureCollider();
        }

        public void EnsureCollider()
        {
            var col = GetComponentInChildren<Collider>();
            if (col == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                var mf = GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    box.center = mf.sharedMesh.bounds.center;
                    Vector3 s = mf.sharedMesh.bounds.size;
                    box.size = new Vector3(Mathf.Max(s.x * 1.35f, 1f), Mathf.Max(s.y * 1.35f, 1f), Mathf.Max(s.z * 1.35f, 1f));
                }
                else
                {
                    box.size = Vector3.one * 2f;
                }
            }
        }

        public void Configure(
            Transform start,
            Transform[] targetList,
            GameObject[] rewardList,
            float snapDur,
            float returnDur,
            float holdDur)
        {
            startPosition = start;
            targets = targetList;
            rewards = rewardList;
            snapDuration = snapDur;
            returnDuration = returnDur;
            holdAtTargetDuration = holdDur;

            hitTargets.Clear();

            if (startPosition != null)
            {
                transform.position = startPosition.position;
                transform.rotation = startPosition.rotation;
            }

            EnsureCollider();

            foreach (var r in rewards)
                if (r != null) r.SetActive(false);
        }

        private void Update()
        {
            if (cam == null) cam = Camera.main;
            if (cam == null || startPosition == null) return;
            if (animating) return;
            if (hitTargets.Count >= targets.Length) return;

            GetPointerInput(out Vector2 screenPos, out bool isDown, out bool isHeld, out bool isUp);

            if (isDown && !dragging) TryBeginDrag(screenPos);
            else if (isHeld && dragging) UpdateDrag(screenPos);
            else if (isUp && dragging) EndDrag(screenPos);
        }

        private void GetPointerInput(out Vector2 screenPosition, out bool pointerDown, out bool pointerHeld, out bool pointerUp)
        {
            screenPosition = Vector2.zero;
            pointerDown = false;
            pointerHeld = false;
            pointerUp = false;

#if ENABLE_INPUT_SYSTEM
            // 1. Touchscreen input (Device Simulator & Mobile devices)
            if (Touchscreen.current != null)
            {
                var primaryTouch = Touchscreen.current.primaryTouch;
                bool isTouchDown = primaryTouch.press.wasPressedThisFrame;
                bool isTouchHeld = primaryTouch.press.isPressed;
                bool isTouchUp = primaryTouch.press.wasReleasedThisFrame;

                if (isTouchDown || isTouchHeld || isTouchUp)
                {
                    screenPosition = primaryTouch.position.ReadValue();
                    pointerDown = isTouchDown;
                    pointerHeld = isTouchHeld;
                    pointerUp = isTouchUp;
                    return;
                }
            }

            // 2. Mouse input (Game View & PC)
            if (Mouse.current != null)
            {
                bool isMouseDown = Mouse.current.leftButton.wasPressedThisFrame;
                bool isMouseHeld = Mouse.current.leftButton.isPressed;
                bool isMouseUp = Mouse.current.leftButton.wasReleasedThisFrame;

                if (isMouseDown || isMouseHeld || isMouseUp)
                {
                    screenPosition = Mouse.current.position.ReadValue();
                    pointerDown = isMouseDown;
                    pointerHeld = isMouseHeld;
                    pointerUp = isMouseUp;
                    return;
                }
            }
#endif

            // 3. Fallback to Legacy Input (when Player Settings active input handling is set to "Both")
            if (Input.touchCount > 0)
            {
                UnityEngine.Touch t = Input.GetTouch(0);
                screenPosition = t.position;
                pointerDown = (t.phase == UnityEngine.TouchPhase.Began);
                pointerHeld = (t.phase == UnityEngine.TouchPhase.Moved || t.phase == UnityEngine.TouchPhase.Stationary);
                pointerUp = (t.phase == UnityEngine.TouchPhase.Ended || t.phase == UnityEngine.TouchPhase.Canceled);
                return;
            }

            screenPosition = Input.mousePosition;
            pointerDown = Input.GetMouseButtonDown(0);
            pointerHeld = Input.GetMouseButton(0);
            pointerUp = Input.GetMouseButtonUp(0);
        }

        private void TryBeginDrag(Vector2 screenPos)
        {
            Ray ray = cam.ScreenPointToRay(screenPos);

            RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity);
            if (hits.Length == 0) return;

            bool hitSelf = false;
            foreach (var h in hits)
            {
                if (h.transform == transform || h.transform.IsChildOf(transform))
                {
                    hitSelf = true;
                    break;
                }
            }
            if (!hitSelf) return;

            dragPlane = new Plane(-cam.transform.forward, transform.position);
            if (dragPlane.Raycast(ray, out float enter))
                dragOffset = transform.position - ray.GetPoint(enter);
            else
                dragOffset = Vector3.zero;

            dragging = true;
        }

        private void UpdateDrag(Vector2 screenPos)
        {
            Ray ray = cam.ScreenPointToRay(screenPos);
            if (dragPlane.Raycast(ray, out float enter))
                transform.position = ray.GetPoint(enter) + dragOffset;
        }

        private void EndDrag(Vector2 screenPos)
        {
            dragging = false;

            // Raycast on release to see what's under the cursor
            Ray ray = cam.ScreenPointToRay(screenPos);

            // RaycastAll so we can skip the plane's own collider
            RaycastHit[] hits = Physics.RaycastAll(ray, Mathf.Infinity);

            // Sort by distance so nearest is first (though we'll filter anyway)
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            Transform hitTarget = null;

            foreach (var h in hits)
            {
                // Skip the dragged plane
                if (h.transform == transform || h.transform.IsChildOf(transform))
                    continue;

                // Skip already-hit targets
                int idx = IndexOfTarget(h.transform);
                if (idx < 0) continue;         // not one of our targets
                if (hitTargets.Contains(idx)) continue;   // already done

                hitTarget = h.transform;
                break;
            }

            if (hitTarget != null)
                HandleCorrectDrop(IndexOfTarget(hitTarget));
            else
                ReturnToStart();
        }

        /// Returns the index in `targets` for a given transform (checks self and parents).
        private int IndexOfTarget(Transform t)
        {
            if (t == null) return -1;

            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) continue;
                if (t == targets[i] || t.IsChildOf(targets[i]))
                    return i;
            }
            return -1;
        }

        private void HandleCorrectDrop(int targetIndex)
        {
            hitTargets.Add(targetIndex);
            animating = true;

            if (activeTween != null && activeTween.IsActive()) activeTween.Kill();

            activeTween = transform.DOMove(targets[targetIndex].position, snapDuration)
                .OnComplete(() =>
                {
                    if (targetIndex < rewards.Length && rewards[targetIndex] != null)
                        rewards[targetIndex].SetActive(true);

                    if (hitTargets.Count >= targets.Length)
                    {
                        animating = false;
                        OnAllTargetsHit?.Invoke();
                        return;
                    }

                    DOVirtual.DelayedCall(holdAtTargetDuration, () =>
                    {
                        activeTween = transform.DOMove(startPosition.position, returnDuration)
                            .SetEase(Ease.InOutQuad)
                            .OnComplete(() => { animating = false; });
                    });
                });
        }

        private void ReturnToStart()
        {
            animating = true;
            if (activeTween != null && activeTween.IsActive()) activeTween.Kill();

            activeTween = transform.DOMove(startPosition.position, returnDuration)
                .SetEase(Ease.OutQuad)
                .OnComplete(() => { animating = false; });
        }

        public void Teardown()
        {
            if (activeTween != null && activeTween.IsActive()) activeTween.Kill();
            dragging = false;
            animating = false;

            if (startPosition != null)
                transform.position = startPosition.position;

            hitTargets.Clear();

            foreach (var r in rewards)
                if (r != null) r.SetActive(false);

            enabled = false;
        }
    }
}