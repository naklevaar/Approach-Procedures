using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Collections;

public class ObservationTableValidator : MonoBehaviour
{
    // ============================================================
    // ONE EDITABLE SLOT (Refracted angle / Emergent angle / Deviation / Mean)
    // ============================================================
    [System.Serializable]
    public class ValidatedField
    {
        [Header("References")]
        public TMP_InputField inputField;
        public Image feedbackImage;

        [Header("Settings")]
        public float correctAnswer;

        [Header("Fires when this slot becomes correct (typed or auto-filled)")]
        public UnityEvent OnFieldCorrect;

        [HideInInspector] public bool isCorrect;
        [HideInInspector] public int wrongAttempts;
    }

    // ============================================================
    // ONE ROW (S.N. 1 / 2 / 3)
    // ============================================================
    [System.Serializable]
    public class ObservationRow
    {
        [Header("Row Fields")]
        public ValidatedField refractedAngle;
        public ValidatedField emergentAngle;
        public ValidatedField deviation;

        [Header("Row Complete Event")]
        public UnityEvent OnRowCompleted;

        [HideInInspector] public bool rowCompleted;
    }

    [Header("Rows (S.N. 1, 2, 3)")]
    public ObservationRow[] rows;

    // ============================================================
    // MEAN VALUE FIELDS (independent of the row table)
    // Predefined correct values are set in the Inspector, same as
    // any other ValidatedField. They share the numpad, validate
    // button, wrong-attempt tracking, and auto-fill button.
    // If the user auto-fills EITHER mean field after 3 wrong tries,
    // BOTH mean values get filled in and validated together.
    // ============================================================
    [Header("Mean Value Fields")]
    public ValidatedField meanValue1;
    public ValidatedField meanValue2;

    [Header("Fires once BOTH mean values are correct")]
    public UnityEvent OnMeanValuesCompleted;

    [HideInInspector] public bool meanValuesDone;

    [Header("Feedback Sprites")]
    public Sprite correctSprite;
    public Sprite wrongSprite;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip correctSound;
    public AudioClip wrongSound;

    [Header("Numpad Buttons")]
    public Button validateButton;   // "OK"/"Enter" on the numpad
    public Button clearButton;      // clears the whole active field
    public Button autoFillButton;   // hidden until 3 wrong attempts

    [Header("Settings")]
    public int maxWrongAttempts = 3;
    public float tolerance = 0.5f;
    public float feedbackDisplayDuration = 1f;

    [Header("Global Event")]
    public UnityEvent OnAllRowsCompleted;

    private ValidatedField currentField;
    private bool isValidating;
    private bool allRowsDone;

    // ============================================================
    // START
    // ============================================================

    private void Start()
    {
        SetupFieldSelection();
        SetupButtons();
        HideAllFeedback();
        LockDeviationFields();

        if (autoFillButton != null)
            autoFillButton.gameObject.SetActive(false);
    }

    // Deviation is never typed by the user directly - it only gets
    // auto-filled once Refracted angle + Emergent angle are both correct.
    private void LockDeviationFields()
    {
        foreach (ObservationRow row in rows)
        {
            if (row.deviation.inputField != null)
                row.deviation.inputField.interactable = false;
        }
    }

    private void SetupButtons()
    {
        if (validateButton != null)
        {
            validateButton.onClick.RemoveAllListeners();
            validateButton.onClick.AddListener(OnValidatePressed);
        }

        if (clearButton != null)
        {
            clearButton.onClick.RemoveAllListeners();
            clearButton.onClick.AddListener(OnClearPressed);
        }

        if (autoFillButton != null)
        {
            autoFillButton.onClick.RemoveAllListeners();
            autoFillButton.onClick.AddListener(AutoFill);
        }
    }

    // Tapping any slot makes it the "active" field the numpad types into.
    // Deviation is intentionally excluded - it's auto-filled only.
    private void SetupFieldSelection()
    {
        foreach (ObservationRow row in rows)
        {
            RegisterSelection(row.refractedAngle);
            RegisterSelection(row.emergentAngle);
        }

        RegisterSelection(meanValue1);
        RegisterSelection(meanValue2);
    }

    private void RegisterSelection(ValidatedField field)
    {
        if (field == null || field.inputField == null)
            return;

        field.inputField.onSelect.RemoveAllListeners();
        field.inputField.onSelect.AddListener((value) => SetActiveField(field));
    }

