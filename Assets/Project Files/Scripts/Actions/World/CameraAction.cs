//using System;
//using UnityEngine;
//using DG.Tweening;
//using TutorialFramework.Core;
//using TutorialFramework.RuntimeComponents;

//namespace TutorialFramework.Actions
//{
//    [Serializable]
//    public class CameraAction : TutorialAction
//    {
//        [Header("Dynamic Object Follow")]
//        [Tooltip("Tracking mode: FollowPositionOnly (moves with object without altering rotation) or None (static).")]
//        public CameraTrackingMode trackingMode = CameraTrackingMode.FollowPositionOnly;

//        [Tooltip("Object ID in TutorialObjectRegistry to follow.")]
//        public string targetObjectId;

//        [Tooltip("Offset to reach the visual center of the object (e.g. Y + 0.25 to focus on needle tip / lens center instead of bottom pivot).")]
//        public Vector3 targetCenterOffset = new Vector3(0, 0.25f, 0);

//        [Tooltip("If true, automatically calculates relative distance/offset from the object's visual center.")]
//        public bool autoCalculateOffset = true;

//        [Tooltip("Optional custom offset if autoCalculateOffset is unchecked.")]
//        public Vector3 customFollowOffset = Vector3.zero;

//        [Tooltip("Smoothing speed for follow movement (e.g., 5.0).")]
//        public float trackingSmoothSpeed = 5.0f;

//        [Header("Zoom Factor / Field Of View")]
//        [Tooltip("Camera Field Of View (e.g., 60 = normal overview, 35 = zoomed in on needle, 20 = close-up).")]
//        [Range(10f, 90f)]
//        public float fieldOfView = 50f;

//        [Header("Rotation & Axis Constraints")]
//        [Tooltip("Freezes the Y rotation (yaw) of the camera to its initial value.")]
//        public bool freezeYRotation = true;

//        [Tooltip("Freezes the X rotation (pitch) of the camera to its initial value.")]
//        public bool freezeXRotation = false;

//        [Tooltip("Freezes the Z rotation (roll) of the camera to its initial value.")]
//        public bool freezeZRotation = false;

//        [Tooltip("Freezes the vertical Y position so the camera stays level.")]
//        public bool freezeYPosition = false;

//        [Header("Initial Camera Placement")]
//        [Tooltip("Optional: Camera Anchor ID in scene to match initial placement.")]
//        public string cameraAnchorId;

//        public Vector3 targetPosition;
//        public Vector3 targetRotation;

//        [Header("Transition Settings")]
//        public float duration = 1.2f;
//        public Ease easeType = Ease.InOutCubic;

//        public override void Execute(TutorialContext context, Action onComplete)
//        {
//            if (context.Camera == null)
//            {
//                onComplete?.Invoke();
//                return;
//            }

//            ResolveInitialPlacement(out Vector3 destPos, out Vector3 destRot, out float destFov);

//            context.Camera.TransitionTo(destPos, destRot, destFov, duration, easeType, () =>
//            {
//                SetupTracking(context);
//                onComplete?.Invoke();
//            });

//            if (!WaitForCompletion)
//            {
//                SetupTracking(context);
//                onComplete?.Invoke();
//            }
//        }

//        private void SetupTracking(TutorialContext context)
//        {
//            if (trackingMode == CameraTrackingMode.None || string.IsNullOrEmpty(targetObjectId))
//            {
//                context.Camera.StopTracking();
//                return;
//            }

//            var target = TutorialObjectRegistry.Get(targetObjectId);
//            if (target != null)
//            {
//                context.Camera.StartTracking(
//                    target.transform, 
//                    trackingMode, 
//                    targetCenterOffset,
//                    customFollowOffset, 
//                    autoCalculateOffset, 
//                    trackingSmoothSpeed,
//                    freezeYRotation,
//                    freezeXRotation,
//                    freezeZRotation,
//                    freezeYPosition,
//                    fieldOfView
//                );
//            }
//        }

//        public override void ResetAction(TutorialContext context)
//        {
//            if (context.Camera != null)
//            {
//                context.Camera.KillActiveTween();
//                context.Camera.StopTracking();
//            }
//        }

//        public override void FastForward(TutorialContext context)
//        {
//            if (context.Camera != null)
//            {
//                ResolveInitialPlacement(out Vector3 destPos, out Vector3 destRot, out float destFov);
//                context.Camera.SetInstant(destPos, destRot, destFov);
//                SetupTracking(context);
//            }
//        }

