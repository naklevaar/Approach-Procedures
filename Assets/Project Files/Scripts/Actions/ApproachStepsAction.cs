using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using DG.Tweening;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;

namespace TutorialFramework.Actions
{
    public enum ApproachObjectTiming
    {
        [Tooltip("Objects appear the moment the button is clicked, as the camera starts moving.")]
        WithCameraMove,

        [Tooltip("Objects appear once the camera has arrived at its new position.")]
        AfterCameraArrives
    }

    [Serializable]
    public class ApproachStep
    {
        [Header("Button")]
        [Tooltip("TutorialObject id of this step's button.")]
        public string buttonId;

        [Tooltip("Grey out (non-interactable) after clicking. Set the grey look via the Button's 'Disabled Color'.")]
        public bool greyOutAfterClick = true;

        [Tooltip("Optional tick/checkmark object (TutorialObject id) shown when this step finishes.")]
        public string completedIndicatorId;

        [Header("Objects")]
        [Tooltip("TutorialObject ids of every object that should appear in this step. Add as many as you need.")]
        public List<string> objectIds = new List<string>();

        [Tooltip("If ON, the objects are hidden at start and SetActive(true) in this step.")]
        public bool activateObjects = true;

        [Tooltip("When the objects appear relative to the camera move.")]
        public ApproachObjectTiming objectTiming = ApproachObjectTiming.WithCameraMove;

        [Header("Objects To Disable")]
        [Tooltip("TutorialObject ids of objects that get hidden (SetActive false) in this step. Add as many as you need.")]
        public List<string> disableObjectIds = new List<string>();

        [Tooltip("When the objects above are hidden relative to the camera move.")]
        public ApproachObjectTiming disableTiming = ApproachObjectTiming.WithCameraMove;

        [Header("Satellite Link (optional - last step only)")]
        [Tooltip("TutorialObject id of the object holding SatelliteLinkVisual.")]
        public string satelliteLinkId;

        [Tooltip("OFF = satellite starts straight away on click (in parallel with the camera). ON = starts after the camera arrives.")]
        public bool playLinkAfterCameraArrives = false;

        [Header("Camera")]
        [Tooltip("TutorialObject id of a camera view (empty transform). Leave empty for no camera move.")]
        public string cameraViewId;
        public float cameraMoveDuration = 1.5f;

        [Tooltip("Seconds the camera stays at the view (after the satellite link finishes, if any) before returning.")]
        public float holdDuration = 3f;

        [Tooltip("ON = camera returns to where it was before this click. OFF = camera stays (use for the last step).")]
        public bool returnCamera = true;
        public float returnDuration = 1.5f;
    }

    /// Slide 1 mechanic:
    ///   ReverseSequenceController finishes -> buttons pop in -> user presses them IN ORDER.
    ///   Each step: click -> button greys out -> objects appear -> camera moves to a view
    ///   -> (optional satellite link) -> hold -> camera returns (unless disabled).
    ///   After the last step the action completes.
    [Serializable]
    public class ApproachStepsAction : TutorialAction
    {
        [Header("Instruction")]
        [TextArea(1, 3)]
        public string instructionText = "Select each approach type in order.";

        [Header("Start Trigger")]
        [Tooltip("TutorialObject id of the object with ReverseSequenceController. The action WAITS until that sequence has finished " +
                 "(IsComplete), then pops the buttons in. Leave EMPTY to show the buttons immediately when this action starts.")]
        public string reverseSequenceId;

        [Header("Camera")]
        [Tooltip("OPTIONAL. TutorialObject id of the actual camera transform. If set, the action moves this transform directly " +
                 "(use this when the camera is the one ReverseSequenceController moves). If empty, the framework camera (context.Camera) is used.")]
        public string cameraObjectId;

        [Tooltip("Easing used when the camera moves to a step's view. InOutCubic = smooth start and stop. " +
                 "Gentler: InOutSine. Stronger: InOutQuint. Fast start, soft landing: OutCubic.")]
        public Ease cameraMoveEase = Ease.InOutCubic;

        [Tooltip("Easing used when the camera returns to where it was.")]
        public Ease cameraReturnEase = Ease.InOutCubic;

        [Header("Buttons")]
        public float buttonsPopDuration = 0.35f;