    private void SetActiveField(ValidatedField field)
    {
        if (field.isCorrect || isValidating)
            return;

        currentField = field;

        if (autoFillButton != null)
            autoFillButton.gameObject.SetActive(field.wrongAttempts >= maxWrongAttempts);
    }

    // ============================================================
    // NUMPAD: DIGITS / DECIMAL / CLEAR
    // ============================================================

    public void OnDigitPressed(string digit)
    {
        if (!CanEditCurrentField())
            return;

        HideFieldFeedback(currentField);

        int maxLength = currentField.correctAnswer.ToString().Contains(".") ? 4 : 3;

        if (currentField.inputField.text.Length >= maxLength)
            return;

        currentField.inputField.text += digit;
    }

    public void OnDecimalPressed()
    {
        if (!CanEditCurrentField())
            return;

        HideFieldFeedback(currentField);

        int maxLength = currentField.correctAnswer.ToString().Contains(".") ? 4 : 3;

        if (currentField.inputField.text.Length >= maxLength)
            return;

        if (!currentField.inputField.text.Contains("."))
        {
            currentField.inputField.text =
                currentField.inputField.text == "" ? "0." : currentField.inputField.text + ".";
        }
    }

    public void OnClearPressed()
    {
        if (!CanEditCurrentField())
            return;

        currentField.inputField.text = "";
        HideFieldFeedback(currentField);
    }

    private bool CanEditCurrentField()
    {
        if (currentField == null || currentField.isCorrect || isValidating)
            return false;

        if (currentField.inputField == null || !currentField.inputField.interactable)
            return false;

        return true;
    }

    // ============================================================
    // VALIDATE
    // ============================================================

    public void OnValidatePressed()
    {
        if (currentField == null || currentField.isCorrect || isValidating)
            return;

        if (string.IsNullOrEmpty(currentField.inputField.text))
            return;

        if (!float.TryParse(currentField.inputField.text, out float value))
            return;

        // ---------------- WRONG ----------------
        if (Mathf.Abs(value - currentField.correctAnswer) > tolerance)
        {
            currentField.wrongAttempts++;

            if (audioSource != null && wrongSound != null)
                audioSource.PlayOneShot(wrongSound);

            if (currentField.wrongAttempts >= maxWrongAttempts && autoFillButton != null)
                autoFillButton.gameObject.SetActive(true);

            StartCoroutine(ShowWrongIconRoutine(currentField));
            return;
        }

        // ---------------- CORRECT ----------------
        ShowCorrect(currentField);
        AutoFillDeviations();
        CheckAllRows();
        CheckMeanValues();
    }

    private IEnumerator ShowWrongIconRoutine(ValidatedField field)
    {
        isValidating = true;

        if (field.feedbackImage != null)
        {
            field.feedbackImage.sprite = wrongSprite;
            field.feedbackImage.gameObject.SetActive(true);
        }

        yield return new WaitForSeconds(feedbackDisplayDuration);

        if (field.feedbackImage != null)
            field.feedbackImage.gameObject.SetActive(false);

        field.inputField.text = "";
        field.inputField.Select();
        field.inputField.ActivateInputField();

        isValidating = false;
    }

    // Correct icon stays visible for feedbackDisplayDuration, then hides.
    // The field itself remains locked/correct - only the icon disappears.
    private IEnumerator HideCorrectIconRoutine(Image feedbackImage)
    {
        yield return new WaitForSeconds(feedbackDisplayDuration);

        if (feedbackImage != null)
            feedbackImage.gameObject.SetActive(false);
    }

    private void ShowCorrect(ValidatedField field)
    {
        field.isCorrect = true;

        if (field.feedbackImage != null)
        {
            field.feedbackImage.sprite = correctSprite;
            field.feedbackImage.gameObject.SetActive(true);
            StartCoroutine(HideCorrectIconRoutine(field.feedbackImage));
        }

        if (field.inputField != null)
            field.inputField.interactable = false;

        if (audioSource != null && correctSound != null)
            audioSource.PlayOneShot(correctSound);

        if (autoFillButton != null)
            autoFillButton.gameObject.SetActive(false);

        field.OnFieldCorrect?.Invoke();
    }

    // ============================================================
    // DEVIATION AUTO-FILL
    // Once Refracted angle + Emergent angle are both correct for a
    // row, Deviation fills itself - no manual input, no wrong attempts.
    // ============================================================

    private void AutoFillDeviations()
    {
        foreach (ObservationRow row in rows)
        {
            if (!row.deviation.isCorrect &&
                row.refractedAngle.isCorrect &&
                row.emergentAngle.isCorrect)
            {
                FillDeviation(row.deviation);
            }
        }
    }

