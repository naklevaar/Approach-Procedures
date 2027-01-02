using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class ReverseSequenceController : MonoBehaviour
{
    [Header("Animation Settings")]
    [Tooltip("The Animator component on the object (e.g., Filler_Flight Final).")]
    [SerializeField] private Animator animator;
    [Tooltip("Exact name of the animation state/clip to monitor.")]
    [SerializeField] private string stateName = "Flight_Leading_Anim";
    [Tooltip("Playback speed during reverse (positive number, e.g. 1.0 = normal, 2.0 = 2x speed).")]
    [SerializeField] private float reverseSpeed = 1f;

    [Header("Camera Settings")]
    [Tooltip("The child camera attached under the aircraft.")]
    [SerializeField] private Transform childCamera;
    [Tooltip("The waypoint to move the camera to (e.g., 1st Slide 2nd Point).")]
    [SerializeField] private Transform targetCameraPoint;
    [Tooltip("Duration in seconds for the camera to move to the target point.")]
    [SerializeField] private float cameraMoveDuration = 2f;
    [SerializeField] private AnimationCurve cameraEase = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Post Processing (URP Volume)")]
    [Tooltip("The Global Volume containing Color Adjustments.")]
    [SerializeField] private Volume postProcessVolume;

    [Header("Events")]
    public UnityEvent onCameraMoveStart;
    public UnityEvent onCameraMoveEnd;
    public UnityEvent onSequenceComplete;

    private ColorAdjustments colorAdjustments;
    private Coroutine sequenceRoutine;
    public bool IsComplete { get; private set; }

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        BindColorAdjustments();
    }

    private void BindColorAdjustments()
    {
        if (postProcessVolume == null) return;

        // Ensure the Volume GameObject and Component are enabled
        postProcessVolume.gameObject.SetActive(true);
        postProcessVolume.enabled = true;

        // Target sharedProfile to bypass instance isolation issues in Play Mode
        VolumeProfile profile = postProcessVolume.sharedProfile;

        if (profile != null)
        {
            if (!profile.TryGet(out colorAdjustments))
            {
                // Fallback to runtime profile if sharedProfile doesn't have it
                if (postProcessVolume.profile != null)
                {
                    postProcessVolume.profile.TryGet(out colorAdjustments);
                }
            }
        }
    }

    private void Start()
    {
        sequenceRoutine = StartCoroutine(SequenceLifecycle());
    }

    private IEnumerator SequenceLifecycle()
    {
        // 1. Wait until animator enters the specified animation state
        while (!animator.GetCurrentAnimatorStateInfo(0).IsName(stateName))
        {
            yield return null;
        }

        // 2. Wait until the forward animation finishes completely
        while (animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1.0f)
        {
            yield return null;
        }

        // Re-verify ColorAdjustments right before the reverse sequence starts
        if (colorAdjustments == null)
        {
            BindColorAdjustments();
        }

        // 3. Calculate reverse duration based on clip length and chosen speed
        AnimatorClipInfo[] clipInfo = animator.GetCurrentAnimatorClipInfo(0);
        float clipLength = clipInfo.Length > 0 ? clipInfo[0].clip.length : 1f;
        float actualReverseDuration = clipLength / Mathf.Max(0.01f, reverseSpeed);

        // 4. STEP 1: PLAY REVERSE ANIMATION & ANIMATE SATURATION (-100 -> 0)
        yield return StartCoroutine(ReverseAnimationAndSaturation(actualReverseDuration));

        // 5. STEP 2: DETACH CAMERA ONLY AFTER REVERSE COMPLETES
        if (childCamera != null)
        {
            childCamera.SetParent(null);
        }

        // 6. STEP 3: MOVE CAMERA TO TARGET POINT ONLY AFTER REVERSE COMPLETES
        yield return StartCoroutine(AnimateCameraTransition());

     

        IsComplete = true;
        onSequenceComplete?.Invoke();
    }

    private IEnumerator ReverseAnimationAndSaturation(float duration)
    {
        animator.speed = 0f;

        // Force enable override and explicitly set to -100 at the very start
        SetSaturation(-100f);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);

            // Scrub reverse: 1.0 down to 0.0
            float reverseNormalizedTime = 1f - progress;
            animator.Play(stateName, 0, reverseNormalizedTime);
            animator.Update(0f);

            // Interpolate saturation from -100 back to 0
            float currentSat = Mathf.Lerp(-100f, 0f, progress);
            SetSaturation(currentSat);

            yield return null;
        }

        // Finalize state
        animator.Play(stateName, 0, 0f);
        animator.Update(0f);
        SetSaturation(0f);
    }

    private void SetSaturation(float val)
    {
        if (colorAdjustments == null)
        {
            BindColorAdjustments();
        }

        if (colorAdjustments != null)
        {
            colorAdjustments.saturation.overrideState = true;
            colorAdjustments.saturation.value = val;
        }
    }

    private IEnumerator AnimateCameraTransition()
    {
        if (childCamera == null || targetCameraPoint == null)
            yield break;

        onCameraMoveStart?.Invoke();

        Vector3 startPos = childCamera.position;
        Quaternion startRot = childCamera.rotation;

        Vector3 endPos = targetCameraPoint.position;
        Quaternion endRot = targetCameraPoint.rotation;

        float elapsed = 0f;

        while (elapsed < cameraMoveDuration)
        {
            elapsed += Time.deltaTime;
            float t = cameraEase.Evaluate(Mathf.Clamp01(elapsed / cameraMoveDuration));

            childCamera.position = Vector3.Lerp(startPos, endPos, t);
            childCamera.rotation = Quaternion.Slerp(startRot, endRot, t);

            yield return null;
        }

        childCamera.position = endPos;
        childCamera.rotation = endRot;

        onCameraMoveEnd?.Invoke();
    }

    private void OnDisable()
    {
        if (sequenceRoutine != null)
        {
            StopCoroutine(sequenceRoutine);
            sequenceRoutine = null;
        }

        // Reset saturation to 0 when disabled or exiting Play Mode
        if (colorAdjustments != null)
        {
            colorAdjustments.saturation.value = 0f;
        }
    }
}