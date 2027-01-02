using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;

namespace TutorialFramework.Actions
{
    /// Scene 13: user clicks a button ->
    ///   two VOR dotted lines draw up and meet at the waypoint,
    ///   then a solid path draws from the aircraft through the waypoint to the runway.
    [Serializable]
    public class MultiLineSequenceAction : TutorialAction
    {
        [Header("Trigger Button")]
        public string triggerButtonId;

        [Header("Markers")]
        public string vorAnchor1Id;
        public string vorAnchor2Id;
        public string waypointAnchorId;
        public string aircraftAnchorId;
        public string runwayAnchorId;

        [Header("Line Objects (each must have a LineRenderer)")]
        public string vorLine1Id;
        public string vorLine2Id;
        public string pathLineId;

        [Header("Timing")]
        public float vorLineDrawDuration = 1.2f;
        public float holdAfterVorLines = 0.3f;
        public float pathLegOneDuration = 1.0f;
        public float pathLegTwoDuration = 1.0f;

        [Header("Instruction")]
        [TextArea(1, 3)]
        public string instructionText = "Press the button to plot the RNAV waypoint and flight path.";

        [Header("Success Toggles")]
        public List<string> objectsToEnableOnSuccess = new List<string>();
        public List<string> objectsToDisableOnSuccess = new List<string>();

        private Action onCompleteCallback;
        private MultiLineSequenceDrawer drawer;
        private Button triggerButton;
        private UnityEngine.Events.UnityAction cachedClickHandler;

        public override void Execute(TutorialContext context, Action onComplete)
        {
            onCompleteCallback = onComplete;

            if (!string.IsNullOrEmpty(instructionText) && context.UI != null)
                context.UI.SetActionInstruction(instructionText, ActionInstructionType.Touch);

            // Find markers
            var vor1 = TutorialObjectRegistry.Get(vorAnchor1Id);
            var vor2 = TutorialObjectRegistry.Get(vorAnchor2Id);
            var wp = TutorialObjectRegistry.Get(waypointAnchorId);
            var ac = TutorialObjectRegistry.Get(aircraftAnchorId);
            var rwy = TutorialObjectRegistry.Get(runwayAnchorId);

            // Find line objects
            var vorLine1Obj = TutorialObjectRegistry.Get(vorLine1Id);
            var vorLine2Obj = TutorialObjectRegistry.Get(vorLine2Id);
            var pathLineObj = TutorialObjectRegistry.Get(pathLineId);

            // Find trigger
            var triggerObj = TutorialObjectRegistry.Get(triggerButtonId);

            if (vor1 == null || vor2 == null || wp == null || ac == null || rwy == null ||
                vorLine1Obj == null || vorLine2Obj == null || pathLineObj == null ||
                triggerObj == null)
            {
                Debug.LogError("[MultiLineSequenceAction] Missing one or more required objects.");
                onComplete?.Invoke();
                return;
            }

            var vorLR1 = vorLine1Obj.GetComponent<LineRenderer>();
            var vorLR2 = vorLine2Obj.GetComponent<LineRenderer>();
            var pathLR = pathLineObj.GetComponent<LineRenderer>();

            if (vorLR1 == null || vorLR2 == null || pathLR == null)
            {
                Debug.LogError("[MultiLineSequenceAction] A line object has no LineRenderer.");
                onComplete?.Invoke();
                return;
            }

            // Add drawer component to the path line object (it's slide-specific, safe to host there)
            drawer = pathLineObj.GetComponent<MultiLineSequenceDrawer>();
            if (drawer == null) drawer = pathLineObj.gameObject.AddComponent<MultiLineSequenceDrawer>();

            drawer.Configure(
                vor1.transform,
                vor2.transform,
                wp.transform,
                ac.transform,
                rwy.transform,
                vorLR1, vorLR2, pathLR);

            drawer.vorLineDrawDuration = vorLineDrawDuration;
            drawer.holdAfterVorLines = holdAfterVorLines;
            drawer.pathLegOneDuration = pathLegOneDuration;
            drawer.pathLegTwoDuration = pathLegTwoDuration;

            // Wire button
            triggerButton = triggerObj.GetComponent<Button>();
            if (triggerButton != null)
            {
                triggerButton.onClick.RemoveAllListeners();
                triggerButton.interactable = true;
                cachedClickHandler = HandleButtonClick;
                triggerButton.onClick.AddListener(cachedClickHandler);
            }

            // Ensure lines hidden at start
            drawer.Teardown();
        }

        private void HandleButtonClick()
        {
            if (triggerButton != null) triggerButton.interactable = false;
            if (drawer != null) drawer.Play(HandleSequenceDone);
        }

        private void HandleSequenceDone()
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
            if (triggerButton != null && cachedClickHandler != null)
            {
                triggerButton.onClick.RemoveListener(cachedClickHandler);
                cachedClickHandler = null;
            }
            if (drawer != null)
            {
                drawer.Teardown();
                drawer = null;
            }
            onCompleteCallback = null;
        }

        public override void FastForward(TutorialContext context)
        {
            if (drawer != null) drawer.Teardown();
            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);
        }
    }
}