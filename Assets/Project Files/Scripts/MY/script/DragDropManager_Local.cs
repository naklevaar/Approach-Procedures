
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class DragDropManager_Local : MonoBehaviour
{
    // =========================================================
    // DRAG DROP ITEM
    // =========================================================

    [System.Serializable]
    public class DragDropItem
    {
        [Header("ID")]
        public string dragDropID;

        [Header("DRAG IMAGE")]
        public Image image;

        [Header("OBJECT TO ENABLE")]
        [Tooltip("This 3D object becomes visible while dragging and stays visible after a correct drop.")]
        public GameObject objectToEnable;

        [Header("HIGHLIGHT MATERIAL")]
        [Tooltip("Material applied to Object To Enable while dragging.")]
        public Material highlightMaterial;

        [Header("CORRECT SNAP POINT")]
        [Tooltip("Collider of the correct drop location.")]
        public Collider snapPoint;

        // =====================================================
        // CAMERA POINT - ADDED
        // =====================================================

        [Header("CAMERA POINT")]
        [Tooltip("Camera moves to this point while this element is being dragged.")]
        public Transform cameraPoint;

        // =====================================================
        // INTERNAL DATA
        // =====================================================

        [HideInInspector]
        public Vector3 originalLocalPosition;

        [HideInInspector]
        public Quaternion originalLocalRotation;

        [HideInInspector]
        public bool matched = false;

        [HideInInspector]
        public Material[] originalMaterials;

        [HideInInspector]
        public Renderer[] objectRenderers;
    }

    // =========================================================
    // INSPECTOR
    // =========================================================

    [Header("DRAG DROP ELEMENTS")]
    public List<DragDropItem> items = new List<DragDropItem>();

    [Header("RAYCAST CAMERA")]
    [Tooltip("Camera used to detect the 3D Snap Point.")]
    public Camera raycastCamera;

    // =========================================================
    // CAMERA MOVEMENT - ADDED
    // =========================================================

    [Header("CAMERA MOVEMENT")]
    [Tooltip("Actual camera that will move.")]
    public Transform cameraTransform;

    [Tooltip("Camera movement speed.")]
    public float cameraMoveSpeed = 5f;

    [Tooltip("Camera rotation speed.")]
    public float cameraRotateSpeed = 5f;

    private Transform currentCameraPoint;

    // =========================================================
    // DRAG SETTINGS
    // =========================================================

    [Header("DRAG SETTINGS")]
    public bool enableDrag = true;

    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        if (raycastCamera == null)
        {
            raycastCamera = Camera.main;
        }

        if (cameraTransform == null && raycastCamera != null)
        {
            cameraTransform = raycastCamera.transform;
        }

        for (int i = 0; i < items.Count; i++)
        {
            SetupItem(items[i]);
        }
    }

    // =========================================================
    // UPDATE - CAMERA MOVEMENT ADDED
    // =========================================================

    private void Update()
    {
        if (currentCameraPoint == null)
            return;

        if (cameraTransform == null)
            return;

        // Move camera
        cameraTransform.position =
            Vector3.Lerp(
                cameraTransform.position,
                currentCameraPoint.position,
                cameraMoveSpeed * Time.deltaTime
            );

        // Rotate camera
        cameraTransform.rotation =
            Quaternion.Slerp(
                cameraTransform.rotation,
                currentCameraPoint.rotation,
                cameraRotateSpeed * Time.deltaTime
            );
    }

    // =========================================================
    // SETUP ITEM
    // =========================================================

    private void SetupItem(DragDropItem item)
    {
        if (item == null)
            return;

        // =====================================================
        // IMAGE SETUP
        // =====================================================

        if (item.image != null)
        {
            RectTransform rect =
                item.image.rectTransform;

            item.originalLocalPosition =
                rect.localPosition;

            item.originalLocalRotation =
                rect.localRotation;

            item.image.raycastTarget = true;
            item.image.gameObject.SetActive(true);

            // Add drag handler
            DragDropUIHandler handler =
                item.image.GetComponent<DragDropUIHandler>();

            if (handler == null)
            {
                handler =
                    item.image.gameObject.AddComponent<DragDropUIHandler>();
            }

            handler.manager = this;
            handler.item = item;
        }

        // =====================================================
        // OBJECT SETUP
        // =====================================================

        if (item.objectToEnable != null)
        {
            // Save every renderer
            item.objectRenderers =
                item.objectToEnable
                    .GetComponentsInChildren<Renderer>(true);

            // Save original materials
            List<Material> materialList =
                new List<Material>();

            for (int i = 0;
                i < item.objectRenderers.Length;
                i++)
            {
                Material[] mats =
                    item.objectRenderers[i].sharedMaterials;

                for (int j = 0;
                    j < mats.Length;
                    j++)
                {
                    materialList.Add(mats[j]);
                }
            }

            item.originalMaterials =
                materialList.ToArray();

            // Object hidden before dragging
            item.objectToEnable.SetActive(false);
        }

        item.matched = false;
    }

    // =========================================================
    // START DRAG
    // =========================================================

    public void StartDrag(
        DragDropItem item,
        PointerEventData eventData,
        RectTransform imageRect)
    {
        if (!enableDrag)
            return;

        if (item == null)
            return;

        if (item.matched)
            return;

        // =====================================================
        // CAMERA POINT - ADDED
        // =====================================================

        currentCameraPoint = item.cameraPoint;

        // =====================================================
        // ENABLE OBJECT WHILE DRAGGING
        // =====================================================

        if (item.objectToEnable != null)
        {
            item.objectToEnable.SetActive(true);

            // Apply highlight material
            ApplyHighlightMaterial(item);
        }

        // =====================================================
        // KEEP EXACT GRAB POSITION
        // =====================================================

        Vector2 localPointer;

        if (GetPointerLocalPosition(
            eventData.position,
            imageRect,
            out localPointer))
        {
            DragDropUIHandler handler =
                item.image.GetComponent<DragDropUIHandler>();

            if (handler != null)
            {
                Vector2 currentPosition =
                    imageRect.localPosition;

                handler.dragOffset =
                    currentPosition - localPointer;
            }
        }
    }

    // =========================================================
    // DRAG
    // =========================================================

    public void Drag(
        DragDropItem item,
        PointerEventData eventData,
        RectTransform imageRect,
        Vector2 dragOffset)
    {
        if (!enableDrag)
            return;

        if (item == null)
            return;

        if (item.matched)
            return;

        if (imageRect == null)
            return;

        Vector2 localPointer;

        if (!GetPointerLocalPosition(
            eventData.position,
            imageRect,
            out localPointer))
        {
            return;
        }

        // =====================================================
        // MOVE IMAGE
        // =====================================================

        imageRect.localPosition =
            localPointer + dragOffset;
    }

    // =========================================================
    // END DRAG
    // =========================================================

    public void EndDrag(
        DragDropItem item,
        PointerEventData eventData)
    {
        if (item == null)
            return;

        if (item.matched)
            return;

        // =====================================================
        // STOP CAMERA MOVEMENT
        // =====================================================

        currentCameraPoint = null;

        // =====================================================
        // CHECK CORRECT SNAP POINT
        // =====================================================

        bool correct =
            IsPointerOverCorrectSnapPoint(
                item,
                eventData.position
            );

        if (correct)
        {
            CorrectDrop(item);
        }
        else
        {
            WrongDrop(item);
        }
    }

    // =========================================================
    // CORRECT DROP
    // =========================================================

    private void CorrectDrop(DragDropItem item)
    {
        if (item == null)
            return;

        // =====================================================
        // MARK AS CORRECT
        // =====================================================

        item.matched = true;

        // =====================================================
        // OBJECT STAYS ENABLED
        // =====================================================

        if (item.objectToEnable != null)
        {
            item.objectToEnable.SetActive(true);

            // Restore original material
            RestoreOriginalMaterial(item);
        }

        // =====================================================
        // HIDE ONLY IMAGE
        // =====================================================

        if (item.image != null)
        {
            item.image.gameObject.SetActive(false);
        }

        // =====================================================
        // IMPORTANT
        // =====================================================
        // Object remains ENABLED.
        // Object uses ORIGINAL material.
    }

    // =========================================================
    // WRONG DROP
    // =========================================================

    private void WrongDrop(DragDropItem item)
    {
        if (item == null)
            return;

        // =====================================================
        // RETURN IMAGE
        // =====================================================

        if (item.image != null)
        {
            RectTransform rect =
                item.image.rectTransform;

            rect.localPosition =
                item.originalLocalPosition;

            rect.localRotation =
                item.originalLocalRotation;

            item.image.gameObject.SetActive(true);
            item.image.raycastTarget = true;
        }

        // =====================================================
        // HIDE OBJECT
        // =====================================================

        if (item.objectToEnable != null)
        {
            RestoreOriginalMaterial(item);

            item.objectToEnable.SetActive(false);
        }
    }

    // =========================================================
    // APPLY HIGHLIGHT MATERIAL
    // =========================================================

    private void ApplyHighlightMaterial(
        DragDropItem item)
    {
        if (item == null)
            return;

        if (item.objectToEnable == null)
            return;

        if (item.highlightMaterial == null)
            return;

        Renderer[] renderers =
            item.objectToEnable
                .GetComponentsInChildren<Renderer>(true);

        for (int i = 0;
            i < renderers.Length;
            i++)
        {
            Renderer renderer =
                renderers[i];

            Material[] materials =
                renderer.materials;

            for (int j = 0;
                j < materials.Length;
                j++)
            {
                materials[j] =
                    item.highlightMaterial;
            }

            renderer.materials =
                materials;
        }
    }

    // =========================================================
    // RESTORE ORIGINAL MATERIAL
    // =========================================================

    private void RestoreOriginalMaterial(
        DragDropItem item)
    {
        if (item == null)
            return;

        if (item.objectToEnable == null)
            return;

        if (item.originalMaterials == null)
            return;

        Renderer[] renderers =
            item.objectToEnable
                .GetComponentsInChildren<Renderer>(true);

        int materialIndex = 0;

        for (int i = 0;
            i < renderers.Length;
            i++)
        {
            Renderer renderer =
                renderers[i];

            Material[] materials =
                renderer.materials;

            for (int j = 0;
                j < materials.Length;
                j++)
            {
                if (materialIndex <
                    item.originalMaterials.Length)
                {
                    materials[j] =
                        item.originalMaterials[materialIndex];
                }

                materialIndex++;
            }

            renderer.materials =
                materials;
        }
    }

    // =========================================================
    // POINTER LOCAL POSITION
    // =========================================================

    private bool GetPointerLocalPosition(
        Vector2 screenPosition,
        RectTransform imageRect,
        out Vector2 localPosition)
    {
        localPosition = Vector2.zero;

        if (imageRect == null)
            return false;

        RectTransform parentRect =
            imageRect.parent as RectTransform;

        if (parentRect == null)
            return false;

        Canvas canvas =
            imageRect.GetComponentInParent<Canvas>();

        if (canvas == null)
            return false;

        Camera eventCamera = null;

        if (canvas.renderMode !=
            RenderMode.ScreenSpaceOverlay)
        {
            eventCamera =
                canvas.worldCamera;

            if (eventCamera == null)
            {
                eventCamera =
                    raycastCamera;
            }

            if (eventCamera == null)
            {
                eventCamera =
                    Camera.main;
            }
        }

        return RectTransformUtility
            .ScreenPointToLocalPointInRectangle(
                parentRect,
                screenPosition,
                eventCamera,
                out localPosition
            );
    }

    // =========================================================
    // CHECK CORRECT SNAP POINT
    // =========================================================

    private bool IsPointerOverCorrectSnapPoint(
        DragDropItem item,
        Vector2 screenPosition)
    {
        if (item == null)
            return false;

        if (item.snapPoint == null)
            return false;

        if (raycastCamera == null)
        {
            raycastCamera =
                Camera.main;
        }

        if (raycastCamera == null)
            return false;

        // =====================================================
        // CREATE RAY
        // =====================================================

        Ray ray =
            raycastCamera.ScreenPointToRay(
                screenPosition
            );

        // =====================================================
        // RAYCAST ALL
        // =====================================================

        RaycastHit[] hits =
            Physics.RaycastAll(
                ray,
                Mathf.Infinity,
                Physics.AllLayers,
                QueryTriggerInteraction.Collide
            );

        // =====================================================
        // CHECK COLLIDERS
        // =====================================================

        for (int i = 0;
            i < hits.Length;
            i++)
        {
            Collider detectedCollider =
                hits[i].collider;

            if (detectedCollider == null)
                continue;

            if (IsSameSnapPoint(
                item.snapPoint,
                detectedCollider))
            {
                return true;
            }
        }

        // =====================================================
        // DIRECT COLLIDER CHECK
        // =====================================================

        RaycastHit directHit;

        if (item.snapPoint.Raycast(
            ray,
            out directHit,
            Mathf.Infinity))
        {
            return true;
        }

        return false;
    }

    // =========================================================
    // COMPARE SNAP POINT
    // =========================================================

    private bool IsSameSnapPoint(
        Collider snapCollider,
        Collider detectedCollider)
    {
        if (snapCollider == null ||
            detectedCollider == null)
        {
            return false;
        }

        // Exact collider
        if (detectedCollider ==
            snapCollider)
        {
            return true;
        }

        // Child collider
        if (detectedCollider.transform
            .IsChildOf(
                snapCollider.transform))
        {
            return true;
        }

        // Parent collider
        if (snapCollider.transform
            .IsChildOf(
                detectedCollider.transform))
        {
            return true;
        }

        return false;
    }

    // =========================================================
    // RESET ALL
    // =========================================================

    public void ResetAll()
    {
        // Stop camera
        currentCameraPoint = null;

        for (int i = 0;
            i < items.Count;
            i++)
        {
            DragDropItem item =
                items[i];

            if (item == null)
                continue;

            item.matched = false;

            // =================================================
            // IMAGE ON
            // =================================================

            if (item.image != null)
            {
                RectTransform rect =
                    item.image.rectTransform;

                rect.localPosition =
                    item.originalLocalPosition;

                rect.localRotation =
                    item.originalLocalRotation;

                item.image.gameObject.SetActive(true);
                item.image.raycastTarget = true;
            }

            // =================================================
            // OBJECT OFF
            // =================================================

            if (item.objectToEnable != null)
            {
                RestoreOriginalMaterial(item);

                item.objectToEnable.SetActive(false);
            }
        }
    }
}


