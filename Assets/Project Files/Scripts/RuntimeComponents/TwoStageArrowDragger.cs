using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;


#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TutorialFramework.RuntimeComponents
{
    /// <summary>
    /// Two-stage arrow dragging.
    ///
    /// STAGE 1:
    /// Start Position -> Horizontal Marker
    /// Horizontal movement ONLY.
    ///
    /// STAGE 2:
    /// Horizontal Marker -> Vertical Marker
    /// Vertical movement ONLY.
    ///
    /// The arrow is constrained to the actual world-space movement line.
    ///
    /// After the arrow reaches its vertical marker, the OCA/OCH buttons
    /// appear. On a click:
    ///   Correct -> show correctImage, hide buttons, fire OnArrowComplete.
    ///   Wrong   -> show wrongImage, keep buttons visible.
    /// The images stay on screen until the next click swaps them or the
    /// slide tears down.
    /// </summary>
    [DisallowMultipleComponent]
    public class TwoStageArrowDragger : MonoBehaviour
    {
        [Header("Positions")]

        public Transform startPosition;

        public Transform topAnchor;

        [Header("Line")]

        public LineRenderer shaftLine;

        [Tooltip("Thickness of the line.")]
        public float lineWidth = 0.025f;

        [Header("Targets")]

        public Transform horizontalMarker;

        public Transform verticalMarker;

        [Header("Movement Axes")]

        [Tooltip("Direction of the horizontal movement. Usually X axis.")]
        public Vector3 horizontalAxis = Vector3.right;

        [Tooltip("Direction of the vertical movement. Usually Y axis.")]
        public Vector3 verticalAxis = Vector3.up;

        [Header("Snap")]

        public float horizontalSnapRadius = 0.08f;

        public float verticalSnapRadius = 0.08f;

        [Header("Behaviour")]

        public bool bounceBackOnMiss = true;

        public float bounceDuration = 0.2f;

        [Header("Events")]

        public Action OnHorizontalSnapped;

        public Action OnVerticalSnapped;

        public Action OnArrowComplete;


        [Header("Identification")]

        public Button ocaButton;

        public Button ochButton;

        public bool isOCA;

        [Tooltip("UI image shown when the correct button is pressed.")]
        public GameObject correctImageObject;

        [Tooltip("UI image shown when the wrong button is pressed.")]
        public GameObject wrongImageObject;

        private bool waitingForIdentification;

        private UnityAction ocaButtonAction;

        private UnityAction ochButtonAction;

        private enum Phase
        {
            Idle,
            Horizontal,
            Vertical,
            Done
        }

        private Phase phase = Phase.Idle;

        private Camera cam;

        private bool dragging;

        private Vector3 actualStartPosition;

        private Vector3 horizontalLockedPosition;

        private Vector3 horizontalDirection;

        private Vector3 verticalDirection;

        private float horizontalTargetDistance;

        private float verticalTargetDistance;

        private bool configured;


        public bool IsComplete
        {
            get { return phase == Phase.Done; }
        }


        // =========================================================
        // CONFIGURE
        // =========================================================

        public void Configure(
            Transform start,
            Transform anchor,
            LineRenderer line,
            Transform hMarker,
            Transform vMarker,
            float hRadius,
            float vRadius)
        {
            startPosition = start;
            topAnchor = anchor;
            shaftLine = line;
            horizontalMarker = hMarker;
            verticalMarker = vMarker;

            horizontalSnapRadius = hRadius;
            verticalSnapRadius = vRadius;

            cam = Camera.main;

            SetupDirections();

            configured = true;

            ResetToStart();

            enabled = true;

            SetupLineRenderer();

            if (shaftLine != null)
            {
                shaftLine.positionCount = 0;
                shaftLine.enabled = false;
            }
        }


        // =========================================================
        // RESET
        // =========================================================

        public void ResetToStart()
        {
            dragging = false;

            SetupDirections();

            if (startPosition != null)
            {
                actualStartPosition =
                    startPosition.position;

                transform.position =
                    actualStartPosition;
            }
            else
            {
                actualStartPosition =
                    transform.position;
            }

            horizontalLockedPosition =
                actualStartPosition;

            CalculateHorizontalTarget();

            CalculateVerticalTarget();

            phase = Phase.Idle;

            if (shaftLine != null)
            {
                shaftLine.positionCount = 0;
                shaftLine.enabled = false;
            }
        }


        // =========================================================
        // LINE RENDERER SETUP
        // =========================================================

        private void SetupLineRenderer()
        {
            if (shaftLine == null)
            {
                return;
            }

            shaftLine.startWidth = lineWidth;
            shaftLine.endWidth = lineWidth;

            shaftLine.numCornerVertices = 4;
            shaftLine.numCapVertices = 4;

            shaftLine.positionCount = 0;
            shaftLine.enabled = false;
        }


        // =========================================================
        // DIRECTIONS
        // =========================================================

        private void SetupDirections()
        {
            horizontalDirection =
                horizontalAxis;

            if (horizontalDirection.sqrMagnitude < 0.0001f)
            {
                horizontalDirection =
                    Vector3.right;
            }

            horizontalDirection.Normalize();


            verticalDirection =
                verticalAxis;

            if (verticalDirection.sqrMagnitude < 0.0001f)
            {
                verticalDirection =
                    Vector3.up;
            }

            verticalDirection.Normalize();
        }


        // =========================================================
        // TARGET DISTANCES
        // =========================================================

        private void CalculateHorizontalTarget()
        {
            if (horizontalMarker == null)
            {
                horizontalTargetDistance = 0f;
                return;
            }

            Vector3 difference =
                horizontalMarker.position -
                actualStartPosition;

            horizontalTargetDistance =
                Vector3.Dot(
                    difference,
                    horizontalDirection);
        }


        private void CalculateVerticalTarget()
        {
            if (verticalMarker == null)
            {
                verticalTargetDistance = 0f;
                return;
            }

            Vector3 difference =
                verticalMarker.position -
                horizontalLockedPosition;

            verticalTargetDistance =
                Vector3.Dot(
                    difference,
                    verticalDirection);
        }


        // =========================================================
        // UPDATE
        // =========================================================

        private void Update()
        {
            if (!configured)
            {
                return;
            }

            if (cam == null)
            {
                cam = Camera.main;
            }

            if (cam == null)
            {
                return;
            }

            Vector2 screenPosition;

            bool pointerDown;
            bool pointerHeld;
            bool pointerUp;

            GetPointerInput(
                out screenPosition,
                out pointerDown,
                out pointerHeld,
                out pointerUp);


            // -----------------------------------------------------
            // START DRAG
            // -----------------------------------------------------

            if (pointerDown && !dragging)
            {
                TryBeginDrag(screenPosition);
            }


            // -----------------------------------------------------
            // CONTINUE DRAG
            // -----------------------------------------------------

            if (pointerHeld && dragging)
            {
                UpdateDrag(screenPosition);
            }


            // -----------------------------------------------------
            // RELEASE
            // -----------------------------------------------------

            if (pointerUp && dragging)
            {
                EndDrag();
            }


            // -----------------------------------------------------
            // DRAW LINE
            // -----------------------------------------------------

            UpdateShaft();
        }


        // =========================================================
        // INPUT
        // =========================================================

        private void GetPointerInput(
            out Vector2 screenPosition,
            out bool pointerDown,
            out bool pointerHeld,
            out bool pointerUp)
        {
            screenPosition =
                Vector2.zero;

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

                screenPosition = Mouse.current.position.ReadValue();
                pointerDown = isMouseDown;
                pointerHeld = isMouseHeld;
                pointerUp = isMouseUp;

                if (isMouseDown || isMouseHeld || isMouseUp)
                {
                    return;
                }
            }
#endif

            // 3. Fallback to Legacy Input (when Player Settings active input handling is set to "Both")
            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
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


        // =========================================================
        // BEGIN DRAG
        // =========================================================

        private void TryBeginDrag(
            Vector2 screenPosition)
        {
            if (phase == Phase.Done)
            {
                return;
            }

            Ray ray =
                cam.ScreenPointToRay(
                    screenPosition);

            RaycastHit hit;

            if (!Physics.Raycast(
                    ray,
                    out hit,
                    Mathf.Infinity))
            {
                return;
            }

            if (hit.transform != transform &&
                !hit.transform.IsChildOf(transform))
            {
                return;
            }

            dragging = true;


            // -----------------------------------------------------
            // FIRST DRAG
            // -----------------------------------------------------

            if (phase == Phase.Idle)
            {
                phase =
                    Phase.Horizontal;

                // Always start exactly at assigned start position.
                transform.position =
                    actualStartPosition;
            }
        }


        // =========================================================
        // UPDATE DRAG
        // =========================================================

        private void UpdateDrag(
            Vector2 screenPosition)
        {
            if (!dragging)
            {
                return;
            }

            if (phase == Phase.Horizontal)
            {
                DragHorizontal(screenPosition);
            }
            else if (phase == Phase.Vertical)
            {
                DragVertical(screenPosition);
            }
        }


        // =========================================================
        // HORIZONTAL DRAG
        // =========================================================

        private void DragHorizontal(
            Vector2 screenPosition)
        {
            Ray ray =
                cam.ScreenPointToRay(
                    screenPosition);

            Vector3 closestPoint;

            if (!GetClosestPointOnLine(
                    ray,
                    actualStartPosition,
                    horizontalDirection,
                    out closestPoint))
            {
                return;
            }

            Vector3 difference =
                closestPoint -
                actualStartPosition;

            float distance =
                Vector3.Dot(
                    difference,
                    horizontalDirection);


            // -----------------------------------------------------
            // LIMIT BETWEEN START AND HORIZONTAL MARKER
            // -----------------------------------------------------

            float clampedDistance;

            if (horizontalTargetDistance >= 0f)
            {
                clampedDistance =
                    Mathf.Clamp(
                        distance,
                        0f,
                        horizontalTargetDistance);
            }
            else
            {
                clampedDistance =
                    Mathf.Clamp(
                        distance,
                        horizontalTargetDistance,
                        0f);
            }


            transform.position =
                actualStartPosition +
                horizontalDirection *
                clampedDistance;


            // -----------------------------------------------------
            // TARGET REACHED
            // -----------------------------------------------------

            if (Mathf.Abs(
                    clampedDistance -
                    horizontalTargetDistance)
                <= horizontalSnapRadius)
            {
                CompleteHorizontal();
            }
        }


        // =========================================================
        // HORIZONTAL COMPLETE
        // =========================================================

        private void CompleteHorizontal()
        {
            if (phase != Phase.Horizontal)
            {
                return;
            }

            Vector3 target =
                actualStartPosition +
                horizontalDirection *
                horizontalTargetDistance;


            // -----------------------------------------------------
            // LOCK EXACTLY AT HORIZONTAL MARKER
            // -----------------------------------------------------

            transform.position =
                target;

            horizontalLockedPosition =
                target;


            CalculateVerticalTarget();


            // -----------------------------------------------------
            // MOVE TO NEXT PHASE
            // -----------------------------------------------------

            phase =
                Phase.Vertical;


            // IMPORTANT:
            // Stop the current drag.
            //
            // This prevents EndDrag() from treating this
            // as a missed drop and moving the arrow.
            dragging = false;


            OnHorizontalSnapped?.Invoke();
        }


        // =========================================================
        // VERTICAL DRAG
        // =========================================================

        private void DragVertical(
            Vector2 screenPosition)
        {
            Ray ray =
                cam.ScreenPointToRay(
                    screenPosition);

            Vector3 closestPoint;

            if (!GetClosestPointOnLine(
                    ray,
                    horizontalLockedPosition,
                    verticalDirection,
                    out closestPoint))
            {
                return;
            }

            Vector3 difference =
                closestPoint -
                horizontalLockedPosition;

            float distance =
                Vector3.Dot(
                    difference,
                    verticalDirection);


            // -----------------------------------------------------
            // LIMIT BETWEEN HORIZONTAL MARKER
            // AND FINAL VERTICAL MARKER
            // -----------------------------------------------------

            float clampedDistance;

            if (verticalTargetDistance >= 0f)
            {
                clampedDistance =
                    Mathf.Clamp(
                        distance,
                        0f,
                        verticalTargetDistance);
            }
            else
            {
                clampedDistance =
                    Mathf.Clamp(
                        distance,
                        verticalTargetDistance,
                        0f);
            }


            transform.position =
                horizontalLockedPosition +
                verticalDirection *
                clampedDistance;


            // -----------------------------------------------------
            // TARGET REACHED
            // -----------------------------------------------------

            if (Mathf.Abs(
                    clampedDistance -
                    verticalTargetDistance)
                <= verticalSnapRadius)
            {
                CompleteVertical();
            }
        }


        // =========================================================
        // VERTICAL COMPLETE
        // =========================================================

        private void CompleteVertical()
        {
            if (phase != Phase.Vertical)
            {
                return;
            }

            Vector3 finalPosition =
                horizontalLockedPosition +
                verticalDirection *
                verticalTargetDistance;

            transform.position =
                finalPosition;

            dragging = false;

            phase =
                Phase.Done;

            UpdateShaft();

            // IMPORTANT:
            // Do NOT call OnArrowComplete here.
            //
            // The arrow is only physically complete.
            // It still needs OCA/OCH identification.

            ShowIdentificationButtons();

            OnVerticalSnapped?.Invoke();
        }


        // =========================================================
        // RELEASE
        // =========================================================

        private void EndDrag()
        {
            dragging = false;

            if (phase == Phase.Horizontal)
            {
                BounceTo(
                    actualStartPosition);
            }
            else if (phase == Phase.Vertical)
            {
                BounceTo(
                    horizontalLockedPosition);
            }
        }


        // =========================================================
        // RAY -> MOVEMENT LINE
        // =========================================================

        private bool GetClosestPointOnLine(
            Ray ray,
            Vector3 lineOrigin,
            Vector3 lineDirection,
            out Vector3 closestPoint)
        {
            closestPoint =
                lineOrigin;

            Vector3 d1 =
                ray.direction.normalized;

            Vector3 d2 =
                lineDirection.normalized;

            Vector3 r =
                ray.origin -
                lineOrigin;

            float a =
                Vector3.Dot(d1, d1);

            float b =
                Vector3.Dot(d1, d2);

            float c =
                Vector3.Dot(d2, d2);

            float d =
                Vector3.Dot(d1, r);

            float e =
                Vector3.Dot(d2, r);

            float denominator =
                a * c -
                b * b;


            // Lines are almost parallel.
            if (Mathf.Abs(denominator) < 0.000001f)
            {
                float distanceAlongLine =
                    Vector3.Dot(
                        ray.origin -
                        lineOrigin,
                        d2);

                closestPoint =
                    lineOrigin +
                    d2 *
                    distanceAlongLine;

                return true;
            }


            float rayDistance =
                (b * e - c * d) /
                denominator;

            float lineDistance =
                (a * e - b * d) /
                denominator;


            closestPoint =
                lineOrigin +
                d2 *
                lineDistance;

            return true;
        }


        // =========================================================
        // BOUNCE
        // =========================================================

        private void BounceTo(
            Vector3 target)
        {
            if (!bounceBackOnMiss)
            {
                return;
            }

            transform.position =
                target;
        }


        // =========================================================
        // LINE
        // =========================================================

        private void UpdateShaft()
        {
            if (shaftLine == null)
            {
                return;
            }


            // -----------------------------------------------------
            // HIDE LINE BEFORE STAGE 2
            // -----------------------------------------------------

            if (phase != Phase.Vertical &&
                phase != Phase.Done)
            {
                shaftLine.positionCount = 0;
                shaftLine.enabled = false;
                return;
            }


            // -----------------------------------------------------
            // SHOW LINE DURING STAGE 2
            // -----------------------------------------------------

            shaftLine.enabled = true;

            shaftLine.positionCount = 2;


            // IMPORTANT:
            // Line starts at the horizontal marker.
            shaftLine.SetPosition(
                0,
                horizontalLockedPosition);


            // Line ends at the arrowhead.
            shaftLine.SetPosition(
                1,
                transform.position);
        }


        // =========================================================
        // CLEANUP
        // =========================================================

        public void Teardown()
        {
            dragging = false;

            if (shaftLine != null)
            {
                shaftLine.positionCount = 0;
                shaftLine.enabled = false;
            }

            HideIdentificationButtons();

            if (correctImageObject != null)
            {
                correctImageObject.SetActive(false);
            }

            if (wrongImageObject != null)
            {
                wrongImageObject.SetActive(false);
            }

            enabled = false;
        }


        // =========================================================
        // IDENTIFICATION BUTTONS
        // =========================================================

        private void ShowIdentificationButtons()
        {
            waitingForIdentification = true;

            if (correctImageObject != null)
            {
                correctImageObject.SetActive(false);
            }

            if (wrongImageObject != null)
            {
                wrongImageObject.SetActive(false);
            }

            if (ocaButton != null)
            {
                ocaButton.gameObject.SetActive(true);
            }

            if (ochButton != null)
            {
                ochButton.gameObject.SetActive(true);
            }

            RemoveIdentificationListeners();

            if (ocaButton != null)
            {
                ocaButtonAction =
                    OnOCAButtonPressed;

                ocaButton.onClick.AddListener(
                    ocaButtonAction);
            }

            if (ochButton != null)
            {
                ochButtonAction =
                    OnOCHButtonPressed;

                ochButton.onClick.AddListener(
                    ochButtonAction);
            }
        }


        private void HideIdentificationButtons()
        {
            waitingForIdentification = false;

            RemoveIdentificationListeners();

            if (ocaButton != null)
            {
                ocaButton.gameObject.SetActive(false);
            }

            if (ochButton != null)
            {
                ochButton.gameObject.SetActive(false);
            }
        }


        public void ConfigureIdentification(
            GameObject ocaButtonObject,
            GameObject ochButtonObject,
            bool arrowIsOCA,
            GameObject correctImage,
            GameObject wrongImage)
        {
            ocaButton = null;
            ochButton = null;

            if (ocaButtonObject != null)
            {
                ocaButton =
                    ocaButtonObject.GetComponent<Button>();
            }

            if (ochButtonObject != null)
            {
                ochButton =
                    ochButtonObject.GetComponent<Button>();
            }

            isOCA = arrowIsOCA;

            correctImageObject = correctImage;
            wrongImageObject = wrongImage;

            RemoveIdentificationListeners();

            HideIdentificationButtons();

            // Start with both images hidden.
            if (correctImageObject != null)
            {
                correctImageObject.SetActive(false);
            }

            if (wrongImageObject != null)
            {
                wrongImageObject.SetActive(false);
            }
        }


        private void RemoveIdentificationListeners()
        {
            if (ocaButton != null &&
                ocaButtonAction != null)
            {
                ocaButton.onClick.RemoveListener(
                    ocaButtonAction);
            }

            if (ochButton != null &&
                ochButtonAction != null)
            {
                ochButton.onClick.RemoveListener(
                    ochButtonAction);
            }

            ocaButtonAction = null;
            ochButtonAction = null;
        }


        private void OnOCAButtonPressed()
        {
            if (!waitingForIdentification)
            {
                return;
            }

            if (isOCA)
            {
                HandleCorrectIdentification();
            }
            else
            {
                HandleWrongIdentification();
            }
        }


        private void OnOCHButtonPressed()
        {
            if (!waitingForIdentification)
            {
                return;
            }

            if (!isOCA)
            {
                HandleCorrectIdentification();
            }
            else
            {
                HandleWrongIdentification();
            }
        }


        private void HandleCorrectIdentification()
        {
            // Swap images: hide wrong, show correct.
            if (wrongImageObject != null)
            {
                wrongImageObject.SetActive(false);
            }

            if (correctImageObject != null)
            {
                correctImageObject.SetActive(true);
            }

            // Buttons go away now that identification is done.
            HideIdentificationButtons();

            OnArrowComplete?.Invoke();
        }


        private void HandleWrongIdentification()
        {
            // Swap images: hide correct, show wrong.
            if (correctImageObject != null)
            {
                correctImageObject.SetActive(false);
            }

            if (wrongImageObject != null)
            {
                wrongImageObject.SetActive(true);
            }

            // Buttons stay visible so the user can try again.
        }
    }
}