//        private void ResolveInitialPlacement(out Vector3 pos, out Vector3 rot, out float fov)
//        {
//            pos = targetPosition;
//            rot = targetRotation;
//            fov = fieldOfView > 0 ? fieldOfView : 50f;

//            if (!string.IsNullOrEmpty(cameraAnchorId))
//            {
//                var anchor = TutorialObjectRegistry.Get(cameraAnchorId);
//                if (anchor != null)
//                {
//                    pos = anchor.transform.position;
//                    rot = anchor.transform.eulerAngles;

//                    var camComp = anchor.GetComponent<Camera>();
//                    if (camComp != null)
//                    {
//                        fov = camComp.fieldOfView;
//                    }
//                }
//            }
//        }
//    }
//}

using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;
using System.Collections.Generic;

namespace TutorialFramework.Actions
{
    [Serializable]
    public class CameraAction : TutorialAction
    {
        [Header("Dynamic Object Follow")]
        [Tooltip("Tracking mode: FollowPositionOnly (moves with object without altering rotation) or None (static).")]
        public CameraTrackingMode trackingMode = CameraTrackingMode.FollowPositionOnly;

        [Tooltip("Object ID in TutorialObjectRegistry to follow.")]
        public string targetObjectId;

        [Tooltip("Offset to reach the visual center of the object (e.g. Y + 0.25 to focus on needle tip / lens center instead of bottom pivot).")]
        public Vector3 targetCenterOffset = new Vector3(0, 0.25f, 0);

        [Tooltip("If true, automatically calculates relative distance/offset from the object's visual center.")]
        public bool autoCalculateOffset = true;

        [Tooltip("Optional custom offset if autoCalculateOffset is unchecked.")]
        public Vector3 customFollowOffset = Vector3.zero;

        [Tooltip("Smoothing speed for follow movement (e.g., 5.0).")]
        public float trackingSmoothSpeed = 5.0f;

        [Header("Zoom Factor / Field Of View")]
        [Tooltip("Camera Field Of View (e.g., 60 = normal overview, 35 = zoomed in on needle, 20 = close-up).")]
        [Range(10f, 90f)]
        public float fieldOfView = 50f;

        [Header("Rotation & Axis Constraints")]
        [Tooltip("Freezes the Y rotation (yaw) of the camera to its initial value.")]
        public bool freezeYRotation = true;

        [Tooltip("Freezes the X rotation (pitch) of the camera to its initial value.")]
        public bool freezeXRotation = false;

        [Tooltip("Freezes the Z rotation (roll) of the camera to its initial value.")]
        public bool freezeZRotation = false;

        [Tooltip("Freezes the vertical Y position so the camera stays level.")]
        public bool freezeYPosition = false;

        [Header("Initial Camera Placement")]
        [Tooltip("Optional: Camera Anchor ID in scene to match initial placement.")]
        public string cameraAnchorId;

        public Vector3 targetPosition;
        public Vector3 targetRotation;

        [Header("Transition Settings")]
        public float duration = 1.2f;
        public Ease easeType = Ease.InOutCubic;

        // ============================================================
        // FREE LOOK
        // ============================================================

        [Header("Free Look")]
        [Tooltip("If enabled, the user can rotate the camera using mouse drag or touch drag for the entire slide.")]
        public bool enableFreeLook = false;

        // ============================================================
// OBJECT TOGGLES
// ============================================================

[Header("Object Toggles (before the camera moves)")]
[Tooltip("GameObjects to enable before the camera transition starts.")]
public List<string> objectsToEnable = new List<string>();

[Tooltip("GameObjects to disable before the camera transition starts.")]
public List<string> objectsToDisable = new List<string>();

[Header("Object Toggles (after the camera arrives)")]
[Tooltip("Optional: GameObjects to enable once the camera has reached its destination.")]
public List<string> objectsToEnableOnComplete = new List<string>();

[Tooltip("Optional: GameObjects to disable once the camera has reached its destination.")]
public List<string> objectsToDisableOnComplete = new List<string>();

        [Tooltip("Mouse/touch rotation sensitivity.")]
        public float freeLookSensitivity = 0.15f;

        [Tooltip("How smoothly the camera follows the user's drag.")]
        public float freeLookSmoothSpeed = 8f;

        [Tooltip("Minimum X/Pitch rotation allowed.")]
        public float freeLookMinX = -60f;

