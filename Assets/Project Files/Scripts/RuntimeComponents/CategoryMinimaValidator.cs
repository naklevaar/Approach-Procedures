using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TutorialFramework.RuntimeComponents
{
    /// Drives the CAT I / CAT II / CAT III minima-entry task on Scene 06.
    /// Two TMP_InputFields (DH, RVR), typed via an on-screen numpad.
    /// Wrong entry -> clear + autofill button appears.
    /// Both correct -> fires OnCategoryCompleted(catIndex).
    [DisallowMultipleComponent]
    public class CategoryMinimaValidator : MonoBehaviour
    {
        [Serializable]
        public class Category
        {
            public string label = "CAT I";
            public float dhValue = 200f;
            public float rvrValue = 550f;

            [Tooltip("Animator state played on the plane when this CAT is validated.")]
            public string animatorStateName = "landing_anim";

            [HideInInspector] public bool isComplete;
        }

        [Header("Categories")]
        public Category[] categories = new Category[3];

        [Header("CAT Panel")]
        public GameObject catPanel;
        public Button[] catButtons = new Button[3];

        [Header("Fields & Numpad")]
        public GameObject fieldsRoot;
        public TMP_InputField dhField;
        public TMP_InputField rvrField;
        public GameObject numpadRoot;

        [Header("Numpad Buttons (0-9 in order)")]
        public Button[] digitButtons = new Button[10];
        public Button decimalButton;
        public Button clearButton;
        public Button validateButton;

        [Header("Autofill")]
        public Button autoFillButton;

        [Header("Feedback")]
        public Image dhFeedbackImage;
        public Image rvrFeedbackImage;
        public Sprite correctSprite;
        public Sprite wrongSprite;
        public float feedbackDuration = 1f;

        [Header("Settings")]
        public float tolerance = 0.5f;
        public int wrongAttemptsBeforeAutofill = 1;

        [Header("Events")]
        public Action<int> OnCategoryCompleted;

        // runtime
        private int currentCatIndex = -1;
        private TMP_InputField activeField;
        private bool dhCorrect;
        private bool rvrCorrect;
        private int dhWrongAttempts;
        private int rvrWrongAttempts;
        private bool isValidating;

        public int CurrentCatIndex => currentCatIndex;
        public bool AllCategoriesComplete
        {
            get
            {
                if (categories == null || categories.Length == 0) return false;
                foreach (var c in categories)
                    if (c == null || !c.isComplete) return false;
                return true;
            }
        }

        // ==========================================================
        // SETUP
        // ==========================================================

        private bool controlsInitialized;

        /// Called by CategoryLandingAction after all UI references are assigned.
        public void InitializeControls()
        {
            if (digitButtons != null)
            {
                for (int i = 0; i < digitButtons.Length; i++)
                {
                    if (digitButtons[i] == null) continue;
                    digitButtons[i].onClick.RemoveAllListeners();
                    int digit = i;
                    digitButtons[i].onClick.AddListener(() => AppendDigit(digit.ToString()));
                }
            }

            if (decimalButton != null)
            {
                decimalButton.onClick.RemoveAllListeners();
                decimalButton.onClick.AddListener(AppendDecimal);
            }
            if (clearButton != null)
            {
                clearButton.onClick.RemoveAllListeners();
                clearButton.onClick.AddListener(ClearActiveField);
            }
            if (validateButton != null)
            {
                validateButton.onClick.RemoveAllListeners();
                validateButton.onClick.AddListener(ValidateActiveField);
            }
            if (autoFillButton != null)
            {
                autoFillButton.onClick.RemoveAllListeners();
                autoFillButton.onClick.AddListener(AutoFillActiveField);
            }

            if (dhField != null)
            {
                dhField.onSelect.RemoveListener(OnDHSelected);
                dhField.onSelect.AddListener(OnDHSelected);
                dhField.shouldHideMobileInput = true;
            }
            if (rvrField != null)
            {
                rvrField.onSelect.RemoveListener(OnRVRSelected);
                rvrField.onSelect.AddListener(OnRVRSelected);
                rvrField.shouldHideMobileInput = true;
            }

            controlsInitialized = true;
            UpdateCATButtons();
        }

        private void OnDHSelected(string unused) { SetActiveField(dhField); }
        private void OnRVRSelected(string unused) { SetActiveField(rvrField); }

        private void UpdateCATButtons()
        {
            if (catButtons == null || categories == null) return;
            int count = Mathf.Min(catButtons.Length, categories.Length);
            for (int i = 0; i < count; i++)
            {
                if (catButtons[i] == null) continue;
                bool done = categories[i] != null && categories[i].isComplete;
                catButtons[i].interactable = !done;
            }
        }

        public void BeginCategory(int catIndex)
        {
            if (categories == null || catIndex < 0 || catIndex >= categories.Length) return;
            if (categories[catIndex] == null || categories[catIndex].isComplete) return;

            currentCatIndex = catIndex;

            // reset field state for this attempt
            dhCorrect = false;
            rvrCorrect = false;
            dhWrongAttempts = 0;
            rvrWrongAttempts = 0;

            // clear text
            if (dhField != null) { dhField.text = ""; dhField.interactable = true; }
            if (rvrField != null) { rvrField.text = ""; rvrField.interactable = true; }

            // hide feedback
            HideFeedback(dhFeedbackImage);
            HideFeedback(rvrFeedbackImage);

            // auto-fill hidden
            if (autoFillButton != null) autoFillButton.gameObject.SetActive(false);

            // hide CAT panel, show fields + numpad
            if (catPanel != null) catPanel.SetActive(false);
            if (fieldsRoot != null) fieldsRoot.SetActive(true);
            if (numpadRoot != null) numpadRoot.SetActive(true);

            // default active field = DH
            SetActiveField(dhField);

            // ensure fields don't pop the OS keyboard
            if (dhField != null) dhField.shouldHideMobileInput = true;
            if (rvrField != null) rvrField.shouldHideMobileInput = true;
        }

        public void ReturnToCategoryPanel()
        {
            if (fieldsRoot != null) fieldsRoot.SetActive(false);
            if (numpadRoot != null) numpadRoot.SetActive(false);
            if (catPanel != null) catPanel.SetActive(true);

            HideFeedback(dhFeedbackImage);
            HideFeedback(rvrFeedbackImage);

            if (autoFillButton != null) autoFillButton.gameObject.SetActive(false);

            activeField = null;
            currentCatIndex = -1;
            UpdateCATButtons();
        }

        public void HideFieldsOnly()
        {
            if (fieldsRoot != null) fieldsRoot.SetActive(false);
            if (numpadRoot != null) numpadRoot.SetActive(false);

            HideFeedback(dhFeedbackImage);
            HideFeedback(rvrFeedbackImage);
            if (autoFillButton != null) autoFillButton.gameObject.SetActive(false);

            activeField = null;
        }

        // ==========================================================
        // FIELD SELECTION
        // ==========================================================

        private void SetActiveField(TMP_InputField field)
        {
            if (field == null) return;
            activeField = field;

            // restore autofill visibility for this field's wrong attempts
            bool fieldAlreadyCorrect = (field == dhField && dhCorrect) ||
                                       (field == rvrField && rvrCorrect);
            bool showAutoFill = !fieldAlreadyCorrect &&
                ((field == dhField && dhWrongAttempts >= Mathf.Max(1, wrongAttemptsBeforeAutofill)) ||
                 (field == rvrField && rvrWrongAttempts >= Mathf.Max(1, wrongAttemptsBeforeAutofill)));

            if (autoFillButton != null)
                autoFillButton.gameObject.SetActive(showAutoFill);
        }

        // Called from the two input fields' OnSelect events in the Inspector
        public void SelectDHField() => SetActiveField(dhField);
        public void SelectRVRField() => SetActiveField(rvrField);

        // ==========================================================
        // NUMPAD INPUT
        // ==========================================================

        private void AppendDigit(string d)
        {
            if (activeField == null || isValidating) return;
            if (activeField == dhField && dhCorrect) return;
            if (activeField == rvrField && rvrCorrect) return;

            // cap at 4 characters
            if (activeField.text.Length >= 5) return;

            activeField.text += d;

            // user typing -> hide feedback, hide autofill until next wrong
            HideFeedback(activeField == dhField ? dhFeedbackImage : rvrFeedbackImage);
        }

        private void AppendDecimal()
        {
            if (activeField == null || isValidating) return;
            if (activeField == dhField && dhCorrect) return;
            if (activeField == rvrField && rvrCorrect) return;

            if (activeField.text.Contains(".")) return;
            if (activeField.text.Length >= 5) return;

            activeField.text = activeField.text == "" ? "0." : activeField.text + ".";
        }

        private void ClearActiveField()
        {
            if (activeField == null || isValidating) return;
            if (activeField == dhField && dhCorrect) return;
            if (activeField == rvrField && rvrCorrect) return;

            if (!string.IsNullOrEmpty(activeField.text))
            {
                activeField.text = activeField.text.Substring(0, activeField.text.Length - 1);
            }
        }

        // ==========================================================
        // VALIDATION
        // ==========================================================

        private void ValidateActiveField()
        {
            if (activeField == null || isValidating) return;
            if (currentCatIndex < 0) return;

            var cat = categories[currentCatIndex];

            float expected = (activeField == dhField) ? cat.dhValue : cat.rvrValue;

            if (!float.TryParse(activeField.text, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float entered))
            {
                // empty or invalid -> treat as wrong attempt
                HandleWrong(activeField, expected);
                return;
            }

            if (Mathf.Abs(entered - expected) <= tolerance)
                HandleCorrect(activeField);
            else
                HandleWrong(activeField, expected);
        }

        private void HandleWrong(TMP_InputField field, float expected)
        {
            if (field == dhField) dhWrongAttempts++;
            else if (field == rvrField) rvrWrongAttempts++;

            StartCoroutine(ShowWrongRoutine(field));
        }

        private IEnumerator ShowWrongRoutine(TMP_InputField field)
        {
            isValidating = true;

            Image img = (field == dhField) ? dhFeedbackImage : rvrFeedbackImage;
            if (img != null && wrongSprite != null)
            {
                img.sprite = wrongSprite;
                img.gameObject.SetActive(true);
            }

            yield return new WaitForSeconds(feedbackDuration);

            if (img != null) img.gameObject.SetActive(false);
            if (field != null) field.text = "";

            isValidating = false;

            // show autofill for this field
            int attempts = (field == dhField) ? dhWrongAttempts : rvrWrongAttempts;
            if (autoFillButton != null && attempts >= wrongAttemptsBeforeAutofill)
                autoFillButton.gameObject.SetActive(true);
        }

        private void HandleCorrect(TMP_InputField field)
        {
            if (field == dhField) dhCorrect = true;
            else if (field == rvrField) rvrCorrect = true;

            Image img = (field == dhField) ? dhFeedbackImage : rvrFeedbackImage;
            if (img != null && correctSprite != null)
            {
                img.sprite = correctSprite;
                img.gameObject.SetActive(true);
                StartCoroutine(HideAfter(img, feedbackDuration));
            }

            if (field != null) field.interactable = false;

            if (autoFillButton != null) autoFillButton.gameObject.SetActive(false);

            // move active focus to the other field if it isn't correct yet
            if (field == dhField && !rvrCorrect) SetActiveField(rvrField);
            else if (field == rvrField && !dhCorrect) SetActiveField(dhField);

            CheckCompletion();
        }

        private IEnumerator HideAfter(Image img, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (img != null) img.gameObject.SetActive(false);
        }

        private void CheckCompletion()
        {
            if (!dhCorrect || !rvrCorrect) return;
            if (currentCatIndex < 0) return;

            categories[currentCatIndex].isComplete = true;
            UpdateCATButtons();
            int cat = currentCatIndex;

            // fire - the action will play the animation and then call
            // ReturnToCategoryPanel() when the anim is done
            OnCategoryCompleted?.Invoke(cat);
        }

        // ==========================================================
        // AUTOFILL
        // ==========================================================

        private void AutoFillActiveField()
        {
            if (activeField == null || currentCatIndex < 0) return;

            var cat = categories[currentCatIndex];
            float expected = (activeField == dhField) ? cat.dhValue : cat.rvrValue;

            activeField.text = expected.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            HandleCorrect(activeField);
        }

        // ==========================================================
        // UTIL
        // ==========================================================

        private void HideFeedback(Image img)
        {
            if (img != null) img.gameObject.SetActive(false);
        }

        public void ResetAll()
        {
            for (int i = 0; i < categories.Length; i++)
                if (categories[i] != null) categories[i].isComplete = false;

            dhCorrect = false;
            rvrCorrect = false;
            dhWrongAttempts = 0;
            rvrWrongAttempts = 0;
            isValidating = false;
            if (dhField != null) { dhField.text = ""; dhField.interactable = true; }
            if (rvrField != null) { rvrField.text = ""; rvrField.interactable = true; }
            ReturnToCategoryPanel();
        }

        private void OnDestroy()
        {
            if (dhField != null) dhField.onSelect.RemoveListener(OnDHSelected);
            if (rvrField != null) rvrField.onSelect.RemoveListener(OnRVRSelected);
        }
    }
}