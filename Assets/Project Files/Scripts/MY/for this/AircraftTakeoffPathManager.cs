//using System.Collections.Generic;
//using UnityEngine;

//public class AircraftTakeoffPathManager : MonoBehaviour
//{
//    [Header("Aircraft")]
//    [SerializeField] private Transform aircraft;

//    [Header("Flight Path")]
//    [SerializeField] private Transform startPoint;
//    [SerializeField] private Transform endPoint;

//    [Tooltip("Add as many middle points as you want.")]
//    [SerializeField] private List<Transform> middlePoints = new List<Transform>();

//    [Header("Movement")]
//    [SerializeField] private float duration = 10f;
//    [SerializeField] private float acceleration = 2f;
//    [SerializeField] private float startSpeedMultiplier = 0.15f;

//    [Header("Flight Rotation")]
//    [Tooltip("Used only as fallback when a point is missing.")]
//    [SerializeField] private Vector3 flightRotation = new Vector3(-90f, 0f, 0f);

//    [Header("Rotation Smoothness")]
//    [SerializeField] private float rotationSmoothness = 8f;

//    [Header("Path Smoothing")]
//    [SerializeField] private int curveResolution = 20;

//    [Header("Control")]
//    [SerializeField] private bool playOnStart = true;

//    private readonly List<Vector3> pathPoints = new List<Vector3>();
//    private readonly List<Quaternion> rotationPoints = new List<Quaternion>();

//    private float progress;
//    private float currentSpeed;
//    private bool isMoving;

//    private void Start()
//    {
//        BuildPath();

//        if (playOnStart)
//        {
//            PlayTakeoff();
//        }
//    }

//    private void Update()
//    {
//        if (!isMoving || aircraft == null || pathPoints.Count < 2)
//            return;

//        MoveAircraft();
//    }

//    // ============================================================
//    // BUILD PATH
//    // ============================================================

//    private void BuildPath()
//    {
//        pathPoints.Clear();
//        rotationPoints.Clear();

//        if (startPoint == null || endPoint == null)
//        {
//            Debug.LogWarning(
//                "AircraftTakeoffPathManager: Start Point or End Point is missing."
//            );

//            return;
//        }

//        List<Vector3> controlPoints = new List<Vector3>();
//        List<Quaternion> controlRotations = new List<Quaternion>();

//        // ========================================================
//        // START POINT
//        // ========================================================

//        controlPoints.Add(
//            GetLocalPosition(startPoint)
//        );

//        controlRotations.Add(
//            GetPointRotation(startPoint)
//        );

//        // ========================================================
//        // MIDDLE POINTS
//        // ========================================================

//        if (middlePoints != null)
//        {
//            foreach (Transform point in middlePoints)
//            {
//                if (point != null)
//                {
//                    controlPoints.Add(
//                        GetLocalPosition(point)
//                    );

//                    controlRotations.Add(
//                        GetPointRotation(point)
//                    );
//                }
//            }
//        }

//        // ========================================================
//        // END POINT
//        // ========================================================

//        controlPoints.Add(
//            GetLocalPosition(endPoint)
//        );

//        controlRotations.Add(
//            GetPointRotation(endPoint)
//        );

//        // ========================================================
//        // POSITION PATH
//        // ========================================================

//        if (controlPoints.Count == 2)
//        {
//            pathPoints.Add(controlPoints[0]);
//            pathPoints.Add(controlPoints[1]);
//        }
//        else
//        {
//            for (int i = 0; i < controlPoints.Count - 1; i++)
//            {
//                Vector3 p0 =
//                    i == 0
//                        ? controlPoints[i]
//                        : controlPoints[i - 1];

//                Vector3 p1 =
//                    controlPoints[i];

//                Vector3 p2 =
//                    controlPoints[i + 1];

//                Vector3 p3 =
//                    i + 2 < controlPoints.Count
//                        ? controlPoints[i + 2]
//                        : controlPoints[i + 1];

//                for (int j = 0; j < curveResolution; j++)
//                {
//                    float t =
//                        j / (float)curveResolution;

