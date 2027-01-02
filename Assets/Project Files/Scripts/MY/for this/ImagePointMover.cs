using UnityEngine;

public class ImagePointMover : MonoBehaviour
{
    [Header("Object")]
    [SerializeField] private GameObject objectToMove;

    [Header("Movement")]
    [SerializeField] private float moveDuration = 3f;

    [Header("Movement Type")]
    [SerializeField] private bool useCurve = false;

    [Header("Straight Movement")]
    [SerializeField] private Transform straightStartPoint;
    [SerializeField] private Transform straightEndPoint;

    [Header("Curved Movement")]
    [SerializeField] private Transform curveStartPoint;
    [SerializeField] private Transform[] curveMiddlePoints;
    [SerializeField] private Transform curveEndPoint;

    [Header("Middle Point - BEFORE Rotation")]
    [Tooltip("Rotation used while moving toward each middle point.")]
    [SerializeField] private Vector3[] beforeMiddleRotations;

    [Header("Middle Point - AFTER Rotation")]
    [Tooltip("Rotation applied gradually after reaching each middle point.")]
    [SerializeField] private Vector3[] afterMiddleRotations;

    [Header("End Point Rotation")]
    [SerializeField] private Vector3 endPointRotation;

    [Header("Rotation Settings - Curve Only")]
    [SerializeField] private bool rotateObjectWithMovement = true;

    [SerializeField] private float rotationSmoothness = 5f;

    [Header("Auto Start")]
    [SerializeField] private bool startWhenObjectIsEnabled = true;

    private float movementTimer;

    private bool isMoving;

    private bool previousObjectState;

    // Current point/segment
    private int currentSegment = 0;

    // True when object reached a middle point
    // and is currently doing the AFTER rotation.
    private bool isRotatingAfterMiddle = false;

    // Target rotation for AFTER rotation
    private Quaternion targetRotation;

    // Used to make sure Before rotation is applied only once
    private int beforeRotationAppliedForSegment = -1;

    private void Start()
    {
        if (objectToMove != null)
        {
            previousObjectState = objectToMove.activeSelf;

            if (startWhenObjectIsEnabled &&
                objectToMove.activeSelf)
            {
                StartMovement();
            }
        }
    }

    private void Update()
    {
        if (objectToMove == null)
            return;

        // Detect object becoming enabled
        if (startWhenObjectIsEnabled)
        {
            if (objectToMove.activeSelf &&
                !previousObjectState)
            {
                StartMovement();
            }
        }

        previousObjectState = objectToMove.activeSelf;

        if (!isMoving)
            return;

        if (useCurve)
        {
            MoveAlongCurve();
        }
        else
        {
            MoveStraight();
        }
    }

    // ============================================================
    // START MOVEMENT
    // ============================================================

    private void StartMovement()
    {
        if (objectToMove == null)
            return;

        if (!objectToMove.activeSelf)
            return;

        movementTimer = 0f;

        isMoving = true;

        currentSegment = 0;

        isRotatingAfterMiddle = false;

        beforeRotationAppliedForSegment = -1;

        Transform startPoint = useCurve
            ? curveStartPoint
            : straightStartPoint;

        if (startPoint == null)
        {
            Debug.LogWarning(
                "ImagePointMover: Start Point is missing."
            );

            isMoving = false;
            return;
        }

        // Set starting position
        objectToMove.transform.position =
            startPoint.position;

        // ========================================================
        // CURVE START ROTATION
        // ========================================================

        if (useCurve &&
            rotateObjectWithMovement)
        {
            Vector3 startRotation =
                startPoint.eulerAngles;

            objectToMove.transform.rotation =
                Quaternion.Euler(startRotation);
        }
    }

    // ============================================================
    // STRAIGHT MOVEMENT
    // ============================================================