        [Tooltip("Maximum X/Pitch rotation allowed.")]
        public float freeLookMaxX = 60f;

        [Tooltip("Minimum Y/Yaw rotation allowed.")]
        public float freeLookMinY = -90f;

        [Tooltip("Maximum Y/Yaw rotation allowed.")]
        public float freeLookMaxY = 90f;

        private FreeLookController freeLookController;

        public override void Execute(TutorialContext context, Action onComplete)
        {
            if (context.Camera == null)
            {
                onComplete?.Invoke();
                return;
            }

            // ---- Toggle objects BEFORE the camera move ----
            ToggleObjects(objectsToEnable, true);
            ToggleObjects(objectsToDisable, false);

            ResolveInitialPlacement(
                out Vector3 destPos,
                out Vector3 destRot,
                out float destFov
            );

            context.Camera.TransitionTo(
                destPos,
                destRot,
                destFov,
                duration,
                easeType,
                () =>
                {
                    SetupTracking(context);
                    SetupFreeLook(context);

                    // ---- Toggle objects AFTER the camera arrives ----
                    ToggleObjects(objectsToEnableOnComplete, true);
                    ToggleObjects(objectsToDisableOnComplete, false);

                    onComplete?.Invoke();
                }
            );

            if (!WaitForCompletion)
            {
                SetupTracking(context);
                SetupFreeLook(context);

                ToggleObjects(objectsToEnableOnComplete, true);
                ToggleObjects(objectsToDisableOnComplete, false);

                onComplete?.Invoke();
            }
        }

        private void SetupTracking(TutorialContext context)
        {
            if (trackingMode == CameraTrackingMode.None ||
                string.IsNullOrEmpty(targetObjectId))
            {
                context.Camera.StopTracking();
                return;
            }

            var target = TutorialObjectRegistry.Get(targetObjectId);

            if (target != null)
            {
                context.Camera.StartTracking(
                    target.transform,
                    trackingMode,
                    targetCenterOffset,
                    customFollowOffset,
                    autoCalculateOffset,
                    trackingSmoothSpeed,
                    freezeYRotation,
                    freezeXRotation,
                    freezeZRotation,
                    freezeYPosition,
                    fieldOfView
                );
            }
        }

        private void ToggleObjects(List<string> ids, bool active)
        {
            if (ids == null) return;
            foreach (var id in ids)
            {
                if (string.IsNullOrWhiteSpace(id)) continue;
                var o = TutorialObjectRegistry.Get(id);
                if (o != null) o.gameObject.SetActive(active);
            }
        }

        // ============================================================
        // FREE LOOK SETUP
        // ============================================================

        private void SetupFreeLook(TutorialContext context)
        {
            StopFreeLook();

            if (!enableFreeLook || context.Camera == null)
                return;

            Camera camera = context.Camera.GetComponent<Camera>();

            if (camera == null)
                camera = Camera.main;

            if (camera == null)
                return;

            freeLookController =
                camera.gameObject.GetComponent<FreeLookController>();

            if (freeLookController == null)
            {
                freeLookController =
                    camera.gameObject.AddComponent<FreeLookController>();
            }

            freeLookController.Initialize(
                freeLookSensitivity,
                freeLookSmoothSpeed,
                freeLookMinX,
                freeLookMaxX,
                freeLookMinY,
                freeLookMaxY
            );
        }

        private void StopFreeLook()
        {
            if (freeLookController != null)
            {
                UnityEngine.Object.Destroy(freeLookController);
                freeLookController = null;
            }
        }

        public override void ResetAction(TutorialContext context)
        {
            if (context.Camera != null)
            {
                context.Camera.KillActiveTween();
                context.Camera.StopTracking();
            }

            StopFreeLook();
        }

        public override void FastForward(TutorialContext context)
        {
            if (context.Camera != null)
            {
                ResolveInitialPlacement(
                    out Vector3 destPos,
                    out Vector3 destRot,
                    out float destFov
                );

                context.Camera.SetInstant(
                    destPos,
                    destRot,
                    destFov
                );

                SetupTracking(context);
                SetupFreeLook(context);
            }
        }

