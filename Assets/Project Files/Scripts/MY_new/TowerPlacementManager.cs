using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class TowerPlacementManager : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera mainCamera;

    [Header("ONLY THESE 2 OBJECTS ARE DRAGGABLE")]
    [Tooltip("Only these two objects can be dragged.")]
    [SerializeField] private Transform draggableObject1;

    [SerializeField] private Transform draggableObject2;

    [Header("Green Restricted Area")]
    [Tooltip("Collider covering the green area.")]
    [SerializeField] private Collider greenAreaCollider;

    [Header("Error Panel")]
    [SerializeField] private GameObject errorPanel;

    [SerializeField] private float popupDuration = 0.35f;
    [SerializeField] private float popupScale = 1f;

    [Header("Error Panel Auto Close")]
    [SerializeField] private bool autoCloseErrorPanel = true;
    [SerializeField] private float errorPanelDisplayTime = 2f;

    [Header("Tower Return")]
    [SerializeField] private float returnDuration = 0.4f;

    [Header("Dragging")]
    [SerializeField] private bool keepOriginalY = true;

    private Transform selectedObject;

    private Vector3 originalPosition;

    private Plane dragPlane;

    private Tween panelTween;
    private Tween returnTween;
    private Tween closePanelTween;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        // Hide error panel at start
        if (errorPanel != null)
        {
            errorPanel.SetActive(false);
        }
    }

    private void Update()
    {
        HandleMouseInput();
        HandleTouchInput();
    }

    // =========================================================
    // MOUSE INPUT
    // =========================================================

    private void HandleMouseInput()
    {
        if (Mouse.current == null || mainCamera == null)
            return;

        // Don't process mouse while touching screen
        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.isPressed)
        {
            return;
        }

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 screenPosition =
                Mouse.current.position.ReadValue();

            TryStartDragging(screenPosition);
        }

        if (isDragging())
        {
            if (Mouse.current.leftButton.isPressed)
            {
                Vector2 screenPosition =
                    Mouse.current.position.ReadValue();

                DragSelectedObject(screenPosition);
            }

            if (Mouse.current.leftButton.wasReleasedThisFrame)
            {
                StopDragging();
            }
        }
    }

    // =========================================================
    // TOUCH INPUT
    // =========================================================

    private void HandleTouchInput()
    {
        if (Touchscreen.current == null || mainCamera == null)
            return;

        TouchControl touch =
            Touchscreen.current.primaryTouch;

        if (touch.press.wasPressedThisFrame)
        {
            Vector2 screenPosition =
                touch.position.ReadValue();

            TryStartDragging(screenPosition);
        }

        if (isDragging())
        {
            if (touch.press.isPressed)
            {
                Vector2 screenPosition =
                    touch.position.ReadValue();

                DragSelectedObject(screenPosition);
            }

            if (touch.press.wasReleasedThisFrame)
            {
                StopDragging();
            }
        }
    }

    // =========================================================
    // START DRAGGING
    // =========================================================

    private void TryStartDragging(Vector2 screenPosition)
    {
        Ray ray =
            mainCamera.ScreenPointToRay(screenPosition);

        RaycastHit hit;

        if (!Physics.Raycast(ray, out hit, 1000f))
            return;

        /*
         * IMPORTANT:
         * We ONLY check Object 1 and Object 2.
         *
         * Red ring, green area, buildings,
         * or any other object will NOT be draggable.
         */

        Transform clickedObject =
            GetDraggableObject(hit.transform);

        if (clickedObject == null)
            return;

        selectedObject = clickedObject;

        // Store original position
        originalPosition =
            selectedObject.position;

        // Create horizontal drag plane
        dragPlane = new Plane(
            Vector3.up,
            new Vector3(
                selectedObject.position.x,
                selectedObject.position.y,
                selectedObject.position.z
            )
        );
    }

    // =========================================================
    // CHECK ONLY THE TWO OBJECTS
    // =========================================================

    private Transform GetDraggableObject(Transform hitTransform)
    {
        // Object 1
        if (IsObjectOrChild(
            hitTransform,
            draggableObject1))
        {
            return draggableObject1;
        }

        // Object 2
        if (IsObjectOrChild(
            hitTransform,
            draggableObject2))
        {
            return draggableObject2;
        }

        // Anything else = NOT draggable
        return null;
    }

    private bool IsObjectOrChild(
        Transform hitTransform,
        Transform draggableObject)
    {
        if (hitTransform == null ||
            draggableObject == null)
        {
            return false;
        }

        // Direct object
        if (hitTransform == draggableObject)
            return true;

        // Child object
        if (hitTransform.IsChildOf(draggableObject))
            return true;

        return false;
    }

    // =========================================================
    // DRAG
    // =========================================================

    private void DragSelectedObject(
        Vector2 screenPosition)
    {
        if (selectedObject == null)
            return;

        Ray ray =
            mainCamera.ScreenPointToRay(screenPosition);

        float enter;

        if (!dragPlane.Raycast(ray, out enter))
            return;

        Vector3 targetPosition =
            ray.GetPoint(enter);

        if (keepOriginalY)
        {
            targetPosition.y =
                originalPosition.y;
        }

        selectedObject.position =
            targetPosition;
    }

    // =========================================================
    // STOP DRAGGING
    // =========================================================

    private void StopDragging()
    {
        if (selectedObject == null)
            return;

        Transform releasedObject =
            selectedObject;

        selectedObject = null;

        // Check whether object is inside green area
        if (IsInsideGreenArea(releasedObject))
        {
            // Show error popup
            ShowErrorPanel();

            // Return object
            ReturnObjectToOriginalPosition(
                releasedObject
            );
        }

        // If outside green area:
        // Keep the object where it was dropped.
    }

    // =========================================================
    // GREEN AREA CHECK
    // =========================================================

    private bool IsInsideGreenArea(
        Transform objectToCheck)
    {
        if (greenAreaCollider == null ||
            objectToCheck == null)
        {
            return false;
        }

        Bounds bounds =
            greenAreaCollider.bounds;

        Vector3 position =
            objectToCheck.position;

        bool insideX =
            position.x >= bounds.min.x &&
            position.x <= bounds.max.x;

        bool insideZ =
            position.z >= bounds.min.z &&
            position.z <= bounds.max.z;

        return insideX && insideZ;
    }

    // =========================================================
    // ERROR PANEL
    // =========================================================

    private void ShowErrorPanel()
    {
        if (errorPanel == null)
            return;

        // Kill previous tweens
        panelTween?.Kill();
        closePanelTween?.Kill();

        errorPanel.SetActive(true);

        Transform panelTransform =
            errorPanel.transform;

        // Start from zero
        panelTransform.localScale =
            Vector3.zero;

        // DOTWEEN POPUP
        panelTween =
            panelTransform
                .DOScale(
                    Vector3.one * popupScale,
                    popupDuration
                )
                .SetEase(Ease.OutBack);

        // Auto close
        if (autoCloseErrorPanel)
        {
            closePanelTween =
                DOVirtual.DelayedCall(
                    errorPanelDisplayTime,
                    HideErrorPanel
                );
        }
    }

    // =========================================================
    // HIDE ERROR PANEL
    // =========================================================

    private void HideErrorPanel()
    {
        if (errorPanel == null)
            return;

        panelTween?.Kill();

        Transform panelTransform =
            errorPanel.transform;

        panelTween =
            panelTransform
                .DOScale(
                    Vector3.zero,
                    popupDuration * 0.7f
                )
                .SetEase(Ease.InBack)
                .OnComplete(() =>
                {
                    errorPanel.SetActive(false);
                });
    }

    // =========================================================
    // RETURN OBJECT
    // =========================================================

    private void ReturnObjectToOriginalPosition(
        Transform objectToReturn)
    {
        if (objectToReturn == null)
            return;

        returnTween?.Kill();

        returnTween =
            objectToReturn
                .DOMove(
                    originalPosition,
                    returnDuration
                )
                .SetEase(Ease.OutQuad);
    }

    // =========================================================
    // PUBLIC CLOSE BUTTON
    // =========================================================

    public void CloseErrorPanel()
    {
        closePanelTween?.Kill();

        HideErrorPanel();
    }

    // =========================================================
    // DRAG STATE
    // =========================================================

    private bool isDragging()
    {
        return selectedObject != null;
    }

    // =========================================================
    // CLEANUP
    // =========================================================

    private void OnDestroy()
    {
        panelTween?.Kill();
        returnTween?.Kill();
        closePanelTween?.Kill();
    }
}