    private void MoveStraight()
    {
        if (straightStartPoint == null ||
            straightEndPoint == null)
        {
            isMoving = false;
            return;
        }

        movementTimer += Time.deltaTime;

        float t =
            Mathf.Clamp01(
                movementTimer / moveDuration
            );

        // Position only
        objectToMove.transform.position =
            Vector3.Lerp(
                straightStartPoint.position,
                straightEndPoint.position,
                t
            );

        // IMPORTANT:
        // NO ROTATION IN STRAIGHT MODE.

        if (t >= 1f)
        {
            FinishMovement();
        }
    }

    // ============================================================
    // CURVED MOVEMENT
    // ============================================================

    private void MoveAlongCurve()
    {
        if (curveStartPoint == null ||
            curveEndPoint == null)
        {
            isMoving = false;
            return;
        }

        int middleCount =
            curveMiddlePoints != null
                ? curveMiddlePoints.Length
                : 0;

        int totalPoints =
            middleCount + 2;

        Transform[] points =
            new Transform[totalPoints];

        points[0] =
            curveStartPoint;

        for (int i = 0;
             i < middleCount;
             i++)
        {
            points[i + 1] =
                curveMiddlePoints[i];
        }

        points[totalPoints - 1] =
            curveEndPoint;

        // ========================================================
        // IMPORTANT:
        // If we are rotating after reaching a middle point,
        // DO NOT MOVE TO THE NEXT POINT YET.
        // ========================================================

        if (isRotatingAfterMiddle)
        {
            RotateAfterMiddle();

            return;
        }

        // ========================================================
        // APPLY BEFORE ROTATION
        // ========================================================
        //
        // This rotation is used while traveling toward
        // the current middle point.
        //
        // It is applied only ONCE when entering that segment.
        // ========================================================

        if (rotateObjectWithMovement &&
            currentSegment < middleCount)
        {
            if (beforeRotationAppliedForSegment !=
                currentSegment)
            {
                ApplyBeforeMiddleRotation(
                    currentSegment
                );

                beforeRotationAppliedForSegment =
                    currentSegment;
            }
        }

        // ========================================================
        // MOVEMENT TIMER
        // ========================================================

        movementTimer += Time.deltaTime;

        float segmentDuration =
            moveDuration /
            Mathf.Max(1, totalPoints - 1);

        float segmentT =
            Mathf.Clamp01(
                movementTimer / segmentDuration
            );

        Transform pointA =
            points[currentSegment];

        Transform pointB =
            points[currentSegment + 1];

        if (pointA == null ||
            pointB == null)
        {
            isMoving = false;
            return;
        }

        // ========================================================
        // POSITION
        // ========================================================

        objectToMove.transform.position =
            Vector3.Lerp(
                pointA.position,
                pointB.position,
                segmentT
            );

        // ========================================================
        // REACHED CURRENT POINT
        // ========================================================

        if (segmentT >= 1f)
        {
            // Make position EXACTLY equal to point
            objectToMove.transform.position =
                pointB.position;

            // ====================================================
            // MIDDLE POINT REACHED
            // ====================================================

            if (currentSegment < middleCount)
            {
                int middleIndex =
                    currentSegment;

                if (rotateObjectWithMovement &&
                    afterMiddleRotations != null &&
                    middleIndex <
                    afterMiddleRotations.Length)
                {
                    // Get AFTER rotation
                    Vector3 afterRotation =
                        afterMiddleRotations[
                            middleIndex
                        ];

                    targetRotation =
                        Quaternion.Euler(
                            afterRotation
                        );

                    // Start gradual AFTER rotation
                    isRotatingAfterMiddle = true;
                }
                else
                {
                    // No after rotation assigned.
                    // Continue immediately.
                    MoveToNextSegment(
                        totalPoints
                    );
                }
            }
            else
            {
                // =================================================
                // END POINT REACHED
                // =================================================

                if (rotateObjectWithMovement)
                {
                    targetRotation =
                        Quaternion.Euler(
                            endPointRotation
                        );

                    isRotatingAfterMiddle = true;
                }
                else
                {
                    FinishMovement();
                }
            }
        }
    }

