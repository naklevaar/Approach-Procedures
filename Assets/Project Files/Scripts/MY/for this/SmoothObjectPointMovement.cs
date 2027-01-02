
using UnityEngine;

public class SmoothObjectPointMovement : MonoBehaviour
{
    [Header("Object Reference")]
    [SerializeField] private Transform objectToMove;

    [Header("Movement Points")]
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform[] middlePoints;
    [SerializeField] private Transform endPoint;

    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float rotationSpeed = 3f;

    [Header("Curve Settings")]
    [Tooltip("How much the object curves while moving between points.")]
    [SerializeField] private float curveAmount = 2f;

    [Tooltip("Direction of the curve. Positive/negative changes the curve direction.")]
    [SerializeField] private float curveDirection = 1f;

    [Header("Middle Point Z Rotation")]
    [Tooltip("Additional Z rotation applied at every middle point.")]
    [SerializeField] private float zRotationAmount = 10f;

    [Tooltip("How smoothly the additional Z rotation is applied.")]
    [SerializeField] private float zRotationSmoothSpeed = 2f;

    [Header("Start Automatically")]
    [SerializeField] private bool playOnStart = true;

    private Transform[] allPoints;

    private int currentPointIndex = 1;

    private bool isMoving = false;

    private float pathProgress = 0f;

    private float currentAdditionalZRotation = 0f;
    private float targetAdditionalZRotation = 0f;

    private Quaternion baseRotation;

    private Vector3 curveOffset;

    private void Start()
    {
        if (objectToMove == null)
        {
            objectToMove = transform;
        }

        CreatePointArray();

        if (playOnStart)
        {
            StartMovement();
        }
    }

    private void Update()
    {
        if (!isMoving)
            return;

        MoveObject();

        ApplyAdditionalZRotation();
    }

    private void CreatePointArray()
    {
        int middleCount = middlePoints != null ? middlePoints.Length : 0;

        allPoints = new Transform[middleCount + 2];

        // Start
        allPoints[0] = startPoint;

        // Middle points
        for (int i = 0; i < middleCount; i++)
        {
            allPoints[i + 1] = middlePoints[i];
        }

        // End
        allPoints[allPoints.Length - 1] = endPoint;
    }

    public void StartMovement()
    {
        if (objectToMove == null)
            return;

        if (allPoints == null || allPoints.Length == 0)
        {
            CreatePointArray();
        }

        if (allPoints[0] == null)
        {
            Debug.LogWarning("Start Point is not assigned.");
            return;
        }

        // Place object at start
        objectToMove.position = allPoints[0].position;
        objectToMove.rotation = allPoints[0].rotation;

        currentPointIndex = 1;

        pathProgress = 0f;

        currentAdditionalZRotation = 0f;
        targetAdditionalZRotation = 0f;

        baseRotation = allPoints[0].rotation;

        CalculateCurve();

        isMoving = true;
    }

    private void MoveObject()
    {
        if (currentPointIndex >= allPoints.Length)
        {
            isMoving = false;
            return;
        }

        Transform currentTarget = allPoints[currentPointIndex];

        if (currentTarget == null)
        {
            currentPointIndex++;
            pathProgress = 0f;

            if (currentPointIndex < allPoints.Length)
            {
                CalculateCurve();
            }

            return;
        }

        Transform previousPoint = allPoints[currentPointIndex - 1];

        if (previousPoint == null)
        {
            previousPoint = objectToMove;
        }

        // Progress along the current path
        float distance = Vector3.Distance(
            previousPoint.position,
            currentTarget.position
        );

        if (distance > 0.001f)
        {
            pathProgress += (moveSpeed / distance) * Time.deltaTime;
        }
        else
        {
            pathProgress = 1f;
        }

        pathProgress = Mathf.Clamp01(pathProgress);

        // Create smooth curved position
        Vector3 curvedPosition = CalculateBezierPosition(
            previousPoint.position,
            curveOffset,
            currentTarget.position,
            pathProgress
        );

        objectToMove.position = curvedPosition;

        // Calculate movement direction
        float lookAheadProgress = Mathf.Clamp01(pathProgress + 0.01f);

        Vector3 lookAheadPosition = CalculateBezierPosition(
            previousPoint.position,
            curveOffset,
            currentTarget.position,
            lookAheadProgress
        );

        Vector3 movementDirection =
            lookAheadPosition - objectToMove.position;

        if (movementDirection.sqrMagnitude > 0.0001f)
        {
            Quaternion movementRotation =
                Quaternion.LookRotation(
                    movementDirection.normalized,
                    Vector3.up
                );

            // Keep the target point's rotation as the main rotation
            baseRotation = Quaternion.Slerp(
                baseRotation,
                movementRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        // Reached current point
        if (pathProgress >= 1f)
        {
            objectToMove.position = currentTarget.position;

            // Follow the exact target rotation
            baseRotation = currentTarget.rotation;

            // Check whether this is a middle point
            bool isMiddlePoint =
                currentPointIndex > 0 &&
                currentPointIndex < allPoints.Length - 1;

            if (isMiddlePoint)
            {
                // Add the Inspector Z rotation
                targetAdditionalZRotation += zRotationAmount;
            }

            currentPointIndex++;

            pathProgress = 0f;

            // Calculate curve for next section
            if (currentPointIndex < allPoints.Length)
            {
                CalculateCurve();
            }
            else
            {
                isMoving = false;
            }
        }
    }

    private void CalculateCurve()
    {
        if (currentPointIndex >= allPoints.Length)
            return;

        Transform previousPoint = allPoints[currentPointIndex - 1];
        Transform nextPoint = allPoints[currentPointIndex];

        if (previousPoint == null || nextPoint == null)
            return;

        Vector3 start = previousPoint.position;
        Vector3 end = nextPoint.position;

        Vector3 direction = (end - start).normalized;

        // Perpendicular direction for creating the curve
        Vector3 curveSide = Vector3.Cross(
            direction,
            Vector3.up
        ).normalized;

        // If direction is almost vertical, use another axis
        if (curveSide.sqrMagnitude < 0.001f)
        {
            curveSide = Vector3.Cross(
                direction,
                Vector3.right
            ).normalized;
        }

        Vector3 midpoint = Vector3.Lerp(
            start,
            end,
            0.5f
        );

        // Create the curve control point
        curveOffset =
            midpoint +
            curveSide * curveAmount * curveDirection;
    }

    private Vector3 CalculateBezierPosition(
        Vector3 start,
        Vector3 control,
        Vector3 end,
        float t)
    {
        // Quadratic Bezier curve
        float oneMinusT = 1f - t;

        return
            oneMinusT * oneMinusT * start +
            2f * oneMinusT * t * control +
            t * t * end;
    }

    private void ApplyAdditionalZRotation()
    {
        // Gradually rotate toward target Z rotation
        currentAdditionalZRotation = Mathf.Lerp(
            currentAdditionalZRotation,
            targetAdditionalZRotation,
            zRotationSmoothSpeed * Time.deltaTime
        );

        // Apply additional Z rotation
        Quaternion additionalRotation =
            Quaternion.Euler(
                0f,
                0f,
                currentAdditionalZRotation
            );

        objectToMove.rotation =
            baseRotation * additionalRotation;
    }

    public void StopMovement()
    {
        isMoving = false;
    }

    public void RestartMovement()
    {
        StopMovement();

        currentPointIndex = 1;

        pathProgress = 0f;

        currentAdditionalZRotation = 0f;
        targetAdditionalZRotation = 0f;

        StartMovement();
    }
}
