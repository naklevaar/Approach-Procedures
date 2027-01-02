using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class UIDragTo3DManager : MonoBehaviour
{
    [System.Serializable]
    public class DragElement
    {
        [Header("========== ID ==========")]
        public int id;

        [Header("========== UI IMAGE ==========")]
        public RectTransform draggableImage;

        [Header("========== 3D TARGET POINT ==========")]
        public Transform targetPoint;

        [Header("========== 3D MODEL ==========")]
        [Tooltip("3D model that will be enabled after correct placement.")]
        public GameObject target3DModel;

        [Header("========== HIGHLIGHT MESH ==========")]
        [Tooltip("Highlight mesh shown while dragging.")]
        public GameObject highlightMesh;

        [Header("========== CAMERA POINT ==========")]
        public Transform cameraPoint;

        [Header("========== DROP SETTINGS ==========")]
        [Tooltip("Maximum screen distance allowed for correct drop.")]
        public float targetDistance = 100f;

        [Header("========== MOVEMENT ==========")]
        public float smoothMoveSpeed = 10f;

        [Tooltip("World depth used while moving camera point.")]
        public float cameraPointDepth = 5f;

        // Runtime values
        [HideInInspector] public Vector2 originalUIPosition;

        [HideInInspector] public Vector3 originalCameraPointPosition;

        [HideInInspector] public Quaternion originalCameraPointRotation;

        [HideInInspector] public bool isDragging;

        [HideInInspector] public bool isPlaced;

        [HideInInspector] public Coroutine moveCoroutine;

        [HideInInspector] public Material originalMaterial;

        [HideInInspector] public Renderer modelRenderer;
    }

    // ============================================================
    // ELEMENTS
    // ============================================================

    [Header("========== DRAG ELEMENTS ==========")]
    public List<DragElement> elements = new List<DragElement>();

    // ============================================================
    // COMMON HIGHLIGHT
    // ============================================================

    [Header("========== COMMON HIGHLIGHT MATERIAL ==========")]
    [Tooltip("One common highlight material for all 3D models.")]
    public Material highlightMaterial;

    // ============================================================
    // CAMERA
    // ============================================================

    [Header("========== WORLD CAMERA ==========")]
    public Camera worldCamera;

    private Camera uiCamera;

    // ============================================================
    // SETTINGS
    // ============================================================

    [Header("========== SETTINGS ==========")]

    [Tooltip("Smooth UI movement.")]
    public bool smoothMovement = true;

    [Tooltip("Move the camera point while dragging.")]
    public bool moveCameraPointWhileDragging = true;

    [Tooltip("Enable Highlight Mesh while dragging.")]
    public bool highlightMeshWhileDragging = true;

    [Tooltip("Hide UI image after successful placement.")]
    public bool hideImageAfterCorrectDrop = true;

    [Tooltip("Enable 3D model after successful placement.")]
    public bool enableModelAfterCorrectDrop = true;

    // ============================================================
    // AWAKE
    // ============================================================

    private void Awake()
    {
        SetupManager();
    }

    // ============================================================
    // SETUP MANAGER
    // ============================================================

    private void SetupManager()
    {
        Canvas canvas = GetComponentInParent<Canvas>();

        if (canvas != null)
        {
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                uiCamera = null;
            }
            else
            {
                uiCamera = canvas.worldCamera;
            }
        }

        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }

        foreach (DragElement element in elements)
        {
            SetupElement(element);
        }
    }

    // ============================================================
    // SETUP ELEMENT
    // ============================================================

    private void SetupElement(DragElement element)
    {
        if (element.draggableImage == null)
            return;

        // Save original UI position
        element.originalUIPosition =
            element.draggableImage.anchoredPosition;

        // Save camera point original transform
        if (element.cameraPoint != null)
        {
            element.originalCameraPointPosition =
                element.cameraPoint.position;

            element.originalCameraPointRotation =
                element.cameraPoint.rotation;
        }

        // Automatically find renderer
        if (element.target3DModel != null)
        {
            element.modelRenderer =
                element.target3DModel.GetComponentInChildren<Renderer>();

            if (element.modelRenderer != null)
            {
                // Automatically remember original material
                element.originalMaterial =
                    element.modelRenderer.sharedMaterial;
            }

            // IMPORTANT:
            // Model starts disabled.
            element.target3DModel.SetActive(false);
        }

        // Highlight mesh starts disabled
        if (element.highlightMesh != null)
        {
            element.highlightMesh.SetActive(false);
        }

        // Setup UI events
        SetupEventTrigger(element);
    }

    // ============================================================
    // EVENT TRIGGER
    // ============================================================

    private void SetupEventTrigger(DragElement element)
    {
        EventTrigger trigger =
            element.draggableImage.GetComponent<EventTrigger>();

        if (trigger == null)
        {
            trigger =
                element.draggableImage.gameObject.AddComponent<EventTrigger>();
        }

        trigger.triggers.Clear();

        // --------------------------------------------------------
        // POINTER DOWN
        // --------------------------------------------------------

        EventTrigger.Entry pointerDown =
            new EventTrigger.Entry();

        pointerDown.eventID =
            EventTriggerType.PointerDown;

        pointerDown.callback.AddListener((data) =>
        {
            BeginDrag(element);
        });

        trigger.triggers.Add(pointerDown);

        // --------------------------------------------------------
        // DRAG
        // --------------------------------------------------------

        EventTrigger.Entry drag =
            new EventTrigger.Entry();

        drag.eventID =
            EventTriggerType.Drag;

        drag.callback.AddListener((data) =>
        {
            DragImage(
                element,
                (PointerEventData)data
            );
        });

        trigger.triggers.Add(drag);

        // --------------------------------------------------------
        // POINTER UP
        // --------------------------------------------------------

        EventTrigger.Entry pointerUp =
            new EventTrigger.Entry();

        pointerUp.eventID =
            EventTriggerType.PointerUp;

        pointerUp.callback.AddListener((data) =>
        {
            EndDrag(element);
        });

        trigger.triggers.Add(pointerUp);
    }

    // ============================================================
    // BEGIN DRAG
    // ============================================================

    private void BeginDrag(DragElement element)
    {
        if (element.isPlaced)
            return;

        element.isDragging = true;

        // Bring image to front
        element.draggableImage.SetAsLastSibling();

        // --------------------------------------------------------
        // HIGHLIGHT 3D MODEL
        // --------------------------------------------------------

        SetHighlightMaterial(element);

        // --------------------------------------------------------
        // HIGHLIGHT MESH
        // --------------------------------------------------------

        if (highlightMeshWhileDragging)
        {
            if (element.highlightMesh != null)
            {
                element.highlightMesh.SetActive(true);
            }
        }
    }

    // ============================================================
    // DRAG IMAGE
    // ============================================================

    private void DragImage(
        DragElement element,
        PointerEventData eventData)
    {
        if (!element.isDragging)
            return;

        RectTransform parentRect =
            element.draggableImage.parent as RectTransform;

        if (parentRect == null)
            return;

        // --------------------------------------------------------
        // MOVE UI IMAGE
        // --------------------------------------------------------

        Vector2 localPosition;

        bool success =
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect,
                eventData.position,
                uiCamera,
                out localPosition
            );

        if (success)
        {
            element.draggableImage.anchoredPosition =
                localPosition;
        }

        // --------------------------------------------------------
        // MOVE CAMERA POINT
        // --------------------------------------------------------

        if (moveCameraPointWhileDragging)
        {
            MoveCameraPoint(
                element,
                eventData.position
            );
        }
    }

    // ============================================================
    // MOVE CAMERA POINT
    // ============================================================

    private void MoveCameraPoint(
        DragElement element,
        Vector2 screenPosition)
    {
        if (element.cameraPoint == null)
            return;

        if (worldCamera == null)
            return;

        Vector3 worldPosition =
            worldCamera.ScreenToWorldPoint(
                new Vector3(
                    screenPosition.x,
                    screenPosition.y,
                    element.cameraPointDepth
                )
            );

        element.cameraPoint.position =
            worldPosition;
    }

    // ============================================================
    // END DRAG
    // ============================================================

    private void EndDrag(DragElement element)
    {
        if (!element.isDragging)
            return;

        element.isDragging = false;

        bool correct =
            IsCorrectDrop(element);

        if (correct)
        {
            CorrectDrop(element);
        }
        else
        {
            WrongDrop(element);
        }
    }

    // ============================================================
    // CHECK CORRECT DROP
    // ============================================================

    private bool IsCorrectDrop(DragElement element)
    {
        if (worldCamera == null)
            return false;

        if (element.targetPoint == null)
            return false;

        // UI Image screen position
        Vector2 imageScreenPosition =
            RectTransformUtility.WorldToScreenPoint(
                uiCamera,
                element.draggableImage.position
            );

        // Target point screen position
        Vector3 targetScreenPosition =
            worldCamera.WorldToScreenPoint(
                element.targetPoint.position
            );

        // Target behind camera
        if (targetScreenPosition.z < 0)
            return false;

        float distance =
            Vector2.Distance(
                imageScreenPosition,
                new Vector2(
                    targetScreenPosition.x,
                    targetScreenPosition.y
                )
            );

        return distance <= element.targetDistance;
    }

    // ============================================================
    // CORRECT DROP
    // ============================================================

    private void CorrectDrop(DragElement element)
    {
        element.isPlaced = true;

        // --------------------------------------------------------
        // RESTORE ORIGINAL MATERIAL
        // --------------------------------------------------------

        SetOriginalMaterial(element);

        // --------------------------------------------------------
        // DISABLE HIGHLIGHT MESH
        // --------------------------------------------------------

        if (element.highlightMesh != null)
        {
            element.highlightMesh.SetActive(false);
        }

        // --------------------------------------------------------
        // ENABLE 3D MODEL
        // --------------------------------------------------------

        if (enableModelAfterCorrectDrop)
        {
            if (element.target3DModel != null)
            {
                element.target3DModel.SetActive(true);
            }
        }

        // --------------------------------------------------------
        // MOVE CAMERA POINT TO TARGET
        // --------------------------------------------------------

        if (element.cameraPoint != null &&
            element.targetPoint != null)
        {
            element.cameraPoint.position =
                element.targetPoint.position;

            element.cameraPoint.rotation =
                element.targetPoint.rotation;
        }

        // --------------------------------------------------------
        // HIDE UI IMAGE
        // --------------------------------------------------------

        if (hideImageAfterCorrectDrop)
        {
            element.draggableImage.gameObject.SetActive(false);
        }
        else
        {
            // If image should remain visible,
            // move it to camera point.
            if (element.cameraPoint != null)
            {
                if (smoothMovement)
                {
                    if (element.moveCoroutine != null)
                        StopCoroutine(element.moveCoroutine);

                    element.moveCoroutine =
                        StartCoroutine(
                            MoveUIToCameraPoint(element)
                        );
                }
                else
                {
                    MoveImmediatelyToCameraPoint(element);
                }
            }
        }
    }

    // ============================================================
    // WRONG DROP
    // ============================================================

    private void WrongDrop(DragElement element)
    {
        // Restore material
        SetOriginalMaterial(element);

        // Disable highlight mesh
        if (element.highlightMesh != null)
        {
            element.highlightMesh.SetActive(false);
        }

        // Restore camera point
        if (element.cameraPoint != null)
        {
            element.cameraPoint.position =
                element.originalCameraPointPosition;

            element.cameraPoint.rotation =
                element.originalCameraPointRotation;
        }

        // Make sure model stays disabled
        if (element.target3DModel != null)
        {
            element.target3DModel.SetActive(false);
        }

        // Return image
        if (element.moveCoroutine != null)
        {
            StopCoroutine(element.moveCoroutine);
            element.moveCoroutine = null;
        }

        if (smoothMovement)
        {
            element.moveCoroutine =
                StartCoroutine(
                    ReturnToOriginalPosition(element)
                );
        }
        else
        {
            element.draggableImage.anchoredPosition =
                element.originalUIPosition;
        }
    }

    // ============================================================
    // MOVE UI TO CAMERA POINT
    // ============================================================

    private IEnumerator MoveUIToCameraPoint(
        DragElement element)
    {
        if (worldCamera == null)
            yield break;

        if (element.cameraPoint == null)
            yield break;

        Vector3 screenPosition =
            worldCamera.WorldToScreenPoint(
                element.cameraPoint.position
            );

        RectTransform parentRect =
            element.draggableImage.parent as RectTransform;

        if (parentRect == null)
            yield break;

        Vector2 targetLocalPosition;

        bool success =
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect,
                new Vector2(
                    screenPosition.x,
                    screenPosition.y
                ),
                uiCamera,
                out targetLocalPosition
            );

        if (!success)
            yield break;

        Vector2 startPosition =
            element.draggableImage.anchoredPosition;

        float distance =
            Vector2.Distance(
                startPosition,
                targetLocalPosition
            );

        float speed =
            Mathf.Max(
                element.smoothMoveSpeed,
                0.01f
            );

        float duration =
            distance / (speed * 100f);

        duration =
            Mathf.Clamp(
                duration,
                0.1f,
                1f
            );

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float t =
                timer / duration;

            t =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    t
                );

            element.draggableImage.anchoredPosition =
                Vector2.Lerp(
                    startPosition,
                    targetLocalPosition,
                    t
                );

            yield return null;
        }

        element.draggableImage.anchoredPosition =
            targetLocalPosition;

        element.moveCoroutine = null;
    }

    // ============================================================
    // MOVE UI IMMEDIATELY
    // ============================================================

    private void MoveImmediatelyToCameraPoint(
        DragElement element)
    {
        if (worldCamera == null)
            return;

        if (element.cameraPoint == null)
            return;

        Vector3 screenPosition =
            worldCamera.WorldToScreenPoint(
                element.cameraPoint.position
            );

        RectTransform parentRect =
            element.draggableImage.parent as RectTransform;

        if (parentRect == null)
            return;

        Vector2 localPosition;

        bool success =
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect,
                new Vector2(
                    screenPosition.x,
                    screenPosition.y
                ),
                uiCamera,
                out localPosition
            );

        if (success)
        {
            element.draggableImage.anchoredPosition =
                localPosition;
        }
    }

    // ============================================================
    // RETURN IMAGE
    // ============================================================

    private IEnumerator ReturnToOriginalPosition(
        DragElement element)
    {
        Vector2 startPosition =
            element.draggableImage.anchoredPosition;

        Vector2 targetPosition =
            element.originalUIPosition;

        float distance =
            Vector2.Distance(
                startPosition,
                targetPosition
            );

        float speed =
            Mathf.Max(
                element.smoothMoveSpeed,
                0.01f
            );

        float duration =
            distance / (speed * 100f);

        duration =
            Mathf.Clamp(
                duration,
                0.1f,
                1f
            );

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float t =
                timer / duration;

            t =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    t
                );

            element.draggableImage.anchoredPosition =
                Vector2.Lerp(
                    startPosition,
                    targetPosition,
                    t
                );

            yield return null;
        }

        element.draggableImage.anchoredPosition =
            targetPosition;

        element.moveCoroutine = null;
    }

    // ============================================================
    // SET HIGHLIGHT MATERIAL
    // ============================================================

    private void SetHighlightMaterial(
        DragElement element)
    {
        if (element.modelRenderer == null)
            return;

        if (highlightMaterial == null)
            return;

        element.modelRenderer.material =
            highlightMaterial;
    }

    // ============================================================
    // SET ORIGINAL MATERIAL
    // ============================================================

    private void SetOriginalMaterial(
        DragElement element)
    {
        if (element.modelRenderer == null)
            return;

        if (element.originalMaterial == null)
            return;

        element.modelRenderer.material =
            element.originalMaterial;
    }

    // ============================================================
    // RESET ONE ELEMENT
    // ============================================================

    public void ResetElement(int id)
    {
        foreach (DragElement element in elements)
        {
            if (element.id != id)
                continue;

            if (element.moveCoroutine != null)
            {
                StopCoroutine(
                    element.moveCoroutine
                );

                element.moveCoroutine = null;
            }

            element.isDragging = false;
            element.isPlaced = false;

            // Restore UI
            if (element.draggableImage != null)
            {
                element.draggableImage.gameObject.SetActive(true);

                element.draggableImage.anchoredPosition =
                    element.originalUIPosition;
            }

            // Restore camera point
            if (element.cameraPoint != null)
            {
                element.cameraPoint.position =
                    element.originalCameraPointPosition;

                element.cameraPoint.rotation =
                    element.originalCameraPointRotation;
            }

            // Restore material
            SetOriginalMaterial(element);

            // Disable highlight
            if (element.highlightMesh != null)
            {
                element.highlightMesh.SetActive(false);
            }

            // Disable model
            if (element.target3DModel != null)
            {
                element.target3DModel.SetActive(false);
            }

            break;
        }
    }

    // ============================================================
    // RESET ALL
    // ============================================================

    public void ResetAll()
    {
        foreach (DragElement element in elements)
        {
            ResetElement(element.id);
        }
    }

    // ============================================================
    // CHECK ONE ELEMENT
    // ============================================================

    public bool IsElementPlaced(int id)
    {
        foreach (DragElement element in elements)
        {
            if (element.id == id)
            {
                return element.isPlaced;
            }
        }

        return false;
    }

    // ============================================================
    // CHECK ALL ELEMENTS
    // ============================================================

    public bool AreAllElementsPlaced()
    {
        if (elements.Count == 0)
            return false;

        foreach (DragElement element in elements)
        {
            if (!element.isPlaced)
                return false;
        }

        return true;
    }
}