    // ============================================================
    // APPLY BEFORE MIDDLE ROTATION
    // ============================================================

    private void ApplyBeforeMiddleRotation(
        int middleIndex)
    {
        if (beforeMiddleRotations == null)
            return;

        if (middleIndex <
            0 ||
            middleIndex >=
            beforeMiddleRotations.Length)
        {
            return;
        }

        Vector3 beforeRotation =
            beforeMiddleRotations[
                middleIndex
            ];

        // Apply the BEFORE rotation
        // while travelling toward the middle point.
        objectToMove.transform.rotation =
            Quaternion.Euler(
                beforeRotation
            );
    }

    // ============================================================
    // ROTATE AFTER REACHING MIDDLE
    // ============================================================

    private void RotateAfterMiddle()
    {
        // Gradually rotate from current rotation
        // to the AFTER rotation.

        objectToMove.transform.rotation =
            Quaternion.RotateTowards(
                objectToMove.transform.rotation,
                targetRotation,
                rotationSmoothness *
                100f *
                Time.deltaTime
            );

        // Check whether target rotation is reached
        if (Quaternion.Angle(
                objectToMove.transform.rotation,
                targetRotation
            ) <= 0.1f)
        {
            // Make it exactly equal
            objectToMove.transform.rotation =
                targetRotation;

            isRotatingAfterMiddle = false;

            // Continue to next point
            int middleCount =
                curveMiddlePoints != null
                    ? curveMiddlePoints.Length
                    : 0;

            int totalPoints =
                middleCount + 2;

            // If this was the END rotation,
            // finish the movement.
            if (currentSegment >= middleCount)
            {
                FinishMovement();
                return;
            }

            MoveToNextSegment(
                totalPoints
            );
        }
    }

    // ============================================================
    // NEXT SEGMENT
    // ============================================================

    private void MoveToNextSegment(
        int totalPoints)
    {
        currentSegment++;

        movementTimer = 0f;

        beforeRotationAppliedForSegment =
            -1;

        // Safety
        if (currentSegment >=
            totalPoints - 1)
        {
            FinishMovement();
        }
    }

    // ============================================================
    // FINISH
    // ============================================================

    private void FinishMovement()
    {
        isMoving = false;

        isRotatingAfterMiddle = false;

        movementTimer = 0f;

        if (useCurve &&
            curveEndPoint != null)
        {
            // Exact final position
            objectToMove.transform.position =
                curveEndPoint.position;

            if (rotateObjectWithMovement)
            {
                // Exact final rotation
                objectToMove.transform.rotation =
                    Quaternion.Euler(
                        endPointRotation
                    );
            }
        }
        else if (!useCurve &&
                 straightEndPoint != null)
        {
            // Exact final position
            objectToMove.transform.position =
                straightEndPoint.position;

            // NO ROTATION IN STRAIGHT MODE
        }
    }

    // ============================================================
    // PUBLIC FUNCTIONS
    // ============================================================

    public void PlayMovement()
    {
        StartMovement();
    }

    public void StopMovement()
    {
        isMoving = false;

        isRotatingAfterMiddle = false;

        movementTimer = 0f;
    }

    public void ResetToStart()
    {
        if (objectToMove == null)
            return;

        Transform startPoint = useCurve
            ? curveStartPoint
            : straightStartPoint;

        if (startPoint == null)
            return;

        objectToMove.transform.position =
            startPoint.position;

        if (useCurve &&
            rotateObjectWithMovement)
        {
            objectToMove.transform.rotation =
                Quaternion.Euler(
                    startPoint.eulerAngles
                );
        }

        movementTimer = 0f;

        currentSegment = 0;

        beforeRotationAppliedForSegment =
            -1;

        isRotatingAfterMiddle = false;

        isMoving = false;
    }

    public bool IsMoving()
    {
        return isMoving;
    }
}