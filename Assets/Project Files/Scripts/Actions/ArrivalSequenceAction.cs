using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;

namespace TutorialFramework.Actions
{
    [Serializable]
    public class SegmentStep
    {
        [Tooltip("Button that triggers this segment.")]
        public string buttonId;

        [Tooltip("Animator state name to play on the aircraft when this button is pressed.")]
        public string animatorStateName;

        [Tooltip("TutorialObject id of the camera view to move to BEFORE the aircraft animates. Leave empty to keep the camera where it is.")]
        public string cameraViewId;

        [Tooltip("Camera transition time for this segment. 0 = use the action's Camera Transition Duration.")]
        public float cameraTransitionDuration = 0f;
    }

    /// Scene 02 mechanic:
    ///   Start button -> aircraft plays start_anim (moves to IAF) -> camera A
    ///   -> arrow draws a circle -> label appears -> camera B -> UI image -> camera C
    ///   -> ALL flight path lines are drawn (FlightPathRenderer, one after another)
    ///   -> four buttons appear in sequence, each plays its own animator state
    ///      (second_anim, third_anim, fourth_anim, fifth_anim).
    ///      Each animation starts where the previous one ended.
    [Serializable]
    public class ArrivalSequenceAction : TutorialAction
    {
        [Header("Aircraft")]
        public string aircraftId;

        [Header("Trigger")]
        public string startButtonId;
        [Tooltip("Animator state that flies the aircraft from start to IAF.")]
        public string startAnimState = "start_anim";

        [Header("Arrow + Circle")]
        public string arrowObjectId;
        public string circleLineId;
        [Tooltip("Overrides CircleDrawer.radius at runtime. Set to 0 to use the value on the CircleDrawer itself.")]
        public float circleRadius = 5f;
        [Tooltip("Overrides CircleDrawer.drawDuration at runtime. Set to 0 to use the value on the CircleDrawer itself.")]
        public float circleDrawDuration = 2f;

        [Header("After Circle")]
        public string labelObjectId;
        public string uiImageId;

        [Header("Camera Views")]
        public string viewAId;
        public string viewBId;
        public string viewCId;
        public float cameraTransitionDuration = 1.2f;

        [Header("Segment Buttons (fixed order - 4 entries)")]
        public List<SegmentStep> segments = new List<SegmentStep>();

        [Header("Flight Path Renderer")]
        [Tooltip("TutorialObject id of the FlightPathRenderer. All lines are drawn after the camera reaches View C. " +
                 "On the renderer: Auto Build On Start = OFF, Auto Move Aircraft On Build = OFF, Aircraft field empty.")]
        public string flightPathRendererId;

        [Header("Timing")]
        public float holdBeforeArrow = 0.3f;
        public float holdAfterLabel = 1.5f;
        [Tooltip("Seconds the camera stays at View B (with the UI image visible) before moving to View C.")]
        public float holdAtViewB = 3f;
        public float holdAfterLines = 0.3f;
        public float holdAfterAllSegments = 0.5f;
        public float postAnimationDelay = 0.2f;
        [Tooltip("Short pause after the camera arrives at a segment's view, before the aircraft starts animating.")]
        public float holdAfterSegmentCamera = 0.3f;

        [Header("Instruction")]
        [TextArea(1, 3)]
        public string instructionText = "Watch the arrival, then step through each segment.";

        [Header("Success Toggles")]
        public List<string> objectsToEnableOnSuccess = new List<string>();
        public List<string> objectsToDisableOnSuccess = new List<string>();

        // runtime
        private Action onCompleteCallback;
        private TutorialContext cachedContext;
        private Animator aircraftAnimator;
        private CircleDrawer circleDrawer;
        private int currentSegmentIndex;
        private bool sequenceStarted;
        private GameObject arrowObj;
        private GameObject labelObj;
        private GameObject uiImageObj;
        private FlightPathRenderer flightPathRenderer;
        private Coroutine sequenceCoroutine;
        private Coroutine segmentCoroutine;
        private readonly List<Button> segmentButtons = new List<Button>();

