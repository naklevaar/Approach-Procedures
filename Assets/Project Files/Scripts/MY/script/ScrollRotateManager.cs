
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public class ScrollRotateManager : MonoBehaviour
{
    [Header("REFERENCES")]
    public Slider slider;

    [Tooltip("GameObject that should rotate")]
    public GameObject objectToRotate;

    [Tooltip("Text that displays the increasing value")]
    public TMP_Text valueText;

    [Header("TEXT SETTINGS")]
    [Tooltip("Enable this checkbox to make the text increase with the slider")]
    public bool enableTextIncrease = false;

    [Tooltip("Starting text value")]
    public int textStartValue = 0;

    [Tooltip("Text increase step")]
    public int textStep = 2;

    [Header("STOP VALUE")]
    [Tooltip("Slider will stop when it reaches this value")]
    public float stopValue = 50f;

    [Header("ROTATION")]
    public RotationAxis rotationAxis = RotationAxis.Y;

    [Tooltip("Rotation angle at slider minimum")]
    public float startAngle = 0f;

    [Tooltip("Rotation angle at stop value")]
    public float stopAngle = 180f;

    [Header("OPTIONS")]
    public bool reverseRotation = false;

    [Header("STOP VALUE EVENT")]
    [Tooltip("Called once when the slider reaches the Stop Value")]
    public UnityEvent OnStopValueReached;

    private Quaternion originalRotation;
    private bool initialized = false;
    private bool stopEventTriggered = false;

    public enum RotationAxis
    {
        X,
        Y,
        Z
    }

    private void Start()
    {
        // Check Slider
        if (slider == null)
        {
            Debug.LogError(
                "ScrollRotateManager: Please assign the Slider."
            );

            enabled = false;
            return;
        }

        // Check Object
        if (objectToRotate == null)
        {
            Debug.LogError(
                "ScrollRotateManager: Please assign Object To Rotate."
            );

            enabled = false;
            return;
        }

        // Get actual Slider values
        float sliderMin = slider.minValue;
        float sliderMax = slider.maxValue;

        // Keep Stop Value inside Slider range
        stopValue = Mathf.Clamp(
            stopValue,
            sliderMin,
            sliderMax
        );

        // Save original rotation
        originalRotation =
            objectToRotate.transform.localRotation;

        // Set initial text
        UpdateText();

        initialized = true;

        ApplyRotation();
    }

    private void Update()
    {
        if (!initialized)
            return;

        if (slider == null)
            return;

        if (objectToRotate == null)
            return;

        // Get actual Slider value
        float currentValue = slider.value;

        // Stop slider at Stop Value
        if (currentValue >= stopValue)
        {
            slider.SetValueWithoutNotify(stopValue);

            // Trigger event only once
            if (!stopEventTriggered)
            {
                stopEventTriggered = true;

                OnStopValueReached?.Invoke();
            }
        }

        // Update text
        if (enableTextIncrease)
        {
            UpdateText();
        }

        // Rotate object
        ApplyRotation();
    }

    private void UpdateText()
    {
        // Checkbox OFF
        if (!enableTextIncrease)
            return;

        // Text reference missing
        if (valueText == null)
            return;

        if (slider == null)
            return;

        // Get slider value
        float currentValue = slider.value;

        // Never go above Stop Value
        currentValue = Mathf.Clamp(
            currentValue,
            slider.minValue,
            stopValue
        );

        // Calculate how many steps have passed
        float stepProgress;

        if (Mathf.Approximately(
            slider.minValue,
            stopValue))
        {
            stepProgress = 1f;
        }
        else
        {
            stepProgress = Mathf.InverseLerp(
                slider.minValue,
                stopValue,
                currentValue
            );
        }

        // Calculate number of steps
        int numberOfSteps = Mathf.RoundToInt(
            (currentValue - slider.minValue)
        );

        // Calculate text value
        int currentTextValue =
            textStartValue +
            (numberOfSteps * textStep);

        // Set Text
        valueText.text =
            currentTextValue.ToString();
    }

    private void ApplyRotation()
    {
        if (slider == null || objectToRotate == null)
            return;

        // Get Slider value
        float currentValue = slider.value;

        // Clamp to Stop Value
        currentValue = Mathf.Clamp(
            currentValue,
            slider.minValue,
            stopValue
        );

        // Calculate progress
        float progress;

        if (Mathf.Approximately(
            slider.minValue,
            stopValue))
        {
            progress = 1f;
        }
        else
        {
            progress = Mathf.InverseLerp(
                slider.minValue,
                stopValue,
                currentValue
            );
        }

        // Calculate angle
        float angle;

        if (reverseRotation)
        {
            angle = Mathf.Lerp(
                stopAngle,
                startAngle,
                progress
            );
        }
        else
        {
            angle = Mathf.Lerp(
                startAngle,
                stopAngle,
                progress
            );
        }

        Vector3 rotation = Vector3.zero;

        switch (rotationAxis)
        {
            case RotationAxis.X:

                rotation.x = angle;

                break;

            case RotationAxis.Y:

                rotation.y = angle;

                break;

            case RotationAxis.Z:

                rotation.z = angle;

                break;
        }

        // Apply rotation
        objectToRotate.transform.localRotation =
            originalRotation *
            Quaternion.Euler(rotation);
    }

    // Check whether Stop Value was reached
    public bool HasReachedStopValue()
    {
        if (slider == null)
            return false;

        return slider.value >= stopValue;
    }

    // Reset everything
    public void ResetSlider()
    {
        if (slider != null)
        {
            slider.SetValueWithoutNotify(
                slider.minValue
            );
        }

        if (objectToRotate != null)
        {
            objectToRotate.transform.localRotation =
                originalRotation;
        }

        // Reset event
        stopEventTriggered = false;

        // Reset text
        if (valueText != null && enableTextIncrease)
        {
            valueText.text =
                textStartValue.ToString();
        }
    }

    // Manually trigger event
    public void TriggerStopEvent()
    {
        OnStopValueReached?.Invoke();
    }
}

