using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class MaskedImageZoomPan : MonoBehaviour,
    IPointerDownHandler,
    IPointerUpHandler,
    IDragHandler,
    IScrollHandler
{
    [Header("Image To Zoom & Move")]
    [SerializeField] private RectTransform imageToMove;

    [Header("Zoom Settings")]
    [SerializeField] private float zoomSpeed = 0.15f;
    [SerializeField] private float minZoom = 1f;
    [SerializeField] private float maxZoom = 4f;

    [Header("Move Settings")]
    [SerializeField] private float moveSpeed = 1f;

    [Header("Optional")]
    [SerializeField] private bool keepImageInsideMask = false;

    private Canvas canvas;

    private Vector2 lastPointerPosition;
    private bool isDragging;

    private float currentZoom = 1f;

    private Vector2 lastTouchPosition1;
    private Vector2 lastTouchPosition2;

    private bool wasTwoFingerTouching;


    // =========================================================
    // START
    // =========================================================

    private void Awake()
    {
        if (imageToMove == null)
        {
            Debug.LogError(
                "MaskedImageZoomPan: Image To Zoom & Move is not assigned."
            );

            return;
        }

        canvas = GetComponentInParent<Canvas>();

        // Take the current image scale as starting zoom
        currentZoom = imageToMove.localScale.x;
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (imageToMove == null)
            return;

        HandleMouseZoom();
        HandleTouch();
    }


    // =========================================================
    // POINTER DOWN
    // =========================================================

    public void OnPointerDown(PointerEventData eventData)
    {
        if (imageToMove == null)
            return;

        lastPointerPosition = eventData.position;

        isDragging = true;
    }


    // =========================================================
    // POINTER UP
    // =========================================================

    public void OnPointerUp(PointerEventData eventData)
    {
        isDragging = false;
    }


    // =========================================================
    // MOUSE / POINTER PAN
    // =========================================================

    public void OnDrag(PointerEventData eventData)
    {
        if (imageToMove == null)
            return;

        if (!isDragging)
            return;

        Vector2 delta =
            eventData.position - lastPointerPosition;

        MoveImage(delta * moveSpeed);

        lastPointerPosition = eventData.position;
    }


    // =========================================================
    // UI SCROLL
    // =========================================================

    public void OnScroll(PointerEventData eventData)
    {
        if (imageToMove == null)
            return;

        float scrollValue =
            eventData.scrollDelta.y;

        if (Mathf.Abs(scrollValue) < 0.01f)
            return;

        ZoomFromScroll(scrollValue);
    }


    // =========================================================
    // MOUSE WHEEL ZOOM
    // =========================================================

    private void HandleMouseZoom()
    {
        if (Mouse.current == null)
            return;

        // Don't use mouse wheel while touching the screen
        if (Touchscreen.current != null)
        {
            if (Touchscreen.current.primaryTouch.press.isPressed)
                return;
        }

        Vector2 scroll =
            Mouse.current.scroll.ReadValue();

        float scrollY = scroll.y;

        if (Mathf.Abs(scrollY) < 0.01f)
            return;

        ZoomFromScroll(scrollY);
    }


    // =========================================================
    // MOUSE ZOOM
    // =========================================================

    private void ZoomFromScroll(float scrollValue)
    {
        if (Mathf.Abs(scrollValue) < 0.01f)
            return;

        /*
         * Mouse wheel usually returns values such as:
         * +120 = scroll up
         * -120 = scroll down
         *
         * Normalize it so one wheel movement gives
         * a visible but smooth zoom.
         */

        float direction =
            Mathf.Sign(scrollValue);

        float zoomMultiplier =
            1f + zoomSpeed;

        if (direction > 0)
        {
            // Zoom IN
            SetZoom(
                currentZoom * zoomMultiplier
            );
        }
        else
        {
            // Zoom OUT
            SetZoom(
                currentZoom / zoomMultiplier
            );
        }
    }


    // =========================================================
    // TOUCH
    // =========================================================

    private void HandleTouch()
    {
        if (Touchscreen.current == null)
            return;

        var touches =
            Touchscreen.current.touches;

        int pressedTouchCount = 0;

        TouchControl touch1 = null;
        TouchControl touch2 = null;

        for (int i = 0; i < touches.Count; i++)
        {
            if (!touches[i].press.isPressed)
                continue;

            if (pressedTouchCount == 0)
            {
                touch1 = touches[i];
            }
            else if (pressedTouchCount == 1)
            {
                touch2 = touches[i];
            }

            pressedTouchCount++;
        }


        // =====================================================
        // LESS THAN TWO FINGERS
        // =====================================================

        if (pressedTouchCount < 2)
        {
            wasTwoFingerTouching = false;

            return;
        }


        // =====================================================
        // CURRENT TOUCH POSITIONS
        // =====================================================

        Vector2 currentTouchPosition1 =
            touch1.position.ReadValue();

        Vector2 currentTouchPosition2 =
            touch2.position.ReadValue();


        // =====================================================
        // FIRST TWO-FINGER FRAME
        // =====================================================

        if (!wasTwoFingerTouching)
        {
            lastTouchPosition1 =
                currentTouchPosition1;

            lastTouchPosition2 =
                currentTouchPosition2;

            wasTwoFingerTouching = true;

            return;
        }


        // =====================================================
        // PINCH ZOOM
        // =====================================================

        float currentDistance =
            Vector2.Distance(
                currentTouchPosition1,
                currentTouchPosition2
            );

        float previousDistance =
            Vector2.Distance(
                lastTouchPosition1,
                lastTouchPosition2
            );

        float distanceDelta =
            currentDistance - previousDistance;


        /*
         * Positive distanceDelta:
         * Fingers moving apart
         * = ZOOM IN
         *
         * Negative distanceDelta:
         * Fingers moving together
         * = ZOOM OUT
         */

        if (Mathf.Abs(distanceDelta) > 0.01f)
        {
            float pinchAmount =
                distanceDelta * 0.01f;

            SetZoom(
                currentZoom + pinchAmount
            );
        }


        // =====================================================
        // TWO-FINGER PAN
        // =====================================================

        Vector2 previousCenter =
            (lastTouchPosition1 +
             lastTouchPosition2) * 0.5f;

        Vector2 currentCenter =
            (currentTouchPosition1 +
             currentTouchPosition2) * 0.5f;

        Vector2 centerDelta =
            currentCenter - previousCenter;

        if (centerDelta.sqrMagnitude > 0.001f)
        {
            MoveImage(
                centerDelta * moveSpeed
            );
        }


        // =====================================================
        // SAVE TOUCH POSITIONS
        // =====================================================

        lastTouchPosition1 =
            currentTouchPosition1;

        lastTouchPosition2 =
            currentTouchPosition2;
    }


    // =========================================================
    // MOVE IMAGE
    // =========================================================

    private void MoveImage(Vector2 delta)
    {
        if (imageToMove == null)
            return;

        Vector2 localDelta = delta;

        if (canvas != null)
        {
            localDelta /= canvas.scaleFactor;
        }

        imageToMove.anchoredPosition +=
            localDelta;

        if (keepImageInsideMask)
        {
            ClampImageInsideMask();
        }
    }


    // =========================================================
    // SET ZOOM
    // =========================================================

    private void SetZoom(float newZoom)
    {
        currentZoom =
            Mathf.Clamp(
                newZoom,
                minZoom,
                maxZoom
            );

        imageToMove.localScale =
            new Vector3(
                currentZoom,
                currentZoom,
                1f
            );

        if (keepImageInsideMask)
        {
            ClampImageInsideMask();
        }
    }


    // =========================================================
    // RESET IMAGE
    // =========================================================

    public void ResetImage()
    {
        if (imageToMove == null)
            return;

        imageToMove.anchoredPosition =
            Vector2.zero;

        currentZoom = 1f;

        imageToMove.localScale =
            Vector3.one;
    }


    // =========================================================
    // KEEP IMAGE INSIDE MASK
    // =========================================================

    private void ClampImageInsideMask()
    {
        if (imageToMove == null)
            return;

        RectTransform maskRect =
            imageToMove.parent as RectTransform;

        if (maskRect == null)
            return;

        Vector2 imageSize =
            imageToMove.rect.size * currentZoom;

        Vector2 maskSize =
            maskRect.rect.size;

        float maxX =
            Mathf.Max(
                0f,
                (imageSize.x - maskSize.x) * 0.5f
            );

        float maxY =
            Mathf.Max(
                0f,
                (imageSize.y - maskSize.y) * 0.5f
            );

        Vector2 position =
            imageToMove.anchoredPosition;

        position.x =
            Mathf.Clamp(
                position.x,
                -maxX,
                maxX
            );

        position.y =
            Mathf.Clamp(
                position.y,
                -maxY,
                maxY
            );

        imageToMove.anchoredPosition =
            position;
    }
}