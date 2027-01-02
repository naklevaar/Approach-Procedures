using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using DG.Tweening;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class Slide01ApproachController : MonoBehaviour
{
    [Header("Approach Buttons")]
    [Tooltip("Button for Precision Approach (auto-found if unassigned).")]
    [SerializeField] private Button precisionButton;

    [Tooltip("Button for Approach with Vertical Guidance / APV (auto-found if unassigned).")]
    [SerializeField] private Button apvButton;

    [Tooltip("Button for Non-Precision Approach (auto-found if unassigned).")]
    [SerializeField] private Button nonPrecisionButton;

    [Tooltip("Parent button panel containing the buttons (e.g. Button_Panel).")]
    [SerializeField] private GameObject buttonPanel;

    [Header("Audio Source & Voice-Overs")]
    [SerializeField] private AudioSource voiceOverAudioSource;
    [SerializeField] private AudioClip buttonsRevealClip;        // Slide_01_buttons_enables.mp3
    [SerializeField] private AudioClip precisionApproachClip;    // Precision_approach.mp3
    [SerializeField] private AudioClip precisionExamplesClip;    // Precision_approach_examples.mp3
    [SerializeField] private AudioClip apvClip;                  // APV.mp3
    [SerializeField] private AudioClip apvExamplesClip;          // APV_examples.mp3
    [SerializeField] private AudioClip nonPrecisionClip;         // Non_precision_approach.mp3
    [SerializeField] private AudioClip nonPrecisionExamplesClip; // Non_precision_approach_examples.mp3

    [Header("3D Scene Objects")]
    [Tooltip("GameObject 'Minimum Decision Altitudes' in the scene (auto-found if unassigned).")]
    [SerializeField] private GameObject minimumDecisionAltitudes;

    [Header("Red Glow / Highlight Settings (Non-Precision)")]
    [Tooltip("Color to pulse/glow when Minimum Decision Altitudes disappears.")]
    [SerializeField] private Color redGlowColor = new Color(1f, 0.15f, 0.15f, 1f);
    [Tooltip("Duration in seconds for the red glow effect before disappearing.")]
    [SerializeField] private float redGlowDuration = 1.0f;

    [Header("Camera Settings")]
    [Tooltip("The camera to move (defaults to Camera.main).")]
    [SerializeField] private Camera targetCamera;
    [Tooltip("Camera move duration for transitions.")]
    [SerializeField] private float defaultCamMoveDuration = 1.2f;
    [SerializeField] private Ease cameraEase = Ease.InOutCubic;

    [Header("Precision Camera Views")]
    [Tooltip("Target transform for 1st move (at 2.3s in Precision VO, e.g. top view).")]
    [SerializeField] private Transform precisionCamView1;
    [Tooltip("Target transform for 2nd move (at 3.2s in Precision VO, e.g. side view).")]
    [SerializeField] private Transform precisionCamView2;
    [SerializeField] private float precisionMoveTime1 = 2.3f;
    [SerializeField] private float precisionMoveTime2 = 3.2f;

    [Header("APV Camera Views")]
    [Tooltip("Target transform for 1st move (at 4.2s in APV VO).")]
    [SerializeField] private Transform apvCamView1;
    [Tooltip("Target transform for 2nd move (at 5.2s in APV VO).")]
    [SerializeField] private Transform apvCamView2;
    [SerializeField] private float apvMoveTime1 = 4.2f;
    [SerializeField] private float apvMoveTime2 = 5.2f;

    [Header("Precision UI Images")]
    [Tooltip("Main UI Image enabled during Precision Approach.")]
    [SerializeField] private GameObject precisionMainImage;
    [Tooltip("4 UI images enabled one-by-one during Precision_approach_examples VO.")]
    [SerializeField] private List<GameObject> precisionExampleImages = new List<GameObject>();

    [Header("APV UI Images")]
    [Tooltip("Main UI Image enabled during APV.")]
    [SerializeField] private GameObject apvMainImage;
    [Tooltip("2 UI images enabled one-by-one during APV_examples VO.")]
    [SerializeField] private List<GameObject> apvExampleImages = new List<GameObject>();

    [Header("Non-Precision UI Images")]
    [Tooltip("Main UI Image enabled during Non-Precision.")]
    [SerializeField] private GameObject nonPrecisionMainImage;
    [Tooltip("4 UI images enabled one-by-one during Non_precision_approach_examples VO.")]
    [SerializeField] private List<GameObject> nonPrecisionExampleImages = new List<GameObject>();

    [Header("Drag and Drop Phase (Staged for Phase 2)")]
    [Tooltip("Panel containing the Drag and Drop activity for all approach examples.")]
    [SerializeField] private GameObject dragAndDropPanel;
    [Tooltip("If true, activates the Drag and Drop panel automatically when all 3 approaches have been explored.")]
    [SerializeField] private bool autoEnableDragAndDropOnComplete = true;

    public enum ButtonInteractionMode
    {
        InstantSkipAndSwitch, // Clicking any button cuts previous VO/anim and starts new from beginning
        GreyOutWhilePlaying    // Grey out other buttons until current VO/anim finishes
    }

    [Header("Button Interaction Mode")]
    [Tooltip("Choose whether clicking another button immediately skips to it, or buttons are greyed out until audio finishes.")]
    [SerializeField] private ButtonInteractionMode interactionMode = ButtonInteractionMode.InstantSkipAndSwitch;

    [Tooltip("Legacy property kept for compatibility. Refers to (interactionMode == InstantSkipAndSwitch).")]
    [SerializeField] private bool allowInterrupting = true;

    [Header("Slide 01 Entrance & Aircraft Transition")]
    [Tooltip("ReverseSequenceController in the scene. If assigned, waits for it to complete before entering Slide 01.")]
    [SerializeField] private ReverseSequenceController reverseSequenceController;

    [Tooltip("The reverse flight aircraft (e.g. Filler_Flight Final) that gets disabled when Slide 01 starts.")]
    [SerializeField] private GameObject fillerFlightFinal;

    [Tooltip("The static/approach aircraft (Low Poly Filler Flight (5)) that gets enabled when Slide 01 starts.")]
    [SerializeField] private GameObject lowPolyFillerFlight5;

    [Header("Buttons Reveal Camera Move")]
    [Tooltip("Target Transform the camera moves to after the reverse animation ends / when buttons enable.")]
    [SerializeField] private Transform buttonsEnableCameraPoint;
    [SerializeField] private float buttonsEnableCamDuration = 1.8f;
    [SerializeField] private Ease buttonsEnableCamEase = Ease.InOutCubic;

    [Tooltip("Legacy fallback for start camera point if buttonsEnableCameraPoint is unassigned.")]
    [SerializeField] private Transform slide01StartCameraPoint;

    [Header("Precision Approach Landing Settings")]
    [Tooltip("Optional Animator on Low Poly Filler Flight (5). If assigned, triggers keyframed landing animation.")]
    [SerializeField] private Animator planeLandingAnimator;
    [Tooltip("Trigger or State name to play on planeLandingAnimator.")]
    [SerializeField] private string planeLandingTriggerName = "Land";

    [Tooltip("Optional start point at the top of the glide slope. If unassigned, defaults to aircraft start position.")]
    [SerializeField] private Transform landingGlideStartPoint;

    [Tooltip("Target Transform for Low Poly Filler Flight (5) touchdown (runway threshold / bottom edge of MDA).")]
    [SerializeField] private Transform landingTargetPoint;

    [Tooltip("Optional rollout Transform on the runway.")]
    [SerializeField] private Transform rolloutTargetPoint;

    [Tooltip("Duration in seconds for the aircraft to glide down along the MDA mesh edge.")]
    [SerializeField] private float landingDuration = 3.5f;

    [Tooltip("Duration in seconds for the runway rollout after touchdown.")]
    [SerializeField] private float rolloutDuration = 2.0f;

    [SerializeField] private Ease landingEase = Ease.InOutQuad;
    [SerializeField] private Ease rolloutEase = Ease.OutQuad;

    [Header("Landing Pitch Angles (Code Glide)")]
    [Tooltip("Extra nose-down pitch angle while descending the slope.")]
    [SerializeField] private float descentPitchAngle = -3f;
    [Tooltip("Extra nose-up pitch flare angle at touchdown.")]
    [SerializeField] private float flarePitchAngle = 3.5f;

    [Header("Events")]
    [Tooltip("Fires right after reverse animation completes, when aircraft is swapped. Use to toggle any custom GameObjects.")]
    public UnityEvent onReverseAnimationFinished;
    public UnityEvent onButtonsRevealed;
    public UnityEvent onPrecisionLandingStarted;
    public UnityEvent onPrecisionLandingCompleted;
    public UnityEvent onPrecisionCompleted;
    public UnityEvent onApvCompleted;
    public UnityEvent onNonPrecisionCompleted;
    public UnityEvent onAllThreeApproachesCompleted;

    // Runtime state
    private Coroutine activeRoutine = null;
    private Coroutine introRoutine = null;
    private Coroutine glowRoutine = null;
    private Coroutine landingRoutine = null;
    private HashSet<int> visitedApproaches = new HashSet<int>();
    private bool isBusy = false;
    private bool buttonsRevealVOPlayed = false;
    private System.Action onAllCompleteFrameworkCallback = null;

    private Vector3 initialAircraftPos;
    private Quaternion initialAircraftRot;
    private bool hasCachedAircraftTransform = false;

    private void Awake()
    {
        EnsureReferences();
        CacheAircraftInitialTransform();
    }

    private void CacheAircraftInitialTransform()
    {
        if (lowPolyFillerFlight5 != null && !hasCachedAircraftTransform)
        {
            initialAircraftPos = lowPolyFillerFlight5.transform.position;
            initialAircraftRot = lowPolyFillerFlight5.transform.rotation;
            hasCachedAircraftTransform = true;
        }
    }

    public void ResetAircraftToStart()
    {
        if (lowPolyFillerFlight5 != null && hasCachedAircraftTransform)
        {
            lowPolyFillerFlight5.transform.DOKill();
            lowPolyFillerFlight5.transform.position = initialAircraftPos;
            lowPolyFillerFlight5.transform.rotation = initialAircraftRot;
        }
    }

    private void OnEnable()
    {
        EnsureReferences();
        CacheAircraftInitialTransform();
        SetupButtonListeners();

        if (Application.isPlaying)
        {
            // Initial state: hide approach UI images
            HideAllUIImages();
            buttonsRevealVOPlayed = false;

            if (dragAndDropPanel != null)
                dragAndDropPanel.SetActive(false);

            // Start intro sequence if not handled by external framework
            if (introRoutine != null) StopCoroutine(introRoutine);
            introRoutine = StartCoroutine(IntroSequenceRoutine());
        }
    }

    private void OnDisable()
    {
        if (Application.isPlaying)
        {
            StopActiveCoroutines();
            HideAllUIImages();
            isBusy = false;
        }
    }

    public void ResetTargetMaterialProperties(GameObject target)
    {
        if (target == null) return;
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].SetPropertyBlock(null);
            }
        }
    }

    private void StopActiveCoroutines()
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }
        if (introRoutine != null)
        {
            StopCoroutine(introRoutine);
            introRoutine = null;
        }
        if (glowRoutine != null)
        {
            StopCoroutine(glowRoutine);
            glowRoutine = null;
            if (minimumDecisionAltitudes != null)
            {
                ResetTargetMaterialProperties(minimumDecisionAltitudes);
            }
        }
        if (landingRoutine != null)
        {
            StopCoroutine(landingRoutine);
            landingRoutine = null;
        }
        if (voiceOverAudioSource != null)
        {
            voiceOverAudioSource.Stop();
            voiceOverAudioSource.time = 0f;
        }
        if (targetCamera != null)
        {
            targetCamera.transform.DOKill();
        }
        if (lowPolyFillerFlight5 != null)
        {
            lowPolyFillerFlight5.transform.DOKill();
        }
    }

    // =========================================================
    // INTRO SEQUENCE & BUTTON REVEAL
    // =========================================================

    public void PlayButtonsRevealIntro()
    {
        if (buttonsRevealVOPlayed) return;
        buttonsRevealVOPlayed = true;
        if (introRoutine != null) StopCoroutine(introRoutine);
        introRoutine = StartCoroutine(ButtonsRevealAudioRoutine());
    }

    private IEnumerator IntroSequenceRoutine()
    {
        SetButtonsInteractable(false);

        // 1. If ReverseSequenceController is present, wait until it completes
        if (reverseSequenceController != null)
        {
            while (!reverseSequenceController.IsComplete)
            {
                yield return null;
            }
        }

        // 2. Disable Filler_Flight Final
        if (fillerFlightFinal != null)
        {
            fillerFlightFinal.SetActive(false);
        }

        // 3. Enable Low Poly Filler Flight (5)
        if (lowPolyFillerFlight5 != null)
        {
            lowPolyFillerFlight5.SetActive(true);
            CacheAircraftInitialTransform();
        }

        // 4. Trigger UnityEvent so user can enable/disable other GameObjects
        onReverseAnimationFinished?.Invoke();

        // 5. Show button panel
        if (buttonPanel != null)
        {
            buttonPanel.SetActive(true);
        }

        // 6. Move camera and play intro VO: Slide_01_buttons_enables (single play guaranteed)
        if (!buttonsRevealVOPlayed)
        {
            yield return StartCoroutine(ButtonsRevealAudioRoutine());
        }
    }

    private IEnumerator ButtonsRevealAudioRoutine()
    {
        if (buttonsRevealVOPlayed && voiceOverAudioSource != null && voiceOverAudioSource.isPlaying && voiceOverAudioSource.clip == buttonsRevealClip)
        {
            yield break;
        }
        buttonsRevealVOPlayed = true;

        if (interactionMode == ButtonInteractionMode.GreyOutWhilePlaying) SetButtonsInteractable(false);

        // Move camera to buttonsEnableCameraPoint when buttons reveal / reverse animation finishes
        Transform camTarget = (buttonsEnableCameraPoint != null) ? buttonsEnableCameraPoint : slide01StartCameraPoint;
        if (camTarget != null)
        {
            MoveCameraToView(camTarget, buttonsEnableCamDuration, buttonsEnableCamEase);
        }

        // Play intro VO: Slide_01_buttons_enables
        if (buttonsRevealClip != null && voiceOverAudioSource != null)
        {
            voiceOverAudioSource.Stop();
            voiceOverAudioSource.time = 0f;
            voiceOverAudioSource.clip = buttonsRevealClip;
            voiceOverAudioSource.Play();
            float dur = Mathf.Max(0.5f, buttonsRevealClip.length);
            yield return new WaitForSeconds(dur);
        }
        else
        {
            yield return new WaitForSeconds(0.5f);
        }

        // Unlock buttons for interaction
        SetButtonsInteractable(true);
        onButtonsRevealed?.Invoke();
    }

    public void RegisterFrameworkCallback(System.Action callback)
    {
        onAllCompleteFrameworkCallback = callback;
    }

    // =========================================================
    // BUTTON LISTENERS & INTERACTION
    // =========================================================

    private void SetupButtonListeners()
    {
        if (precisionButton != null)
        {
            precisionButton.onClick.RemoveListener(OnPrecisionButtonClicked);
            precisionButton.onClick.AddListener(OnPrecisionButtonClicked);
        }

        if (apvButton != null)
        {
            apvButton.onClick.RemoveListener(OnApvButtonClicked);
            apvButton.onClick.AddListener(OnApvButtonClicked);
        }

        if (nonPrecisionButton != null)
        {
            nonPrecisionButton.onClick.RemoveListener(OnNonPrecisionButtonClicked);
            nonPrecisionButton.onClick.AddListener(OnNonPrecisionButtonClicked);
        }
    }

    private void SetButtonsInteractable(bool interactable)
    {
        if (precisionButton != null) precisionButton.interactable = interactable;
        if (apvButton != null) apvButton.interactable = interactable;
        if (nonPrecisionButton != null) nonPrecisionButton.interactable = interactable;
    }

    // =========================================================
    // BUTTON CLICK HANDLERS
    // =========================================================

    public void OnPrecisionButtonClicked()
    {
        if (isBusy && interactionMode == ButtonInteractionMode.GreyOutWhilePlaying) return;
        visitedApproaches.Add(0);
        CheckAllApproachesCompleted();
        StopActiveCoroutines();
        ResetAircraftToStart();
        activeRoutine = StartCoroutine(PrecisionApproachRoutine());
    }

    public void OnApvButtonClicked()
    {
        if (isBusy && interactionMode == ButtonInteractionMode.GreyOutWhilePlaying) return;
        visitedApproaches.Add(1);
        CheckAllApproachesCompleted();
        StopActiveCoroutines();
        ResetAircraftToStart();
        activeRoutine = StartCoroutine(ApvApproachRoutine());
    }

    public void OnNonPrecisionButtonClicked()
    {
        if (isBusy && interactionMode == ButtonInteractionMode.GreyOutWhilePlaying) return;
        visitedApproaches.Add(2);
        CheckAllApproachesCompleted();
        StopActiveCoroutines();
        ResetAircraftToStart();
        activeRoutine = StartCoroutine(NonPrecisionApproachRoutine());
    }

    // =========================================================
    // 1. PRECISION APPROACH ROUTINE
    // =========================================================

    private IEnumerator PrecisionApproachRoutine()
    {
        isBusy = true;
        if (interactionMode == ButtonInteractionMode.GreyOutWhilePlaying) SetButtonsInteractable(false);

        // Disappear any previous UI images
        HideAllUIImages();

        // 1. Enable Minimum Decision Altitudes 3D GameObject
        if (minimumDecisionAltitudes != null)
        {
            minimumDecisionAltitudes.SetActive(true);
            ResetTargetMaterialProperties(minimumDecisionAltitudes);
        }

        // 2. Enable Precision Main UI Image
        if (precisionMainImage != null)
        {
            precisionMainImage.SetActive(true);
        }

        // 3. Play VO: Precision_approach
        float voDuration = (precisionApproachClip != null) ? precisionApproachClip.length : 4.5f;
        if (precisionApproachClip != null && voiceOverAudioSource != null)
        {
            voiceOverAudioSource.Stop();
            voiceOverAudioSource.time = 0f;
            voiceOverAudioSource.clip = precisionApproachClip;
            voiceOverAudioSource.Play();
        }

        // Monitor timestamps for camera movement:
        // - at 2.3s: move camera to precisionCamView1
        // - at 3.2s: move camera to precisionCamView2
        bool move1Done = false;
        bool move2Done = false;
        float elapsed = 0f;

        while (elapsed < voDuration)
        {
            elapsed += Time.deltaTime;
            float currentVoTime = (voiceOverAudioSource != null && voiceOverAudioSource.isPlaying) ? Mathf.Max(elapsed, voiceOverAudioSource.time) : elapsed;

            if (!move1Done && currentVoTime >= precisionMoveTime1)
            {
                move1Done = true;
                MoveCameraToView(precisionCamView1);
            }

            if (!move2Done && currentVoTime >= precisionMoveTime2)
            {
                move2Done = true;
                MoveCameraToView(precisionCamView2);
            }

            yield return null;
        }

        if (!move1Done) MoveCameraToView(precisionCamView1);
        if (!move2Done) MoveCameraToView(precisionCamView2);

        yield return new WaitForSeconds(0.2f);

        // 4. Play VO: Precision_approach_examples and reveal 4 UI images one by one
        if (precisionExamplesClip != null && voiceOverAudioSource != null)
        {
            voiceOverAudioSource.Stop();
            voiceOverAudioSource.time = 0f;
            voiceOverAudioSource.clip = precisionExamplesClip;
            voiceOverAudioSource.Play();
        }

        yield return StartCoroutine(RevealExampleImagesOneByOne(precisionExampleImages, precisionExamplesClip != null ? precisionExamplesClip.length : 4.5f));

        // 5. When Precision_approach_examples finishes: aircraft lands along Minimum Decision Altitudes mesh edge!
        yield return StartCoroutine(AnimateAircraftLandingRoutine());

        visitedApproaches.Add(0);
        onPrecisionCompleted?.Invoke();

        isBusy = false;
        SetButtonsInteractable(true);
        CheckAllApproachesCompleted();
    }

    // =========================================================
    // 2. APV APPROACH ROUTINE
    // =========================================================

    private IEnumerator ApvApproachRoutine()
    {
        isBusy = true;
        if (interactionMode == ButtonInteractionMode.GreyOutWhilePlaying) SetButtonsInteractable(false);

        // Disappear any previous UI images
        HideAllUIImages();

        // 1. Enable APV Main UI Image
        if (apvMainImage != null)
        {
            apvMainImage.SetActive(true);
        }

        // 2. Play VO: APV
        float voDuration = (apvClip != null) ? apvClip.length : 6.0f;
        if (apvClip != null && voiceOverAudioSource != null)
        {
            voiceOverAudioSource.Stop();
            voiceOverAudioSource.time = 0f;
            voiceOverAudioSource.clip = apvClip;
            voiceOverAudioSource.Play();
        }

        // Monitor timestamps for camera movement:
        // - at 4.2s: move camera to apvCamView1
        // - at 5.2s: move camera to apvCamView2
        bool move1Done = false;
        bool move2Done = false;
        float elapsed = 0f;

        while (elapsed < voDuration)
        {
            elapsed += Time.deltaTime;
            float currentVoTime = (voiceOverAudioSource != null && voiceOverAudioSource.isPlaying) ? Mathf.Max(elapsed, voiceOverAudioSource.time) : elapsed;

            if (!move1Done && currentVoTime >= apvMoveTime1)
            {
                move1Done = true;
                MoveCameraToView(apvCamView1);
            }

            if (!move2Done && currentVoTime >= apvMoveTime2)
            {
                move2Done = true;
                MoveCameraToView(apvCamView2);
            }

            yield return null;
        }

        if (!move1Done) MoveCameraToView(apvCamView1);
        if (!move2Done) MoveCameraToView(apvCamView2);

        yield return new WaitForSeconds(0.2f);

        // 3. Play VO: APV_examples and reveal 2 UI images one by one
        if (apvExamplesClip != null && voiceOverAudioSource != null)
        {
            voiceOverAudioSource.Stop();
            voiceOverAudioSource.time = 0f;
            voiceOverAudioSource.clip = apvExamplesClip;
            voiceOverAudioSource.Play();
        }

        yield return StartCoroutine(RevealExampleImagesOneByOne(apvExampleImages, apvExamplesClip != null ? apvExamplesClip.length : 3.5f));

        visitedApproaches.Add(1);
        onApvCompleted?.Invoke();

        isBusy = false;
        SetButtonsInteractable(true);
        CheckAllApproachesCompleted();
    }

    // =========================================================
    // 3. NON-PRECISION APPROACH ROUTINE
    // =========================================================

    private IEnumerator NonPrecisionApproachRoutine()
    {
        isBusy = true;
        if (interactionMode == ButtonInteractionMode.GreyOutWhilePlaying) SetButtonsInteractable(false);

        // Disappear any previous UI images
        HideAllUIImages();

        // Camera stays where it is (no camera movement!)

        // 1. Enable Non-Precision Main UI Image
        if (nonPrecisionMainImage != null)
        {
            nonPrecisionMainImage.SetActive(true);
        }

        // 2. Play VO: Non_precision_approach
        float voDuration = (nonPrecisionClip != null) ? nonPrecisionClip.length : 4.0f;
        if (nonPrecisionClip != null && voiceOverAudioSource != null)
        {
            voiceOverAudioSource.Stop();
            voiceOverAudioSource.time = 0f;
            voiceOverAudioSource.clip = nonPrecisionClip;
            voiceOverAudioSource.Play();
        }

        // 3. Minimum Decision Altitudes glows red and disappears! (Guaranteed replay even if clicked again)
        if (minimumDecisionAltitudes != null)
        {
            if (glowRoutine != null) StopCoroutine(glowRoutine);
            minimumDecisionAltitudes.SetActive(true);
            ResetTargetMaterialProperties(minimumDecisionAltitudes);
            glowRoutine = StartCoroutine(PlayRedGlowAndDisappear(minimumDecisionAltitudes, redGlowDuration));
        }

        float elapsed = 0f;
        while (elapsed < voDuration)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        yield return new WaitForSeconds(0.2f);

        // 4. Play VO: Non_precision_approach_examples and reveal 4 UI images one by one
        if (nonPrecisionExamplesClip != null && voiceOverAudioSource != null)
        {
            voiceOverAudioSource.Stop();
            voiceOverAudioSource.time = 0f;
            voiceOverAudioSource.clip = nonPrecisionExamplesClip;
            voiceOverAudioSource.Play();
        }

        yield return StartCoroutine(RevealExampleImagesOneByOne(nonPrecisionExampleImages, nonPrecisionExamplesClip != null ? nonPrecisionExamplesClip.length : 5.0f));

        visitedApproaches.Add(2);
        onNonPrecisionCompleted?.Invoke();

        isBusy = false;
        SetButtonsInteractable(true);
        CheckAllApproachesCompleted();
    }

    // =========================================================
    // RED GLOW & DISAPPEAR EFFECT
    // =========================================================

    private IEnumerator PlayRedGlowAndDisappear(GameObject target, float duration)
    {
        if (target == null) yield break;

        target.SetActive(true);
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        MaterialPropertyBlock propBlock = new MaterialPropertyBlock();

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Double pulse: 0 -> 1 -> 0 -> 1 -> 0
            float pulse = Mathf.PingPong(t * 3f, 1f);
            Color glowColor = Color.Lerp(Color.white, redGlowColor, pulse);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].GetPropertyBlock(propBlock);
                propBlock.SetColor("_Color", glowColor);
                propBlock.SetColor("_BaseColor", glowColor);
                propBlock.SetColor("_EmissionColor", redGlowColor * pulse * 2.5f);
                renderers[i].SetPropertyBlock(propBlock);
            }

            yield return null;
        }

        // Deactivate object
        target.SetActive(false);
        ResetTargetMaterialProperties(target);
        glowRoutine = null;
    }

    // =========================================================
    // EXAMPLE IMAGES REVEAL (ONE BY ONE)
    // =========================================================

    private IEnumerator RevealExampleImagesOneByOne(List<GameObject> images, float totalVoDuration)
    {
        if (images == null || images.Count == 0)
        {
            yield return new WaitForSeconds(totalVoDuration);
            yield break;
        }

        // Calculate interval so images reveal evenly across the VO
        float interval = totalVoDuration / Mathf.Max(1, images.Count);
        float elapsed = 0f;

        for (int i = 0; i < images.Count; i++)
        {
            if (images[i] != null)
            {
                images[i].SetActive(true);
            }

            float currentStepWait = (i == images.Count - 1) ? Mathf.Max(0.1f, totalVoDuration - elapsed) : interval;
            yield return new WaitForSeconds(currentStepWait);
            elapsed += currentStepWait;
        }
    }

    // =========================================================
    // CAMERA TRANSITIONS
    // =========================================================

    private void MoveCameraToView(Transform viewTransform, float customDuration = -1f, Ease customEase = Ease.Unset)
    {
        if (viewTransform == null) return;

        Camera cam = targetCamera != null ? targetCamera : Camera.main;
        if (cam == null) return;

        float dur = (customDuration > 0f) ? customDuration : defaultCamMoveDuration;
        Ease ease = (customEase != Ease.Unset) ? customEase : cameraEase;

        cam.transform.DOKill();
        cam.transform.DOMove(viewTransform.position, dur).SetEase(ease);
        cam.transform.DORotate(viewTransform.eulerAngles, dur).SetEase(ease);
    }

    // =========================================================
    // AIRCRAFT LANDING ALONG MDA MESH EDGE
    // =========================================================

    private IEnumerator AnimateAircraftLandingRoutine()
    {
        if (lowPolyFillerFlight5 == null) yield break;

        onPrecisionLandingStarted?.Invoke();

        // 1. If user assigned an Animator with keyframes, trigger it!
        if (planeLandingAnimator != null)
        {
            if (!string.IsNullOrEmpty(planeLandingTriggerName))
            {
                planeLandingAnimator.Play(planeLandingTriggerName);
            }
            yield return new WaitForSeconds(landingDuration + rolloutDuration);
            onPrecisionLandingCompleted?.Invoke();
            yield break;
        }

        // 2. High-precision procedural landing along the MDA mesh slope in code!
        Vector3 startPos = (landingGlideStartPoint != null) ? landingGlideStartPoint.position : initialAircraftPos;
        Quaternion startRot = (landingGlideStartPoint != null) ? landingGlideStartPoint.rotation : initialAircraftRot;

        // Dynamic touchdown position: uses landingTargetPoint, or calculates from MDA mesh bounds
        Vector3 touchdownPos;
        Quaternion touchdownRot;

        if (landingTargetPoint != null)
        {
            touchdownPos = landingTargetPoint.position;
            touchdownRot = landingTargetPoint.rotation;
        }
        else
        {
            // Auto-align with Minimum Decision Altitudes bottom edge if available
            if (minimumDecisionAltitudes != null)
            {
                Renderer rend = minimumDecisionAltitudes.GetComponentInChildren<Renderer>();
                if (rend != null)
                {
                    // Touchdown near the bottom edge (min Y, along Z toward mesh center)
                    Bounds b = rend.bounds;
                    touchdownPos = new Vector3(startPos.x, b.min.y, b.center.z);
                }
                else
                {
                    touchdownPos = new Vector3(startPos.x, minimumDecisionAltitudes.transform.position.y, minimumDecisionAltitudes.transform.position.z);
                }
            }
            else
            {
                touchdownPos = new Vector3(startPos.x, -1.2f, -1139f);
            }
            touchdownRot = startRot;
        }

        float elapsed = 0f;
        while (elapsed < landingDuration)
        {
            elapsed += Time.deltaTime;
            float tLinear = Mathf.Clamp01(elapsed / landingDuration);
            float t = DOVirtual.EasedValue(0f, 1f, tLinear, landingEase);

            // Aircraft position along slope
            lowPolyFillerFlight5.transform.position = Vector3.LerpUnclamped(startPos, touchdownPos, t);

            // Pitch flare: slightly nose down on descent, smoothly flares up just before touchdown (last 25% of glide)
            float pitch = (tLinear < 0.75f) 
                ? Mathf.Lerp(0f, descentPitchAngle, tLinear / 0.75f) 
                : Mathf.Lerp(descentPitchAngle, flarePitchAngle, (tLinear - 0.75f) / 0.25f);

            Quaternion baseRot = Quaternion.SlerpUnclamped(startRot, touchdownRot, t);
            lowPolyFillerFlight5.transform.rotation = baseRot * Quaternion.Euler(pitch, 0f, 0f);

            yield return null;
        }

        lowPolyFillerFlight5.transform.position = touchdownPos;
        lowPolyFillerFlight5.transform.rotation = touchdownRot;

        // Optional Rollout along runway
        if (rolloutTargetPoint != null || rolloutDuration > 0.1f)
        {
            Vector3 rolloutPos = (rolloutTargetPoint != null)
                ? rolloutTargetPoint.position
                : new Vector3(touchdownPos.x, touchdownPos.y, touchdownPos.z + 200f);

            float rElapsed = 0f;
            while (rElapsed < rolloutDuration)
            {
                rElapsed += Time.deltaTime;
                float rt = DOVirtual.EasedValue(0f, 1f, Mathf.Clamp01(rElapsed / rolloutDuration), rolloutEase);
                lowPolyFillerFlight5.transform.position = Vector3.LerpUnclamped(touchdownPos, rolloutPos, rt);
                yield return null;
            }
            lowPolyFillerFlight5.transform.position = rolloutPos;
        }

        onPrecisionLandingCompleted?.Invoke();
    }

    // =========================================================
    // SCENE GIZMOS (VISUALIZE GLIDE SLOPE IN EDITOR)
    // =========================================================

    private void OnDrawGizmosSelected()
    {
        Vector3 sPos = (landingGlideStartPoint != null) ? landingGlideStartPoint.position : ((lowPolyFillerFlight5 != null) ? lowPolyFillerFlight5.transform.position : transform.position);
        Vector3 tdPos = (landingTargetPoint != null) ? landingTargetPoint.position : ((minimumDecisionAltitudes != null) ? minimumDecisionAltitudes.transform.position : sPos + new Vector3(0f, -200f, 400f));
        Vector3 rPos = (rolloutTargetPoint != null) ? rolloutTargetPoint.position : tdPos + new Vector3(0f, 0f, 200f);

        // Draw glide slope line in cyan
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(sPos, tdPos);
        Gizmos.DrawWireSphere(sPos, 5f);

        // Draw touchdown point in green
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(tdPos, 8f);

        // Draw rollout line in yellow
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(tdPos, rPos);
        Gizmos.DrawWireSphere(rPos, 5f);
    }

    // =========================================================
    // UI IMAGE CLEANUP
    // =========================================================

    public void HideAllUIImages()
    {
        if (precisionMainImage != null) precisionMainImage.SetActive(false);
        if (precisionExampleImages != null)
        {
            for (int i = 0; i < precisionExampleImages.Count; i++)
                if (precisionExampleImages[i] != null) precisionExampleImages[i].SetActive(false);
        }

        if (apvMainImage != null) apvMainImage.SetActive(false);
        if (apvExampleImages != null)
        {
            for (int i = 0; i < apvExampleImages.Count; i++)
                if (apvExampleImages[i] != null) apvExampleImages[i].SetActive(false);
        }

        if (nonPrecisionMainImage != null) nonPrecisionMainImage.SetActive(false);
        if (nonPrecisionExampleImages != null)
        {
            for (int i = 0; i < nonPrecisionExampleImages.Count; i++)
                if (nonPrecisionExampleImages[i] != null) nonPrecisionExampleImages[i].SetActive(false);
        }
    }

    private void CheckAllApproachesCompleted()
    {
        if (visitedApproaches.Contains(0) && visitedApproaches.Contains(1) && visitedApproaches.Contains(2))
        {
            if (dragAndDropPanel != null && autoEnableDragAndDropOnComplete)
            {
                dragAndDropPanel.SetActive(true);
            }
            onAllThreeApproachesCompleted?.Invoke();
            if (onAllCompleteFrameworkCallback != null)
            {
                var cb = onAllCompleteFrameworkCallback;
                onAllCompleteFrameworkCallback = null;
                cb.Invoke();
            }

            // Direct fallback to unlock Next button on TutorialUIManager
            var tutUIManager = FindFirstObjectByType<TutorialFramework.RuntimeComponents.TutorialUIManager>();
            if (tutUIManager != null)
            {
                tutUIManager.SetNextButtonState(true);
            }
        }
    }

    // =========================================================
    // AUTO-REFERENCE BINDING
    // =========================================================

    public void EnsureReferences()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        if (voiceOverAudioSource == null)
            voiceOverAudioSource = GetComponent<AudioSource>() ?? FindFirstObjectByType<AudioSource>();

        if (reverseSequenceController == null)
            reverseSequenceController = FindFirstObjectByType<ReverseSequenceController>();

        // Auto-find Minimum Decision Altitudes if unassigned
        if (minimumDecisionAltitudes == null)
        {
            GameObject mda = GameObject.Find("Minimum Decision Altitudes");
            if (mda == null)
            {
                Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name.Contains("Minimum Decision Altitudes") && all[i].gameObject.scene.IsValid())
                    {
                        minimumDecisionAltitudes = all[i].gameObject;
                        break;
                    }
                }
            }
            else
            {
                minimumDecisionAltitudes = mda;
            }
        }

        // Auto-find Buttons under 1st Page UI
        if (precisionButton == null || apvButton == null || nonPrecisionButton == null)
        {
            Button[] allBtns = Resources.FindObjectsOfTypeAll<Button>();
            for (int i = 0; i < allBtns.Length; i++)
            {
                if (!allBtns[i].gameObject.scene.IsValid()) continue;
                string bName = allBtns[i].name.ToLower();

                if (precisionButton == null && bName.Contains("precision") && !bName.Contains("non"))
                    precisionButton = allBtns[i];
                else if (apvButton == null && (bName.Contains("vertical") || bName.Contains("apv")))
                    apvButton = allBtns[i];
                else if (nonPrecisionButton == null && bName.Contains("non-precision"))
                    nonPrecisionButton = allBtns[i];
            }
        }

        if (buttonPanel == null && precisionButton != null && precisionButton.transform.parent != null)
        {
            buttonPanel = precisionButton.transform.parent.gameObject;
        }

        // Auto-find Filler_Flight Final
        if (fillerFlightFinal == null)
        {
            if (reverseSequenceController != null)
                fillerFlightFinal = reverseSequenceController.gameObject;
            else
            {
                Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name.Contains("Filler_Flight Final") && all[i].gameObject.scene.IsValid())
                    {
                        fillerFlightFinal = all[i].gameObject;
                        break;
                    }
                }
            }
        }

        // Auto-find Low Poly Filler Flight (5)
        if (lowPolyFillerFlight5 == null)
        {
            Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == "Low Poly Filler Flight (5)" && all[i].gameObject.scene.IsValid())
                {
                    lowPolyFillerFlight5 = all[i].gameObject;
                    break;
                }
            }
        }

        // Auto-find Slide 01 Start Camera Point (Point_1_1)
        if (slide01StartCameraPoint == null)
        {
            Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == "Point_1_1" && all[i].gameObject.scene.IsValid())
                {
                    slide01StartCameraPoint = all[i];
                    break;
                }
            }
        }

