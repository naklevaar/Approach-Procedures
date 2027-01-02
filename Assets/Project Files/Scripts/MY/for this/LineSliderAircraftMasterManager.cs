//using UnityEngine;
//using UnityEngine.UI;
//using UnityEngine.Events;

//public class LineSliderAircraftMasterManager : MonoBehaviour
//{
//    // =========================================================
//    // LINE RENDERER
//    // =========================================================

//    [Header("LINE RENDERER")]
//    [SerializeField] private LineRenderer lineRenderer;

//    [Header("LINE POINTS")]
//    [SerializeField] private Transform lineStartPoint;
//    [SerializeField] private Transform lineEndPoint;


//    // =========================================================
//    // SLIDER
//    // =========================================================

//    [Header("SLIDER")]
//    [SerializeField] private Slider slider;

//    [Tooltip("The slider value that the user must reach.")]
//    [SerializeField] private float correctSliderValue = 50f;

//    [Tooltip("Allowed difference from the correct slider value.")]
//    [SerializeField] private float sliderTolerance = 0.5f;


//    // =========================================================
//    // LINE HEIGHT
//    // =========================================================

//    [Header("LINE HEIGHT")]
//    [Tooltip("Maximum additional height added to the Line End Point when slider reaches its maximum.")]
//    [SerializeField] private float lineHeightIncrease = 10f;


//    // =========================================================
//    // LINE END CONTROL
//    // =========================================================

//    [Header("LINE END CONTROL")]
//    [SerializeField] private bool controlLineEndWithSlider = true;


//    // =========================================================
//    // AIRCRAFT
//    // =========================================================

//    [Header("AIRCRAFT")]
//    [SerializeField] private Transform aircraft;

//    [Tooltip("Aircraft movement start point.")]
//    [SerializeField] private Transform aircraftStartPoint;

//    [Tooltip("Aircraft movement end point.")]
//    [SerializeField] private Transform aircraftEndPoint;


//    // =========================================================
//    // AIRCRAFT HEIGHT
//    // =========================================================

//    [Header("AIRCRAFT HEIGHT")]
//    [Tooltip("When enabled, the aircraft gradually adjusts its Y height to exactly match the End Point Y.")]
//    [SerializeField] private bool matchEndPointHeightY = true;


//    // =========================================================
//    // AIRCRAFT MOVEMENT
//    // =========================================================

//    [Header("AIRCRAFT MOVEMENT")]
//    [SerializeField] private float movementDuration = 5f;

//    [Tooltip("If enabled, aircraft follows the rotation of the start and end points.")]
//    [SerializeField] private bool followPointRotation = true;

//    [Tooltip("Smoothly interpolates aircraft rotation between Start and End Point.")]
//    [SerializeField] private bool smoothRotation = true;


//    // =========================================================
//    // COMPLETION
//    // =========================================================

//    [Header("COMPLETION")]
//    [SerializeField] private bool lockSliderWhenCorrect = true;

//    [SerializeField] private bool automaticallyStartAircraft = true;


//    // =========================================================
//    // EVENTS
//    // =========================================================

//    [Header("EVENTS")]
//    [SerializeField] private UnityEvent onCorrectValue;

//    [SerializeField] private UnityEvent onAircraftMovementStarted;

//    [SerializeField] private UnityEvent onAircraftMovementCompleted;


//    // =========================================================
//    // INTERNAL VARIABLES
//    // =========================================================

//    private bool isCorrect = false;

//    private bool aircraftMoving = false;

//    private float movementTimer = 0f;

//    private Vector3 aircraftStartPosition;

//    private Vector3 aircraftEndPosition;

//    private Quaternion aircraftStartRotation;

//    private Quaternion aircraftEndRotation;


//    // =========================================================
//    // START
//    // =========================================================

//    private void Start()
//    {
//        if (slider != null)
//        {
//            slider.onValueChanged.AddListener(OnSliderValueChanged);
//        }

