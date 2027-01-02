using UnityEngine;
using UnityEngine.UI;

public class AircraftThrottleController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject aircraft;
    [SerializeField] private Slider throttleSlider;

    [Header("Movement Points")]
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform endPoint;

    [Header("Throttle Settings")]
    [SerializeField] private float maxSpeed = 5f;
    [SerializeField] private float acceleration = 3f;

    private Transform aircraftTransform;

    private float targetSpeed;
    private float currentSpeed;

    private void Awake()
    {
        SetupAircraft();
    }

    private void OnEnable()
    {
        SetupAircraft();

        if (aircraftTransform == null)
            return;

        // Always start the aircraft at the Start Point.
        if (startPoint != null)
        {
            aircraftTransform.position = startPoint.position;
        }

        // Keep the aircraft's existing rotation and scale.
        if (throttleSlider != null)
        {
            throttleSlider.onValueChanged.AddListener(OnThrottleChanged);

            // Read the current slider value.
            OnThrottleChanged(throttleSlider.value);
        }
        else
        {
            targetSpeed = 0f;
        }

        // Start from zero speed.
        currentSpeed = 0f;
    }

    private void OnDisable()
    {
        if (throttleSlider != null)
        {
            throttleSlider.onValueChanged.RemoveListener(OnThrottleChanged);
        }
    }

    private void SetupAircraft()
    {
        if (aircraft == null)
            return;

        aircraftTransform = aircraft.transform;
    }

    private void Update()
    {
        if (aircraftTransform == null)
            return;

        if (startPoint == null || endPoint == null)
            return;

        // Smoothly accelerate or decelerate according to throttle.
        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            acceleration * Time.deltaTime
        );

        if (currentSpeed <= 0f)
            return;

        // Direction is ALWAYS Start Point -> End Point.
        Vector3 direction =
            (endPoint.position - startPoint.position).normalized;

        // Calculate movement for this frame.
        Vector3 movement =
            direction * currentSpeed * Time.deltaTime;

        // Check the remaining distance to the End Point.
        float remainingDistance =
            Vector3.Distance(
                aircraftTransform.position,
                endPoint.position
            );

        // If the aircraft would pass the End Point,
        // place it exactly at the End Point.
        if (movement.magnitude >= remainingDistance)
        {
            aircraftTransform.position = endPoint.position;

            currentSpeed = 0f;
            targetSpeed = 0f;

            return;
        }

        // Move the aircraft forward.
        aircraftTransform.position += movement;
    }

    private void OnThrottleChanged(float value)
    {
        value = Mathf.Clamp01(value);

        // Slider acts ONLY as throttle.
        // It controls speed, NOT position.
        targetSpeed = value * maxSpeed;
    }
}