#if UNITY_EDITOR
        AutoBindAudioClips();
#endif
    }

#if UNITY_EDITOR
    private void AutoBindAudioClips()
    {
        string dir = "Assets/Project Files/Audio_clips/Slide_01/";

        if (buttonsRevealClip == null)
            buttonsRevealClip = AssetDatabase.LoadAssetAtPath<AudioClip>(dir + "Slide_01_buttons_enables.mp3");

        if (precisionApproachClip == null)
            precisionApproachClip = AssetDatabase.LoadAssetAtPath<AudioClip>(dir + "Precision_approach.mp3");

        if (precisionExamplesClip == null)
            precisionExamplesClip = AssetDatabase.LoadAssetAtPath<AudioClip>(dir + "Precision_approach_examples.mp3");

        if (apvClip == null)
            apvClip = AssetDatabase.LoadAssetAtPath<AudioClip>(dir + "APV.mp3");

        if (apvExamplesClip == null)
            apvExamplesClip = AssetDatabase.LoadAssetAtPath<AudioClip>(dir + "APV_examples.mp3");

        if (nonPrecisionClip == null)
            nonPrecisionClip = AssetDatabase.LoadAssetAtPath<AudioClip>(dir + "Non_precision_approach.mp3");

        if (nonPrecisionExamplesClip == null)
            nonPrecisionExamplesClip = AssetDatabase.LoadAssetAtPath<AudioClip>(dir + "Non_precision_approach_examples.mp3");
    }

    private void Reset()
    {
        EnsureReferences();
    }
#endif
}