//        SetupLine();

//        SetupAircraft();

//        // Place aircraft at Start Point.
//        if (aircraft != null && aircraftStartPoint != null)
//        {
//            aircraft.position = aircraftStartPoint.position;

//            if (followPointRotation)
//            {
//                aircraft.rotation = aircraftStartPoint.rotation;
//            }
//        }

//        // Update line using initial slider value.
//        if (slider != null)
//        {
//            UpdateLineEnd(slider.value);
//        }
//    }


//    // =========================================================
//    // UPDATE
//    // =========================================================

//    private void Update()
//    {
//        if (aircraftMoving)
//        {
//            MoveAircraft();
//        }
//    }


//    // =========================================================
//    // SLIDER VALUE CHANGED
//    // =========================================================

//    private void OnSliderValueChanged(float value)
//    {
//        if (isCorrect)
//            return;

//        UpdateLineEnd(value);

//        CheckCorrectValue(value);
//    }


//    // =========================================================
//    // CHECK CORRECT VALUE
//    // =========================================================

//    private void CheckCorrectValue(float value)
//    {
//        if (Mathf.Abs(value - correctSliderValue) <= sliderTolerance)
//        {
//            FinalizeCorrectValue();
//        }
//    }


//    // =========================================================
//    // FINALIZE CORRECT VALUE
//    // =========================================================

//    private void FinalizeCorrectValue()
//    {
//        if (isCorrect)
//            return;

//        isCorrect = true;

//        if (slider != null)
//        {
//            // Force exact preset slider value.
//            slider.SetValueWithoutNotify(correctSliderValue);

//            // Force line to exact final height.
//            UpdateLineEnd(correctSliderValue);

//            if (lockSliderWhenCorrect)
//            {
//                slider.interactable = false;
//            }
//        }

//        onCorrectValue?.Invoke();

//        if (automaticallyStartAircraft)
//        {
//            StartAircraftMovement();
//        }
//    }


//    // =========================================================
//    // SETUP LINE
//    // =========================================================

//    private void SetupLine()
//    {
//        if (lineRenderer == null)
//            return;

//        if (lineStartPoint == null || lineEndPoint == null)
//            return;

//        lineRenderer.positionCount = 2;

//        lineRenderer.SetPosition(
//            0,
//            lineStartPoint.position
//        );

//        lineRenderer.SetPosition(
//            1,
//            lineEndPoint.position
//        );
//    }


//    // =========================================================
//    // UPDATE LINE END HEIGHT USING SLIDER
//    // =========================================================

//    private void UpdateLineEnd(float sliderValue)
//    {
//        if (!controlLineEndWithSlider)
//            return;

//        if (lineRenderer == null)
//            return;

//        if (lineStartPoint == null || lineEndPoint == null)
//            return;

//        float normalizedValue = 0f;

//        if (slider != null)
//        {
//            float min = slider.minValue;
//            float max = slider.maxValue;

//            if (Mathf.Abs(max - min) > 0.001f)
//            {
//                normalizedValue = Mathf.InverseLerp(
//                    min,
//                    max,
//                    sliderValue
//                );
//            }
//        }

//        // Start Point stays completely fixed.
//        Vector3 startPosition = lineStartPoint.position;

//        // Take the original End Point position.
//        Vector3 currentEndPosition = lineEndPoint.position;

//        // ONLY increase the Y height according to slider.
//        currentEndPosition.y =
//            lineEndPoint.position.y +
//            (lineHeightIncrease * normalizedValue);

//        // Keep X and Z exactly from the original End Point.
//        currentEndPosition.x = lineEndPoint.position.x;
//        currentEndPosition.z = lineEndPoint.position.z;

//        lineRenderer.positionCount = 2;

//        lineRenderer.SetPosition(
//            0,
//            startPosition
//        );

//        lineRenderer.SetPosition(
//            1,
//            currentEndPosition
//        );
//    }