//                    Vector3 point =
//                        CatmullRom(
//                            p0,
//                            p1,
//                            p2,
//                            p3,
//                            t
//                        );

//                    pathPoints.Add(point);
//                }
//            }

//            pathPoints.Add(
//                controlPoints[controlPoints.Count - 1]
//            );
//        }

//        // ========================================================
//        // ROTATION PATH
//        // ========================================================

//        for (int i = 0; i < controlRotations.Count; i++)
//        {
//            rotationPoints.Add(
//                controlRotations[i]
//            );
//        }
//    }

//    // ============================================================
//    // GET LOCAL POSITION
//    // ============================================================

//    private Vector3 GetLocalPosition(Transform target)
//    {
//        if (target == null)
//            return Vector3.zero;

//        return target.localPosition;
//    }

//    // ============================================================
//    // GET POINT ROTATION
//    // ============================================================

//    private Quaternion GetPointRotation(Transform target)
//    {
//        if (target == null)
//        {
//            return Quaternion.Euler(
//                flightRotation
//            );
//        }

//        // Take the EXACT local rotation from the Transform.
//        // X, Y and Z are all respected.

//        return target.localRotation;
//    }

//    // ============================================================
//    // AIRCRAFT MOVEMENT
//    // ============================================================

//    private void MoveAircraft()
//    {
//        // Smooth acceleration
//        currentSpeed = Mathf.MoveTowards(
//            currentSpeed,
//            1f,
//            acceleration * Time.deltaTime
//        );

//        // Smooth progress
//        progress +=
//            (Time.deltaTime / duration) *
//            Mathf.Lerp(
//                startSpeedMultiplier,
//                1f,
//                currentSpeed
//            );

//        progress = Mathf.Clamp01(progress);

//        // ========================================================
//        // POSITION
//        // ========================================================

//        Vector3 currentPosition =
//            GetPathPosition(progress);

//        aircraft.localPosition =
//            currentPosition;

//        // ========================================================
//        // ROTATION
//        // ========================================================

//        Quaternion currentRotation =
//            GetPathRotation(progress);

//        aircraft.localRotation =
//            Quaternion.Slerp(
//                aircraft.localRotation,
//                currentRotation,
//                rotationSmoothness *
//                Time.deltaTime
//            );

//        // ========================================================
//        // FINISHED
//        // ========================================================

//        if (progress >= 1f)
//        {
//            isMoving = false;

//            // Exact END POSITION
//            aircraft.localPosition =
//                GetLocalPosition(endPoint);

//            // Exact END ROTATION
//            aircraft.localRotation =
//                GetPointRotation(endPoint);

//            Debug.Log(
//                "Aircraft Takeoff Completed."
//            );
//        }
//    }

//    // ============================================================
//    // GET POSITION ON PATH
//    // ============================================================

//    private Vector3 GetPathPosition(float t)
//    {
//        if (pathPoints.Count == 0)
//        {
//            return aircraft != null
//                ? aircraft.localPosition
//                : Vector3.zero;
//        }

//        if (pathPoints.Count == 1)
//        {
//            return pathPoints[0];
//        }

//        float scaledT =
//            t * (pathPoints.Count - 1);

//        int index =
//            Mathf.FloorToInt(scaledT);

//        index =
//            Mathf.Clamp(
//                index,
//                0,
//                pathPoints.Count - 2
//            );

//        float localT =
//            scaledT - index;

//        return Vector3.Lerp(
//            pathPoints[index],
//            pathPoints[index + 1],
//            localT
//        );
//    }

//    // ============================================================
//    // GET ROTATION ON PATH
//    // ============================================================

//    private Quaternion GetPathRotation(float t)
//    {
//        if (rotationPoints.Count == 0)
//        {
//            return Quaternion.Euler(
//                flightRotation
//            );
//        }

//        if (rotationPoints.Count == 1)
//        {
//            return rotationPoints[0];
//        }

//        float scaledT =
//            t * (rotationPoints.Count - 1);

//        int index =
//            Mathf.FloorToInt(scaledT);

