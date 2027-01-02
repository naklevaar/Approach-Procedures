using System;
using System.Collections.Generic;
using UnityEngine;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;

namespace TutorialFramework.Actions
{
    /// <summary>
    /// Tutorial action for Slide 03.
    /// Requires the user to click all 5 aircraft category buttons (A, B, C, D, E)
    /// before completing the action and unlocking the Next button.
    /// </summary>
    [Serializable]
    public class CategorySelectionAction : TutorialAction
    {
        [Header("Target Object")]
        [Tooltip("TutorialObject id of the GameObject holding UIPanelButtonTextChanger (e.g. 'allAir').")]
        public string targetObjectId = "allAir";

        [Header("Instruction")]
        [TextArea(1, 3)]
        public string instructionText = "Select each aircraft category to explore its speed range.";

        [Header("Success Toggles")]
        public List<string> objectsToEnableOnSuccess = new List<string>();
        public List<string> objectsToDisableOnSuccess = new List<string>();

        // runtime state
        private Action onCompleteCallback;
        private TutorialContext cachedContext;
        private UIPanelButtonTextChanger textChanger;
        private bool isCompleted;

        public override void Execute(TutorialContext context, Action onComplete)
        {
            onCompleteCallback = onComplete;
            cachedContext = context;
            isCompleted = false;

            if (!string.IsNullOrEmpty(instructionText) && context.UI != null)
            {
                context.UI.SetActionInstruction(instructionText, ActionInstructionType.Touch);
            }

            ResolveTextChanger();

            if (textChanger != null)
            {
                if (textChanger.HasVisitedAllCategories)
                {
                    FinishSuccess();
                    return;
                }

                textChanger.OnAllCategoriesClicked -= HandleAllCategoriesClicked;
                textChanger.OnAllCategoriesClicked += HandleAllCategoriesClicked;
            }
            else
            {
                Debug.LogWarning("[CategorySelectionAction] UIPanelButtonTextChanger not found in scene!");
                FinishSuccess();
            }
        }

        private void ResolveTextChanger()
        {
            if (textChanger != null) return;

            if (!string.IsNullOrEmpty(targetObjectId))
            {
                var tutObj = TutorialObjectRegistry.Get(targetObjectId);
                if (tutObj != null)
                {
                    textChanger = tutObj.GetComponent<UIPanelButtonTextChanger>();
                }
            }

            if (textChanger == null)
            {
#if UNITY_2023_1_OR_NEWER
                textChanger = UnityEngine.Object.FindAnyObjectByType<UIPanelButtonTextChanger>(FindObjectsInactive.Include);
#else
                textChanger = UnityEngine.Object.FindObjectOfType<UIPanelButtonTextChanger>(true);
#endif
            }
        }

        private void HandleAllCategoriesClicked()
        {
            if (isCompleted) return;
            FinishSuccess();
        }

        private void FinishSuccess()
        {
            isCompleted = true;

            if (textChanger != null)
            {
                textChanger.OnAllCategoriesClicked -= HandleAllCategoriesClicked;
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
            if (textChanger != null)
            {
                textChanger.OnAllCategoriesClicked -= HandleAllCategoriesClicked;
            }
            isCompleted = false;
            onCompleteCallback = null;
        }

        public override void FastForward(TutorialContext context)
        {
            isCompleted = true;
            if (textChanger != null)
            {
                textChanger.OnAllCategoriesClicked -= HandleAllCategoriesClicked;
            }
            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);
        }
    }
}