//    // =========================================================
//    // SETUP AIRCRAFT
//    // =========================================================

//    private void SetupAircraft()
//    {
//        if (aircraftStartPoint != null)
//        {
//            aircraftStartPosition =
//                aircraftStartPoint.position;

//            aircraftStartRotation =
//                aircraftStartPoint.rotation;
//        }

//        if (aircraftEndPoint != null)
//        {
//            aircraftEndPosition =
//                aircraftEndPoint.position;

//            aircraftEndRotation =
//                aircraftEndPoint.rotation;
//        }
//    }


//    // =========================================================
//    // START AIRCRAFT MOVEMENT
//    // =========================================================

//    public void StartAircraftMovement()
//    {
//        if (aircraft == null)
//        {
//            Debug.LogWarning(
//                "LineSliderAircraftMasterManager: Aircraft is not assigned."
//            );

//            return;
//        }

//        if (aircraftStartPoint == null ||
//            aircraftEndPoint == null)
//        {
//            Debug.LogWarning(
//                "LineSliderAircraftMasterManager: Aircraft Start Point or End Point is not assigned."
//            );

//            return;
//        }

//        aircraftStartPosition =
//            aircraftStartPoint.position;

//        aircraftEndPosition =
//            aircraftEndPoint.position;

//        aircraftStartRotation =
//            aircraftStartPoint.rotation;

//        aircraftEndRotation =
//            aircraftEndPoint.rotation;

//        aircraft.position =
//            aircraftStartPosition;

//        if (followPointRotation)
//        {
//            aircraft.rotation =
//                aircraftStartRotation;
//        }

//        movementTimer = 0f;

//        aircraftMoving = true;

//        onAircraftMovementStarted?.Invoke();
//    }


//    // =========================================================
//    // AIRCRAFT MOVEMENT
//    // =========================================================

//    private void MoveAircraft()
//    {
//        if (aircraft == null)
//            return;

//        if (movementDuration <= 0f)
//        {
//            FinishAircraftMovement();
//            return;
//        }

//        movementTimer += Time.deltaTime;

//        float t =
//            movementTimer / movementDuration;

//        t = Mathf.Clamp01(t);

//        float smoothT =
//            Mathf.SmoothStep(0f, 1f, t);


//        // =====================================================
//        // POSITION
//        // =====================================================

//        Vector3 currentPosition =
//            Vector3.Lerp(
//                aircraftStartPosition,
//                aircraftEndPosition,
//                smoothT
//            );


//        // =====================================================
//        // AIRCRAFT END HEIGHT
//        // =====================================================

//        if (matchEndPointHeightY)
//        {
//            currentPosition.y =
//                Mathf.Lerp(
//                    aircraftStartPosition.y,
//                    aircraftEndPosition.y,
//                    smoothT
//                );
//        }


//        aircraft.position =
//            currentPosition;


//        // =====================================================
//        // ROTATION
//        // =====================================================

//        if (followPointRotation)
//        {
//            if (smoothRotation)
//            {
//                aircraft.rotation =
//                    Quaternion.Slerp(
//                        aircraftStartRotation,
//                        aircraftEndRotation,
//                        smoothT
//                    );
//            }
//            else
//            {
//                aircraft.rotation =
//                    Quaternion.Lerp(
//                        aircraftStartRotation,
//                        aircraftEndRotation,
//                        smoothT
//                    );
//            }
//        }


//        // =====================================================
//        // FINISH
//        // =====================================================

//        if (t >= 1f)
//        {
//            FinishAircraftMovement();
//        }
//    }


//    // =========================================================
//    // FINISH AIRCRAFT MOVEMENT
//    // =========================================================

//    private void FinishAircraftMovement()
//    {
//        aircraftMoving = false;

//        if (aircraft != null &&
//            aircraftEndPoint != null)
//        {
//            Vector3 finalPosition =
//                aircraftEndPoint.position;

