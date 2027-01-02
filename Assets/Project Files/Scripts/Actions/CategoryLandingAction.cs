using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using TutorialFramework.Core;
using TutorialFramework.RuntimeComponents;
using UnityEngine;
using UnityEngine.UI;

namespace TutorialFramework.Actions
{
    /// Scene 06 mechanic:
    ///   CAT panel (I, II, III) -> click one -> fields + numpad
    ///   -> validate DH & RVR -> play landing anim on plane
    ///   -> panel returns -> repeat for the other two
    ///   -> all three done -> complete.
    [Serializable]
    public class CategoryLandingAction : TutorialAction
    {
        [Header("UI Root IDs")]
        public string catPanelId;
        public string catButton1Id;
        public string catButton2Id;
        public string catButton3Id;

        public string fieldsRootId;
        public string dhFieldId;
        public string rvrFieldId;
        public string numpadRootId;

        [Header("Numpad Button IDs")]
        [Tooltip("Assign in numeric order: 0, 1, 2 ... 9.")]
        public string[] digitButtonIds = new string[10];
        public string decimalButtonId;
        public string clearButtonId;
        public string validateButtonId;
        public string autoFillButtonId;

        public string dhFeedbackImageId;
        public string rvrFeedbackImageId;
        public string correctSpriteId;   // optional, can be null
        public string wrongSpriteId;     // optional

        [Header("Plane")]
        public string planeId;
        public string planeAnimatorTrigger;   // leave blank if using state names

        [Header("Animator state names (per CAT)")]
        public string cat1AnimState = "landing_anim";
        public string cat2AnimState = "landing_anim";
        public string cat3AnimState = "landing_anim_3";

        [Header("Animation wait")]
        [Tooltip("Extra seconds after the clip finishes before returning to the CAT panel.")]
        public float postAnimationDelay = 0.4f;

        [Tooltip("Seconds to wait after correct input before hiding fields and starting the landing animation.")]
        public float delayBeforeAnimation = 2f;

        [Header("UI")]
        [TextArea(1, 3)]
        public string instructionText = "Select a CAT, enter its DH and RVR, then watch the landing.";

        [Header("Success Toggles")]
        public List<string> objectsToEnableOnSuccess = new List<string>();
        public List<string> objectsToDisableOnSuccess = new List<string>();

        private Action onCompleteCallback;
        private CategoryMinimaValidator validator;
        private Animator planeAnimator;
        private int completedCats;
        private bool waitingForAnimation;
        private bool actionFinished;
        private Vector3 planeStartPosition;
        private Quaternion planeStartRotation;

