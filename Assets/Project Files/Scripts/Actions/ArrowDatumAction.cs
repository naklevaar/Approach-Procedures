using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;

namespace TutorialFramework.Actions
{
    /// Scene 05 mechanic: learner drags an arrowhead onto one of two datum markers
    /// (OCA = lower/MSL, OCH = upper/threshold), then clicks the matching button.
    /// Correct label + correct marker = pass. Mismatch = bounce back and retry.
    [Serializable]
    public class ArrowDatumAction : TutorialAction
    {
        [Header("Scene Objects (TutorialObject IDs)")]
        public string arrowHeadId;
        public string topAnchorId;
        public string shaftObjectId;      // object holding a LineRenderer (optional but recommended)

        [Tooltip("Lower marker (MSL). Button that matches this = OCA.")]
        public string markerOCAId;
        [Tooltip("Upper marker (threshold). Button that matches this = OCH.")]
        public string markerOCHId;

        [Header("UI Buttons (TutorialObject IDs of Buttons)")]
        public string ocaButtonId;
        public string ochButtonId;

        [Header("Drag & Snap")]
        public float snapRadius = 2f;
        public float minY = -50f;
        public float maxY = 50f;
        public float minX = -50f;
        public float maxX = 50f;

        [Header("Behaviour")]
        [Tooltip("If true, a wrong button click bounces the arrow back to start for a clean retry.")]
        public bool bounceBackOnWrong = true;

        [Header("Instruction")]
        [TextArea(1, 3)]
        public string instructionText = "Drag the arrow to a datum, then declare whether it is OCA or OCH.";

        [TextArea(1, 3)]
        public string wrongHintText = "That's not the right label for where the arrow sits. Try again.";

        [Header("Objects To Toggle On Success")]
        public List<string> objectsToEnableOnSuccess = new List<string>();
        public List<string> objectsToDisableOnSuccess = new List<string>();

        // runtime
        private Action onCompleteCallback;
        private ArrowDatumDragger dragger;
        private Button ocaBtn;
        private Button ochBtn;
        private TutorialObject arrowHeadObj;
        private TutorialObject shaftObj;
        private TutorialUIManager cachedUI;
        private bool awaitingButtonClick;
        private bool arrowsShown;

        public override void Execute(TutorialContext context, Action onComplete)
        {
            onCompleteCallback = onComplete;
            awaitingButtonClick = false;
            arrowsShown = false;
            cachedUI = context != null ? context.UI : null;

            if (!string.IsNullOrEmpty(instructionText) && cachedUI != null)
                cachedUI.SetActionInstruction(instructionText, ActionInstructionType.Drag);

            arrowHeadObj = TutorialObjectRegistry.Get(arrowHeadId);
            shaftObj = TutorialObjectRegistry.Get(shaftObjectId);
            var topAnchor = TutorialObjectRegistry.Get(topAnchorId);
            var markerOCA = TutorialObjectRegistry.Get(markerOCAId);
            var markerOCH = TutorialObjectRegistry.Get(markerOCHId);

            if (arrowHeadObj == null || topAnchor == null || markerOCA == null || markerOCH == null)
            {
                Debug.LogError("[ArrowDatumAction] Missing one of: arrowHead, topAnchor, markerOCA, markerOCH.");
                onComplete?.Invoke();
                return;
            }

            // Buttons: initially interactable but hidden is designer's choice — we only gate interactability
            SetupButton(ocaButtonId, out ocaBtn, HandleOCAClicked);
            SetupButton(ochButtonId, out ochBtn, HandleOCHClicked);
            SetButtonInteractable(ocaBtn, false);
            SetButtonInteractable(ochBtn, false);

            // Set up shaft (LineRenderer) — clear it initially
            LineRenderer line = null;
            if (shaftObj != null)
            {
                line = shaftObj.GetComponent<LineRenderer>();
                if (line != null) line.positionCount = 0;
            }

            // Show arrowhead + configure dragger
            arrowHeadObj.gameObject.SetActive(true);

            dragger = arrowHeadObj.GetComponent<ArrowDatumDragger>();
            if (dragger == null)
                dragger = arrowHeadObj.gameObject.AddComponent<ArrowDatumDragger>();

            dragger.OnSnappedToMarker = HandleSnappedToMarker;
            dragger.OnReleasedFar = HandleReleasedFar;
            dragger.Configure(
                topAnchor.transform,
                shaftObj != null ? shaftObj.transform : null,
                line,
                markerOCA.transform,
                markerOCH.transform,
                snapRadius,
                minY, maxY, minX, maxX
            );

            arrowsShown = true;
        }

        private void SetupButton(string id, out Button btn, UnityEngine.Events.UnityAction onClick)
        {
            btn = null;
            if (string.IsNullOrEmpty(id)) return;

            var obj = TutorialObjectRegistry.Get(id);
            if (obj == null) return;

            btn = obj.GetComponent<Button>();
            if (btn == null) return;

            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(onClick);
        }

        private void SetButtonInteractable(Button btn, bool state)
        {
            if (btn != null) btn.interactable = state;
        }

        private void HandleSnappedToMarker(int markerIndex)
        {
            awaitingButtonClick = true;
            SetButtonInteractable(ocaBtn, true);
            SetButtonInteractable(ochBtn, true);
        }

        private void HandleReleasedFar()
        {
            // Nothing — arrow stays where dropped so the user can nudge it.
            // Snap radius tuning decides how forgiving this is.
        }

        private void HandleOCAClicked() => ValidateButton(expectedMarker: 0, label: "OCA");
        private void HandleOCHClicked() => ValidateButton(expectedMarker: 1, label: "OCH");

        private void ValidateButton(int expectedMarker, string label)
        {
            if (!awaitingButtonClick || dragger == null) return;

            int actual = dragger.CurrentMarkerIndex;
            if (actual < 0) return;

            if (actual == expectedMarker)
            {
                awaitingButtonClick = false;
                SetButtonInteractable(ocaBtn, false);
                SetButtonInteractable(ochBtn, false);
                FinishSuccess();
            }
            else
            {
                awaitingButtonClick = false;
                SetButtonInteractable(ocaBtn, false);
                SetButtonInteractable(ochBtn, false);

                if (cachedUI != null && !string.IsNullOrEmpty(wrongHintText))
                    cachedUI.SetActionInstruction(wrongHintText, ActionInstructionType.Drag);

                if (bounceBackOnWrong && dragger != null)
                {
                    dragger.BounceBack(() =>
                    {
                        if (cachedUI != null && !string.IsNullOrEmpty(instructionText))
                            cachedUI.SetActionInstruction(instructionText, ActionInstructionType.Drag);
                    });
                }
            }
        }

        private void FinishSuccess()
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
            if (dragger != null)
            {
                dragger.Teardown();
                dragger = null;
            }
            SetButtonInteractable(ocaBtn, false);
            SetButtonInteractable(ochBtn, false);
            awaitingButtonClick = false;
            arrowsShown = false;
        }

        public override void FastForward(TutorialContext context)
        {
            ResetAction(context);
            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);
        }
    }
}