//        index =
//            Mathf.Clamp(
//                index,
//                0,
//                rotationPoints.Count - 2
//            );

//        float localT =
//            scaledT - index;

//        // Smoothly interpolate the complete
//        // X, Y and Z rotation between points.

//        return Quaternion.Slerp(
//            rotationPoints[index],
//            rotationPoints[index + 1],
//            localT
//        );
//    }

//    // ============================================================
//    // CATMULL-ROM SMOOTH CURVE
//    // ============================================================

//    private Vector3 CatmullRom(
//        Vector3 p0,
//        Vector3 p1,
//        Vector3 p2,
//        Vector3 p3,
//        float t)
//    {
//        float t2 = t * t;
//        float t3 = t2 * t;

//        return 0.5f * (
//            (2f * p1) +
//            (-p0 + p2) * t +
//            (2f * p0 -
//             5f * p1 +
//             4f * p2 -
//             p3) * t2 +
//            (-p0 +
//             3f * p1 -
//             3f * p2 +
//             p3) * t3
//        );
//    }

//    // ============================================================
//    // PLAY
//    // ============================================================

//    public void PlayTakeoff()
//    {
//        BuildPath();

//        progress = 0f;
//        currentSpeed = 0f;

//        isMoving = true;

//        if (aircraft != null &&
//            startPoint != null)
//        {
//            // Exact START POSITION
//            aircraft.localPosition =
//                GetLocalPosition(startPoint);

//            // Exact START ROTATION
//            // X, Y and Z come from StartPoint.
//            aircraft.localRotation =
//                GetPointRotation(startPoint);
//        }
//    }

//    // ============================================================
//    // STOP
//    // ============================================================

//    public void StopTakeoff()
//    {
//        isMoving = false;
//    }

//    // ============================================================
//    // RESET
//    // ============================================================

//    public void ResetAircraft()
//    {
//        isMoving = false;

//        progress = 0f;
//        currentSpeed = 0f;

//        if (aircraft != null &&
//            startPoint != null)
//        {
//            // Exact START POSITION
//            aircraft.localPosition =
//                GetLocalPosition(startPoint);

//            // Exact START ROTATION
//            aircraft.localRotation =
//                GetPointRotation(startPoint);
//        }
//    }

//    // ============================================================
//    // REBUILD PATH
//    // ============================================================

//    public void RebuildPath()
//    {
//        BuildPath();
//    }

//    // ============================================================
//    // GIZMOS
//    // ============================================================

//    private void OnDrawGizmos()
//    {
//        if (startPoint == null ||
//            endPoint == null)
//            return;

//        List<Vector3> previewPoints =
//            new List<Vector3>();

//        List<Vector3> controls =
//            new List<Vector3>();

//        // Start
//        controls.Add(
//            GetLocalPosition(startPoint)
//        );

//        // Middle
//        if (middlePoints != null)
//        {
//            foreach (Transform point in middlePoints)
//            {
//                if (point != null)
//                {
//                    controls.Add(
//                        GetLocalPosition(point)
//                    );
//                }
//            }
//        }

//        // End
//        controls.Add(
//            GetLocalPosition(endPoint)
//        );

//        // ========================================================
//        // DRAW PATH
//        // ========================================================

//        if (controls.Count == 2)
//        {
//            previewPoints.Add(controls[0]);
//            previewPoints.Add(controls[1]);
//        }
//        else
//        {
//            for (int i = 0;
//                 i < controls.Count - 1;
//                 i++)
//            {
//                Vector3 p0 =
//                    i == 0
//                        ? controls[i]
//                        : controls[i - 1];

//                Vector3 p1 =
//                    controls[i];

//                Vector3 p2 =
//                    controls[i + 1];

//                Vector3 p3 =
//                    i + 2 < controls.Count
//                        ? controls[i + 2]
//                        : controls[i + 1];

//                for (int j = 0;
//                     j < curveResolution;
//                     j++)
//                {
//                    float t =
//                        j /
//                        (float)curveResolution;

