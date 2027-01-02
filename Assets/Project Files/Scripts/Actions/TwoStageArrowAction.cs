using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;

namespace TutorialFramework.Actions
{
    /// <summary>
    /// Controls two independent two-stage arrows (OCA and OCH).
    ///
    /// After the arrow reaches its vertical marker:
    ///   - OCA / OCH buttons appear
    ///   - Correct click -> shows correctImage, hides buttons, completes
    ///   - Wrong click   -> shows wrongImage, buttons stay
    /// </summary>
    [Serializable]
    public class TwoStageArrowAction : TutorialAction
    {
        // =========================================================
        // OCA
        // =========================================================

        [Header("OCA - Arrow 1")]

        public string arrowhead1Id;

        public string startPosition1Id;

        public string topAnchor1Id;

        public string shaft1Id;

        public string horizontalMarker1Id;

        public string verticalMarker1Id;


        // =========================================================
        // OCH
        // =========================================================

        [Header("OCH - Arrow 2")]

        public string arrowhead2Id;

        public string startPosition2Id;

        public string topAnchor2Id;

        public string shaft2Id;

        public string horizontalMarker2Id;

        public string verticalMarker2Id;


        // =========================================================
        // IDENTIFICATION BUTTONS
        // =========================================================

        [Header("Identification Buttons")]

        public string ocaButtonId;

        public string ochButtonId;


        // =========================================================
        // FEEDBACK IMAGES
        // =========================================================

        [Header("Feedback Images")]

        [Tooltip("Shown when the user picks the correct identification button.")]
        public string correctImageId;

        [Tooltip("Shown when the user picks the wrong identification button.")]
        public string wrongImageId;


        // =========================================================
        // AXES
        // =========================================================

        [Header("Movement Axes")]

        public Vector3 horizontalAxis = Vector3.right;

        public Vector3 verticalAxis = Vector3.up;


        // =========================================================
        // SNAP
        // =========================================================

        [Header("Snap Distance")]

        public float horizontalSnapRadius = 0.05f;

        public float verticalSnapRadius = 0.05f;


        // =========================================================
        // BEHAVIOUR
        // =========================================================

        [Header("Behaviour")]

        public bool bounceBackOnMiss = true;


        // =========================================================
        // INSTRUCTION
        // =========================================================

        [Header("Instruction")]

        [TextArea(1, 3)]
        public string instructionText =
            "Drag OCA and OCH horizontally to their markers, then vertically to their final markers.";


        // =========================================================
        // SUCCESS TOGGLES
        // =========================================================

        [Header("Objects To Toggle On Success")]

        public List<string> objectsToEnableOnSuccess = new List<string>();

        public List<string> objectsToDisableOnSuccess = new List<string>();


        // =========================================================
        // SUCCESS TRANSITION (HYBRID)
        // =========================================================

        [Header("Success Feedback Duration (Hybrid)")]
        [Tooltip("Seconds to display the Correct feedback panel on final completion before automatically proceeding if the OK button is not tapped.")]
        public float feedbackDisplayDuration = 2.5f;


        // =========================================================
        // INTERNAL
        // =========================================================

        private Action onCompleteCallback;

        private TwoStageArrowDragger dragger1;

        private TwoStageArrowDragger dragger2;

        private int remaining;

        private TutorialContext currentContext;

        private Coroutine completionCoroutine;

        private GameObject cachedCorrectImageObject;

        private Button correctOkButton;

        private UnityAction okButtonAction;

        private bool isTransitioningToSuccess;


        // =========================================================
        // EXECUTE
        // =========================================================