        public override void Execute(TutorialContext context, Action onComplete)
        {
            onCompleteCallback = onComplete;
            completedCats = 0;
            waitingForAnimation = false;
            actionFinished = false;

            if (!string.IsNullOrEmpty(instructionText) && context.UI != null)
                context.UI.SetActionInstruction(instructionText, ActionInstructionType.Touch);

            // find UI
            var catPanel = TutorialObjectRegistry.Get(catPanelId);
            var btn1 = TutorialObjectRegistry.Get(catButton1Id);
            var btn2 = TutorialObjectRegistry.Get(catButton2Id);
            var btn3 = TutorialObjectRegistry.Get(catButton3Id);
            var fieldsRoot = TutorialObjectRegistry.Get(fieldsRootId);
            var dhField = TutorialObjectRegistry.GetComponent<TMP_InputField>(dhFieldId);
            var rvrField = TutorialObjectRegistry.GetComponent<TMP_InputField>(rvrFieldId);
            var numpadRoot = TutorialObjectRegistry.Get(numpadRootId);

            var autoFill = !string.IsNullOrWhiteSpace(autoFillButtonId) ? TutorialObjectRegistry.GetComponent<Button>(autoFillButtonId) : null;
            if (autoFill == null && numpadRoot != null)
                autoFill = FindChildButtonByName(numpadRoot.transform, "Autofill");

            var decimalButton = !string.IsNullOrWhiteSpace(decimalButtonId) ? TutorialObjectRegistry.GetComponent<Button>(decimalButtonId) : null;
            if (decimalButton == null && numpadRoot != null)
                decimalButton = FindChildButtonByName(numpadRoot.transform, ".");

            var clearButton = !string.IsNullOrWhiteSpace(clearButtonId) ? TutorialObjectRegistry.GetComponent<Button>(clearButtonId) : null;
            if (clearButton == null && numpadRoot != null)
            {
                clearButton = FindChildButtonByName(numpadRoot.transform, "Backspace");
                if (clearButton == null)
                    clearButton = FindChildButtonByName(numpadRoot.transform, "Clear");
            }

            var validateButton = !string.IsNullOrWhiteSpace(validateButtonId) ? TutorialObjectRegistry.GetComponent<Button>(validateButtonId) : null;
            if (validateButton == null && numpadRoot != null)
                validateButton = FindChildButtonByName(numpadRoot.transform, "Check");

            var dhFeedback = !string.IsNullOrWhiteSpace(dhFeedbackImageId) ? TutorialObjectRegistry.GetComponent<Image>(dhFeedbackImageId) : null;
            var rvrFeedback = !string.IsNullOrWhiteSpace(rvrFeedbackImageId) ? TutorialObjectRegistry.GetComponent<Image>(rvrFeedbackImageId) : null;

            var digitButtons = new Button[10];
            for (int i = 0; i < digitButtons.Length; i++)
            {
                string id = digitButtonIds != null && i < digitButtonIds.Length ? digitButtonIds[i] : null;
                if (!string.IsNullOrWhiteSpace(id))
                    digitButtons[i] = TutorialObjectRegistry.GetComponent<Button>(id);

                if (digitButtons[i] == null && numpadRoot != null)
                    digitButtons[i] = FindChildButtonByName(numpadRoot.transform, i.ToString());
            }

            var plane = TutorialObjectRegistry.Get(planeId);

            // FIX: null-check BEFORE accessing plane.transform
            if (catPanel == null || btn1 == null || btn2 == null || btn3 == null ||
                fieldsRoot == null || dhField == null || rvrField == null ||
                numpadRoot == null || plane == null)
            {
                Debug.LogError("[CategoryLandingAction] Missing one or more required objects.");
                onComplete?.Invoke();
                return;
            }

            planeStartPosition = plane.transform.position;
            planeStartRotation = plane.transform.rotation;

            planeAnimator = plane.GetComponent<Animator>();
            if (planeAnimator == null)
            {
                Debug.LogError($"[CategoryLandingAction] Plane '{planeId}' has no Animator.");
                onComplete?.Invoke();
                return;
            }

            // add validator to plane (or use existing)
            validator = plane.GetComponent<CategoryMinimaValidator>();
            if (validator == null)
                validator = plane.gameObject.AddComponent<CategoryMinimaValidator>();

            // configure validator references
            validator.catPanel = catPanel.gameObject;
            validator.catButtons = new Button[]
            {
                btn1.GetComponent<Button>(),
                btn2.GetComponent<Button>(),
                btn3.GetComponent<Button>()
            };
            validator.fieldsRoot = fieldsRoot.gameObject;
            validator.dhField = dhField;
            validator.rvrField = rvrField;
            validator.numpadRoot = numpadRoot.gameObject;
            validator.digitButtons = digitButtons;
            validator.decimalButton = decimalButton;
            validator.clearButton = clearButton;
            validator.validateButton = validateButton;
            validator.autoFillButton = autoFill;
            validator.dhFeedbackImage = dhFeedback;
            validator.rvrFeedbackImage = rvrFeedback;
            validator.correctSprite = ResolveSprite(correctSpriteId);
            validator.wrongSprite = ResolveSprite(wrongSpriteId);

            // configure categories
            validator.categories = new CategoryMinimaValidator.Category[3];
            validator.categories[0] = new CategoryMinimaValidator.Category
            {
                label = "CAT I",
                dhValue = 200f,
                rvrValue = 550f,
                animatorStateName = cat1AnimState
            };
            validator.categories[1] = new CategoryMinimaValidator.Category
            {
                label = "CAT II",
                dhValue = 100f,
                rvrValue = 350f,
                animatorStateName = cat2AnimState
            };
            validator.categories[2] = new CategoryMinimaValidator.Category
            {
                label = "CAT IIIA",
                dhValue = 50f,
                rvrValue = 200f,
                animatorStateName = cat3AnimState
            };

            // Hook completion and initialize controls only after all references are assigned.
            validator.OnCategoryCompleted = HandleCategoryCompleted;
            validator.InitializeControls();

            // wire CAT buttons
            WireCatButton(btn1.GetComponent<Button>(), 0);
            WireCatButton(btn2.GetComponent<Button>(), 1);
            WireCatButton(btn3.GetComponent<Button>(), 2);

            // start at panel
            validator.ReturnToCategoryPanel();
        }