    private void FillDeviation(ValidatedField deviationField)
    {
        deviationField.isCorrect = true;

        if (deviationField.inputField != null)
        {
            deviationField.inputField.text = deviationField.correctAnswer.ToString();
            deviationField.inputField.interactable = false;
        }

        // No correct/wrong image for Deviation - value just fills in silently.

        if (audioSource != null && correctSound != null)
            audioSource.PlayOneShot(correctSound);

        // Fires this slot's own event now that it has been filled
        deviationField.OnFieldCorrect?.Invoke();
    }

    // ============================================================
    // MEAN VALUES COMPLETION CHECK
    // ============================================================

    private void CheckMeanValues()
    {
        if (meanValuesDone)
            return;

        if (meanValue1.isCorrect && meanValue2.isCorrect)
        {
            meanValuesDone = true;
            OnMeanValuesCompleted?.Invoke();
        }
    }

    // ============================================================
    // AUTO FILL (enabled after 3 wrong attempts on the active field)
    // ============================================================

    public void AutoFill()
    {
        if (currentField == null || currentField.isCorrect || isValidating)
            return;

        // Special case: mean value slots auto-fill together.
        // If user is stuck on either mean field, both get filled + validated.
        if (currentField == meanValue1 || currentField == meanValue2)
        {
            AutoFillMeanValues();
            return;
        }

        // Default behavior: only fill the active field
        currentField.inputField.text = currentField.correctAnswer.ToString();
        OnValidatePressed();
    }

    private void AutoFillMeanValues()
    {
        // Fill both text fields with their correct values first
        if (!meanValue1.isCorrect && meanValue1.inputField != null)
            meanValue1.inputField.text = meanValue1.correctAnswer.ToString();

        if (!meanValue2.isCorrect && meanValue2.inputField != null)
            meanValue2.inputField.text = meanValue2.correctAnswer.ToString();

        // Validate each one in turn so both get correct-image feedback and lock
        if (!meanValue1.isCorrect)
        {
            currentField = meanValue1;
            OnValidatePressed();
        }

        if (!meanValue2.isCorrect)
        {
            currentField = meanValue2;
            OnValidatePressed();
        }
    }

    // ============================================================
    // ROW / TABLE COMPLETION CHECK
    // ============================================================

    private void CheckAllRows()
    {
        bool everyRowDone = true;

        foreach (ObservationRow row in rows)
        {
            if (!row.rowCompleted)
            {
                bool rowNowCorrect =
                    row.refractedAngle.isCorrect &&
                    row.emergentAngle.isCorrect &&
                    row.deviation.isCorrect;

                if (rowNowCorrect)
                {
                    row.rowCompleted = true;
                    row.OnRowCompleted?.Invoke();
                }
            }

            if (!row.rowCompleted)
                everyRowDone = false;
        }

        if (everyRowDone && !allRowsDone)
        {
            allRowsDone = true;
            OnAllRowsCompleted?.Invoke();
        }
    }

    // ============================================================
    // UTILITY
    // ============================================================

    private void HideAllFeedback()
    {
        foreach (ObservationRow row in rows)
        {
            HideFieldFeedback(row.refractedAngle);
            HideFieldFeedback(row.emergentAngle);
            HideFieldFeedback(row.deviation);
        }

        HideFieldFeedback(meanValue1);
        HideFieldFeedback(meanValue2);
    }

    private void HideFieldFeedback(ValidatedField field)
    {
        if (field != null && field.feedbackImage != null)
            field.feedbackImage.gameObject.SetActive(false);
    }

    // Optional: call from a Reset button
    public void ResetTable()
    {
        allRowsDone = false;
        meanValuesDone = false;
        currentField = null;

        if (autoFillButton != null)
            autoFillButton.gameObject.SetActive(false);

        foreach (ObservationRow row in rows)
        {
            row.rowCompleted = false;
            ResetField(row.refractedAngle);
            ResetField(row.emergentAngle);
            ResetField(row.deviation);
        }

        ResetField(meanValue1);
        ResetField(meanValue2);

        LockDeviationFields();
    }

    private void ResetField(ValidatedField field)
    {
        if (field == null) return;

        field.isCorrect = false;
        field.wrongAttempts = 0;

        if (field.inputField != null)
        {
            field.inputField.text = "";
            field.inputField.interactable = true;
        }

        HideFieldFeedback(field);
    }
}