        public override void Execute(
            TutorialContext context,
            Action onComplete)
        {
            currentContext = context;
            onCompleteCallback = onComplete;

            remaining = 0;
            isTransitioningToSuccess = false;

            if (!string.IsNullOrEmpty(instructionText) &&
                context.UI != null)
            {
                context.UI.SetActionInstruction(
                    instructionText,
                    ActionInstructionType.Drag);
            }


            // -----------------------------------------------------
            // FIND IDENTIFICATION BUTTONS
            // -----------------------------------------------------

            GameObject ocaButtonObject = null;
            GameObject ochButtonObject = null;

            if (!string.IsNullOrEmpty(ocaButtonId))
            {
                var tut = TutorialObjectRegistry.Get(ocaButtonId);
                if (tut != null) ocaButtonObject = tut.gameObject;
            }

            if (!string.IsNullOrEmpty(ochButtonId))
            {
                var tut = TutorialObjectRegistry.Get(ochButtonId);
                if (tut != null) ochButtonObject = tut.gameObject;
            }


            // -----------------------------------------------------
            // FIND FEEDBACK IMAGES
            // -----------------------------------------------------

            GameObject correctImageObject = null;
            GameObject wrongImageObject = null;

            if (!string.IsNullOrEmpty(correctImageId))
            {
                var tut = TutorialObjectRegistry.Get(correctImageId);
                if (tut != null) correctImageObject = tut.gameObject;
            }

            if (!string.IsNullOrEmpty(wrongImageId))
            {
                var tut = TutorialObjectRegistry.Get(wrongImageId);
                if (tut != null) wrongImageObject = tut.gameObject;
            }

            cachedCorrectImageObject = correctImageObject;
            correctOkButton = null;

            if (correctImageObject != null)
            {
                correctOkButton = correctImageObject.GetComponentInChildren<Button>(true);
            }


            // -----------------------------------------------------
            // SETUP OCA
            // -----------------------------------------------------

            dragger1 = SetupDragger(
                arrowhead1Id,
                startPosition1Id,
                topAnchor1Id,
                shaft1Id,
                horizontalMarker1Id,
                verticalMarker1Id,
                ocaButtonObject,
                ochButtonObject,
                correctImageObject,
                wrongImageObject,
                true);


            // -----------------------------------------------------
            // SETUP OCH
            // -----------------------------------------------------

            dragger2 = SetupDragger(
                arrowhead2Id,
                startPosition2Id,
                topAnchor2Id,
                shaft2Id,
                horizontalMarker2Id,
                verticalMarker2Id,
                ocaButtonObject,
                ochButtonObject,
                correctImageObject,
                wrongImageObject,
                false);


            // -----------------------------------------------------
            // NO ARROWS
            // -----------------------------------------------------

            if (dragger1 == null &&
                dragger2 == null)
            {
                Debug.LogWarning(
                    "[TwoStageArrowAction] " +
                    "No valid arrows configured. Completing action.");

                FinishSuccess();

                return;
            }
        }


        // =========================================================
        // SETUP DRAGGER
        // =========================================================

        private TwoStageArrowDragger SetupDragger(
            string arrowheadId,
            string startPositionId,
            string topAnchorId,
            string shaftId,
            string horizontalMarkerId,
            string verticalMarkerId,
            GameObject ocaButtonObject,
            GameObject ochButtonObject,
            GameObject correctImageObject,
            GameObject wrongImageObject,
            bool isOCA)
        {
            if (string.IsNullOrEmpty(arrowheadId))
            {
                return null;
            }

            var arrowhead = TutorialObjectRegistry.Get(arrowheadId);
            var startPosition = TutorialObjectRegistry.Get(startPositionId);
            var topAnchor = TutorialObjectRegistry.Get(topAnchorId);
            var horizontalMarker = TutorialObjectRegistry.Get(horizontalMarkerId);
            var verticalMarker = TutorialObjectRegistry.Get(verticalMarkerId);


            // -----------------------------------------------------
            // VALIDATION
            // -----------------------------------------------------

            if (arrowhead == null)
            {
                Debug.LogError(
                    "[TwoStageArrowAction] Arrowhead not found: " +
                    arrowheadId);

                return null;
            }

            if (startPosition == null)
            {
                Debug.LogError(
                    "[TwoStageArrowAction] Start Position not found: " +
                    startPositionId);

                return null;
            }

            if (horizontalMarker == null)
            {
                Debug.LogError(
                    "[TwoStageArrowAction] Horizontal Marker not found: " +
                    horizontalMarkerId);

                return null;
            }

            if (verticalMarker == null)
            {
                Debug.LogError(
                    "[TwoStageArrowAction] Vertical Marker not found: " +
                    verticalMarkerId);

                return null;
            }


            // -----------------------------------------------------
            // ACTIVATE ARROW
            // -----------------------------------------------------

            arrowhead.gameObject.SetActive(true);


            // -----------------------------------------------------
            // GET / ADD DRAGGER
            // -----------------------------------------------------

            var dragger = arrowhead.GetComponent<TwoStageArrowDragger>();

            if (dragger == null)
            {
                dragger = arrowhead.gameObject
                    .AddComponent<TwoStageArrowDragger>();
            }


            // -----------------------------------------------------
            // LINE RENDERER
            // -----------------------------------------------------

            LineRenderer line = null;

            if (!string.IsNullOrEmpty(shaftId))
            {
                var shaftObject = TutorialObjectRegistry.Get(shaftId);

                if (shaftObject != null)
                {
                    line = shaftObject.GetComponent<LineRenderer>();
                }
            }


            // -----------------------------------------------------
            // COUNT ARROW
            // -----------------------------------------------------

            remaining++;


            // -----------------------------------------------------
            // COMPLETION EVENT
            // -----------------------------------------------------

            dragger.OnArrowComplete = () =>
            {
                remaining--;

                if (remaining <= 0)
                {
                    HandleAllArrowsCompleted();
                }
            };


            // -----------------------------------------------------
            // CONFIGURE IDENTIFICATION (images instead of events)
            // -----------------------------------------------------

            dragger.ConfigureIdentification(
                ocaButtonObject,
                ochButtonObject,
                isOCA,
                correctImageObject,
                wrongImageObject);


            // -----------------------------------------------------
            // CONFIGURE MOVEMENT
            // -----------------------------------------------------

            dragger.horizontalAxis = horizontalAxis;
            dragger.verticalAxis = verticalAxis;
            dragger.bounceBackOnMiss = bounceBackOnMiss;

            dragger.Configure(
                startPosition.transform,
                topAnchor != null ? topAnchor.transform : null,
                line,
                horizontalMarker.transform,
                verticalMarker.transform,
                horizontalSnapRadius,
                verticalSnapRadius);


            return dragger;
        }


