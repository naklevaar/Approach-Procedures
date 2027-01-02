using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Mouse-drag look-around for a cockpit camera.
///
/// NEW UNITY INPUT SYSTEM VERSION.
///
/// LEFT MOUSE BUTTON + DRAG = look around.
///
/// Supports TWO setups:
///
/// 1. Camera is a CHILD of the cockpit GameObject:
///      Leave povTarget empty. The script drives transform.localRotation,
///      so the pan is automatically relative to the parent.
///
/// 2. Camera is NOT a child:
///      Assign povTarget — typically the pilot-eye Transform inside the
///      cockpit. The camera follows the POV target's position and rotation
///      while applying the mouse pan on top.
///
/// IMPORTANT:
///     This script uses Unity's NEW Input System.
///     It does NOT use Input.GetMouseButton().
/// </summary>
public class TouchCameraPan : MonoBehaviour
{
    [Header("Mouse Settings")]
    [SerializeField] private float sensitivity = 0.1f;

    [Tooltip("Mouse button used to look around. 0 = Left Mouse Button.")]
    [SerializeField] private int mouseButton = 0;

    [Header("Head Movement Limits")]
    [SerializeField] private float leftLimit = 80f;
    [SerializeField] private float rightLimit = 80f;
    [SerializeField] private float upLimit = 50f;
    [SerializeField] private float downLimit = 60f;

    [Header("Roll Offset")]
    [Tooltip("Fixed roll applied to the camera. Set to 0 for level, or -8 for the original cockpit tilt.")]
    [SerializeField] private float rollOffset = -8f;

    [Header("POV Target (non-child setup)")]
    [Tooltip("The pilot-eye Transform inside the cockpit. When assigned, " +
             "the camera positions itself here every frame and pans relative " +
             "to this orientation.")]
    [SerializeField] private Transform povTarget;

    private float yaw;
    private float pitch;

    private float startYaw;
    private float startPitch;

    private Vector2 lastMousePosition;

    private bool isDragging;

    private bool UsePovTarget
    {
        get { return povTarget != null; }
    }

    private void Start()
    {
        CaptureBaseline();
    }

    /// <summary>
    /// Captures the initial camera orientation.
    /// </summary>
    private void CaptureBaseline()
    {
        if (UsePovTarget)
        {
            // POV target represents the center view.
            yaw = 0f;
            pitch = 0f;
        }
        else
        {
            // Camera is a child of the cockpit.
            Vector3 angles = transform.localEulerAngles;

            yaw = NormalizeAngle(angles.y);
            pitch = NormalizeAngle(angles.x);
        }

        startYaw = yaw;
        startPitch = pitch;
    }

    private void Update()
    {
        HandleMouseInput();
    }

    private void LateUpdate()
    {
        ApplyTransform();
    }

    /// <summary>
    /// Reads mouse input using the NEW Unity Input System.
    /// </summary>
    private void HandleMouseInput()
    {
        // Make sure a mouse exists.
        if (Mouse.current == null)
            return;

        Mouse mouse = Mouse.current;

        // ---------------------------------------------------------
        // MOUSE BUTTON DOWN
        // ---------------------------------------------------------

        if (mouse.leftButton.wasPressedThisFrame)
        {
            isDragging = true;

            // Start from the mouse's CURRENT position.
            // This prevents a huge jump when clicking.
            lastMousePosition = mouse.position.ReadValue();

            return;
        }

        // ---------------------------------------------------------
        // MOUSE BUTTON UP
        // ---------------------------------------------------------

        if (mouse.leftButton.wasReleasedThisFrame)
        {
            isDragging = false;
            return;
        }

        // ---------------------------------------------------------
        // MOUSE DRAG
        // ---------------------------------------------------------

        if (!isDragging)
            return;

        Vector2 currentMousePosition =
            mouse.position.ReadValue();

        Vector2 delta =
            currentMousePosition - lastMousePosition;

        // ---------------------------------------------------------
        // HORIZONTAL
        // ---------------------------------------------------------

        yaw -= delta.x * sensitivity;

        // ---------------------------------------------------------
        // VERTICAL
        // ---------------------------------------------------------

        pitch += delta.y * sensitivity;

        // ---------------------------------------------------------
        // LIMIT YAW
        // ---------------------------------------------------------

        yaw = Mathf.Clamp(
            yaw,
            startYaw - leftLimit,
            startYaw + rightLimit);

        // ---------------------------------------------------------
        // LIMIT PITCH
        // ---------------------------------------------------------

        pitch = Mathf.Clamp(
            pitch,
            startPitch - downLimit,
            startPitch + upLimit);

        // Store current mouse position.
        lastMousePosition = currentMousePosition;
    }

    /// <summary>
    /// Applies the calculated camera rotation.
    /// </summary>
    private void ApplyTransform()
    {
        Quaternion panRotation =
            Quaternion.Euler(
                pitch,
                yaw,
                rollOffset);

        if (UsePovTarget)
        {
            // Follow pilot-eye position.
            transform.position =
                povTarget.position;

            // Apply mouse pan relative to the POV target.
            transform.rotation =
                povTarget.rotation * panRotation;
        }
        else
        {
            // Camera is a child of the cockpit.
            transform.localRotation =
                panRotation;
        }
    }

    /// <summary>
    /// Synchronizes the internal pan values with the camera's
    /// current rotation.
    ///
    /// Useful when another script temporarily moves the camera.
    /// </summary>
    public void SyncStateToCurrentRotation()
    {
        if (UsePovTarget)
        {
            Quaternion offset =
                Quaternion.Inverse(povTarget.rotation) *
                transform.rotation;

            Vector3 angles =
                offset.eulerAngles;

            yaw = NormalizeAngle(angles.y);
            pitch = NormalizeAngle(angles.x);
        }
        else
        {
            Vector3 angles =
                transform.localEulerAngles;

            yaw = NormalizeAngle(angles.y);
            pitch = NormalizeAngle(angles.x);
        }

        // Reset mouse state.
        if (Mouse.current != null)
        {
            lastMousePosition =
                Mouse.current.position.ReadValue();
        }

        isDragging = false;
    }

    /// <summary>
    /// Allows another script to change the POV target.
    /// </summary>
    public void SetPovTarget(Transform target)
    {
        povTarget = target;

        CaptureBaseline();
    }

    private static float NormalizeAngle(float angle)
    {
        if (angle > 180f)
            angle -= 360f;

        return angle;
    }
}