        [Header("Steps (in click order)")]
        public List<ApproachStep> steps = new List<ApproachStep>();

        [Header("Timing")]
        public float holdAfterLastStep = 0.5f;

        [Header("Debug")]
        [Tooltip("Logs what the camera is doing on every step. Turn off once everything works.")]
        public bool debugLogs = true;

        [Header("Success Toggles")]
        public List<string> objectsToEnableOnSuccess = new List<string>();
        public List<string> objectsToDisableOnSuccess = new List<string>();

        // runtime
        private Action onCompleteCallback;
        private TutorialContext cachedContext;
        private ReverseSequenceController reverseController;
        private Coroutine waitRoutine;
        private Transform cameraTransform;
        private int currentIndex;
        private bool busy;
        private bool buttonsShown;
        private bool isCompleted;
        private Coroutine popRoutine;
        private Coroutine stepRoutine;
        private HashSet<int> visitedSteps = new HashSet<int>();

        // =========================================================
        // EXECUTE
        // =========================================================

        public override void Execute(TutorialContext context, Action onComplete)
        {
            onCompleteCallback = onComplete;
            cachedContext = context;
            currentIndex = 0;
            busy = false;
            visitedSteps.Clear();
            buttonsShown = false;

            if (!string.IsNullOrEmpty(instructionText) && context.UI != null)
                context.UI.SetActionInstruction(instructionText, ActionInstructionType.GenericAction);

            ResolveCameraTransform();

            if (waitRoutine != null && context.CoroutineRunner != null)
                context.CoroutineRunner.StopCoroutine(waitRoutine);
            waitRoutine = null;

            PrepareSteps();

            // Wait for the reverse sequence to finish, then show the buttons.
            reverseController = null;
            if (!string.IsNullOrEmpty(reverseSequenceId))
            {
                var revTut = TutorialObjectRegistry.Get(reverseSequenceId);
                reverseController = revTut != null ? revTut.GetComponent<ReverseSequenceController>() : null;
            }

            if (reverseController != null && context.CoroutineRunner != null)
            {
                waitRoutine = context.CoroutineRunner.StartCoroutine(WaitForReverseThenShowButtons());
            }
            else
            {
                if (!string.IsNullOrEmpty(reverseSequenceId))
                    Debug.LogWarning("[ApproachStepsAction] No ReverseSequenceController found for id '" +
                                     reverseSequenceId + "'. Showing buttons immediately.");
                ShowButtons();
            }
        }

        private IEnumerator WaitForReverseThenShowButtons()
        {
            // Works whether the sequence is still running or already finished.
            while (reverseController != null && !reverseController.IsComplete)
                yield return null;

            waitRoutine = null;
            ShowButtons();
        }

        private void PrepareSteps()
        {
            for (int i = 0; i < steps.Count; i++)
            {
                int captured = i;
                ApproachStep step = steps[i];

                Button btn = GetButton(step);
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.interactable = false;
                    btn.onClick.AddListener(() => OnStepClicked(captured));
                    btn.gameObject.SetActive(false);
                }
                else
                {
                    Debug.LogWarning("[ApproachStepsAction] Step " + i + ": button not found for id '" + step.buttonId + "'.");
                }

                if (step.activateObjects)
                    SetObjects(step.objectIds, false);

                SetObject(step.completedIndicatorId, false);

                SatelliteLinkVisual link = GetLink(step);
                if (link != null) link.ResetVisual();
            }
        }

        // =========================================================
        // BUTTONS
        // =========================================================

        private void ShowButtons()
        {
            if (buttonsShown) return;
            buttonsShown = true;

            if (cachedContext != null && cachedContext.CoroutineRunner != null)
                popRoutine = cachedContext.CoroutineRunner.StartCoroutine(PopButtonsRoutine());
        }

        private IEnumerator PopButtonsRoutine()
        {
            currentIndex = 0;
            busy = false;

            foreach (ApproachStep step in steps)
            {
                Button b = GetButton(step);
                if (b == null) continue;

                b.gameObject.SetActive(true);
                b.interactable = false;
                b.transform.localScale = Vector3.zero;
            }

            float duration = Mathf.Max(0.01f, buttonsPopDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));

                foreach (ApproachStep step in steps)
                {
                    Button b = GetButton(step);
                    if (b != null) b.transform.localScale = Vector3.LerpUnclamped(Vector3.zero, Vector3.one, t);
                }