//            if (matchEndPointHeightY)
//            {
//                finalPosition.y =
//                    aircraftEndPoint.position.y;
//            }

//            aircraft.position =
//                finalPosition;

//            if (followPointRotation)
//            {
//                aircraft.rotation =
//                    aircraftEndPoint.rotation;
//            }
//        }

//        onAircraftMovementCompleted?.Invoke();
//    }


//    // =========================================================
//    // RESET
//    // =========================================================

//    public void ResetEverything()
//    {
//        isCorrect = false;

//        aircraftMoving = false;

//        movementTimer = 0f;

//        if (slider != null)
//        {
//            slider.interactable = true;

//            slider.SetValueWithoutNotify(
//                slider.minValue
//            );

//            UpdateLineEnd(
//                slider.minValue
//            );
//        }

//        if (aircraft != null &&
//            aircraftStartPoint != null)
//        {
//            aircraft.position =
//                aircraftStartPoint.position;

//            if (followPointRotation)
//            {
//                aircraft.rotation =
//                    aircraftStartPoint.rotation;
//            }
//        }
//    }


//    // =========================================================
//    // PUBLIC GETTERS
//    // =========================================================

//    public bool IsCorrect()
//    {
//        return isCorrect;
//    }

//    public bool IsAircraftMoving()
//    {
//        return aircraftMoving;
//    }


//    // =========================================================
//    // MANUAL AIRCRAFT START
//    // =========================================================

//    public void ManuallyStartAircraft()
//    {
//        if (isCorrect)
//        {
//            StartAircraftMovement();
//        }
//    }
//}

 
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Collections;

public class LineSliderAircraftMasterManager : MonoBehaviour
{
    // =========================================================
    // LINE RENDERER
    // =========================================================

    [Header("LINE RENDERER")]
    [SerializeField] private LineRenderer lineRenderer;

    [Header("LINE POINTS")]
    [SerializeField] private Transform lineStartPoint;
    [SerializeField] private Transform lineEndPoint;


    // =========================================================
    // SLIDER
    // =========================================================

    [Header("SLIDER")]
    [SerializeField] private Slider slider;

    [Tooltip("The slider value that the user must reach.")]
    [SerializeField] private float correctSliderValue = 50f;

    [Tooltip("Allowed difference from the correct slider value.")]
    [SerializeField] private float sliderTolerance = 0.5f;


    // =========================================================
    // LINE HEIGHT
    // =========================================================

    [Header("LINE HEIGHT")]
    [Tooltip("Maximum additional height added to the Line End Point when slider reaches its maximum.")]
    [SerializeField] private float lineHeightIncrease = 10f;


    // =========================================================
    // LINE END CONTROL
    // =========================================================

    [Header("LINE END CONTROL")]
    [SerializeField] private bool controlLineEndWithSlider = true;


    // =========================================================
    // AIRCRAFT
    // =========================================================

    [Header("AIRCRAFT")]
    [SerializeField] private Transform aircraft;

    [Tooltip("Aircraft movement start point.")]
    [SerializeField] private Transform aircraftStartPoint;

    [Tooltip("Aircraft movement end point.")]
    [SerializeField] private Transform aircraftEndPoint;


    // =========================================================
    // AIRCRAFT HEIGHT
    // =========================================================

    [Header("AIRCRAFT HEIGHT")]
    [Tooltip("When enabled, the aircraft gradually adjusts its Y height to exactly match the End Point Y.")]
    [SerializeField] private bool matchEndPointHeightY = true;


    // =========================================================
    // AIRCRAFT MOVEMENT
    // =========================================================

    [Header("AIRCRAFT MOVEMENT")]
    [SerializeField] private float movementDuration = 5f;

    [Tooltip("If enabled, aircraft follows the rotation of the start and end points.")]
    [SerializeField] private bool followPointRotation = true;

    [Tooltip("Smoothly interpolates aircraft rotation between Start and End Point.")]
    [SerializeField] private bool smoothRotation = true;