        public override void Execute(TutorialContext context, Action onComplete)
        {
            onCompleteCallback = onComplete;
            cachedContext = context;
            sequenceStarted = false;
            currentSegmentIndex = 0;

            if (!string.IsNullOrEmpty(instructionText) && context.UI != null)
                context.UI.SetActionInstruction(instructionText, ActionInstructionType.GenericAction);

            var aircraftTut = TutorialObjectRegistry.Get(aircraftId);
            var arrowTut = TutorialObjectRegistry.Get(arrowObjectId);
            var circleTut = TutorialObjectRegistry.Get(circleLineId);
            var labelTut = TutorialObjectRegistry.Get(labelObjectId);
            var uiTut = TutorialObjectRegistry.Get(uiImageId);
            var startBtnTut = TutorialObjectRegistry.Get(startButtonId);

            if (aircraftTut == null || startBtnTut == null)
            {
                Debug.LogError("[ArrivalSequenceAction] Missing aircraft or start button.");
                onComplete?.Invoke();
                return;
            }

            aircraftAnimator = aircraftTut.GetComponent<Animator>();
            if (aircraftAnimator == null)
            {
                Debug.LogError("[ArrivalSequenceAction] Aircraft has no Animator.");
                onComplete?.Invoke();
                return;
            }

            arrowObj = arrowTut != null ? arrowTut.gameObject : null;
            labelObj = labelTut != null ? labelTut.gameObject : null;
            uiImageObj = uiTut != null ? uiTut.gameObject : null;

            if (circleTut != null)
            {
                circleDrawer = circleTut.GetComponent<CircleDrawer>();
                if (circleDrawer == null) circleDrawer = circleTut.gameObject.AddComponent<CircleDrawer>();
                // Values <= 0 mean "keep whatever is set on the CircleDrawer component".
                if (circleRadius > 0f) circleDrawer.radius = circleRadius;
                if (circleDrawDuration > 0f) circleDrawer.drawDuration = circleDrawDuration;
            }

            // Hide at start
            if (arrowObj != null) arrowObj.SetActive(false);
            if (labelObj != null) labelObj.SetActive(false);
            if (uiImageObj != null) uiImageObj.SetActive(false);
            if (circleDrawer != null) circleDrawer.Clear();

            // No lines until the camera reaches View C.
            ResolveRenderer();
            if (flightPathRenderer != null)
            {
                if (aircraftTut != null) flightPathRenderer.SetAircraft(aircraftTut.gameObject);
                flightPathRenderer.ClearPath();
            }

            PrepareSegmentButtons();

            var startBtn = startBtnTut.GetComponent<Button>();
            if (startBtn != null)
            {
                startBtn.onClick.RemoveAllListeners();
                startBtn.interactable = true;
                startBtn.onClick.AddListener(HandleStartClicked);
            }
        }

        private void ResolveRenderer()
        {
            if (flightPathRenderer != null) return;
            if (!string.IsNullOrEmpty(flightPathRendererId))
            {
                var fprTut = TutorialObjectRegistry.Get(flightPathRendererId);
                if (fprTut != null)
                    flightPathRenderer = fprTut.GetComponent<FlightPathRenderer>();
            }
            if (flightPathRenderer == null)
            {
                flightPathRenderer = UnityEngine.Object.FindFirstObjectByType<FlightPathRenderer>();
            }
        }

        private void PrepareSegmentButtons()
        {
            segmentButtons.Clear();

            for (int i = 0; i < segments.Count; i++)
            {
                var seg = segments[i];
                var btnTut = TutorialObjectRegistry.Get(seg.buttonId);
                Button btn = btnTut != null ? btnTut.GetComponent<Button>() : null;
                segmentButtons.Add(btn);

                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.gameObject.SetActive(false);
                }
            }
        }

        private void HandleStartClicked()
        {
            if (sequenceStarted) return;
            sequenceStarted = true;

            if (cachedContext != null && cachedContext.CoroutineRunner != null)
                sequenceCoroutine = cachedContext.CoroutineRunner.StartCoroutine(SequenceRoutine());
        }

        private IEnumerator SequenceRoutine()
        {
            var startBtnTut = TutorialObjectRegistry.Get(startButtonId);
            if (startBtnTut != null)
            {
                var b = startBtnTut.GetComponent<Button>();
                if (b != null) b.interactable = false;
            }

            // 1. Play start_anim (aircraft flies to IAF via Animation Clip). Rebind to reset to start pose.
            if (aircraftAnimator != null) aircraftAnimator.enabled = true;
            yield return PlayAircraftAnimation(startAnimState, true);

            // 2. Camera to View A
            yield return MoveCameraTo(viewAId);

            // 3. Wait, show arrow
            if (holdBeforeArrow > 0f) yield return new WaitForSeconds(holdBeforeArrow);
            if (arrowObj != null) arrowObj.SetActive(true);

            // 4. Draw circle
            if (circleDrawer != null)
            {
                bool circleDone = false;
                circleDrawer.Draw(() => circleDone = true);
                while (!circleDone) yield return null;
            }

            // 5. Show label + wait
            if (labelObj != null) labelObj.SetActive(true);
            if (holdAfterLabel > 0f) yield return new WaitForSeconds(holdAfterLabel);

            // 6. Camera to View B
            yield return MoveCameraTo(viewBId);

            // 7. Show UI image
            if (uiImageObj != null) uiImageObj.SetActive(true);
            if (holdAtViewB > 0f) yield return new WaitForSeconds(holdAtViewB);

            // 8. Camera to View C
            yield return MoveCameraTo(viewCId);

            // 9. Draw ALL flight path lines (renderer animates them one after another)
            if (flightPathRenderer != null)
            {
                bool pathDone = false;
                flightPathRenderer.BuildPath(() => pathDone = true, false);
                while (!pathDone) yield return null;

                if (holdAfterLines > 0f) yield return new WaitForSeconds(holdAfterLines);
            }
            else if (!string.IsNullOrEmpty(flightPathRendererId))
            {
                Debug.LogWarning("[ArrivalSequenceAction] flightPathRendererId set but no FlightPathRenderer found.");
            }

            // 10. Enable first button only
            currentSegmentIndex = 0;
            EnableOnlyButton(currentSegmentIndex);

            while (currentSegmentIndex < segments.Count)
                yield return null;

            if (holdAfterAllSegments > 0f) yield return new WaitForSeconds(holdAfterAllSegments);

            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);