        private Sprite ResolveSprite(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            var source = TutorialObjectRegistry.Get(id);
            if (source == null) return null;

            var image = source.GetComponent<Image>();
            if (image != null) return image.sprite;

            var renderer = source.GetComponent<SpriteRenderer>();
            if (renderer != null) return renderer.sprite;

            Debug.LogWarning("[CategoryLandingAction] Sprite ID '" + id + "' has no Image or SpriteRenderer.");
            return null;
        }

        private void WireCatButton(Button btn, int catIndex)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            int index = catIndex;
            btn.onClick.AddListener(() => validator.BeginCategory(index));
        }

        private void HandleCategoryCompleted(int catIndex)
        {
            if (waitingForAnimation) return;
            waitingForAnimation = true;

            string stateName = validator.categories[catIndex].animatorStateName;
            validator.StartCoroutine(PlayAnimationThenReturn(stateName));
        }

        private IEnumerator PlayAnimationThenReturn(string stateName)
        {
            // 1. Wait for the delay while fields stay visible
            if (delayBeforeAnimation > 0f)
                yield return new WaitForSeconds(delayBeforeAnimation);

            // 2. Hide the numpad + fields
            validator.HideFieldsOnly();

            if (planeAnimator != null)
            {
                // 3. Reset the plane to its original position before animating
                planeAnimator.transform.position = planeStartPosition;
                planeAnimator.transform.rotation = planeStartRotation;

                // 4. Play the animation
                planeAnimator.Rebind();
                planeAnimator.Play(stateName, 0, 0f);
                planeAnimator.Update(0f);

                // wait one frame to let the state start
                yield return null;

                // read clip length and wait for it
                var stateInfo = planeAnimator.GetCurrentAnimatorStateInfo(0);
                float waitTime = stateInfo.length;
                float speed = Mathf.Max(0.01f, planeAnimator.speed);
                if (waitTime > 0f)
                    yield return new WaitForSeconds(waitTime / speed);
            }

            if (postAnimationDelay > 0f)
                yield return new WaitForSeconds(postAnimationDelay);

            completedCats++;
            waitingForAnimation = false;

            // all done?
            if (validator.AllCategoriesComplete)
            {
                FinishSuccess();
                yield break;
            }

            // back to panel for next CAT
            validator.ReturnToCategoryPanel();
        }

        private void FinishSuccess()
        {
            if (actionFinished) return;
            actionFinished = true;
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

        private Button FindChildButtonByName(Transform root, string buttonName)
        {
            if (root == null || string.IsNullOrWhiteSpace(buttonName)) return null;
            var buttons = root.GetComponentsInChildren<Button>(true);
            foreach (var b in buttons)
            {
                if (b != null && b.gameObject.name.Equals(buttonName, StringComparison.OrdinalIgnoreCase))
                    return b;
            }
            return null;
        }

        public override void ResetAction(TutorialContext context)
        {
            if (validator != null)
            {
                validator.OnCategoryCompleted = null;
                validator.ResetAll();
                validator = null;
            }
            waitingForAnimation = false;
            actionFinished = false;
            completedCats = 0;
            onCompleteCallback = null;
        }

        public override void FastForward(TutorialContext context)
        {
            ResetAction(context);
            ToggleObjects(objectsToEnableOnSuccess, true);
            ToggleObjects(objectsToDisableOnSuccess, false);
        }
    }
}