    // =========================================================
    // AIRCRAFT AUDIO
    // =========================================================

    [Header("AIRCRAFT AUDIO")]
    [SerializeField] private AudioSource aircraftAudioSource;

    [SerializeField] private AudioClip aircraftMovementAudio;

    [SerializeField] private float audioFadeOutDuration = 1.5f;


    // =========================================================
    // COMPLETION
    // =========================================================

    [Header("COMPLETION")]
    [SerializeField] private bool lockSliderWhenCorrect = true;

    [SerializeField] private bool automaticallyStartAircraft = true;


    // =========================================================
    // EVENTS
    // =========================================================

    [Header("EVENTS")]
    [SerializeField] private UnityEvent onCorrectValue;

    [SerializeField] private UnityEvent onAircraftMovementStarted;

    [SerializeField] private UnityEvent onAircraftMovementCompleted;


    // =========================================================
    // INTERNAL VARIABLES
    // =========================================================

    private bool isCorrect = false;

    private bool aircraftMoving = false;

    private float movementTimer = 0f;

    private Vector3 aircraftStartPosition;

    private Vector3 aircraftEndPosition;

    private Quaternion aircraftStartRotation;

    private Quaternion aircraftEndRotation;

    private Coroutine audioFadeCoroutine;


    // =========================================================
    // START
    // =========================================================

    private void Start()
    {
        if (slider != null)
        {
            slider.onValueChanged.AddListener(OnSliderValueChanged);
        }

        SetupLine();

        SetupAircraft();

        // Place aircraft at Start Point.
        if (aircraft != null && aircraftStartPoint != null)
        {
            aircraft.position = aircraftStartPoint.position;

            if (followPointRotation)
            {
                aircraft.rotation = aircraftStartPoint.rotation;
            }
        }

        // Update line using initial slider value.
        if (slider != null)
        {
            UpdateLineEnd(slider.value);
        }
    }


    // =========================================================
    // UPDATE
    // =========================================================

    private void Update()
    {
        if (aircraftMoving)
        {
            MoveAircraft();
        }
    }


    // =========================================================
    // SLIDER VALUE CHANGED
    // =========================================================

    private void OnSliderValueChanged(float value)
    {
        if (isCorrect)
            return;

        UpdateLineEnd(value);

        CheckCorrectValue(value);
    }


    // =========================================================
    // CHECK CORRECT VALUE
    // =========================================================

    private void CheckCorrectValue(float value)
    {
        if (Mathf.Abs(value - correctSliderValue) <= sliderTolerance)
        {
            FinalizeCorrectValue();
        }
    }


    // =========================================================
    // FINALIZE CORRECT VALUE
    // =========================================================

    private void FinalizeCorrectValue()
    {
        if (isCorrect)
            return;

        isCorrect = true;

        if (slider != null)
        {
            // Force exact preset slider value.
            slider.SetValueWithoutNotify(correctSliderValue);

            // Force line to exact final height.
            UpdateLineEnd(correctSliderValue);

            if (lockSliderWhenCorrect)
            {
                slider.interactable = false;
            }
        }

        onCorrectValue?.Invoke();

        if (automaticallyStartAircraft)
        {
            StartAircraftMovement();
        }
    }


    // =========================================================
    // SETUP LINE
    // =========================================================

    private void SetupLine()
    {
        if (lineRenderer == null)
            return;

        if (lineStartPoint == null || lineEndPoint == null)
            return;

        lineRenderer.positionCount = 2;

        lineRenderer.SetPosition(
            0,
            lineStartPoint.position
        );

        lineRenderer.SetPosition(
            1,
            lineEndPoint.position
        );
    }


    // =========================================================
    // UPDATE LINE END HEIGHT USING SLIDER
    // =========================================================