        private void ResolveInitialPlacement(
            out Vector3 pos,
            out Vector3 rot,
            out float fov)
        {
            pos = targetPosition;
            rot = targetRotation;
            fov = fieldOfView > 0 ? fieldOfView : 50f;

            if (!string.IsNullOrEmpty(cameraAnchorId))
            {
                var anchor = TutorialObjectRegistry.Get(cameraAnchorId);

                if (anchor != null)
                {
                    pos = anchor.transform.position;
                    rot = anchor.transform.eulerAngles;

                    var camComp = anchor.GetComponent<Camera>();

                    if (camComp != null)
                    {
                        fov = camComp.fieldOfView;
                    }
                }
            }
        }
    }

    // ================================================================
    // SMOOTH FREE LOOK CONTROLLER
    // ================================================================

    public class FreeLookController : MonoBehaviour
    {
        private float sensitivity = 0.15f;
        private float smoothSpeed = 8f;

        private float minX = -60f;
        private float maxX = 60f;

        private float minY = -90f;
        private float maxY = 90f;

        private float targetX;
        private float targetY;

        private float currentX;
        private float currentY;

        private Vector2 lastPointerPosition;

        private bool mouseDragging;
        private bool touchDragging;

        public void Initialize(
            float sensitivity,
            float smoothSpeed,
            float minX,
            float maxX,
            float minY,
            float maxY)
        {
            this.sensitivity = sensitivity;
            this.smoothSpeed = Mathf.Max(0.01f, smoothSpeed);

            this.minX = minX;
            this.maxX = maxX;

            this.minY = minY;
            this.maxY = maxY;

            Vector3 currentRotation = transform.localEulerAngles;

            currentX = NormalizeAngle(currentRotation.x);
            currentY = NormalizeAngle(currentRotation.y);

            currentX = Mathf.Clamp(
                currentX,
                this.minX,
                this.maxX
            );

            currentY = Mathf.Clamp(
                currentY,
                this.minY,
                this.maxY
            );

            targetX = currentX;
            targetY = currentY;
        }

        private void Update()
        {
            HandleMouse();
            HandleTouch();

            SmoothCameraRotation();
        }

        // ============================================================
        // MOUSE
        // ============================================================

        private void HandleMouse()
        {
            if (Mouse.current == null)
                return;

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                mouseDragging = true;

                lastPointerPosition =
                    Mouse.current.position.ReadValue();
            }

            if (Mouse.current.leftButton.wasReleasedThisFrame)
            {
                mouseDragging = false;
            }

            if (!mouseDragging)
                return;

            Vector2 currentPointerPosition =
                Mouse.current.position.ReadValue();

            Vector2 delta =
                currentPointerPosition - lastPointerPosition;

            lastPointerPosition = currentPointerPosition;

            AddLookInput(delta);
        }

        // ============================================================
        // TOUCH
        // ============================================================

        private void HandleTouch()
        {
            if (Touchscreen.current == null)
                return;

            var touch = Touchscreen.current.primaryTouch;

            if (touch.press.wasPressedThisFrame)
            {
                touchDragging = true;

                lastPointerPosition =
                    touch.position.ReadValue();
            }

            if (touch.press.wasReleasedThisFrame)
            {
                touchDragging = false;
            }

            if (!touchDragging)
                return;

            Vector2 currentPointerPosition =
                touch.position.ReadValue();

            Vector2 delta =
                currentPointerPosition - lastPointerPosition;

            lastPointerPosition = currentPointerPosition;

            AddLookInput(delta);
        }

        // ============================================================
        // LOOK INPUT
        // ============================================================

        private void AddLookInput(Vector2 delta)
        {
            targetY += delta.x * sensitivity;
            targetX -= delta.y * sensitivity;

            targetX = Mathf.Clamp(
                targetX,
                minX,
                maxX
            );

            targetY = Mathf.Clamp(
                targetY,
                minY,
                maxY
            );
        }

        // ============================================================
        // SMOOTH ROTATION
        // ============================================================

        private void SmoothCameraRotation()
        {
            float smoothFactor =
                1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);

            currentX = Mathf.Lerp(
                currentX,
                targetX,
                smoothFactor
            );

            currentY = Mathf.Lerp(
                currentY,
                targetY,
                smoothFactor
            );

            transform.localRotation =
                Quaternion.Euler(
                    currentX,
                    currentY,
                    0f
                );
        }

        private float NormalizeAngle(float angle)
        {
            if (angle > 180f)
                angle -= 360f;

            return angle;
        }

        private void OnDestroy()
        {
            mouseDragging = false;
            touchDragging = false;
        }
    }
}