// =====================================================================
// UI DRAG HANDLER
// =====================================================================

public class DragDropUIHandler :
    MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    [HideInInspector]
    public DragDropManager_Local manager;

    [HideInInspector]
    public DragDropManager_Local.DragDropItem item;

    [HideInInspector]
    public Vector2 dragOffset;

    private RectTransform rectTransform;

    // =========================================================
    // AWAKE
    // =========================================================

    private void Awake()
    {
        rectTransform =
            GetComponent<RectTransform>();
    }

    // =========================================================
    // BEGIN DRAG
    // =========================================================

    public void OnBeginDrag(
        PointerEventData eventData)
    {
        if (manager == null)
            return;

        if (item == null)
            return;

        if (item.matched)
            return;

        manager.StartDrag(
            item,
            eventData,
            rectTransform
        );
    }

    // =========================================================
    // DRAG
    // =========================================================

    public void OnDrag(
        PointerEventData eventData)
    {
        if (manager == null)
            return;

        if (item == null)
            return;

        if (item.matched)
            return;

        manager.Drag(
            item,
            eventData,
            rectTransform,
            dragOffset
        );
    }

    // =========================================================
    // END DRAG
    // =========================================================

    public void OnEndDrag(
        PointerEventData eventData)
    {
        if (manager == null)
            return;

        if (item == null)
            return;

        manager.EndDrag(
            item,
            eventData
        );
    }
}

