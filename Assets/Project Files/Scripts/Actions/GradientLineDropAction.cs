using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;

namespace TutorialFramework.Actions
{
    [Serializable]
    public class GradientDropTarget
    {
        [Tooltip("TutorialObject ID of the drop target image (must have a collider).")]
        public string targetImageId;

        [Tooltip("Label shown after this target is successfully hit.")]
        public string labelId;
    }

    /// Scene 09: draws three gradient lines on slide entry, then lets the
    /// user drag the aircraft onto each line's drop target.
    /// Plane snaps to the target's position, holds, then returns.
    [Serializable]
    public class GradientLineDropAction : TutorialAction
    {
        [Header("Line Drawing")]
        public string lineDrawerId;
        public float lineDrawDuration = 1.5f;
        public float holdAfterLinesDrawn = 0.3f;

        [Header("Drop Targets (3)")]
        public List<GradientDropTarget> targets = new List<GradientDropTarget>();

        [Header("Aircraft")]
        public string aircraftId;
        public string aircraftStartId;

        [Header("Drag Settings")]
        public float snapDuration = 0.25f;
        public float holdAtTargetDuration = 2.5f;
        public float returnDuration = 0.4f;

        [Header("Instruction")]
        [TextArea(1, 3)]
        public string instructionText = "Drag the aircraft onto each gradient line.";

        [Header("Success Toggles")]
        public List<string> objectsToEnableOnSuccess = new List<string>();
        public List<string> objectsToDisableOnSuccess = new List<string>();

        private Action onCompleteCallback;
        private TutorialContext cachedContext;
        private MultiLineDrawer lineDrawer;
        private MultiDropDragger dragger;
        private GameObject aircraft;
        private Transform startTransform;
        private readonly List<Transform> targetTransforms = new List<Transform>();
        private readonly List<GameObject> rewardObjects = new List<GameObject>();

        public override void Execute(TutorialContext context, Action onComplete)
        {
            onCompleteCallback = onComplete;
            cachedContext = context;

            if (!string.IsNullOrEmpty(instructionText) && context.UI != null)
                context.UI.SetActionInstruction(instructionText, ActionInstructionType.Drag);

            // Hide all labels at start
            foreach (var t in targets)
            {
                if (string.IsNullOrEmpty(t.labelId)) continue;
                var lbl = TutorialObjectRegistry.Get(t.labelId);
                if (lbl != null) lbl.gameObject.SetActive(false);
            }

            // Resolve line drawer
            var drawerTut = TutorialObjectRegistry.Get(lineDrawerId);
            if (drawerTut != null)
            {
                lineDrawer = drawerTut.GetComponent<MultiLineDrawer>();
                if (lineDrawer != null)
                {
                    lineDrawer.drawDuration = lineDrawDuration;
                    lineDrawer.HideAllLines();
                }
            }

            // Resolve aircraft + start
            var aircraftTut = TutorialObjectRegistry.Get(aircraftId);
            var startTut = TutorialObjectRegistry.Get(aircraftStartId);
            if (aircraftTut == null || startTut == null)
            {
                Debug.LogError("[GradientLineDropAction] Missing aircraft or start.");
                onComplete?.Invoke();
                return;
            }

            aircraft = aircraftTut.gameObject;
            startTransform = startTut.transform;

            // Resolve drop targets
            targetTransforms.Clear();
            rewardObjects.Clear();

            for (int i = 0; i < targets.Count; i++)
            {
                var targetTut = TutorialObjectRegistry.Get(targets[i].targetImageId);
                targetTransforms.Add(targetTut != null ? targetTut.transform : null);

                var labelTut = TutorialObjectRegistry.Get(targets[i].labelId);
                rewardObjects.Add(labelTut != null ? labelTut.gameObject : null);
            }

            // Configure the existing dragger
            dragger = aircraft.GetComponent<MultiDropDragger>();
            if (dragger == null) dragger = aircraft.gameObject.AddComponent<MultiDropDragger>();

            dragger.OnAllTargetsHit = HandleAllTargetsHit;

            dragger.Configure(
                startTransform,
                targetTransforms.ToArray(),
                rewardObjects.ToArray(),
                snapDuration,
                returnDuration,
                holdAtTargetDuration);

            // Disable dragging until the lines finish drawing
            dragger.enabled = false;

            if (lineDrawer != null)
                lineDrawer.DrawAll(HandleLinesDrawn);
            else
                HandleLinesDrawn();
        }

        private void HandleLinesDrawn()
        {
            if (cachedContext != null && cachedContext.CoroutineRunner != null)
                cachedContext.CoroutineRunner.StartCoroutine(HoldThenEnableDrag());
            else
                dragger.enabled = true;
        }

        private IEnumerator HoldThenEnableDrag()
        {
            if (holdAfterLinesDrawn > 0f)
                yield return new WaitForSeconds(holdAfterLinesDrawn);

            if (dragger != null) dragger.enabled = true;
        }

        private void HandleAllTargetsHit()
        {
            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);

            var cb = onCompleteCallback;
            onCompleteCallback = null;
            cb?.Invoke();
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
            if (lineDrawer != null) lineDrawer.Teardown();
            if (dragger != null) dragger.Teardown();

            foreach (var t in targets)
            {
                if (string.IsNullOrEmpty(t.labelId)) continue;
                var lbl = TutorialObjectRegistry.Get(t.labelId);
                if (lbl != null) lbl.gameObject.SetActive(false);
            }

            onCompleteCallback = null;
        }

        public override void FastForward(TutorialContext context)
        {
            ResetAction(context);

            if (lineDrawer != null) lineDrawer.ShowAllInstantly();

            foreach (var t in targets)
            {
                if (string.IsNullOrEmpty(t.labelId)) continue;
                var lbl = TutorialObjectRegistry.Get(t.labelId);
                if (lbl != null) lbl.gameObject.SetActive(true);
            }

            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);
        }
    }
}