    private void UpdateLineEnd(float sliderValue)
    {
        if (!controlLineEndWithSlider)
            return;

        if (lineRenderer == null)
            return;

        if (lineStartPoint == null || lineEndPoint == null)
            return;

        float normalizedValue = 0f;

        if (slider != null)
        {
            float min = slider.minValue;
            float max = slider.maxValue;

            if (Mathf.Abs(max - min) > 0.001f)
            {
                normalizedValue = Mathf.InverseLerp(
                    min,
                    max,
                    sliderValue
                );
            }
        }

        // Start Point stays completely fixed.
        Vector3 startPosition = lineStartPoint.position;

        // Take the original End Point position.
        Vector3 currentEndPosition = lineEndPoint.position;

        // ONLY increase the Y height according to slider.
        currentEndPosition.y =
            lineEndPoint.position.y +
            (lineHeightIncrease * normalizedValue);

        // Keep X and Z exactly from the original End Point.
        currentEndPosition.x = lineEndPoint.position.x;
        currentEndPosition.z = lineEndPoint.position.z;

        lineRenderer.positionCount = 2;

        lineRenderer.SetPosition(
            0,
            startPosition
        );

        lineRenderer.SetPosition(
            1,
            currentEndPosition
        );
    }


    // =========================================================
    // SETUP AIRCRAFT
    // =========================================================

    private void SetupAircraft()
    {
        if (aircraftStartPoint != null)
        {
            aircraftStartPosition =
                aircraftStartPoint.position;

            aircraftStartRotation =
                aircraftStartPoint.rotation;
        }

        if (aircraftEndPoint != null)
        {
            aircraftEndPosition =
                aircraftEndPoint.position;

            aircraftEndRotation =
                aircraftEndPoint.rotation;
        }
    }


    // =========================================================
    // START AIRCRAFT MOVEMENT
    // =========================================================

    public void StartAircraftMovement()
    {
        if (aircraft == null)
        {
            Debug.LogWarning(
                "LineSliderAircraftMasterManager: Aircraft is not assigned."
            );

            return;
        }

        if (aircraftStartPoint == null ||
            aircraftEndPoint == null)
        {
            Debug.LogWarning(
                "LineSliderAircraftMasterManager: Aircraft Start Point or End Point is not assigned."
            );

            return;
        }

        aircraftStartPosition =
            aircraftStartPoint.position;

        aircraftEndPosition =
            aircraftEndPoint.position;

        aircraftStartRotation =
            aircraftStartPoint.rotation;

        aircraftEndRotation =
            aircraftEndPoint.rotation;

        aircraft.position =
            aircraftStartPosition;

        if (followPointRotation)
        {
            aircraft.rotation =
                aircraftStartRotation;
        }

        movementTimer = 0f;

        aircraftMoving = true;

        // START AUDIO WHEN AIRCRAFT STARTS MOVING
        PlayAircraftAudio();

        onAircraftMovementStarted?.Invoke();
    }


    // =========================================================
    // AIRCRAFT MOVEMENT
    // =========================================================

    private void MoveAircraft()
    {
        if (aircraft == null)
            return;

        if (movementDuration <= 0f)
        {
            FinishAircraftMovement();
            return;
        }

        movementTimer += Time.deltaTime;

        float t =
            movementTimer / movementDuration;

        t = Mathf.Clamp01(t);

        float smoothT =
            Mathf.SmoothStep(0f, 1f, t);


        // =====================================================
        // POSITION
        // =====================================================

        Vector3 currentPosition =
            Vector3.Lerp(
                aircraftStartPosition,
                aircraftEndPosition,
                smoothT
            );


        // =====================================================
        // AIRCRAFT END HEIGHT
        // =====================================================

        if (matchEndPointHeightY)
        {
            currentPosition.y =
                Mathf.Lerp(
                    aircraftStartPosition.y,
                    aircraftEndPosition.y,
                    smoothT
                );
        }


        aircraft.position =
            currentPosition;


        // =====================================================
        // ROTATION
        // =====================================================

        if (followPointRotation)
        {
            if (smoothRotation)
            {
                aircraft.rotation =
                    Quaternion.Slerp(
                        aircraftStartRotation,
                        aircraftEndRotation,
                        smoothT
                    );
            }
            else
            {
                aircraft.rotation =
                    Quaternion.Lerp(
                        aircraftStartRotation,
                        aircraftEndRotation,
                        smoothT
                    );
            }
        }


        // =====================================================
        // FINISH
        // =====================================================

        if (t >= 1f)
        {
            FinishAircraftMovement();
        }
    }