        // =========================================================
        // SUCCESS
        // =========================================================

        private void FinishSuccess()
        {
            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);

            var callback = onCompleteCallback;
            onCompleteCallback = null;

            if (callback != null)
            {
                callback.Invoke();
            }
        }


        // =========================================================
        // TOGGLE
        // =========================================================

        private void ToggleObjects(
            List<string> ids,
            bool active)
        {
            if (ids == null)
            {
                return;
            }

            foreach (string id in ids)
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    continue;
                }

                var obj = TutorialObjectRegistry.Get(id);

                if (obj != null)
                {
                    obj.gameObject.SetActive(active);
                }
            }
        }


        // =========================================================
        // HYBRID COMPLETION HANDLING
        // =========================================================

        private void HandleAllArrowsCompleted()
        {
            // Attach one-time listener to the Correct panel's OK button if present
            if (correctOkButton != null)
            {
                if (okButtonAction != null)
                {
                    correctOkButton.onClick.RemoveListener(okButtonAction);
                }

                okButtonAction = OnCorrectOkButtonClicked;
                correctOkButton.onClick.AddListener(okButtonAction);
            }

            // Start auto-advance coroutine if duration > 0 and coroutine runner is available
            if (feedbackDisplayDuration > 0f &&
                currentContext != null &&
                currentContext.CoroutineRunner != null)
            {
                completionCoroutine = currentContext.CoroutineRunner.StartCoroutine(
                    AutoAdvanceRoutine(feedbackDisplayDuration));
            }
            else if (correctOkButton == null)
            {
                // No button and no timer - finish immediately
                FinishSuccess();
            }
        }

        private IEnumerator AutoAdvanceRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            completionCoroutine = null;
            ProceedAfterCorrectFeedback();
        }

        private void OnCorrectOkButtonClicked()
        {
            ProceedAfterCorrectFeedback();
        }

        private void ProceedAfterCorrectFeedback()
        {
            if (isTransitioningToSuccess)
            {
                return;
            }

            isTransitioningToSuccess = true;

            // Stop coroutine if still running
            if (completionCoroutine != null)
            {
                if (currentContext != null && currentContext.CoroutineRunner != null)
                {
                    currentContext.CoroutineRunner.StopCoroutine(completionCoroutine);
                }
                completionCoroutine = null;
            }

            // Remove OK button listener
            if (correctOkButton != null && okButtonAction != null)
            {
                correctOkButton.onClick.RemoveListener(okButtonAction);
                okButtonAction = null;
            }

            // Hide Correct popup
            if (cachedCorrectImageObject != null)
            {
                cachedCorrectImageObject.SetActive(false);
            }

            FinishSuccess();
        }


        // =========================================================
        // RESET
        // =========================================================

        public override void ResetAction(
            TutorialContext context)
        {
            if (completionCoroutine != null)
            {
                if (context != null && context.CoroutineRunner != null)
                {
                    context.CoroutineRunner.StopCoroutine(completionCoroutine);
                }
                else if (currentContext != null && currentContext.CoroutineRunner != null)
                {
                    currentContext.CoroutineRunner.StopCoroutine(completionCoroutine);
                }
                completionCoroutine = null;
            }

            if (correctOkButton != null && okButtonAction != null)
            {
                correctOkButton.onClick.RemoveListener(okButtonAction);
                okButtonAction = null;
            }

            if (dragger1 != null)
            {
                dragger1.Teardown();
                dragger1 = null;
            }

            if (dragger2 != null)
            {
                dragger2.Teardown();
                dragger2 = null;
            }

            remaining = 0;
            isTransitioningToSuccess = false;

            onCompleteCallback = null;
            currentContext = null;
            cachedCorrectImageObject = null;
            correctOkButton = null;
        }


        // =========================================================
        // FAST FORWARD
        // =========================================================

        public override void FastForward(
            TutorialContext context)
        {
            ResetAction(context);

            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);
        }
    }
}