//                    previewPoints.Add(
//                        CatmullRom(
//                            p0,
//                            p1,
//                            p2,
//                            p3,
//                            t
//                        )
//                    );
//                }
//            }

//            previewPoints.Add(
//                controls[controls.Count - 1]
//            );
//        }

//        // ========================================================
//        // DRAW SMOOTH PATH
//        // ========================================================

//        Gizmos.color = Color.cyan;

//        for (int i = 0;
//             i < previewPoints.Count - 1;
//             i++)
//        {
//            Vector3 worldA =
//                transform.TransformPoint(
//                    previewPoints[i]
//                );

//            Vector3 worldB =
//                transform.TransformPoint(
//                    previewPoints[i + 1]
//                );

//            Gizmos.DrawLine(
//                worldA,
//                worldB
//            );
//        }

//        // ========================================================
//        // START POINT
//        // ========================================================

//        Gizmos.color = Color.green;

//        Gizmos.DrawSphere(
//            transform.TransformPoint(
//                GetLocalPosition(startPoint)
//            ),
//            0.3f
//        );

//        // ========================================================
//        // MIDDLE POINTS
//        // ========================================================

//        Gizmos.color = Color.yellow;

//        if (middlePoints != null)
//        {
//            foreach (Transform point in middlePoints)
//            {
//                if (point != null)
//                {
//                    Gizmos.DrawSphere(
//                        transform.TransformPoint(
//                            GetLocalPosition(point)
//                        ),
//                        0.25f
//                    );
//                }
//            }
//        }

//        // ========================================================
//        // END POINT
//        // ========================================================

//        Gizmos.color = Color.red;

//        Gizmos.DrawSphere(
//            transform.TransformPoint(
//                GetLocalPosition(endPoint)
//            ),
//            0.3f
//        );
//    }
//}




using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;

public class AircraftTakeoffPathManager : MonoBehaviour
{
    [Header("Aircraft")]
    [SerializeField] private Transform aircraft;

    [Header("Flight Path")]
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform endPoint;

    [Tooltip("Add as many middle points as you want.")]
    [SerializeField] private List<Transform> middlePoints = new List<Transform>();

    [Header("Movement")]
    [SerializeField] private float duration = 10f;
    [SerializeField] private float acceleration = 2f;
    [SerializeField] private float startSpeedMultiplier = 0.15f;

    [Header("Flight Rotation")]
    [Tooltip("Used only as fallback when a point is missing.")]
    [SerializeField] private Vector3 flightRotation = new Vector3(-90f, 0f, 0f);

    [Header("Rotation Smoothness")]
    [SerializeField] private float rotationSmoothness = 8f;

    [Header("Path Smoothing")]
    [SerializeField] private int curveResolution = 20;

    [Header("Control")]
    [SerializeField] private bool playOnStart = true;

    [Header("Aircraft Movement Audio")]
    [SerializeField] private AudioSource aircraftAudioSource;
    [SerializeField] private AudioClip aircraftMovementAudio;

    [SerializeField] private float audioFadeOutDuration = 1.5f;

    [Header("Flight Events")]
    [SerializeField] private UnityEvent OnFlightReached;

    private readonly List<Vector3> pathPoints = new List<Vector3>();
    private readonly List<Quaternion> rotationPoints = new List<Quaternion>();

    private float progress;
    private float currentSpeed;
    private bool isMoving;

    private Coroutine audioFadeCoroutine;

    private void Start()
    {
        BuildPath();

        if (playOnStart)
        {
            PlayTakeoff();
        }
    }

    private void Update()
    {
        if (!isMoving || aircraft == null || pathPoints.Count < 2)
            return;

        MoveAircraft();
    }

    // ============================================================
    // BUILD PATH
    // ============================================================