    // =========================================================
    // FINISH AIRCRAFT MOVEMENT
    // =========================================================

    private void FinishAircraftMovement()
    {
        aircraftMoving = false;

        if (aircraft != null &&
            aircraftEndPoint != null)
        {
            Vector3 finalPosition =
                aircraftEndPoint.position;

            if (matchEndPointHeightY)
            {
                finalPosition.y =
                    aircraftEndPoint.position.y;
            }

            aircraft.position =
                finalPosition;

            if (followPointRotation)
            {
                aircraft.rotation =
                    aircraftEndPoint.rotation;
            }
        }

        // SMOOTHLY FADE AUDIO AT THE END
        FadeOutAircraftAudio();

        onAircraftMovementCompleted?.Invoke();
    }


    // =========================================================
    // AIRCRAFT AUDIO
    // =========================================================

    private void PlayAircraftAudio()
    {
        if (aircraftAudioSource == null ||
            aircraftMovementAudio == null)
            return;

        // Stop any previous fade.
        if (audioFadeCoroutine != null)
        {
            StopCoroutine(audioFadeCoroutine);
            audioFadeCoroutine = null;
        }

        aircraftAudioSource.clip =
            aircraftMovementAudio;

        aircraftAudioSource.loop = true;

        // Make sure the volume is restored.
        aircraftAudioSource.volume = 1f;

        if (!aircraftAudioSource.isPlaying)
        {
            aircraftAudioSource.Play();
        }
    }


    private void FadeOutAircraftAudio()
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
            StartCoroutine(FadeOutAudioCoroutine());
    }


    private IEnumerator FadeOutAudioCoroutine()
    {
        float startVolume =
            aircraftAudioSource.volume;

        float elapsed = 0f;

        while (elapsed < audioFadeOutDuration)
        {
            elapsed += Time.deltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / audioFadeOutDuration
                );

            aircraftAudioSource.volume =
                Mathf.Lerp(
                    startVolume,
                    0f,
                    t
                );

            yield return null;
        }

        aircraftAudioSource.volume = 0f;

        aircraftAudioSource.Stop();

        // Restore volume for the next aircraft movement.
        aircraftAudioSource.volume = 1f;

        audioFadeCoroutine = null;
    }


    // =========================================================
    // RESET
    // =========================================================

    public void ResetEverything()
    {
        isCorrect = false;

        aircraftMoving = false;

        movementTimer = 0f;

        if (slider != null)
        {
            slider.interactable = true;

            slider.SetValueWithoutNotify(
                slider.minValue
            );

            UpdateLineEnd(
                slider.minValue
            );
        }

        if (aircraft != null &&
            aircraftStartPoint != null)
        {
            aircraft.position =
                aircraftStartPoint.position;

            if (followPointRotation)
            {
                aircraft.rotation =
                    aircraftStartPoint.rotation;
            }
        }
    }


    // =========================================================
    // PUBLIC GETTERS
    // =========================================================

    public bool IsCorrect()
    {
        return isCorrect;
    }

    public bool IsAircraftMoving()
    {
        return aircraftMoving;
    }


    // =========================================================
    // MANUAL AIRCRAFT START
    // =========================================================

    public void ManuallyStartAircraft()
    {
        if (isCorrect)
        {
            StartAircraftMovement();
        }
    }
}
 