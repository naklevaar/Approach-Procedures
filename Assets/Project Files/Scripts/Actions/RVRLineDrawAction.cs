using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;

namespace TutorialFramework.Actions
{
    /// User clicks a trigger button -> the RVR line draws progressively
    /// from start to end -> a label appears -> action completes.
    [Serializable]
    public class RVRLineDrawAction : TutorialAction
    {
        [Header("Trigger")]
        public string triggerButtonId;

        [Header("Line")]
        public string lineObjectId;      // must have RVRLineDrawer + LineRenderer
        public string startPointId;
        public string endPointId;
        public float drawDuration = 1.5f;

        [Header("Label & Counter")]
        [Tooltip("Optional. Appears and counts up as the line is drawn.")]
        public string labelObjectId;
        [Tooltip("Final RVR distance in meters (e.g. 500).")]
        public int targetRvrMeters = 500;
        [Tooltip("Format string for the label (e.g. 'RVR {0}m').")]
        public string rvrFormat = "RVR {0}m";

        [Header("Instruction")]
        [TextArea(1, 3)]
        public string instructionText = "Press the button to draw the RVR.";

        [Header("Success Toggles")]
        public List<string> objectsToEnableOnSuccess = new List<string>();
        public List<string> objectsToDisableOnSuccess = new List<string>();

        private Action onCompleteCallback;
        private RVRLineDrawer drawer;
        private Button triggerButton;
        private UnityEngine.Events.UnityAction cachedClickHandler;
        private TMPro.TMP_Text cachedLabelTmp;

        public override void Execute(TutorialContext context, Action onComplete)
        {
            onCompleteCallback = onComplete;
            cachedLabelTmp = null;

            if (!string.IsNullOrEmpty(instructionText) && context.UI != null)
                context.UI.SetActionInstruction(instructionText, ActionInstructionType.Touch);

            var lineObj = TutorialObjectRegistry.Get(lineObjectId);
            var startObj = TutorialObjectRegistry.Get(startPointId);
            var endObj = TutorialObjectRegistry.Get(endPointId);
            var trigObj = TutorialObjectRegistry.Get(triggerButtonId);

            if (lineObj == null || startObj == null || endObj == null || trigObj == null)
            {
                Debug.LogError("[RVRLineDrawAction] Missing one of: line, startPoint, endPoint, triggerButton.");
                onComplete?.Invoke();
                return;
            }

            // Setup drawer
            drawer = lineObj.GetComponent<RVRLineDrawer>();
            if (drawer == null) drawer = lineObj.gameObject.AddComponent<RVRLineDrawer>();

            drawer.drawDuration = drawDuration;
            drawer.Configure(startObj.transform, endObj.transform);
            drawer.Clear();

            // Cache and hide label at start
            if (!string.IsNullOrEmpty(labelObjectId))
            {
                var lbl = TutorialObjectRegistry.Get(labelObjectId);
                if (lbl != null)
                {
                    cachedLabelTmp = lbl.GetComponentInChildren<TMPro.TMP_Text>(true);
                    lbl.gameObject.SetActive(false);
                }
            }

            // Wire trigger button
            triggerButton = trigObj.GetComponent<Button>();
            if (triggerButton != null)
            {
                triggerButton.gameObject.SetActive(true);
                triggerButton.onClick.RemoveAllListeners();
                triggerButton.interactable = true;
                cachedClickHandler = HandleButtonClick;
                triggerButton.onClick.AddListener(cachedClickHandler);
            }
        }

        private void HandleButtonClick()
        {
            if (drawer == null) return;

            // Hide trigger button immediately upon click
            if (triggerButton != null)
            {
                triggerButton.interactable = false;
                triggerButton.gameObject.SetActive(false);
            }

            // Reveal label and start counter from 0
            if (!string.IsNullOrEmpty(labelObjectId))
            {
                var lbl = TutorialObjectRegistry.Get(labelObjectId);
                if (lbl != null)
                {
                    if (cachedLabelTmp == null)
                        cachedLabelTmp = lbl.GetComponentInChildren<TMPro.TMP_Text>(true);

                    if (cachedLabelTmp != null)
                        cachedLabelTmp.text = string.Format(rvrFormat, 0);

                    lbl.gameObject.SetActive(true);
                }
            }

            // Wire progress callback to count up from 0 to targetRvrMeters
            drawer.OnDrawProgress = (p) =>
            {
                if (cachedLabelTmp != null)
                {
                    int currentMeters = Mathf.RoundToInt(p * targetRvrMeters);
                    cachedLabelTmp.text = string.Format(rvrFormat, currentMeters);
                }
            };

            drawer.Draw(HandleLineDrawn);
        }

        private void HandleLineDrawn()
        {
            if (cachedLabelTmp != null)
            {
                cachedLabelTmp.text = string.Format(rvrFormat, targetRvrMeters);
            }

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
            if (triggerButton != null)
            {
                if (cachedClickHandler != null)
                    triggerButton.onClick.RemoveListener(cachedClickHandler);

                triggerButton.gameObject.SetActive(true);
                triggerButton.interactable = true;
                cachedClickHandler = null;
            }

            if (drawer != null)
            {
                drawer.Clear();
                drawer = null;
            }

            if (!string.IsNullOrEmpty(labelObjectId))
            {
                var lbl = TutorialObjectRegistry.Get(labelObjectId);
                if (lbl != null)
                {
                    if (cachedLabelTmp != null)
                        cachedLabelTmp.text = string.Format(rvrFormat, targetRvrMeters);
                    lbl.gameObject.SetActive(false);
                }
            }

            cachedLabelTmp = null;
            onCompleteCallback = null;
        }

        public override void FastForward(TutorialContext context)
        {
            if (triggerButton != null)
            {
                triggerButton.interactable = false;
                triggerButton.gameObject.SetActive(false);
            }

            if (drawer != null) drawer.ShowInstant();

            if (!string.IsNullOrEmpty(labelObjectId))
            {
                var lbl = TutorialObjectRegistry.Get(labelObjectId);
                if (lbl != null)
                {
                    var tmp = lbl.GetComponentInChildren<TMPro.TMP_Text>(true);
                    if (tmp != null)
                        tmp.text = string.Format(rvrFormat, targetRvrMeters);
                    lbl.gameObject.SetActive(true);
                }
            }

            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);
        }
    }
}