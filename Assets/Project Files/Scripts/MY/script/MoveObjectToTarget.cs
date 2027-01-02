using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class MoveObjectToTarget : MonoBehaviour
{
    [Header("Target")]
    public Transform targetPosition;

    [Header("Manual Target Transform")]
    public bool useManualTransform = false;

    public Vector3 targetManualPosition;
    public Vector3 targetManualRotation;

    [Header("Movement")]
    public float moveSpeed = 5f;
    public float rotationSpeed = 5f;

    [Header("Events")]
    public UnityEvent OnReachedTarget;

    private bool isMoving = false;
    private bool eventTriggered = false;

    private Camera mainCamera;

    private Vector3 finalTargetPosition;
    private Quaternion finalTargetRotation;

    private void Start()
    {
        mainCamera = Camera.main;

        UpdateTargetTransform();
    }

    private void Update()
    {
        // Update target values
        UpdateTargetTransform();

        // -----------------------------
        // MOVE OBJECT
        // -----------------------------
        if (isMoving)
        {
            // Smooth position movement
            transform.position = Vector3.MoveTowards(
                transform.position,
                finalTargetPosition,
                moveSpeed * Time.deltaTime
            );

            // Smooth rotation movement
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                finalTargetRotation,
                rotationSpeed * 100f * Time.deltaTime
            );

            // Check position and rotation reached
            bool positionReached =
                Vector3.Distance(
                    transform.position,
                    finalTargetPosition
                ) < 0.01f;

            bool rotationReached =
                Quaternion.Angle(
                    transform.rotation,
                    finalTargetRotation
                ) < 0.1f;

            if (positionReached && rotationReached)
            {
                // Exact final position
                transform.position = finalTargetPosition;

                // Exact final rotation
                transform.rotation = finalTargetRotation;

                isMoving = false;

                // Trigger event only once
                if (!eventTriggered)
                {
                    eventTriggered = true;
                    OnReachedTarget?.Invoke();
                }
            }
        }

        // -----------------------------
        // TOUCH INPUT
        // -----------------------------
        if (Touchscreen.current != null)
        {
            if (Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                Vector2 touchPosition =
                    Touchscreen.current.primaryTouch.position.ReadValue();

                CheckObjectClicked(touchPosition);
            }
        }

        // -----------------------------
        // MOUSE INPUT
        // -----------------------------
        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                Vector2 mousePosition =
                    Mouse.current.position.ReadValue();

                CheckObjectClicked(mousePosition);
            }
        }
    }

    // -----------------------------
    // UPDATE TARGET TRANSFORM
    // -----------------------------
    private void UpdateTargetTransform()
    {
        if (useManualTransform)
        {
            // Use manually entered Position
            finalTargetPosition = targetManualPosition;

            // Use manually entered Rotation
            finalTargetRotation =
                Quaternion.Euler(targetManualRotation);
        }
        else
        {
            // Use Target Transform
            if (targetPosition != null)
            {
                finalTargetPosition =
                    targetPosition.position;

                finalTargetRotation =
                    targetPosition.rotation;
            }
        }
    }

    // -----------------------------
    // CHECK CLICK / TOUCH
    // -----------------------------
    private void CheckObjectClicked(Vector2 screenPosition)
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (mainCamera == null)
            return;

        Ray ray =
            mainCamera.ScreenPointToRay(screenPosition);

        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            // Check if clicked object is this object
            if (hit.transform == transform ||
                hit.transform.IsChildOf(transform))
            {
                StartMovement();
            }
        }
    }

    // -----------------------------
    // START MOVEMENT
    // -----------------------------
    private void StartMovement()
    {
        // Make sure a target exists
        if (useManualTransform || targetPosition != null)
        {
            UpdateTargetTransform();

            isMoving = true;
            eventTriggered = false;
        }
    }

    // -----------------------------
    // MOUSE CLICK SUPPORT
    // -----------------------------
    private void OnMouseDown()
    {
        StartMovement();
    }
}