    private void BuildPath()
    {
        pathPoints.Clear();
        rotationPoints.Clear();

        if (startPoint == null || endPoint == null)
        {
            Debug.LogWarning(
                "AircraftTakeoffPathManager: Start Point or End Point is missing."
            );

            return;
        }

        List<Vector3> controlPoints = new List<Vector3>();
        List<Quaternion> controlRotations = new List<Quaternion>();

        // ========================================================
        // START POINT
        // ========================================================

        controlPoints.Add(
            GetLocalPosition(startPoint)
        );

        controlRotations.Add(
            GetPointRotation(startPoint)
        );

        // ========================================================
        // MIDDLE POINTS
        // ========================================================

        if (middlePoints != null)
        {
            foreach (Transform point in middlePoints)
            {
                if (point != null)
                {
                    controlPoints.Add(
                        GetLocalPosition(point)
                    );

                    controlRotations.Add(
                        GetPointRotation(point)
                    );
                }
            }
        }

        // ========================================================
        // END POINT
        // ========================================================

        controlPoints.Add(
            GetLocalPosition(endPoint)
        );

        controlRotations.Add(
            GetPointRotation(endPoint)
        );

        // ========================================================
        // POSITION PATH
        // ========================================================

        if (controlPoints.Count == 2)
        {
            pathPoints.Add(controlPoints[0]);
            pathPoints.Add(controlPoints[1]);
        }
        else
        {
            for (int i = 0; i < controlPoints.Count - 1; i++)
            {
                Vector3 p0 =
                    i == 0
                        ? controlPoints[i]
                        : controlPoints[i - 1];

                Vector3 p1 =
                    controlPoints[i];

                Vector3 p2 =
                    controlPoints[i + 1];

                Vector3 p3 =
                    i + 2 < controlPoints.Count
                        ? controlPoints[i + 2]
                        : controlPoints[i + 1];

                for (int j = 0; j < curveResolution; j++)
                {
                    float t =
                        j / (float)curveResolution;

                    Vector3 point =
                        CatmullRom(
                            p0,
                            p1,
                            p2,
                            p3,
                            t
                        );

                    pathPoints.Add(point);
                }
            }

            pathPoints.Add(
                controlPoints[controlPoints.Count - 1]
            );
        }

        // ========================================================
        // ROTATION PATH
        // ========================================================

        for (int i = 0; i < controlRotations.Count; i++)
        {
            rotationPoints.Add(
                controlRotations[i]
            );
        }
    }

    // ============================================================
    // GET LOCAL POSITION
    // ============================================================

    private Vector3 GetLocalPosition(Transform target)
    {
        if (target == null)
            return Vector3.zero;

        return target.localPosition;
    }

    // ============================================================
    // GET POINT ROTATION
    // ============================================================

    private Quaternion GetPointRotation(Transform target)
    {
        if (target == null)
        {
            return Quaternion.Euler(
                flightRotation
            );
        }

        // Take the EXACT local rotation from the Transform.
        // X, Y and Z are all respected.

        return target.localRotation;
    }

    // ============================================================
    // AIRCRAFT MOVEMENT
    // ============================================================

    private void MoveAircraft()
    {
        // Smooth acceleration
        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            1f,
            acceleration * Time.deltaTime
        );

        // Smooth progress
        progress +=
            (Time.deltaTime / duration) *
            Mathf.Lerp(
                startSpeedMultiplier,
                1f,
                currentSpeed
            );

        progress = Mathf.Clamp01(progress);

        // ========================================================
        // POSITION
        // ========================================================

        Vector3 currentPosition =
            GetPathPosition(progress);

        aircraft.localPosition =
            currentPosition;

        // ========================================================
        // ROTATION
        // ========================================================

        Quaternion currentRotation =
            GetPathRotation(progress);

        aircraft.localRotation =
            Quaternion.Slerp(
                aircraft.localRotation,
                currentRotation,
                rotationSmoothness *
                Time.deltaTime
            );

        // ========================================================
        // FINISHED
        // ========================================================