                yield return null;
            }

            foreach (ApproachStep step in steps)
            {
                Button b = GetButton(step);
                if (b != null) b.transform.localScale = Vector3.one;
            }

            popRoutine = null;
            for (int i = 0; i < steps.Count; i++)
            {
                EnableButton(i);
            }

            var slide01 = UnityEngine.Object.FindFirstObjectByType<Slide01ApproachController>();
            if (slide01 != null)
            {
                slide01.PlayButtonsRevealIntro();
                slide01.RegisterFrameworkCallback(() =>
                {
                    if (!isCompleted)
                    {
                        isCompleted = true;
                        ToggleObjects(objectsToEnableOnSuccess, true);
                        ToggleObjects(objectsToDisableOnSuccess, false);
                        var cb = onCompleteCallback;
                        onCompleteCallback = null;
                        cb?.Invoke();
                    }
                });
            }
        }

        private void EnableButton(int index)
        {
            if (index < 0 || index >= steps.Count) return;

            Button b = GetButton(steps[index]);
            if (b != null) b.interactable = true;
        }

        private void OnStepClicked(int index)
        {
            if (cachedContext == null || cachedContext.CoroutineRunner == null) return;
            if (index < 0 || index >= steps.Count) return;

            var slide01 = UnityEngine.Object.FindFirstObjectByType<Slide01ApproachController>();
            if (slide01 != null)
            {
                visitedSteps.Add(index);
                if (index == 0) slide01.OnPrecisionButtonClicked();
                else if (index == 1) slide01.OnApvButtonClicked();
                else if (index == 2) slide01.OnNonPrecisionButtonClicked();

                if (!isCompleted && visitedSteps.Count >= steps.Count)
                {
                    isCompleted = true;
                    ToggleObjects(objectsToEnableOnSuccess, true);
                    ToggleObjects(objectsToDisableOnSuccess, false);
                    var cb = onCompleteCallback;
                    onCompleteCallback = null;
                    cb?.Invoke();

                    if (cachedContext != null && cachedContext.UI != null)
                    {
                        cachedContext.UI.SetNextButtonState(true);
                    }
                }
                return;
            }

            // Stop any active switch animation and smoothly transition to the clicked step
            if (stepRoutine != null)
            {
                cachedContext.CoroutineRunner.StopCoroutine(stepRoutine);
                stepRoutine = null;
                busy = false;
            }

            stepRoutine = cachedContext.CoroutineRunner.StartCoroutine(SwitchToStepRoutine(index));
        }

        // =========================================================
        // STEP SWITCHING & SEQUENCE
        // =========================================================

        private IEnumerator SwitchToStepRoutine(int index)
        {
            busy = true;
            visitedSteps.Add(index);

            if (debugLogs)
                Debug.Log($"[ApproachStepsAction] Step clicked: {index} ('{steps[index].buttonId}'). Visited: {visitedSteps.Count}/{steps.Count}");

            // If user has visited all steps, complete the slide action IMMEDIATELY so Next button unlocks without delay
            if (!isCompleted && visitedSteps.Count >= steps.Count)
            {
                isCompleted = true;
                ToggleObjects(objectsToEnableOnSuccess, true);
                ToggleObjects(objectsToDisableOnSuccess, false);

                var cb = onCompleteCallback;
                onCompleteCallback = null;
                if (cb != null)
                {
                    if (debugLogs)
                        Debug.Log("[ApproachStepsAction] All approach steps visited! Invoking completion callback to enable Next button.");
                    cb.Invoke();
                }
            }

            // Hide objects from all other steps, and reset other satellite links
            for (int i = 0; i < steps.Count; i++)
            {
                ApproachStep s = steps[i];
                if (i != index)
                {
                    if (s.activateObjects)
                        SetObjects(s.objectIds, false);

                    SatelliteLinkVisual otherLink = GetLink(s);
                    if (otherLink != null) otherLink.ResetVisual();
                }
            }

            // Activate target step's objects
            ApproachStep targetStep = steps[index];
            if (targetStep.activateObjects)
                SetObjects(targetStep.objectIds, true);

            if (targetStep.disableObjectIds != null && targetStep.disableObjectIds.Count > 0)
                SetObjects(targetStep.disableObjectIds, false);

            SetObject(targetStep.completedIndicatorId, true);

            // Align camera to this step's view if specified and not already there
            if (!string.IsNullOrEmpty(targetStep.cameraViewId))
            {
                var viewTut = TutorialObjectRegistry.Get(targetStep.cameraViewId);
                if (viewTut != null && cameraTransform != null)
                {
                    if (Vector3.Distance(cameraTransform.position, viewTut.transform.position) > 0.05f)
                    {
                        if (targetStep.cameraMoveDuration > 0f)
                            yield return MoveCamera(viewTut.transform.position, viewTut.transform.eulerAngles, targetStep.cameraMoveDuration, cameraMoveEase);
                        else
                        {
                            cameraTransform.position = viewTut.transform.position;
                            cameraTransform.rotation = viewTut.transform.rotation;
                        }
                    }
                }
            }

            // If target step has a satellite link, play it
            SatelliteLinkVisual link = GetLink(targetStep);
            if (link != null)
            {
                link.Play(null);
            }

            // Ensure all buttons remain interactable so user can freely click and compare!
            for (int i = 0; i < steps.Count; i++)
            {
                Button b = GetButton(steps[i]);
                if (b != null) b.interactable = true;
            }

            busy = false;
            stepRoutine = null;
        }

        // =========================================================
        // CAMERA
        // =========================================================

        private void ResolveCameraTransform()
        {
            cameraTransform = null;
            if (string.IsNullOrEmpty(cameraObjectId)) return;

            var camTut = TutorialObjectRegistry.Get(cameraObjectId);
            if (camTut != null)
                cameraTransform = camTut.transform;
            else
                Debug.LogWarning("[ApproachStepsAction] No camera registered with id '" + cameraObjectId + "'. Using the framework camera.");
        }

        private bool TryGetCameraPose(out Vector3 pos, out Vector3 euler)
        {
            Transform t = cameraTransform;
            if (t == null && Camera.main != null) t = Camera.main.transform;

            if (t == null)
            {
                pos = Vector3.zero;
                euler = Vector3.zero;
                return false;
            }

            pos = t.position;
            euler = t.eulerAngles;
            return true;
        }

        private IEnumerator MoveCamera(Vector3 pos, Vector3 euler, float duration, Ease ease)
        {
            duration = Mathf.Max(0.01f, duration);

            // Direct transform move (same style as ReverseSequenceController).
            if (cameraTransform != null)
            {
                Vector3 startPos = cameraTransform.position;
                Quaternion startRot = cameraTransform.rotation;
                Quaternion endRot = Quaternion.Euler(euler);
                float elapsed = 0f;

                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = DOVirtual.EasedValue(0f, 1f, Mathf.Clamp01(elapsed / duration), ease);

                    cameraTransform.position = Vector3.LerpUnclamped(startPos, pos, t);
                    cameraTransform.rotation = Quaternion.SlerpUnclamped(startRot, endRot, t);

                    yield return null;
                }

                cameraTransform.position = pos;
                cameraTransform.rotation = endRot;

                if (debugLogs)
                    Debug.Log("[ApproachStepsAction] Direct move finished. Target=" + pos.ToString("F2") +
                              " | camera now at " + cameraTransform.position.ToString("F2"));
                yield break;
            }

            // Framework camera
            if (cachedContext == null || cachedContext.Camera == null)
            {
                Debug.LogWarning("[ApproachStepsAction] No camera to move: Camera Object Id is empty and context.Camera is null.");
                yield break;
            }

            bool done = false;
            cachedContext.Camera.TransitionTo(pos, euler, 0f, duration, ease, () => done = true);

            // Timeout so a missed callback can never freeze the sequence.
            float waited = 0f;
            float timeout = duration + 2f;
            while (!done && waited < timeout)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            if (debugLogs)
                Debug.Log(done
                    ? "[ApproachStepsAction] context.Camera.TransitionTo finished."
                    : "[ApproachStepsAction] context.Camera.TransitionTo TIMED OUT (callback never fired).");
        }

        // =========================================================
        // LOOKUP HELPERS
        // =========================================================

        private Button GetButton(ApproachStep step)
        {
            if (step == null || string.IsNullOrEmpty(step.buttonId)) return null;

            var tut = TutorialObjectRegistry.Get(step.buttonId);
            return tut != null ? tut.GetComponent<Button>() : null;
        }

        private SatelliteLinkVisual GetLink(ApproachStep step)
        {
            if (step == null || string.IsNullOrEmpty(step.satelliteLinkId)) return null;

            var tut = TutorialObjectRegistry.Get(step.satelliteLinkId);
            return tut != null ? tut.GetComponent<SatelliteLinkVisual>() : null;
        }

        private void SetObject(string id, bool active)
        {
            if (string.IsNullOrWhiteSpace(id)) return;

            var o = TutorialObjectRegistry.Get(id);
            if (o != null) o.gameObject.SetActive(active);
        }

        private void SetObjects(List<string> ids, bool active)
        {
            if (ids == null) return;
            foreach (var id in ids)
                SetObject(id, active);
        }

        private void ToggleObjects(List<string> ids, bool active)
        {
            SetObjects(ids, active);
        }

        // =========================================================
        // RESET / FAST FORWARD
        // =========================================================

        public override void ResetAction(TutorialContext context)
        {
            var ctx = context != null ? context : cachedContext;
            var runner = ctx != null ? ctx.CoroutineRunner : null;
            if (runner != null)
            {
                if (popRoutine != null) runner.StopCoroutine(popRoutine);
                if (stepRoutine != null) runner.StopCoroutine(stepRoutine);
                if (waitRoutine != null) runner.StopCoroutine(waitRoutine);
            }
            popRoutine = null;
            stepRoutine = null;
            waitRoutine = null;
            reverseController = null;

            currentIndex = 0;
            busy = false;
            buttonsShown = false;
            isCompleted = false;
            visitedSteps.Clear();

            // Objects this action hides are assumed to start visible, so bring them back first.
            // (The loop below then re-hides any object that is also in a step's "appear" list.)
            foreach (ApproachStep step in steps)
                SetObjects(step.disableObjectIds, true);

            foreach (ApproachStep step in steps)
            {
                Button b = GetButton(step);
                if (b != null)
                {
                    b.onClick.RemoveAllListeners();
                    b.interactable = false;
                    b.transform.localScale = Vector3.one;
                    b.gameObject.SetActive(false);
                }

                if (step.activateObjects)
                    SetObjects(step.objectIds, false);

                SetObject(step.completedIndicatorId, false);

                SatelliteLinkVisual link = GetLink(step);
                if (link != null) link.ResetVisual();
            }

            onCompleteCallback = null;
        }

        public override void FastForward(TutorialContext context)
        {
            ResetAction(context);
            cachedContext = context != null ? context : cachedContext;
            ResolveCameraTransform();

            // Show the finished state: every step's objects, ticks, and the satellite link.
            foreach (ApproachStep step in steps)
            {
                if (step.activateObjects)
                    SetObjects(step.objectIds, true);

                SetObject(step.completedIndicatorId, true);

                SatelliteLinkVisual link = GetLink(step);
                if (link != null) link.ShowInstant();
            }

            // Final state: everything the steps disable is hidden.
            foreach (ApproachStep step in steps)
                SetObjects(step.disableObjectIds, false);

            // Camera ends at the last step's view if that step doesn't return.
            if (steps.Count > 0)
            {
                ApproachStep last = steps[steps.Count - 1];
                if (!last.returnCamera && !string.IsNullOrEmpty(last.cameraViewId))
                {
                    var viewTut = TutorialObjectRegistry.Get(last.cameraViewId);
                    if (viewTut != null)
                    {
                        if (cameraTransform != null)
                        {
                            cameraTransform.position = viewTut.transform.position;
                            cameraTransform.rotation = viewTut.transform.rotation;
                        }
                        else if (cachedContext != null && cachedContext.Camera != null)
                        {
                            cachedContext.Camera.TransitionTo(
                                viewTut.transform.position,
                                viewTut.transform.eulerAngles,
                                0f,
                                0.01f,
                                Ease.InOutCubic,
                                null);
                        }
                    }
                }
            }

            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);

            isCompleted = true;
            for (int i = 0; i < steps.Count; i++)
            {
                Button b = GetButton(steps[i]);
                if (b != null) b.interactable = true;
            }
        }
    }
}