            sequenceCoroutine = null;

            var cb = onCompleteCallback;
            onCompleteCallback = null;
            cb?.Invoke();
        }

        /// rebind = true resets the Animator to its default pose first (use only for the first animation).
        /// Segment animations must NOT rebind, so each one continues from where the previous ended.
        private IEnumerator PlayAircraftAnimation(string stateName, bool rebind)
        {
            if (string.IsNullOrEmpty(stateName))
            {
                Debug.LogWarning("[ArrivalSequenceAction] Empty animator state name; skipping.");
                yield break;
            }

            if (aircraftAnimator == null) yield break;

            if (rebind) aircraftAnimator.Rebind();
            aircraftAnimator.Play(stateName, 0, 0f);
            aircraftAnimator.Update(0f);

            yield return null;

            var stateInfo = aircraftAnimator.GetCurrentAnimatorStateInfo(0);
            float waitTime = stateInfo.length;
            float speed = Mathf.Max(0.01f, aircraftAnimator.speed);
            if (waitTime > 0f)
                yield return new WaitForSeconds(waitTime / speed);

            if (postAnimationDelay > 0f)
                yield return new WaitForSeconds(postAnimationDelay);
        }

        private IEnumerator MoveCameraTo(string viewId, float durationOverride = 0f)
        {
            if (string.IsNullOrEmpty(viewId))
            {
                Debug.LogWarning("[ArrivalSequenceAction] Camera view id is empty; camera not moved.");
                yield break;
            }

            if (cachedContext == null || cachedContext.Camera == null)
            {
                Debug.LogWarning("[ArrivalSequenceAction] No camera in context; camera not moved.");
                yield break;
            }

            var viewTut = TutorialObjectRegistry.Get(viewId);
            if (viewTut == null)
            {
                Debug.LogWarning("[ArrivalSequenceAction] No TutorialObject registered with id '" + viewId + "'; camera not moved.");
                yield break;
            }

            bool done = false;
            cachedContext.Camera.TransitionTo(
                viewTut.transform.position,
                viewTut.transform.eulerAngles,
                0f,
                durationOverride > 0f ? durationOverride : cameraTransitionDuration,
                Ease.InOutCubic,
                () => done = true);

            while (!done) yield return null;
        }

        private void EnableOnlyButton(int index)
        {
            for (int i = 0; i < segmentButtons.Count; i++)
            {
                var btn = segmentButtons[i];
                if (btn == null) continue;

                if (i == index)
                {
                    btn.gameObject.SetActive(true);
                    btn.interactable = true;
                    int captured = i;
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => HandleSegmentButtonClicked(captured));
                }
                else if (i < index)
                {
                    btn.gameObject.SetActive(true);
                    btn.interactable = false;
                }
                else
                {
                    btn.gameObject.SetActive(false);
                }
            }
        }

        private void HandleSegmentButtonClicked(int index)
        {
            if (index != currentSegmentIndex) return;
            if (cachedContext == null || cachedContext.CoroutineRunner == null) return;

            segmentCoroutine = cachedContext.CoroutineRunner.StartCoroutine(PlaySegmentThenAdvance(index));
        }

        private IEnumerator PlaySegmentThenAdvance(int index)
        {
            if (index < 0 || index >= segments.Count) yield break;

            // disable the button immediately so double-clicks don't double-fire
            var btn = index < segmentButtons.Count ? segmentButtons[index] : null;
            if (btn != null) btn.interactable = false;

            // 1. Camera first (if this segment has a view assigned)
            var seg = segments[index];
            if (!string.IsNullOrEmpty(seg.cameraViewId))
            {
                yield return MoveCameraTo(seg.cameraViewId, seg.cameraTransitionDuration);
                if (holdAfterSegmentCamera > 0f)
                    yield return new WaitForSeconds(holdAfterSegmentCamera);
            }

            // 2. Aircraft movement:
            // Segment 0 (Initial Approach: IAF to IF) uses Animation Clip.
            // Segments 1, 2, 3 (Intermediate, Final, Missed) use script spline follower.
            ResolveRenderer();
            if (index == 0 || flightPathRenderer == null || index >= flightPathRenderer.SegmentCount)
            {
                if (aircraftAnimator != null) aircraftAnimator.enabled = true;
                yield return PlayAircraftAnimation(seg.animatorStateName, false);
            }
            else
            {
                if (aircraftAnimator != null) aircraftAnimator.enabled = false;
                bool segDone = false;
                flightPathRenderer.FlySegment(index, 0f, () => segDone = true);
                while (!segDone) yield return null;
            }

            segmentCoroutine = null;
            AdvanceSegment();
        }

        private void AdvanceSegment()
        {
            currentSegmentIndex++;

            if (currentSegmentIndex >= segments.Count)
            {
                for (int i = 0; i < segmentButtons.Count; i++)
                {
                    var b = segmentButtons[i];
                    if (b != null)
                    {
                        b.gameObject.SetActive(true);
                        b.interactable = true;
                        int captured = i;
                        b.onClick.RemoveAllListeners();
                        b.onClick.AddListener(() => HandleReplayButtonClicked(captured));
                    }
                }
                return;
            }

            EnableOnlyButton(currentSegmentIndex);
        }

        private void HandleReplayButtonClicked(int index)
        {
            if (cachedContext == null || cachedContext.CoroutineRunner == null) return;
            if (segmentCoroutine != null) return;

            segmentCoroutine = cachedContext.CoroutineRunner.StartCoroutine(PlayReplaySegment(index));
        }

        private IEnumerator PlayReplaySegment(int index)
        {
            if (index < 0 || index >= segments.Count) yield break;
            var seg = segments[index];

            if (!string.IsNullOrEmpty(seg.cameraViewId))
            {
                yield return MoveCameraTo(seg.cameraViewId, seg.cameraTransitionDuration);
                if (holdAfterSegmentCamera > 0f)
                    yield return new WaitForSeconds(holdAfterSegmentCamera);
            }

            ResolveRenderer();
            if (index == 0 || flightPathRenderer == null || index >= flightPathRenderer.SegmentCount)
            {
                if (aircraftAnimator != null) aircraftAnimator.enabled = true;
                yield return PlayAircraftAnimation(seg.animatorStateName, false);
            }
            else
            {
                if (aircraftAnimator != null) aircraftAnimator.enabled = false;
                bool segDone = false;
                flightPathRenderer.FlySegment(index, 0f, () => segDone = true);
                while (!segDone) yield return null;
            }
            segmentCoroutine = null;
        }

        private void ToggleObjects(List<string> ids, bool active)
        {
            if (ids == null) return;
            foreach (var id in ids)
            {
                if (string.IsNullOrWhiteSpace(id)) continue;
                var o = TutorialObjectRegistry.Get(id);
                if (o != null) o.gameObject.SetActive(active);
            }
        }

        public override void ResetAction(TutorialContext context)
        {
            // Stop any running sequence so it can't keep going after a reset.
            var ctx = context != null ? context : cachedContext;
            var runner = ctx != null ? ctx.CoroutineRunner : null;
            if (runner != null)
            {
                if (sequenceCoroutine != null) runner.StopCoroutine(sequenceCoroutine);
                if (segmentCoroutine != null) runner.StopCoroutine(segmentCoroutine);
            }
            sequenceCoroutine = null;
            segmentCoroutine = null;

            sequenceStarted = false;
            currentSegmentIndex = 0;

            if (circleDrawer != null) circleDrawer.Clear();

            ResolveRenderer();
            if (flightPathRenderer != null)
            {
                flightPathRenderer.StopAircraftMovement();
                flightPathRenderer.ClearPath();
            }

            foreach (var b in segmentButtons)
            {
                if (b != null)
                {
                    b.onClick.RemoveAllListeners();
                    b.gameObject.SetActive(false);
                }
            }
            segmentButtons.Clear();

            onCompleteCallback = null;
        }

        public override void FastForward(TutorialContext context)
        {
            ResetAction(context);

            // Show the full path instantly.
            ResolveRenderer();
            if (flightPathRenderer != null) flightPathRenderer.BuildPath(null, true);

            // Snap the aircraft to the end of the last animation.
            var aircraftTut = TutorialObjectRegistry.Get(aircraftId);
            var anim = aircraftTut != null ? aircraftTut.GetComponent<Animator>() : null;
            if (anim != null && segments.Count > 0)
            {
                string lastState = segments[segments.Count - 1].animatorStateName;
                if (!string.IsNullOrEmpty(lastState))
                {
                    anim.Play(lastState, 0, 1f);
                    anim.Update(0f);
                }
            }

            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);
        }
    }
}