        if (progress >= 1f)
        {
            isMoving = false;

            // Smoothly fade out aircraft movement audio
            StopMovementAudio();

            // Exact END POSITION
            aircraft.localPosition =
                GetLocalPosition(endPoint);

            // Exact END ROTATION
            aircraft.localRotation =
                GetPointRotation(endPoint);

            Debug.Log(
                "Aircraft Takeoff Completed."
            );

            // Flight Reached Event
            OnFlightReached?.Invoke();
        }
    }

    // ============================================================
    // GET POSITION ON PATH
    // ============================================================

    private Vector3 GetPathPosition(float t)
    {
        if (pathPoints.Count == 0)
        {
            return aircraft != null
                ? aircraft.localPosition
                : Vector3.zero;
        }

        if (pathPoints.Count == 1)
        {
            return pathPoints[0];
        }

        float scaledT =
            t * (pathPoints.Count - 1);

        int index =
            Mathf.FloorToInt(scaledT);

        index =
            Mathf.Clamp(
                index,
                0,
                pathPoints.Count - 2
            );

        float localT =
            scaledT - index;

        return Vector3.Lerp(
            pathPoints[index],
            pathPoints[index + 1],
            localT
        );
    }

    // ============================================================
    // GET ROTATION ON PATH
    // ============================================================

    private Quaternion GetPathRotation(float t)
    {
        if (rotationPoints.Count == 0)
        {
            return Quaternion.Euler(
                flightRotation
            );
        }

        if (rotationPoints.Count == 1)
        {
            return rotationPoints[0];
        }

        float scaledT =
            t * (rotationPoints.Count - 1);

        int index =
            Mathf.FloorToInt(scaledT);

        index =
            Mathf.Clamp(
                index,
                0,
                rotationPoints.Count - 2
            );

        float localT =
            scaledT - index;

        // Smoothly interpolate the complete
        // X, Y and Z rotation between points.

        return Quaternion.Slerp(
            rotationPoints[index],
            rotationPoints[index + 1],
            localT
        );
    }

    // ============================================================
    // CATMULL-ROM SMOOTH CURVE
    // ============================================================

    private Vector3 CatmullRom(
        Vector3 p0,
        Vector3 p1,
        Vector3 p2,
        Vector3 p3,
        float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;

        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * t +
            (2f * p0 -
             5f * p1 +
             4f * p2 -
             p3) * t2 +
            (-p0 +
             3f * p1 -
             3f * p2 +
             p3) * t3
        );
    }

    // ============================================================
    // PLAY
    // ============================================================

    public void PlayTakeoff()
    {
        BuildPath();

        progress = 0f;
        currentSpeed = 0f;

        isMoving = true;

        if (aircraft != null &&
            startPoint != null)
        {
            // Exact START POSITION
            aircraft.localPosition =
                GetLocalPosition(startPoint);

            // Exact START ROTATION
            // X, Y and Z come from StartPoint.
            aircraft.localRotation =
                GetPointRotation(startPoint);
        }

        // Start aircraft movement audio
        PlayMovementAudio();
    }

    // ============================================================
    // AUDIO
    // ============================================================

    private void PlayMovementAudio()
    {
        if (aircraftAudioSource == null ||
            aircraftMovementAudio == null)
            return;

        if (audioFadeCoroutine != null)
        {
            StopCoroutine(audioFadeCoroutine);
            audioFadeCoroutine = null;
        }

        aircraftAudioSource.clip =
            aircraftMovementAudio;

        aircraftAudioSource.loop = true;

        // Restore volume before playing
        aircraftAudioSource.volume = 1f;

        if (!aircraftAudioSource.isPlaying)
        {
            aircraftAudioSource.Play();
        }
    }

    private void StopMovementAudio()
    {
        if (aircraftAudioSource == null)
            return;

        if (!aircraftAudioSource.isPlaying)
            return;

        if (audioFadeCoroutine != null)
        {
            StopCoroutine(audioFadeCoroutine);
        }

        audioFadeCoroutine =
            StartCoroutine(FadeOutAudio());
    }

    private IEnumerator FadeOutAudio()
    {
        float startingVolume =
            aircraftAudioSource.volume;

        float elapsed = 0f;

        while (elapsed < audioFadeOutDuration)
        {
            elapsed += Time.deltaTime;

            float t =
                elapsed / audioFadeOutDuration;

            aircraftAudioSource.volume =
                Mathf.Lerp(
                    startingVolume,
                    0f,
                    t
                );

            yield return null;
        }

        aircraftAudioSource.volume = 0f;

        aircraftAudioSource.Stop();

        aircraftAudioSource.volume = 1f;

        audioFadeCoroutine = null;
    }

    // ============================================================
    // STOP
    // ============================================================

    public void StopTakeoff()
    {
        isMoving = false;

        StopMovementAudio();
    }

    // ============================================================
    // RESET
    // ============================================================

    public void ResetAircraft()
    {
        isMoving = false;

        progress = 0f;
        currentSpeed = 0f;

        StopMovementAudio();

        if (aircraft != null &&
            startPoint != null)
        {
            // Exact START POSITION
            aircraft.localPosition =
                GetLocalPosition(startPoint);

            // Exact START ROTATION
            aircraft.localRotation =
                GetPointRotation(startPoint);
        }
    }

    // ============================================================
    // REBUILD PATH
    // ============================================================

    public void RebuildPath()
    {
        BuildPath();
    }

    // ============================================================
    // GIZMOS
    // ============================================================

    private void OnDrawGizmos()
    {
        if (startPoint == null ||
            endPoint == null)
            return;

        List<Vector3> previewPoints =
            new List<Vector3>();

        List<Vector3> controls =
            new List<Vector3>();

        // Start
        controls.Add(
            GetLocalPosition(startPoint)
        );

        // Middle
        if (middlePoints != null)
        {
            foreach (Transform point in middlePoints)
            {
                if (point != null)
                {
                    controls.Add(
                        GetLocalPosition(point)
                    );
                }
            }
        }

        // End
        controls.Add(
            GetLocalPosition(endPoint)
        );

        // ========================================================
        // DRAW PATH
        // ========================================================

        if (controls.Count == 2)
        {
            previewPoints.Add(controls[0]);
            previewPoints.Add(controls[1]);
        }
        else
        {
            for (int i = 0;
                 i < controls.Count - 1;
                 i++)
            {
                Vector3 p0 =
                    i == 0
                        ? controls[i]
                        : controls[i - 1];

                Vector3 p1 =
                    controls[i];

                Vector3 p2 =
                    controls[i + 1];

                Vector3 p3 =
                    i + 2 < controls.Count
                        ? controls[i + 2]
                        : controls[i + 1];

                for (int j = 0;
                     j < curveResolution;
                     j++)
                {
                    float t =
                        j /
                        (float)curveResolution;

                    previewPoints.Add(
                        CatmullRom(
                            p0,
                            p1,
                            p2,
                            p3,
                            t
                        )
                    );
                }
            }

            previewPoints.Add(
                controls[controls.Count - 1]
            );
        }

        // ========================================================
        // DRAW SMOOTH PATH
        // ========================================================

        Gizmos.color = Color.cyan;

        for (int i = 0;
             i < previewPoints.Count - 1;
             i++)
        {
            Vector3 worldA =
                transform.TransformPoint(
                    previewPoints[i]
                );

            Vector3 worldB =
                transform.TransformPoint(
                    previewPoints[i + 1]
                );

            Gizmos.DrawLine(
                worldA,
                worldB
            );
        }

        // ========================================================
        // START POINT
        // ========================================================

        Gizmos.color = Color.green;

        Gizmos.DrawSphere(
            transform.TransformPoint(
                GetLocalPosition(startPoint)
            ),
            0.3f
        );

        // ========================================================
        // MIDDLE POINTS
        // ========================================================

        Gizmos.color = Color.yellow;

        if (middlePoints != null)
        {
            foreach (Transform point in middlePoints)
            {
                if (point != null)
                {
                    Gizmos.DrawSphere(
                        transform.TransformPoint(
                            GetLocalPosition(point)
                        ),
                        0.25f
                    );
                }
            }
        }

        // ========================================================
        // END POINT
        // ========================================================

        Gizmos.color = Color.red;

        Gizmos.DrawSphere(
            transform.TransformPoint(
                GetLocalPosition(endPoint)
            ),
            0.3f
        );
    }
}




